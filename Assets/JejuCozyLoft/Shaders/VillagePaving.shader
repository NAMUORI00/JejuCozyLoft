Shader "Jeju/Village Paving"
{
 Properties{
  _Wetness("Wet",Range(0,1))=0
  _SnowAmount("Snow",Range(0,1))=0
  _RainIntensity("Rain",Range(0,1))=0
  _SkyTint("Sky",Color)=(.6,.75,.82,1)
  _Night("Night",Range(0,1))=0
 }
 SubShader{
  Tags {"RenderType"="Opaque"}
  Cull Off
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Standard addshadow vertex:VillageUV
  half _Wetness,_SnowAmount,_Night;
  half4 _SkyTint;
  struct Input{float4 color:COLOR;float3 worldPos;float2 metric;};
  half hash(float2 u){float3 a=frac(u.xyx*.1031);a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
  float band(float value,float span,float aa){return 1-smoothstep(max(0,span-aa),span+aa,abs(value));}
  void VillageUV(inout appdata_full v,out Input o){UNITY_INITIALIZE_OUTPUT(Input,o);o.metric=v.texcoord.xy;}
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
   if(id<1.5){
    float dist=abs(p.y);
    half track=band(abs(dist-(id>.5?1.6:.28))-.83,.107,.19);
    tint*=1-.054*track+.047*stain+.23*grain;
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
    if(id==3||id==5){
     tint=lerp(tint,half3(.46,.416,.315),.54*step(.8,key));
     float guide=id==3?band(p.y-.965,.137,aa):0;
     float ribs=band(frac(p.y*21)-.5,.25,.1);
     tint=lerp(tint,half3(.62,.408,.085)*(.87+.13*ribs*fine),guide);
    }
    tint*=.88+.225*key+.093*grain+.037*stain;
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
   half snow=saturate(_SnowAmount*frost);
   o.Albedo=lerp(tint*(1-.24*_Wetness),half3(.645,.705,.74),snow);
   o.Smoothness=.13+.32*_Wetness*(1-snow);
   o.Metallic=id==8?.34:0;
   o.Emission=_SkyTint.rgb*(.009+.013*_Wetness)+half3(1,.731,.43)*_Night*(emit*1.37+i.color.g*(.018+.30*tint.r));
   o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
