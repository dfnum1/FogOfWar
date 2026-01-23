Shader "FogOfWar/ScreenMapAreaMap"
{
    Properties
    {
        _Tiling ("Tiling", Vector) = (1, 1, 1, 1)
        _Speed ("Speed", Vector) = (1, 1, 1, 1)
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Density ("Density", Float) = 1.0
        _NoiseAmount ("Noise Amount", Float) = 0.5
        _NoiseTex ("Noise Texture", 2D) = "white" {}
        _TwistCenter ("Twist Center (UV)", Vector) = (0.5, 0.5, 0, 0)
        _TwistStrength ("Twist Strength", Float) = 1.0
		
		_FlowNoiseTex("Flow Noise Tex", 2D) = "white" {}
		_AnimationStemX("Animation Stem X",Range(0,2)) = 0
		_AnimationStemY("Animation Stem Y",Range(0,2)) = 0
		_AnimStrength("AnimStrength", range(0,0.1)) = 0		
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 100
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            // 声明变量
            float4 _Tiling;
            float4 _Speed;
            float4 _Color;
            float _Density;
            float _NoiseAmount;
			float4 _TwistCenter;
            float _TwistStrength;
            fixed _AnimStrength;
            fixed _AnimationStemX;
            fixed _AnimationStemY;		

            UNITY_DECLARE_SCREENSPACE_TEXTURE(_CameraDepthTexture);


			sampler2D _ScreenMapAreaMaskTex;
            sampler2D _NoiseTex;
			sampler2D _FlowNoiseTex;
            float4 _NoiseTex_ST;
			float4	  _FlowNoiseTex_ST;
            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };
            
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 v0 : TEXCOORD0;
                float2 v1 : TEXCOORD1;
				float2 flowuv : TEXCOORD2;
                float4 screenPos : TEXCOORD3; // 新增
            };
            
            v2f vert (appdata v)
            {
                v2f o;
                float4 worldPos = mul(unity_ObjectToWorld, v.vertex);
                o.pos = mul(UNITY_MATRIX_VP, worldPos);
              //  o.v1 = v.uv;
                  // 扭曲UV
                float2 uv = v.uv;
                float2 dir = uv - _TwistCenter.xy;
                float dist = length(dir);
                float angle = _TwistStrength * dist * _Time.y;
                float s = sin(angle);
                float c = cos(angle);
                float2 twistedDir = float2(
                    dir.x * c - dir.y * s,
                    dir.x * s + dir.y * c
                );
                float2 twistedUV = _TwistCenter.xy + twistedDir;

                o.v1 = uv;

                // 计算随时间变化的噪声UV
                float time = _Time.y;
                 o.v0.xy = twistedUV * _Tiling.xy + _Speed.xy * time;
                 o.v0.zw = twistedUV * _Tiling.zw + _Speed.zw * time;
				 
				 o.flowuv = TRANSFORM_TEX(twistedUV, _NoiseTex);
                 o.screenPos = ComputeScreenPos(o.pos);
                return o;
            }
            
            fixed4 frag (v2f i) : SV_Target
            {
				float4 unlockMaskMap = tex2D(_ScreenMapAreaMaskTex, clamp(i.v1, 0, 1));
			//	return unlockMaskMap;
			
			
			    half4 offsetColor = tex2D(_FlowNoiseTex, i.flowuv + float2(_AnimationStemX * _Time.x, _AnimationStemY * _Time.y));
                half2 uv_offset = 0;
                uv_offset.x = (offsetColor.r - 1) * _AnimStrength;
                uv_offset.y = (offsetColor.g - 1) * _AnimStrength;
			
                // 采样噪声纹理
                float noise1 = tex2D(_NoiseTex, i.v0.xy+uv_offset).r;
                float noise2 = tex2D(_NoiseTex, i.v0.zw+uv_offset).r;
                // 计算噪声混合
                float noise = (noise1 + noise2 - 1.0) * _NoiseAmount + 1.0;
                noise = noise * _Density;
                noise = clamp(noise, 0.0, 1.0);
                float alpha = noise;
				float maskAlpha = smoothstep(0.5, 1, 1- unlockMaskMap.r);
				alpha *=maskAlpha;

                // --- 深度立体感 ---
                float2 screenUV = i.screenPos.xy / i.screenPos.w;
                float rawDepth = UNITY_SAMPLE_SCREENSPACE_TEXTURE(_CameraDepthTexture, screenUV).r;
                float linearDepth = Linear01Depth(rawDepth);
                float depthFade = 1.0 - smoothstep(0.2, 0.8, linearDepth);
               // alpha *= depthFade;

                return fixed4(_Color.rgb, alpha * _Color.a);
            }
            ENDCG
        }
    }
    FallBack Off
}
