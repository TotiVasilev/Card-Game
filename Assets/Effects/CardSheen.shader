// A polished frame: a shine crosses it from the bottom left corner to the top right one.
// It is brightest on the bright parts of the picture, so wood stays calmer than metal.
Shader "Cards/Card Sheen" {
    Properties {
        [PerRendererData] _MainTex ("Frame", 2D) = "white" {}
        _Shine ("Shine", Color) = (1,.88,.66,1)
        // Set by CardLights: seconds since the shine started, or -1 while there is none.
        _Clock ("Time", Float) = -1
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

            float4 _Shine;
            float _Clock;

            // The sizes of the picture and of the card in it, and the seconds from corner to corner (also in CardLights).
            static const float2 Picture = float2(230, 350), Card = float2(190, 310);
            static const float Sweep = .9;

            float4 frag(v2f i) : SV_Target {
                float4 color = tex2D(_MainTex, i.uv) * i.color;
                float t = _Clock / Sweep;
                if (t < 0 || t > 1) return color;

                // 0 in the corner where the shine starts, 1 in the opposite one.
                float2 fromMiddle = (i.uv - .5) * Picture;
                float place = dot(fromMiddle, Card) / dot(Card, Card) + .5;
                float away = place - lerp(-.22, 1.22, t * t * (3 - 2 * t));
                float glow = exp(-away * away * 90);
                float core = exp(-away * away * 1600) + .6 * exp(-pow(away + .1, 2) * 5000);

                float bright = max(color.r, max(color.g, color.b));
                color.rgb += _Shine.rgb * glow * (.12 + bright * .75) + core * (.22 + bright * .9);
                return color;
            }
            ENDCG
        }
    }
}
