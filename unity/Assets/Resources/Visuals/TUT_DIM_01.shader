Shader "SupermarketRush/TutorialDim"
{
    // First-time lessons only: one full-screen tint with rounded cut-outs over the cells the lesson talks about.
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Area ("Size XY, centre ZW", Vector) = (1080,1920,540,960)
        _Radius ("Corner radius", Float) = 36
        _Sharp ("Pixels per unit", Float) = 1
        _Count ("Cut-outs", Int) = 0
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

            #define MAX_HOLES 16
            float4 _Area;
            float4 _Holes[MAX_HOLES]; // Centre XY and half size ZW, in canvas units from the middle of the screen.
            float _Radius, _Sharp;
            int _Count;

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
                float2 spot : TEXCOORD0;
            };

            Varyings vert(AppData input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.color = input.color;
                output.spot = input.uv * _Area.xy - _Area.zw;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float away = 100000;
                for (int i = 0; i < MAX_HOLES; i++)
                {
                    float2 size = _Holes[i].zw;
                    float r = min(_Radius, min(size.x, size.y));
                    float2 q = abs(input.spot - _Holes[i].xy) - size + r;
                    float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - r;
                    away = min(away, i < _Count ? d : 100000);
                }
                half4 tint = input.color;
                tint.a *= saturate(away * _Sharp + .5);
                return tint;
            }
            ENDCG
        }
    }
}
