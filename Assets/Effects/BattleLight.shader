// Fire, smoke, embers and light above the table, painted in soft ragged shapes. Everything is drawn with one
// material: EffectLayer writes the kind of shape, its age and its proportions into the mesh.
Shader "Cards/Battle Light" {
    Properties {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Strength ("Strength", Range(0,2)) = 1
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }
    SubShader {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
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
        // Light is added to the picture, smoke covers it.
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float _Strength;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };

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

            // Dark red when it is cool, the color of the effect when it is warm, and pale in the hottest places.
            float3 burn(float3 color, float heat) {
                float3 cool = color * color * .35;
                float3 pale = lerp(color, float3(1, .93, .8), .72);
                return lerp(lerp(cool, color, smoothstep(.1, .5, heat)), pale, smoothstep(.62, 1, heat));
            }

            float4 frag(v2f i) : SV_Target {
                // From -1 to 1 in the shape. x of the longer shapes counts in heights.
                float2 p = i.uv.xy * 2 - 1;
                float style = floor(i.uv.z), seed = frac(i.uv.z) * 40;
                float age = frac(i.uv.w), wide = floor(i.uv.w) / 10;
                // Strong colors are muted a little, like the paint on the cards.
                float3 color = lerp(dot(i.color.rgb, float3(.3, .59, .11)), i.color.rgb, .93);
                float r = length(p);
                float3 light = 0;
                float cover = 0;

                if (style < .5) {
                    // Ember: a short glowing streak, thicker in front. It cools down on its way.
                    float width = lerp(.25, 1, smoothstep(-1, .7, p.x)) * smoothstep(1, .75, p.x);
                    float d = abs(p.y) / max(width, .01);
                    float flicker = .7 + .3 * noise(float2(age * 24, seed));
                    light = burn(color, .98 - age * .8) * (smoothstep(1, .1, d) * .8 + smoothstep(.45, 0, d) * .6) * smoothstep(-1, -.1, p.x) * flicker * (1 - age * age);
                } else if (style < 1.5) {
                    // Smoke that rolls and thins out. It is lit from inside while it is young.
                    float2 q = p * 1.3 + seed;
                    float roll = fbm(q + fbm(q * 1.7 - age * .8) * 1.1 - float2(0, age * .7));
                    float body = saturate(smoothstep(.2, .72, roll + (1 - r) * .55 - .18 - age * .32)) * smoothstep(1, .55, r);
                    cover = body * smoothstep(0, .08, age) * (1 - age) * i.color.a;
                    light = lerp(float3(.03, .027, .026), color * .3, saturate(roll * 1.6 - .5 - age)) * cover;
                    return float4(light, cover);
                } else if (style < 2.5) {
                    // Fire: a torn cloud that burns away from the outside and leaves a little smoke.
                    float2 q = p * 1.5 + seed;
                    float tear = fbm(q + fbm(q * 1.9 - float2(0, age * 1.4)) * 1.3 - float2(0, age * 1.6));
                    float heat = tear * 1.35 + (1 - r) * .75 - .42 - age * 1.05;
                    float body = smoothstep(.0, .22, heat) * smoothstep(1, .7, r);
                    light = burn(color, heat * 1.25) * body * (1 - age * .5);
                    cover = smoothstep(-.18, .15, heat) * smoothstep(1, .6, r) * .55 * (1 - age);
                } else if (style < 3.5) {
                    // A wave of pressure: a faint torn front that drags dust along, and breaks up soon.
                    float2 dir = p / max(r, .001);
                    float front = .86 + (fbm(dir * 1.7 + seed) - .47) * .1, back = front - r;
                    float grain = fbm(p * 7 + seed) * .6 + fbm(p * 19 - seed) * .4;
                    float edge = smoothstep(-.008, .004, back) * smoothstep(.05, 0, back);
                    float dust = smoothstep(-.01, .06, back) * smoothstep(.42, .05, back) * smoothstep(.38, .75, grain);
                    float torn = smoothstep(.36, .62, fbm(dir * 2.6 + seed * 2) + .12 - age * .3);
                    float gone = (1 - age) * (1 - age);
                    light = burn(color, .5) * (edge * torn * (.25 + grain) * .5 + dust * .16) * gone;
                    cover = (dust * .4 + edge * torn * .15) * gone;
                } else if (style < 4.5) {
                    // A cut: a thin curved line, sharp on the outer side and torn on the inner one.
                    float line_ = p.y + (p.x * p.x - .5) * .55;
                    float width = (1 - p.x * p.x) * lerp(.34, .1, age);
                    float drag = noise(float2(p.x * 7 + seed, p.y * 34)) * .7 + .3;
                    float body = smoothstep(.02, 0, line_) * smoothstep(-width * (.35 + drag), 0, line_) * step(abs(p.x), .99);
                    float core = smoothstep(width * .3 + .01, 0, abs(line_ + width * .12)) * smoothstep(1, .6, abs(p.x));
                    // It is drawn from one end to the other in the first moment.
                    float drawn = smoothstep(0, .25, age * 7 - (p.x * .5 + .5) * 1.1);
                    float fade = 1 - smoothstep(.25, 1, age);
                    light = (burn(color, .55) * body * .9 + burn(color, 1.1) * core) * drawn * fade;
                    cover = body * .3 * drawn * fade;
                } else if (style < 5.5) {
                    // A stream of light. Its tail tears into threads.
                    float x = i.uv.x * wide;
                    float taper = smoothstep(0, .75, i.uv.x) * smoothstep(1, 1 - .35 / max(wide, 1), i.uv.x);
                    float sway = (fbm(float2(x * .7 - age * 5, seed)) - .47) * .7 * (1 - i.uv.x * .6);
                    float d = abs(p.y - sway);
                    float threads = fbm(float2(x * .9 - age * 9, p.y * 3.4 + seed));
                    float body = smoothstep(taper * .6 + .02, 0, d) * smoothstep(.28, .62, threads + taper * .22 - age * .15);
                    float core = smoothstep(taper * .15 + .01, 0, d) * taper;
                    light = burn(color, .3 + threads * .7) * body * .85 + burn(color, 1) * core * .8;
                    light *= 1 - smoothstep(.55, 1, age);
                    cover = body * .25 * (1 - age);
                } else if (style < 6.5) {
                    // The dark band behind an announcement, with a thin line above and below.
                    float x = abs(p.x);
                    float smoke = fbm(float2(p.x * wide * .7 + seed + age * .35, p.y * 1.1));
                    float body = smoothstep(1, .25, x + (smoke - .47) * .5) * smoothstep(1, .55, abs(p.y) + (smoke - .47) * .25);
                    body *= smoothstep(0, .16, age) * smoothstep(1, .78, age);
                    cover = body * .86 * i.color.a;
                    float rule = smoothstep(.022, 0, abs(abs(p.y) - .6)) * pow(saturate(1 - x * 1.35), 1.3) * smoothstep(0, .2, age) * smoothstep(1, .78, age);
                    light = (float3(.004, .004, .006) + color * .006) * body * i.color.a + burn(color, .55) * rule * .5 * i.color.a;
                    return float4(light * _Strength, cover);
                } else if (style < 7.5) {
                    // Shafts of light that rise from the ground around a champion. The middle stays clear.
                    float high = i.uv.y, x = p.x * (1 - high * .12);
                    float flow = fbm(float2(x * 2.4 + seed, high * 1.6 - age * 2.6));
                    float shafts = smoothstep(.42, .9, noise(float2(x * 9 + seed, age * 1.1)) * .55 + noise(float2(x * 23 - seed, age * 1.7 + 4)) * .45);
                    float reach = smoothstep(0, .3, age);
                    float body = smoothstep(1, .55, abs(x)) * (.25 + .75 * smoothstep(.1, .75, abs(x))) * smoothstep(reach, reach * .1, high + (flow - .47) * .5) * smoothstep(0, .12, high + (flow - .4) * .16);
                    light = burn(color, .42 + shafts * .4) * body * (shafts * .55 + flow * .16) * (1 - smoothstep(.4, 1, age)) * .75;
                } else if (style < 8.5) {
                    // A soft light on what is underneath.
                    float soft = saturate(1 - r);
                    light = color * soft * soft * soft * .42 * (1 - age) * (1 - age);
                } else if (style < 9.5) {
                    // A flake of ash with a glowing edge that goes out.
                    float a = atan2(p.y, p.x);
                    float edge = .62 + .3 * (noise(float2(a * 1.4 + 9, seed)) - .5) + .3 * (noise(float2(a * 3 + 20, seed + 3)) - .5) - r;
                    float body = smoothstep(0, .12, edge);
                    float fade = smoothstep(0, .1, age) * (1 - smoothstep(.6, 1, age));
                    float glow = smoothstep(.3, 0, edge) * body * (1 - smoothstep(.1, .55, age));
                    cover = body * fade * .85;
                    light = float3(.11, .1, .095) * cover + burn(color, .75) * glow * fade;
                    return float4(light * i.color.a, cover * i.color.a);
                } else {
                    // Lightning along the shape. It takes a new way several times and reaches the end at .56.
                    float x = i.uv.x * wide, now = seed + floor(age * 11) * 3.7;
                    float ends = smoothstep(0, .12, i.uv.x) * smoothstep(1, .88, i.uv.x);
                    float path = ((noise(float2(x * 1.1, now)) - .5) * 1.1 + (noise(float2(x * 3.7, now + 5)) - .5) * .42 + (noise(float2(x * 11, now + 9)) - .5) * .14) * ends;
                    float d = abs(p.y - path);
                    float side = path + (noise(float2(x * 2.6, now + 21)) - .5) * 1.5 * ends;
                    float branch = smoothstep(.03, 0, abs(p.y - side)) * step(.55, noise(float2(x * .8, now + 30)));
                    float reach = step(i.uv.x, age / .56 + .02);
                    float fade = (1 - smoothstep(.56, 1, age)) * (.65 + .35 * noise(float2(age * 60, seed)));
                    light = (burn(color, 1.2) * smoothstep(.05, .012, d) * 1.2 + color * .6 * smoothstep(.3, 0, d) * smoothstep(1, .6, abs(p.y)) + burn(color, .8) * branch * .5) * reach * fade;
                }
                return float4(light * i.color.a * _Strength, saturate(cover * i.color.a));
            }
            ENDCG
        }
    }
}
