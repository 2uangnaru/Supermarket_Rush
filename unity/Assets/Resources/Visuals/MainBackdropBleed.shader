Shader "SupermarketRush/MainBackdropBleed"
{
    Properties
    {
        [PerRendererData] _MainTex ("Backdrop", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            struct AppData
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(AppData input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                return output;
            }

            half3 SampleBackdrop(float2 uv)
            {
                return tex2D(_MainTex, saturate(uv)).rgb;
            }

            half3 SoftBackdrop(float2 uv, float2 radius)
            {
                half3 color = SampleBackdrop(uv) * .24;
                color += SampleBackdrop(uv + float2(radius.x, 0)) * .13;
                color += SampleBackdrop(uv - float2(radius.x, 0)) * .13;
                color += SampleBackdrop(uv + float2(0, radius.y)) * .13;
                color += SampleBackdrop(uv - float2(0, radius.y)) * .13;
                color += SampleBackdrop(uv + radius) * .06;
                color += SampleBackdrop(uv - radius) * .06;
                color += SampleBackdrop(uv + float2(radius.x, -radius.y)) * .06;
                color += SampleBackdrop(uv + float2(-radius.x, radius.y)) * .06;
                return color;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 edge = saturate(uv);
                float2 beyond = abs(uv - edge);
                if (max(beyond.x, beyond.y) < .00001)
                    return tex2D(_MainTex, uv);

                if (uv.y > 1.0)
                {
                    // Sample open sky in the reference image and fade into it above the plate.
                    half3 blue = SoftBackdrop(float2(clamp(uv.x, .34, .91), .988), float2(.102, .002));
                    half3 edgeSky = SoftBackdrop(float2(edge.x, 1.0), float2(beyond.y*.62, .001));
                    return half4(lerp(edgeSky, blue, smoothstep(0.0, .033, beyond.y)), 1);
                }

                float border = max(beyond.x, beyond.y);
                if (beyond.x > .00001)
                {
                    // Smooth side margins preserve the reference image without cloning storefronts or pots.
                    half3 nearEdge = SoftBackdrop(edge, float2(.35, .64) * border);
                    half3 sky = SoftBackdrop(float2(.55, .985), float2(.11, .015));
                    half3 plaza = SoftBackdrop(float2(.51, .16), float2(.12, .12));
                    half3 atmosphere = lerp(plaza, sky, smoothstep(.45, .96, edge.y));
                    return half4(lerp(nearEdge, atmosphere, smoothstep(.012, .125, border)), 1);
                }

                float2 mirrored = saturate(edge + (edge - uv) * .64);
                return half4(SoftBackdrop(mirrored, float2(.44, .38) * border), 1);
            }
            ENDCG
        }
    }
}
