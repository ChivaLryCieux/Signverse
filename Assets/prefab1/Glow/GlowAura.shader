// =============================================================================
//  Glow / Aura  (Tunic-inspired)
//
//  分层：
//    1. 白/青核心
//    2. 青绿中层 + 暖金外层 + 品红边缘
//    3. fBm 噪声扭曲 -> 不规则轮廓
//    4. 宽扇叶 + 细辐射线 + 横向/斜向拉丝
//    5. 色散边缘（RGB 错位）模拟镜头/棱镜
//    6. 呼吸 + 自转
//
//  Rendering：
//    - 默认 Queue=Overlay + ZTest Always，最后画，不会被场景其他物体挡住
//    - _ZTestMode 可切回 LEqual，让场景物体重新遮挡
//    - 加色混合（Blend One One），HDR 颜色配合 Bloom
// =============================================================================
Shader "Glow/Aura"
{
    Properties
    {
        [Header(Colors)]
        [HDR] _ColorCore ("Core / White", Color) = (2.0, 3.0, 3.6, 1)
        [HDR] _ColorMid ("Mid / Cyan-Green", Color) = (0.03, 1.8, 1.4, 1)
        [HDR] _ColorOuter ("Outer / Warm Gold", Color) = (2.2, 0.70, 0.10, 1)
        [HDR] _ColorAccent ("Accent / Magenta-Blue", Color) = (1.2, 0.10, 2.4, 1)
        _Intensity ("Intensity", Range(0, 20)) = 1.15
        _Saturation ("Color Saturation", Range(0, 2)) = 1.35

        [Header(Shape)]
        _Falloff ("Falloff", Range(0.2, 8)) = 3.5
        _CoreSize ("Core Size", Range(0.01, 0.5)) = 0.045
        _CorePower ("Core Power", Range(1, 12)) = 5.0
        _Softness ("Edge Softness", Range(0.001, 1)) = 0.15
        _Organic ("Organic Shape (0=Regular / 1=Wild)", Range(0, 1)) = 0.70

        [Header(Noise Distortion)]
        [NoScaleOffset] _NoiseTex ("Seamless Noise (RGBA)", 2D) = "gray" {}
        _NoiseScale ("Noise Scale", Range(0.1, 20)) = 1.8
        _NoiseSpeed ("Noise Speed", Range(-2, 2)) = 0.12
        _NoiseStrength ("Noise Breakup", Range(0, 1)) = 0.02
        _Distortion ("UV Distortion", Range(0, 1)) = 0.02

        [Header(Rays)]
        _RayCount ("Fine Ray Count", Range(0, 32)) = 11
        _RayStrength ("Fine Ray Strength", Range(0, 2)) = 1.20
        _RaySharpness ("Fine Ray Sharpness", Range(1, 24)) = 10.0
        _RaySpeed ("Ray Motion Speed", Range(-5, 5)) = 0.15

        _FanCount ("Broad Fan Count", Range(0, 12)) = 3
        _FanStrength ("Broad Fan Strength", Range(0, 2)) = 1.20
        _FanSharpness ("Broad Fan Sharpness", Range(1, 12)) = 3.0

        [Header(Anamorphic Streak)]
        _Anamorphic ("Streak Strength", Range(0, 2)) = 1.10
        _StreakWidth ("Streak Width", Range(1, 40)) = 9.0
        _StreakLength ("Streak Length", Range(0.5, 12)) = 3.0

        [Header(Chromatic Fringe)]
        _Chromatic ("Color Fringing", Range(0, 1)) = 0.60
        _ChromaticSpeed ("Fringe Speed", Range(0, 5)) = 0.30

        [Header(Motion)]
        _PulseAmount ("Pulse Amount", Range(0, 1)) = 0.08
        _PulseSpeed ("Pulse Speed", Range(0, 5)) = 0.50
        _Rotation ("Rotation (degrees)", Range(0, 360)) = 0
        _SpinSpeed ("Spin Speed", Range(-2, 2)) = 0.02

        [Header(Rendering)]
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTestMode ("Depth Test (8=Always / 4=LEqual)", Float) = 8
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Overlay"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "GlowAuraOverlay"
            Tags { "LightMode" = "UniversalForward" }

            Blend One One
            ZWrite Off
            ZTest [_ZTestMode]
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex GlowVertex
            #pragma fragment GlowFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ColorCore;
                float4 _ColorMid;
                float4 _ColorOuter;
                float4 _ColorAccent;
                float  _Intensity;
                float  _Saturation;
                float  _Falloff;
                float  _CoreSize;
                float  _CorePower;
                float  _Softness;
                float  _Organic;
                float  _NoiseScale;
                float  _NoiseSpeed;
                float  _NoiseStrength;
                float  _Distortion;
                float  _RayCount;
                float  _RayStrength;
                float  _RaySharpness;
                float  _RaySpeed;
                float  _FanCount;
                float  _FanStrength;
                float  _FanSharpness;
                float  _Anamorphic;
                float  _StreakWidth;
                float  _StreakLength;
                float  _Chromatic;
                float  _ChromaticSpeed;
                float  _PulseAmount;
                float  _PulseSpeed;
                float  _Rotation;
                float  _SpinSpeed;
                float  _ZTestMode;
            CBUFFER_END

            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);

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

            Varyings GlowVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 GlowFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float2 p = input.uv * 2.0 - 1.0;
                float t = _Time.y;

                // ---- 两层 fBm：一层慢速大块，一层快速细节 ----------------
                float2 uv1 = p * (_NoiseScale * 0.55) + float2(t * _NoiseSpeed, -t * _NoiseSpeed * 0.7);
                float2 uv2 = p * (_NoiseScale * 1.45) - float2(t * _NoiseSpeed * 0.45, t * _NoiseSpeed * 0.25);
                float3 n1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv1).rgb;
                float3 n2 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv2).rgb;

                // 低频扭曲：轮廓不再是完美圆形
                p += (n1.rg - 0.5) * _Distortion;

                // 整体旋转 + 自转
                float rot = radians(_Rotation) + t * _SpinSpeed * 6.2831853;
                float s = sin(rot);
                float c = cos(rot);
                p = float2(p.x * c - p.y * s, p.x * s + p.y * c);

                // ---- Organic shape ------------------------------------------------
                // 极坐标域扭曲：角度和半径各用一层低频噪声 + 两个正弦旋涡。
                // _Organic=0 时完全退化成原来的规则星芒；=1 时出现弯曲、断裂、
                // 不对称的生命力。颜色/强度参数不受影响。
                float r0 = length(p);
                float a0 = atan2(p.y, p.x);

                float2 org1UV = float2(a0 * 0.15915494 + 0.5, r0 * 1.25 + t * 0.03);
                float2 org2UV = float2(a0 * 0.15915494 + 0.5 + 0.23, r0 * 2.70 - t * 0.05);
                float2 o1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, org1UV).rg;
                float2 o2 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, org2UV).rg;
                float organic = saturate(_Organic);

                a0 += organic * (
                      (o1.r - 0.5) * 2.20
                    + sin(a0 * 3.0 + o1.g * 6.2831853 + t * 0.18) * 0.55
                    + sin(a0 * 5.0 - r0 * 7.0 + t * 0.35) * 0.20);
                r0 *= 1.0 + organic * (
                      (o2.r - 0.5) * 0.45
                    + sin(a0 * 4.0 + t * 0.25) * 0.10);

                p = float2(cos(a0), sin(a0)) * max(r0, 0.0);

                float r = length(p);
                float ang = a0 + (n2.b - 0.5) * 0.06;

                // 双瓣不对称
                float lobe = 0.5 + 0.5 * sin(ang * 2.0 + n1.b * 6.2831853 + t * 0.13);

                // 主柔光 + 白核
                float halo = pow(saturate(1.0 - r), _Falloff) * lerp(0.92, 1.0, n2.r);
                float core = pow(saturate(1.0 - r / max(_CoreSize, 0.001)), _CorePower);

                // 细辐射线：两组不同频率的射线，避免均匀菊花
                float fineA = pow(abs(sin(ang * _RayCount + (n1.g - 0.5) * 0.35 + t * _RaySpeed * 6.2831853)),
                                 _RaySharpness);
                float rayLenA = 0.55 + 0.45 * n1.g;
                fineA *= smoothstep(rayLenA, rayLenA - 0.22, r);

                float fineB = pow(abs(sin(ang * (_RayCount * 1.7 + 3.0) + (n2.r - 0.5) * 0.9
                                             - t * _RaySpeed * 4.0)), _RaySharpness * 1.4);
                float rayLenB = 0.45 + 0.55 * n2.b;
                fineB *= 0.35 * smoothstep(rayLenB, rayLenB - 0.20, r);

                float fine = (fineA + fineB) * _RayStrength;

                // 宽扇叶
                float fan = pow(abs(sin(ang * _FanCount + (n2.b - 0.5) * 0.22 + t * _RaySpeed * 0.35)),
                                _FanSharpness);
                float fanLen = 0.70 + 0.30 * n2.r;
                fan *= _FanStrength * smoothstep(fanLen, fanLen - 0.22, r);

                // 两个主瓣让光爆有方向性，不是均匀菊花
                float cluster = 0.15 + 0.85 * pow(0.5 + 0.5 * sin(ang * 2.0 + n2.b * 6.2831853 + 0.7), 1.5);
                fine *= cluster;
                fan *= lerp(0.65, 1.0, cluster);

                // 有机模式下让每根射线长度/强弱更不齐，像火焰/能量而不是齿轮
                float organicRayGain = lerp(1.0, 0.35 + 1.15 * o1.g, organic);
                fine *= organicRayGain;
                fan *= lerp(1.0, 0.55 + 0.65 * o2.g, organic);

                // 十字 + 45° 长星芒，让轮廓更像镜头光爆而不是圆球
                float cross = pow(abs(cos(ang)), 28.0) + pow(abs(sin(ang)), 28.0);
                float diag = pow(abs(cos(ang - 0.7853982)), 22.0)
                           + pow(abs(sin(ang - 0.7853982)), 22.0);
                float star = (cross + diag * 0.55) * _RayStrength * 0.55 * smoothstep(1.0, 0.0, r);

                // 横向 + 45° 斜向拉丝
                float2 q = float2(p.x * 0.7071068 - p.y * 0.7071068,
                                  p.x * 0.7071068 + p.y * 0.7071068);
                float streakH = exp(-abs(p.y) * _StreakWidth) * exp(-abs(p.x) * _StreakLength);
                float streakD = exp(-abs(q.y) * _StreakWidth * 1.25) * exp(-abs(q.x) * _StreakLength * 0.65);
                float streak = (streakH + streakD * 0.55) * _Anamorphic;

                // 噪声打碎 + 有机断裂 + 呼吸
                float breakup = lerp(1.0 - _NoiseStrength, 1.0, n2.g);
                float organicHoles = smoothstep(0.15, 0.85, o1.r * 0.65 + o2.g * 0.35);
                breakup *= lerp(1.0, lerp(0.45, 1.0, organicHoles), organic);
                float pulse = 1.0 + sin(t * _PulseSpeed * 6.2831853) * _PulseAmount;

                // 边缘软淡出，避免方边
                float edge = 1.0 - smoothstep(1.0 - max(_Softness, 0.001), 1.0, r);
                edge *= step(r, 1.0);

                float shape = smoothstep(0.20, 0.80, n2.r * 0.70 + n1.b * 0.30);
                float field = (halo * (0.40 + 0.15 * lobe) + core * 0.55 + fine + fan + star + streak)
                            * breakup * pulse * edge * lerp(0.75, 1.0, shape);

                // ---- 多色分层：白青中心 -> 青绿 -> 暖金 -> 品红边缘 ----
                float3 palette = lerp(_ColorCore.rgb, _ColorMid.rgb, smoothstep(0.0, 0.38, r));
                palette = lerp(palette, _ColorOuter.rgb, smoothstep(0.26, 0.82, r));
                float angleMix = 0.5 + 0.5 * sin(ang * 2.0 + n1.b * 6.2831853);
                float3 angleColor = lerp(_ColorMid.rgb, _ColorOuter.rgb, angleMix);
                palette = lerp(palette, angleColor, 0.40);
                float accentMask = saturate(fan * 0.65 + star * 0.55 + streak * 0.50);
                palette = lerp(palette, _ColorAccent.rgb, accentMask * 0.70);
                float hue = 0.5 + 0.5 * sin(ang * 3.0 + n1.b * 6.2831853);
                palette = lerp(palette, _ColorAccent.rgb, hue * 0.18);

                // 色散边缘：沿角度/半径轻微错开 R/B
                float fringe = _Chromatic * (0.5 + 0.5 * sin(ang * 5.0 + r * 9.0
                                                              + t * _ChromaticSpeed * 6.2831853));
                float3 col = palette * field;
                col.r *= 1.0 + fringe;
                col.b *= 1.0 - fringe * 0.8;
                col.g *= 1.0 + fringe * 0.12;

                // 加色 + ACES 会把高光洗白；这里补一点饱和度，保住青绿/品红
                float luma = dot(col, float3(0.299, 0.587, 0.114));
                col = max(lerp(luma.xxx, col, _Saturation), 0.0);

                return half4(col * _Intensity, saturate(field));
            }
            ENDHLSL
        }
    }

    FallBack Off
}
