// Fills a card around its painting with a soft, dark blur of the same painting. The painting itself stays clear.
Shader "Cards/Card Backdrop" {
    Properties {
        [PerRendererData] _MainTex ("Painting", 2D) = "white" {}
        _Top ("Top of the painting on the card", Range(0,1)) = .9
        _Bottom ("Bottom of the painting on the card", Range(0,1)) = .5
        _Fade ("Soft edge", Range(0,.2)) = .035
        _Light ("Brightness", Range(0,1)) = .55
        _Floor ("Brightness at the bottom", Range(0,1)) = .1
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }
    SubShader {
        // CardEffect: while a card dissolves this part fades out instead of burning.
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CardEffect"="True" }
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

            float _Top, _Bottom, _Fade, _Light, _Floor;

            // The red of the image is the width of the painting on the card, 1 when it fills its window. The green is the
            // part of the height of the window that it fills.
            float4 frag(v2f i) : SV_Target {
                // A few taps on a small version of the picture. The picture needs mip maps for this.
                float3 blur = 0;
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++)
                        blur += tex2Dlod(_MainTex, float4(saturate(i.uv + float2(x, y) * .035), 0, 5.5)).rgb;
                blur /= 9;
                float down = saturate(i.uv.y / max(_Bottom, .001));
                float bottom = _Bottom, top = _Top;
                if (i.color.g < .99) {
                    float spare = (_Top - _Bottom) * (1 - i.color.g) / 2;
                    bottom += spare;
                    top -= spare;
                }
                float inside = smoothstep(bottom - .004, bottom + _Fade, i.uv.y) * smoothstep(top + .004, top - _Fade, i.uv.y);
                float side = abs(i.uv.x - .5) * 2;
                if (i.color.r < .99) inside *= smoothstep(i.color.r + .006, i.color.r - _Fade * 3, side);
                return float4(blur * lerp(_Floor, _Light, down * down), (1 - inside) * i.color.a);
            }
            ENDCG
        }
    }
}
