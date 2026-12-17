// Water caustic decal for URP Screen Space decals.
// Projects a flowing, distorted cellular caustic pattern onto opaque surfaces.
Shader "Decal/WaterCaustic"
{
    Properties
    {
        [NoScaleOffset] _CausticTex ("Caustic Pattern", 2D) = "black" {}
        [NoScaleOffset] _FlowTex ("Flow Noise (RG)", 2D) = "gray" {}

        [Header(Colors)]
        [HDR] _ColorA ("Color A (Deep)", Color) = (0.0, 0.08, 0.03, 1)
        [HDR] _ColorB ("Color B (Mid)", Color) = (0.0, 1.2, 0.35, 1)
        [HDR] _ColorC ("Color C (Hot)", Color) = (1.7, 1.4, 0.18, 1)

        [Header(Shape)]
        _Intensity ("Intensity", Range(0, 8)) = 1.2
        _TextureTiling ("Texture Tiling", Range(0.1, 16)) = 1.0
        _UVScale ("Pattern Scale", Range(0.1, 8)) = 1.0
        _Distortion ("Distortion", Range(0, 0.5)) = 0.055
        _FlowScale ("Flow Scale", Range(0.1, 4)) = 1.0
        _FlowSpeed ("Flow Speed", Range(0, 3)) = 0.32
        _Contrast ("Contrast", Range(0.5, 6)) = 2.2
        _Softness ("Softness", Range(0, 1)) = 0.25
        _Chromatic ("Chromatic Split", Range(0, 1)) = 0.2
        _GroundY ("Ground World Y", Float) = 0
        _HeightRange ("Ground Height Range", Range(0.05, 10)) = 1.8
        _HeightFade ("Height Fade (1 = only near ground)", Range(0, 5)) = 1.6
        _EdgeFade ("Projector Edge Fade", Range(0, 0.5)) = 0.08
        _Opacity ("Opacity", Range(0, 1)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "DecalScreenSpaceProjector"
            Tags { "LightMode" = "DecalScreenSpaceProjector" }

            Blend SrcAlpha One
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DecalVertex
            #pragma fragment DecalFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ColorA;
                float4 _ColorB;
                float4 _ColorC;
                float  _Intensity;
                float  _TextureTiling;
                float  _UVScale;
                float  _Distortion;
                float  _FlowScale;
                float  _FlowSpeed;
                float  _Contrast;
                float  _Softness;
                float  _Chromatic;
                float  _GroundY;
                float  _HeightRange;
                float  _HeightFade;
                float  _EdgeFade;
                float  _Opacity;
            CBUFFER_END

            TEXTURE2D(_CausticTex);
            SAMPLER(sampler_CausticTex);
            TEXTURE2D(_FlowTex);
            SAMPLER(sampler_FlowTex);

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 screenPos  : TEXCOORD0;
            };

            Varyings DecalVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.screenPos = ComputeScreenPos(output.positionCS);
                return output;
            }

            half4 DecalFragment(Varyings input) : SV_Target
            {
                float2 screenUV = input.screenPos.xy / input.screenPos.w;
                float rawDepth = SampleSceneDepth(screenUV);
                float3 worldPos = ComputeWorldSpacePosition(screenUV, rawDepth, UNITY_MATRIX_I_VP);

                // URP decal projector space; y is flipped to match the projector mesh
                float3 positionDS = TransformWorldToObject(worldPos);
                positionDS.y = -positionDS.y;

                float clipValue = 0.5 - max(max(abs(positionDS.x), abs(positionDS.y)), abs(positionDS.z));
                clip(clipValue);

                float2 uv = positionDS.xz + 0.5;

                // Tunic's water reflection is strongest near the water/ground line and
                // fades toward the ceiling. Use world Y so the falloff is independent
                // of how the projector is rotated.
                float height01 = saturate((worldPos.y - _GroundY) / max(_HeightRange, 0.001));
                float heightMask = pow(1.0 - height01, max(_HeightFade, 0.01));

                // Texture tiling is independent from the flow/pattern shaping:
                // Pattern Scale is the old multiplier, Texture Tiling repeats the
                // caustic texture across the projector UVs.
                float2 tiledUV = uv * _TextureTiling;

                // Flow distortion
                float2 flow = SAMPLE_TEXTURE2D(_FlowTex, sampler_FlowTex, tiledUV * _FlowScale + _Time.y * _FlowSpeed * 0.08).rg * 2.0 - 1.0;
                float2 cuv = tiledUV * _UVScale + flow * _Distortion;

                float t = _Time.y * _FlowSpeed;
                float2 split = float2(_Chromatic * 0.018, 0.0);
                float c1 = SAMPLE_TEXTURE2D(_CausticTex, sampler_CausticTex, cuv + split + float2(t * 0.031, t * 0.017)).r;
                float c2 = SAMPLE_TEXTURE2D(_CausticTex, sampler_CausticTex, cuv - split + float2(-t * 0.021, t * 0.041)).r;

                // Blend two differently-moving caustic layers so the pattern reads as
                // a moving water reflection instead of one static cell network.
                float caustic = saturate(c1 * 0.72 + c2 * 0.55 + c1 * c2 * 0.45);
                float macro = SAMPLE_TEXTURE2D(_CausticTex, sampler_CausticTex,
                    tiledUV * 0.23 + float2(t * 0.009, -t * 0.006)).r;
                caustic *= lerp(0.5, 1.2, macro);
                caustic = pow(caustic, max(_Contrast, 0.5));

                // Soften the caustic filament a little
                caustic = lerp(caustic, caustic * caustic, _Softness);

                float edgeFade = smoothstep(0.0, max(_EdgeFade, 0.001), clipValue);
                // Additive decals are multiplied by alpha, so keep even the soft
                // caustic tails visible instead of letting them disappear.
                float alpha = saturate(pow(caustic, 0.62) * _Opacity * edgeFade * heightMask);

                // Three-stop palette: dark red shadow, green caustic, pale cyan highlight.
                float3 col = lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(0.0, 0.5, c1));
                col = lerp(col, _ColorC.rgb, smoothstep(0.45, 0.95, c2));

                // Slight channel split, like the chromatic fringing in Tunic's water light.
                col.r *= lerp(0.72, 1.12, c2);
                col.g *= lerp(0.9, 1.1, caustic);
                col.b *= lerp(1.18, 0.88, c1);

                col *= _Intensity;
                col *= lerp(0.35, 1.0, heightMask);

                return half4(col, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
