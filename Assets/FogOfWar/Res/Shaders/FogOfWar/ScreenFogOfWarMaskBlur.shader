//lelefong's version , move to urp

Shader "Hidden/FogOfWar/ScreenFogOfWarMaskBlur"
{
    
	Properties
    {
        _MainTex ("Texture", 2D) = "white"
	    [HideInInspector]_BlurStrength("BlurStrength", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Opaque" "RenderPipeline" = "UniversalPipeline"
        }

        HLSLINCLUDE

        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        struct Attributes
        {
            float4 positionOS : POSITION;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionHCS : SV_POSITION;
            float2 uv[5]: TEXCOORD0;
        };

        TEXTURE2D(_MainTex);

        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
	        float4 _MainTex_TexelSize;
	        float4 _MainTex_ST;

	        float _BlurStrength;
        CBUFFER_END
        
        Varyings vertBlurVertical(Attributes IN)
        {
            Varyings OUT;
            OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
            half2 uv = IN.uv;
			
			OUT.uv[0] = uv;
			OUT.uv[1] = uv + float2(0.0, _MainTex_TexelSize.y * 1.0) * _BlurStrength;
			OUT.uv[2] = uv - float2(0.0, _MainTex_TexelSize.y * 1.0) * _BlurStrength;
			OUT.uv[3] = uv + float2(0.0, _MainTex_TexelSize.y * 2.0) * _BlurStrength;
			OUT.uv[4] = uv - float2(0.0, _MainTex_TexelSize.y * 2.0) * _BlurStrength;

            return OUT;
        }

        Varyings vertBlurHorizontal(Attributes IN)
        {
            Varyings OUT;
            OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
            half2 uv = IN.uv;
			
			OUT.uv[0] = uv;
			OUT.uv[1] = uv + float2(_MainTex_TexelSize.x * 1.0, 0.0) * _BlurStrength;
			OUT.uv[2] = uv - float2(_MainTex_TexelSize.x * 1.0, 0.0) * _BlurStrength;
			OUT.uv[3] = uv + float2(_MainTex_TexelSize.x * 2.0, 0.0) * _BlurStrength;
			OUT.uv[4] = uv - float2(_MainTex_TexelSize.x * 2.0, 0.0) * _BlurStrength;

            return OUT;
        }

        half4 fragBlur(Varyings IN) : SV_TARGET
        {
        	float weight[3] = {0.4026, 0.2442, 0.0545};
		
			half3 sum = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv[0]).rgb * weight[0];
			
			for (int it = 1; it < 3; it++)
			{
				sum += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv[it*2-1]).rgb * weight[it];
				sum += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv[it*2]).rgb * weight[it];
			}
			
			return half4(sum, 1.0);
		}
		    
        
        ENDHLSL

        Pass
        {
            Name "VERTICAL GAUSSIAN BLUR"

            HLSLPROGRAM
			#pragma vertex vertBlurVertical  
			#pragma fragment fragBlur
            ENDHLSL
        }

        Pass
        {
            Name "HORIZONTAL GAUSSIAN BLUR"

            HLSLPROGRAM
			#pragma vertex vertBlurHorizontal  
			#pragma fragment fragBlur
			  
            ENDHLSL
        }
    }
}