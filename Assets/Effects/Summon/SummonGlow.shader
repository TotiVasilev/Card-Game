// Light that is added to the picture: dots, trails, halos, rings, rays and beams. The style is chosen by the material.
Shader "Summon/Glow" {
    Properties {
        // Only so that it can be used on the screen as well.
        [HideInInspector] _MainTex ("Unused", 2D) = "white" {}
        [HDR] _Tint ("Tint", Color) = (1,1,1,1)
        [Enum(Dot,0,Halo,1,Ring,2,Rays,3,Beam,4,Tunnel,5,Trail,6,Star,7,Crack,8)] _Style ("Style", Float) = 0
        _Amount ("Amount", Float) = 1
        _Clock ("Clock", Float) = 0
        _Seed ("Seed", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _Depth ("Depth test", Float) = 4
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [_Depth]
        Blend One One
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "SummonNoise.cginc"

            float4 _Tint;
            float _Style, _Amount, _Clock, _Seed;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float4 frag(v2f i) : SV_Target {
                float2 p = i.uv * 2 - 1;
                float r = length(p), angle = atan2(p.y, p.x), a = 0;
                float3 color = _Tint.rgb * i.color.rgb;
                if (_Style < .5) {
                    a = pow(saturate(1 - r), 3) + smoothstep(.25, 0, r) * 1.4;
                } else if (_Style < 1.5) {
                    a = pow(saturate(1 - r), 2.4) + .5 * exp(-r * r * 26);
                } else if (_Style < 2.5) {
                    // A wave of light that has the ragged edge of a fire.
                    float ragged = noise3(float3(cos(angle) * 3, sin(angle) * 3, _Clock * 2 + _Seed)) * .09;
                    float d = r - .84 + ragged;
                    a = smoothstep(.2, 0, -d) * step(d, 0) * .9 + smoothstep(.05, 0, abs(d)) * 1.8;
                    a *= saturate((1 - r) * 14);
                } else if (_Style < 3.5) {
                    float rays = 0;
                    rays += pow(noise3(float3(cos(angle) * 5, sin(angle) * 5, _Clock * .35 + _Seed)), 3) * 1.8;
                    rays += pow(noise3(float3(cos(angle) * 13, sin(angle) * 13, _Seed - _Clock * .5)), 4) * 1.6;
                    a = rays * pow(saturate(1 - r), 1.7) * smoothstep(.0, .16, r);
                    a += exp(-r * r * 40) * .5;
                } else if (_Style < 4.5) {
                    // x goes across the beam, y along it.
                    float across = abs(p.x), flow = noise3(float3(p.x * 5, i.uv.y * 7 - _Clock * 5, _Seed)) * .6 + noise3(float3(p.x * 14, i.uv.y * 16 - _Clock * 9, _Seed)) * .4;
                    a = pow(saturate(1 - across), 2) * (.35 + .9 * flow) + smoothstep(.22, 0, across) * 1.3;
                    a *= smoothstep(0, .12, i.uv.y) * smoothstep(1, .55, i.uv.y);
                } else if (_Style < 5.5) {
                    // The inside of a tube: x around it, y along it. Streaks of light rush past.
                    for (int k = 0; k < 3; k++) {
                        float cells = 34 + k * 27, column = floor(i.uv.x * cells), seed = hash1(column + k * 91.7 + _Seed);
                        float across = abs(frac(i.uv.x * cells) - .5) * 2;
                        float along = frac(i.uv.y * (1.3 + k * .8) + seed * 7 + _Clock * (.7 + seed * 1.1));
                        a += step(.42, seed) * smoothstep(1, .15, across) * pow(along, 9) * smoothstep(1, .985, along) * (1.5 - k * .3);
                    }
                    float swirl = fbm3(float3(cos(i.uv.x * 6.2832) * 2.2, sin(i.uv.x * 6.2832) * 2.2, i.uv.y * 9 + _Clock * 2.6), 4);
                    a += smoothstep(.48, .86, swirl) * .55;
                    a *= smoothstep(0, .12, i.uv.y) * smoothstep(1, .8, i.uv.y);
                } else if (_Style < 6.5) {
                    a = pow(saturate(1 - abs(p.y)), 2.2) + smoothstep(.3, 0, abs(p.y)) * .8;
                    a *= pow(saturate(1 - i.uv.x), 1.4);
                } else if (_Style < 7.5) {
                    // A star with four long points.
                    float2 q = abs(p);
                    a = saturate(1 - r) * (.012 / (q.x * q.y + .008)) * .8 * saturate(1 - max(q.x, q.y)) + exp(-r * r * 60) * 1.2;
                } else {
                    // Cracks that open from the middle.
                    float best = 0;
                    for (int c = 0; c < 9; c++) {
                        float way = (c + hash1(c + _Seed) * .8) * .698;
                        float bend = (noise3(float3(r * 5, c * 3.1, _Seed)) - .5) * .7 * r + (noise3(float3(r * 19, c * 7.3, _Seed)) - .5) * .22;
                        float off = abs(sin((angle - way - bend) * .5)) * 2 * r;
                        float reach = _Amount * (.55 + .7 * hash1(c * 5.1 + _Seed));
                        best = max(best, smoothstep(.028, .004, off) * step(r, reach) * smoothstep(1, .85, r));
                    }
                    a = best * 1.6 + exp(-r * r * 18) * _Amount * .7;
                }
                float amount = _Style > 7.5 ? 1 : _Amount;
                return float4(color * a * amount * i.color.a, 1);
            }
            ENDCG
        }
    }
}
