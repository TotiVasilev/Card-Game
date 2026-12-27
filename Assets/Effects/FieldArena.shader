// Turns a field card's artwork into one half of the table: cropped to the wide shape, darkened so cards stay
// readable, faded out toward the other player and brought to life.
Shader "Cards/Field Arena" {
    Properties {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        [Enum(Golden Light,0,Burning Cracks,1,Glowing Water,2,Scrap Dust,3,Boiling,4,Fire Pit,5,Ancient Forest,6,Blood Moon,7,Bone Den,8,Convergence,9,Wheel of Elements,10,Soul Well,11,Power Grid,12,Assembly Line,13,Orbital Lance,14,Hatching Grounds,15,Dragon Graveyard,16,Burning Peak,17,Gravity Room,18,Planet Namek,19,Dying Planet,20,Cell Games,21,Time Chamber,22,Spaceship,23,Inside Buu,24,House,25,Sacred World,26,Bamboo Forest,27,Burning Dojo,28,Blossom Bridge,29)] _Style ("Style", Float) = 0
        _ColorA ("Main color", Color) = (1,.7,.3,1)
        _ColorB ("Highlight color", Color) = (1,.9,.6,1)
        _Focus ("Height in the artwork to show (0 to 1)", Range(0,1)) = .5
        _Brightness ("Brightness", Range(0,1)) = .55
        _Speed ("Speed", Range(0,3)) = 1
        [HideInInspector] _Aspect ("Width / height on screen", Float) = 3
        [HideInInspector] _FadeTop ("1: fades at the top, 0: at the bottom", Float) = 1
        [HideInInspector] _Reveal ("Reveal", Float) = 1
        [HideInInspector] _Pulse ("Pulse", Float) = 0
        [HideInInspector] _Heat ("How much has built up", Float) = 0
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
            float4 _ColorA, _ColorB;
            float _Style, _Focus, _Brightness, _Speed, _Aspect, _FadeTop, _Reveal, _Pulse, _Heat;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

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

            // Someone is welding: a flickering light in changing places, with sparks falling from it.
            float3 welding(float2 p, float t, float n) {
                float clock = t * .28 + n * .43, slot = floor(clock), age = frac(clock);
                float2 place = float2(hash(float2(slot, n + 1.7)) * _Aspect, .3 + .5 * hash(float2(slot, n + 6.1)));
                float on = smoothstep(0, .05, age) * smoothstep(.62, .5, age) * (.35 + .65 * step(.35, noise(float2(t * 24, n * 11))));
                float d = length(p - place);
                float shine = smoothstep(.02, 0, d) * 1.5 + smoothstep(.4, 0, d) * .22;
                float falling = 0;
                for (int k = 0; k < 6; k++) {
                    float seed = hash(float2(k + n * 7, slot)), life = frac(t * 1.7 + seed);
                    float2 at = place + float2((seed - .5) * .55 * life, (hash(seed + 2.9) * .28) * life - .55 * life * life);
                    falling += smoothstep(.013, 0, length(p - at)) * (1 - life);
                }
                return lerp(_ColorB.rgb, float3(.8, .92, 1), .5) * shine * on + _ColorB.rgb * falling * on * 1.6;
            }

            // Lightning from the top to the bottom of the field, around a place on its width.
            float bolt(float2 p, float place, float seed) {
                float x = place + ((noise(float2(p.y * 3, seed * 17.3)) - .5) * .45 + (noise(float2(p.y * 13, seed * 31.7)) - .5) * .16 + (noise(float2(p.y * 41, seed * 7.9)) - .5) * .06) * smoothstep(1.15, .7, p.y);
                float d = abs(p.x - x);
                return smoothstep(.007, 0, d) + .16 * smoothstep(.09, 0, d);
            }

            float4 frag(v2f i) : SV_Target {
                float t = _Time.y * _Speed;
                float2 p = float2(i.uv.x * _Aspect, i.uv.y);

                // Show a wide strip of the picture without stretching it. It drifts a little, like a slow camera.
                float artAspect = _MainTex_TexelSize.z / _MainTex_TexelSize.w;
                float strip = min(1, artAspect / _Aspect) * .94;
                float2 drift = float2(sin(t * .11), cos(t * .13)) * .012;
                float2 uv = float2(.5 + (i.uv.x - .5) * .94, lerp(strip / 2 + .03, 1 - strip / 2 - .03, _Focus) + (i.uv.y - .5) * strip) + drift;

                if (_Style > 28.5) uv += float2(sin(p.y * 24 + t * 1.2), cos(p.x * 15 + t)) * .0017 * smoothstep(.45, .2, uv.y);
                else if (_Style > 27.5) uv.x += (noise(p * float2(12, 8) - float2(0, t * 1.9)) - .5) * .0055;
                else if (_Style > 26.5) uv.x += sin(t * .7 + p.x * 3) * .0022 * smoothstep(.2, 1, uv.y);
                else if (_Style > 25.5) uv.x += (noise(p * float2(4, 7) + float2(t * .5, 0)) - .5) * .002 * smoothstep(.6, .3, uv.y);
                else if (_Style > 24.5) uv += 0;
                else if (_Style > 23.5) {
                    // Everything in here is alive: the walls swell and sink, and a slow wave runs through them.
                    uv += (uv - .5) * -.014 * sin(t * 1.1);
                    uv += (float2(noise(p * 2.4 + t * .32), noise(p * 2.4 + 7 - t * .28)) - .5) * .016;
                } else if (_Style > 22.5) uv += float2(0, sin(t * .9) * .003);
                else if (_Style > 21.5) uv.x += (noise(p * float2(5, 9) + float2(t * .4, 0)) - .5) * .0025 * smoothstep(.62, .3, uv.y);
                else if (_Style > 20.5) uv += 0;
                else if (_Style > 19.5) uv += (float2(noise(float2(t * 19, 1)), noise(float2(t * 17, 5))) - .5) * .006 * (.25 + _Heat) + float2((noise(p * float2(12, 8) - float2(0, t * 1.8)) - .5) * .006, 0);
                else if (_Style > 18.5) uv += float2(sin(p.y * 26 + t * 1.3), cos(p.x * 14 + t)) * .0016 * smoothstep(.55, .3, uv.y);
                else if (_Style > 17.5) uv.y += (.5 - uv.y) * .012 * pow(.5 + .5 * sin(t * 1.5), 6);
                else if (_Style > 16.5) uv.x += (noise(p * float2(12, 8) - float2(0, t * 1.7)) - .5) * .005;
                else if (_Style > 15.5) uv += 0;
                else if (_Style > 14.5) uv.x += (noise(p * float2(11, 7) - float2(0, t * 1.2)) - .5) * .003;
                else if (_Style > 11.5) uv += 0;
                else if (_Style > 10.5) uv += float2(sin(p.y * 15 + t * 1.1), cos(p.x * 12 + t * .9)) * .0024;
                else if (_Style > 8.5) uv += 0;
                else if (_Style > 7.5) uv.x += (noise(p * float2(9, 5) + float2(t * .8, 0)) - .5) * .003;
                else if (_Style > 5.5) uv += (float2(noise(p * 3 + t * .25), noise(p * 3 - t * .22)) - .5) * .006;
                else if (_Style > 3.5) uv.x += (noise(p * float2(12, 8) - float2(0, t * 1.9)) - .5) * (.004 + .007 * _Heat);
                else if (_Style > 2.5) uv += 0;
                else if (_Style > 1.5) uv += float2(sin(p.y * 22 + t * 1.6), cos(p.x * 17 + t * 1.3)) * .0032;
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
                } else if (_Style < 2.5) {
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
                } else if (_Style < 3.5) {
                    // Dust in the evening sun, and goblins welding something together.
                    color *= .8 + .4 * smoothstep(.3, .7, fbm(p * 1.4 + float2(t * .09, 0)));
                    float2 sun = p - float2(_Aspect * .5, 1.7);
                    float ray = noise(float2(atan2(sun.x, -sun.y) * 11 + t * .1, t * .08)) * noise(float2(atan2(sun.x, -sun.y) * 23 - t * .07, 5));
                    glow += _ColorA.rgb * smoothstep(.16, .6, ray) * .3 * smoothstep(2.8, .4, length(sun));
                    float dust = fbm(p * float2(1.3, 2.6) + float2(t * .2, fbm(p * 2 - t * .07) * 1.3));
                    glow += _ColorA.rgb * smoothstep(.45, .9, dust) * .26;
                    glow += _ColorB.rgb * (motes(p, 8, .03, t) + motes(p + 4.7, 12, .055, t)) * .7;
                    glow += welding(p, t, 0) + welding(p, t, 1);
                } else if (_Style < 4.5) {
                    // Everything that glows red gets hotter with every turn, until the steam blows it all out.
                    float hot = .25 + .75 * _Heat;
                    float red = saturate((art.r - max(art.g, art.b)) * 1.8) * smoothstep(.12, .5, art.r);
                    float pound = .5 + .5 * sin(t * lerp(1.2, 5.5, _Heat));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, red * _Heat * .6) * red * (.15 + hot * (.4 + .45 * pound));
                    float2 q = float2(p.x * 2.6, p.y * 1.7 - t * lerp(.3, .75, _Heat));
                    float steam = fbm(q + fbm(q * 1.5 - t * .1) * 1.5);
                    glow += lerp(float3(.75, .7, .68), _ColorA.rgb, .3 + .3 * _Heat) * smoothstep(.48, .92, steam) * lerp(.12, .22, _Heat);
                    glow += _ColorA.rgb * _Heat * .04 * pound;
                    glow += _ColorB.rgb * (motes(p, 8, .14, t) + motes(p + 2.9, 13, .24, t)) * lerp(.35, 1.1, _Heat);
                } else if (_Style < 5.5) {
                    // The ring of fire flares, floodlights sweep over the arena and embers fly.
                    float warm = saturate((art.r - art.b) * 1.8) * smoothstep(.25, .8, art.r);
                    float flare = fbm(float2(p.x * 6, p.y * 5 - t * 1.6));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(.5, .85, flare)) * warm * (.1 + 1.2 * smoothstep(.36, .8, flare));
                    for (int n = 0; n < 2; n++) {
                        float2 lamp = p - float2(_Aspect * (n ? .88 : .12), 1.25);
                        float aim = (n ? -1 : 1) * (.75 + .35 * sin(t * .5 + n * 2.1));
                        float cone = abs(atan2(lamp.x, -lamp.y) - aim);
                        glow += float3(1, .93, .8) * smoothstep(.13, 0, cone) * smoothstep(2.6, .1, length(lamp)) * .2;
                    }
                    glow += _ColorB.rgb * (motes(p, 8, .16, t) + motes(p + 3.3, 12, .26, t)) * .95;
                } else if (_Style < 6.5) {
                    // Sun between moving leaves, a mist over the ground, fireflies and leaves that sail down.
                    color *= .72 + .55 * smoothstep(.32, .7, fbm(p * 1.7 + float2(t * .1, t * .04)));
                    float2 sun = p - float2(_Aspect * .5, 1.6);
                    float ray = noise(float2(atan2(sun.x, -sun.y) * 12 + t * .1, t * .09)) * noise(float2(atan2(sun.x, -sun.y) * 25 - t * .08, 7));
                    glow += _ColorB.rgb * smoothstep(.15, .6, ray) * .36 * smoothstep(2.7, .4, length(sun));
                    float mist = fbm(p * float2(1.3, 3.2) + float2(t * .1, fbm(p * 2 + t * .06) * 1.2));
                    glow += _ColorA.rgb * smoothstep(.45, .9, mist) * .24;
                    glow += _ColorB.rgb * (motes(p, 6, .02, t) + motes(p + 5.2, 9, .035, t)) * 1.05;
                    for (int n = 0; n < 2; n++) {
                        float2 q = p * (3.4 + n * 1.6) + float2(t * .22 + sin(t * .7 + p.y * 3 + n) * .35, t * (.3 + n * .12));
                        float2 cell = floor(q), local = frac(q) - .5 - (float2(hash(cell + 3.1), hash(cell + 7.7)) - .5) * .5;
                        float turn = t * (.8 + hash(cell)) + hash(cell + 2.2) * 6, s = sin(turn), c = cos(turn);
                        local = float2(c * local.x - s * local.y, s * local.x + c * local.y);
                        float leaf = smoothstep(.012, 0, abs(local.y) - .04 * saturate(1 - local.x * local.x / .0081));
                        glow += lerp(_ColorA.rgb, _ColorB.rgb, hash(cell + 6.3)) * leaf * step(abs(local.x), .09) * step(.72, hash(cell + 9.4)) * (.35 + .25 * c);
                    }
                } else if (_Style < 7.5) {
                    // The higher the moon, the redder the night. When it is up, everything is drowned in its light.
                    float full = smoothstep(.8, 1, _Heat);
                    float red = saturate((art.r - max(art.g, art.b)) * 1.7) * smoothstep(.12, .5, art.r);
                    float breath = .5 + .5 * sin(t * lerp(1, 2.6, _Heat));
                    color *= lerp(.8, 1.12, _Heat);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, red * _Heat * .5) * red * (.1 + .3 * _Heat + (.12 + .3 * _Heat) * breath);
                    float2 moon = p - float2(_Aspect * .5, 1.05);
                    float ray = noise(float2(atan2(moon.x, -moon.y) * 10 + t * .1, t * .12)) * noise(float2(atan2(moon.x, -moon.y) * 21 - t * .09, 2));
                    glow += _ColorA.rgb * smoothstep(.13, .55, ray) * smoothstep(2.6, .2, length(moon)) * (.08 + .26 * _Heat + .12 * full);
                    float wave = frac(t * .22);
                    glow += _ColorB.rgb * smoothstep(.05, 0, abs(length(moon) - wave * 2.4)) * (1 - wave) * .4 * full;
                    float fog = fbm(p * float2(1.4, 3) + float2(-t * .14, fbm(p * 2 + t * .07) * 1.4));
                    glow += _ColorA.rgb * smoothstep(.42, .88, fog) * (.12 + .22 * _Heat);
                    glow += _ColorB.rgb * (motes(p, 8, .06, t) + motes(p + 2.9, 13, .1, t)) * (.3 + .7 * _Heat);
                } else if (_Style > 28.5) {
                    // Petals sail over the water, and the light of the moon lies on it.
                    float pink = saturate((art.r - art.g) * 2.4) * smoothstep(.25, .8, max(art.r, art.b));
                    glow += _ColorA.rgb * pink * (.08 + .22 * pow(noise(p * float2(3, 4) + float2(t * .3, 0)), 2));
                    float2 moon = p - float2(_Aspect * .56, 1.15);
                    float ray = noise(float2(atan2(moon.x, -moon.y) * 8 + t * .08, 3)) * noise(float2(atan2(moon.x, -moon.y) * 17 - t * .07, 8));
                    glow += float3(.6, .7, 1) * smoothstep(.13, .75, ray) * smoothstep(1.7, .1, length(moon)) * .15;
                    float water = saturate((art.b - art.r) * 3) * smoothstep(.55, .25, p.y);
                    glow += float3(.6, .72, 1) * water * pow(noise(float2(p.x * 5, p.y * 26 + t * .8)), 3) * .9;
                    float fog = fbm(p * float2(1.3, 3) + float2(-t * .07, fbm(p * 2 + t * .05)));
                    glow += lerp(_ColorA.rgb, float3(.5, .55, .9), .6) * smoothstep(.48, .9, fog) * smoothstep(.8, .1, p.y) * .22;
                    for (int n = 0; n < 3; n++) {
                        float2 q = p * (3.4 + n * 1.6) + float2(-t * (.2 + n * .07) + sin(t * .6 + p.y * 3 + n) * .3, t * (.2 + n * .08));
                        float2 cell = floor(q), local = frac(q) - .5 - (float2(hash(cell + 3.1), hash(cell + 7.7)) - .5) * .5;
                        float turn = t * (.7 + hash(cell)) + hash(cell + 2.2) * 6, s = sin(turn), c = cos(turn);
                        local = float2(c * local.x - s * local.y, s * local.x + c * local.y);
                        float petal = smoothstep(.02, 0, abs(local.y) - .034 * saturate(1 - local.x * local.x / .0045)) * step(abs(local.x), .067);
                        glow += lerp(_ColorA.rgb, _ColorB.rgb, hash(cell + 6.3)) * petal * step(.5, hash(cell + 9.4)) * (.6 + .3 * cos(turn * 1.3));
                    }
                } else if (_Style > 27.5) {
                    // The roof burns from both sides to the middle, and burning pieces come down.
                    float warm = saturate((art.r - art.b) * 1.8) * smoothstep(.35, .8, art.r);
                    float2 q = float2(p.x * 5, p.y * 3.2 - t * 1.15);
                    float flame = fbm(q + fbm(q * 1.6 - t * .25) * 1.1);
                    float3 fire = lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(.55, .85, flame));
                    glow += fire * warm * smoothstep(.36, .75, flame) * .8;
                    float edge_ = smoothstep(.9, .25, min(p.x, _Aspect - p.x));
                    glow += fire * smoothstep(0, .45, saturate((flame - .3) * 2.2 - p.y * lerp(3.4, 1.3, edge_))) * lerp(.35, .8, edge_);
                    glow += _ColorA.rgb * smoothstep(1, 0, length((p - float2(_Aspect * .5, .25)) * float2(.6, 1.2))) * (.13 + .05 * noise(float2(t * 6, 1)));
                    float smoke = fbm(p * float2(1.2, 2.2) + float2(t * .1, -t * .22) + fbm(p * 2 - t * .1));
                    color *= 1 - .42 * smoothstep(.45, .8, smoke) * smoothstep(.35, 1, p.y);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .5) * (motes(p, 9, .22, t) + motes(p + 3.3, 15, .36, t)) * .7;
                    float2 down = float2(p.x + t * .03, -p.y);
                    glow += _ColorA.rgb * motes(down, 7, .3, t) * .9;
                } else if (_Style > 26.5) {
                    // The light of the moon falls through the bamboo. Fog hides the path, and fireflies wait beside it.
                    float2 moon = p - float2(_Aspect * .507, 1.02);
                    float ray = noise(float2(atan2(moon.x, -moon.y) * 9 + t * .07, 2)) * noise(float2(atan2(moon.x, -moon.y) * 20 - t * .06, 6));
                    glow += _ColorA.rgb * smoothstep(.12, .75, ray) * smoothstep(1.7, .1, length(moon)) * .24;
                    glow += _ColorA.rgb * smoothstep(1, 0, length(moon)) * (.13 + .04 * sin(t * .8));
                    for (int n = 0; n < 2; n++) {
                        float2 q = p * float2(1.1 + n * .6, 3.2 + n) + float2(t * (.09 + n * .06) * (n == 0 ? 1 : -1), 0);
                        float fog = fbm(q + fbm(q * 1.5 - t * .05) * 1.3);
                        glow += lerp(_ColorA.rgb, _ColorB.rgb, .25) * smoothstep(.44, .88, fog) * smoothstep(1, .05, p.y) * .24;
                    }
                    float leaf = noise(p * float2(26, 9) + float2(t * .5, t * .2));
                    glow += _ColorB.rgb * smoothstep(.78, 1, leaf) * dot(art, .33) * .4;
                    glow += float3(.85, 1, .45) * (motes(p + float2(sin(t * .3) * .1, 0), 6, .03, t) + motes(p * 1.1 + 5.1 - float2(sin(t * .24) * .12, 0), 9, -.02, t)) * .6;
                } else if (_Style > 25.5) {
                    // A violet sky without a sun, large moons, and a power that gathers until the training ends.
                    float cloud = fbm(p * float2(.9, 2.3) + float2(t * .035, 3));
                    color *= .84 + .28 * smoothstep(.35, .65, cloud);
                    glow += _ColorA.rgb * smoothstep(.45, .85, cloud) * smoothstep(.35, .8, p.y) * .16;
                    float grass = saturate((art.g - art.r) * 3) * smoothstep(.6, .2, p.y);
                    glow += _ColorB.rgb * grass * smoothstep(.55, .85, fbm(float2(p.x * 1.6 - t * .35, p.y * 5))) * .3;
                    float2 ring = (p - float2(_Aspect * .5, .3)) * float2(.62, 2.1);
                    float d = length(ring), run = 1 - frac(t * lerp(.13, .34, _Heat));
                    glow += _ColorA.rgb * smoothstep(.045, 0, abs(d - run * 1.3)) * (1 - run) * lerp(.35, .85, _Heat);
                    glow += _ColorB.rgb * smoothstep(.9, 0, d) * lerp(.03, .17, _Heat) * (.8 + .2 * sin(t * 2));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .5) * (motes(p, 7, .05, t) + motes(p + 4.1, 11, .09, t)) * lerp(.4, 1.1, _Heat);
                    float2 star = p * 9; float2 cell = floor(star);
                    float twinkle = pow(saturate(sin(t * (.8 + hash(cell)) + hash(cell + 4.4) * 40)), 10) * smoothstep(.09, 0, length(frac(star) - .5 - (hash(cell + 3.1) - .5) * .7));
                    glow += twinkle * step(.6, hash(cell + 9.4)) * smoothstep(.5, .8, p.y) * .7;
                } else if (_Style > 24.5) {
                    // A quiet afternoon: warm light, shadows of clouds over the meadow, and dust in the sun.
                    float cloud = fbm(p * float2(.8, 1.7) + float2(-t * .05, 2));
                    color *= .78 + .36 * smoothstep(.36, .64, cloud);
                    float2 sun = p - float2(_Aspect * .82, 1.35);
                    float ray = noise(float2(atan2(sun.x, -sun.y) * 7 + t * .08, 3)) * noise(float2(atan2(sun.x, -sun.y) * 15 - t * .06, 8));
                    glow += _ColorA.rgb * smoothstep(.15, .6, ray) * smoothstep(2.4, .2, length(sun)) * .34 * (.25 + dot(art, .33));
                    glow += _ColorA.rgb * smoothstep(1.3, 0, length(sun)) * (.12 + .03 * sin(t * .9));
                    glow += _ColorB.rgb * (motes(p + float2(t * .03, 0), 8, .03, t) + motes(p + 5.7 - float2(t * .04, 0), 13, .05, t)) * .55;
                } else if (_Style > 23.5) {
                    // Light runs through the flesh like blood, and drops of acid shine in the dark.
                    float beat = pow(.5 + .5 * sin(t * 2.2), 4) + .5 * pow(.5 + .5 * sin(t * 2.2 - .9), 6);
                    float flesh = saturate((art.r - art.g) * 2.2);
                    float vein = smoothstep(.09, 0, abs(fbm(p * 2.3 + 3) - .5)) ;
                    float pulse = pow(.5 + .5 * sin(length(p - float2(_Aspect * .5, .4)) * 5 - t * 2.2), 3);
                    glow += _ColorA.rgb * flesh * (.06 + .12 * beat) + _ColorB.rgb * vein * pulse * flesh * .34;
                    float2 q = p * float2(1.5, 2.2) + float2(t * .06, -t * .04);
                    float steam = fbm(q + fbm(q * 1.4 + t * .05) * 1.3);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, steam) * smoothstep(.48, .88, steam) * .3 * smoothstep(1.1, .2, p.y);
                    color *= .92 + .1 * beat;
                    glow += _ColorB.rgb * (motes(p, 7, .07, t) + motes(p + 3.3, 12, .12, t)) * .6;
                } else if (_Style > 22.5) {
                    // The hatches glow one after the other, and the engines hum below the ship.
                    float yellow = saturate((min(art.r, art.g) - art.b) * 1.6) * smoothstep(.45, .8, art.r);
                    float turn = pow(.5 + .5 * sin(p.x * 5 - t * 2.4), 5);
                    glow += _ColorB.rgb * yellow * (.12 + .85 * turn);
                    float violet = saturate((art.b - art.g) * 3) * smoothstep(.3, .7, art.r);
                    glow += _ColorA.rgb * violet * (.25 + .25 * sin(t * 1.7));
                    float2 under = (p - float2(_Aspect * .5, .2)) * float2(.6, 2.4);
                    float ring = frac(t * .35);
                    glow += _ColorA.rgb * (smoothstep(.06, 0, abs(length(under) - ring * .9)) * (1 - ring) * .45 + smoothstep(.75, 0, length(under)) * (.12 + .06 * sin(t * 3)));
                    float cloud = fbm(p * float2(1.1, 2) + float2(-t * .06, 7));
                    color *= .84 + .26 * smoothstep(.35, .65, cloud);
                    glow += _ColorA.rgb * motes(p, 9, .12, t) * .7;
                } else if (_Style > 21.5) {
                    // White mist without an end, and golden sand that hangs in the air. Time is slow in here.
                    float low = smoothstep(.75, .25, p.y);
                    float mist = fbm(p * float2(1.4, 3.2) + float2(t * .09, -t * .03));
                    color = lerp(color, float3(.82, .92, 1) * .5, smoothstep(.45, .8, mist) * (.2 + .4 * low));
                    float2 sun = p - float2(-.05, 1.1);
                    float ray = pow(.5 + .5 * noise(float2(atan2(sun.y, sun.x) * 9 + t * .1, 2)), 3);
                    glow += _ColorA.rgb * ray * smoothstep(1.7, .1, length(sun)) * .26;
                    float gold = saturate((art.r - art.b) * 2) * smoothstep(.4, .8, art.r);
                    glow += _ColorB.rgb * gold * (.15 + .35 * pow(.5 + .5 * sin(t * .8 + p.x * 2), 4));
                    float2 still = float2(p.x, -p.y);
                    glow += _ColorB.rgb * (motes(still, 9, .025, t) + motes(still + 3.7, 14, .04, t)) * .75;
                    float beat = frac(t * .125), wave = length((p - float2(_Aspect * .5, .55)) * float2(.7, 1.3));
                    glow += _ColorA.rgb * smoothstep(.05, 0, abs(wave - beat * 1.5)) * (1 - beat) * .22;
                } else if (_Style > 20.5) {
                    // Clouds hurry over the ring, and somebody is already gathering strength on it.
                    float cloud = fbm(p * float2(1.2, 2.1) + float2(-t * .1, 1));
                    color *= .8 + .32 * smoothstep(.35, .65, cloud);
                    float2 ring = (p - float2(_Aspect * .54, .5)) * float2(.75, 2.1);
                    float d = length(ring);
                    for (int w = 0; w < 2; w++) {
                        float run = frac(t * .22 + w * .5);
                        glow += _ColorB.rgb * smoothstep(.05, 0, abs(d - run * 1.1)) * (1 - run) * .4;
                    }
                    float flame = fbm(float2(p.x * 9, p.y * 4 - t * 2.2));
                    glow += _ColorB.rgb * smoothstep(.34, 0, abs(p.x - _Aspect * .54)) * smoothstep(.42, .62, flame) * smoothstep(.35, .5, p.y) * smoothstep(1, .55, p.y) * .4;
                    float slot = floor(t * .5), age = frac(t * .5);
                    glow += _ColorA.rgb * bolt(p, _Aspect * (.4 + .28 * hash(float2(slot, 3.3))), slot * .37 + floor(age * 9) * .3) * exp(-age * 7) * step(.45, hash(float2(slot, 8.1))) * .8;
                    float2 wind = float2(p.x - t * .16, p.y);
                    glow += _ColorA.rgb * (motes(wind, 8, .05, t) + motes(wind + 5.3, 12, .08, t)) * .45;
                } else if (_Style > 19.5) {
                    // Lightning, whirlwinds of ash and a ground that breaks open, more with every turn.
                    float rage = .45 + .75 * _Heat;
                    float warm = saturate((art.r - art.b) * 1.6) * smoothstep(.25, .8, art.r);
                    float flare = fbm(float2(p.x * 6, p.y * 5 - t * 1.7));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(.5, .85, flare)) * warm * (.1 + 1.1 * smoothstep(.38, .8, flare)) * rage;
                    float flash = 0;
                    for (int n = 0; n < 3; n++) {
                        float clock = t * .3 + n * .37, slot = floor(clock), age = frac(clock);
                        float seed = hash(float2(slot, n * 5.1 + 2.3));
                        float now = exp(-age * 6) * (.45 + .55 * step(.35, noise(float2(t * 25, n * 9)))) * step(.6 - .6 * _Heat, hash(float2(slot, n + 8.8)));
                        glow += _ColorB.rgb * bolt(p, (.06 + .88 * seed) * _Aspect, seed * 9 + floor(age * 8) * .31) * now * 1.2;
                        flash += now;
                    }
                    glow += _ColorB.rgb * flash * .07;
                    float ash = fbm(p * float2(1.5, 2.6) + float2(t * .35, fbm(p * 2 - t * .1) * 1.5));
                    color *= .72 + .45 * smoothstep(.3, .7, ash);
                    float2 q = float2(p.x + t * .12, p.y);
                    glow += _ColorB.rgb * (motes(q, 7, .22, t) + motes(q + 3.3, 12, .36, t)) * rage * 1.2;
                } else if (_Style > 18.5) {
                    // The sun on the water, clouds that pass, and golden lights that gather until the wish is granted.
                    float water = saturate((art.b - art.r) * 2) * smoothstep(.35, .7, art.b);
                    float2 q = p * float2(26, 95);
                    float shimmer = noise(q + float2(t * .7, t * .5)) * noise(q * 1.7 - float2(t * .5, t * .8));
                    glow += _ColorA.rgb * water * smoothstep(.36, .7, shimmer) * .5;
                    float cloud = fbm(p * float2(1.1, 2) + float2(-t * .07, 3));
                    color *= .84 + .28 * smoothstep(.35, .65, cloud);
                    float2 sun = p - float2(_Aspect * .36, .82);
                    float ray = pow(.5 + .5 * noise(float2(atan2(sun.y, sun.x) * 7 + t * .15, 4)), 3);
                    glow += _ColorA.rgb * smoothstep(1.3, 0, length(sun)) * ray * .35;
                    glow += _ColorB.rgb * (motes(p, 7, .05, t) + motes(p + 4.1, 11, .09, t)) * (.35 + 1.1 * _Heat);
                    glow += _ColorB.rgb * smoothstep(.9, 0, length((p - float2(_Aspect * .5, 0)) * float2(.7, 1.5))) * _Heat * (.2 + .1 * sin(t * 2));
                } else if (_Style > 17.5) {
                    // The machine in the middle sends out waves that press everything to the floor.
                    float beat = frac(t * .32);
                    float2 q = (p - float2(_Aspect * .47, .42)) * float2(.62, 1.7);
                    float d = length(q);
                    for (int k = 0; k < 2; k++) {
                        float run = frac(beat + k * .5);
                        glow += _ColorA.rgb * smoothstep(.055, 0, abs(d - run * 1.25)) * (1 - run) * .55;
                    }
                    float core = smoothstep(.3, 0, abs(p.x - _Aspect * .47)) * (.5 + .5 * sin(p.y * 42 + t * 7));
                    glow += _ColorB.rgb * core * .13 * (.6 + .4 * sin(t * 2.2));
                    // Dust falls as if it was heavy.
                    float fall = p.y + t * .9;
                    float column = floor(p.x * 34);
                    float drop = frac(fall * (.7 + .5 * hash(column)) + hash(column + 4.2));
                    glow += _ColorB.rgb * smoothstep(.46, .5, .5 - abs(frac(p.x * 34) - .5) * .22) * smoothstep(.93, 1, drop) * step(.62, hash(column + 9.1)) * .32;
                    color *= .86 + .14 * sin(t * 1.5);
                    color *= lerp(.75, 1, smoothstep(.15, .7, p.y));
                    glow += _ColorA.rgb * (motes(float2(p.x, -p.y), 9, .2, t)) * .7;
                } else if (_Style > 16.5) {
                    // The mountain burns, and the sky throws fire down on it.
                    float warm = saturate((art.r - art.b) * 1.7) * smoothstep(.2, .75, art.r);
                    float flare = fbm(float2(p.x * 6, p.y * 5 - t * 1.6));
                    float breath = .5 + .5 * sin(t * 1.4);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(.5, .85, flare)) * warm * (.14 + 1.15 * smoothstep(.35, .8, flare));
                    float2 pit = (p - float2(_Aspect * .53, .3)) * float2(.6, 1.4);
                    glow += _ColorA.rgb * smoothstep(.75, 0, length(pit)) * (.12 + .12 * breath);
                    for (int n = 0; n < 4; n++) {
                        float clock = t * (.23 + n * .03) + n * .29, slot = floor(clock), age = frac(clock);
                        float side = hash(float2(slot, n + 3.3)) < .5 ? -1 : 1;
                        float2 way = normalize(float2(side * .9, -.55));
                        float2 from = float2(_Aspect * hash(float2(slot, n + 1.7)) - side * .5, 1.15);
                        float2 rel = p - (from + way * age * 1.9);
                        float behind_ = dot(rel, -way), across = abs(dot(rel, float2(-way.y, way.x)));
                        float tail = smoothstep(.42, 0, behind_) * step(0, behind_) * smoothstep(.014 * (1 - behind_ / .5), 0, across);
                        glow += (_ColorB.rgb * smoothstep(.028, 0, length(rel)) * 1.4 + lerp(_ColorB.rgb, _ColorA.rgb, saturate(behind_ * 4)) * tail) * smoothstep(1, .7, age);
                    }
                    float ash = fbm(p * float2(1.5, 2.6) + float2(t * .2, fbm(p * 2 - t * .08) * 1.4));
                    color *= .8 + .4 * smoothstep(.3, .7, ash);
                    glow += _ColorA.rgb * smoothstep(.5, .9, ash) * .16;
                    float2 q = float2(p.x - t * .1, p.y);
                    glow += _ColorB.rgb * (motes(q, 8, .16, t) + motes(q + 3.3, 13, .27, t)) * 1.05;
                } else if (_Style > 15.5) {
                    // Snow blows through the canyon, and the dead rise from their bones. The more there are, the more light.
                    float power = .45 + .55 * _Heat;
                    float2 sky = p - float2(_Aspect * .5, 1.25);
                    float ray = noise(float2(atan2(sky.x, -sky.y) * 11 + t * .09, t * .08)) * noise(float2(atan2(sky.x, -sky.y) * 24 - t * .07, 4));
                    glow += _ColorB.rgb * smoothstep(.15, .62, ray) * .2 * smoothstep(2.6, .3, length(sky));
                    float mist = fbm(p * float2(1.1, 3.2) + float2(-t * .2, fbm(p * 2 - t * .08) * 1.2));
                    glow += _ColorA.rgb * smoothstep(.44, .9, mist) * .26;
                    for (int n = 0; n < 3; n++) {
                        // A winding body with a head, like a dragon made of light.
                        float clock = t * (.1 + n * .017) + n * .37, slot = floor(clock), age = frac(clock);
                        float place = _Aspect * (.12 + .76 * hash(float2(slot, n + 2.6)));
                        float head = age * 1.75 - .2, below = head - p.y;
                        float body = step(0, below) * smoothstep(.62, .05, below);
                        float x = place + sin(p.y * 7 + n * 2 + t * .8) * .07 + sin(p.y * 3 - t * .5) * .05;
                        float thick = .012 + .02 * smoothstep(.0, .1, below) * smoothstep(.6, .15, below);
                        float d = abs(p.x - x);
                        float top = length((p - float2(x, head)) * float2(1, .7));
                        float wings = smoothstep(.02, 0, abs(d * .55 - (below - .12) * .8 - .02 * sin(t * 5 + n))) * smoothstep(.17, .04, d) * step(.1, below);
                        glow += (_ColorB.rgb * smoothstep(thick, 0, d) * body + _ColorA.rgb * smoothstep(.13, 0, d) * body * .45 + _ColorB.rgb * smoothstep(.03, 0, top) + _ColorB.rgb * wings * .5) * power * smoothstep(1, .75, age) * .75;
                    }
                    float pale = smoothstep(.55, .9, max(art.g, art.b));
                    glow += _ColorA.rgb * pale * (.06 + .14 * power * (.5 + .5 * sin(t * 1.1)));
                    float2 q = float2(p.x + t * .22, -p.y);
                    glow += float3(.85, .95, 1) * (motes(q, 8, .12, t) + motes(q * 1.1 + 4.4, 14, .2, t)) * .75;
                } else if (_Style > 14.5) {
                    // Lava runs between the nests. The eggs glow with a heartbeat, each in its own time.
                    float warm = saturate((art.r - art.b) * 1.6) * smoothstep(.3, .8, art.r);
                    float flow = fbm(float2(p.x * 5 + sin(p.y * 7) * .3, p.y * 6 + t * .7));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(.45, .8, flow)) * warm * (.1 + .5 * smoothstep(.35, .75, flow));
                    float2 nest = floor(p * 3.2);
                    float clock = frac(t * (.42 + .1 * hash(nest + 1.1)) + hash(nest));
                    float beat = exp(-clock * 7) + .6 * exp(-frac(clock + .78) * 9);
                    float2 inside = abs(frac(p * 3.2) - .5);
                    glow += _ColorB.rgb * warm * beat * smoothstep(.5, .3, max(inside.x, inside.y)) * 1.1;
                    float steam = fbm(float2(p.x * 1.9, p.y * 1.6 - t * .2) + fbm(p * 2.4 - t * .07) * 1.4);
                    glow += lerp(float3(.6, .72, .72), _ColorA.rgb, .3) * smoothstep(.48, .92, steam) * .22;
                    float2 roof = p - float2(_Aspect * .5, 1.35);
                    float ray = noise(float2(atan2(roof.x, -roof.y) * 12 + t * .07, t * .07)) * noise(float2(atan2(roof.x, -roof.y) * 25 - t * .05, 5));
                    glow += float3(.55, .78, .78) * smoothstep(.17, .64, ray) * .17 * smoothstep(2.2, .3, length(roof));
                    glow += _ColorB.rgb * (motes(p, 7, .06, t) + motes(p + 4.7, 12, .11, t)) * .9;
                } else if (_Style > 13.5) {
                    // Far above a weapon charges. The closer the shot, the hotter the wound in the ground.
                    float2 q = p - float2(_Aspect * .5, .3);
                    float breath = .5 + .5 * sin(t * lerp(1.2, 4.5, _Heat));
                    float beam = abs(q.x + (noise(float2(t * 9, 1)) - .5) * .004);
                    float down = noise(float2(p.x * 20, p.y * 3 + t * 5));
                    glow += _ColorB.rgb * smoothstep(.035 + .05 * _Heat, 0, beam) * smoothstep(-.12, .05, q.y) * (.25 + .35 * _Heat + .25 * down);
                    glow += _ColorA.rgb * smoothstep(.45, 0, beam) * smoothstep(-.3, .4, q.y) * (.06 + .1 * _Heat);
                    float ground = length(q * float2(.8, 2.4));
                    float red = saturate((art.r - art.b) * 1.7) * smoothstep(.15, .6, art.r);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, red * _Heat * .5) * red * (.12 + (.2 + .45 * _Heat) * breath);
                    float wave = 1 - frac(t * lerp(.2, .5, _Heat));
                    glow += _ColorA.rgb * smoothstep(.05, 0, abs(ground - wave * 1.6)) * (1 - wave) * lerp(.2, .6, _Heat);
                    float cloud = fbm(p * float2(1.5, 2.6) + float2(t * .1, fbm(p * 2 - t * .07) * 1.5));
                    color *= .78 + .45 * smoothstep(.3, .7, cloud);
                    glow += _ColorA.rgb * smoothstep(.5, .9, cloud) * lerp(.05, .12, _Heat);
                    glow += _ColorB.rgb * (motes(p, 8, .12, t) + motes(p + 2.9, 13, .2, t)) * (.3 + .6 * _Heat);
                } else if (_Style > 12.5) {
                    // Molten metal runs down the hall. Steam rises, and machines weld something together.
                    float warm = saturate((art.r - art.b) * 1.7) * smoothstep(.3, .8, art.r);
                    float flow = fbm(float2(p.x * 5 + sin(p.y * 6) * .3, p.y * 7 + t * .9));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(.45, .8, flow)) * warm * (.12 + .95 * smoothstep(.32, .75, flow));
                    float2 q = float2(p.x * 1.9, p.y * 1.5 - t * .22);
                    float steam = fbm(q + fbm(q * 1.5 - t * .08) * 1.4);
                    glow += lerp(float3(.55, .6, .62), _ColorA.rgb, .35) * smoothstep(.47, .92, steam) * .22;
                    float2 roof = p - float2(_Aspect * .5, 1.5);
                    float ray = noise(float2(atan2(roof.x, -roof.y) * 12 + t * .06, t * .07)) * noise(float2(atan2(roof.x, -roof.y) * 25 - t * .05, 5));
                    glow += float3(.55, .72, .75) * smoothstep(.17, .6, ray) * .22 * smoothstep(2.2, .4, length(roof));
                    glow += welding(p, t, 0) + welding(p, t * 1.13, 1) + welding(p, t * .9, 2);
                    glow += _ColorB.rgb * (motes(p, 8, .13, t) + motes(p + 3.3, 12, .22, t)) * .8;
                } else if (_Style > 11.5) {
                    // Lightning feeds the towers, and the current runs over the plain.
                    float flash = 0;
                    for (int n = 0; n < 3; n++) {
                        float clock = t * .33 + n * .37, slot = floor(clock), age = frac(clock);
                        float seed = hash(float2(slot, n * 5.1 + 1.3));
                        float now = exp(-age * 5) * (.45 + .55 * step(.35, noise(float2(t * 25, n * 9))));
                        glow += lerp(_ColorA.rgb, _ColorB.rgb, .6) * bolt(p, (.08 + .84 * seed) * _Aspect, seed * 9 + floor(age * 8) * .31) * now * 1.1;
                        flash += now;
                    }
                    float blue = saturate((art.b - art.r) * 1.6) * smoothstep(.3, .8, art.b);
                    glow += _ColorA.rgb * flash * (.05 + .25 * blue);
                    glow += _ColorB.rgb * blue * (.1 + .3 * noise(float2(t * 11, 4)));
                    // Pulses along wires that hang from one side to the other.
                    for (int k = 0; k < 3; k++) {
                        float hang = .2 + k * .085 + .05 * cos(p.x * 5.5 + k * 1.7);
                        float wire = smoothstep(.007, 0, abs(p.y - hang));
                        float run = pow(.5 + .5 * sin((p.x * .55 * (k == 1 ? -1 : 1) - t * (.3 + k * .07) + k * .3) * 6.28318), 24);
                        glow += _ColorA.rgb * wire * .1 + _ColorB.rgb * smoothstep(.014, 0, abs(p.y - hang)) * run * .7;
                    }
                    float cloud = fbm(p * float2(1.3, 2.6) + float2(-t * .09, fbm(p * 2 + t * .05) * 1.4));
                    color *= .75 + .5 * smoothstep(.3, .7, cloud);
                    glow += _ColorA.rgb * smoothstep(.48, .9, cloud) * .2;
                    glow += _ColorB.rgb * (motes(p, 9, .05, t) + motes(p + 4.7, 14, .08, t)) * .6;
                } else if (_Style > 10.5) {
                    // Souls rise out of the well like sparks from a fire, and light moves over the stone.
                    float2 well = (p - float2(_Aspect * .5, .3)) * float2(.62, 1.5);
                    float r = length(well);
                    float breath = .5 + .5 * sin(t * .8);
                    glow += _ColorA.rgb * smoothstep(1, .05, r) * (.12 + .08 * breath);
                    float wave = frac(t * .14), second = frac(t * .14 + .5);
                    glow += _ColorB.rgb * (smoothstep(.035, 0, abs(r - wave * 1.7)) * (1 - wave) + smoothstep(.035, 0, abs(r - second * 1.7)) * (1 - second)) * .16;
                    float column = smoothstep(.3, 0, abs(p.x - _Aspect * .5));
                    glow += _ColorB.rgb * column * fbm(float2(p.x * 7, p.y * 1.4 - t * .5)) * .3;
                    float mist = fbm(p * float2(1.2, 3) + float2(t * .09, fbm(p * 2 - t * .06) * 1.4));
                    glow += _ColorA.rgb * smoothstep(.44, .9, mist) * .24;
                    for (int n = 0; n < 2; n++) {
                        // Each soul has a tail that points down.
                        float2 q = float2(p.x + sin(p.y * 4 + t * .5 + n * 2) * .05, p.y - t * (.07 + n * .035)) * (5 + n * 2.5) + n * 3.7;
                        float2 cell = floor(q), local = frac(q) - .5 - (float2(hash(cell + 3.1), hash(cell + 7.7)) - .5) * .5;
                        float body = smoothstep(.1, 0, length(local * float2(1, local.y < 0 ? .32 : 1)));
                        glow += lerp(_ColorA.rgb, _ColorB.rgb, body) * body * step(.7, hash(cell + 9.4)) * (.5 + .4 * sin(t * 1.6 + hash(cell) * 30)) * .9;
                    }
                } else if (_Style > 9.5) {
                    // The wheel glows where the next element waits, and the air is full of that element.
                    float next = floor(_Heat * 3 + .5);
                    float3 element = next < .5 ? float3(1, .42, .12) : next < 1.5 ? float3(.3, .7, 1) : next < 2.5 ? float3(.42, .9, .3) : float3(.7, 1, .92);
                    float2 hub = uv - float2(.52, .585);
                    float2 corner = next < .5 ? float2(-1, 1) : next < 1.5 ? float2(1, 1) : next < 2.5 ? float2(1, -1) : float2(-1, -1);
                    float2 way = hub * corner;
                    float d = length(hub * float2(artAspect, 1));
                    float part = smoothstep(-.03, .03, way.x) * smoothstep(-.03, .03, way.y) * smoothstep(.41, .36, d);
                    float breath = .5 + .5 * sin(t * 1.6);
                    float churn = fbm(p * 5 + float2(0, next < .5 ? -t * 1.2 : t * .4));
                    color *= .82 + .4 * smoothstep(.3, .7, fbm(p * 1.3 + float2(t * .08, 0)));
                    glow += element * part * (.2 + .25 * breath + .5 * smoothstep(.45, .8, churn));
                    float edge_ = atan2(hub.y, hub.x * artAspect) / 6.28318 + .5;
                    glow += _ColorB.rgb * smoothstep(.016, 0, abs(d - .39)) * pow(frac(-edge_ - t * .06), 5) * .8;
                    float2 q = next < .5 ? p : next < 1.5 ? float2(p.x, -p.y) : next < 2.5 ? float2(p.x + t * .03, -p.y) : float2(p.y, -p.x);
                    glow += element * (motes(q, next > 2.5 ? 15 : 10, next > 2.5 ? .3 : .07, t) + motes(q + 4.7, next > 2.5 ? 22 : 15, next > 2.5 ? .45 : .12, t)) * .7;
                    float haze = fbm(p * float2(1.3, 2.8) + float2(t * .12, fbm(p * 2) * 1.2));
                    glow += element * smoothstep(.46, .9, haze) * .17;
                } else if (_Style > 8.5) {
                    // Every soul on this side makes the pillar of light stronger. The streams of the elements run toward it.
                    float power = .35 + .65 * _Heat;
                    float2 q = p - float2(_Aspect * .5, .32);
                    float pillar = abs(q.x), breath = .5 + .5 * sin(t * 1.7);
                    glow += _ColorB.rgb * smoothstep(.05 + .04 * _Heat, 0, pillar) * smoothstep(-.1, .1, q.y) * (.3 + .25 * breath) * power;
                    glow += _ColorA.rgb * smoothstep(.55, 0, pillar) * (.14 + .1 * breath) * power;
                    float saturated = max(art.r, max(art.g, art.b)) - min(art.r, min(art.g, art.b));
                    float run = pow(.5 + .5 * sin(length(q * float2(1, 1.6)) * 11 + t * 3.2), 3);
                    glow += art * smoothstep(.22, .55, saturated) * (.15 + .85 * run) * power * .8;
                    float wave = frac(t * .2);
                    glow += _ColorA.rgb * smoothstep(.05, 0, abs(length(q * float2(.7, 1.7)) - wave * 1.9)) * (1 - wave) * .35 * power;
                    float cloud = fbm(p * float2(1.3, 2.4) + float2(-t * .1, fbm(p * 2 + t * .05) * 1.4));
                    glow += _ColorA.rgb * smoothstep(.46, .9, cloud) * .18;
                    glow += _ColorB.rgb * (motes(p, 8, .1, t) + motes(p + 2.9, 12, .17, t)) * (.35 + .65 * _Heat);
                } else {
                    // The fire in the skull flickers over the bones while snow blows through the ribs.
                    float warm = saturate((art.r - art.b) * 2.2) * smoothstep(.25, .75, art.r);
                    float flare = fbm(float2(p.x * 7, p.y * 6 - t * 1.9));
                    float flicker = .7 + .3 * noise(float2(t * 7, 3));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(.5, .85, flare)) * warm * (.12 + 1.1 * smoothstep(.34, .8, flare));
                    glow += _ColorA.rgb * smoothstep(.9, 0, length((p - float2(_Aspect * .5, .4)) * float2(.75, 1))) * .16 * flicker;
                    float2 wind = p * float2(1.1, 3.4) + float2(-t * .42, fbm(p * 2 - t * .1) * 1.1);
                    glow += float3(.55, .72, .95) * smoothstep(.45, .9, fbm(wind)) * .26;
                    float2 q = float2(p.x - t * .16, -p.y);
                    glow += float3(.8, .9, 1) * (motes(q, 8, .12, t) + motes(q * 1.1 + 4.4, 14, .2, t)) * .75;
                    glow += _ColorB.rgb * motes(p + 1.7, 10, .2, t) * smoothstep(1.1, .1, abs(p.x - _Aspect * .5)) * 1.1;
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
                return float4(color, alpha * i.color.a);
            }
            ENDCG
        }
    }
}
