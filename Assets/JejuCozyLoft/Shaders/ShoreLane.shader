Shader "Jeju/Shore Lane"
{
 Properties {
  _Wetness("Wet",Range(0,1))=0
  _SnowAmount("Snow",Range(0,1))=0
  _RainIntensity("Rain",Range(0,1))=0
  _SkyTint("Sky",Color)=(.6,.75,.82,1)
  _Distant("Offshore",Float)=0
 }
 SubShader{
  Tags {"RenderType"="Opaque"}
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Standard
  half _Wetness,_SnowAmount,_Distant;
  half4 _SkyTint;
  struct Input {float4 color:COLOR;float3 worldPos;};
  float grit(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
  void surf(Input i,inout SurfaceOutputStandard o)
  {
    float road=(1-step(.5,i.color.g))*(1-i.color.b);
    float across=abs(i.color.r-.5)*2;
    float blur=clamp(fwidth(across),.004,.22);
    float centre=1-smoothstep(.015,.018+blur,across);
    float edge=1-smoothstep(.012,.015+blur,abs(across-.939));
    float markings=saturate(centre+edge)*saturate(.024/blur);
    float track=1-smoothstep(.05,.146,abs(abs(across-.49)-.263));
    float2 xz=i.worldPos.xz;
    float fleck=(grit(floor(xz*44))-.5)*(1-smoothstep(.007,.032,fwidth(xz.x)+fwidth(xz.y)));
    half3 tar=half3(.108,.116,.118)*(1-.075*track+.24*fleck+.041*sin(xz.x*2+sin(xz.y)));
    tar=lerp(tar,half3(.82,.52,.106),markings*(.83+.18*fleck));
    half3 tint=lerp(lerp(half3(.091,.095,.09),half3(.242,.124,.106),step(.76,i.color.g)),tar,road);
    // Hamdeok paving. A brick ribbon delineates the kerb and muted sea-glass
    // blocks continue towards the water. Fade the joints before they shimmer.
    float2 blocks=xz*float2(2.55,4.6);
    blocks.x+=.5*frac(floor(blocks.y)*.5)*2;
    float2 cell=abs(frac(blocks)-.5);
    float aa=clamp(length(fwidth(xz))*3,.008,.5);
    float mortar=smoothstep(.48-aa,.5+aa,max(cell.x,cell.y))*(1-smoothstep(.1,.42,aa));
    half3 sea=lerp(half3(.293,.135,.119),half3(.155,.302,.292),smoothstep(.112,.122,i.color.r));
    sea=lerp(sea,half3(.408,.392,.309),1-smoothstep(.009,.018,abs(i.color.r-.125)));
    sea*=1+.09*(grit(floor(blocks))-.5)+.16*fleck;
    tint=lerp(tint,lerp(sea,half3(.36,.383,.352),mortar*.55),step(.94,i.color.g));
    if(i.color.b>.5){
        float h=i.color.r;
        float seaward=1-step(.0,i.color.a-.5);
        h=saturate(h*(1+seaward*3)-seaward*3);
        float phase=xz.x+.35*xz.y;
        float ridge=sin(phase*1.82+.7*sin(phase*1.32))*.137+sin(phase*3.57)*.063;
        float cap=step(.245,i.color.g);
        float wear=grit(floor(float2(phase*27,i.worldPos.y*34)))-.5;
        float panel=abs(frac(phase*.308)-.5);
        float seam=smoothstep(.492,.5,panel)*(1-smoothstep(.006,.063,fwidth(phase)));
        half3 concrete=lerp(half3(.061,.079,.08),half3(.225,.338,.344),smoothstep(.08,.95,h));
        float w=h-.46-ridge;
        concrete=lerp(concrete,half3(.36,.476,.462),smoothstep(-.022,.023,w)*.66);
        concrete=lerp(concrete,half3(.62,.627,.54),1-smoothstep(.012,.04,abs(w)));
        concrete=lerp(concrete,half3(.078,.096,.089),seaward*(1-smoothstep(.0,.44,h)));
        tint=lerp(concrete,half3(.458,.452,.403),cap)*(.77+.23*h-.16*seam+.102*wear*(1-smoothstep(.02,.095,fwidth(phase))));
    }
    float frost=saturate(_SnowAmount*(1-.77*track*road)*1.3)*(1-i.color.b*(1-step(.24,i.color.g))*.86);
    o.Albedo=lerp(tint*(1-.27*_Wetness),half3(.64,.69,.72),frost);
    o.Smoothness=.14+.31*_Wetness*(1-frost);
    o.Metallic=0;
    o.Emission=_SkyTint.rgb*(.012+_Wetness*.023)+.095*_Distant*tint;
    o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}

