// Cut crystal: every facet catches other light, and it shines from inside.
Shader "Summon/Gem" {
    Properties {
        [HDR] _Glow ("Glow", Color) = (.4,.7,1,1)
        _Power ("Power", Float) = .5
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

            float4 _Glow;
            float _Power, _Clock;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float3 normal : TEXCOORD1; float3 world : TEXCOORD2; float3 local : TEXCOORD3; float2 uv : TEXCOORD0; };

            v2f vert(appdata v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.local = v.vertex.xyz;
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target {
                float3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                float facing = saturate(dot(n, view));
                float3 through = refract(-view, n, .66), back = reflect(-view, n);
                // Other facets shine through the stone.
                float inner = noise3(through * 5 + i.local * 1.6 + float3(0, _Clock * .35, 0));
                inner = pow(inner, 2) * 1.6 + .25 * noise3(through * 14);
                float edge = smoothstep(.06, .0, min(i.uv.x, min(i.uv.y, 1 - i.uv.x - i.uv.y)));
                float3 deep = _Glow.rgb * _Glow.rgb * .22;
                float3 light = lerp(deep, _Glow.rgb, saturate(inner)) * (.35 + 1.5 * _Power);
                light += surroundings(back, _Glow.rgb) * (.7 + pow(1 - facing, 3) * 1.6);
                light += _Glow.rgb * pow(1 - facing, 2.5) * (.4 + _Power);
                light += (edge * .55 + pow(facing, 9) * .35 * _Power) * lerp(_Glow.rgb, 1, .55) * (.4 + _Power);
                return float4(light, 1);
            }
            ENDCG
        }
    }
}
