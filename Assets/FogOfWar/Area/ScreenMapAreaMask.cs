/********************************************************************
生成日期:	01:23:2026
类    名: 	ScreenMapAreaMask
作    者:	HappLI
描    述:	基于屏幕空间的地图区域圈层表现
*********************************************************************/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace OpenScripts.GameApp.Map
{
    public class ScreenMapAreaMask
    {
        struct AreaMask
        {
            public Matrix4x4 worldMatrix;
        }
        List<Matrix4x4> m_vAreaMask = new List<Matrix4x4>(3);
        int m_nCurrArea = -1;

        int m_BlurIterations = 3;
        float m_BlurStrength = 5;

        private Mesh m_pAreaMesh;
        private Material m_pMaskMateral = null;
        private Material m_pBlurMateral = null;
        CommandBuffer m_pDrawCommandBuffer = null;
        RenderTextureDescriptor m_RTDesc;
        RenderTexture m_pMapAreaMask;
        int BlurStrengthProperty = Shader.PropertyToID("_BlurStrength");
        int ScreenMapAreaMaskTexProp = Shader.PropertyToID("_ScreenMapAreaMaskTex");
        //----------------------------------------------
        public void Init()
        {
            InitAreaMesh();
            if(m_pMaskMateral == null)
            {
                m_pMaskMateral = new Material(Shader.Find("FogOfWar/ScreenFogOfWarMask"));
                m_pMaskMateral.hideFlags |= HideFlags.DontSave;
            }
            if(m_pBlurMateral == null)
            {
                m_pBlurMateral = new Material(Shader.Find("Hidden/FogOfWar/ScreenFogOfWarMaskBlur"));
                m_pBlurMateral.hideFlags |= HideFlags.DontSave;
            }
            if(m_pMapAreaMask == null)
            {
                int width = 128;
                int height = 128;
                if (SystemInfo.IsFormatSupported(GraphicsFormat.R8_UNorm, FormatUsage.Render))
                    m_RTDesc = new RenderTextureDescriptor(width, height, GraphicsFormat.R8_UNorm, 0);
                else
                    m_RTDesc = new RenderTextureDescriptor(width, height, GraphicsFormat.R8G8B8A8_UNorm, 0);

                m_pMapAreaMask = RenderTexture.GetTemporary(m_RTDesc);
                m_pMapAreaMask.name = "ScreenMapAreaMask";
                m_pMapAreaMask.filterMode = FilterMode.Bilinear;
                m_pMapAreaMask.wrapMode = TextureWrapMode.Clamp;
                m_pMapAreaMask.useMipMap = true;
            }
            RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
        }
        //----------------------------------------------
        public Mesh GetAreaMesh()
        {
            return m_pAreaMesh;
        }
        //----------------------------------------------
        public void SetMaskArea(Matrix4x4 areaMasks)
        {
            if(m_vAreaMask.Count<=0)
            {
                m_vAreaMask.Add(areaMasks);
                m_nCurrArea = 0;
                return;
            }
            if(m_nCurrArea<0 || m_nCurrArea >= m_vAreaMask.Count)
            {
                m_vAreaMask.Add(areaMasks);
                m_nCurrArea = m_vAreaMask.Count - 1;
                return;
            }
            m_vAreaMask[m_nCurrArea] = areaMasks;
        }
        //----------------------------------------------
        public void SetBlurParams(int iterations, float strength)
        {
            m_BlurIterations = iterations;
            m_BlurStrength = strength;
        }
        //----------------------------------------------
        public void Destroy()
        {
            RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
            DestroyAreaMesh();
            if (m_pMapAreaMask != null)
            {
                RenderTexture.ReleaseTemporary(m_pMapAreaMask);
                m_pMapAreaMask = null;
            }
            if(m_pMaskMateral!=null)
            {
#if UNITY_EDITOR
                if (Application.isPlaying)
                    Object.Destroy(m_pMaskMateral);
                else
                    Object.DestroyImmediate(m_pMaskMateral);
#else
                Object.Destroy(m_pMaskMateral);
#endif
                m_pMaskMateral = null;
            }
            if (m_pBlurMateral != null)
            {
#if UNITY_EDITOR
                if (Application.isPlaying)
                    Object.Destroy(m_pBlurMateral);
                else
                    Object.DestroyImmediate(m_pBlurMateral);
#else
                Object.Destroy(m_pBlurMateral);
#endif
                m_pBlurMateral = null;
            }
        }
        //----------------------------------------------
        void OnEndCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (m_vAreaMask== null ||
                m_vAreaMask.Count <= 0 ||
                m_nCurrArea <0 ||
                m_nCurrArea>= m_vAreaMask.Count)
                return;
            if (CameraMgr.Instance == null || camera != CameraMgr.Instance.GetCameraByType(E_Camera_Def.SceneCamera))
                return;
            if((camera.cullingMask & LayerDefine.UnPostProcessMask) !=0 ||
                (camera.cullingMask & LayerDefine.UnPostProcessMaskUI3D) != 0)
            {
                return;
            }
            if (camera.cameraType != CameraType.Game)
                return;

            if(m_pDrawCommandBuffer == null)
                m_pDrawCommandBuffer = new CommandBuffer() { name = "ScreenMapAreaMaskDraw" };

            m_pDrawCommandBuffer.SetRenderTarget(m_pMapAreaMask);
            m_pDrawCommandBuffer.SetViewport(new Rect(0, 0, m_RTDesc.width, m_RTDesc.height));
            m_pDrawCommandBuffer.ClearRenderTarget(true, true, Color.black);
            context.ExecuteCommandBuffer(m_pDrawCommandBuffer);
            m_pDrawCommandBuffer.Clear();

            //! 绘制当前毒圈内圈层
            var areaMask = m_vAreaMask[m_nCurrArea];
            m_pDrawCommandBuffer.DrawMesh(m_pAreaMesh, areaMask, m_pMaskMateral, 0);

            context.ExecuteCommandBuffer(m_pDrawCommandBuffer);
            m_pDrawCommandBuffer.Clear();

            if (m_BlurIterations > 0)
            {
                RenderTexture tempBuffer0 = RenderTexture.GetTemporary(m_RTDesc);
                tempBuffer0.name = "ScreenFogOfWarTempBuffer0";
                tempBuffer0.filterMode =  FilterMode.Bilinear;
                tempBuffer0.wrapMode = TextureWrapMode.Clamp;
                tempBuffer0.useMipMap = true;

                RenderTexture tempBuffer1 = RenderTexture.GetTemporary(m_RTDesc);
                tempBuffer1.name = "ScreenFogOfWarTempBuffer1";
                tempBuffer1.filterMode = FilterMode.Bilinear;
                tempBuffer1.wrapMode = TextureWrapMode.Clamp;
                tempBuffer1.useMipMap = true;

                m_pDrawCommandBuffer.Blit(m_pMapAreaMask, tempBuffer0);
                context.ExecuteCommandBuffer(m_pDrawCommandBuffer);
                m_pDrawCommandBuffer.Clear();
                for (int i = 0; i < m_BlurIterations; i++)
                {
                    m_pBlurMateral.SetFloat(BlurStrengthProperty, 1.0f + i * m_BlurStrength);
                    m_pDrawCommandBuffer.Blit(tempBuffer0, tempBuffer1, m_pBlurMateral, 0);
                    context.ExecuteCommandBuffer(m_pDrawCommandBuffer);

                    m_pDrawCommandBuffer.Clear();
                    m_pDrawCommandBuffer.Blit(tempBuffer1, tempBuffer0, m_pBlurMateral, 1);
                    context.ExecuteCommandBuffer(m_pDrawCommandBuffer);
                    m_pDrawCommandBuffer.Clear();
                }

                m_pDrawCommandBuffer.Blit(tempBuffer0, m_pMapAreaMask);
                context.ExecuteCommandBuffer(m_pDrawCommandBuffer);
                m_pDrawCommandBuffer.Clear();

                RenderTexture.ReleaseTemporary(tempBuffer0);
                RenderTexture.ReleaseTemporary(tempBuffer1);
            }

            Shader.SetGlobalTexture(ScreenMapAreaMaskTexProp, m_pMapAreaMask);
        }
        //----------------------------------------------
        void DestroyAreaMesh()
        {
            if (m_pAreaMesh != null)
            {
#if UNITY_EDITOR
                if (Application.isPlaying)
                    Object.Destroy(m_pAreaMesh);
                else
                    Object.DestroyImmediate(m_pAreaMesh);
#else
                Object.Destroy(m_pAreaMesh);
#endif
                m_pAreaMesh = null;
            }
        }
        //----------------------------------------------
        void InitAreaMesh()
        {
            if (m_pAreaMesh != null) return;
            // 5个顶点：四角+中心
            Vector3[] vertices = new Vector3[]
            {
                new Vector3(0, 0, 0),      // 0 左下
                new Vector3(1, 0, 0),      // 1 右下
                new Vector3(1, 0, 1),      // 2 右上
                new Vector3(0, 0, 1),      // 3 左上
                new Vector3(0.5f, 0, 0.5f) // 4 中心
            };

            Vector2[] uvs = new Vector2[]
            {
                new Vector2(0, 0),
                new Vector2(1, 0),
                new Vector2(1, 1),
                new Vector2(0, 1),
                new Vector2(0.5f, 0.5f)
            };

            // 颜色：四角不透明，中心透明
            Color[] colors = new Color[]
            {
                Color.white, // 0
                Color.white, // 1
                Color.white, // 2
                Color.white, // 3
                Color.clear, // 4
            };

            // 三角形索引（顺时针）
            int[] triangles = new int[]
            {
                0, 1, 4, // 下
                1, 2, 4, // 右
                2, 3, 4, // 上
                3, 0, 4  // 左
            };

            m_pAreaMesh = new Mesh();
            m_pAreaMesh.vertices = vertices;
            m_pAreaMesh.uv = uvs;
            m_pAreaMesh.colors = colors;
            m_pAreaMesh.triangles = triangles;
            m_pAreaMesh.RecalculateNormals();
            m_pAreaMesh.RecalculateBounds();
            m_pAreaMesh.hideFlags |= HideFlags.DontSave;
        }
    }
}