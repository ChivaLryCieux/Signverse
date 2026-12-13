Shader "Signverse/UI/NarrativeRays"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Geometry ("Aspect, inner, outer, feather", Vector) = (1.7778,.15,.82,.32)
        _Layers ("Counts, width, blend", Vector) = (17,53,.64,.34)
        _Motion ("Turns, pulse phase, depth", Vector) = (0,0,0,.28)
        _Center ("Center offset", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask RGB
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            float4 _Geometry, _Layers, _Motion, _Center;
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = (v.texcoord.xy - .5) * float2(_Geometry.x, 1) - _Center.xy;
                o.color = v.color;
                return o;
            }

            // Periodic cells with different widths, offsets and phases. Wrap the index at the seam.
            float fan(float angle, float count, float width, float phase)
            {
                float cell = frac(angle) * count;
                float seed = frac((floor(cell) + 1) * .618034);
                seed = frac(seed * (seed + 19.19));
                float x = abs(frac(cell) - .5 + .26 * (seed - .5));
                float beam = 1 - smoothstep(0, width * lerp(.24, .48, seed), x);
                float pulse = .5 + .5 * sin(phase + seed * 6.2831853);
                return beam * lerp(.52, 1, seed) * lerp(1, pulse, _Motion.w);
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                float r = length(i.uv);
                float inner = _Geometry.y, outer = _Geometry.z;
                float feather = min(_Geometry.w, (outer - inner) * .75);
                float envelope = smoothstep(inner, inner + feather * .56, r)
                    * (1 - smoothstep(outer - feather, outer, r));
                float angle = atan2(i.uv.y, i.uv.x + 1e-6) * .159154943;
                float broad = fan(angle - _Motion.x, _Layers.x, _Layers.z, _Motion.z);
                float fine = fan(angle - _Motion.y, _Layers.y, _Layers.z * .64, -_Motion.z);
                float light = lerp(broad, fine, _Layers.w);
                return fixed4(i.color.rgb, i.color.a * envelope * light);
            }
            ENDCG
        }
    }
}
