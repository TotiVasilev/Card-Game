// A card that turns to ash and burns away along ragged edges. Used on every part of a card at once: the pattern
// follows the card, not the single image.
Shader "Cards/Card Dissolve" {
    Properties {
        [PerRendererData] _MainTex ("Picture", 2D) = "white" {}
        _Edge ("Edge color", Color) = (1,.5,.15,1)
        [HideInInspector] _Amount ("Amount", Range(0,1)) = 0
        [HideInInspector] _Seed ("Seed", Float) = 0
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [HideInInspector] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Stencil {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _TextureSampleAdd;
            float4 _Edge;
            float _Amount, _Seed;
            // From the canvas to the card, whose middle is 0.
            float4x4 _ToCard;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 card : TEXCOORD1; };

            v2f vert(appdata v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                o.card = mul(_ToCard, float4(v.vertex.xyz, 1)).xy;
                return o;
            }

            float hash(float2 p) {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise(float2 p) {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x),
                            lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            float fbm(float2 p) {
                float sum = 0, size = .5;
                for (int i = 0; i < 4; i++) { sum += noise(p) * size; p = p * 2.03 + 17.1; size *= .5; }
                return sum;
            }

            float4 frag(v2f i) : SV_Target {
                float4 color = (tex2D(_MainTex, i.uv) + _TextureSampleAdd) * i.color;
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - .001);
                #endif

                // Large flakes with crumbly borders. The corners go first and the middle last.
                float2 p = i.card / 42 + _Seed;
                float flakes = smoothstep(.22, .74, fbm(p)) * .8 + noise(p * 9) * .13 + noise(p * 21) * .07;
                float middle = 1 - saturate(length(i.card / float2(110, 175)));
                float left = flakes * .68 + middle * .32 - lerp(-.16, 1.02, _Amount);
                clip(left);

                // Color leaves first, then the edges char and glow.
                float gray = dot(color.rgb, float3(.3, .59, .11));
                color.rgb = lerp(color.rgb, gray * float3(.62, .58, .55), smoothstep(0, .4, _Amount) * .85);
                color.rgb *= lerp(1, smoothstep(.0, .2, left) * .9 + .1, step(.001, _Amount));
                float ember = smoothstep(.05, .0, left) * smoothstep(0, .06, _Amount);
                color.rgb = lerp(color.rgb, lerp(_Edge.rgb, float3(1, .95, .85), smoothstep(.025, 0, left) * .7), ember);
                return color;
            }
            ENDCG
        }
    }
}
