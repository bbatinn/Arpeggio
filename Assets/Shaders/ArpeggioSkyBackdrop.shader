Shader "Arpeggio/SkyBackdrop"
{
    Properties
    {
        _TopColor("Zenith Color", Color) = (0.44, 0.52, 0.82, 1)
        _MidColor("Mid Sky Color", Color) = (0.86, 0.66, 0.78, 1)
        _HorizonColor("Horizon Glow Color", Color) = (1.0, 0.90, 0.82, 1)
        _SunColor("Sun / Moon Glow Color", Color) = (1.0, 0.95, 0.80, 1)
        _SunPos("Sun Screen UV (XY) & Size (Z)", Vector) = (0.72, 0.68, 0.08, 0)
        _CloudSpeed("Cloud Drift Speed", Float) = 0.018
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Background"
        }

        ZWrite On

        Pass
        {
            Name "SkyBackdrop"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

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
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _MidColor;
                half4 _HorizonColor;
                half4 _SunColor;
                float4 _SunPos;
                float _CloudSpeed;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float SoftNoise(float2 uv)
            {
                float2 i = floor(uv);
                float2 f = frac(uv);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float v = saturate(input.uv.y);
                half3 sky = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.05h, 0.52h, (half)v));
                sky = lerp(sky, _TopColor.rgb, smoothstep(0.45h, 0.98h, (half)v));

                // Luminous Sun / Moon disc + soft halo
                float2 dVec = input.uv - _SunPos.xy;
                dVec.x *= 1.8;
                float dist = length(dVec);
                half sunDisc = 1.0h - smoothstep((half)_SunPos.z * 0.45h, (half)_SunPos.z * 0.55h, (half)dist);
                half sunHalo = exp(-dist * 7.5) * 0.45;
                sky += _SunColor.rgb * (sunDisc * 0.85h + sunHalo);

                // Soft drifting painted clouds
                float2 cloudUv = float2(input.uv.x * 5.0 + _Time.y * _CloudSpeed, input.uv.y * 2.8);
                float c1 = SoftNoise(cloudUv);
                float c2 = SoftNoise(cloudUv * 2.1 + float2(3.7, 1.2));
                half cloudMask = smoothstep(0.54h, 0.82h, (half)(c1 * 0.65 + c2 * 0.35));
                half cloudHeightMask = smoothstep(0.22h, 0.48h, (half)v) * (1.0h - smoothstep(0.75h, 0.96h, (half)v));
                sky = lerp(sky, lerp(_HorizonColor.rgb, half3(1, 1, 1), 0.55h), cloudMask * cloudHeightMask * 0.35h);

                return half4(sky, 1.0h);
            }
            ENDHLSL
        }
    }
}
