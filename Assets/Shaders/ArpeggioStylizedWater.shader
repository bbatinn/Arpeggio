Shader "Arpeggio/StylizedWater"
{
    Properties
    {
        _ShallowColor("Shallow Color", Color) = (0.35, 0.86, 0.96, 0.72)
        _DeepColor("Deep Color", Color) = (0.12, 0.42, 0.74, 0.85)
        _FoamColor("Foam & Shimmer Color", Color) = (0.95, 0.99, 1.0, 0.9)
        _WaveSpeed("Wave Speed", Float) = 1.6
        _WaveHeight("Wave Height", Float) = 0.08
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            Name "StylizedWater"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float fogCoord : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float _WaveSpeed;
                float _WaveHeight;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 pos = input.positionOS.xyz;
                float3 worldApprox = TransformObjectToWorld(pos);
                pos.y += sin(worldApprox.x * 1.4 + _Time.y * _WaveSpeed) * _WaveHeight;
                pos.y += cos(worldApprox.z * 1.9 - _Time.y * _WaveSpeed * 0.8) * (_WaveHeight * 0.5);

                VertexPositionInputs posInputs = GetVertexPositionInputs(pos);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.uv = input.uv;
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float waveA = sin(input.positionWS.x * 1.8 - t * 1.5 + sin(input.positionWS.z * 1.2) * 1.5);
                float waveB = cos(input.positionWS.x * 3.1 + input.positionWS.z * 2.2 + t * 1.1);
                half shimmer = smoothstep(0.55h, 0.95h, (half)(waveA * 0.5 + waveB * 0.5));

                half edgeFoam = smoothstep(0.42h, 0.50h, abs((half)input.uv.y - 0.5h));
                half4 baseCol = lerp(_DeepColor, _ShallowColor, saturate((half)input.uv.y * 0.85h + 0.15h));
                half3 finalRgb = lerp(baseCol.rgb, _FoamColor.rgb, saturate(shimmer * 0.65h + edgeFoam * 0.55h));
                half alpha = saturate(baseCol.a + shimmer * 0.15h);

                finalRgb = MixFog(finalRgb, input.fogCoord);
                return half4(finalRgb, alpha);
            }
            ENDHLSL
        }
    }
}
