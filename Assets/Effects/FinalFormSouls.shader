// The living final forms of the Elemental Souls. Works like Final Form, with its own effects: the dark parts
// of the picture hide them, so they look like they are behind the champion.
Shader "Cards/Final Form Souls" {
    Properties {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [Enum(Eternal Flame,0,Frozen Abyss,1,Living Mountain,2,Endless Storm,3,Last Star,4)] _Style ("Style", Float) = 0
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

            // Frost: thin crystals that branch in uneven directions.
            float frost(float2 p) {
                float2 q = p + (float2(fbm(p * 1.3), fbm(p * 1.3 + 9.2)) - .47) * 1.9;
                float needles = pow(saturate(1 - abs(noise(q * float2(5, 1.4)) - .5) * 3.2), 3) + pow(saturate(1 - abs(noise(rotate(q, 1.05) * float2(6, 1.7)) - .5) * 3.2), 3);
                return needles * (.35 + .65 * noise(q * 14));
            }

            fixed4 frag(v2f i) : SV_Target {
                float t = _Time.y * _Speed;
                float2 uv = i.uv;
                float2 scale = float2(_MainTex_TexelSize.z / _MainTex_TexelSize.w, 1);
                float2 p = (uv - _Center.xy) * scale;
                float r = length(p);
                float2 dir = p / max(r, .001);
                // The bell tolls and the heart beats.
                float toll = frac(t * .2);
                float beat = frac(t * .55);
                float heart = exp(-beat * 5) + .55 * exp(-frac(beat + .8) * 6);

                // Bend the picture slightly: heat, cold water, nothing, wind or a lens of light.
                float2 bend = 0;
                if (_Style < .5) bend = float2(noise(uv * float2(14, 8) - float2(0, t * 2.4)) - .5, 0) * .009 * smoothstep(.12, .4, abs(uv.x - .5));
                else if (_Style < 1.5) bend = dir * sin(r * 34 - toll * 40) * .004 * exp(-toll * 3) * smoothstep(.05, .2, r);
                else if (_Style < 2.5) bend = float2(sin(uv.y * 7 + t * .8), 0) * .0035 * smoothstep(.62, .95, uv.y);
                else if (_Style < 3.5) bend = float2(-dir.y, dir.x) * sin(r * 13 - t * 2.1) * .006 * smoothstep(.2, .55, r);
                else bend = float2(sin(uv.y * 9 + t * .7), cos(uv.x * 8 + t * .6)) * .004 * smoothstep(.22, .5, abs(uv.x - .5));

                fixed4 art = tex2D(_MainTex, uv + bend);
                float light = sqrt(dot(saturate(art.rgb), float3(.3, .59, .11)));
                float behind = smoothstep(.1, .42, light);
                float bright = smoothstep(.55, .95, light);
                float3 glow = 0;

                if (_Style < .5) {
                    // Her wings and cloak are fire that never stops climbing. The ember in the lantern breathes.
                    float warm = saturate((art.r - art.b) * 1.5) * smoothstep(.35, .75, light);
                    float2 q = float2(uv.x * scale.x * 5, uv.y * 3.2 - t * .95);
                    float flame = fbm(q + fbm(q * 1.6 - t * .2) * 1.1);
                    float3 fire = lerp(_ColorC.rgb, _ColorA.rgb, smoothstep(.34, .6, flame));
                    fire = lerp(fire, _ColorB.rgb, smoothstep(.62, .86, flame));
                    glow += fire * warm * smoothstep(.36, .76, flame) * .85;
                    float side = smoothstep(.16, .44, abs(uv.x - .5));
                    float rising = saturate((flame - .33) * 2.4 - uv.y * 1.5);
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, rising) * smoothstep(0, .35, rising) * .55 * lerp(.1, 1, behind) * (.35 + .65 * side);
                    float ember = .6 + .4 * noise(float2(t * 3.2, 4));
                    glow += _ColorA.rgb * smoothstep(.3, 0, r) * .42 * ember + _ColorB.rgb * smoothstep(.07, 0, r) * .45 * ember;
                    // A wave of heat runs outward over the wings.
                    float wave = frac(t * .22);
                    glow += _ColorA.rgb * ring(length((uv - float2(.5, .62)) * scale), wave * 1.2, .16) * (1 - wave) * warm * .7;
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, .7) * (sparks(uv * scale, 14, .3, t) + sparks(uv * scale + 3.7, 22, .5, t)) * lerp(.35, 1.2, behind) * 1.3;
                } else if (_Style < 1.5) {
                    // With every toll of the bell frost runs through the air, and ice grows in from the edges.
                    float strike = exp(-toll * 3.2);
                    glow += _ColorB.rgb * (ring(r, toll * 1.5, .05) + .5 * ring(r, toll * 1.5 - .14, .04)) * pow(1 - toll, 2) * .75 * lerp(.45, 1, behind);
                    glow += _ColorA.rgb * smoothstep(.34, 0, r) * (.16 + .5 * strike);
                    float edge = smoothstep(.2, .62, length((uv - .5) * float2(1.05, 1)) + (fbm(uv * scale * 5) - .5) * .28);
                    float ice = frost(uv * scale * 4.5) * .6 + frost(uv * scale * 9 + 4.2) * .4;
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .3) * ice * edge * edge * (.14 + .32 * strike);
                    glow += _ColorA.rgb * edge * (.07 + .12 * strike);
                    // The coldest parts of the painting glint, one after the other.
                    float cold = saturate((art.b - art.r) * 2) * bright;
                    glow += _ColorB.rgb * cold * pow(noise(uv * scale * 7 + float2(t * .35, -t * .2)), 3) * 1.3;
                    float2 s = float2(uv.x * scale.x * 1.7 + t * .16, uv.y * 3 + t * .05);
                    float mist = fbm(s + fbm(s * 1.6 - t * .07) * 1.4);
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, mist) * smoothstep(.42, .85, mist) * smoothstep(.75, .05, uv.y) * .6 * lerp(.25, 1, behind);
                    glow += _ColorB.rgb * (sparks(uv * scale * float2(1, -1) + float2(t * .05, 0), 11, .13, t) + sparks(uv * scale * float2(1, -1) + float2(t * .08, 5), 18, .2, t)) * lerp(.25, .85, behind);
                } else if (_Style < 2.5) {
                    // The heart beats, and its light runs through roots and bark. Sun falls through the crown.
                    glow += _ColorA.rgb * smoothstep(.34, 0, r) * (.12 + .42 * heart) + _ColorB.rgb * smoothstep(.09, 0, r) * (.1 + .4 * heart);
                    float reach = beat * 1.35;
                    float veins = pow(saturate(1 - abs(fbm(uv * scale * 5.5 + 2.6) - .49) * 13), 3);
                    glow += _ColorA.rgb * veins * (.06 + ring(r, reach, .26) * (1 - beat) * .95) * lerp(.35, 1, behind) * smoothstep(1.2, .2, r);
                    float green = saturate((art.g - max(art.r, art.b)) * 3.2) * smoothstep(.2, .65, light);
                    glow += _ColorA.rgb * green * (.08 + .3 * pow(.5 + .5 * sin(t * 1.1 + uv.x * 8 + uv.y * 5), 2));
                    float2 sun = (uv - float2(.5, 1.25)) * scale;
                    float angle = atan2(sun.x, -sun.y);
                    float ray = noise(float2(angle * 9 + t * .1, t * .08)) * noise(float2(angle * 19 - t * .07, 5));
                    glow += _ColorB.rgb * smoothstep(.16, .6, ray) * smoothstep(1.5, .3, length(sun)) * .5 * lerp(.2, 1, behind);
                    // Leaves sail down and turn.
                    for (int n = 0; n < 2; n++) {
                        float2 q = uv * scale * (4.2 + n * 2) + float2(sin(t * .6 + uv.y * 4 + n) * .3 - t * .1, t * (.32 + n * .14));
                        float2 cell = floor(q), local = frac(q) - .5 - (float2(hash(cell + 3.1), hash(cell + 7.7)) - .5) * .5;
                        float turn = t * (.7 + hash(cell)) + hash(cell + 2.2) * 6;
                        local = rotate(local, turn);
                        float leaf = smoothstep(.014, 0, abs(local.y) - .045 * saturate(1 - local.x * local.x / .0081)) * step(abs(local.x), .09);
                        glow += lerp(_ColorC.rgb, _ColorA.rgb, hash(cell + 6.3)) * leaf * step(.72, hash(cell + 9.4)) * (.45 + .3 * cos(turn));
                    }
                    glow += _ColorB.rgb * sparks(uv * scale, 12, .05, t) * lerp(.2, .8, behind);
                } else if (_Style < 3.5) {
                    // Everything turns around him: streaks of wind, torn clouds and pale lightning.
                    float a = atan2(p.y, p.x), twist = a + log(r + .08) * 2.4 + t * .55;
                    float2 round_ = float2(cos(twist), sin(twist));
                    float cloud = fbm(round_ * 2 + r * 3.2);
                    float outside = smoothstep(.14, .4, r);
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, cloud) * smoothstep(.42, .78, cloud) * outside * .55 * lerp(.2, 1, behind);
                    float thin = fbm(float2(r * 26 - t * .5, 0) + round_ * 1.3);
                    glow += _ColorA.rgb * pow(saturate(1 - abs(thin - .5) * 7), 2) * smoothstep(.42, .7, cloud + .12) * outside * smoothstep(1.1, .35, r) * .26 * lerp(.25, 1, behind);
                    float flash = 0;
                    for (int n = 0; n < 2; n++) {
                        float clock = t * .5 + n * .47, slot = floor(clock), age = frac(clock);
                        float seed = hash(float2(slot, n * 7.1 + 1.3));
                        float now = exp(-age * 6) * (.5 + .5 * step(.4, noise(float2(t * 27, n * 9))));
                        float line_ = bolt(p, (seed - .5) * 6.2, seed * 9 + floor(age * 9) * .37, .008) * smoothstep(1.1, .3, r) * smoothstep(.1, .25, r);
                        glow += lerp(_ColorA.rgb, _ColorB.rgb, saturate(line_)) * line_ * now * lerp(.2, 1, behind) * 1.25;
                        flash += now;
                    }
                    glow += _ColorA.rgb * flash * bright * .22;
                    glow += _ColorB.rgb * sparks(uv * scale + float2(t * .12, 0), 14, .1, t) * lerp(.1, .5, behind);
                } else {
                    // The night behind her turns slowly around the halo. Stars fall, and the crystal sends out rays.
                    float2 halo = (uv - float2(.505, .73)) * scale;
                    float h = length(halo);
                    float2 q = rotate(halo, t * .05) * 2.6;
                    float cloud = fbm(q + fbm(q * 1.5 + t * .06) * 1.7);
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, cloud) * smoothstep(.4, .82, cloud) * .6 * lerp(.12, 1, behind) * smoothstep(.12, .4, h);
                    for (int n = 0; n < 3; n++) {
                        float2 g = rotate(halo, t * (.03 + n * .012)) * (9 + n * 8) + n * 7.3;
                        float2 cell = floor(g), local = frac(g) - .5 - (float2(hash(cell + 3.1), hash(cell + 7.7)) - .5) * .7;
                        float shine = step(.7, hash(cell)) * pow(.5 + .5 * sin(t * (1 + hash(cell + 4) * 2.5) + hash(cell + 6) * 30), 2);
                        float star = smoothstep(.07, 0, length(local)) + .5 * smoothstep(.012, 0, min(abs(local.x), abs(local.y))) * smoothstep(.24, 0, length(local));
                        glow += lerp(_ColorA.rgb, _ColorB.rgb, .7) * star * shine * lerp(.12, 1, behind) * smoothstep(.1, .3, h);
                    }
                    // A gleam travels around the golden ring.
                    float gold = saturate((art.r - art.b) * 3) * smoothstep(.3, .6, light);
                    float around = frac(atan2(halo.y, halo.x) / 6.28318 - t * .13);
                    glow += _ColorB.rgb * gold * pow(around, 7) * smoothstep(.12, .2, h) * .9;
                    float pulse = .5 + .5 * sin(t * 1.2);
                    float angle = atan2(p.x, p.y);
                    float ray = noise(float2(angle * 4 + t * .2, t * .12 + r * 1.5)) * .6 + noise(float2(angle * 9 - t * .16, 4 + r * 2)) * .4;
                    glow += _ColorA.rgb * smoothstep(.38, .95, ray) * smoothstep(.5, .02, r) * (.4 + .25 * pulse);
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .5) * smoothstep(.17, 0, r) * (.14 + .2 * pulse);
                    // From time to time a star falls.
                    float clock = t * .34, slot = floor(clock), age = frac(clock);
                    float2 way = normalize(float2(hash(slot + 3.3) > .5 ? 1 : -1, -.55));
                    float2 from = float2(way.x > 0 ? 0 : scale.x, .75 + .5 * hash(slot + 1.1));
                    float2 rel = uv * scale - (from + way * age * 3.4);
                    float along = dot(rel, -way), across = abs(dot(rel, float2(-way.y, way.x)));
                    glow += _ColorB.rgb * smoothstep(.006, 0, across) * smoothstep(.34, 0, along) * step(0, along) * step(age, .5) * lerp(.1, 1, behind) * 1.4;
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
