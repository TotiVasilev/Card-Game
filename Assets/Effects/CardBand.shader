// Signs that travel along the border of a card, with a light passing through them.
Shader "Cards/Card Band" {
    Properties {
        [PerRendererData] _MainTex ("Signs", 2D) = "white" {}
        _Speed ("Speed (repeats per second)", Range(-.2,.2)) = .012
        _Glow ("Passing light", Range(0,2)) = 1
        // Set by CardLights: how long the signs have been moving, and 0 while they rest.
        _Clock ("Time", Float) = 0
        _Life ("Moving", Range(0,1)) = 0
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
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float _Speed, _Glow, _Clock, _Life;

            fixed4 frag(v2f i) : SV_Target {
                float shape = tex2D(_MainTex, float2(i.uv.x - _Clock * _Speed, i.uv.y)).a;
                float light = pow(.5 + .5 * sin(i.uv.x * 6.28318 - _Clock * .9), 6) * _Glow * _Life;
                return fixed4(lerp(i.color.rgb, 1, saturate(light * .7)), shape * i.color.a * saturate(.62 + light * .5));
            }
            ENDCG
        }
    }
}
