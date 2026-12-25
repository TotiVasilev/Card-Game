// The rings of the summoning gate: dark metal with gilded edges and runes that light up. The light comes from the
// core in their middle.
Shader "Summon/Metal" {
    Properties {
        _Runes ("Runes", 2D) = "black" {}
        _Metal ("Metal", Color) = (.2,.2,.26,1)
        _Trim ("Trim", Color) = (1,.72,.34,1)
        [HDR] _Glow ("Glow", Color) = (.4,.7,1,1)
        _Power ("Power", Float) = .3
        _Core ("Light of the core", Float) = 1
        _Marks ("Dial marks", Float) = 0
        _Clock ("Clock", Float) = 0
    }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "SummonNoise.cginc"

            sampler2D _Runes;
            float4 _Metal, _Trim, _Glow;
            float _Power, _Core, _Marks, _Clock;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 vertex : SV_POSITION; float3 normal : TEXCOORD1; float3 world : TEXCOORD2; float2 uv : TEXCOORD0; float3 middle : TEXCOORD3; float face : TEXCOORD4; };

            v2f vert(appdata v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.middle = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                o.uv = v.uv;
                o.face = v.color.r;
                return o;
            }

            float4 frag(v2f i) : SV_Target {
                float3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                float3 toCore = normalize(i.middle - i.world + n * .35);
                // Fine lines from the forge, and worn places.
                float grain = noise3(float3(i.uv.x * 900, i.uv.y * 24, 3)) * .5 + noise3(float3(i.uv.x * 90, i.uv.y * 5, 9)) * .5;
                float v = i.uv.y;
                // Gilded bands along both edges of the broad faces, with a groove beside them.
                float edge = smoothstep(.115, .1, v) + smoothstep(.885, .9, v);
                float groove = smoothstep(.02, 0, abs(v - .135)) + smoothstep(.02, 0, abs(v - .865));
                edge = lerp(1, edge, i.face);
                groove *= i.face;
                float3 base = lerp(_Metal.rgb * (.55 + .6 * grain), _Trim.rgb * (.7 + .45 * grain), saturate(edge));

                float3 mirrored = reflect(-view, n);
                float rim = pow(1 - saturate(dot(n, view)), 4);
                float3 light = surroundings(mirrored, _Glow.rgb) * base * 2.6 + base * .1;
                float reach = saturate(dot(n, toCore)) * .75 + .25 * abs(dot(n, toCore));
                light += base * _Glow.rgb * reach * _Core * 1.3;
                light += _Glow.rgb * pow(saturate(dot(mirrored, toCore)), 24) * _Core * .8;
                light += _Glow.rgb * rim * .25 * (.4 + _Power);
                light *= 1 - .8 * saturate(groove);

                float mark;
                if (_Marks > 0) {
                    // Lines like on a clock instead of letters, every fifth one longer.
                    float at = i.uv.x * _Marks, line1 = abs(frac(at) - .5) * 2, fifth = step(.8, frac(floor(at) / 5 + .81));
                    mark = smoothstep(.86, .93, line1) * step(abs(v - .5), lerp(.12, .3, fifth));
                } else {
                    float inside = saturate((v - .2) / .6);
                    mark = tex2Dgrad(_Runes, float2(i.uv.x * 1.0, inside), ddx(i.uv * float2(1, 1.6)), ddy(i.uv * float2(1, 1.6))).a * step(.2, v) * step(v, .8);
                }
                mark *= i.face;
                // The letters breathe, and brighter waves run around the ring.
                float wave = pow(saturate(sin(i.uv.x * 12.566 - _Clock * 2.4) * .5 + .5), 6);
                light += mark * _Glow.rgb * (_Power * (1.1 + 2.6 * wave) + .05);
                light += groove * _Glow.rgb * _Power * .35;
                return float4(light, 1);
            }
            ENDCG
        }
    }
}
