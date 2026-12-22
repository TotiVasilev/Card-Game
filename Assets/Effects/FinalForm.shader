// Brings a final form's artwork to life. The dark parts of the picture (armor, robes) hide the effect,
// so fire, wisps and runes look like they are behind the champion.
Shader "Cards/Final Form" {
    Properties {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [Enum(Holy Fire,0,Spirit Flame,1,Arcane Circle,2,Tide,3,Eclipse,4)] _Style ("Style", Float) = 0
        [HDR] _ColorA ("Main color", Color) = (1,.6,.15,1)
        [HDR] _ColorB ("Highlight color", Color) = (1,.95,.7,1)
        [HDR] _ColorC ("Eclipse color (Eclipse only)", Color) = (1,.2,.04,1)
        _Radius ("Eclipse radius (Eclipse only)", Range(0,1)) = .245
        _Center ("Center in the artwork (X, Y from 0 to 1)", Vector) = (.5,.8,0,0)
        _Strength ("Strength", Range(0,2)) = 1
        _Speed ("Speed", Range(0,3)) = 1
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }
    SubShader {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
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
            float4 _MainTex_TexelSize, _Center;
            fixed4 _Color;
            half4 _ColorA, _ColorB, _ColorC;
            float _Style, _Strength, _Speed, _Radius;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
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

            float2 rotate(float2 p, float a) {
                float s = sin(a), c = cos(a);
                return float2(c * p.x - s * p.y, s * p.x + c * p.y);
            }

            // Small glowing dots that rise and flicker.
            float sparks(float2 p, float cells, float rise, float t) {
                p.y -= t * rise;
                p.x += sin(p.y * 5 + t) * .025;
                p *= cells;
                float2 cell = floor(p), local = frac(p) - .5;
                float seed = hash(cell);
                float2 offset = (float2(hash(cell + 3.1), hash(cell + 7.7)) - .5) * .6;
                float d = length(local - offset);
                float radius = lerp(.05, .15, hash(cell + 9.2));
                float dotShape = smoothstep(radius, 0, d) + .25 * smoothstep(radius * 2.5, 0, d);
                return dotShape * step(.55, seed) * (.55 + .45 * sin(t * 4 + seed * 40));
            }

            // One turning band of rune-like marks.
            float runes(float2 p, float radius, float width, float count, float turn) {
                p = rotate(p, turn);
                float r = length(p), a = (atan2(p.y, p.x) / 6.28318 + .5) * count;
                float across = (r - radius) / width;
                float inside = step(abs(across), .5);
                // Each mark is a stem with a few random thin strokes, like a carved letter.
                float2 g = float2(frac(a) - .5, across) * 2;
                float id = floor(a);
                float mark = smoothstep(.2, .06, abs(g.x + .3)) * step(abs(g.y), .75);
                float span = step(-.35, g.x) * step(g.x, .5);
                mark = max(mark, smoothstep(.22, .06, abs(g.y - .6 + g.x * .7)) * span * step(.3, hash(id + 1.3)));
                mark = max(mark, smoothstep(.22, .06, abs(g.y + .1 - g.x * .7)) * span * step(.4, hash(id + 5.9)));
                mark = max(mark, smoothstep(.22, .06, abs(g.y + .6 + g.x * .5)) * span * step(.5, hash(id + 8.2)));
                float edge = smoothstep(.007, 0, abs(abs(r - radius) - width * .75));
                return inside * mark + edge;
            }

            float ring(float r, float radius, float width) { return smoothstep(width, 0, abs(r - radius)); }

            fixed4 frag(v2f i) : SV_Target {
                float t = _Time.y * _Speed;
                float2 uv = i.uv;
                float2 scale = float2(_MainTex_TexelSize.z / _MainTex_TexelSize.w, 1);
                float2 p = (uv - _Center.xy) * scale;
                float r = length(p);

                // Bend the picture slightly: heat haze, drifting spirit, or water.
                float2 bend = 0;
                if (_Style < .5) bend = float2(noise(uv * float2(14, 9) - float2(0, t * 2.2)) - .5, 0) * .008 * saturate(1.1 - uv.y);
                else if (_Style < 1.5) bend = (float2(noise(uv * 6 + t * .7), noise(uv * 6 - t * .6 + 9)) - .5) * .014 * smoothstep(.15, .5, r);
                else if (_Style > 3.5) bend = (float2(noise(uv * 7 - float2(0, t * .9)), noise(uv * 7 + float2(9, t * .5))) - .5) * .012 * smoothstep(.14, .4, r);
                else if (_Style > 2.5) bend = float2(sin(uv.y * 26 + t * 2), cos(uv.x * 20 + t * 1.6)) * .0045 * smoothstep(.12, .45, r);

                fixed4 art = tex2D(_MainTex, uv + bend);
                float light = sqrt(dot(saturate(art.rgb), float3(.3, .59, .11)));
                float behind = smoothstep(.1, .42, light);
                float bright = smoothstep(.55, .95, light);
                float3 glow = 0;

                if (_Style < .5) {
                    // Golden flames climbing from the ground, light sweeping over wings and sword, embers.
                    float2 q = float2(uv.x * scale.x * 8, uv.y * 3.2 - t * 1.3);
                    float flame = fbm(q + fbm(q * 1.4 - t * .3) * .8);
                    float height = .5 + .45 * abs(uv.x - .5) * 2;
                    float body = saturate((flame - .34) * 2.6 - (uv.y - .12) / height * .95);
                    float3 fire = lerp(_ColorA.rgb * float3(.75, .4, .3), _ColorA.rgb, smoothstep(.05, .35, body));
                    fire = lerp(fire, _ColorB.rgb, smoothstep(.45, .95, body));
                    // Warm the picture under the flames, or the blue sky turns them pink.
                    art.rgb = lerp(art.rgb, art.rgb * float3(1, .5, .12), smoothstep(0, .25, body));
                    glow += fire * smoothstep(0, .22, body) * lerp(.3, .9, behind);
                    float sweep = frac((uv.x + uv.y * .6) * .7 - t * .22);
                    glow += _ColorB.rgb * bright * (.18 + .1 * sin(t * 2.4) + smoothstep(.12, 0, abs(sweep - .5)) * .9);
                    glow += _ColorB.rgb * (sparks(uv * scale, 8, .2, t) + sparks(uv * scale + 4.3, 13, .33, t)) * 1.1;
                } else if (_Style < 1.5) {
                    // Ghostly threads curling up and around the champion.
                    float2 q = rotate(p, .9 * sin(t * .25) + r * 2.6);
                    q = float2(q.x * 3.4, q.y * 2.2 - t * .55);
                    float warp = fbm(q + fbm(q + t * .2) * 1.6);
                    float thread = pow(saturate(1 - abs(warp - .47) * 9), 2.2);
                    float veil = smoothstep(.4, .8, warp);
                    float fade = smoothstep(.06, .24, r) * smoothstep(1, .35, r);
                    glow += (_ColorB.rgb * thread * .8 + _ColorA.rgb * veil * .55) * fade * lerp(.3, 1, behind);
                    glow += _ColorB.rgb * ring(r, .2 + .012 * sin(t * 2), .035) * .4 * behind;
                    glow += _ColorA.rgb * bright * (.35 + .3 * sin(t * 2.2 - uv.y * 9));
                    glow += _ColorB.rgb * sparks(uv * scale, 9, .11, t) * .9;
                } else if (_Style < 2.5) {
                    // Spell circles turning in opposite directions, a pulse running outward, a pillar of light.
                    float circle = runes(p, .19, .045, 14, t * .5) + runes(p, .32, .055, 22, -t * .32) + runes(p, .46, .06, 30, t * .2);
                    float wave = frac(t * .3);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .35 + .35 * sin(t * 2 - r * 14)) * circle * .75 * behind;
                    glow += _ColorA.rgb * ring(r, wave * .7, .06) * (1 - wave) * .9 * behind;
                    float pillar = smoothstep(.13, 0, abs(p.x)) * smoothstep(.45, 0, uv.y);
                    glow += _ColorA.rgb * pillar * (.5 + .5 * noise(float2(uv.x * 40, uv.y * 5 - t * 3)));
                    glow += _ColorB.rgb * (sparks(uv * scale, 8, .16, t) + sparks(uv * scale + 2.7, 12, .09, t)) * 1.1;
                } else if (_Style < 3.5) {
                    // Sunlight through water, rings spreading from the star, rising bubbles.
                    float2 q = uv * scale * 7;
                    float2 w = q;
                    float caustic = 0;
                    for (int n = 0; n < 3; n++) {
                        w = q + float2(cos(t * .9 - w.x) + sin(t * .7 + w.y), sin(t * .8 - w.y) + cos(t + w.x));
                        caustic += 1 / max(.05, length(float2(sin(w.x + t * .5), cos(w.y - t * .4))) * 3);
                    }
                    caustic = pow(saturate(caustic / 3 - .12), 1.8);
                    glow += _ColorA.rgb * caustic * lerp(1, .5, uv.y) * lerp(.3, 1, behind);
                    float wave = frac(t * .22), second = frac(t * .22 + .5);
                    float rings = ring(r, wave * .95, .03) * (1 - wave) + ring(r, second * .95, .03) * (1 - second);
                    glow += _ColorB.rgb * rings * .8 * behind;
                    glow += _ColorB.rgb * bright * (.12 + .12 * sin(t * 1.8 + uv.x * 12));
                    // Bubbles: only the rim of each dot is lit.
                    float2 b = uv * scale * 7;
                    b.y -= t * .8;
                    b.x += sin(b.y * 1.3 + t) * .15;
                    float2 cell = floor(b);
                    float size = lerp(.07, .2, hash(cell + 2.4));
                    float d = length(frac(b) - .5 - (float2(hash(cell + 5.5), hash(cell + 8.8)) - .5) * .5);
                    glow += _ColorB.rgb * step(.6, hash(cell)) * (smoothstep(.05, 0, abs(d - size)) * .7 + smoothstep(size, 0, d) * .15);
                } else {
                    // A burning eclipse behind the champion, with witchfire in everything painted green.
                    float2 dir = p / max(r, .001);
                    float lick = fbm(rotate(dir, t * .08) * 3.5 + r * 5 - t * .7);
                    float outside = r - _Radius;
                    // The champion stands in front of the lower part of the eclipse.
                    float visible = smoothstep(-.17, -.07, p.y);
                    float corona = saturate(1 - outside / (.03 + .3 * lick * lick)) * smoothstep(-.012, .004, outside);
                    float warm = saturate((art.r - max(art.g, art.b)) * 4);
                    glow += _ColorC.rgb * corona * corona * visible * lerp(.25, 1, max(warm, behind));
                    glow += lerp(_ColorC.rgb, float3(1, .8, .5), .5) * ring(r, _Radius, .022) * warm * visible * (.6 + .25 * sin(t * 1.3));

                    float2 q = float2(uv.x * scale.x * 7, uv.y * 4 - t * 1.1);
                    float flame = fbm(q + fbm(q * 1.5 - t * .3) * .9);
                    float green = saturate((art.g - max(art.r, art.b)) * 5);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(.5, .85, flame)) * green * (.15 + 1.3 * smoothstep(.4, .8, flame));
                    float ground = saturate((flame - .32) * 2.4 - uv.y * 2.3);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(.4, .9, ground)) * smoothstep(0, .3, ground) * lerp(.35, .9, behind);
                    glow += _ColorB.rgb * (sparks(uv * scale, 8, .14, t) + sparks(uv * scale + 5.1, 13, .22, t)) * .9;
                }

                // Screen blend keeps the painting visible under strong light.
                float3 light3 = saturate(glow * _Strength);
                float3 color = 1 - (1 - saturate(art.rgb)) * (1 - light3);
                return fixed4(color * i.color.rgb, art.a * i.color.a);
            }
            ENDCG
        }
    }
}
