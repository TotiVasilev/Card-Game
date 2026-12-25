// The night around the gate: clouds of light that turn slowly, and stars.
Shader "Summon/Sky" {
    Properties {
        _ColorA ("Clouds", Color) = (.1,.25,.6,1)
        _ColorB ("Bright clouds", Color) = (1,.6,.25,1)
        _Energy ("Energy", Float) = 0
        _Dark ("Darkness", Range(0,1)) = 0
        _Clock ("Clock", Float) = 0
    }
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Opaque" }
        Cull Off
        ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "SummonNoise.cginc"

            float4 _ColorA, _ColorB;
            float _Energy, _Dark, _Clock;
            struct v2f { float4 vertex : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION) {
                v2f o;
                o.vertex = UnityObjectToClipPos(vertex);
                o.dir = vertex.xyz;
                return o;
            }

            float stars(float3 dir, float cells, float share) {
                float3 p = dir * cells, cell = floor(p);
                float seed = hash3(cell);
                float3 spot = float3(hash3(cell + 3.1), hash3(cell + 7.7), hash3(cell + 5.3)) * .6 + .2;
                float d = length(frac(p) - spot);
                return step(1 - share, seed) * smoothstep(.13, 0, d) * (.55 + .45 * sin(_Clock * (1 + 3 * hash3(cell + 1.7)) + seed * 90));
            }

            float4 frag(v2f i) : SV_Target {
                float3 dir = normalize(i.dir);
                // Everything turns around the axis of the gate.
                float turn = _Clock * .012 + length(dir.xy) * .5;
                float s = sin(turn), c = cos(turn);
                float3 p = float3(c * dir.x - s * dir.y, s * dir.x + c * dir.y, dir.z);
                float3 warp = float3(fbm3(p * 2.1 + _Clock * .01, 3), fbm3(p * 2.1 + 5.2, 3), fbm3(p * 2.1 + 9.4 - _Clock * .008, 3));
                float cloud = fbm3(p * 2.3 + warp * 1.9, 5);
                float veil = smoothstep(.4, .88, cloud), core = smoothstep(.62, .98, cloud + .18 * warp.x);
                float middle = exp(-dot(dir.xy, dir.xy) * 5) * step(0, dir.z);
                float3 light = float3(.004, .006, .016) + _ColorA.rgb * veil * (.26 + .5 * _Energy) + _ColorB.rgb * core * (.3 + _Energy);
                light += lerp(_ColorA.rgb, _ColorB.rgb, .5) * middle * (.07 + .5 * _Energy) * (.6 + veil);
                float dust = 1 - .7 * smoothstep(.45, .75, fbm3(p * 4.6 + warp, 4));
                light *= dust;
                float3 tint = lerp(float3(.7, .82, 1), float3(1, .86, .66), hash3(floor(dir * 40)));
                light += (stars(dir, 46, .1) * 1.1 + stars(dir, 90, .08) * .6 + stars(dir, 21, .05) * 1.9) * tint;
                return float4(light * (1 - _Dark), 1);
            }
            ENDCG
        }
    }
}
