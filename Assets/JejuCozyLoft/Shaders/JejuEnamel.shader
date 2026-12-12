Shader "Jeju/Coastal enamel"
{
 Properties {
  _Color("Clearcoat paint", Color)=(.74,.82,.85,1)
  _Travel("Tyre travel",Vector)=(0,0,0,0)
  _Drive("Wheel motion, presence, night, wet",Vector)=(0,1,0,0)
  _Parked("Parked",Float)=0
  _SkyTint("Sky",Color)=(.52,.66,.79,1)
  _Night("Night",Range(0,1))=0
  _Wetness("Rain",Range(0,1))=0
  _SnowAmount("Snow",Range(0,1))=0
  _RainIntensity("Front",Range(0,1))=0
 }
 SubShader {
  Tags {"RenderType"="Opaque" "DisableBatching"="True"}
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Standard fullforwardshadows vertex:roll addshadow
  #include "UnityCG.cginc"
  half4 _Color,_SkyTint;
  float4 _Drive,_Travel;
  half _Wetness,_Night,_SnowAmount,_RainIntensity,_Parked;
  struct Input {half4 color:COLOR;float4 screenPos;float3 worldPos;float3 worldNormal;float3 local;};
  void roll(inout appdata_full v,out Input o){
   UNITY_INITIALIZE_OUTPUT(Input,o);
   if(abs(v.texcoord1.x)>.1){
    float s,c;sincos(_Drive.x,s,c);
    float2x2 m=float2x2(c,-s,s,c);
    float2 origin=float2(.297,v.texcoord1.x);
    v.vertex.yz=origin+mul(m,v.vertex.yz-origin);
    v.normal.yz=mul(m,v.normal.yz);
    float2 travel=v.vertex.x<0?_Travel.xy:_Travel.zw;
    v.vertex.y+=v.texcoord1.x<0?travel.x:travel.y;
   }
   o.local=v.vertex.xyz;
  }
  void surf(Input i,inout SurfaceOutputStandard o){
   if(_Drive.y<.999){
    float2 px=floor(i.screenPos.xy/i.screenPos.w*_ScreenParams.xy);
    clip(_Drive.y-frac(52.982*frac(dot(px,float2(.06711,.00584))))-.001);
   }
   half tag=floor(i.color.a*255+.5);
   half body=1-step(.5,tag),glass=1-step(.5,abs(tag-3));
   half metals=step(3.5,tag)*(1-step(5.5,tag));
   half lamp=step(5.5,tag)*(1-step(8.5,tag));
   half rubber=1-step(.5,abs(tag-2));
   float3 p=i.local;
   half3 n=normalize(i.worldNormal);
   half3 v=normalize(UnityWorldSpaceViewDir(i.worldPos));
   half3 r=reflect(-v,n);
   half rim=1-saturate(dot(n,v));rim*=rim;
   half wet=max(_Drive.w,_Wetness);
   half night=max(_Drive.z,_Night);
   half up=saturate(n.y);
   half3 paint=i.color.rgb*i.color.rgb;
   paint*=lerp(half3(1,1,1),_Color.rgb,body);
   half fender=smoothstep(.055,.59,p.y);
   half frost=up*_Parked*_SnowAmount*.83*(1-rubber);
   half skyPortion=smoothstep(.002,.6,r.y);
   half3 sky=_SkyTint.rgb*(.121+.22*skyPortion);
   half3 grove=lerp(half3(.014,.023,.022),half3(.032,.046,.039),saturate(.5+.5*sin(r.x*13+r.z*7)));
   half horizon=.063+.031*sin(r.x*9.3+r.z*4.1)+.026*sin(r.z*19.2-r.x*5.13);
   half3 reflection=lerp(grove*(1-night*.92),sky,smoothstep(horizon-.09,horizon+.034,r.y));
   half3 shade=reflection*(.26+.56*rim+.09*wet)*body*lerp(.28,1,fender);
   if(glass>.5){
    // Interior silhouettes behind the sky reflection, sampled separately per eye.
    float3 eye=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz;
    float3 q=p+normalize(p-eye)*.443;
    float2 seat=(float2(abs(q.x)+.61*abs(q.z+.211),q.y)-float2(.539,1.04))*float2(3.4,4.82);
    half headrest=1-smoothstep(.58,1,dot(seat,seat));
    half cabin=(1-.74*headrest)*(1-.37*smoothstep(1.28,1.53,p.y));
    half brow=smoothstep(.133,.414,abs(p.x))*saturate(r.y);
    paint=half3(.013,.024,.029)*cabin;
    shade=reflection*(.21+.63*rim+.19*brow)*(.68+.32*cabin)+half3(.006,.009,.014)*cabin;
   }
   half3 lamps=lerp(half3(1,.793,.534),half3(.86,.032,.007),step(6.5,tag));
   lamps=lerp(lamps,half3(.93,.251,.012),step(7.5,tag));
   half power=.027+.81*smoothstep(.17,.95,night)+.17*wet;
   shade+=lamp*lamps*power*(1-_Parked);
   o.Albedo=lerp(paint*(.73+.27*fender),half3(.74,.79,.81),frost);
   o.Metallic=.065+.217*body+.52*metals+.08*glass;
   o.Smoothness=lerp(clamp(.286+.29*body+.264*metals+.405*glass+.194*lamp+.092*wet-.122*rubber,.13,.765),.143,frost);
   o.Occlusion=.45+.55*fender;
   o.Emission=shade*(1-frost)+o.Albedo*_SkyTint.rgb*.069;
   o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
