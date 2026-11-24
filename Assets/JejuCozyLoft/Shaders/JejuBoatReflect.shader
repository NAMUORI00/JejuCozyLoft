Shader "JejuCozyLoft/JejuBoatReflect"
{
    Properties
    {
        _Color ("Reflection Tint", Color) = (1.0, 0.92, 0.74, 1)
        _Intensity ("Night Intensity", Range(0, 4)) = 1.6
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100
        ZWrite Off
        Cull Off
        Blend SrcAlpha One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Intensity;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float4 wp = mul(unity_ObjectToWorld, v.vertex);
                o.worldPos = wp.xyz;
                o.pos = mul(UNITY_MATRIX_VP, wp);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Soft elliptical horizontal falloff + tapered longitudinal tail from boat toward viewer
                float xCenter = abs(i.uv.x - 0.5) * 2.0;
                float xMask = pow(saturate(1.0 - xCenter), 1.85);
                float yMask = pow(saturate(1.0 - i.uv.y), 1.35) * smoothstep(0.0, 0.08, i.uv.y);

                // Animated broken wave shimmer stripes (dancing ocean star reflections!)
                float t = _Time.y;
                float shimmerA = sin(i.worldPos.z * 3.8 + t * 2.4 + sin(i.worldPos.x * 1.4)) * 0.5 + 0.5;
                float shimmerB = sin(i.worldPos.z * 7.6 - t * 3.1 + i.worldPos.x * 0.9) * 0.5 + 0.5;
                float sparkle = smoothstep(0.28, 0.92, shimmerA * 0.65 + shimmerB * 0.45);

                float alpha = xMask * yMask * (0.24 + 0.76 * sparkle) * saturate(_Intensity * 0.48);
                fixed3 col = _Color.rgb * _Intensity * (0.65 + 0.65 * sparkle);
                return fixed4(col, alpha);
            }
            ENDCG
        }
    }
}
