Shader "Nightfall/VolumetricCone"
{
    Properties
    {
        _Color ("Beam Color", Color) = (0.95, 0.92, 0.82, 0.085)
        _FadePower ("Edge Fade", Range(0.5, 5.0)) = 2.1
        _LengthFade ("Length Fade", Range(0.5, 4.0)) = 1.6
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+50" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Back

        Pass
        {
            Name "FlashlightCone"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _FadePower;
                float _LengthFade;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = pos.positionCS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceViewDir(pos.positionWS);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float ndotv = abs(dot(normalize(IN.normalWS), normalize(IN.viewDirWS)));
                float edge = pow(saturate(ndotv), _FadePower);
                float along = pow(saturate(1.0 - IN.uv.y), _LengthFade);
                float alpha = _Color.a * edge * along;
                return half4(_Color.rgb * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
