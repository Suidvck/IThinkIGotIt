Shader "Custom/ITGI/StorybookSkybox"
{
    Properties
    {
        _ZenithColor("Sky Zenith Watercolor", Color) = (0.46, 0.68, 0.84, 1)
        _MidSkyColor("Sky Mid Pastel", Color) = (0.72, 0.86, 0.93, 1)
        _HorizonColor("Warm Cream Horizon", Color) = (0.98, 0.94, 0.84, 1)
        _GroundColor("Soft Meadow Ground Mist", Color) = (0.74, 0.80, 0.68, 1)
        _CloudColor("Painted Cloud Cream", Color) = (0.99, 0.97, 0.92, 1)
        _CloudShadowColor("Cloud Lavender Edge", Color) = (0.78, 0.82, 0.88, 1)
        _SunColor("Storybook Warm Sun", Color) = (1.0, 0.95, 0.78, 1)
        _PaperGrainMap("Paper Grain", 2D) = "gray" {}
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS : TEXCOORD0;
            };

            TEXTURE2D(_PaperGrainMap);
            SAMPLER(sampler_PaperGrainMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _MidSkyColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                half4 _CloudColor;
                half4 _CloudShadowColor;
                half4 _SunColor;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += a * ValueNoise(p);
                    p = p * 2.04 + float2(13.1, 7.7);
                    a *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dirWS = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.dirWS);
                half y = dir.y;

                // Soft pastel sky gradient
                half3 sky = lerp(_HorizonColor.rgb, _MidSkyColor.rgb, smoothstep(0.0, 0.28, y));
                sky = lerp(sky, _ZenithColor.rgb, smoothstep(0.22, 0.85, y));
                sky = lerp(_GroundColor.rgb, sky, smoothstep(-0.18, 0.04, y));

                // Painterly clouds on upper hemisphere
                if (y > 0.02)
                {
                    float2 cloudUV = dir.xz / (y + 0.22) * 1.15 + float2(_Time.y * 0.008, 0.0);
                    float n = Fbm(cloudUV);
                    float cloudMask = smoothstep(0.47, 0.72, n) * smoothstep(0.02, 0.22, y);
                    float edgeWash = smoothstep(0.42, 0.54, n) * (1.0 - smoothstep(0.54, 0.70, n)) * smoothstep(0.02, 0.22, y);
                    sky = lerp(sky, _CloudShadowColor.rgb, edgeWash * 0.45);
                    sky = lerp(sky, _CloudColor.rgb, cloudMask * 0.82);
                }

                // Warm storybook sun disc + soft halo
                Light mainLight = GetMainLight();
                float3 sunDir = length(mainLight.direction) > 0.001
                    ? normalize(mainLight.direction)
                    : normalize(float3(0.45, 0.72, 0.35));
                half sunDot = saturate(dot(dir, sunDir));
                half sunHalo = pow(sunDot, 12.0) * 0.35;
                half sunDisc = smoothstep(0.994, 0.998, sunDot);
                sky += _SunColor.rgb * (sunHalo + sunDisc * 0.75);

                // Subtle seamless cold-press watercolor paper wash over sky
                float2 paperUV = (dir.xz / (abs(dir.y) + 0.85)) * 1.35 + float2(0.5, 0.5);
                half grain = SAMPLE_TEXTURE2D(_PaperGrainMap, sampler_PaperGrainMap, paperUV).r;
                sky *= (0.95 + grain * 0.10);

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
