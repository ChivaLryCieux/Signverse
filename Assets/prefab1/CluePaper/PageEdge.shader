// Tunic-style page: solid paper color, alpha-torn silhouette, soft edge glow.
Shader "Page/EdgeFlow"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Torn Alpha (RGBA)", 2D) = "white" {}
        _Color ("Paper Color", Color) = (0.98, 0.96, 0.90, 1)
        _PaperIntensity ("Paper HDR Intensity", Range(0, 8)) = 2.0
        [HDR] _EdgeColor ("Edge Color A", Color) = (0.72, 0.66, 1.0, 1)
        [HDR] _EdgeColor2 ("Edge Color B", Color) = (1.0, 0.92, 1.15, 1)
        _EdgeIntensity ("Edge Intensity", Range(0, 4)) = 0.55
        _EdgeWidth ("Edge Width (pixels)", Range(1, 40)) = 20
        _EdgeBleed ("Edge Bleed", Range(0, 1)) = 0.05
        _FlowSpeed ("Flow Speed", Range(-2, 2)) = 0.22
        _FlowTiling ("Flow Tiling", Range(0.1, 6)) = 1.0
        _FlowSharpness ("Flow Sharpness", Range(1, 6)) = 2.0
        _AlphaCutoff ("Alpha Cutoff", Range(0, 1)) = 0.32
    }

    CustomEditor "PageEdgeGUI"

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "TunicPage"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite On
            ZTest LEqual
            Cull Off
            Blend Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex PageVertex
            #pragma fragment PageFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _EdgeColor;
                float4 _EdgeColor2;
                float  _PaperIntensity;
                float  _EdgeIntensity;
                float  _EdgeWidth;
                float  _EdgeBleed;
                float  _FlowSpeed;
                float  _FlowTiling;
                float  _FlowSharpness;
                float  _AlphaCutoff;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings PageVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float SampleAlpha(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a;
            }

            half4 PageFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float2 uv = input.uv;
                half4 page = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                clip(page.a - _AlphaCutoff);

                float2 texel = _MainTex_TexelSize.xy * max(_EdgeWidth, 1.0);
                float minA = 1.0;
                minA = min(minA, SampleAlpha(uv + float2( texel.x, 0)));
                minA = min(minA, SampleAlpha(uv + float2(-texel.x, 0)));
                minA = min(minA, SampleAlpha(uv + float2(0,  texel.y)));
                minA = min(minA, SampleAlpha(uv + float2(0, -texel.y)));
                minA = min(minA, SampleAlpha(uv + float2( texel.x,  texel.y)));
                minA = min(minA, SampleAlpha(uv + float2(-texel.x,  texel.y)));
                minA = min(minA, SampleAlpha(uv + float2( texel.x, -texel.y)));
                minA = min(minA, SampleAlpha(uv + float2(-texel.x, -texel.y)));
                float edge = saturate(1.0 - minA);

                float flowPhase = ((uv.x * 0.8 + uv.y * 1.1) * _FlowTiling
                                 - _Time.y * _FlowSpeed) * 6.2831853;
                float flow = 0.5 + 0.5 * sin(flowPhase);
                flow = pow(flow, max(_FlowSharpness, 1.0));

                half3 edgeColor = lerp(_EdgeColor.rgb, _EdgeColor2.rgb, flow * 0.5);
                half3 paper = _Color.rgb * _PaperIntensity;
                half3 edgeGlow = edgeColor * _EdgeIntensity * edge * (0.65 + 0.35 * flow);
                half3 bleed = _Color.rgb * edge * _EdgeBleed;

                return half4(paper + edgeGlow + bleed, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
