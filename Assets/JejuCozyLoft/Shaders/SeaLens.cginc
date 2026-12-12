#ifndef SEA_LENS_INCLUDED
#define SEA_LENS_INCLUDED

// A normal field measured in world metres. Texels at grazing angles become
// highly anisotropic, so use the full horizontal/vertical footprint rather
// than blurring the two axes equally. No additional mirror camera or depth pass.
sampler2D _SlopeField;
struct WaterLens {
    float2 slope;
    float flux;
    float ridges;
    float depth;
    float surf;
};
WaterLens ReadSeaLens(float2 p,float2 slope,float t,float wind)
{
    WaterLens o;
    float2 dir=float2(.94,.342);
    float2 bank=float2(dot(p,dir),dot(p,float2(-.342,.94)));
    float2 c=bank*.068+float2(.011,-.038)*t;
    float4 longWave=tex2D(_SlopeField,c);
    float2 bend=(longWave.xy-.5)*.047;
    float4 cap=tex2D(_SlopeField,p*float2(.145,.211)+bend+float2(-.018,-.045)*t);
    float2 l=longWave.rg-.5;
    float2 h=cap.rg-.5;
    float2 low=dir*l.x+float2(-.342,.94)*l.y;
    o.slope=(low*.197+h*.121)*(.75+.82*wind);
    o.ridges=saturate(.47+1.77*low.y+.91*h.x+.96*h.y);
    // Shallow basalt is seen through a displaced surface; the sand pattern
    // stays anchored to the bottom even as the approaching wave packets turn.
    float2 bent=p+1.69*slope+.93*o.slope;
    float4 gravel=tex2D(_SlopeField,bent*.0476);
    o.depth=smoothstep(.14,.87,.61*gravel.a+.39*tex2D(_SlopeField,bent*.14).a);
    o.surf=saturate((longWave.b*.49+cap.b*.51-.28)*2.22);
    o.flux=saturate(gravel.b*.53+cap.b*.38+.37*gravel.b*cap.b);
    return o;
}
half3 BrokenLight(half3 sea,WaterLens q,float3 normal,float3 view,float daylight,float cloud,float shallows,float2 lightXZ,float wind)
{
    float2 look=-view.xz*rsqrt(max(.0001,dot(view.xz,view.xz)));
    float2 toLight=lightXZ*rsqrt(max(.0001,dot(lightXZ,lightXZ)));
    float align=saturate(dot(look,toLight));
    float shine=saturate(.45+1.68*dot(normal.xz,look)+1.7*dot(q.slope,look)+.55*(q.ridges-.5));
    float direct=1-cloud*.73;
    float edge=saturate(1-.66*view.y);
    // Alternate bands of blue sky reflection and transmitted green light.
    half3 scatter=lerp(half3(.003,.010,.024),half3(.006,.22,.205),daylight)*(.78+.22*q.depth);
    float teal=saturate(shallows*(.52+.48*q.depth)*(.22+1.93*view.y))*direct;
    float3 shoal=lerp(scatter*float3(.59,.55,.62),scatter*float3(1.15,1.41,1.18),q.depth);
    sea=lerp(sea,shoal,teal*.52);
    sea+=half3(.007,.066,.048)*teal*daylight*q.flux;
    float strokes=shine-.51;
    sea*=1+(.39+.13*wind)*strokes*(.6+.4*edge)+(.18+.09*wind)*(q.ridges-.5);
    float facing=lerp(.28,.93,pow(align,7));
    float glint=smoothstep(.74,.99,shine+.14*(q.surf-.6))*facing;
    float ribbon=pow(align,58)*smoothstep(.20,.93,shine);
    half3 pigment=lerp(half3(.073,.145,.232),half3(.34,.42,.458),daylight);
    sea+=pigment*(.51*glint+.082*ribbon)*direct*edge;
    sea+=half3(.14,.22,.224)*q.surf*smoothstep(.77,.98,q.ridges)*(.2+.8*daylight)*(.12+.76*wind);
    return max(sea,0);
}
#endif
