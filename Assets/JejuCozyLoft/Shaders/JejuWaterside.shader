Shader "Jeju/Waterside paving"
{
 Properties {
  [NoScaleOffset] _WalkField("Contact and street light",2D)="white"{}
  [NoScaleOffset] _Asphalt("Road aggregate",2D)="gray"{}
  [NoScaleOffset] _Pavers("Walkway",2D)="gray"{}
  [NoScaleOffset] _Concrete("Granite grains",2D)="gray"{}
  _TrafficA("Towards the bay",Vector)=(0,0,0,0)
  _TrafficB("Towards town",Vector)=(0,0,0,0)
  _Night("Night",Range(0,1))=0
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
  half _Night;
  float4 _TrafficA,_TrafficB;
  sampler2D _Asphalt,_Concrete,_Pavers,_WalkField;
  struct Input {float4 color:COLOR;float3 worldPos;float2 uv_Asphalt;float2 uv2_WalkField;};
  // Low beams and tyre shadows follow the vehicle. In a mirror both use the same
  // world-space footprint and do not depend on camera direction.
  half3 Passing(float2 xz,float4 vehicle){
    float gate=length(vehicle.zw);
    float2 delta=xz-vehicle.xy;
    float2 axis=vehicle.zw/max(gate,.0001);
    float along=dot(delta,axis);
    float across=abs(dot(delta,float2(-axis.y,axis.x)));
    half2 d=abs(float2(across,along));
    half shade=(1-smoothstep(.54,1.14,d.x))*(1-smoothstep(1.22,2.11,d.y));
    half2 offset=d-half2(.739,1.198);
    half tyre=exp2(-dot(offset,offset)*46);
    float reach=max(0,along-1.69);
    float cone=(across-.53)/( .286+.186*reach );
    half head=smoothstep(1.62,2.25,along)*exp2(-cone*cone-.286*reach)*(1-smoothstep(6.9,9.47,reach));
    half2 rear=half2((across-.546)*3.8,(along+1.95)*1.55);
    half tail=exp2(-dot(rear,rear));
    return gate*half3(saturate(.69*shade+.5*tyre),head,tail);
  }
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
    float2 course=i.uv_Asphalt;
    float2 grainUV=course*.2343;
    half3 lamps=tex2D(_WalkField,i.uv2_WalkField).rgb;
    float lateral=i.uv2_WalkField.y*10.5-4.5;
    // Recessed drains set into the asphalt just below the granite kerb.
    float2 grid=float2((frac(course.x*.151+.183)-.5)*6.62252,lateral-.167);
    float2 border=abs(grid)-float2(.251,.126);
    float edgeDist=max(border.x,border.y);
    float lowpass=clamp(fwidth(course.x)+fwidth(lateral),.002,.09);
    half frame=(1-smoothstep(-.006,.003+lowpass,edgeDist))*road;
    half slot=(1-smoothstep(.201,.238+lowpass,abs(grid.x)))*(1-smoothstep(.076,.099+lowpass,abs(grid.y)));
    half stripes=smoothstep(.19,.36,abs(frac(grid.x*24.15)-.5));
    slot*=lerp(stripes,.47,smoothstep(.009,.039,lowpass));
    half3 aggregate=tex2D(_Asphalt,grainUV).rgb;
    half3 cobble=tex2D(_Pavers,course*.418).rgb;
    half3 concreteBed=tex2D(_Concrete,grainUV+float2(.314,.091)).rgb;
    half dust=dot(aggregate,half3(.24,.64,.12));
    float fleck=(grit(floor(xz*44))-.5)*(1-smoothstep(.007,.032,fwidth(xz.x)+fwidth(xz.y)));
    half3 tar=half3(.108,.116,.118)*(1-.075*track+.24*fleck+.041*sin(xz.x*2+sin(xz.y)));
    tar*=clamp(.62+1.74*dust,.61,1.34);
    half wear=saturate(.77+.63*dust+.19*fleck);
    tar=lerp(tar,half3(.74,.487,.102),markings*wear);
    half crossing=smoothstep(.895,.926,across);
    tar*=1-.12*crossing;
    half iron=lerp(.125,.017,slot);
    iron*=1-.67*(1-smoothstep(.003,.009+lowpass,abs(edgeDist+.006)));
    tar=lerp(tar,half3(iron*.93,iron,iron*.99),frame);
    half3 tint=lerp(lerp(half3(.091,.095,.09),half3(.242,.124,.106),step(.76,i.color.g)),tar,road);
    // Hamdeok paving. A brick ribbon delineates the kerb and muted sea-glass
    // blocks continue towards the water. Fade the joints before they shimmer.
    float2 blocks=course*float2(2.55,4.6);
    blocks.x+=.5*frac(floor(blocks.y)*.5)*2;
    float2 cell=abs(frac(blocks)-.5);
    float aa=clamp(length(fwidth(xz))*3,.008,.5);
    float mortar=smoothstep(.48-aa,.5+aa,max(cell.x,cell.y))*(1-smoothstep(.1,.42,aa));
    half3 sea=lerp(half3(.293,.135,.119),half3(.155,.302,.292),smoothstep(.112,.122,i.color.r));
    sea=lerp(sea,half3(.408,.392,.309),1-smoothstep(.009,.018,abs(i.color.r-.125)));
    sea*=1+.106*(grit(floor(blocks))-.5)+.13*fleck;
    sea*=clamp(.69+1.58*dot(cobble,half3(.24,.64,.12)),.67,1.33);
    half kerbStrip=1-smoothstep(.128,.169,course.y);
    half joints=1-smoothstep(.009,.021+min(.08,fwidth(course.x)),abs(frac(course.x*.795)-.5));
    sea=lerp(sea,(half3(.311,.318,.301)+concreteBed*.295)*(.95-.19*joints),kerbStrip);
    sea*=1-.211*(1-smoothstep(.0,.092,abs(course.y-.17)));
    half shelter=smoothstep(.742,1.,i.color.r);
    sea*=1-.27*shelter*shelter;
    tint=lerp(tint,lerp(sea,half3(.36,.383,.352),mortar*.55),step(.94,i.color.g));
    if(i.color.b>.5){
        float h=i.color.r;
        float seaward=1-step(.0,i.color.a-.5);
        h=saturate(h*(1+seaward*3)-seaward*3);
        float phase=course.x;
        float ridge=sin(phase*1.82+.7*sin(phase*1.32))*.137+sin(phase*3.57)*.063;
        float cap=step(.245,i.color.g);
        float wear=grit(floor(float2(phase*27,i.worldPos.y*34)))-.5;
        // The coping has its own top-facing UVs, so the mineral grain crosses its width.
        float2 faceUV=float2(phase,lerp(course.y,lateral,cap));
        concreteBed=tex2D(_Concrete,faceUV*float2(.441,.613)).rgb;
        float panel=abs(frac(phase*.308)-.5);
        float seam=smoothstep(.492,.5,panel)*(1-smoothstep(.006,.063,fwidth(phase)));
        half3 concrete=lerp(half3(.061,.079,.08),half3(.225,.338,.344),smoothstep(.08,.95,h));
        float w=h-.46-ridge;
        concrete=lerp(concrete,half3(.36,.476,.462),smoothstep(-.022,.023,w)*.66);
        concrete=lerp(concrete,half3(.62,.627,.54),1-smoothstep(.012,.04,abs(w)));
        concrete=lerp(concrete,half3(.078,.096,.089),seaward*(1-smoothstep(.0,.44,h)));
        tint=lerp(concrete,half3(.458,.452,.403),cap)*(.77+.23*h-.16*seam+.102*wear*(1-smoothstep(.02,.095,fwidth(phase))));
        half grime=1-smoothstep(.017,.55,h);
        half streak=smoothstep(.159,.39,concreteBed.r+.154*wear);
        tint*=clamp(.798+1.21*dot(concreteBed,half3(.24,.64,.12)),.74,1.24);
        tint*=1-.197*grime*(.61+.63*streak);
        tint*=1-.21*(1-cap)*smoothstep(.76,.97,h);
        half streaks=tex2D(_Concrete,faceUV*float2(.88,.135)+.47).r;
        tint*=1-.084*(1-cap)*smoothstep(.118,.37,streaks)*(1-smoothstep(.31,.8,h));
        float tie=length(float2((frac(phase*.924)-.5)*1.082,h*.691-.405));
        half hole=(1-smoothstep(.007,.016+min(.016,fwidth(phase)),tie))*(1-cap);
        tint*=1-.32*hole*(1-smoothstep(.009,.041,fwidth(phase)));
        if(seaward>.5){
            // The lower face lies behind the local spray line. Keep the wave relief
            // and coping clear above it, with darker coursed masonry below low eye level.
            float rise=course.y;
            float depth=2.31-rise;
            float tide=i.worldPos.y+6.8;
            float row=floor(depth*2.33);
            float2 block=float2(phase*.94+grit(row.xx)*2.1,depth*2.33);
            float seed=grit(floor(block));
            float2 joint=.5-abs(frac(block)-.5);
            float seamWidth=min(joint.x,.42*joint.y);
            float softness=min(.044,fwidth(depth)+fwidth(phase));
            float face=smoothstep(.008,.016+softness,seamWidth);
            float stain=tex2D(_Concrete,float2(phase*.46+seed,depth*.81+seed*.27)).g;
            float leak=tex2D(_Concrete,float2(phase*.76,depth*.055)).g;
            float damp=1-smoothstep(.15,.86,tide+stain*.46);
            half3 pier=lerp(half3(.059,.064,.061),half3(.155,.156,.143),seed);
            pier*=.47+stain*1.72+leak*.47;
            pier*=lerp(.87,.55+.45*face,1-smoothstep(.04,.14,softness));
            pier=lerp(pier,pier*half3(.44,.64,.53),damp);
            pier*=1-.33*smoothstep(.18,.42,leak)*(1-smoothstep(.19,.76,depth));
            tint=lerp(tint,pier,smoothstep(.079,.158,depth));
        }
    }
    float frost=saturate(_SnowAmount*(1-.77*track*road)*1.3)*(1-i.color.b*(1-step(.24,i.color.g))*.86);
    half3 glow=Passing(xz,_TrafficA)+Passing(xz,_TrafficB);
    glow*=1-step(.5,i.color.b);
    half shadow=(1-saturate(glow.x))*lerp(lamps.r,1,i.color.b);
    half3 lit=half3(.066,.039,.017)*lamps.g*(1-.88*i.color.b)+half3(.051,.043,.032)*lamps.b;
    lit*=_Night*shadow*(1+.24*_Wetness)*(.78+.66*concreteBed.g);
    o.Albedo=lerp(tint*(1-.27*_Wetness),half3(.64,.69,.72),frost)*shadow;
    o.Occlusion=shadow;
    o.Smoothness=.14+.16*frame+.31*_Wetness*(1-frost);
    o.Metallic=0;
    half3 headLight=half3(.099,.074,.044)*glow.y+half3(.081,.011,.004)*glow.z;
    o.Emission=lit+_SkyTint.rgb*(.012+_Wetness*.023)*shadow+.095*_Distant*tint+
               headLight*(_Night+.24*_Wetness)*(.61+.24*road+.12*fleck);
    o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}

