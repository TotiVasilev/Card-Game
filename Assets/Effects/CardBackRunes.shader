// Signs that slowly turn around the middle of the picture, with a light that runs along them.
Shader "Cards/Card Back Runes" {
    Properties {
        [PerRendererData] _MainTex ("Signs", 2D) = "white" {}
        _Turn ("Seconds for one turn", Range(5,120)) = 40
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
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float _Turn;

            float4 frag(v2f i) : SV_Target {
                float2 p = i.uv - .5;
                float light = .55 + .45 * sin(atan2(p.y, p.x) * 2 + _Time.y * .9);
                float a = _Time.y / _Turn * 6.28318, c = cos(a), s = sin(a);
                p = float2(p.x * c - p.y * s, p.x * s + p.y * c);
                float4 color = tex2D(_MainTex, p + .5) * i.color;
                color.a *= .4 + .6 * light;
                return color;
            }
            ENDCG
        }
    }
}
