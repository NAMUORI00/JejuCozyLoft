#ifndef COAST_LIGHT_IN_SWELLS
#define COAST_LIGHT_IN_SWELLS

// Local sea sparkle, driven by the existing wave spectrum. The glow lives
// on a moving crest; it never tracks a screen position or the player's head.
float3 GlimmerSeed(float2 p)
{
    float3 n=frac(p.xyx*float3(.1021,.11369,.13787));
    n+=dot(n,n.yzx+17.17);
    return frac((n.xxy+n.yzz)*n.zyx);
}
float GlowWake(float2 st,float clock,float pixel)
{
    float3 seed=GlimmerSeed(floor(st));
    float2 uv=frac(st)-.5-(seed.xy-.5)*.668;
    float r2=dot(uv,uv);
    float flash=.5+.5*sin(seed.z*21.2832+clock*7);
    float f=.018+.036*seed.x*seed.x;
    float radius=f+min(.12,pixel*.22);
    float blip=exp2(-r2/(radius*radius))*f/radius+.115*exp2(-r2*65);
    return blip*(.111+.889*flash*flash)*(1-smoothstep(.085,.38,pixel));
}
half3 AgitatedLight(float2 p,float2 slope,float grain,float ripple,float foam,
                   float edge,float air,float night,float wet,float wind,float rain,float snow,float px,float clock)
{
    float reach=(1-smoothstep(.049,.158,px))*saturate(air*2.35)*night;
    UNITY_BRANCH if(reach<.003)return 0;
    float2 bearing=float2(.812,.584);
    float2 bank=float2(dot(p,bearing),dot(p,float2(-bearing.y,bearing.x)));
    float2 flow=bank+float2(.24*sin(clock*2+bank.y*.394),.3*cos(clock*3+bank.x*.56));
    float body=sin(flow.y*1.722+1.53*sin(flow.x*.64+clock*2)-clock*5);
    float water=smoothstep(.014,.83,grain+.22*ripple-.14);
    float shine=smoothstep(.48,.97,grain+.272*body+.36*slope.x+.24*slope.y);
    float brine=smoothstep(.041,.76,foam+.27*edge*water+shine*.43);
    float collar=lerp(.07,.75,edge)*(.095+.905*shine);
    float knots=smoothstep(.09,.86,body+.37*slope.y)*smoothstep(.23,.83,water+body*.13);
    float current=lerp(.19,.91,edge)*(.061+.74*knots)*(.36+.64*water);
    float wrack=sin(bank.x*1.55+clock*2+.81*body)+.6*cos(2.77*bank.y+.46*bank.x+clock*3);
    float ribbon=smoothstep(.36,.91,body+.32*wrack);
    float scatter=.021+.73*ribbon+.24*smoothstep(-.29,.99,wrack)+.45*brine;
    float2 q=flow+clamp(slope*.052,-.038,.038)+.108*float2(body,wrack);
    float sparks=GlowWake(q*3.27,clock,px*3.27);
    sparks+=.61*GlowWake((p+.17*q)*5.47,clock,px*5.49);
    float openWater=(.82+.25*wet+.18*wind)*(1-.53*rain);
    half3 pearls=lerp(half3(.019,.43,.36),half3(.108,.271,.49),smoothstep(-.31,.78,sin(.76*bank.x+clock)));
    half3 wash=lerp(half3(.003,.087,.074),half3(.001,.039,.099),smoothstep(-1,1,body+water-.68));
    float color=.37*collar+.42*brine+.47*current+.24*ribbon*(.7+.3*wrack)*shine;
    half3 glow=wash*(color+.144*wind*brine);
    glow+=pearls*sparks*scatter*(.122+.63*edge+.55*brine+.31*knots);
    return glow*reach*openWater*lerp(half3(1,1,1),half3(.72,.87,1.25),snow);
}

