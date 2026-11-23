Shader "Custom/JejuWindowRain"
{
    Properties
    {
        _TintColor ("Tint Color", Color) = (0.72, 0.85, 0.96, 0.35)
        _RainAmount ("Rain Amount", Range(0, 1)) = 0.8
        _Speed ("Fall Speed", Float) = 1.6
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _TintColor;
            half _RainAmount;
            float _Speed;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float col1 = frac(sin(floor(uv.x * 26.0) * 12.9898) * 43758.5453);
                float streak1 = frac(uv.y * 4.5 + _Time.y * (_Speed + col1 * 0.7) + col1 * 7.0);
                float lineX = 1.0 - smoothstep(0.0, 0.16, abs(frac(uv.x * 26.0) - 0.5));
                float drop1 = smoothstep(0.76, 0.99, streak1) * lineX;

                float col2 = frac(sin(floor(uv.x * 42.0) * 78.233) * 19341.123);
                float streak2 = frac(uv.y * 6.5 + _Time.y * (_Speed * 1.25 + col2 * 0.5) + col2 * 3.1);
                float lineX2 = 1.0 - smoothstep(0.0, 0.12, abs(frac(uv.x * 42.0) - 0.5));
                float drop2 = smoothstep(0.82, 0.99, streak2) * lineX2;

                half alpha = saturate((drop1 * 0.65 + drop2 * 0.45) * _RainAmount * _TintColor.a);
                return fixed4(_TintColor.rgb, alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
