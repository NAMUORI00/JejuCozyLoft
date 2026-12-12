#ifndef JEJU_CHANNEL_INCLUDED
#define JEJU_CHANNEL_INCLUDED
// The coastal stations and viewing area are on the positive-Z side.
// Project through the water, in world metres, for each eye independently.
sampler2D _Relief;
float4 _Passage;
struct ChannelRay{
    float2 p;
    float2 look;
    float2 across;
    float elevation;
    float broken;
    float foot;
    float2 ripple;
};
ChannelRay ChannelMirror(float3 world,float3 view,float3 n,float grain,float swell,float foot){
    ChannelRay r;
    r.p=world.xz;
    float inv=rsqrt(max(.002,dot(view.xz,view.xz)));
    float2 ray=-view.xz*inv;
    r.across=float2(-ray.y,ray.x);
    r.ripple=n.xz*float2(.74,.46)+float2(grain-.5,swell-.5)*float2(.195,.065);
    r.look=ray+r.across*dot(r.ripple,r.across)*.58;
    r.elevation=max(.006,view.y*inv+.91*dot(n.xz,ray)+.071*(grain-.5));
    r.broken=smoothstep(-.11,.33,.141+n.z*.83+(grain-.5)*.729);
    r.foot=foot;return r;
}
float2 ReflectedBank(ChannelRay r,float span,float mip){
    float2 sampleXZ=r.p+r.look*span+r.ripple*1.68;
    float2 uv=(sampleXZ+float2(176,193))/float2(352,176);
    half2 data=tex2Dlod(_Relief,float4(uv,0,mip)).rg;
    float top=data.r*31.875;
    float y=span*r.elevation;
    float margin=.23+.028*span;
    float hit=smoothstep(.11,.9,top)*smoothstep(-margin,margin,top-y);
    return hit*float2(1,data.g);
}
float3 ChannelLand(float3 sea,ChannelRay r,float sun,float weather){
    // Distant taps see only the broad silhouette of a hill. A near edge
    // resolves individual basalt ledges and prevents an unbroken flat sky band.
    float2 hit=ReflectedBank(r,1.85,.39);
    hit=max(hit,ReflectedBank(r,6.3,.78));
    hit=max(hit,ReflectedBank(r,15.1,1.36));
    hit=max(hit,ReflectedBank(r,30.8,2.15));
    hit=max(hit,ReflectedBank(r,57.5,2.93)*.74);
    float facing=1-smoothstep(.56,1.67,r.elevation);
    float3 reflected=lerp(float3(.036,.065,.074),float3(.038,.095,.076),hit.y);
    float3 shade=reflected*(.184+.89*sun);
    float opacity=hit.x*facing*(.38+.31*r.broken)*(1-.46*weather);
    return lerp(sea,shade,opacity);
}
// A contact line, broken vertical reflection, and the outwash around a fixed pier.
float3 ChannelPost(float3 sea,ChannelRay r,float2 anchor,float radius,float h,float day,float dusk,float wind,float lamp,float time){
    float2 delta=anchor-r.p;
    float across=dot(delta,r.across);float distance=length(delta);
    float reach=dot(delta,r.look);
    float height=max(0,reach)*r.elevation;
    float2 bend=r.ripple*(2.27+.078*max(0,reach));
    float stripe=abs(across+bend.x);
    float size=radius*(1-.39*saturate(height/h))+.19+.024*max(0,reach);
    float reflected=(1-smoothstep(.37*size,size+.32,stripe))*smoothstep(-.05,.89,reach);
    reflected*=(1-smoothstep(.69*h,h,height))*(1-smoothstep(17,58,reach));
    float3 shade=lerp(float3(.044,.052,.046),float3(.289,.282,.245),smoothstep(2.61,3.61,height));
    float stripeRed=smoothstep(.55,.65,height/h)*(1-smoothstep(.79,.85,height/h));
    shade=lerp(shade,float3(.20,.028,.019),lamp*stripeRed);
    sea=lerp(sea,shade*(.076+.895*day),reflected*(.19+.42*r.broken));
    float edge=max(0,distance-radius+dot(r.ripple,float2(.73,.57)));
    float ripple=.5+.5*sin(3.43*edge-1.2*time+r.broken*2.3);
    float contact=exp2(-edge*1.07);
    sea*=1-.39*contact;
    float wash=contact*(.16+.84*r.broken)*(.05+.14*ripple+.08*wind);
    sea+=float3(.704,.862,.89)*wash*(.097+day);
    return sea;
}
float3 ChannelTenders(float3 sea,ChannelRay r,float2 centre,float2 axis,float day,float dusk){
    float2 d=centre-r.p;
    float ahead=dot(d,r.look);
    float sight=dot(d,r.across)+r.ripple.x*(1.1+.28*abs(ahead));
    float span=.62+abs(dot(axis,r.across))*1.217;
    float high=max(0,ahead)*r.elevation;
    float beamWidth=lerp(span,.51*span,smoothstep(.52,.85,high));
    float inside=(1-smoothstep(.52*beamWidth,beamWidth+.18,abs(sight)))*smoothstep(-.25,.28,ahead);
    inside*=1-smoothstep(1.41,2.19,high);
    float3 hull=lerp(float3(.081,.165,.16),float3(.406,.436,.363),smoothstep(.11,.31,high));
    hull=lerp(hull,float3(.022,.044,.052),smoothstep(.37,.56,high));
    hull=lerp(hull,float3(.362,.392,.36),smoothstep(.58,.89,high)*(1-smoothstep(.86,1.03,high)));
    hull*=.092+.837*day;
    hull+=float3(.066,.044,.022)*dusk*smoothstep(.83,1.53,high);
    return lerp(sea,hull,inside*(.24+.43*r.broken)*(1-smoothstep(2.45,5.96,ahead)));
}
float3 ChannelWake(float3 sea,ChannelRay r,float day,float wave,float t,float3 foam){
    float2 axis=normalize(float2(1,_Passage.z))*sign(_Passage.w);
    float2 offset=r.p-_Passage.xy;
    float along=dot(offset,axis);
    float side=abs(dot(offset,float2(-axis.y,axis.x)));
    float beam=lerp(2.29,.062,smoothstep(6.4,15.3,along));
    float width=side-beam;
    float hull=length(max(float2(width,abs(along)-14.92),0));
    float prop=max(-along-13,0);
    float bow=max(15.21-along,0);
    float drift=(wave-.5)*1.14+r.ripple.x*4.42;
    float stroke=side-.247*bow+drift;
    float slope=side-.185*prop-2.17-drift;
    float trail=1-smoothstep(9,63,prop);
    float crests=.47+.53*sin(3.51*stroke+.84*bow-t*2.06+wave*5.31);
    float bowcrest=exp2(-abs(stroke)*1.45)*smoothstep(-.21,2.4,bow)*(1-smoothstep(17,69,bow));
    float wash=exp2(-abs(slope)*1.39)*smoothstep(0,3.63,prop)*trail;
    float wakes=exp2(-side*side/(2.6+.66*prop))*smoothstep(-16,-12,-along)*trail;
    float coast=saturate(.51*bowcrest*(.58+.78*crests)+.34*wash+.34*wakes+.64*exp2(-hull*1.91));
    float power=abs(_Passage.w);
    float ahead=dot(-offset,r.look);
    float across=dot(-offset,r.across)+r.ripple.x*7;
    float widthSeen=2.15+abs(dot(r.across,axis))*12.5;
    float high=max(0,ahead)*r.elevation;
    float reflection=(1-smoothstep(widthSeen*.76,widthSeen+1,abs(across)))*smoothstep(.48,2.54,ahead);
    reflection*=1-smoothstep(3.6,5.78,high);
    float3 painted=lerp(float3(.017,.043,.059),float3(.37,.383,.336),smoothstep(1.1,2,high));
    painted=lerp(painted,float3(.096,.079,.062),step(_Passage.w,0)*.84);
    sea=lerp(sea,painted*day,reflection*power*(.19+.39*r.broken)*(1-smoothstep(9,42,ahead)));
    sea*=1-.59*exp2(-hull*.873)*power;
    return lerp(sea,foam,coast*power*(.26+.74*r.broken));
}
#endif
