Shader "SupermarketRush/IntroGrade"
{
    // First-launch intro only: brightens and freshens the video to the game's palette. Black stays black.
    Properties
    {
        [PerRendererData] _MainTex ("Picture", 2D) = "white" {}
        _Gain ("Gain RGB, gamma in W", Vector) = (1,1,1,1)
        _Saturation ("Saturation", Float) = 1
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
            float4 _Gain;
            half _Saturation;

            struct AppData
            {
                float4 position : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(AppData input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 picture = tex2D(_MainTex, input.uv);
                half3 color = pow(max(picture.rgb, .0001), _Gain.w) * _Gain.rgb;
                half light = dot(color, half3(.299, .587, .114));
                color = saturate(lerp(light.xxx, color, _Saturation));
                return half4(color, picture.a) * input.color;
            }
            ENDCG
        }
    }
}
