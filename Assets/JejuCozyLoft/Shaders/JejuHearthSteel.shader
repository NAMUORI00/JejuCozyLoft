Shader "Jeju/Hearth steel"
{
    Properties
    {
        [NoScaleOffset] _Pores("Hammer marks and ash",2D)="gray"{}
        _HearthOrigin("Fire basket origin",Vector)=(0,0,0,0)
        _Heat("Reflected ember light",Range(0,1))=0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows
        #include "UnityCG.cginc"
        sampler2D _Pores;
        float3 _HearthOrigin;
        half _Heat;
        struct Input {float3 worldPos;float3 worldNormal;};
        void surf(Input i,inout SurfaceOutputStandard o){
            float3 p=i.worldPos-_HearthOrigin;
            float3 n=normalize(i.worldNormal);
            float r=length(p.xz);
            float2 uv=(p.xz+float2(.23,.87)*p.y)*1.65;
            half pit=saturate(dot(tex2D(_Pores,uv).rgb,half3(.45,1.25,.3)));
            float2 dir=p.xz/max(r,.005);
            half up=smoothstep(-.15,.72,n.y-dot(n.xz,dir)*.53);
            half edge=smoothstep(.287,.301,p.y);
            half stand=1-smoothstep(.107,.129,p.y);
            half oxidized=saturate(.17+.26*pit+.055*sin(p.y*612+pit)+.47*stand);
            half iron=lerp(.053,.022,oxidized)*(.72+.38*pit+.21*edge);
            o.Albedo=iron*lerp(half3(1,.92,.87),half3(.93,.98,1),edge);
            o.Metallic=lerp(.68,.295,oxidized);
            o.Smoothness=clamp(.40+.22*edge+.13*pit-.18*oxidized,.17,.67);
            o.Occlusion=.61+.39*smoothstep(.024,.156,p.y);
            half variable=.86+.073*sin(dot(dir,float2(4,6))+1.71*_Time.y)
                          +.038*sin(dot(dir,float2(-7,5))-2.13*_Time.y)+.18*pit;
            float3 lightDir=normalize(float3(0,.329,0)-p);
            float3 eye=normalize(_WorldSpaceCameraPos-i.worldPos);
            half glint=pow(saturate(dot(n,normalize(eye+lightDir))),10);
            half warm=(.014+.138*glint+.115*(1-smoothstep(.12,.34,r)))*up+.0027+.013*edge;
            o.Emission=half3(1,.191,.027)*warm*variable*_Heat*(1-.7*stand);
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
