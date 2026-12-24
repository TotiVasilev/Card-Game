// The living final forms of the Bestial Wilds. Works like Final Form, with its own effects: the dark parts
// of the picture hide them, so they look like they are behind the champion.
Shader "Cards/Final Form Beasts" {
    Properties {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [Enum(Moonlight,0,Living Rock,1,Venom,2,Storm,3,Bloodrage,4)] _Style ("Style", Float) = 0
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
                // The giant stamps his foot from time to time.
                float stomp = frac(t * .24);
                float quake = exp(-stomp * 9);

                // Bend the picture slightly: mist, a tremor, liquid, wind or heat.
                float2 bend = 0;
                if (_Style < .5) bend = (float2(noise(uv * 5 + float2(t * .3, 0)), noise(uv * 5 - float2(4, t * .3))) - .5) * .008 * smoothstep(.12, .45, abs(uv.x - .5));
                else if (_Style < 1.5) bend = float2(sin(t * 61), cos(t * 53)) * .0026 * quake;
                else if (_Style < 2.5) bend = float2(sin(uv.y * 13 + t * 1.3), cos(uv.x * 11 + t)) * .006 * smoothstep(.12, .45, r);
                else if (_Style < 3.5) bend = float2(-dir.y, dir.x) * sin(r * 16 - t * 2.4) * .005 * smoothstep(.45, .1, r);
                else bend = float2(noise(uv * float2(15, 9) - float2(0, t * 2.2)) - .5, 0) * .008 * smoothstep(.2, .9, uv.y);

                fixed4 art = tex2D(_MainTex, uv + bend);
                float light = sqrt(dot(saturate(art.rgb), float3(.3, .59, .11)));
                float behind = smoothstep(.1, .42, light);
                float bright = smoothstep(.55, .95, light);
                float3 glow = 0;

                if (_Style < .5) {
                    // The moon behind the wolf breathes and sends out rays. Spirit mist drifts past and snow glitters in it.
                    float breath = .5 + .5 * sin(t * .9);
                    glow += _ColorB.rgb * smoothstep(.5, .05, r) * (.1 + .16 * breath) * behind;
                    glow += _ColorA.rgb * ring(r, .3 + .025 * breath, .1) * .3 * behind;
                    float angle = atan2(p.x, -p.y);
                    float ray = noise(float2(angle * 7 + t * .13, t * .1)) * noise(float2(angle * 15 - t * .1, 4));
                    glow += _ColorA.rgb * smoothstep(.14, .6, ray) * smoothstep(1.15, .2, r) * smoothstep(.12, .3, r) * .75 * lerp(.25, 1, behind);
                    float2 q = float2(uv.x * scale.x * 2 - t * .13, uv.y * 3.4);
                    float mist = fbm(q + fbm(q * 1.5 + t * .1) * 1.6);
                    float side = smoothstep(.1, .42, abs(uv.x - .5)) + smoothstep(.45, .05, uv.y) * .7;
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, mist) * smoothstep(.42, .85, mist) * side * .75 * lerp(.3, 1, behind);
                    // The ghosts of the pack: everything blue brightens and fades again, one side after the other.
                    float blue = saturate((art.b - art.r) * 2.4) * smoothstep(.25, .7, light);
                    glow += _ColorA.rgb * blue * (.12 + .42 * pow(.5 + .5 * sin(t * 1.4 + (uv.x > .5 ? 2.2 : 0) + uv.y * 2), 2));
                    // A gleam runs over the silver.
                    float gleam = smoothstep(.09, 0, abs(frac((uv.x + uv.y * .6) * .7 - t * .17) - .5) - .02);
                    glow += _ColorB.rgb * bright * gleam * .6;
                    glow += _ColorB.rgb * (sparks(uv * scale * float2(1, -1), 10, .1, t) + sparks(uv * scale * float2(1, -1) + 5.3, 16, .16, t)) * lerp(.2, .9, behind);
                } else if (_Style < 1.5) {
                    // Amber light runs through the cracks of the stone. With every stamp dust and pebbles jump up.
                    float warm = saturate((art.r - art.b) * 1.6) * smoothstep(.45, .9, light);
                    float vein = pow(saturate(1 - abs(fbm(uv * scale * 5 + float2(0, -t * .13)) - .48) * 9), 2);
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, warm) * warm * (.08 + .42 * vein + .5 * quake);
                    float cracks = pow(saturate(1 - abs(fbm(uv * scale * 6 + 3.7) - .5) * 20), 3) * behind;
                    glow += _ColorA.rgb * cracks * smoothstep(.62, .1, uv.y) * (.05 + .16 * (.5 + .5 * sin(t * 1.5 - uv.y * 9)) + .55 * quake);
                    float2 ground = (uv - float2(.5, 0)) * scale * float2(1, 1.7);
                    glow += _ColorB.rgb * ring(length(ground), stomp * 1.7, .09) * pow(1 - stomp, 2) * .7 * lerp(.4, 1, behind);
                    float2 s = float2(uv.x * scale.x * 2.6 + t * .06, uv.y * 3.2 - t * .16);
                    float dust = smoothstep(.45, .85, fbm(s + fbm(s * 1.7) * 1.2)) * smoothstep(.8, .05, uv.y);
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, .55) * dust * (.3 + .4 * quake) * lerp(.25, 1, behind);
                    // Pebbles hang in the air, turn slowly and catch the light on one side.
                    for (int n = 0; n < 2; n++) {
                        float2 b = uv * scale * (5 + n * 3) + n * 4.4;
                        b.y -= t * (.12 + .07 * n);
                        float2 cell = floor(b), local = frac(b) - .5 - (float2(hash(cell + 5.5), hash(cell + 8.8)) - .5) * .5;
                        local = rotate(local, t * (hash(cell + 1.1) - .5) + hash(cell) * 6);
                        float size = lerp(.06, .15, hash(cell + 2.4));
                        float stone = max(abs(local.x) * 1.25 + abs(local.y) * .5, abs(local.y) * 1.1);
                        glow += lerp(_ColorC.rgb, _ColorA.rgb, .8) * smoothstep(size, size * .8, stone) * (.12 + .6 * smoothstep(-.03, .12, local.x + local.y)) * step(.7, hash(cell + 6.6)) * smoothstep(.12, .3, abs(uv.x - .5)) * .8;
                    }
                    glow += _ColorB.rgb * sparks(uv * scale, 11, .12, t) * lerp(.2, .9, behind);
                } else if (_Style < 2.5) {
                    // Venom swirls around her like ink in water, drips from above and rises as a mist.
                    float turn = t * .22 + 1.1 / (r + .35);
                    float2 q = rotate(p, turn) * 3.1;
                    float ink = fbm(q + fbm(q * 1.4 - t * .16) * 1.9);
                    float around = smoothstep(.1, .34, r) * lerp(.22, 1, behind);
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, smoothstep(.35, .75, ink)) * smoothstep(.36, .8, ink) * around * .85;
                    glow += _ColorB.rgb * pow(saturate(1 - abs(ink - .56) * 15), 3) * around * .5;
                    // Everything violet in the painting seems to be lit from inside, in a wave like a moving snake.
                    float violet = saturate((min(art.r, art.b) - art.g) * 3);
                    glow += _ColorA.rgb * violet * (.1 + .4 * pow(.5 + .5 * sin(uv.y * 14 - t * 2 + sin(uv.x * 9) * 1.4), 2));
                    float lane = uv.x * scale.x * 15, id = floor(lane);
                    float fall = frac(t * (.16 + .16 * hash(id + 2.2)) + hash(id + 5.1));
                    float2 off = float2((frac(lane) - .5) / 15, uv.y - (1.1 - fall * 1.25));
                    float thread = smoothstep(.0035, 0, abs(off.x)) * smoothstep(0, .02, off.y) * smoothstep(.24, .02, off.y);
                    float drop = smoothstep(.0095, .004, length(off * float2(1, off.y > 0 ? .45 : 1)));
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .5) * (thread * .5 + drop * 1.2) * step(.5, hash(id + 8.4)) * lerp(.35, 1, behind);
                    float2 s = float2(uv.x * scale.x * 3 - t * .1, uv.y * 2.6 - t * .22);
                    glow += _ColorA.rgb * smoothstep(.45, .9, fbm(s + fbm(s * 1.4) * 1.3)) * smoothstep(.6, 0, uv.y) * .6;
                    glow += _ColorB.rgb * sparks(uv * scale, 11, .09, t) * lerp(.15, .8, behind);
                } else if (_Style < 3.5) {
                    // The storm turns above him. Lightning breaks out of its eye and rain is driven across the sky.
                    float a = atan2(p.y, p.x);
                    float spiral = fbm(float2(cos(a + log(r + .06) * 2.2 + t * .5), sin(a + log(r + .06) * 2.2 + t * .5)) * 1.9 + r * 3);
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, spiral) * smoothstep(.42, .75, spiral) * smoothstep(.85, .1, r) * .6 * lerp(.2, 1, behind);
                    float flash = 0;
                    for (int n = 0; n < 3; n++) {
                        float clock = t * .62 + n * .39, slot = floor(clock), age = frac(clock);
                        float seed = hash(float2(slot, n * 7.1 + 1.3));
                        float now = exp(-age * 6) * (.5 + .5 * step(.4, noise(float2(t * 27, n * 9))));
                        float line_ = bolt(p, (seed - .5) * 4.2, seed * 9 + floor(age * 9) * .37, .009) * smoothstep(1.1, .3, r);
                        glow += lerp(_ColorA.rgb, _ColorB.rgb, saturate(line_)) * line_ * now * lerp(.15, 1, behind) * 1.3;
                        flash += now;
                    }
                    // Far lightning lights the clouds up from inside.
                    glow += _ColorB.rgb * flash * smoothstep(.55, 0, r) * .3 * behind;
                    glow += _ColorB.rgb * bright * flash * .18;
                    float2 w = rotate(uv * scale, -.42);
                    for (int m = 0; m < 2; m++) {
                        float2 d = float2(w.x * (38 + m * 26), w.y * (2.4 + m * 1.2) + t * (3.4 + m * 1.7));
                        float2 cell = floor(d + float2(0, hash(floor(d.x) + m * 3.1) * 9));
                        float2 local = frac(d + float2(0, hash(floor(d.x) + m * 3.1) * 9));
                        glow += _ColorA.rgb * smoothstep(.16, 0, abs(local.x - .5)) * smoothstep(0, .5, local.y) * smoothstep(1, .6, local.y) * step(.6, hash(cell + m)) * .42;
                    }
                    float wind = fbm(float2(w.x * 6, w.y * 1.4 + t * .9));
                    glow += _ColorA.rgb * smoothstep(.55, .85, wind) * .22 * behind;
                } else {
                    // Her mane burns, the sky glows like a wound, and from time to time claws tear through the picture.
                    float red = saturate((art.r - max(art.g, art.b)) * 1.9) * smoothstep(.2, .6, light);
                    float2 q = float2(uv.x * scale.x * 6, uv.y * 3.2 - t * 1.05);
                    float flame = fbm(q + fbm(q * 1.5 - t * .25) * .9);
                    float3 fire = lerp(_ColorC.rgb, _ColorA.rgb, smoothstep(.35, .6, flame));
                    fire = lerp(fire, _ColorB.rgb, smoothstep(.6, .85, flame));
                    glow += fire * red * smoothstep(.34, .75, flame) * 1.05;
                    float rising = saturate((flame - .34) * 2.4 - uv.y / .5 * .8);
                    glow += lerp(_ColorC.rgb, _ColorA.rgb, rising) * smoothstep(0, .3, rising) * .65 * lerp(.12, 1, behind);
                    float pound = frac(t * .6);
                    float heart = exp(-pound * 5) + .6 * exp(-frac(pound + .78) * 6);
                    glow += _ColorC.rgb * smoothstep(.3, .75, length((uv - .5) * float2(1.15, 1))) * (.2 + .55 * heart);
                    // Three claws, each time in another direction.
                    float clock = t * .3, slot = floor(clock), age = frac(clock);
                    float side = hash(slot + 1.7) > .5 ? 1 : -1;
                    float2 c = rotate((uv - float2(.5 + (hash(slot + 4.2) - .5) * .4, .5)) * scale, side * (.55 + .3 * hash(slot + 8.1)));
                    c.x += c.y * c.y * .35 * side;
                    float cut = saturate(age * 11), fade = pow(saturate(1 - age * 2.4), 2);
                    float reach = smoothstep(.62 - cut * 1.24 - .04, .62 - cut * 1.24 + .04, c.y) * smoothstep(.6, .42, abs(c.y));
                    for (int n = -1; n <= 1; n++) {
                        float d = abs(c.x - n * .105 + (noise(float2(c.y * 9, n + slot)) - .5) * .018);
                        float wide = .017 * smoothstep(.6, .1, abs(c.y + n * .06));
                        glow += (lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(wide * .8, 0, d)) * smoothstep(wide, 0, d) * 1.4 + _ColorA.rgb * smoothstep(wide * 5 + .004, 0, d) * .85) * reach * fade;
                    }
                    glow += lerp(_ColorA.rgb, _ColorB.rgb, .5) * (sparks(uv * scale, 9, .28, t) + sparks(uv * scale + 3.7, 14, .42, t)) * lerp(.35, 1.3, behind);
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
