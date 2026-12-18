Shader "Gatekeeper/RoomLight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Source", 2D) = "white" {}
        _Grade ("Morning, overcast, night, epilogue", Vector) = (1,0,0,0)
        _Lamp ("Lamp", Float) = .16
        _Layer ("Backdrop, portrait, prop", Float) = 0
        _Dim ("End frame", Float) = 0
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
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex;
            float4 _ClipRect;
            float4 _Grade;
            float _Lamp, _Layer, _Dim;
            struct v2f { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float2 local : TEXCOORD1; fixed4 color : COLOR; };
            v2f vert(appdata_full input)
            {
                v2f o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.local = input.vertex.xy;
                o.uv = input.texcoord.xy;
                o.color = input.color;
                return o;
            }
            float pool(float2 p, float2 center, float2 radius)
            {
                float2 q = (p - center) / radius;
                return exp2(-dot(q,q) * 2.2);
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float4 s = tex2D(_MainTex, i.uv);
                // Legacy paper cutouts have no mip chain. Filter within a screen pixel
                // before shrinking the 1536px illustrations to a desk slot.
                if (_Layer > 1.5)
                {
                    float2 u = ddx(i.uv)*.35, v = ddy(i.uv)*.35;
                    s += tex2D(_MainTex,i.uv+u) + tex2D(_MainTex,i.uv-u);
                    s += tex2D(_MainTex,i.uv+v) + tex2D(_MainTex,i.uv-v);
                    s += tex2D(_MainTex,i.uv+u+v) + tex2D(_MainTex,i.uv-u-v);
                    s += tex2D(_MainTex,i.uv-u+v) + tex2D(_MainTex,i.uv+u-v);
                    s *= 1.0/9;
                }
                float2 p = float2(i.uv.x, 1-i.uv.y);
                // Linear-light gains. Keep local contrast in the original brushwork.
                float3 gain = _Grade.x * float3(1.05,1.01,.965)
                            + _Grade.y * float3(.61,.75,.88)
                            + _Grade.z * float3(.118,.187,.316)
                            + _Grade.w * float3(1.17,.94,.755);
                float luma = dot(s.rgb,float3(.2126,.7152,.0722));
                float3 src = lerp(s.rgb,luma.xxx, .24 * _Grade.y + .14 * _Grade.w + .20*step(1.5,_Layer));
                float3 col = src * gain;
                float3 fire = float3(1,.47,.16);
                if (_Layer < .5)
                {
                    float window = pool(p,float2(.076,.35),float2(.28,.89));
                    float sky = (1-smoothstep(.135,.195,p.x)) * (1-smoothstep(.55,.64,p.y));
                    float lamp = pool(p,float2(.781,.31),float2(.103,.315));
                    float candles = pool(p,float2(.49,.104),float2(.121,.184));
                    float desk = pool(p,float2(.648,.87),float2(.286,.182));
                    col *= 1 - _Grade.z * (.57*sky + .18*window);
                    col += window * (_Grade.x * float3(.016,.012,.008) + _Grade.w * float3(.046,.026,.012)
                                  + _Grade.y * float3(.008,.012,.016) + _Grade.z * float3(.001,.003,.008));
                    // Preserve only the localized highlights already painted into the supplied plate.
                    col += fire * (lamp * _Lamp * (.105 + 2.2 * luma) +
                           candles * (.009 + .46*luma) + desk * _Lamp * (.026 + .4*luma));
                    float2 v = (p-.5)*2;
                    col *= 1-.105*dot(v,v);
                }
                else
                {
                    // No horizontal mirroring. Soft key from the left window and warm right bounce.
                    float side = smoothstep(.14,.92,p.x);
                    float depth = smoothstep(.61,1,p.y);
                    float portrait = 1-step(1.5,_Layer);
                    col *= (1.14-.41*side-.17*depth*portrait);
                    col += src * fire * _Lamp * (.18 + 1.04*side + .35*depth);
                    col += (1-side)*float3(.005,.006,.008)*(.65+.35*_Grade.y);
                }
                s.rgb = col * (1 - .64 * _Dim);
                #ifdef UNITY_UI_CLIP_RECT
                    s.a *= UnityGet2DClipping(i.local,_ClipRect);
                #endif
                return s * i.color;
            }
            ENDCG
        }
    }
}
