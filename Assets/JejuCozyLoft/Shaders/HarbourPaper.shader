Shader "Coast/Two sided postcard"
{
    Properties
    {
        [NoScaleOffset] _Shore ("Shoreline",2D)="white"{}
        [NoScaleOffset] _Garden ("Reverse",2D)="white"{}
        _Moon ("Blue hour",Range(0,1))=0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 150
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard noforwardadd
        sampler2D _Shore, _Garden;
        half _Moon;
        struct Input { float2 uv_Shore; float4 color:COLOR; };

        void surf(Input i,inout SurfaceOutputStandard o)
        {
            float2 v=i.uv_Shore;
            float2 uv=(v-float2(.034,.108))/float2(.932,.852);
            float2 edge=min(uv,1-uv);
            float2 paper=min(v,1-v);
            float2 pixel=max(fwidth(uv),.00015);
            half photo=saturate(.5+min(edge.x/pixel.x,edge.y/pixel.y))*i.color.g;
            half reverse=i.color.r;
            half3 ink=lerp(tex2D(_Shore,uv).rgb,tex2D(_Garden,uv).rgb,reverse);
            half3 stock=half3(.758,.706,.590)*lerp(.69,1,i.color.g);
            half bevel=saturate(min(paper.x,paper.y)/.005);
            half3 paperColor=lerp(stock*(.92+.08*bevel),ink,photo);
            half raised=smoothstep(1.05,1.38,length(unity_ObjectToWorld._m00_m10_m20));
            // A print stays readable in moonlight. Its mount picks up the light
            // of the desk lamp, with less room tint once it is in the hand.
            o.Albedo=paperColor*lerp(.71,.18,raised);
            o.Emission=paperColor*lerp(lerp(.122,.28,_Moon),.778,raised);
            o.Smoothness=lerp(.19,.29,photo);
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
