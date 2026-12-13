Shader "Jeju/Village Paving"
{
 Properties{
  [NoScaleOffset] _LaneDaylight("Street visibility",2D)="white"{}
  [NoScaleOffset] _RoadAlbedo("Volcanic asphalt",2D)="gray"{}
  [NoScaleOffset] _RoadDetail("Asphalt relief",2D)="gray"{}
  [NoScaleOffset] _StoneAlbedo("Pressed paver",2D)="gray"{}
  [NoScaleOffset] _StoneDetail("Paver relief",2D)="gray"{}
  _Wetness("Wet",Range(0,1))=0
  _SnowAmount("Snow",Range(0,1))=0
  _RainIntensity("Rain",Range(0,1))=0
  _SkyTint("Sky",Color)=(.6,.75,.82,1)
  _Night("Night",Range(0,1))=0
  [HideInInspector] _Cutting("Roof cover in the pass",Float)=0
 }
 SubShader{
  Tags {"RenderType"="Opaque"}
  Cull Off
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Standard addshadow vertex:VillageUV
  #include "LaneDaylight.cginc"
  sampler2D _RoadAlbedo,_RoadDetail,_StoneAlbedo,_StoneDetail;
  half _Wetness,_SnowAmount,_Night,_RainIntensity,_Cutting;
  half4 _SkyTint;
  struct Input{float4 color:COLOR;float3 worldPos;float2 metric;float3 n;};
  half hash(float2 u){float3 a=frac(u.xyx*.1031);a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
  float band(float value,float span,float aa){return 1-smoothstep(max(0,span-aa),span+aa,abs(value));}
  void VillageUV(inout appdata_full v,out Input o){UNITY_INITIALIZE_OUTPUT(Input,o);o.metric=v.texcoord.xy;
   o.n=UnityObjectToWorldNormal(v.normal);
   float3 axis=abs(o.n.x)<.94?float3(1,0,0):float3(0,0,1);
   v.tangent.xyz=normalize(mul((float3x3)unity_WorldToObject,axis-o.n*dot(axis,o.n)));
   v.tangent.w=-unity_WorldTransformParams.w;}
  void surf(Input i,inout SurfaceOutputStandard o)
  {
   float2 p=i.metric;
   float2 xz=i.worldPos.xz;
   float aa=clamp(length(fwidth(p)),.002,.3);
   half fine=1-smoothstep(.009,.047,aa);
   half grain=(hash(floor((xz+i.worldPos.y*.52)*68))-.5)*fine;
   half stain=sin(xz.x*2+sin(xz.y*1.72))*sin(xz.y*.9+xz.x*.52);
   half id=floor(i.color.r*16+.5);
   half3 tint=half3(.12,.129,.132);
   half frost=1;
   half emit=0;
   half paint=0;
   half bevel=0;
   half wear=0;
   half lane=1-step(1.5,id);
   half up=saturate(i.n.y);
   half2 mask=LaneSky(i.worldPos,i.n);
   float2 st=lerp(xz,float2(xz.x+xz.y,i.worldPos.y),1-up);
   float2 sampleUV=st/(lane>.5?4.52:2.04);
   half4 grainPack;
   half3 mineral;
   if(lane>.5){
      grainPack=tex2D(_RoadDetail,sampleUV);
      mineral=tex2D(_RoadAlbedo,sampleUV).rgb;
   }else{
      grainPack=tex2D(_StoneDetail,sampleUV);
      mineral=tex2D(_StoneAlbedo,sampleUV).rgb;
   }
   float2 macro=float2(st.x*.62+st.y*.78,st.y*.62-st.x*.78)*.0705;
   half cloud=tex2D(_RoadAlbedo,macro).g;
   half broken=saturate((mineral.g-.095)*3.55+cloud*.55);
   if(id<1.5){
    float dist=abs(p.y);
    half track=band(abs(dist-(id>.5?1.6:.28))-.83,.107,.19);
    half gutter=1-smoothstep(.035,.32,abs(dist-(id>.5?3.12:1.58)));
    wear=saturate(.93*track+.48*gutter);
    tint*=half3(.83,.895,.96)*(1-.11*track-.17*gutter+.025*stain+.10*grain);
    tint*=clamp(.37+2.46*mineral+.49*cloud,.53,1.48);
    if(id>.5){
     float crossStreet=1-smoothstep(1.12,1.33,abs(xz.x));
     float turning=band(xz.x-5.1,1.38,.13)*step(p.y,0);
     float yellow=(band(dist,.055,aa)+band(dist-3.01,.045,aa)*(1-turning))*(1-crossStreet);
     tint=lerp(tint,half3(.76,.473,.064),saturate(yellow)*(.88+.16*grain));
     float zebra=band(frac((p.y+.415)/.83)-.5,.235,aa)*crossStreet;
     float stopBar=band(abs(xz.x)-3,.14,aa)*step(0,xz.x*p.y);
     tint=lerp(tint,half3(.74,.72,.64),saturate(zebra+stopBar)*(.92+.1*grain));
     float table=band(abs(xz.x)-28.4,1.29,aa);
     float stripe=smoothstep(.49-aa,.51+aa,frac(xz.x+.45*p.y));
     tint=lerp(tint,lerp(half3(.83,.56,.12),half3(.8,.77,.67),stripe),table*.77);
     paint=saturate(yellow+zebra+stopBar+table);
     half cut=(1-smoothstep(.07,.23,mineral.g))*smoothstep(.15,.31,cloud)*fine;
     tint=lerp(tint,half3(.116,.12,.119),paint*(.084+.41*cut+.15*(1-broken)));
    }
    frost=.71-.45*track;
   }else if(id<5.5||(id>12.5&&id<13.5)){
    float2 block=p*float2(3.23,5.6);
    if(id==4)block=p*float2(1.18,.001);
    else block.x+=.5*step(.5,frac(block.y*.5));
    half key=hash(floor(block));
    float2 c=abs(frac(block)-.5);
    float seam=smoothstep(.476-aa,.5+aa,id==4?c.x:max(c.x,c.y))*(1-smoothstep(.018,.104,aa));
    tint=id==2 ? half3(.177,.292,.28) : id==3?half3(.239,.243,.222):id==4?half3(.39,.38,.35):id==5?half3(.248,.205,.159):half3(.299,.139,.114);
    if(id==2||id==3||id==5){
     // Carry one paving bond round the hill. The warning field terminates
     // the ribs before the continuous coloured stretch of the promenade.
     float flank=step(35.6,abs(xz.x))*(1-step(5.0,xz.y));
     float dry=smoothstep(-13.6,-1.6,xz.y);
     if(id==2||id==3)tint=lerp(tint,lerp(half3(.166,.284,.279),half3(.239,.243,.222),dry),flank);
     half accents=(id==5)?1:lerp(step(2.5,id),dry,flank);
     tint=lerp(tint,half3(.46,.416,.315),.45*step(.8,key)*accents);
     float offset=lerp(.965,.71,flank);
     float guide=band(p.y-offset,.137,aa)*lerp((id==3)?1:0,smoothstep(-9.75,-9.69,xz.y),flank);
     float warning=band(p.y-offset,.269,aa)*band(xz.y+9.487,.266,aa)*flank;
     float ribs=band(frac(p.y*21)-.5,.25,.1);
     float dots=1-smoothstep(.26,.37,length(frac(p*18)-.5));
     float pattern=lerp(ribs,dots,warning);
     tint=lerp(tint,half3(.612,.411,.094)*(.87+.13*pattern*fine),max(guide,warning));
    }
    tint*=.826+.205*key+.05*grain+.021*stain;
    tint*=clamp(.59+1.39*mineral+.27*cloud,.62,1.36);
    bevel=seam;
    tint=lerp(tint,half3(.082,.093,.09),.49*seam);
   }else if(id==6){
    float drain=band(frac(p.x/6.3)-.51,.048,aa*.1);
    float rib=band(frac(p.x*19)-.5,.23,.10);
    tint=lerp(half3(.216,.215,.202),half3(.032,.039,.035)*(.48+rib),drain);
   }else if(id==7){
    half porosity=hash(floor((xz+i.worldPos.y*.372)*36));
    tint=half3(.09,.091,.086)*i.color.b*(1+.19*stain+.2*grain-.47*step(.918,porosity)*fine);
   }else if(id==8)tint=half3(.114,.126,.122);
   else if(id==9){tint=half3(.50,.481,.389);emit=1;frost=0;}
   else if(id==10)tint=half3(.641,.606,.497);
   else if(id==11)tint=half3(.704,.428,.06);
   else if(id==14)tint=half3(.015,.074,.199);
   else tint=half3(.07,.071,.044);
   half snow=saturate(_SnowAmount*frost*(.74+.44*broken)*(1-.29*paint)*lerp(.49,1,mask.x));
   half opening=lerp(1,saturate(i.color.a),_Cutting);
   snow*=opening;
   half pool=up*lane*smoothstep(.13,.307,cloud-.13*mineral.g+.038*stain)*(1-wear*.48);
   half wet=_Wetness*saturate(.73+.35*pool+.21*grainPack.w);
   half2 relief=(grainPack.xy*2-1)*(lane>.5?.65:.46);
   float2 delta=(float2(ddx(bevel),ddy(bevel))*.08);
   // Filtered aggregate and a rounded edge instead of high-frequency bright points.
   float2 tx=ddx(st),ty=ddy(st);
   relief+=.073*(delta.x*tx/max(.0001,dot(tx,tx))+delta.y*ty/max(.0001,dot(ty,ty)));
   o.Normal=normalize(half3(relief*(1-.68*snow)*(1-.29*wet)*(1-.32*paint),1));
   o.Albedo=lerp(tint*(1-.33*wet),half3(.645,.705,.74),snow)*LaneAmbient(mask);
   o.Occlusion=lerp(.82,1,grainPack.a)*lerp(.74,1,mask.x);
   o.Smoothness=clamp(.094+.17*(1-grainPack.z)+.061*paint+.054*wear+(.267+.31*pool)*wet*(1-snow),.055,.677);
   o.Metallic=id==8?.34:0;
   o.Emission=_SkyTint.rgb*(.004+.008*wet)*mask.x+_SkyTint.rgb*(.043*pool*wet*(1-snow))*(.65+.35*mask.y)+half3(1,.731,.43)*_Night*(emit*1.37+i.color.g*(.018+.30*tint.r));
   o.Albedo*=opening;
   o.Smoothness*=.32+.68*opening;
   o.Occlusion*=.11+.89*opening;
   o.Emission*=opening;
   o.Emission+=half3(.103,.068,.032)*(1-opening)*i.color.g*(.15+tint.r);
   o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
