Shader "Gatekeeper/Manuscript"
{
    Properties
    {
        [PerRendererData] _MainTex ("Print", 2D) = "white" {}
        _Pigment ("Linear reflectance and saturation", Vector) = (1,1,1,1)
        _ColorMask ("Color Mask", Float) = 15
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            float4 _ClipRect;
            half4 _Pigment;
            struct varying
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
                half4 color : COLOR;
            };
            varying vert(appdata_full v)
            {
                varying o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.local = v.vertex.xy;
                o.color = v.color;
                return o;
            }
            half4 frag(varying i) : SV_Target
            {
                half4 s = tex2D(_MainTex, i.uv);
                // Grade the original printed inks in linear light, retaining the grain,
                // the edge alpha and the lighting painted on a turning leaf.
                half luma = dot(s.rgb, half3(.2126, .7152, .0722));
                s.rgb = lerp(luma.xxx, s.rgb, _Pigment.a) * _Pigment.rgb;
                s *= i.color;
                #ifdef UNITY_UI_CLIP_RECT
                s.a *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(s.a - .001);
                #endif
                return s;
            }
            ENDCG
        }
    }
}
