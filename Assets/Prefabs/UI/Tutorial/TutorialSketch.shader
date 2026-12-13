Shader "Signverse/UI/TutorialSketch"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI", 2D) = "white" {}
        _Jitter ("抖动幅度", Range(0, 1)) = 0.5
        _Rate ("每秒重绘", Range(0, 18)) = 7
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct Input { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Output { float4 vertex : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            float _Jitter, _Rate;

            Output vert(Input v)
            {
                Output o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            float hash(float x)
            {
                x = frac(x * .1031);
                x *= x + 33.33;
                return frac(x * (x + x));
            }

            float noise(float x)
            {
                float i = floor(x), f = frac(x);
                return lerp(hash(i), hash(i + 1), f * f * (3 - 2 * f)) - .5;
            }

            fixed4 frag(Output i) : SV_Target
            {
                // 遮暗网格的 UV 为零，边线使用独立的笔画坐标。亮区与实际交互位置不抖动。
                if (i.uv.x < .5) return i.color;
                float seed = floor(i.uv.x / 4);
                float x = i.uv.x - 4 * seed - 2;
                float frame = fmod(floor(_Time.y * _Rate), 256);
                float key = seed * 17.13 + frame * 3.7;
                float curve = noise(2.2 * x + seed * 9.3);
                float wobble = (noise(2.6 * x + key) + (hash(key) - .5) * .8) * _Jitter;
                float y = i.uv.y + curve * .76 + wobble;
                float grain = noise(14 * x + seed * 8.9);
                float width = .83 + .39 * noise(4.5 * x + seed) + .18 * grain;
                float edge = max(abs(y) - width, (abs(x + .044 * y) - 1) * 3.6);
                float aa = clamp(fwidth(edge) * .55, .09, .45);
                float stroke = 1 - smoothstep(-aa, aa, edge);
                // 第二道未完全重合的细线保留铅笔复描的断续边缘。
                float trace = abs(y - 1.22 - .55 * noise(3.8 * x + key * .7) + .35 * x);
                float pencil = (1 - smoothstep(.06, .42, trace)) * saturate(.38 + grain);
                pencil *= 1 - smoothstep(.75, 1.12, abs(x));
                return fixed4(i.color.rgb, i.color.a * max(stroke, pencil));
            }
            ENDCG
        }
    }
}
