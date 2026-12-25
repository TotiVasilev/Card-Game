// The living final forms of the Iron Dominion. Works like Final Form, with its own effects: the dark parts
// of the picture hide them, so they look like they are behind the champion.
Shader "Cards/Final Form Mechas" {
    Properties {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [Enum(Red Eclipse,0,Force Dome,1,Hive Light,2,Master Forge,3,Black Reactor,4)] _Style ("Style", Float) = 0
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

            // Edges of a honeycomb.
            float comb(float2 p) {
                float2 s = float2(1, 1.7320508);
                float4 middle = floor(float4(p, p - float2(.5, .8660254)) / s.xyxy) + .5;
                float2 one = p - middle.xy * s, two = p - float2(.5, .8660254) - middle.zw * s;
                float2 q = abs(dot(one, one) < dot(two, two) ? one : two);
                return smoothstep(.43, .49, max(dot(q, s * .5), q.x));
            }

            fixed4 frag(v2f i) : SV_Target {
                float t = _Time.y * _Speed;
                float2 uv = i.uv;
                float2 scale = float2(_MainTex_TexelSize.z / _MainTex_TexelSize.w, 1);
                float2 p = (uv - _Center.xy) * scale;
                float r = length(p);
                float2 dir = p / max(r, .001);
                // A charge that builds up and is let go.
                float charge = frac(t * .22);
                float fire = exp(-frac(t * .22 + .08) * 9);
                float beat = frac(t * .5);
                float heart = exp(-beat * 5) + .5 * exp(-frac(beat + .8) * 6);

                // Hot air around the cannon, nothing, trembling wings, heat over the forge or a pull into the reactor.
                float2 bend = 0;
                if (_Style < .5) bend = float2(noise(uv * float2(15, 9) - float2(0, t * 2.4)) - .5, 0) * .006 * smoothstep(.15, .45, abs(uv.x - .5));
                else if (_Style < 1.5) bend = 0;
                else if (_Style < 2.5) bend = float2(0, sin(t * 21 + uv.x * 9)) * .0022 * smoothstep(.2, .45, abs(uv.x - .5)) * smoothstep(.35, .5, uv.y) * (.4 + .6 * noise(float2(t * .9, 2)));
                else if (_Style < 3.5) bend = float2(noise(uv * float2(16, 9) - float2(0, t * 1.9)) - .5, 0) * .005 * smoothstep(.5, .15, r);
                else bend = dir * sin(r * 22 + t * 3) * .0035 * smoothstep(.12, .4, r);

                fixed4 art = tex2D(_MainTex, uv + bend);
                float light = sqrt(dot(saturate(art.rgb), float3(.3, .59, .11)));
                float behind = smoothstep(.12, .42, light);
                float bright = smoothstep(.55, .95, light);
                float3 glow = 0;

                if (_Style < .5) {
                    // Light runs along the beam, gathers at the muzzle and breaks out. The burning sky turns.
                    float2 along = rotate(p, .255);
                    float beam = smoothstep(.07, 0, abs(along.y)) * smoothstep(-.01, .03, along.x);
                    float flow = noise(float2(along.x * 9 - t * 6, along.y * 24));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, flow) * beam * (.25 + .5 * flow + .9 * fire);
                    glow += _ColorB.rgb * smoothstep(.16, 0, r) * (.18 + .55 * charge * charge + .7 * fire);
                    glow += _ColorA.rgb * smoothstep(.55, 0, r) * (.12 + .4 * fire);
                    float gather = 1 - frac(t * .9);
                    glow += _ColorA.rgb * ring(r, gather * .34, .018) * (1 - gather) * step(.35, charge) * .7;
                    float red = saturate((art.r - max(art.g, art.b)) * 1.5);
                    float2 q = float2(uv.x * scale.x * 2.6 + t * .12, uv.y * 2.8);
                    float cloud = fbm(q + fbm(q * 1.5 - t * .12) * 1.5);
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, cloud) * smoothstep(.42, .8, cloud) * red * .55;
                    glow += _ColorA.rgb * bright * red * (.1 + .16 * sin(t * 2.2 + uv.y * 7));
                    float eye = length((uv - float2(.508, .718)) * scale);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .25) * smoothstep(.045, 0, eye) * (.35 + .25 * sin(t * 3));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .4) * (sparks(uv * scale, 13, .26, t) + sparks(uv * scale + 3.7, 20, .42, t)) * lerp(.35, 1.1, behind);
                } else if (_Style < 1.5) {
                    // A dome of force around the machine. Rain and stones run off it, and power jumps between its horns.
                    float2 q = (uv - float2(.5, .2)) * scale * float2(1, .83);
                    float d = length(q);
                    float shell = smoothstep(.34, .625, d) * smoothstep(.65, .625, d);
                    float rim = smoothstep(.55, .635, d) * smoothstep(.65, .64, d);
                    float wave = frac(t * .3);
                    float hit = exp(-frac(t * .55) * 5);
                    float slot = floor(t * .55);
                    float2 struck = float2(cos(hash(slot + 2.1) * 3.1416), sin(hash(slot + 2.1) * 3.1416)) * .625;
                    float near = smoothstep(.42, 0, length(q - struck));
                    float cells = comb(q * 11);
                    glow += _ColorA.rgb * (rim * rim * .42 + shell * (.05 + cells * (.16 + .6 * ring(d, .3 + wave * .35, .1) * (1 - wave))));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .5) * near * hit * (shell * cells * 1.2 + rim * .8 + shell * .3);
                    float core = .5 + .5 * sin(t * 1.7);
                    glow += _ColorA.rgb * smoothstep(.2, 0, r) * (.1 + .16 * core) + _ColorB.rgb * smoothstep(.055, 0, r) * (.35 + .35 * core);
                    float2 horn = (uv - float2(.5, .925)) * scale;
                    float bow = horn.y + horn.x * horn.x * 1.6 - (noise(float2(horn.x * 14, floor(t * 14))) - .5) * .06;
                    glow += _ColorB.rgb * (smoothstep(.012, 0, abs(bow)) + .3 * smoothstep(.07, 0, abs(bow))) * step(abs(horn.x), .15) * (.35 + .65 * step(.4, noise(float2(t * 13, 7))));
                    // The rain only falls outside.
                    float2 drop = float2(uv.x * 46 + uv.y * 3, uv.y * 3.2 + t * 3.4);
                    float2 cell = floor(drop);
                    float rain = smoothstep(.1, 0, abs(frac(drop.x) - .5)) * step(.82, hash(float2(cell.x, floor(drop.y + hash(cell.x) * 9)))) * smoothstep(0, .5, frac(drop.y + hash(cell.x) * 9));
                    glow += float3(.6, .72, .85) * rain * smoothstep(.64, .67, d) * .3;
                    float warm = saturate((art.r - art.b) * 2) * smoothstep(.4, .8, light);
                    glow += _ColorC.rgb * warm * smoothstep(.4, .75, fbm(float2(uv.x * 8, uv.y * 5 - t * 1.1))) * .6;
                } else if (_Style < 2.5) {
                    // Light pours down behind her, the veins of the wings light up, and the swarm flies around her.
                    float middle = smoothstep(.3, .02, abs(uv.x - .505));
                    float pour = fbm(float2(uv.x * scale.x * 9, uv.y * 1.6 + t * .55));
                    glow += lerp(_ColorC.rgb, _ColorB.rgb, pour) * smoothstep(.4, .8, pour) * middle * bright * .8;
                    float side = smoothstep(.16, .3, abs(uv.x - .505)) * smoothstep(.36, .5, uv.y);
                    float gold = saturate((art.r - art.b) * 1.6);
                    float outward = .5 + .5 * sin(length((uv - float2(.505, .62)) * scale) * 13 - t * 2.4);
                    glow += _ColorA.rgb * gold * side * (.08 + .6 * pow(outward, 4)) * lerp(.4, 1, light);
                    float pulse = .5 + .5 * sin(t * 1.5);
                    glow += _ColorA.rgb * (smoothstep(.03, 0, length(p - float2(.052, .006))) + smoothstep(.03, 0, length(p + float2(.052, -.006)))) * (.12 + .25 * pulse);
                    float2 crown = (uv - float2(.505, .79)) * scale;
                    glow += _ColorA.rgb * smoothstep(.3, 0, length(crown)) * (.1 + .2 * pulse);
                    // Each drone is a small body with a flicker of wings beside it.
                    for (int n = 0; n < 3; n++) {
                        float dirn = n == 1 ? -1 : 1;
                        float2 q = float2(uv.x * scale.x + dirn * t * (.07 + n * .03), uv.y + sin(t * 1.3 + uv.x * 6 + n * 2) * .03) * (5.5 + n * 2.6) + n * 5.1;
                        float2 cell = floor(q);
                        float2 local = frac(q) - .5 - (float2(hash(cell + 3.1), hash(cell + 7.7)) - .5) * .55 - .05 * float2(sin(t * 5 + hash(cell) * 40), cos(t * 6 + hash(cell) * 30));
                        float there = step(.74, hash(cell + 9.4));
                        float body = smoothstep(.05, .01, length(local * float2(.65, 1.2)));
                        float wings = smoothstep(.1, .02, abs(local.x)) * smoothstep(.045, .01, abs(local.y - .04 - abs(local.x) * .5)) * (.5 + .5 * sin(t * 60 + hash(cell) * 20));
                        glow += (_ColorB.rgb * body * 1.2 + _ColorA.rgb * (wings * .6 + .22 * smoothstep(.2, 0, length(local)))) * there * lerp(.35, 1, smoothstep(.1, .3, abs(uv.x - .5)));
                    }
                } else if (_Style < 3.5) {
                    // The key glows in its mold, sparks spring from it with every stroke, and light glides over the metal.
                    float strike = exp(-frac(t * .62) * 6);
                    float glowing = saturate((art.r - art.b) * 1.8) * bright;
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, noise(float2(t * 4, uv.x * 9))) * glowing * (.22 + .3 * noise(float2(t * 3, 1)) + .5 * strike);
                    glow += _ColorA.rgb * smoothstep(.55, 0, r) * (.08 + .2 * strike) + _ColorB.rgb * smoothstep(.12, 0, r) * (.15 + .6 * strike);
                    float slot = floor(t * .62), age = frac(t * .62);
                    for (int n = 0; n < 14; n++) {
                        float seed = hash(float2(n * 3.7 + 1, slot)), other = hash(float2(n * 5.3 + 2, slot + 4));
                        float2 at = float2((seed - .45) * 1.25, .75 * other + .15) * age * (1.2 - .4 * age) + float2(0, -.75 * age * age);
                        float2 rel = p - at;
                        glow += _ColorB.rgb * smoothstep(.011, 0, length(rel)) * (1 - age) * 1.7 + _ColorA.rgb * smoothstep(.035, 0, length(rel)) * (1 - age) * .5;
                    }
                    float2 q = float2(uv.x * scale.x - uv.y * .5, 0);
                    float sweep = smoothstep(.13, 0, abs(q.x - (frac(t * .13) * 3 - .8)));
                    glow += _ColorB.rgb * sweep * smoothstep(.35, .75, light) * .4;
                    float eye = length((uv - float2(.489, .722)) * scale);
                    glow += _ColorA.rgb * smoothstep(.16, 0, eye) * (.18 + .12 * sin(t * 2.3)) + _ColorB.rgb * smoothstep(.035, 0, eye) * .6;
                    float smoke = fbm(float2(uv.x * scale.x * 3, uv.y * 2.4 - t * .35) + fbm(uv * 4 - t * .1));
                    glow += _ColorC.rgb * smoothstep(.5, .9, smoke) * lerp(.05, .25, behind);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .4) * (sparks(uv * scale, 12, .2, t) + sparks(uv * scale + 5.1, 19, .33, t)) * .8;
                } else {
                    // The reactor pulls everything back in: shards fly toward it, and with every beat it holds the body together.
                    glow += _ColorA.rgb * smoothstep(.42, 0, r) * (.12 + .45 * heart) + _ColorB.rgb * smoothstep(.07, 0, r) * (.3 + .6 * heart);
                    float a = atan2(p.y, p.x);
                    for (int n = 0; n < 3; n++) {
                        float turn = a / 6.28318 * (18 + n * 7) + n * 3.3;
                        float lane = floor(turn), across = frac(turn) - .5;
                        float inward = frac(hash(lane + n * 13.1) + t * (.16 + .16 * hash(lane + 4.2)));
                        float d = (1 - inward) * 1.05 + .06;
                        float shard = smoothstep(.02 + .02 * hash(lane + 8.8), 0, abs(r - d) + abs(across) * r * .22) * step(.35, hash(lane + 6.6));
                        glow += lerp(_ColorA.rgb, _ColorB.rgb, hash(lane)) * shard * inward * smoothstep(0, .2, inward) * 1.5 * lerp(.45, 1, behind);
                    }
                    float close = 1 - frac(t * .5);
                    glow += _ColorA.rgb * ring(r, close * .95, .05) * (1 - close) * .6 * lerp(.35, 1, behind);
                    float pink = saturate((min(art.r, art.b) - art.g) * 2.4) * smoothstep(.3, .7, light);
                    float veins = pow(saturate(1 - abs(fbm(uv * scale * 5 + 1.7) - .49) * 12), 3);
                    glow += _ColorA.rgb * pink * (.06 + .4 * ring(r, beat * 1.2, .25) * (1 - beat)) + _ColorB.rgb * veins * pink * heart * .7;
                    float flash = 0;
                    for (int n = 0; n < 2; n++) {
                        float clock = t * .7 + n * .5, slot = floor(clock), age = frac(clock);
                        float seed = hash(float2(slot, n * 7.1 + 1.3));
                        float now = exp(-age * 7) * (.5 + .5 * step(.4, noise(float2(t * 27, n * 9))));
                        glow += lerp(_ColorA.rgb, _ColorB.rgb, .5) * bolt(p, (seed - .5) * 6.2, seed * 9 + floor(age * 9) * .37, .007) * smoothstep(.8, .2, r) * now * 1.2;
                        flash += now;
                    }
                    glow += _ColorA.rgb * flash * bright * .15;
                    float2 orb = (uv - float2(.511, .17)) * scale;
                    glow += _ColorB.rgb * smoothstep(.13, .02, length(orb)) * (.1 + .35 * heart);
                    float2 q = uv * scale * 2.4 + float2(0, -t * .1);
                    float cloud = fbm(q + fbm(q * 1.6 + t * .1) * 1.6);
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, cloud) * smoothstep(.45, .85, cloud) * behind * .4 * smoothstep(.1, .5, r);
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
