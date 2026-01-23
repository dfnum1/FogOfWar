/********************************************************************
生成日期:	01:23:2026
类    名: 	ScreenFogOfWarFeature
作    者:	HappLI
描    述:	基于屏幕空间战争迷雾
*********************************************************************/
using UnityEngine;
using UnityEngine.Rendering.Universal;
using System;
namespace GameApp.URP
{
    public class ScreenFogOfWarFeature : ScriptableRendererFeature
    {
        [System.Serializable]
        public class Settings
        {
            public RenderPassEvent Event = RenderPassEvent.AfterRenderingOpaques;

            public LayerMask layerMask = -1;

            public FilterMode filterMode = FilterMode.Bilinear;

            public int rtSize = 512;
            public string shaderTag = "FogOfWarMask";

            [Range(0, 20)]
            public float blurStrength = 5;


            // Blur iterations - larger number means more blur.
            [Range(0, 8)]
            public int gaussianIterations = 3;
        }
        //----------------------------------------------
        private static short ms_bActivRef = 0;
        //----------------------------------------------
        public Settings settings = new Settings();
        ScreenFogOfWarPass m_RenderFogAreaMaskPass;
        static ScreenFogOfWarFeature ms_pInstance = null;
        //----------------------------------------------
        public override void Create()
        {
            ms_pInstance = this;
            m_RenderFogAreaMaskPass = new ScreenFogOfWarPass(settings.Event, "ScreenFogOfWar",
                settings.layerMask, settings.filterMode, settings.rtSize, settings.shaderTag, settings.blurStrength,
                settings.gaussianIterations);
        }
        //----------------------------------------------
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (ms_bActivRef <= 0)
                return;
            Camera camera = renderingData.cameraData.camera;
            if (camera.cameraType == CameraType.Game || camera.cameraType == CameraType.SceneView)
            {
                renderer.EnqueuePass(m_RenderFogAreaMaskPass);
            }
        }
        //----------------------------------------------
        void Clear()
        {
            m_RenderFogAreaMaskPass.ClearBuffers();
        }
        //----------------------------------------------
        public static void EnableScreenFogOfWar(bool bEnable)
        {
            if (bEnable)
            {
                ms_bActivRef++;
            }
            else
            {
                ms_bActivRef--;
                if (ms_bActivRef < 0)
                {
                    ms_bActivRef = 0;
                }
            }
            if (ms_pInstance != null && ms_bActivRef<=0) ms_pInstance.Clear();
        }
    }
}