// A view through the top metre of water. Project both eyes onto each
// fish's depth with Snell's law, then bend the body and tail in local space.
// The seven offsets, elliptical paths and clock match the swaying reef.
half3 BackOfShoal(half3 water,float2 world,float3 eye,float2 slope,float grain,
                  float2 home,float2 heading,float wet,float night,float wind,float px,float a)
{
    float2 span=world-home;
    float visible=smoothstep(.195,.54,eye.y)*(1-smoothstep(.028,.082,px));
    UNITY_BRANCH if (visible<.002 || dot(span,span)>18.5)return water;
    float2 local=-.75*eye.xz;
    float2 ray=local*rsqrt(max(.23,1-dot(local,local)))-clamp(slope*(.058+.069*wet),-.042,.042);
    float along=dot(home,float2(.18,.09));
    float across=dot(home,float2(-.11,.16));
    float push=sin(2*a-along)+.26*sin(3*a+.7*across);
    float eddy=sin(a+.64*across)+.31*cos(4*a+.5*along);
    span-=.29*(.68+.52*wind)*(float2(.75,-.40)*push+float2(.19,.36)*eddy);
    float2 side=float2(-heading.y,heading.x);
    float2 q=float2(dot(span,heading),dot(span,side));
    float2 r=float2(dot(ray,heading),dot(ray,side));
    float shift=2*a+dot(home,float2(.24,.41));
    half3 result=water;
    const float3 centre[7]={
        float3(.986,.124,.185),float3(.554,-.236,-.357),float3(.491,.22,.689),
        float3(-.225,.22,-.664),float3(-.193,-.198,.003),float3(-1.07,.22,-.141),
        float3(-.663,-.002,.355)};
    [loop] for(int j=0;j<7;j++){
        float3 pos=centre[j]*1.18;
        float seed=fmod(j*2.39996+1.302,6.2831853);
        float2 slip=float2(.058*sin(3*a+seed),.058*cos(4*a+seed));
        float turn=shift+(pos.x+slip.x)/(.73*1.38);
        float2 radius=float2(1.38,.82)+float2(.66,.73)*(pos.z+slip.y);
        float2 t=float2(sin(turn),cos(turn));
        float2 tangent=normalize(radius*t.yx*float2(1,-1));
        float depth=.961-pos.y-.042*sin(4*a+seed*.83)-.12*sin(2*turn);
        float2 d=q+depth*r-radius*t;
        UNITY_BRANCH if(dot(d,d)>.25)continue;
        float2 uv=float2(dot(tangent,d),dot(float2(-tangent.y,tangent.x),d));
        float size=1.32*(.893+.14*sin(seed*1.78));
        uv/=size;
        float tail=saturate((.061-uv.x)*3.63);
        uv.y-=(.037+.013*wind)*tail*tail*sin((94+floor(seed)*2)*a+seed*3.3+uv.x*12);
        float spine=abs(uv.y);
        float s=clamp((uv.x+.154)/.316,0,1);
        float w=.053*sqrt(saturate(sin(3.14159265*s)))*(.55+.52*s);
        float aa=min(.034,px*.85+.005);
        float scale=1-smoothstep(w-aa,w+aa,spine);
        scale*=1-smoothstep(.140,.155+aa,abs(uv.x-.009));
        float fork=1-smoothstep(.008,.02+aa,abs(spine+.51*(uv.x+.132)));
        fork*=smoothstep(.105,.146,-uv.x)*(1-smoothstep(.20,.241,-uv.x));
        float glow=exp2(-dot(uv*float2(4,9),uv*float2(4,9))*1.73);
        float blink=smoothstep(.25,.9,sin(seed+a*4));
        half3 tint=(j==1||j==5)?half3(.042,.395,.373):(j==2||j==3)?half3(.391,.15,.292):half3(.117,.267,.48);
        float medial=1-smoothstep(.003,.023+aa,spine);
        float pigment=.32+.48*medial+.17*sin(uv.x*64+seed);
        half3 back=tint*pigment*(.4+.6*night)+half3(.113,.082,.04)*fork;
        half3 shade=lerp(result*half3(.34,.49,.57),back,.21+.62*night);
        float alpha=visible*(1-.73*wet)*(.565+.46*grain);
        result=lerp(result,shade,alpha*max(scale,fork*.85));
        result+=tint*glow*night*alpha*(.028+.123*blink);
    }
    return result;
}
#endif
