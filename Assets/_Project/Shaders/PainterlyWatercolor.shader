Shader "Custom/ITGI/PainterlyWatercolor"
{
    Properties
    {
        [MainTexture] _BaseMap("Watercolor Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Pigment Tint", Color) = (1, 1, 1, 1)
        _PaperGrainMap("Paper Grain Overlay", 2D) = "gray" {}
        _PaperStrength("Paper Grain Strength", Range(0, 0.6)) = 0.24
        _PaperScale("Paper Grain Scale", Float) = 3.0

        [Toggle] _UseWorldTriplanar("World-Space Triplanar UV", Float) = 0
        _WorldTiling("World UV Tiling", Float) = 0.22

        [Header(Soft Pigment Shading)]
        _LightTint("Warm Sun Tint", Color) = (1.06, 1.01, 0.92, 1)
        _ShadowColor("Watercolor Shadow Wash", Color) = (0.56, 0.55, 0.68, 1)
        _RampThreshold("Shading Threshold", Range(-0.5, 0.5)) = 0.08
        _RampSmoothness("Soft Pigment Blend", Range(0.05, 0.95)) = 0.42
        _PigmentPoolStrength("Pigment Pooling Strength", Range(0, 0.6)) = 0.28
        _BrushWarpStrength("Brush Terminator Wobble", Range(0, 0.35)) = 0.14
        _RimColor("Soft Paper Rim", Color) = (1.0, 0.97, 0.90, 1)
        _RimStrength("Rim Strength", Range(0, 0.5)) = 0.14

        [Header(Black Ink Outlines and Creases)]
        _InkColor("Black Ink Color", Color) = (0.118, 0.106, 0.094, 1)
        [Toggle] _OutlineEnabled("Enable Silhouette Outline", Float) = 1
        _OutlineWidth("Outline Width", Range(0.0, 0.08)) = 0.014
        _OutlineMinWidth("Min World Outline", Range(0.001, 0.05)) = 0.008
        _OutlineMaxWidth("Max World Outline", Range(0.01, 0.25)) = 0.055
        _OutlineSmoothNormal("Corner Bridge Blend", Range(0.0, 1.0)) = 0.85
        _OutlineJitter("Hand-Inked Line Wobble", Range(0.0, 0.25)) = 0.08
        _CreaseInkStrength("Edge Crease Ink Strength", Range(0.0, 1.0)) = 0.72
        _CreaseInkWidth("Edge Crease Ink Width (px)", Range(0.5, 4.0)) = 1.65
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        // =====================================================================
        // PASS 1: Stylized Painterly Watercolor Forward Lit + Ink Crease Lines
        // =====================================================================
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 rawUV : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
                float4 screenPos : TEXCOORD4;
                float fogFactor : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_PaperGrainMap);
            SAMPLER(sampler_PaperGrainMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _PaperStrength;
                float _PaperScale;
                float _UseWorldTriplanar;
                float _WorldTiling;
                half4 _LightTint;
                half4 _ShadowColor;
                half _RampThreshold;
                half _RampSmoothness;
                half _PigmentPoolStrength;
                half _BrushWarpStrength;
                half4 _RimColor;
                half _RimStrength;
                half4 _InkColor;
                float _OutlineEnabled;
                float _OutlineWidth;
                float _OutlineMinWidth;
                float _OutlineMaxWidth;
                float _OutlineSmoothNormal;
                float _OutlineJitter;
                half _CreaseInkStrength;
                float _CreaseInkWidth;
            CBUFFER_END

            half4 SampleTriplanar(TEXTURE2D_PARAM(tex, samp), float3 posWS, float3 normalWS, float tiling)
            {
                float3 blend = abs(normalWS);
                blend = pow(max(blend, 0.0001), 4.0);
                blend /= (blend.x + blend.y + blend.z);

                half4 cx = SAMPLE_TEXTURE2D(tex, samp, posWS.zy * tiling);
                half4 cy = SAMPLE_TEXTURE2D(tex, samp, posWS.xz * tiling);
                half4 cz = SAMPLE_TEXTURE2D(tex, samp, posWS.xy * tiling);
                return cx * blend.x + cy * blend.y + cz * blend.z;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.rawUV = input.uv;
                output.screenPos = ComputeScreenPos(posInputs.positionCS);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                // 1. Sample hand-painted watercolor albedo (triplanar for world structures, mesh UV for parts)
                half4 texCol = (_UseWorldTriplanar > 0.5)
                    ? SampleTriplanar(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), input.positionWS, normalWS, _WorldTiling)
                    : SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);

                half3 basePigment = texCol.rgb * _BaseColor.rgb;

                // 2. Sample watercolor paper grain (blend world grain + subtle screen paper texture)
                half worldGrain = SampleTriplanar(TEXTURE2D_ARGS(_PaperGrainMap, sampler_PaperGrainMap), input.positionWS, normalWS, 0.35 * _PaperScale).r;
                float2 screenUV = (input.screenPos.xy / max(input.screenPos.w, 0.0001)) * float2(3.2, 1.8) * (_PaperScale * 0.5);
                half screenGrain = SAMPLE_TEXTURE2D(_PaperGrainMap, sampler_PaperGrainMap, screenUV).r;
                half grain = lerp(worldGrain, screenGrain, 0.45);
                half grainCentered = (grain - 0.5) * 2.0;

                // Apply subtle toothy watercolor paper texture directly to pigment
                basePigment *= (1.0 + grainCentered * _PaperStrength);

                // 3. Soft Pigment Lighting + Watercolor Terminator Pooling
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half ndl = dot(normalWS, mainLight.direction);
                half brushPerturb = grainCentered * _BrushWarpStrength;
                half softLit = smoothstep(_RampThreshold - _RampSmoothness * 0.5, _RampThreshold + _RampSmoothness * 0.5, ndl + brushPerturb);
                half shadowAtten = lerp(0.28, 1.0, mainLight.shadowAttenuation * mainLight.distanceAttenuation);
                half combinedLight = softLit * shadowAtten;

                // Pigment pooling: darker, richer watercolor edge right along light/shadow transition
                half poolBand = exp(-pow((combinedLight - 0.45) * 4.2, 2.0));
                half3 pooledPigment = lerp(basePigment, basePigment * basePigment * 0.85, poolBand * _PigmentPoolStrength);

                // Blend warm sunlit wash and cool storybook shadow wash (no glossy plastic specular!)
                half3 litColor = pooledPigment * mainLight.color * _LightTint.rgb;
                half3 ambientSH = SampleSH(normalWS);
                half3 shadowTint = lerp(_ShadowColor.rgb, _ShadowColor.rgb * max(ambientSH, 0.55), 0.35);
                half3 shadowColor = pooledPigment * shadowTint;
                half3 finalColor = lerp(shadowColor, litColor, combinedLight);

                // Additional lights (e.g., vehicle headlights!)
                #ifdef _ADDITIONAL_LIGHTS
                uint lightCount = GetAdditionalLightsCount();
                for (uint li = 0u; li < lightCount; li++)
                {
                    Light addLight = GetAdditionalLight(li, input.positionWS);
                    half addNdl = saturate(dot(normalWS, addLight.direction) * 0.5 + 0.5);
                    finalColor += basePigment * addLight.color * (addLight.distanceAttenuation * addNdl * 0.65);
                }
                #endif

                // Soft warm paper-white rim highlight (hand-painted edge separation, matte feel)
                half ndv = saturate(dot(normalWS, viewDirWS));
                half rim = pow(1.0 - ndv, 3.2) * smoothstep(0.1, 0.7, combinedLight);
                finalColor = lerp(finalColor, _RimColor.rgb * max(basePigment, 0.35), rim * _RimStrength);

                // 4. Crisp Hand-Inked Edge Crease Lines along 90-degree faces (parts, beams, walls, buildings)
                if (_CreaseInkStrength > 0.01)
                {
                    float2 uv = frac(input.rawUV);
                    float2 distToEdge = min(uv, 1.0 - uv);
                    float2 fw = max(fwidth(input.rawUV), 0.00025);
                    float2 pxDist = distToEdge / fw;

                    // Organic ink pen width wobble
                    float inkWobble = 1.0 + grainCentered * 0.22;
                    float edgeDistPx = min(pxDist.x, pxDist.y);
                    half creaseMask = 1.0 - smoothstep(_CreaseInkWidth * 0.55 * inkWobble, _CreaseInkWidth * 1.15 * inkWobble, edgeDistPx);

                    // Fade crease ink gracefully at long distance to prevent aliasing noise
                    float camDist = length(_WorldSpaceCameraPos - input.positionWS);
                    half distFade = 1.0 - smoothstep(45.0, 140.0, camDist);
                    finalColor = lerp(finalColor, _InkColor.rgb, creaseMask * _CreaseInkStrength * distFade);
                }

                // 5. Storybook pastel atmospheric fog
                finalColor = MixFog(finalColor, input.fogFactor);
                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }

        // =====================================================================
        // PASS 2: Inverted-Hull Black Ink Silhouette Outline (Corner-Bridged)
        // =====================================================================
        Pass
        {
            Name "BlackInkOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float fogFactor : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _PaperStrength;
                float _PaperScale;
                float _UseWorldTriplanar;
                float _WorldTiling;
                half4 _LightTint;
                half4 _ShadowColor;
                half _RampThreshold;
                half _RampSmoothness;
                half _PigmentPoolStrength;
                half _BrushWarpStrength;
                half4 _RimColor;
                half _RimStrength;
                half4 _InkColor;
                float _OutlineEnabled;
                float _OutlineWidth;
                float _OutlineMinWidth;
                float _OutlineMaxWidth;
                float _OutlineSmoothNormal;
                float _OutlineJitter;
                half _CreaseInkStrength;
                float _CreaseInkWidth;
            CBUFFER_END

            Varyings vertOutline(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                if (_OutlineEnabled < 0.5 || _OutlineWidth <= 0.0001)
                {
                    output.positionCS = float4(0, 0, 0, 0);
                    output.fogFactor = 0;
                    return output;
                }

                // Bridge hard-edged cube corners seamlessly by blending object radial direction with normal
                float3 radialDir = length(input.positionOS.xyz) > 0.0001
                    ? normalize(input.positionOS.xyz)
                    : input.normalOS;
                float3 smoothNormalOS = normalize(lerp(input.normalOS, radialDir, _OutlineSmoothNormal));

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = normalize(TransformObjectToWorldNormal(smoothNormalOS));

                float camDist = length(_WorldSpaceCameraPos - posWS);
                float jitter = 1.0 + sin(dot(posWS, float3(12.7, 17.3, 9.1))) * _OutlineJitter;
                float worldExpand = clamp(camDist * _OutlineWidth * 0.22, _OutlineMinWidth, _OutlineMaxWidth) * jitter;

                // Fade outline cleanly in very far distance
                float farScale = 1.0 - smoothstep(140.0, 260.0, camDist);
                posWS += normWS * (worldExpand * farScale);

                output.positionCS = TransformWorldToHClip(posWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 fragOutline(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 col = MixFog(_InkColor.rgb, input.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        // =====================================================================
        // PASS 3: Shadow Caster
        // =====================================================================
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_TARGET
            {
                return 0;
            }
            ENDHLSL
        }

        // =====================================================================
        // PASS 4: Depth Only
        // =====================================================================
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthOnlyFragment(Varyings input) : SV_TARGET
            {
                return 0;
            }
            ENDHLSL
        }

        // =====================================================================
        // PASS 5: Depth Normals (for URP SSAO compatibility)
        // =====================================================================
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthNormalsVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 DepthNormalsFragment(Varyings input) : SV_TARGET
            {
                return half4(normalize(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
