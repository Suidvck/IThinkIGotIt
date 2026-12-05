Shader "Custom/ITGI/PainterlyGhost"
{
    Properties
    {
        _BaseColor("Watercolor Wash Color", Color) = (0.96, 0.82, 0.34, 0.46)
        _InkColor("Ink Edge Color", Color) = (0.12, 0.11, 0.09, 0.92)
        _EdgeWidth("Ink Edge Width (px)", Range(0.5, 4.0)) = 2.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "GhostForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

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
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _InkColor;
                float _EdgeWidth;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs pi = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = pi.positionCS;
                o.positionWS = pi.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = input.uv;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = frac(input.uv);
                float2 d = min(uv, 1.0 - uv);
                float2 fw = max(fwidth(input.uv), 0.0003);
                float edgePx = min(d.x / fw.x, d.y / fw.y);
                half inkMask = 1.0 - smoothstep(_EdgeWidth * 0.5, _EdgeWidth * 1.15, edgePx);

                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                half fresnel = pow(1.0 - saturate(dot(normalize(input.normalWS), viewDir)), 2.2);

                half3 col = lerp(_BaseColor.rgb, _InkColor.rgb, saturate(inkMask + fresnel * 0.45));
                half alpha = lerp(_BaseColor.a, _InkColor.a, saturate(inkMask + fresnel * 0.35));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
