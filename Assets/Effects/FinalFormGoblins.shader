// The living final forms of the Goblin Scrapyard. Works like Final Form, with its own effects: the dark parts
// of the picture hide them, so they look like they are behind the champion.
Shader "Cards/Final Form Goblins" {
    Properties {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [Enum(Explosion,0,Toxic Vapour,1,Furnace,2,Lightning,3,Comet,4)] _Style ("Style", Float) = 0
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

            // A crooked line from the top to the bottom of the picture. Turn tilts it, seed gives it its shape.
            float bolt(float2 p, float turn, float seed, float width) {
                p = rotate(p, turn);
                float bend = (noise(float2(p.y * 5, seed * 17.3)) - .5) * .34 + (noise(float2(p.y * 19, seed * 31.7)) - .5) * .1;
                float d = abs(p.x - bend);
                return smoothstep(width, 0, d) + .28 * smoothstep(width * 9, 0, d);
            }

            fixed4 frag(v2f i) : SV_Target {
                float t = _Time.y * _Speed;
                float2 uv = i.uv;
                float2 scale = float2(_MainTex_TexelSize.z / _MainTex_TexelSize.w, 1);
                float2 p = (uv - _Center.xy) * scale;
                float r = length(p);
                float2 dir = p / max(r, .001);
                // The explosion and the comet come in waves.
                float beat = frac(t * .32);
                float kick = exp(-beat * 7);

                // Bend the picture slightly: a shock wave, fumes, heat, or speed.
                float2 bend = 0;
                if (_Style < .5) bend = -dir * smoothstep(.09, 0, abs(r - beat * 1.3)) * (1 - beat) * .016;
                else if (_Style < 1.5) bend = (float2(noise(uv * 6 - float2(0, t * .6)), noise(uv * 6 + float2(7, t * .4))) - .5) * .012 * smoothstep(.14, .5, r);
                else if (_Style < 2.5) bend = float2(noise(uv * float2(15, 9) - float2(0, t * 2.4)) - .5, 0) * .009 * saturate(1.2 - uv.y);
                else if (_Style > 3.5) bend = -dir * r * (.012 + .012 * sin(t * 2.6)) * smoothstep(.1, .5, r);

                fixed4 art = tex2D(_MainTex, uv + bend);
                float light = sqrt(dot(saturate(art.rgb), float3(.3, .59, .11)));
                float behind = smoothstep(.1, .42, light);
                float bright = smoothstep(.55, .95, light);
                float3 glow = 0;

                if (_Style < .5) {
                    // Fire bursts outward from behind the champion, with a shock wave and flying shrapnel.
                    float roll = fbm(dir * 2.6 + r * 4.5 - t * 1.5 + fbm(p * 5 - t * .4));
                    float reach = .34 + .3 * kick;
                    float body = saturate((roll - .3) * 2.6 - (r - .1) / reach * .62) * smoothstep(.05, .2, r);
                    float3 fire = lerp(_ColorC.rgb, _ColorA.rgb, smoothstep(.05, .35, body));
                    fire = lerp(fire, _ColorB.rgb, smoothstep(.45, .95, body));
                    glow += fire * smoothstep(0, .25, body) * lerp(.12, .85, behind);
                    glow += _ColorB.rgb * ring(r, beat * 1.3, .05) * (1 - beat) * (1 - beat) * .8 * behind;
                    glow += _ColorB.rgb * bright * (.1 + .55 * kick);
                    // Shrapnel: every direction has its own piece, flying out again and again.
                    float turn = (atan2(p.y, p.x) / 6.28318 + .5) * 34, piece = floor(turn);
                    float fly = frac(t * (.45 + .4 * hash(piece + 2.2)) + hash(piece + 5.1));
                    float2 off = float2((frac(turn) - .5) * r * .185, r - fly * .95);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .45) * smoothstep(.013, 0, length(off * float2(1, .2))) * (1 - fly) * step(.35, hash(piece + 8.4)) * smoothstep(.16, .34, r) * lerp(.15, 1, behind) * 1.6;
                } else if (_Style < 1.5) {
                    // Fumes curl up from below, and the lines of a magnetic field run around the champion.
                    float2 q = float2(uv.x * scale.x * 3.2, uv.y * 2.4 - t * .34);
                    float fume = fbm(q + fbm(q * 1.3 + t * .12) * 1.7);
                    float low = smoothstep(1.05, .1, uv.y);
                    glow += lerp(_ColorA.rgb * .5, _ColorA.rgb, fume) * smoothstep(.42, .8, fume) * low * lerp(.2, 1, behind) * smoothstep(.1, .3, r);
                    glow += _ColorB.rgb * pow(saturate(1 - abs(fume - .55) * 14), 2) * low * .3 * behind;
                    float field = dir.x * dir.x / max(r, .05);
                    float lines = pow(saturate(1 - abs(frac(field * .75 - t * .16) - .5) * 9), 2);
                    glow += _ColorC.rgb * lines * smoothstep(.14, .3, r) * smoothstep(.85, .35, r) * (.32 + .18 * sin(t * 2.3 + field * 4)) * behind;
                    // Goggles, vials and everything else that is already green.
                    float green = saturate((art.g - max(art.r, art.b)) * 4);
                    glow += _ColorA.rgb * green * (.22 + .22 * sin(t * 2.1 + uv.x * 5));
                    // A few bubbles: only the rim is lit.
                    float2 b = uv * scale * 5.5;
                    b.y -= t * .7;
                    b.x += sin(b.y * 1.4 + t) * .16;
                    float2 cell = floor(b);
                    float size = lerp(.06, .17, hash(cell + 2.4));
                    float d = length(frac(b) - .5 - (float2(hash(cell + 5.5), hash(cell + 8.8)) - .5) * .5);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .4) * step(.74, hash(cell)) * lerp(.2, 1, behind) * (smoothstep(.045, 0, abs(d - size)) * .55 + smoothstep(size, 0, d) * .3);
                } else if (_Style < 2.5) {
                    // The boiler beats like a heart. Fire below, embers from the chimneys and jets of steam.
                    float pound = frac(t * .55);
                    float beatNow = exp(-pound * 5) + .6 * exp(-frac(pound + .78) * 6);
                    float warm = saturate((art.r - art.b) * 1.7) * smoothstep(.3, .75, light);
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, warm) * warm * warm * (.12 + .6 * beatNow);
                    float2 q = float2(uv.x * scale.x * 7, uv.y * 3 - t * 1.25);
                    float flame = fbm(q + fbm(q * 1.4 - t * .3) * .8);
                    float body = saturate((flame - .32) * 2.5 - uv.y / (.42 + .3 * abs(uv.x - .5) * 2 + .08 * beatNow) * .95);
                    float3 fire = lerp(_ColorC.rgb, _ColorA.rgb, smoothstep(.05, .4, body));
                    fire = lerp(fire, _ColorB.rgb, smoothstep(.5, .95, body));
                    glow += fire * smoothstep(0, .22, body) * lerp(.25, .9, behind);
                    float2 s = float2(p.x * 4.5, uv.y * 2 - t * .8);
                    float steam = smoothstep(.5, .85, fbm(s + fbm(s * 1.6) * 1.2)) * smoothstep(.5, 1, uv.y) * smoothstep(.12, .3, abs(p.x));
                    glow += float3(1, .86, .7) * steam * .34;
                    glow += _ColorB.rgb * lerp(_ColorA.rgb, 1, .3) * (sparks(uv * scale, 9, .3, t) + sparks(uv * scale + 3.7, 14, .45, t)) * lerp(.35, 1.3, behind);
                } else if (_Style < 3.5) {
                    // Bolts strike behind the champion, each a little later than the one before.
                    float flash = 0;
                    for (int n = 0; n < 3; n++) {
                        float clock = t * .85 + n * .37, slot = floor(clock), age = frac(clock);
                        float seed = hash(float2(slot, n * 7.1 + 1.3));
                        float now = exp(-age * 5.5) * (.55 + .45 * step(.4, noise(float2(t * 26, n * 9))));
                        float2 from = p - float2((seed - .5) * 1.15, 0);
                        float line_ = bolt(from, (hash(seed + 4.4) - .5) * 1.1, seed * 9 + floor(age * 9) * .37, .011);
                        glow += lerp(_ColorA.rgb, _ColorB.rgb, saturate(line_ - .25)) * line_ * now * lerp(.12, 1, behind) * 1.15;
                        flash += now;
                    }
                    glow += _ColorA.rgb * flash * .1 * behind;
                    // The hair and everything else that is blue crackles.
                    float blue = saturate((art.b - art.r) * 2.2) * smoothstep(.35, .8, light);
                    float crackle = pow(saturate(1 - abs(fbm(uv * scale * 8 + t * 1.1) - .47) * 11), 2);
                    glow += _ColorB.rgb * blue * (crackle * 1.1 + .18 * flash);
                    float hum = pow(saturate(1 - abs(fbm(dir * 2 + float2(r * 6, t * .9)) - .47) * 13), 2) * ring(r, .36, .12);
                    glow += _ColorA.rgb * hum * .9 * behind;
                    glow += _ColorB.rgb * sparks(uv * scale, 9, .05, t * 1.8) * lerp(.15, .9, behind);
                } else {
                    // Streaks of speed race past, with a comet's glow around the champion and glitter in its wake.
                    float swirl = fbm(dir * 2.4 + float2(r * 3 - t * 1.4, t * .2));
                    float plume = smoothstep(.36, .8, swirl) * smoothstep(.1, .28, r) * smoothstep(1, .3, r);
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, smoothstep(.4, .7, swirl)) * plume * .75 * lerp(.2, 1, behind);
                    for (int n = 0; n < 2; n++) {
                        float count = 64 + n * 37, turn = (atan2(p.y, p.x) / 6.28318 + .5) * count, lane = floor(turn);
                        float at = frac(t * (.7 + .6 * hash(lane + n * 3.3)) + hash(lane + 7.7)) * 1.5;
                        float along = r - at;
                        // Thin at the end and at the tip, like the trail of a falling star.
                        float tail = smoothstep(-.42, -.03, along) * smoothstep(.05, -.03, along);
                        float narrow = smoothstep(.42 * tail + .02, 0, abs(frac(turn) - .5));
                        glow += lerp(_ColorA.rgb, _ColorB.rgb, .55) * tail * narrow * step(.45, hash(lane + n * 5.9)) * smoothstep(.1, .4, r) * 1.1 * lerp(.35, 1, behind);
                    }
                    float pink = saturate((art.r - art.g) * 2) * smoothstep(.35, .85, light);
                    glow += _ColorA.rgb * pink * (.12 + .3 * smoothstep(.1, 0, abs(frac(r * 1.1 - t * .55) - .5)));
                    // Four-pointed glitter.
                    float2 g = uv * scale * 7 + float2(0, t * .25);
                    float2 cell = floor(g), local = abs(frac(g) - .5 - (float2(hash(cell + 3.1), hash(cell + 7.7)) - .5) * .5);
                    float star = smoothstep(.3, 0, local.x + local.y * 7) + smoothstep(.3, 0, local.y + local.x * 7);
                    glow += _ColorB.rgb * star * step(.62, hash(cell)) * pow(saturate(sin(t * 2.6 + hash(cell + 1.9) * 40)), 3) * smoothstep(.15, .35, r) * 1.2;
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
