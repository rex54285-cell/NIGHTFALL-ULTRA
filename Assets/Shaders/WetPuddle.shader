Shader "Nightfall/WetPuddle"
{
    Properties
    {
        _BaseColor ("Tint Color", Color) = (0.04, 0.055, 0.075, 0.86)
        _RippleTex ("Ripple Normal", 2D) = "bump" {}
        _RippleScale ("Ripple Scale", Float) = 2.0
        _RippleSpeed ("Ripple Speed", Float) = 0.65
        _Smoothness ("Wet Smoothness", Range(0.5, 1.0)) = 0.96
        _FresnelPower ("Fresnel Power", Range(1.0, 8.0)) = 4.2
        _SkyReflectColor ("Sky Reflection Tint", Color) = (0.28, 0.36, 0.50, 1.0)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        LOD 200
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            Name "ForwardPuddle"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float fogCoord : TEXCOORD2;
            };

            TEXTURE2D(_RippleTex);
            SAMPLER(sampler_RippleTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _SkyReflectColor;
                float _RippleScale;
                float _RippleSpeed;
                float _Smoothness;
                float _FresnelPower;
            CBUFFER_END

            // Simple animated raindrop ring interference
            float2 RainRipples(float2 uv, float t)
            {
                float2 cell = floor(uv);
                float2 local = frac(uv) - 0.5;
                float h = frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
                float phase = frac(t + h);
                float dist = length(local);
                float ring = sin((dist - phase * 0.48) * 52.0) * exp(-abs(dist - phase * 0.48) * 26.0) * (1.0 - phase);
                float2 dir = dist > 0.001 ? local / dist : float2(0.0, 0.0);
                return dir * ring * 0.16;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.uv = IN.uv;
                OUT.fogCoord = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 wuv = IN.positionWS.xz * 0.45 * _RippleScale;
                float2 rip = RainRipples(wuv, _Time.y * _RippleSpeed) + RainRipples(wuv * 1.7 + 3.1, _Time.y * _RippleSpeed * 1.27);
                float2 nuv = wuv * 0.5 + float2(_Time.y * 0.02, _Time.y * 0.015);
                half3 tnorm = UnpackNormal(SAMPLE_TEXTURE2D(_RippleTex, sampler_RippleTex, nuv));
                float3 N = normalize(float3(tnorm.x * 0.18 + rip.x, 1.0, tnorm.y * 0.18 + rip.y));
                float3 V = normalize(GetCameraPositionWS() - IN.positionWS);
                float ndotv = saturate(dot(N, V));
                float fresnel = pow(1.0 - ndotv, _FresnelPower);

                Light mainLight = GetMainLight();
                float3 H = normalize(mainLight.direction + V);
                float spec = pow(saturate(dot(N, H)), lerp(32.0, 256.0, _Smoothness)) * 1.35;

                // Soft circular puddle edge fade from UVs
                float radial = length(IN.uv - 0.5) * 2.0;
                float edgeMask = saturate(1.0 - smoothstep(0.62, 0.98, radial));

                float3 col = lerp(_BaseColor.rgb, _SkyReflectColor.rgb, fresnel * 0.85) + mainLight.color * spec;
                col = MixFog(col, IN.fogCoord);
                return half4(col, _BaseColor.a * edgeMask * (0.65 + 0.35 * fresnel));
            }
            ENDHLSL
        }
    }
}
