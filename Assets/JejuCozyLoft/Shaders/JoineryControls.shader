Shader "Harbour/Enamel and walnut"
{
 Properties {
    [HideInInspector] _MainTex("Coordinates",2D)="white" {}
    _Pilot("Pilot light",Range(0,1))=1
 }
 SubShader {
    Tags {"RenderType"="Opaque" "Queue"="Geometry"}
    CGPROGRAM
    #pragma target 3.0
    #pragma surface surf Standard fullforwardshadows
    #include "UnityCG.cginc"
    half _Pilot;
    struct Input { half4 color:COLOR; float2 uv_MainTex; float3 worldPos; float3 worldNormal; };
    // Mesh colour holds linear albedo. Surface type is stored in the alpha byte.
    float hash21(float2 p){
        float3 v=frac(float3(p.xyx)*float3(.1031,.11369,.13787));
        v+=dot(v,v.yzx+19.19);
        return frac((v.x+v.y)*v.z);
    }
    float grain(float2 uv){
        float2 p=floor(uv),q=frac(uv);q=q*q*(3-2*q);
        return lerp(lerp(hash21(p),hash21(p+float2(1,0)),q.x),
                lerp(hash21(p+float2(0,1)),hash21(p+1),q.x),q.y);
    }
    void surf(Input i,inout SurfaceOutputStandard o) {
        half kind=floor(i.color.a*255+.5);
        half wood=1-step(.5,abs(kind-1)),metal=1-step(.5,abs(kind-2));
        half pilot=1-step(.5,abs(kind-3)),cloth=1-step(.5,abs(kind-4)),ink=1-step(.5,abs(kind-5));
        float2 u=i.uv_MainTex;
        float footprint=max(length(ddx(u)),length(ddy(u)));
        float fade=1-smoothstep(.0007,.0042,footprint);
        float2 p=u*float2(24,205);
        p.y+=.58*sin(1.2*p.x)+.18*sin(p.x*.64+p.y*.28)+.23*sin(u.x*71);
        float vein=grain(p*.53)-.5;
        float pores=grain(p*float2(2.3,2.15))-.5;
        float weave=sin(u.x*1683)*sin(u.y*1541);
        float brush=sin((u.y+pores*.0002)*4050);
        half3 base=i.color.rgb*(1+wood*(vein*.27+pores*.21*fade)+cloth*weave*.28*fade+metal*brush*.032*fade);
        half3 v=normalize(UnityWorldSpaceViewDir(i.worldPos));
        half grazing=pow(1-saturate(dot(normalize(i.worldNormal),v)),3);
        o.Albedo=base;
        o.Metallic=metal*.62;
        o.Smoothness=saturate(.37+metal*(.22+.042*brush*fade)-cloth*.28-wood*.12+pilot*.12-ink*.13);
        // A narrow amber window, with a cool unlit lens for locating the key at night.
        o.Emission=base*(.034+metal*(.085+.087*grazing)+ink*.055)
            + pilot*lerp(half3(.016,.022,.021),half3(.72,.326,.070),_Pilot);
        o.Alpha=1;
    }
    ENDCG
 }
 FallBack "Diffuse"
}
