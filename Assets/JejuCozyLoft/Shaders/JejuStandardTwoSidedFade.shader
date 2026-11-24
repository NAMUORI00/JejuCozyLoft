// JejuCozyLoft / JejuStandardTwoSidedFade
// Unity Standard (GGX, metallic workflow) premultiplied-alpha transparent surface shader with configurable
// culling: clear glass keeps full-strength specular/reflection highlights while the body fades (Standard
// "Transparent" mode), and thin sheets (glass panes, sheer curtains, bath water, icicles) render from both sides.
Shader "JejuCozyLoft/JejuStandardTwoSidedFade"
{
    Properties
    {
        _Color ("Albedo Tint (A = Opacity)", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo (RGB) Alpha (A)", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0, 1)) = 0.5
        _GlossMapScale ("Smoothness Map Scale", Range(0, 1)) = 1
        [Gamma] _Metallic ("Metallic", Range(0, 1)) = 0
        [NoScaleOffset] _MetallicGlossMap ("Metallic (R) Smoothness (A)", 2D) = "white" {}
        _BumpScale ("Normal Scale", Float) = 1
        [NoScaleOffset][Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        [NoScaleOffset] _EmissionMap ("Emission Map", 2D) = "white" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        LOD 300
        Cull [_Cull]

        CGPROGRAM
        #pragma surface surf Standard alpha:premul fullforwardshadows
        #pragma target 3.0
        #pragma multi_compile_instancing
        #pragma shader_feature_local _NORMALMAP
        #pragma shader_feature_local _METALLICGLOSSMAP
        #pragma shader_feature_local _EMISSION

        sampler2D _MainTex;
        sampler2D _MetallicGlossMap;
        sampler2D _BumpMap;
        sampler2D _EmissionMap;
        fixed4 _Color;
        half _Glossiness;
        half _GlossMapScale;
        half _Metallic;
        half _BumpScale;
        half4 _EmissionColor;

        struct Input
        {
            float2 uv_MainTex;
            fixed facing : VFACE;
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Alpha = c.a;

        #if defined(_METALLICGLOSSMAP)
            half4 mg = tex2D(_MetallicGlossMap, IN.uv_MainTex);
            o.Metallic = mg.r;
            o.Smoothness = mg.a * _GlossMapScale;
        #else
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
        #endif

        #if defined(_NORMALMAP)
            half3 n = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
        #else
            half3 n = half3(0.0h, 0.0h, 1.0h);
        #endif
            o.Normal = IN.facing > 0 ? n : -n;

        #if defined(_EMISSION)
            o.Emission = tex2D(_EmissionMap, IN.uv_MainTex).rgb * _EmissionColor.rgb;
        #endif
        }
        ENDCG
    }
    FallBack "Legacy Shaders/Transparent/VertexLit"
}
