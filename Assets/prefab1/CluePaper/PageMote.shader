Shader "Page/Mote"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.85, 0.80, 1.0, 1)
        _Intensity ("Intensity", Range(0, 8)) = 3.0
        _Softness ("Softness", Range(0.5, 8)) = 2.0
    }

    CustomEditor "PageMoteGUI"

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "PageMote"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex MoteVertex
            #pragma fragment MoteFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Intensity;
                float _Softness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings MoteVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 MoteFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float d = length(input.uv - 0.5) * 2.0;
                float a = saturate(1.0 - d);
                a = pow(a, _Softness);

                // 这些微光点用普通 Quad，没有粒子顶点色；只使用材质颜色
                half3 color = _Color.rgb * _Intensity;
                half alpha = a;
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
