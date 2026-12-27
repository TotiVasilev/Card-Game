// The living final forms of the Silent Blades. Works like Final Form, with its own effects: the dark parts
// of the picture hide them, so they look like they are behind the champion.
Shader "Cards/Final Form Blades" {
    Properties {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [Enum(Dragon Rain,0,Red Moon,1,Oni Fire,2,Nine Tails,3,Old Spirit,4)] _Style ("Style", Float) = 0
        [HDR] _ColorA ("Main color", Color) = (1,.6,.15,1)
        [HDR] _ColorB ("Highlight color", Color) = (1,.95,.7,1)
        [HDR] _ColorC ("Second color", Color) = (1,.2,.04,1)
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
            #include "FinalForm.cginc"

            // Lightning from a point outward: a crooked line with a faint glow around it.
            float bolt(float2 p, float turn, float seed, float width) {
                p = rotate(p, turn);
                float bend = ((noise(float2(p.y * 5, seed * 17.3)) - .5) * .3 + (noise(float2(p.y * 19, seed * 31.7)) - .5) * .09) * smoothstep(0, .25, -p.y);
                float d = abs(p.x - bend);
                return (smoothstep(width, 0, d) + .25 * smoothstep(width * 9, 0, d)) * step(p.y, 0);
            }

            // Where a point is along a blade in the painting, from 0 to 1, and how far away from it.
            float2 along(float2 uv, float2 from, float2 to, float2 scale) {
                float2 way = (to - from) * scale, q = (uv - from) * scale;
                float at = saturate(dot(q, way) / dot(way, way));
                return float2(at, length(q - way * at));
            }

            // A gleam that runs along a blade once in a while, with a star of light where it is.
            float gleam(float2 b, float clock, float width) {
                float at = frac(clock) * 2.6;
                return smoothstep(.13, 0, abs(b.x - at)) * smoothstep(width, 0, b.y) + .35 * smoothstep(.05, 0, abs(b.x - at)) * smoothstep(width * 5, 0, b.y);
            }

            float eye(float2 uv, float2 place, float2 scale, float size) {
                float2 q = (uv - place) * scale;
                return smoothstep(size, 0, length(q)) + .6 * smoothstep(size * 4, 0, abs(q.x)) * smoothstep(size * .4, 0, abs(q.y));
            }

            // Rain that is driven by the wind.
            float rain(float2 q, float cells, float t) {
                q = rotate(q, .55);
                q = float2(q.x * cells, q.y * cells * .11 + t * 1.9);
                float column = floor(q.x);
                q.y += hash(float2(column, 3.7)) * 9;
                float seed = hash(float2(column, floor(q.y)));
                return smoothstep(.09, 0, abs(frac(q.x) - .5)) * smoothstep(0, .25, frac(q.y)) * smoothstep(.75, .3, frac(q.y)) * step(.5, seed);
            }

            // Things that sail down and turn: petals, feathers.
            float falling(float2 q, float size, float2 shape, float t, float share, out float turn) {
                float2 cell = floor(q), local = frac(q) - .5 - (float2(hash(cell + 3.1), hash(cell + 7.7)) - .5) * .5;
                turn = t * (.6 + hash(cell)) + hash(cell + 2.2) * 6;
                local = rotate(local, turn) / size;
                return smoothstep(.25, 0, abs(local.y) - shape.y * saturate(1 - local.x * local.x / (shape.x * shape.x))) * step(abs(local.x), shape.x) * step(share, hash(cell + 9.4));
            }

            float4 frag(v2f i) : SV_Target {
                float t = _Time.y * _Speed;
                float2 uv = i.uv;
                float2 scale = float2(_MainTex_TexelSize.z / _MainTex_TexelSize.w, 1);
                float2 p = (uv - _Center.xy) * scale;
                float r = length(p);
                float breath = .5 + .5 * sin(t * 1.15);
                float top = smoothstep(.45, .8, uv.y), side = smoothstep(.12, .42, abs(uv.x - .5));

                // Bend the picture slightly: wind in the grass, drifting cloth, heat, a breathing fox or a breathing spirit.
                float2 bend = 0;
                if (_Style < .5) bend = float2((noise(float2(uv.x * 7 - t * 1.6, uv.y * 9)) - .5) * .008 * smoothstep(.4, .05, uv.y), 0) + float2(0, sin(uv.x * 9 + t * .8) * .0035) * top * smoothstep(.45, .3, uv.x);
                else if (_Style < 1.5) bend = float2(0, sin(uv.x * 11 - t * 2.1)) * .0055 * smoothstep(.55, .85, uv.x) * smoothstep(.45, .6, uv.y);
                else if (_Style < 2.5) bend = float2(noise(uv * float2(14, 8) - float2(0, t * 2.3)) - .5, 0) * .008 * max(side, smoothstep(.4, .1, uv.y));
                else if (_Style < 3.5) bend = float2(sin(uv.y * 8 + t * .9), cos(uv.x * 7 + t * .8)) * .0045 * smoothstep(.1, .3, length((uv - float2(.6, .5)) * scale * float2(1.6, .8)));
                else bend = (uv - float2(.62, .6)) * -.008 * breath * smoothstep(.35, .55, uv.y);

                float4 art = tex2D(_MainTex, uv + bend);
                float light = sqrt(dot(saturate(art.rgb), float3(.3, .59, .11)));
                float behind = smoothstep(.1, .42, light);
                float bright = smoothstep(.55, .95, light);
                float3 glow = 0;
                float shade = 1;

                if (_Style < .5) {
                    // Rain in the wind. Lightning wakes the dragon, and a gleam runs along the drawn blade.
                    float flash = 0;
                    float sky = smoothstep(.42, .72, uv.y) * lerp(.15, 1, behind) * smoothstep(.36, .16, abs(uv.x - .14));
                    for (int n = 0; n < 2; n++) {
                        float clock = t * .27 + n * .41, slot = floor(clock), age = frac(clock);
                        float seed = hash(float2(slot, n * 7.1 + 1.3));
                        float now = exp(-age * 9) * (.45 + .55 * step(.4, noise(float2(t * 27, n * 9))));
                        float2 q = (uv - float2(.08 + .24 * seed, 1.04)) * scale;
                        float strike = bolt(q, (seed - .5) * .9, seed * 9 + floor(age * 14) * .37, .007) * smoothstep(-.75, -.2, q.y);
                        glow += lerp(_ColorA.rgb, _ColorB.rgb, saturate(strike)) * strike * now * sky * 1.6;
                        flash += now;
                    }
                    float body = smoothstep(.5, .28, abs(uv.x - .16)) * smoothstep(.4, .62, uv.y) * smoothstep(.44, .38, uv.x);
                    glow += _ColorA.rgb * flash * (.16 + .5 * light) * lerp(.25, 1, top) * .5;
                    // The light travels through the scales.
                    float scales = pow(noise(uv * scale * float2(20, 15) + float2(0, -t * .5)), 2) * smoothstep(.3, .75, noise(uv * scale * 3.2 - t * .4));
                    glow += _ColorA.rgb * body * scales * light * (.8 + flash);
                    glow += _ColorB.rgb * eye(uv, _Center.xy, scale, .013) * (.3 + .4 * breath + flash) + float3(1, .75, .2) * smoothstep(.05, 0, r) * .3;
                    float cloud = fbm(float2(uv.x * scale.x * 2.2 - t * .22, uv.y * 3.4) + fbm(uv * scale * 3 - t * .1) * .9);
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, cloud) * smoothstep(.45, .85, cloud) * lerp(.1, .55, behind) * smoothstep(.3, .8, uv.y) * .6;
                    glow += _ColorB.rgb * (rain(uv * scale, 34, t * 1.25) * .3 + rain(uv * scale + 2.7, 58, t * 1.6) * .2) * lerp(.5, 1.1, behind) * (1 + flash);
                    glow += _ColorB.rgb * gleam(along(uv, float2(.2, .37), float2(.86, .135), scale), t * .24, .022) * 1.2;
                    glow += _ColorB.rgb * gleam(along(uv, float2(.78, .5), float2(1, .29), scale), t * .24 + .55, .018);
                } else if (_Style < 1.5) {
                    // The moon burns. Smoke crawls through the dark, feathers fall, and only her eyes and the blade shine.
                    float red = saturate((art.r - max(art.g, art.b)) * 2.4);
                    float moon = smoothstep(.19, .16, r) * red;
                    float boil = fbm(uv * scale * 8 + float2(t * .14, fbm(uv * scale * 6 - t * .16) * 1.5));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(.5, .85, boil)) * moon * smoothstep(.34, .8, boil) * (.45 + .3 * breath);
                    float2 dir = p / max(r, .001);
                    float ray = noise(dir * 3.2 + t * .1) * .6 + noise(dir * 7 - t * .08 + 5) * .4;
                    glow += _ColorA.rgb * smoothstep(.12, .18, r) * smoothstep(.6, .15, r) * (.1 + .08 * breath + .34 * smoothstep(.45, .9, ray)) * lerp(.05, 1, behind);
                    glow += _ColorA.rgb * ring(r, .165 + .004 * breath, .014) * .35 * behind;
                    float2 q = uv * scale * float2(1.7, 3) + float2(t * .13, -t * .03);
                    float mist = fbm(q + fbm(q * 1.5 - t * .09) * 1.5);
                    float low = smoothstep(.75, 0, uv.y);
                    glow += lerp(_ColorC.rgb, float3(.35, .45, .55), .35) * smoothstep(.42, .85, mist) * (.25 + .75 * low) * .55 * lerp(.45, 1, behind);
                    shade *= 1 - .5 * smoothstep(.5, .25, mist) * low * .6;
                    float2 b = along(uv, float2(.3, .31), float2(.03, .06), scale);
                    glow += _ColorA.rgb * (pow(smoothstep(.1, 0, b.y), 2) * (.2 + .16 * breath) + smoothstep(.018, 0, b.y) * .3) + _ColorB.rgb * gleam(b, t * .3, .02) * 1.1;
                    // Drops of light fall off the blade.
                    glow += _ColorA.rgb * sparks((uv - float2(0, .02)) * scale * float2(1, -1), 26, .16, t) * smoothstep(.2, .03, abs(uv.y - .17 + .0 * uv.x)) * smoothstep(.36, .25, uv.x) * .9;
                    glow += _ColorA.rgb * (eye(uv, float2(.344, .66), scale, .016) + .6 * eye(uv, float2(.372, .68), scale, .012)) * (.8 + .4 * breath);
                    glow += _ColorA.rgb * red * (1 - moon) * pow(noise(uv * scale * 6 - float2(t * .9, 0)), 2) * .8;
                    for (int n = 0; n < 2; n++) {
                        float turn;
                        float feather = falling(uv * scale * (3 + n * 1.7) + float2(sin(t * .5 + uv.y * 3 + n) * .35 - t * .12, t * (.24 + n * .1)), .12, float2(1, .2), t, .66, turn);
                        shade *= 1 - .85 * feather * lerp(.4, 1, behind);
                    }
                } else if (_Style < 2.5) {
                    // Everything around him burns, and the eyes of the mask are the hottest part of it.
                    float warm = saturate((art.r - art.b) * 1.5);
                    float2 q = float2(uv.x * scale.x * 5, uv.y * 3.4 - t * 1.05);
                    float flame = fbm(q + fbm(q * 1.6 - t * .22) * 1.1);
                    float3 fire = lerp(_ColorC.rgb, _ColorA.rgb, smoothstep(.32, .6, flame));
                    fire = lerp(fire, _ColorB.rgb, smoothstep(.62, .88, flame));
                    float tall = saturate((flame - .3) * 2.3 - uv.y * lerp(2.6, 1.35, side));
                    glow += fire * smoothstep(0, .4, tall) * lerp(.18, .9, behind) * .85;
                    glow += fire * warm * bright * smoothstep(.35, .75, flame) * smoothstep(.6, .3, uv.y) * .7;
                    float2 b = along(uv, float2(.35, .555), float2(1, .14), scale);
                    float veins = pow(saturate(1 - abs(fbm(uv * scale * float2(13, 13) + float2(-t * .1, 0)) - .5) * 9), 2);
                    glow += _ColorA.rgb * smoothstep(.055, .01, b.y) * veins * (.5 + .5 * sin(t * 1.7 - b.x * 7)) * 1.1;
                    glow += _ColorA.rgb * smoothstep(.2, 0, b.y) * (.08 + .07 * breath) + _ColorB.rgb * gleam(b, t * .22, .05) * .55;
                    float glare = .7 + .3 * noise(float2(t * 6, 2));
                    float eyes = eye(uv, float2(.474, .757), scale, .014) + eye(uv, float2(.514, .757), scale, .014);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .55) * eyes * glare * 1.1 + _ColorC.rgb * smoothstep(.14, 0, r) * (.12 + .2 * breath);
                    // Hot breath leaves the mask.
                    float puff = frac(t * .27);
                    float2 out_ = (uv - float2(.495, .7 - puff * .05)) * scale;
                    glow += _ColorA.rgb * smoothstep(.05 + puff * .16, 0, length(out_ * float2(.7, 1.2))) * smoothstep(.3, .75, fbm(uv * scale * 11 - float2(0, t))) * (1 - puff) * smoothstep(0, .1, puff) * .4;
                    float smoke = fbm(float2(uv.x * scale.x * 2 + t * .1, uv.y * 2.4 - t * .2) + fbm(uv * 4 - t * .12));
                    shade *= 1 - .38 * smoothstep(.45, .8, smoke) * smoothstep(.45, .95, uv.y) * behind;
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .3) * (sparks(uv * scale - float2(t * .06, 0), 12, .28, t) + sparks(uv * scale + float2(3.7 - t * .1, 0), 20, .46, t)) * lerp(.5, 1, behind) * smoothstep(1.15, .3, uv.y) * 1.2;
                } else if (_Style < 3.5) {
                    // Blue fire burns on the fox without hurting it, small flames circle her, and it never stops snowing.
                    float white = smoothstep(.5, .85, light) * saturate(1 - (art.r - art.b) * 5);
                    float2 q = float2(uv.x * scale.x * 5.5, uv.y * 3.6 - t * .75);
                    float flame = fbm(q + fbm(q * 1.5 - t * .2) * 1.2);
                    float fox = smoothstep(.6, .3, uv.x) * smoothstep(.3, .55, uv.y);
                    float3 fire = lerp(_ColorC.rgb, _ColorA.rgb, smoothstep(.34, .58, flame));
                    fire = lerp(fire, _ColorB.rgb, smoothstep(.62, .85, flame));
                    glow += fire * smoothstep(.4, .75, flame) * (white * (.22 + .5 * fox));
                    // Flames rise from its back.
                    float back = .93 - .55 * abs(uv.x - .36);
                    float rise = saturate((flame - .28) * 2.2 - abs(uv.y - back + .04) * 6) * smoothstep(.24, .08, abs(uv.x - .4));
                    glow += fire * smoothstep(0, .4, rise) * .9;
                    // A shimmer runs from the root of the tails to their tips.
                    float run = pow(.5 + .5 * sin(length((uv - float2(.6, .55)) * scale) * 9 - t * 1.5), 5);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .3) * white * run * .32;
                    glow += float3(1, .5, .16) * eye(uv, _Center.xy, scale, .015) * (.75 + .35 * breath);
                    for (int n = 0; n < 5; n++) {
                        float a = t * .55 + n * 1.2566, depth = sin(a);
                        float2 at = float2(.61, .5) + float2(cos(a) * .33, depth * .1 + .035 * sin(t * 1.6 + n * 2));
                        float2 o = (uv - at) * scale;
                        o.x += (noise(float2(uv.y * 22 - t * 3, n * 5)) - .5) * .03 * smoothstep(-.02, .07, o.y);
                        float wisp = smoothstep(.028, 0, length(o * float2(1.25, o.y > 0 ? .5 : 1.2)));
                        // Those behind her are hidden by everything that is bright and red.
                        float seen = depth > 0 ? smoothstep(.13, .2, abs(uv.x - .615)) * .55 : 1;
                        glow += (lerp(_ColorA.rgb, _ColorB.rgb, wisp) * wisp * 1.1 + _ColorA.rgb * smoothstep(.13, 0, length(o)) * .3) * seen;
                    }
                    float2 s = uv * scale * float2(1, -1);
                    s.x += t * .06 + sin(uv.y * 5 + t * .5) * .03;
                    glow += float3(.85, .93, 1) * (sparks(s, 11, .11, t * .8) + sparks(s + 4.4, 17, .17, t * .8) + .7 * sparks(s + 8.1, 27, .22, t)) * .55;
                    float mist = fbm(float2(uv.x * scale.x * 1.8 + t * .12, uv.y * 3.2) + fbm(uv * 4 - t * .08) * 1.3);
                    glow += _ColorA.rgb * smoothstep(.45, .85, mist) * smoothstep(.45, 0, uv.y) * .35;
                } else {
                    // The spirit behind him breathes. Gold moves under its skin, and dust rises where the old man stands.
                    float gold = saturate((art.r - art.b) * 2.2) * smoothstep(.25, .6, light);
                    float ghost = smoothstep(.3, .6, uv.y + .35 * abs(uv.x - .62)) * smoothstep(.12, .3, uv.x);
                    float2 q = uv * scale * 3.4 + float2(-t * .08, -t * .3);
                    float flow = fbm(q + fbm(q * 1.7 + t * .12) * 1.5);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(.55, .85, flow)) * gold * ghost * smoothstep(.38, .75, flow) * (.35 + .35 * breath);
                    float2 dir = p / max(r, .001);
                    float ray = noise(dir * 3 + t * .09) * .6 + noise(dir * 6.5 - t * .07 + 4) * .4;
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, .6) * smoothstep(.42, .9, ray) * smoothstep(.2, .45, r) * smoothstep(.95, .3, r) * (.3 + .2 * breath) * smoothstep(.5, .72, uv.y);
                    float wave = frac(t * .16);
                    glow += _ColorA.rgb * ring(r, wave * 1.3, .09) * (1 - wave) * gold * .7;
                    // Both of them have their eyes closed. Now and then those of the spirit are not.
                    float open_ = smoothstep(.72, .8, frac(t * .13)) * smoothstep(1, .93, frac(t * .13));
                    glow += _ColorB.rgb * eye(uv, _Center.xy, scale, .02) * open_ * 1.2;
                    float2 b = along(uv, float2(.345, .74), float2(.005, .985), scale);
                    glow += _ColorB.rgb * (smoothstep(.1, 0, b.y) * (.1 + .1 * breath) + gleam(b, t * .25, .02) * 1.3);
                    float2 m = float2(uv.x * scale.x * 1.6 - t * .14, uv.y * 2.8 + t * .03);
                    float mist = fbm(m + fbm(m * 1.6 - t * .1) * 1.5);
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, mist) * smoothstep(.42, .85, mist) * (smoothstep(.55, 0, uv.y) + .6 * smoothstep(.4, .05, uv.x)) * .55;
                    glow += _ColorA.rgb * (sparks(uv * scale, 13, .1, t) + sparks(uv * scale + 3.7, 21, .17, t)) * (.35 + .45 * smoothstep(.7, .1, uv.y));
                }

                // Screen blend keeps the painting visible under strong light.
                float3 light3 = saturate(glow * _Strength);
                float3 color = 1 - (1 - saturate(art.rgb) * shade) * (1 - light3);
                return float4(color * i.color.rgb, art.a * i.color.a);
            }
            ENDCG
        }
    }
}
