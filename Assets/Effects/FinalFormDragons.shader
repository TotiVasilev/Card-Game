// The living final forms of the Elder Brood. Works like Final Form, with its own effects: the dark parts
// of the picture hide them, so they look like they are behind the champion.
Shader "Cards/Final Form Dragons" {
    Properties {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [Enum(White Fire,0,Drowned Depths,1,Breaking Dawn,2,Eclipse,3,Living Gold,4)] _Style ("Style", Float) = 0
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

            fixed4 frag(v2f i) : SV_Target {
                float t = _Time.y * _Speed;
                float2 uv = i.uv;
                float2 scale = float2(_MainTex_TexelSize.z / _MainTex_TexelSize.w, 1);
                float2 p = (uv - _Center.xy) * scale;
                float r = length(p);
                float2 dir = p / max(r, .001);

                // Hot air around the stream of fire, water, feathers in the wind or drifting mist.
                float2 bend = 0;
                if (_Style < .5) bend = float2(noise(uv * float2(15, 10) - float2(0, t * 2.2)) - .5, 0) * .007 * smoothstep(.45, .1, uv.y) * smoothstep(.35, .7, uv.x);
                else if (_Style < 1.5) bend = float2(sin(uv.y * 38 + t * 1.8), cos(uv.x * 26 + t * 1.4)) * .0032 * smoothstep(.36, .24, uv.y);
                else if (_Style < 2.5) bend = float2(0, sin(t * 2.4 + uv.x * 12)) * .0035 * smoothstep(.4, .12, uv.x);
                else if (_Style < 3.5) bend = (float2(noise(uv * 4 + t * .2), noise(uv * 4 - t * .17)) - .5) * .008 * smoothstep(.36, .16, uv.y);

                fixed4 art = tex2D(_MainTex, uv + bend);
                float light = sqrt(dot(saturate(art.rgb), float3(.3, .59, .11)));
                float behind = smoothstep(.12, .42, light);
                float bright = smoothstep(.55, .95, light);
                float3 glow = 0;

                float dim = 1;

                if (_Style < .5) {
                    // Fire shoots out of the mouth in surges. It feeds the burning field, and the wings glow with every breath.
                    float2 along = rotate(p, .615);
                    float surge = .55 + .45 * sin(t * 2.6) * sin(t * 1.1 + 1);
                    float width = .012 + .13 * saturate(along.x / .32);
                    float flow = fbm(float2(along.x * 11 - t * 7, along.y * 20 + sin(t * 3) * .4));
                    float stream = smoothstep(width, 0, abs(along.y + (flow - .5) * .05)) * smoothstep(-.01, .03, along.x);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(.35, .75, flow)) * stream * (.25 + .9 * flow) * (.5 + .6 * surge);
                    glow += _ColorB.rgb * smoothstep(.02, 0, abs(along.y)) * smoothstep(0, .02, along.x) * smoothstep(.3, 0, along.x) * (.3 + .5 * surge);
                    glow += _ColorA.rgb * smoothstep(.3, 0, r) * (.1 + .22 * surge);
                    float warm = saturate((art.r - art.b) * 1.7) * smoothstep(.35, .85, light);
                    float flare = fbm(float2(uv.x * 9, uv.y * 7 - t * 1.7));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(.55, .85, flare)) * warm * smoothstep(.36, .8, flare) * 1.1 * smoothstep(.6, .3, uv.y);
                    float wing = saturate((art.r - art.b) * 2.4) * smoothstep(.45, .6, uv.y) * smoothstep(.5, .3, uv.x);
                    glow += _ColorA.rgb * wing * (.12 + .5 * pow(.5 + .5 * sin(t * 2.6 - uv.x * 9), 3));
                    float eye = length((uv - float2(.77, .511)) * scale);
                    glow += _ColorA.rgb * smoothstep(.05, 0, eye) * (.5 + .3 * sin(t * 4)) + _ColorB.rgb * smoothstep(.012, 0, eye) * .6;
                    float smoke = fbm(float2(uv.x * 3 - t * .22, uv.y * 3 - t * .1) + fbm(uv * 5 - t * .1));
                    glow += _ColorC.rgb * smoothstep(.45, .85, smoke) * behind * .5;
                    float2 blown = rotate(uv * scale, -.5);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .4) * (sparks(blown, 12, .42, t) + sparks(blown + 3.7, 19, .62, t)) * lerp(.5, 1.2, behind);
                } else if (_Style < 1.5) {
                    // The bell tolls: rings run through the rain, the clouds flash, and the sea shines from below.
                    float toll = frac(t * .26);
                    float struck = exp(-toll * 7);
                    glow += _ColorB.rgb * smoothstep(.09, 0, r) * (.12 + .75 * struck) + _ColorA.rgb * smoothstep(.4, 0, r) * (.08 + .3 * struck);
                    for (int n = 0; n < 3; n++) {
                        float age = toll - n * .09;
                        if (age > 0) glow += lerp(_ColorA.rgb, _ColorB.rgb, .5) * ring(r, .06 + age * 1.55, .022 + age * .05) * pow(1 - age, 2) * (.85 - n * .2) * lerp(.55, 1, behind);
                    }
                    float teal = saturate((art.g - art.r) * 5) * smoothstep(.46, .3, uv.y);
                    float2 w = uv * scale * 9;
                    float caustic = 0;
                    for (int k = 0; k < 3; k++) {
                        w = uv * scale * 9 + float2(cos(t * .7 - w.x) + sin(t * .6 + w.y), sin(t * .65 - w.y) + cos(t * .8 + w.x));
                        caustic += 1 / max(.06, length(float2(sin(w.x + t * .3), cos(w.y - t * .25))) * 3);
                    }
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .3) * teal * (.12 + pow(saturate(caustic / 3 - .1), 1.5) * .8);
                    // White water keeps falling off its back and breaking in the waves.
                    float foam = smoothstep(.5, .85, light) * smoothstep(.78, .7, uv.y) * smoothstep(.36, .44, uv.x);
                    float fall = noise(float2(uv.x * 55, uv.y * 9 + t * 5)) * step(.36, uv.y) + noise(float2(uv.x * 14 - t * 1.4, uv.y * 14 + t * .5)) * step(uv.y, .36);
                    glow += float3(.75, .95, .95) * foam * smoothstep(.4, .9, fall) * .6;
                    float slot = floor(t * .37), age_ = frac(t * .37);
                    float flash = step(.45, hash(slot + 3.3)) * exp(-age_ * 6) * (.4 + .6 * step(.4, noise(float2(t * 26, 3))));
                    glow += float3(.75, .95, 1) * flash * (.1 + .7 * bright) * smoothstep(.5, .75, uv.y);
                    float2 sky = (uv - float2(.1 + .8 * hash(slot + 8.1), 1.02)) * scale;
                    glow += _ColorB.rgb * bolt(sky, (hash(slot) - .5) * .7, hash(slot + 5.2) * 9, .006) * smoothstep(-.42, -.2, sky.y) * flash * behind * 1.6;
                    float2 drop = float2(uv.x * 60 + uv.y * 9, uv.y * 3.4 + t * 3.6);
                    float column = floor(drop.x);
                    float rain = smoothstep(.12, 0, abs(frac(drop.x) - .5)) * step(.78, hash(float2(column, floor(drop.y + hash(column) * 9)))) * smoothstep(0, .5, frac(drop.y + hash(column) * 9));
                    glow += float3(.55, .78, .8) * rain * .3 * smoothstep(.2, .4, uv.y);
                    float eye = length((uv - float2(.302, .694)) * scale);
                    glow += _ColorA.rgb * smoothstep(.045, 0, eye) * (.3 + .4 * struck) + _ColorB.rgb * smoothstep(.014, 0, eye) * (.4 + .4 * struck);
                } else if (_Style < 2.5) {
                    // Day breaks through the storm. Its light runs over her feathers and along the ribbons to the young ones.
                    float breath = .5 + .5 * sin(t * 1.2);
                    float rays = noise(dir * 4.5 + float2(t * .13, 3)) * noise(dir * 10 + float2(9, -t * .1));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .5) * smoothstep(.16, .7, rays) * smoothstep(1.2, .1, r) * smoothstep(.02, .2, r) * .5 * lerp(.12, 1, behind);
                    glow += _ColorB.rgb * smoothstep(.2, 0, r) * (.14 + .2 * breath) + _ColorA.rgb * smoothstep(.6, 0, r) * (.1 + .08 * breath);
                    float warm = saturate((art.r - art.b) * 2.6) * smoothstep(.4, .8, light);
                    glow += _ColorA.rgb * warm * (.12 + .45 * pow(.5 + .5 * sin((uv.x * scale.x - uv.y) * 8 - t * 1.9), 3));
                    float feather = smoothstep(.62, .85, light) * smoothstep(.14, .04, max(art.r, art.b) - min(art.r, art.b)) * smoothstep(.72, .64, uv.x);
                    float gleam = pow(.5 + .5 * sin(length((uv - float2(.6, .55)) * scale) * 10 - t * 2.1), 5);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .45) * feather * (.08 + .75 * gleam);
                    // The three that follow her.
                    float2 young[3] = { float2(.79, .405), float2(.632, .275), float2(.495, .17) };
                    for (int n = 0; n < 3; n++) {
                        float d = length((uv - young[n]) * scale);
                        float beat = exp(-frac(t * .5 - n * .16) * 5);
                        glow += _ColorA.rgb * smoothstep(.15, 0, d) * (.12 + .5 * beat) + _ColorB.rgb * smoothstep(.04, 0, d) * (.1 + .5 * beat);
                    }
                    float eye = length((uv - float2(.734, .632)) * scale);
                    glow += _ColorB.rgb * smoothstep(.02, 0, eye) * (.5 + .3 * breath);
                    float2 q = uv * float2(2.6, 3.4) + float2(-t * .12, t * .03);
                    float cloud = fbm(q + fbm(q * 1.6 - t * .07) * 1.4);
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, cloud) * smoothstep(.46, .85, cloud) * behind * .42;
                    float2 blown = rotate(uv * scale, .9);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .6) * (sparks(blown, 11, .2, t) + sparks(blown + 5.1, 18, .3, t)) * .8;
                } else if (_Style < 3.5) {
                    // The moon goes dark and comes back. Mist pours out of the sky, and something burns in its throat.
                    float moon = .5 + .5 * sin(t * .9);
                    float disc = smoothstep(.18, .15, r);
                    dim = lerp(.72, 1.02, moon);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .5) * disc * bright * (.1 + .5 * moon);
                    glow += _ColorA.rgb * smoothstep(.6, .1, r) * (.06 + .22 * moon) * lerp(.3, 1, behind);
                    float rays = noise(dir * 4 + float2(t * .11, 3)) * noise(dir * 9 + float2(9, -t * .09));
                    glow += _ColorA.rgb * smoothstep(.16, .55, rays) * smoothstep(1.1, .16, r) * smoothstep(.13, .19, r) * (.12 + .42 * (1 - moon)) * lerp(.12, 1, behind);
                    float corona = ring(r, .166, .02 + .03 * noise(dir * 3 + t));
                    glow += _ColorB.rgb * corona * (1 - moon) * lerp(.15, 1, behind) * .9;
                    float2 q = uv * float2(2.2, 4) + float2(t * .13, t * .06);
                    float mist = fbm(q + fbm(q * 1.5 - t * .09) * 1.6);
                    glow += lerp(_ColorC.rgb, _ColorB.rgb, mist * .8) * smoothstep(.42, .85, mist) * smoothstep(.62, .1, uv.y) * .6;
                    // Its coils move behind the clouds: a light runs along them.
                    float coil = length((uv - float2(.5, .5)) * scale * float2(1, 1.15));
                    float turn = frac(atan2(uv.y - .5, (uv.x - .5) * scale.x) / 6.28318 - t * .09);
                    glow += _ColorA.rgb * smoothstep(.2, 0, abs(coil - .52)) * pow(turn, 6) * light * .9;
                    float throat = length((uv - float2(.565, .45)) * scale * float2(1.3, .8));
                    float burn = .55 + .45 * noise(float2(t * 5, 2));
                    float orange = saturate((art.r - art.b) * 3) * smoothstep(.2, .05, throat);
                    glow += float3(1, .45, .14) * (orange * (.35 + .8 * burn) + smoothstep(.13, 0, throat) * .16 * burn);
                    float eye = length((uv - float2(.55, .609)) * scale);
                    glow += float3(1, .6, .25) * (smoothstep(.06, 0, eye) * .45 + smoothstep(.014, 0, eye)) * (.6 + .4 * sin(t * 3.1));
                    float slot = floor(t * .31), age = frac(t * .31);
                    float flash = step(.5, hash(slot + 1.7)) * exp(-age * 7) * step(.35, noise(float2(t * 24, 5)));
                    glow += _ColorB.rgb * flash * bright * .45;
                    glow += _ColorB.rgb * sparks(float2(uv.x, -uv.y) * scale, 14, .1, t) * .45 * behind;
                } else {
                    // Every coin catches the light in turn, gold rains down, and the heap shines from the inside.
                    float gold = saturate((min(art.r, art.g) - art.b) * 2.2);
                    float shining = gold * smoothstep(.45, .85, light);
                    float breath = .5 + .5 * sin(t * 1.3);
                    float2 slant = rotate(uv * scale, .5);
                    float sweep = smoothstep(.16, 0, abs(slant.x - (frac(t * .17) * 2.6 - .5)));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .4) * shining * (.1 + .95 * sweep);
                    glow += _ColorA.rgb * gold * (.05 + .16 * breath) + _ColorA.rgb * smoothstep(.7, 0, r) * (.07 + .12 * breath);
                    float glitter = 0;
                    for (int n = 0; n < 2; n++) {
                        // Little stars with four points.
                        float2 q = uv * scale * (13 + n * 8) + n * 3.3;
                        float2 cell = floor(q), local = frac(q) - .5 - (float2(hash(cell + 3.1), hash(cell + 7.7)) - .5) * .7;
                        float on = pow(saturate(sin(t * (1 + hash(cell)) * 1.7 + hash(cell + 4.4) * 40)), 12);
                        float star = smoothstep(.05, 0, length(local)) + smoothstep(.3, 0, abs(local.x)) * smoothstep(.022, 0, abs(local.y)) + smoothstep(.3, 0, abs(local.y)) * smoothstep(.022, 0, abs(local.x));
                        glitter += star * on * step(.5, hash(cell + 9.4));
                    }
                    glow += _ColorB.rgb * glitter * smoothstep(.12, .4, gold * light) * 1.6;
                    for (int n = 0; n < 3; n++) {
                        // Falling coins turn while they fall.
                        float2 q = float2(uv.x * scale.x * (5 + n * 2) + n * 4.7, uv.y * (3.2 + n) + t * (.55 + n * .16));
                        float column = floor(q.x);
                        q.y += hash(column + n) * 7;
                        float2 cell = float2(column, floor(q.y)), local = frac(q) - .5 - (float2(hash(cell + 3.1), hash(cell + 7.7)) - .5) * float2(.6, .5);
                        float turn = abs(sin(t * (3 + 2 * hash(cell)) + hash(cell) * 30));
                        float2 size = float2(.085, .06) * float2(lerp(.25, 1, turn), 1);
                        float d = length(local / size);
                        // A raised rim, a stamp in the middle and light from the upper left.
                        float face = smoothstep(1, .88, d) * (.45 + .4 * smoothstep(.68, .8, d) + .25 * smoothstep(.34, .26, d) + .3 * dot(local / size, float2(-.6, .7)));
                        glow += lerp(_ColorA.rgb, _ColorB.rgb, .15 + turn * .3) * face * step(.76, hash(cell + 9.4)) * (.4 + .5 * turn);
                    }
                    float eye = length((uv - float2(.672, .786)) * scale);
                    glow += _ColorA.rgb * smoothstep(.07, 0, eye) * (.4 + .25 * sin(t * 2.7)) + _ColorB.rgb * smoothstep(.015, 0, eye) * .7;
                    float dust = fbm(uv * float2(3, 2.4) + float2(t * .08, -t * .1) + fbm(uv * 4 - t * .07));
                    glow += _ColorC.rgb * smoothstep(.45, .85, dust) * behind * .4;
                    glow += _ColorB.rgb * sparks(uv * scale, 15, .08, t) * .6;
                }

                // Screen blend keeps the painting visible under strong light.
                float3 light3 = saturate(glow * _Strength);
                float3 color = 1 - (1 - saturate(art.rgb) * dim) * (1 - light3);
                return fixed4(color * i.color.rgb, art.a * i.color.a);
            }
            ENDCG
        }
    }
}
