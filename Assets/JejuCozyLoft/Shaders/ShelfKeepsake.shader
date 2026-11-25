Shader "Jeju/Shelf Keepsake" {
    Properties {
        _MainTex ("Surface", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _ShelfHeight ("Shelf top in world space", Float) = 1.735
    }
    SubShader {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        LOD 150
        CGPROGRAM
        #pragma surface surf Lambert
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        float _ShelfHeight;
        struct Input { float2 uv_MainTex; };
        void surf(Input input, inout SurfaceOutput output) {
            clip(_WorldSpaceCameraPos.y - _ShelfHeight - 0.006);
            output.Albedo = tex2D(_MainTex, input.uv_MainTex).rgb * _Color.rgb;
        }
        ENDCG
    }
    Fallback Off
}
