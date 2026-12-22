// Turns a field card's artwork into one half of the table: cropped to the wide shape, darkened so cards stay
// readable, faded out toward the other player and brought to life.
Shader "Cards/Field Arena" {
    Properties {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        [Enum(Golden Light,0,Burning Cracks,1,Glowing Water,2)] _Style ("Style", Float) = 0
        _ColorA ("Main color", Color) = (1,.7,.3,1)
        _ColorB ("Highlight color", Color) = (1,.9,.6,1)
        _Focus ("Height in the artwork to show (0 to 1)", Range(0,1)) = .5
        _Brightness ("Brightness", Range(0,1)) = .55
        _Speed ("Speed", Range(0,3)) = 1
        [HideInInspector] _Aspect ("Width / height on screen", Float) = 3
        [HideInInspector] _FadeTop ("1: fades at the top, 0: at the bottom", Float) = 1
        [HideInInspector] _Reveal ("Reveal", Float) = 1
        [HideInInspector] _Pulse ("Pulse", Float) = 0
        [HideInInspector] _Origin ("Where the reveal starts", Vector) = (.2,.7,0,0)
    }
    SubShader {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _Origin;
            half4 _ColorA, _ColorB;
            float _Style, _Focus, _Brightness, _Speed, _Aspect, _FadeTop, _Reveal, _Pulse;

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

            float fbm(float2 p) {
                float sum = 0, size = .5;
                for (int i = 0; i < 4; i++) { sum += noise(p) * size; p = p * 2.03 + 17.1; size *= .5; }
                return sum;
            }

            // Small glowing dots drifting up.
            float motes(float2 p, float cells, float rise, float t) {
                p.y -= t * rise;
                p.x += sin(p.y * 6 + t * .7) * .03;
                p *= cells;
                float2 cell = floor(p), local = frac(p) - .5;
                float seed = hash(cell);
                float d = length(local - (float2(hash(cell + 3.1), hash(cell + 7.7)) - .5) * .6);
                float radius = lerp(.04, .12, hash(cell + 9.2));
                return (smoothstep(radius, 0, d) + .2 * smoothstep(radius * 3, 0, d)) * step(.6, seed) * (.5 + .5 * sin(t * 2.5 + seed * 40));
            }

            fixed4 frag(v2f i) : SV_Target {
                float t = _Time.y * _Speed;
                float2 p = float2(i.uv.x * _Aspect, i.uv.y);

                // Show a wide strip of the picture without stretching it. It drifts a little, like a slow camera.
                float artAspect = _MainTex_TexelSize.z / _MainTex_TexelSize.w;
                float strip = min(1, artAspect / _Aspect) * .94;
                float2 drift = float2(sin(t * .11), cos(t * .13)) * .012;
                float2 uv = float2(.5 + (i.uv.x - .5) * .94, lerp(strip / 2 + .03, 1 - strip / 2 - .03, _Focus) + (i.uv.y - .5) * strip) + drift;

                if (_Style > 1.5) uv += float2(sin(p.y * 22 + t * 1.6), cos(p.x * 17 + t * 1.3)) * .0032;
                else if (_Style > .5) uv.x += (noise(p * float2(12, 8) - float2(0, t * 1.6)) - .5) * .005;

                float3 art = tex2D(_MainTex, uv).rgb;
                float3 color = art * _Brightness;
                float3 glow = 0;

                if (_Style < .5) {
                    // Cloud shadows, rays of sun and golden dust.
                    color *= .75 + .5 * smoothstep(.3, .7, fbm(p * 1.3 + float2(t * .07, 0)));
                    float2 sun = p - float2(_Aspect * .72, 1.5);
                    float ray = noise(float2(atan2(sun.x, -sun.y) * 13 + t * .12, t * .1)) * noise(float2(atan2(sun.x, -sun.y) * 27 - t * .09, 3));
                    glow += _ColorA.rgb * smoothstep(.16, .6, ray) * .38 * smoothstep(2.6, .4, length(sun));
                    glow += _ColorB.rgb * (motes(p, 7, .045, t) + motes(p + 4.7, 11, .07, t)) * .8;
                } else if (_Style < 1.5) {
                    // The red cracks breathe, fog crawls over the ground and embers rise.
                    float red = saturate((art.r - max(art.g, art.b)) * 1.6);
                    float breath = .5 + .5 * sin(t * 1.3 - length(p - float2(_Aspect * .5, .5)) * 4);
                    glow += _ColorA.rgb * red * red * (.15 + .75 * breath);
                    float fog = fbm(p * float2(1.6, 3) + float2(t * .16, fbm(p * 2 - t * .08) * 1.4));
                    glow += _ColorA.rgb * smoothstep(.42, .85, fog) * .28;
                    glow += _ColorB.rgb * (motes(p, 8, .12, t) + motes(p + 2.9, 13, .2, t)) * .9;
                } else {
                    // Light on the water, rings spreading from the island and fireflies.
                    float2 q = p * 6, w = q;
                    float caustic = 0;
                    for (int n = 0; n < 3; n++) {
                        w = q + float2(cos(t * .6 - w.x) + sin(t * .5 + w.y), sin(t * .55 - w.y) + cos(t * .7 + w.x));
                        caustic += 1 / max(.05, length(float2(sin(w.x + t * .3), cos(w.y - t * .25))) * 3);
                    }
                    glow += _ColorA.rgb * pow(saturate(caustic / 3 - .12), 1.8) * .3;
                    float r = length((p - float2(_Aspect * .5, .5)) * float2(1, 1.5));
                    float wave = frac(t * .12), second = frac(t * .12 + .5);
                    glow += _ColorB.rgb * (smoothstep(.03, 0, abs(r - wave * 1.9)) * (1 - wave) + smoothstep(.03, 0, abs(r - second * 1.9)) * (1 - second)) * .28;
                    glow += _ColorB.rgb * (motes(p, 7, .03, t) + motes(p + 6.1, 10, .05, t)) * .8;
                }

                // A wave of light runs over the field when its effect happens.
                float distance = length(p - float2(_Origin.x * _Aspect, _Origin.y));
                float front = (1 - _Pulse) * (_Aspect + .6);
                glow += _ColorB.rgb * _Pulse * (.18 + smoothstep(.3, 0, abs(distance - front)) * .8);

                // New fields spread out from the field slot with a bright edge.
                float edge = _Reveal * (_Aspect + .9) - distance - noise(p * 7) * .25;
                glow += _ColorB.rgb * smoothstep(.14, 0, abs(edge)) * step(_Reveal, .999) * 1.2;

                float toMiddle = _FadeTop > .5 ? 1 - i.uv.y : i.uv.y;
                float alpha = smoothstep(0, .13, toMiddle) * smoothstep(-.02, .06, edge);
                color = 1 - (1 - saturate(color)) * (1 - saturate(glow));
                return fixed4(color, alpha * i.color.a);
            }
            ENDCG
        }
    }
}
