Shader "Jeju/Coastal Travel"
{
 Properties {
  _Color("Paint", Color)=(.78,.74,.64,1)
  _Drive("Rotation visibility darkness rain",Vector)=(0,1,0,0)
  _Distant("Offshore",Float)=0
 }
 SubShader {
  Tags {"RenderType"="Opaque" "DisableBatching"="True"}
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Standard vertex:vert addshadow
  float4 _Drive;
  half4 _Color;
  half _Distant;
  struct Input {float4 color:COLOR; float4 screenPos;float3 worldPos;};
  void vert(inout appdata_full v)
  {
   if(abs(v.texcoord1.x)>.1){
    float s,c; sincos(_Drive.x,s,c);
    float2x2 R=float2x2(c,-s,s,c);
    float2 centre=float2(.292,v.texcoord1.x);
    v.vertex.yz=centre+mul(R,v.vertex.yz-centre);
    v.normal.yz=mul(R,v.normal.yz);
   }
  }
  void surf(Input i,inout SurfaceOutputStandard o)
  {
    float2 pixel=floor(i.screenPos.xy/i.screenPos.w*_ScreenParams.xy);
    clip(_Drive.y-frac(52.982*frac(dot(pixel,float2(.06711,.00584)))));
    half3 paint=lerp(i.color.rgb,_Color.rgb,step(.93,i.color.a));
    half carGlass=step(.24,i.color.a)*(1-step(.33,i.color.a));
    half lamp=step(.45,i.color.a)*(1-step(.79,i.color.a));
    half red=step(.64,i.color.a)*(1-step(.79,i.color.a));
    // Side repeaters keep lights readable in profile across the water.
    float3 local=mul(unity_WorldToObject,float4(i.worldPos,1)).xyz;
    float lens=length((float2(abs(local.z),local.y)-float2(1.53,.735))*float2(4.2,7.9));
    float marker=(1-smoothstep(.55,1.25,lens))*step(.676,abs(local.x));
    half3 glow=lerp(half3(1,.684,.302),half3(1,.045,.012),step(local.z,0));
    o.Metallic=.17+.19*carGlass;
    o.Smoothness=.26+.22*carGlass+.11*_Drive.w;
    o.Albedo=paint;
    o.Emission=lamp*lerp(half3(1,.85,.58),half3(.8,.054,.012),red)*(.04+_Drive.z*.84+_Drive.w*.13)
         +carGlass*half3(.06,.099,.13)*(1-_Drive.z)+paint*_Distant*.14
         +glow*marker*_Drive.z*(.38+1.6*_Distant);
    o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
