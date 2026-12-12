// Angular positions live on the sky sphere and give both eyes the same radiant.
float3 TideMeteor(float3 view, float phase, float spacing, float seed)
{
    float eventNo=floor(phase/spacing);
    float age=frac(phase/spacing)*spacing;
    float key=eventNo+seed;
    float r=hash21(float2(key,23));
    age-=.1+.63*hash21(float2(key,16));
    float duration=.78+.48*r;
    if(age<=0 || age>=duration)return 0;
    float t=age/duration;
    float spread=(hash21(float2(key,8))-.47)*2.1;
    float altitude=.23+.40*hash21(float2(key,39));
    float3 radiant=normalize(float3(-.30,.58,-1));
    float3 origin=normalize(float3(spread,altitude,-1));
    float3 tangent=normalize(origin*dot(origin,radiant)-radiant+float3(.001,0,0));
    float travel=.24+.20*r;
    float3 head=normalize(origin+travel*t*tangent);
    float3 tail=normalize(origin+travel*max(0,t-.59)*tangent);
    float3 segment=head-tail;
    float along=saturate(dot(view-tail,segment)/max(dot(segment,segment),.0000001));
    float radius=length(view-normalize(tail+along*segment));
    float width=clamp(fwidth(view.y)*.8,.00045,.0028);
    float core=exp(-radius*radius/(width*width))*1.30;
    float spark=exp(-dot(view-head,view-head)/(width*width*2.9));
    float aura=exp(-radius*radius/(width*width*7.))*.20;
    float fade=smoothstep(0,.13,t)*(1-smoothstep(.56,1,t))*smoothstep(.005,.20,along);
    return lerp(float3(.20,.38,.81),float3(.94,.90,.73),along*along)*(core+aura+spark)*fade*along;
}

