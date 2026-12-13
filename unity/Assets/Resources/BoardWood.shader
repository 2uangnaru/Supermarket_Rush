Shader "Supermarket Rush/Board Wood"
{
    Properties
    {
        [PerRendererData] _MainTex ("Tile Sprite", 2D) = "white" {}
        _WoodShadow ("Wood Shadow", Vector) = (0.53, 0.31, 0.20, 1)
        _WoodSurface ("Wood Surface", Vector) = (0.74, 0.50, 0.29, 1)
        _WoodHighlight ("Wood Highlight", Vector) = (0.96, 0.77, 0.59, 1)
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
        Tags
        {
            "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent"
            "PreviewType"="Plane" "CanUseSpriteAtlas"="True"
        }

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
        Blend One OneMinusSrcAlpha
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
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Fragment
            {
                float4 screen : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
                half4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _ClipRect;
            half4 _WoodShadow, _WoodSurface, _WoodHighlight;

            Fragment vert(Vertex input)
            {
                Fragment output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.screen = UnityObjectToClipPos(input.position);
                output.local = input.position.xy;
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half Tone(half3 rgb)
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb = LinearToGammaSpace(rgb);
                #endif
                return dot(rgb, half3(.2126, .7152, .0722));
            }

            half4 frag(Fragment input) : SV_Target
            {
                half4 center = tex2D(_MainTex, input.uv);
                float2 texel = _MainTex_TexelSize.xy * 3;
                // Soften grain within the existing relief. Only the center sample
                // contributes alpha, so the bevel silhouette and tile mask stay put.
                half tone = Tone(center.rgb) * .50;
                tone += .125 * (
                    Tone(tex2D(_MainTex, input.uv + float2(texel.x, 0)).rgb) +
                    Tone(tex2D(_MainTex, input.uv - float2(texel.x, 0)).rgb) +
                    Tone(tex2D(_MainTex, input.uv + float2(0, texel.y)).rgb) +
                    Tone(tex2D(_MainTex, input.uv - float2(0, texel.y)).rgb));

                half3 wood = lerp(_WoodShadow.rgb, _WoodSurface.rgb, smoothstep(.15, .46, tone));
                wood = lerp(wood, _WoodHighlight.rgb, smoothstep(.46, .69, tone));
                #ifndef UNITY_COLORSPACE_GAMMA
                wood = GammaToLinearSpace(wood);
                #endif
                half4 color = half4(wood, center.a) * input.color;
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(input.local, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - .001);
                #endif
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
