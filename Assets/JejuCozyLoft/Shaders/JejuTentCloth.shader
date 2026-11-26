Shader "Jeju/Weatherproof Fly"
{
    Properties
    {
        _Color ("Dye", Color) = (1,1,1,1)
        _MainTex ("Ripstop weave", 2D) = "white" {}
        _Wetness ("Wetness", Range(0,1)) = 0
        _SnowAmount ("Snow", Range(0,1)) = 0
        _RainIntensity ("Rain", Range(0,1)) = 0
        _SkyTint ("Sky", Color) = (.3,.3,.3,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color, _SkyTint;
        half _Wetness, _SnowAmount, _RainIntensity;
        struct Input { float2 uv_MainTex; float3 worldNormal; float3 worldPos; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            half up = normalize(IN.worldNormal).y;
            half exposed = smoothstep(.025,.42,up);
            half wet = exposed*saturate(_Wetness+.08*_RainIntensity);
            float2 p = IN.worldPos.xz;
            half variation = .5+.27*sin(dot(p,float2(7.1,4.0)))+.17*sin(dot(p,float2(-9.3,13.0)));
            half snow = smoothstep(.20,.82,_SnowAmount*(.82+.26*variation))*smoothstep(.34,.85,up);
            half3 cloth = tex2D(_MainTex,IN.uv_MainTex).rgb*_Color.rgb;
            o.Albedo = lerp(cloth*(1-.22*wet),half3(.77,.82,.84),snow*.89);
            o.Smoothness = lerp(.22+.20*wet,.16,snow);
            o.Metallic = 0;
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
