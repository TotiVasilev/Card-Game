// The living final forms of the DB Buu Saga. Works like Final Form, with its own effects that follow what is
// painted on each picture.
Shader "Cards/Final Form Heroes" {
    Properties {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [Enum(Candy Storm,0,Super Ghosts,1,Final Explosion,2,Third Level,3,Fusion,4)] _Style ("Style", Float) = 0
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
                // Straight pieces with sharp corners between them.
                float2 at = float2(p.y * 9, p.y * 27), place = floor(at), part = frac(at);
                float wide = lerp(hash(float2(place.x, seed * 17.3)), hash(float2(place.x + 1, seed * 17.3)), part.x) - .5;
                float small = lerp(hash(float2(place.y, seed * 31.7)), hash(float2(place.y + 1, seed * 31.7)), part.y) - .5;
                float bend = (wide * .26 + small * .075) * smoothstep(0, .2, -p.y);
                float d = abs(p.x - bend);
                return (smoothstep(width, 0, d) + .25 * smoothstep(width * 9, 0, d)) * step(p.y, 0);
            }

            // Little stars with four points that light up one after the other.
            float stars(float2 p, float cells, float t) {
                p *= cells;
                float2 cell = floor(p), local = frac(p) - .5 - (float2(hash(cell + 3.1), hash(cell + 7.7)) - .5) * .6;
                float on = pow(saturate(sin(t * (1 + hash(cell)) * 1.6 + hash(cell + 4.4) * 40)), 10);
                float2 a = abs(local);
                float star = smoothstep(.07, 0, length(local)) + smoothstep(.36 * on, 0, a.x) * smoothstep(.03, 0, a.y) + smoothstep(.36 * on, 0, a.y) * smoothstep(.03, 0, a.x);
                return star * on * step(.5, hash(cell + 9.4));
            }

            // Glitter on foil: tiny facets that catch a light passing by.
            float foil(float2 p, float t) {
                float facet = noise(p * 74) * .65 + noise(p * 31 + 9) * .5;
                return pow(.5 + .5 * sin(facet * 21 + t * 2.3 + (p.x + p.y) * 7), 6);
            }

            // Tongues of an aura that run away from a line of the body.
            float flames(float2 p, float t) {
                float2 q = float2(p.x * 7, p.y * 2.6 - t * 1.9);
                return smoothstep(.42, .8, fbm(q + fbm(q * 1.7 - float2(0, t * .8)) * .9));
            }

            // How far this place belongs to a spot on the picture, from 0 to 1.
            float around(float2 uv, float2 spot, float2 size) { return smoothstep(1, .25, length((uv - spot) / size)); }

            // Lightning that jumps to another place and shape a few times each second, and rests in between.
            float strike(float2 uv, float2 scale, float2 from, float n, float t, float width) {
                float clock = t * .8 + n * .37, slot = floor(clock), age = frac(clock);
                float on = exp(-age * 4.5) * (.35 + .65 * step(.35, noise(float2(t * 27, n * 9)))) * step(.25, hash(float2(slot, n + 8.8)));
                float2 p = (uv - from) * scale;
                return bolt(p, hash(float2(slot, n + 1.3)) * 6.28318, hash(float2(slot + floor(age * 7), n)) * 9, width) * smoothstep(.62, .3, length(p)) * on;
            }

            fixed4 frag(v2f i) : SV_Target {
                float t = _Time.y * _Speed;
                float2 uv = i.uv;
                float2 scale = float2(_MainTex_TexelSize.z / _MainTex_TexelSize.w, 1);
                float2 bend = 0;
                float2 ghosts[5] = { float2(.75, .81), float2(.22, .59), float2(.78, .49), float2(.22, .20), float2(.75, .18) };

                if (_Style < .5) {
                    // The huge face behind him breathes.
                    float2 face = float2(.78, .60);
                    bend = (uv - face) * -.035 * (.5 + .5 * sin(t * 1.5)) * around(uv, face, float2(.36, .4)) * smoothstep(.5, .62, uv.x + (uv.y - .6) * .1);
                } else if (_Style < 1.5) {
                    // Every ghost floats in its own time.
                    for (int g = 0; g < 5; g++)
                        bend += float2(sin(t * 1.3 + g * 2.1), cos(t * 1.7 + g * 1.3)) * float2(.011, .013) * around(uv, ghosts[g], float2(.25, .2));
                } else if (_Style < 2.5) bend = (float2(noise(uv * 5 + float2(t * .5, 0)), noise(uv * 5 - float2(0, t * .45))) - .5) * .014 * smoothstep(.2, .04, uv.y);
                else if (_Style < 3.5) {
                    // His long hair and the aura move in the wind of his own power.
                    float hair = smoothstep(.72, .86, uv.x) * smoothstep(.4, .55, uv.y);
                    bend = float2(sin(uv.y * 24 - t * 5) + .6 * sin(uv.y * 41 - t * 7.3), 0) * .0035 * hair;
                } else bend = (float2(noise(uv * 9 - float2(t * 2.6, 0)), noise(uv * 9 + float2(t * 2.2, 5))) - .5) * .014 * around(uv, float2(.1, .57), float2(.36, .3)) * smoothstep(.4, .2, uv.x);

                fixed4 art = tex2D(_MainTex, uv + bend);
                float light = sqrt(dot(saturate(art.rgb), float3(.3, .59, .11)));
                float2 p = (uv - _Center.xy) * scale;
                float r = length(p);
                float2 dir = p / max(r, .001);
                float bright = smoothstep(.55, .95, light);
                float3 glow = 0;

                if (_Style < .5) {
                    // All of his power gathers above the raised hand and beats down through pillars of light.
                    float beat = .5 + .5 * sin(t * 2.6) * sin(t * 1.1 + 1);
                    glow += _ColorB.rgb * smoothstep(.2, 0, r) * (.2 + .5 * beat) + _ColorA.rgb * smoothstep(.55, .05, r) * (.1 + .24 * beat);
                    float rays = noise(dir * 5 + float2(t * .5, 3)) * noise(dir * 12 + float2(9, -t * .4));
                    glow += _ColorA.rgb * smoothstep(.18, .6, rays) * smoothstep(.8, .06, r) * .5;
                    float pink = saturate((art.r - art.g) * 1.9);
                    float pillar = fbm(float2(uv.x * 15 + uv.y * 1.6, uv.y * 1.3 + t * 1.5));
                    glow += _ColorA.rgb * smoothstep(.5, .8, pillar) * smoothstep(.05, .5, uv.y) * pink * .55;
                    // The bolts and shards that are painted already flicker and glitter.
                    float spark = saturate((min(art.r, art.b) - art.g * 1.1) * 2.6) * bright;
                    glow += _ColorA.rgb * spark * (.1 + .9 * smoothstep(.45, .8, noise(uv * 6 + float2(0, t * 5))));
                    float shard = saturate((art.b - art.g) * 4 - .5) * smoothstep(.62, .35, light) * smoothstep(.2, .36, light);
                    glow += lerp(_ColorC.rgb, _ColorB.rgb, .3) * shard * foil(uv * scale, t) * .8;
                    for (int n = 0; n < 3; n++) glow += lerp(_ColorA.rgb, _ColorB.rgb, .45) * strike(uv, scale, _Center.xy + float2(.02, -.02) * n, n, t, .0055) * 1.2;
                    glow += _ColorA.rgb * strike(uv, scale, float2(.12, .2), 5, t, .005) + _ColorA.rgb * strike(uv, scale, float2(.86, .22), 7, t, .005);
                    float glare = .55 + .45 * sin(t * 1.5);
                    float eyes = smoothstep(.055, 0, length((uv - float2(.68, .577)) * scale)) + smoothstep(.055, 0, length((uv - float2(.823, .587)) * scale));
                    glow += float3(1, .12, .3) * eyes * (.25 + .6 * glare);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .5) * (sparks(uv * scale, 12, .26, t) + sparks(uv * scale + 3.7, 19, .4, t)) * .9;
                } else if (_Style < 1.5) {
                    // Golden rays shoot out from behind him, and the ghosts shine when they come closer.
                    float gold = saturate((min(art.r, art.g) - art.b) * 2.2);
                    float angle = atan2(p.y, p.x);
                    float run = frac(r * 1.7 - t * .75 + hash(floor(angle * 9)) * 1);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .3) * gold * pow(1 - run, 5) * smoothstep(.1, .3, r) * 1.1;
                    glow += _ColorA.rgb * gold * foil(uv * scale, t) * .55;
                    float rays = noise(dir * 7 + float2(t * .2, 3)) * noise(dir * 16 + float2(9, -t * .16));
                    glow += _ColorA.rgb * smoothstep(.2, .6, rays) * smoothstep(1, .1, r) * smoothstep(.08, .25, r) * .35;
                    float white = smoothstep(.5, .85, light) * smoothstep(-.02, .1, art.b - art.r);
                    for (int g = 0; g < 5; g++) {
                        float close = around(uv, ghosts[g], float2(.27, .22));
                        float breath = pow(.5 + .5 * sin(t * 1.7 + g * 1.3), 3);
                        float rim = pow(.5 + .5 * sin(length((uv - ghosts[g]) * scale) * 24 - t * 4 + g), 4);
                        glow += _ColorC.rgb * white * close * (.05 + .3 * breath + .35 * rim * breath);
                    }
                    float aura = flames(p, t) * around(uv, float2(.5, .72), float2(.36, .34));
                    glow += _ColorA.rgb * aura * gold * .7;
                    glow += _ColorB.rgb * stars(uv * scale + 1.7, 7, t) * .8 + _ColorC.rgb * sparks(uv * scale, 15, .14, t) * .7;
                } else if (_Style < 2.5) {
                    // The last of his life burns: light swells up from the ground, and gold runs over the torn foil.
                    float swell = pow(.5 + .5 * sin(t * 1.25), 2);
                    float ground = length((uv - float2(.6, -.04)) * scale * float2(.75, 1.25));
                    glow += _ColorB.rgb * smoothstep(.4, 0, ground) * (.12 + .4 * swell) + _ColorA.rgb * smoothstep(.95, .1, ground) * (.05 + .22 * swell);
                    float2 up = (uv - float2(.6, -.04)) * scale; float2 way = up / max(length(up), .001);
                    float rays = noise(way * 6 + float2(t * .22, 3)) * noise(way * 13 + float2(9, -t * .18));
                    glow += _ColorA.rgb * smoothstep(.2, .6, rays) * smoothstep(1.15, .1, length(up)) * (.12 + .38 * swell);
                    float gold = saturate((min(art.r, art.g * 1.35) - art.b * 1.4) * 1.7) * smoothstep(.5, .75, light);
                    float sweep = smoothstep(.17, 0, abs(rotate(uv * scale, .75).x - (frac(t * .21) * 2.4 - .9)));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .4) * gold * (.75 * sweep + .5 * foil(uv * scale, t));
                    // Bolts around his body, blue like the painted ones.
                    float painted = saturate((min(art.g, art.b) - art.r) * 2.4) * smoothstep(.5, .85, light);
                    glow += _ColorC.rgb * painted * (.15 + smoothstep(.45, .75, noise(uv * 7 + float2(0, t * 6))));
                    glow += _ColorC.rgb * (strike(uv, scale, float2(.62, .72), 0, t, .005) + strike(uv, scale, float2(.55, .4), 1, t, .005) + strike(uv, scale, float2(.74, .5), 2, t, .005)) * 1.2;
                    float mark = length((uv - float2(.215, .632)) * scale * float2(.9, 1.4));
                    float curse = pow(.5 + .5 * sin(t * 2.1), 3);
                    glow += float3(1, .1, .28) * smoothstep(.085, 0, mark) * (.12 + .75 * curse);
                    float2 q = uv * float2(3, 4.5) + float2(t * .1, -t * .16);
                    float smoke = fbm(q + fbm(q * 1.6 - t * .1) * 1.4);
                    glow += lerp(_ColorA.rgb, float3(1, .95, .85), .6) * smoothstep(.45, .85, smoke) * smoothstep(.3, .02, uv.y) * (.25 + .3 * swell);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .5) * (sparks(uv * scale, 11, .3, t) + sparks(uv * scale + 5.1, 18, .46, t)) * 1.1;
                } else if (_Style < 3.5) {
                    // The third level: a roaring aura, lightning over his whole body, and the halo of someone on borrowed time.
                    float roar = .6 + .4 * sin(t * 3.1) * sin(t * 1.3 + 1);
                    float yellow = saturate((min(art.r, art.g) - art.b) * 1.8);
                    float fire = flames(float2(p.x, p.y * .8), t * 1.25);
                    float edge = smoothstep(.12, .42, abs(p.x) + .12 * noise(float2(uv.y * 6, t)));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, fire * .6) * fire * edge * (.16 + .75 * yellow) * roar * .8;
                    float streak = noise(float2(uv.x * 34, uv.y * 2.2 - t * 3.4)) * noise(float2(uv.x * 13, uv.y * 1.4 - t * 2.3));
                    glow += _ColorA.rgb * smoothstep(.4, .75, streak) * edge * yellow * .7;
                    glow += _ColorA.rgb * smoothstep(.75, .1, r) * (.04 + .1 * roar);
                    float hair = yellow * smoothstep(.55, .75, uv.x) * smoothstep(.42, .6, uv.y);
                    glow += _ColorB.rgb * hair * pow(.5 + .5 * sin(uv.y * 15 - t * 4 + uv.x * 6), 4) * .45;
                    float painted = saturate((min(art.g, art.b) - art.r * .92) * 3) * smoothstep(.6, .9, light);
                    glow += _ColorC.rgb * painted * (.1 + 1.1 * smoothstep(.5, .78, noise(uv * 8 + float2(3, t * 7))));
                    for (int n = 0; n < 4; n++) glow += lerp(_ColorC.rgb, 1, .3) * strike(uv, scale, float2(.62 + .1 * sin(n * 2.4), .74 - n * .16), n, t, .005) * 1.25;
                    float2 halo = (uv - float2(.425, .985)) * scale * float2(1, 3.6);
                    glow += _ColorB.rgb * smoothstep(.07, 0, abs(length(halo) - .078)) * (.35 + .3 * sin(t * 1.9));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .5) * (sparks(uv * scale, 12, .5, t) + sparks(uv * scale + 3.7, 19, .75, t)) * edge;
                } else {
                    // The blast leaves his hand without an end. Blue foil glitters around him, and stars light up.
                    float surge = .6 + .4 * sin(t * 4.1) * sin(t * 1.7 + 1);
                    float2 away = rotate(p, .1);
                    float width = .06 + .34 * saturate(-away.x / .3);
                    float flow = fbm(float2(away.x * 9 + t * 7, away.y * 13 + sin(t * 3) * .3));
                    float stream = smoothstep(width, width * .2, abs(away.y)) * smoothstep(.05, -.03, away.x);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(.35, .7, flow)) * stream * smoothstep(.3, .72, flow) * (.45 + .6 * surge);
                    glow += _ColorB.rgb * smoothstep(.16, 0, r) * (.12 + .4 * surge) + _ColorA.rgb * smoothstep(.55, .05, r) * (.05 + .16 * surge);
                    float shock = frac(t * .9);
                    glow += _ColorB.rgb * ring(length(p * float2(1.7, 1)), .05 + shock * .4, .03 + .03 * shock) * pow(1 - shock, 2) * .6;
                    float yellow = saturate((min(art.r, art.g) - art.b) * 1.7);
                    float2 body = (uv - float2(.6, .5)) * scale;
                    glow += _ColorA.rgb * flames(body, t) * yellow * smoothstep(.1, .3, length(body)) * .7;
                    float blue = saturate((art.b - art.r) * 2) * smoothstep(.4, .7, light) * smoothstep(.12, .3, length(body));
                    float sweep = smoothstep(.2, 0, abs(frac(atan2(body.y, body.x) / 6.28318 - t * .16) - .5));
                    glow += _ColorC.rgb * blue * (.7 * foil(uv * scale, t) + .7 * sweep);
                    glow += lerp(_ColorB.rgb, _ColorC.rgb, .3) * stars(uv * scale + .9, 6, t) * 1.2;
                    glow += lerp(_ColorC.rgb, 1, .3) * (strike(uv, scale, float2(.56, .3), 1, t, .0045) + strike(uv, scale, float2(.7, .6), 2, t, .0045)) * .9;
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .5) * (sparks(uv * scale, 12, .35, t) + sparks(uv * scale + 3.7, 19, .5, t)) * .9;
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
