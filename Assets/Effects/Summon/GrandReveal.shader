// A painting that draws itself in lines of light and then bursts into color, from the middle outward.
Shader "Summon/Grand Reveal" {
    Properties {
        [PerRendererData] _MainTex ("Painting", 2D) = "white" {}
        [HDR] _Light ("Light", Color) = (1,.75,.35,1)
        _Lines ("Lines drawn", Range(0,1.3)) = 0
        _Fill ("Colors filled in", Range(0,1.4)) = 0
        _Center ("Center", Vector) = (.5,.5,0,0)
        _Side ("Soft sides", Range(0,.5)) = .12
        _Clock ("Clock", Float) = 0
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }
    SubShader {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "SummonNoise.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _Light, _Center;
            float _Lines, _Fill, _Side, _Clock;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float gray(float2 uv, float level) { return sqrt(dot(tex2Dlod(_MainTex, float4(uv, 0, level)).rgb, float3(.3, .59, .11))); }
            float outline(float2 uv, float2 d, float level) {
                float tl = gray(uv + float2(-d.x, d.y), level), l = gray(uv - float2(d.x, 0), level), bl = gray(uv - d, level);
                float tr = gray(uv + d, level), r = gray(uv + float2(d.x, 0), level), br = gray(uv + float2(d.x, -d.y), level);
                float t = gray(uv + float2(0, d.y), level), b = gray(uv - float2(0, d.y), level);
                return length(float2(tr + 2 * r + br - tl - 2 * l - bl, tl + 2 * t + tr - bl - 2 * b - br));
            }

            float4 frag(v2f i) : SV_Target {
                float ratio = _MainTex_TexelSize.z / _MainTex_TexelSize.w;
                float2 away = (i.uv - _Center.xy) * float2(ratio, 1);
                float r = length(away) / max(1, ratio) * 1.25;
                float ragged = (fbm3(float3(i.uv * 6, _Clock * .4), 4) - .47) * .5;
                // Thin lines along everything that stands out in the painting, in two sizes.
                float2 d = _MainTex_TexelSize.xy * max(1, _MainTex_TexelSize.w / 1100);
                float level = max(0, log2(_MainTex_TexelSize.w / 1100));
                float here = outline(i.uv, d, level);
                // Only the ridge of a line stays, which keeps it thin.
                float ridge = max(max(outline(i.uv + float2(d.x * 2, 0), d, level), outline(i.uv - float2(d.x * 2, 0), d, level)), max(outline(i.uv + float2(0, d.y * 2), d, level), outline(i.uv - float2(0, d.y * 2), d, level)));
                float fine = smoothstep(.22, .7, here) * smoothstep(.62, 1.02, here / max(ridge, .02));
                float broad = smoothstep(.45, 1.5, outline(i.uv, d * 3, level + 1.6));
                float drawn = smoothstep(0, -.09, r + ragged - _Lines) * step(.001, _Lines);
                float front = smoothstep(.12, 0, abs(r + ragged - _Lines)) * step(.001, _Lines);
                float flicker = .75 + .25 * noise3(float3(i.uv * 30, _Clock * 7));
                float strokes = (fine * 1.1 + broad * .16) * drawn * flicker + (fine * 1.6 + broad * .5 + .03) * front;

                float4 paint = tex2D(_MainTex, i.uv);
                float filled = smoothstep(.02, -.05, r + ragged * .8 - _Fill) * step(.001, _Fill);
                float burning = smoothstep(.09, 0, abs(r + ragged * .8 - _Fill)) * step(.001, _Fill) * step(_Fill, 1.35);
                float3 light = lerp(_Light.rgb * strokes * 1.7, paint.rgb, filled) + _Light.rgb * burning * 2.6;
                float side = _Side > 0 ? smoothstep(0, _Side, i.uv.x) * smoothstep(0, _Side, 1 - i.uv.x) : 1;
                float alpha = i.color.a * side;
                return float4(light * i.color.rgb * alpha, alpha * filled);
            }
            ENDCG
        }
    }
}
