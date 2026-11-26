Shader "Jeju/Suspension fabric"
{
    Properties { _Cutoff ("Weave opening", Range(0,1)) = 0.42
                 _MainTex ("Woven suspension", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard alphatest:_Cutoff addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        struct Input { float2 uv_MainTex; float facing : VFACE; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 thread = tex2D(_MainTex, IN.uv_MainTex);
            o.Albedo = thread.rgb;
            o.Alpha = thread.a;
            o.Normal = float3(0,0,IN.facing >= 0 ? 1 : -1);
            o.Smoothness = .23;
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/Diffuse"
}
