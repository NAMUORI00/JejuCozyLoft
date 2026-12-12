Shader "Jeju/CoastalMeadow" {
 Properties { _Color("Grass",Color)=(.3,.4,.2,1) }
 SubShader {Tags {"RenderType"="Opaque"} Cull Off
 CGPROGRAM
 #pragma surface surf Lambert vertex:vert addshadow
 #include "UnityCG.cginc"
 fixed4 _Color;
 struct Input {float3 worldPos;};
 void vert(inout appdata_full v){
     float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
     float gust=sin(dot(w.xz,float2(.98,.57))+_Time.y*1.18);
     v.vertex.xz+=float2(.015,.007)*gust*saturate(v.texcoord.y);
     v.normal=normalize(float3(v.normal.x*.16,1,v.normal.z*.16));}
 void surf(Input IN,inout SurfaceOutput o){
     float2 p=IN.worldPos.xz;
     half wave=.5+.5*sin(dot(p,float2(.91,.53))+sin(p.y*1.36+p.x*.34));
     half close=1-smoothstep(4,16,length(UnityWorldSpaceViewDir(IN.worldPos)));
     half speckle=.93+.056*close*sin(dot(p,float2(5.1,2.6)));
     o.Albedo=_Color.rgb*lerp(half3(.42,.72,.55),half3(1.02,1.13,.85),lerp(.46,wave,.65+.35*close))*speckle;
 }
 ENDCG
 }Fallback "Diffuse"
}
