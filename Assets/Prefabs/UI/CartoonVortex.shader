Shader "Signverse/UI/CartoonVortex"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI", 2D) = "white" {}
        _Before ("Previous panel", 2D) = "black" {}
        _After ("Current panel", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _Before, _After;
            float4 _Rim, _Core, _Shadow, _Glint;
            float4 _View, _Clock, _Swirl, _Finish, _Light, _Frame, _Ink;
            float4 _OldUV, _NewUV, _Page;
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half alpha : TEXCOORD1; };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.alpha = v.color.a;
                return o;
            }

            // 先做随半径变化的旋转，再折叠同一个二维场，让高光沿着油彩的等值线流动。
            float3 vortex(float2 uv)
            {
                float coverage = sqrt(max(1, _View.z * .5625));
                float2 q = (uv - _View.xy) * float2(_View.z, 1) / (_View.w * coverage);
                float radius = length(q);
                // 翻页只改变亮度，旋转与流动始终由各自的时钟驱动。
                float pageLight = _Clock.w;
                float s, c;
                sincos(radius * _Swirl.x - _Clock.x, s, c);
                float2 p = float2(q.x*c - q.y*s, q.x*s + q.y*c) * (30 * _Swirl.y);
                float2 phase = (p.x + p.y).xx;
                float2 time = _Clock.y * float2(.57,-.49) + float2(5.1,0);
                [unroll] for (int i = 0; i < 5; i++)
                {
                    phase += p + sin(max(p.x,p.y));
                    float2 curl = float2(cos(phase.y * .353 + time.x), sin(phase.x + time.y));
                    float fold = sin(p.x * .711 - p.y) - cos(p.x + p.y);
                    p += _Swirl.z * (fold + .5 * curl);
                }
                // 涡心先浮现，再让外围红色高光由暗色中显露。
                float field = length(p) * (.12 / _Swirl.y) - .2 - (1 - _Clock.z) * .26;
                field = field < .2 ? (field - .2) * .6 + .2 : field;
                float2 peaks = saturate(1 - abs(field - float2(1,0)) * _Swirl.w);
                float ridge = max(peaks.x,peaks.y);
                float3 pigment = _Rim.rgb * peaks.x + _Core.rgb * peaks.y +
                    _Shadow.rgb * saturate(1 - peaks.x - peaks.y);
                // 以像素覆盖率收敛亚像素亮线，防止流动时出现断点。
                float aa = min(.45, fwidth(field) * _Swirl.w * .5);
                float sheen = smoothstep(1 - _Finish.y - aa,1 + aa,ridge) *
                    (_Finish.y / (_Finish.y + aa * .55));
                float bloom = smoothstep(0,.38,_Clock.z - .62 * saturate(radius * 1.55));
                float3 color = lerp(_Shadow.rgb, lerp(pigment, _Glint.rgb, sheen * _Finish.x), bloom);
                float falloff = 1 - _Finish.w * smoothstep(.28,1.1,length((uv-.5)*float2(1.75,1)));
                return color * falloff * _Finish.z * (1 + .18 * pageLight);
            }

            // 画板使用原始精灵 UV。插画区保留完整像素，只有外围黑边和文字页按亮度提取字形。
            float4 sheet(sampler2D source, float2 uv, float4 atlas, float mode, float opacity)
            {
                float2 st = saturate(uv);
                float4 paper = tex2D(source, lerp(atlas.xy, atlas.zw, st));
                #ifndef UNITY_COLORSPACE_GAMMA
                    paper.rgb = LinearToGammaSpace(paper.rgb);
                #endif
                float2 borders = min(uv, 1 - uv);
                float inside = step(0,min(borders.x,borders.y));
                float2 edges = min(uv - _Frame.xy, _Frame.zw - uv);
                float d = min(edges.x * 1.777778,edges.y);
                float art = step(1.5,mode) * smoothstep(-.001,.001,d);
                float text = saturate((max(paper.r,max(paper.g,paper.b)) - _Ink.x) * _Ink.y);
                float baseline = mode > 1.5 ? .154 : .535;
                float veil = 1 - smoothstep(.039,.175,abs(uv.y - baseline));
                veil *= 1 - smoothstep(.22,.49,abs(uv.x - .5));
                float edge = step(1.5,mode) * (1 - smoothstep(0,.04,abs(d)));
                float density = max(veil,edge*.54) * _Ink.z;
                float4 masked = float4(float3(.995,.973,.925)*text, text + density*(1-text));
                paper.a *= inside;
                paper.rgb *= paper.a;
                return lerp(masked, paper, max(art, 1-step(.5,mode))) * opacity;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 bg = vortex(i.uv);
                float2 fit = max(float2(1,1),float2(_View.z * .5625, 1.777778 / _View.z));
                float2 uv = (i.uv-.5) * fit;
                float3 col = bg;
                if (_Page.x > 0)
                {
                    float4 old = sheet(_Before,uv+.5,_OldUV,_Page.y,_Page.x);
                    col = col*(1-old.a)+old.rgb;
                }
                if (_Page.z > 0)
                {
                    float4 next = sheet(_After,uv*_Light.x+.5,_NewUV,_Page.w,_Page.z);
                    col = col*(1-next.a)+next.rgb;
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                    col = GammaToLinearSpace(saturate(col));
                #endif
                return half4(col,i.alpha);
            }
            ENDCG
        }
    }
}
