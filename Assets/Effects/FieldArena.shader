// Turns a field card's artwork into one half of the table: cropped to the wide shape, darkened so cards stay
// readable, faded out toward the other player and brought to life.
Shader "Cards/Field Arena" {
    Properties {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        [Enum(Golden Light,0,Burning Cracks,1,Glowing Water,2,Scrap Dust,3,Boiling,4,Fire Pit,5,Ancient Forest,6,Blood Moon,7,Bone Den,8,Convergence,9,Wheel of Elements,10,Soul Well,11)] _Style ("Style", Float) = 0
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
            half4 _ColorA, _ColorB;
            float _Style, _Focus, _Brightness, _Speed, _Aspect, _FadeTop, _Reveal, _Pulse, _Heat;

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

            fixed4 frag(v2f i) : SV_Target {
                float t = _Time.y * _Speed;
                float2 p = float2(i.uv.x * _Aspect, i.uv.y);

                // Show a wide strip of the picture without stretching it. It drifts a little, like a slow camera.
                float artAspect = _MainTex_TexelSize.z / _MainTex_TexelSize.w;
                float strip = min(1, artAspect / _Aspect) * .94;
                float2 drift = float2(sin(t * .11), cos(t * .13)) * .012;
                float2 uv = float2(.5 + (i.uv.x - .5) * .94, lerp(strip / 2 + .03, 1 - strip / 2 - .03, _Focus) + (i.uv.y - .5) * strip) + drift;

                if (_Style > 10.5) uv += float2(sin(p.y * 15 + t * 1.1), cos(p.x * 12 + t * .9)) * .0024;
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
                return fixed4(color, alpha * i.color.a);
            }
            ENDCG
        }
    }
}
