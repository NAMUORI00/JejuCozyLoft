#ifndef JEJU_LANE_DAYLIGHT_INCLUDED
#define JEJU_LANE_DAYLIGHT_INCLUDED
#include "UnityCG.cginc"
#include "Lighting.cginc"
sampler2D _LaneDaylight;

// The horizon atlas is in the village's metric space. RGBA holds sky access,
// top surface, density and local grade. Heights are encoded in eighth metres.
inline half2 LaneSky(float3 p,float3 n)
{
 #if defined(UNITY_PASS_SHADOWCASTER) || defined(UNITY_PASS_FORWARDADD)
  return half2(1,1);
 #else
 float2 pixel=abs(ddx(p.xz))+abs(ddy(p.xz));
 float viewMip=clamp(log2(max(.125,max(pixel.x,pixel.y))*7.8),0,3);
 float2 coord=(p.xz+float2(90,48))/float2(180,120);
 float2 rim=saturate(min(coord,1-coord)*float2(18,12));
 half border=rim.x*rim.y;
 if(border<.002) return half2(1,1);
 float4 centre=tex2Dlod(_LaneDaylight,float4(coord+n.xz*.0015,0,viewMip));
 if(centre.a>.999) return half2(1,1);
 half relief=saturate(1-max(0,p.y-(centre.a*31.875-8)-.06)*.48);
 half ao=lerp(1,centre.r,relief*border);
 float3 sun=_WorldSpaceLightPos0.xyz;
 half cover=0;
 if(sun.y>.042 && _WorldSpaceLightPos0.w<.01){
   float horizontal=max(.12,length(sun.xz));
   float2 stride=sun.xz/horizontal/float2(180,120);
   float rise=sun.y/horizontal;
   float2 uv=coord+n.xz/float2(530,350);
   float eye=p.y+8.095+.05*abs(n.y)+.117*(1-abs(n.y));
   // Increasing footprints let broad shadows travel along slopes at sunset.
   const float lengthM[8]={.21,.51,1.07,1.92,3.19,5.34,8.2,13.1};
   [unroll] for(int j=0;j<8;j++){
     float d=lengthM[j];
     float lod=max(viewMip,.62+j*j*.052);
     float3 field=tex2Dlod(_LaneDaylight,float4(uv+stride*d,0,lod)).rgb;
     float diff=field.g*31.875-(eye+rise*d);
     half shade=smoothstep(-.12,.42+.19*d,diff)*saturate(1.08*field.b);
     cover=max(cover,shade);
   }
 }
 half beam=smoothstep(.048,.49,dot(_LightColor0.rgb,half3(.23,.65,.12)));
 return half2(ao,1-cover*border*beam);
 #endif
}
inline half3 LaneAmbient(half2 mask)
{
 // The diffuse sky retains a trace of blue in the shade. Shelter is never black.
 return lerp(half3(.42,.48,.56),half3(1,1,1),mask.y)*lerp(.47,1,mask.x);
}
#endif

