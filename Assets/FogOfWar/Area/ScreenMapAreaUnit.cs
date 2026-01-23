/********************************************************************
生成日期:	01:23:2026
类    名: 	ScreenMapAreaMask
作    者:	HappLI
描    述:	基于屏幕空间的地图区域圈层表现
*********************************************************************/
using UnityEngine;

namespace OpenScripts.GameApp.Map
{
    public class ScreenMapAreaUnit : MonoBehaviour
    {
        public MeshFilter meshFilter;
        OpenScripts.GameApp.Map.ScreenMapAreaMask m_pMapAreaMask;
        public float BlurStrength = 5.0f;
        public int BlurIterations = 3;
        //----------------------------------------------
        private void Awake()
        {
            m_pMapAreaMask = WorldMaskManager.GetScreemMapArea();
            if (m_pMapAreaMask == null)
            {
                m_pMapAreaMask = new OpenScripts.GameApp.Map.ScreenMapAreaMask();
                m_pMapAreaMask.Init();
            }
            if(meshFilter == null) meshFilter = GetComponent<MeshFilter>();
            if(meshFilter == null) meshFilter = gameObject.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = m_pMapAreaMask.GetAreaMesh();
        }
        //----------------------------------------------
        private void OnDestroy()
        {
            m_pMapAreaMask.Destroy();
        }
        //----------------------------------------------
        public void Update()
        {
            m_pMapAreaMask.SetBlurParams(BlurIterations, BlurStrength);
            m_pMapAreaMask.SetMaskArea(transform.worldToLocalMatrix);
        }
    }
}