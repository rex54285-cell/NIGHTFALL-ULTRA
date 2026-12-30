Shader "Nightfall/HorrorFogCard"
{
    Properties
    {
        _MainTex ("Fog Sprite", 2D) = "white" {}
        _Color ("Fog Color", Color) = (0.14, 0.17, 0.22, 0.22)
        _DriftSpeed ("Drift Speed", Float) = 0.035
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "FogCard"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _DriftSpeed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 shift = float2(_Time.y * _DriftSpeed, sin(_Time.y * 0.2 + IN.uv.x * 3.0) * 0.02);
                half4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half4 b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, frac(IN.uv * 0.8 + shift));
                half alpha = a.a * (0.55 + 0.45 * b.a) * _Color.a * IN.color.a;
                return half4(_Color.rgb * IN.color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
