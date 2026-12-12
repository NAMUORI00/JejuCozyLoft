Shader "Jeju/Quayside fittings"
{
 Properties{
  [NoScaleOffset] _Fine("Salt grain",2D)="gray"{}
  _Night("Night",Range(0,1))=0
  _Inside("Sheltered",Range(0,1))=0
  _Wetness("Wet",Range(0,1))=0
  _RainIntensity("Rain",Range(0,1))=0
  _SnowAmount("Snow",Range(0,1))=0
  _SkyTint("Sky",Color)=(.68,.72,.73,1)
 }
 SubShader{
  Tags {"RenderType"="Opaque"}
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Standard
  half _Night,_Wetness,_SnowAmount,_Inside;
  half4 _SkyTint;
  sampler2D _Fine;
  struct Input{float4 color:COLOR;float2 uv_Fine;float3 worldNormal;};
  void surf(Input i,inout SurfaceOutputStandard o)
  {
   half3 c=i.color.rgb;
   #ifndef UNITY_COLORSPACE_GAMMA
   c=GammaToLinearSpace(c);
   #endif
   half tag=i.color.a*255;
   half timber=1-step(20,tag);
   half hardware=1-step(10,abs(tag-40));
   half light=1-step(10,abs(tag-100));
   half fibre=1-step(10,abs(tag-160));
   float2 u=i.uv_Fine;
   half sand=tex2D(_Fine,u*float2(.86,4.2)).g;
   float w=u.y+.0052*sin(5*u.x+8*u.y)+.0028*sin(14*u.x-6*u.y);
   float wood=sin(448*w+12*sand)+.52*sin(210*w+27*sand);
   float near=1-smoothstep(.001,.014,fwidth(w));
   half snow=saturate(1.32*(1-_Inside)*_SnowAmount)*smoothstep(.45,.97,i.worldNormal.y);
   c*=clamp(.889+.64*sand+.086*timber*wood*near,.71,1.31);
   o.Albedo=lerp(c*(1-.23*_Wetness),half3(.62,.66,.72),snow);
   o.Smoothness=lerp(.214+.18*hardware+.245*_Wetness-.114*fibre,.158,snow);
   o.Metallic=.49*hardware*(1-snow);
   o.Emission=half3(1.,.611,.317)*light*_Night*1.32+_SkyTint.rgb*(.003+.007*_Wetness)+_Inside*_Night*c*half3(.178,.127,.087);
   o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
