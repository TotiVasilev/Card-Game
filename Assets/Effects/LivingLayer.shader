// Puts one layer of a living film on the others. The colors of the pages are already multiplied by their alpha.
// The second coordinate is the strength of the layer, and whether it adds light instead of covering what is below.
Shader "Cards/Living Layer" {
    Properties { _MainTex ("Page", 2D) = "white" {} }
    SubShader {
        Cull Off
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha

        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 how : TEXCOORD1; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; float2 how : TEXCOORD1; };

            v2f vert(appdata v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.how = v.how;
                return o;
            }

            float4 frag(v2f i) : SV_Target {
                float4 c = tex2D(_MainTex, i.uv) * i.how.x;
                c.a *= 1 - i.how.y;
                return c;
            }
            ENDCG
        }
    }
}
