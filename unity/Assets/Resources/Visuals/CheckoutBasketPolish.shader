Shader "SupermarketRush/UI/Checkout Basket Polish"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Variant ("Locked / Rim / Halo", Float) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Stencil
        {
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

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct Vertex
            {
                float4 pos : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Interpolator
            {
                float4 pos : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _ClipRect;
            half _Variant;

            Interpolator vert(Vertex v)
            {
                Interpolator o;
                o.pos = UnityObjectToClipPos(v.pos);
                o.color = v.color;
                o.uv = v.uv;
                o.local = v.pos.xy;
                return o;
            }

            half4 frag(Interpolator i) : SV_Target
            {
                half4 art = tex2D(_MainTex, i.uv);
                if (_Variant < .5)
                {
                    // Compress contrast in the basket body and cream number plate. Protect saturated produce
                    // in the upper half, and keep the original alpha so the basket stays grounded.
                    half chroma = max(art.r, max(art.g, art.b)) - min(art.r, min(art.g, art.b));
                    half groceries = smoothstep(.33, .55, chroma) * smoothstep(.44, .60, i.uv.y);
                    half body = (1 - smoothstep(.62, .70, i.uv.y)) * (1 - groceries);
                    half3 subdued = art.rgb * .81 + .08;
                    art.rgb = lerp(art.rgb, subdued, body);
                }
                else
                {
                    bool rim = _Variant < 1.5;
                    float2 d = _MainTex_TexelSize.xy * (rim ? 5 : 17);
                    half a = tex2D(_MainTex, i.uv + float2(d.x, 0)).a;
                    half b = tex2D(_MainTex, i.uv - float2(d.x, 0)).a;
                    half c = tex2D(_MainTex, i.uv + float2(0, d.y)).a;
                    half e = tex2D(_MainTex, i.uv - float2(0, d.y)).a;
                    if (rim)
                    {
                        half edge = max(art.a, max(max(a, b), max(c, e)) * .78);
                        half3 goldWhite = lerp(half3(1, .78, .28), half3(1, .99, .88), smoothstep(.32, .82, edge));
                        art = half4(goldWhite, smoothstep(.10, .64, edge) * .98);
                    }
                    else
                    {
                        float2 diagonal = d * .7071;
                        half diagonals = tex2D(_MainTex, i.uv + diagonal).a
                            + tex2D(_MainTex, i.uv - diagonal).a
                            + tex2D(_MainTex, i.uv + float2(diagonal.x, -diagonal.y)).a
                            + tex2D(_MainTex, i.uv + float2(-diagonal.x, diagonal.y)).a;
                        half bloom = saturate(art.a * .62 + (a + b + c + e + diagonals) * .085);
                        art = half4(1, .75, .20, smoothstep(.008, .44, bloom) * .76);
                    }
                }
                art *= i.color;
                #ifdef UNITY_UI_CLIP_RECT
                art.a *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(art.a - .001);
                #endif
                return art;
            }
            ENDCG
        }
    }
}
