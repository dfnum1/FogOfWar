Shader "FogOfWar/ScreenFogOfWarMap"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
    }
    
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        LOD 100

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            ZTest Off
            ZWrite Off
        	Blend SrcAlpha OneMinusSrcAlpha
			Cull Off
            
            HLSLPROGRAM
            #pragma prefer_hlslcc gles
            
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			
            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
				float4 _Color;
            CBUFFER_END
            
			TEXTURE2D(_ScreenFogOfWarMaskTex); SAMPLER(sampler_ScreenFogOfWarMaskTex);
			
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
				
				float3 worldPos = TransformObjectToWorld(IN.vertex.xyz);
				OUT.positionHCS = TransformWorldToHClip(worldPos);
				OUT.uv = IN.uv;
				return OUT;
            }
            
            half4 frag(Varyings IN, half facing : VFACE) : SV_Target
		{
			float4 unlockMaskMap = SAMPLE_TEXTURE2D(_ScreenFogOfWarMaskTex, sampler_ScreenFogOfWarMaskTex, clamp(IN.uv, 0, 1));
			//return unlockMaskMap;
                // 直接使用遮罩值，确保高处更清晰，低处更模糊
                float alpha = 1.0 - unlockMaskMap.r;
                // 使用更平滑的过渡
                alpha = smoothstep(0.3, 0.8, alpha);
                return half4(_Color.rgb, _Color.a*alpha);
		}
            ENDHLSL
        }
    }
}