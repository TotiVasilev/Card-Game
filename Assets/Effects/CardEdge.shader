// The living edge of a champion card, in the color of the image. The picture holds the distance to the outline of the card.
Shader "Cards/Card Edge" {
    Properties {
        [PerRendererData] _MainTex ("Distance to the outline", 2D) = "white" {}
        [Enum(Running Light,0,Flames,1)] _Style ("Style", Float) = 0
        _Speed ("Speed", Range(0,3)) = 1
        _Height ("Height of the flames", Range(0,60)) = 30
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }
    SubShader {
        // CardEffect: while a card dissolves this part fades out instead of burning.
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CardEffect"="True" }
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
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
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

            float fbm(float2 p) { return noise(p) * .55 + noise(p * 2.1 + 9.2) * .3 + noise(p * 4.3 + 3.7) * .15; }

            float _Style, _Speed, _Height;

            // Size of the picture: a card of 380 x 620 with 40 around it.
            static const float2 Size = float2(460, 700);
            float distanceAt(float2 uv) { return (tex2D(_MainTex, uv).r - .5) * 64; }

            fixed4 frag(v2f i) : SV_Target {
                float2 p = i.uv * Size;
                float t = _Time.y * _Speed;
                float2 middle = i.uv - .5;
                float around = atan2(middle.y, middle.x) / 6.28318;
                float3 color = i.color.rgb, pale = lerp(color, 1, .75);

                if (_Style < .5) {
                    // Two lights that chase each other around the card.
                    float away = abs(distanceAt(i.uv));
                    float run = frac(around * 2 + t * .22);
                    float tail = pow(run, 9) * smoothstep(1, .965, run);
                    float glow = exp(-away / 5) * (1 - smoothstep(8, 22, away)) * tail;
                    float core = smoothstep(3.2, .8, away) * pow(tail, 2);
                    return fixed4(lerp(color, pale, core), saturate(glow * 1.1 + core) * i.color.a);
                }
                // The outline is pushed around by rising noise, more to the outside than to the inside.
                float2 rise = float2(0, -t * 46);
                float2 push = float2(fbm((p + rise) / 26), fbm((p + rise * 1.25) / 26 + 31)) - .5;
                float away = abs(distanceAt(i.uv + push * _Height * float2(1, 1.25) / Size));
                float flicker = .82 + .18 * noise(float2(around * 26, t * 2.6));
                float outer = smoothstep(17, 5, away) * .75;
                float body = smoothstep(8.5, 3.5, away);
                float core = smoothstep(3.4, .8, away) * flicker;
                float still = abs(distanceAt(i.uv));
                float halo = exp(-still / 10) * (1 - smoothstep(12, 29, still)) * .3;
                float3 fire = lerp(color * .42, color, body);
                fire = lerp(fire, pale, core);
                return fixed4(fire, saturate(max(max(outer * .8, body), halo)) * i.color.a);
            }
            ENDCG
        }
    }
}
