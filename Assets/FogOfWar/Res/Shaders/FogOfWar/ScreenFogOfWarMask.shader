Shader "FogOfWar/ScreenFogOfWarMask"
{
    Properties
    {
    }
    SubShader
    {
        Tags{"RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True"}
        LOD 300
        Pass
        {   
            Name "FogOfWarMask"
            Tags { "LightMode" = "FogOfWarMask" }
			ZWrite Off
			ZTest On
			Cull Off
			ZClip Off
			ColorMask r
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma prefer_hlslcc gles
           // #pragma exclude_renderers d3d11_9x

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
           
            TEXTURE2D_X_FLOAT(_CameraDepthTexture);
            SAMPLER(sampler_CameraDepthTexture);
			
			CBUFFER_START(UnityPerMaterial)
			CBUFFER_END

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
				float4 screenPos        : TEXCOORD0;
            };
            
            
            v2f vert (appdata v)
            {
                v2f o;

                float4 cPos = TransformObjectToHClip(v.vertex.xyz);
                o.vertex = cPos;
				
				o.screenPos =  ComputeScreenPos(cPos);
                return o;
            }
            
            float4 frag (v2f i) : SV_Target
            {
                float2 screenUV = i.screenPos.xy / i.screenPos.w;
                float rawDepth = SAMPLE_TEXTURE2D_X(_CameraDepthTexture, sampler_CameraDepthTexture, screenUV).r;
                float linearDepth = Linear01Depth(rawDepth, _ZBufferParams);
                float mask = linearDepth;

                // 数学方式：rawDepth为0时mask为1，否则为原mask
                mask = lerp(mask, 1.0, step(rawDepth, 1e-6));

                return float4(mask, 0, 0, 1);
            }
            ENDHLSL
        }
    }
	SubShader
    {
        Tags{"RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True"}
        LOD 100
        Pass
        {   
            Name "FogOfWarMask"
            Tags { "LightMode" = "FogOfWarMask" }
			ZWrite Off
			ZTest On
			Cull Off
			ZClip Off
			ColorMask r
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma prefer_hlslcc gles
           // #pragma exclude_renderers d3d11_9x

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
           
            
			CBUFFER_START(UnityPerMaterial)
			CBUFFER_END

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
            };
            
            
            v2f vert (appdata v)
            {
                v2f o;

                float4 cPos = TransformObjectToHClip(v.vertex.xyz);
                o.vertex = cPos;
                return o;
            }
            
            float4 frag (v2f i) : SV_Target
            {
                return float4(1, 0, 0, 1);
            }
            ENDHLSL
        }
    }	
	Fallback off
}
