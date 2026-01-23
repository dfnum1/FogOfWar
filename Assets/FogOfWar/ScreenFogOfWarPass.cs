/********************************************************************
生成日期:	01:23:2026
类    名: 	ScreenFogOfWarPass
作    者:	HappLI
描    述:	基于屏幕空间战争迷雾
*********************************************************************/
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Experimental.Rendering;
using System.Collections.Generic;

namespace GameApp.URP
{
    class ScreenFogOfWarPass : ScriptableRenderPass
    {
        FilteringSettings m_FilteringSettings;
        string m_ProfilerTag;
        ProfilingSampler m_ProfilingSampler;
        RenderTexture m_FogOfWarMask, m_tempBuffer0, m_tempBuffer1;

        List<ShaderTagId> m_ShaderTagIdList = new List<ShaderTagId>();

        FilterMode m_FilterMode;
        int m_RTSize;
        Material m_BlurMaterial;
        Material[] m_BlurMaterials;

        float m_BlurStrength;
        int m_BlurIterations;
        private RenderTextureDescriptor m_Desc;
        int BlurStrengthProperty = Shader.PropertyToID("_BlurStrength");
        int ScreenFogOfWarMaskTexProp = Shader.PropertyToID("_ScreenFogOfWarMaskTex");
        //----------------------------------------------
        public ScreenFogOfWarPass(RenderPassEvent renderPassEvent, string profilerTag, LayerMask layerMask, FilterMode filterMode, int rtSize, string shaderTag, float blurStrength, int gaussianIterations)
        {
            this.renderPassEvent = renderPassEvent;
            m_ProfilerTag = profilerTag;
            m_ProfilingSampler = new ProfilingSampler(profilerTag);
            m_FilteringSettings = new FilteringSettings(RenderQueueRange.opaque, layerMask);
            m_ShaderTagIdList.Add(new ShaderTagId(shaderTag));
            m_RTSize = rtSize;
            m_FilterMode = filterMode;
            m_BlurStrength = blurStrength;
            m_BlurIterations = gaussianIterations;
            if (m_BlurMaterial == null)
            {
                m_BlurMaterials = new Material[gaussianIterations];
                for (int i = 0; i < m_BlurIterations; i++)
                {
                    m_BlurMaterials[i] = CoreUtils.CreateEngineMaterial("Hidden/FogOfWar/ScreenFogOfWarMaskBlur");
                    m_BlurMaterials[i].SetFloat(BlurStrengthProperty, 1.0f + i * m_BlurStrength);
                }
            }
        }
        //----------------------------------------------
        public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
        {
            int width = Mathf.Max(16, m_RTSize);// renderingData.cameraData.cameraTargetDescriptor.width / 2;
            int height = Mathf.Max(16, m_RTSize);// renderingData.cameraData.cameraTargetDescriptor.height / 2;
            if (SystemInfo.IsFormatSupported(GraphicsFormat.R8_UNorm, FormatUsage.Render))
                m_Desc = new RenderTextureDescriptor(width, height, GraphicsFormat.R8_UNorm, 0);
            else
                m_Desc = new RenderTextureDescriptor(width, height, GraphicsFormat.R8G8B8A8_UNorm, 0);

            CheckBuffer();
        }
        //----------------------------------------------
        void CheckBuffer()
        {
            int width = Mathf.Max(16, m_RTSize);// renderingData.cameraData.cameraTargetDescriptor.width / 2;
            int height = Mathf.Max(16, m_RTSize);// renderingData.cameraData.cameraTargetDescriptor.height / 2;
            m_Desc.width = width;
            m_Desc.height = height;

            if (m_FogOfWarMask == null || m_FogOfWarMask.width != width || m_FogOfWarMask.height != height)
            {
                m_FogOfWarMask = RenderTexture.GetTemporary(m_Desc);
                m_FogOfWarMask.name = "ScreenFogOfMaskBuffer";
                m_FogOfWarMask.filterMode = m_FilterMode;
                m_FogOfWarMask.wrapMode = TextureWrapMode.Clamp;
                m_FogOfWarMask.useMipMap = true;
            }

            if (m_BlurIterations > 0)
            {
                if (m_tempBuffer0 == null || m_tempBuffer0.width != width || m_tempBuffer0.height != height)
                {
                    m_tempBuffer0 = RenderTexture.GetTemporary(m_Desc);
                    m_tempBuffer0.name = "ScreenFogOfWarTempBuffer0";
                    m_tempBuffer0.filterMode = m_FilterMode;
                    m_tempBuffer0.wrapMode = TextureWrapMode.Clamp;
                    m_tempBuffer0.useMipMap = true;
                }

                if (m_tempBuffer1 == null || m_tempBuffer1.width != width || m_tempBuffer1.height != height)
                {
                    m_tempBuffer1 = RenderTexture.GetTemporary(m_Desc);
                    m_tempBuffer1.name = "ScreenFogOfWarTempBuffer1";
                    m_tempBuffer1.filterMode = m_FilterMode;
                    m_tempBuffer1.wrapMode = TextureWrapMode.Clamp;
                    m_tempBuffer1.useMipMap = true;
                }
            }
        }
        //----------------------------------------------
        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            CommandBuffer cmd = CommandBufferPool.Get(m_ProfilerTag);

            CheckBuffer();

            cmd.SetRenderTarget(m_FogOfWarMask);
            cmd.SetViewport(new Rect(0, 0, m_Desc.width, m_Desc.height));
            cmd.ClearRenderTarget(true, true, Color.black);

            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            SortingCriteria sortingCriteria = renderingData.cameraData.defaultOpaqueSortFlags;
            DrawingSettings drawingSettings =
                CreateDrawingSettings(m_ShaderTagIdList, ref renderingData, sortingCriteria);

            using (new ProfilingScope(cmd, m_ProfilingSampler))
            {
                context.DrawRenderers(renderingData.cullResults, ref drawingSettings, ref m_FilteringSettings);
            }

            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            //blur
            if(m_BlurIterations>0)
            {
                cmd.Blit(m_FogOfWarMask, m_tempBuffer0);

                for (int i = 0; i < m_BlurIterations; i++)
                {
                    cmd.Blit(m_tempBuffer0, m_tempBuffer1, m_BlurMaterials[i], 0);
                    cmd.Blit(m_tempBuffer1, m_tempBuffer0, m_BlurMaterials[i], 1);
                }

                cmd.Blit(m_tempBuffer0, m_FogOfWarMask);
            }
            cmd.SetGlobalTexture(ScreenFogOfWarMaskTexProp, m_FogOfWarMask);

           // Blitter.BlitCameraTexture(cmd, ms_GrabCacheRT, renderingData.cameraData.renderer.cameraColorTargetHandle);

            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();
            CommandBufferPool.Release(cmd);
        }
        //----------------------------------------------
        public override void OnCameraCleanup(CommandBuffer cmd)
        {
            ClearBuffers();
        }
        //----------------------------------------------
        public void ClearBuffers()
        {
            if (m_FogOfWarMask != null)
            {
                RenderTexture.ReleaseTemporary(m_FogOfWarMask);
                m_FogOfWarMask = null;
            }
            if (m_tempBuffer0 != null)
            {
                RenderTexture.ReleaseTemporary(m_tempBuffer0);
                m_tempBuffer0 = null;
            }
            if (m_tempBuffer1 != null)
            {
                RenderTexture.ReleaseTemporary(m_tempBuffer1);
                m_tempBuffer1 = null;
            }
        }
    }
}