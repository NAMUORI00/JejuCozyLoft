Shader "Harbour/Coast route"
{
 Properties {
  _SkyTint("Horizon",Color)=(.56,.71,.78,1)
  _Night("Night",Range(0,1))=0
  _Wetness("Rain",Range(0,1))=0
  _SnowAmount("Snow",Range(0,1))=0
  _RainIntensity("Front",Range(0,1))=0
  _Motion("Roll, brakes, signal, phase",Vector)=(0,1,0,0)
 }
 SubShader {
  Tags {"RenderType"="Opaque" "DisableBatching"="True"}
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Standard fullforwardshadows vertex:ride addshadow
  #include "UnityCG.cginc"
  half4 _SkyTint;
  float4 _Motion;
  half _Wetness,_Night,_SnowAmount,_RainIntensity;
  struct Input { half4 color:COLOR;float3 worldPos;float3 worldNormal;float3 local; };
  void ride(inout appdata_full v,out Input o){
   UNITY_INITIALIZE_OUTPUT(Input,o);
   float2 motion=v.texcoord1.xy;
   if(abs(motion.x)>.1) {
    float s,c;sincos(_Motion.x,s,c);
    float2x2 rot=float2x2(c,-s,s,c);
    float2 centre=float2(.476,motion.x);
    v.vertex.yz=centre+mul(rot,v.vertex.yz-centre);
    v.normal.yz=mul(rot,v.normal.yz);
   }
   if(abs(motion.y)>.1) {
    float stroke=smoothstep(.19,.94,.50-.50*cos(_Time.y*4.24));
    float s,c;sincos(-motion.y*stroke*smoothstep(.15,.48,_RainIntensity)*1.043,s,c);
    float2 pivot=float2(motion.y*.587,1.117);
    float2x2 rot=float2x2(c,-s,s,c);
    v.vertex.xy=pivot+mul(rot,v.vertex.xy-pivot);v.normal.xy=mul(rot,v.normal.xy);
   }
   o.local=v.vertex.xyz;
  }
  inline half code(half tag,half k){return 1-step(.4,abs(tag-k));}
  void surf(Input i,inout SurfaceOutputStandard o){
    half tag=floor(i.color.a*255+.5);
    float3 p=i.local;
    half3 n=normalize(i.worldNormal),v=normalize(UnityWorldSpaceViewDir(i.worldPos));
    half3 r=reflect(-v,n);
    half rim=pow(1-saturate(dot(v,n)),3);
    half panel=code(tag,0)+code(tag,1);
    half tyre=code(tag,2),window=code(tag,3),chrome=code(tag,4);
    half road=code(tag,5),tail=code(tag,6),ind=code(tag,7),led=code(tag,8);
    half3 base=i.color.rgb*i.color.rgb;
    half y=saturate((p.y-.08)*1.16);
    half strip=1-smoothstep(.002,.008,abs(p.y-.985));
    half dusk=saturate(_Night);
    half wet=saturate(_Wetness);
    float horizon=.067+.017*sin(r.z*21.7+r.x*27.21)+.024*sin(r.x*6.8-r.z*14.7);
    half3 sky=_SkyTint.rgb*(.102+.24*smoothstep(0,.72,r.y));
    half3 shades=lerp(half3(.008,.013,.016),half3(.038,.049,.036),.50+.50*sin(r.x*22+r.z*5.4))*(1-.82*dusk);
    half3 reflected=lerp(shades,sky,smoothstep(horizon-.022,horizon+.027,r.y));
    half3 glow=reflected*(.11+.42*rim+wet*.06)*panel*(.32+.68*y);
    base*=1-panel*strip*.13;
    if(window>.5) {
        // Seat backs, rails and light coves sit behind the glass. Use each
        // eye's view vector for a small amount of parallax through the tint.
        float3 eye=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz;
        float3 d=normalize(p-eye);
        float3 q=p+d*min(1.22,.56/max(.25,abs(dot(v,n))));
        half side=step(abs(p.z),4.47);
        float2 t=lerp(float2(q.x+.10,q.y),float2(q.z+.20,q.y),side);
        float b=abs(frac(t.x/.855)-.5);
        half mask=1-smoothstep(.26,.32,b);
        half seat=mask*(1-smoothstep(1.715,1.815,t.y+b*b*.87));
        half rail=(1-smoothstep(.006,.021,abs(frac((t.x+.17)/2.01)-.5)))*side;
        half curtain=smoothstep(2.29,2.48,t.y);
        half ceiling=(1-smoothstep(.014,.055,abs(t.y-2.355)))*side;
        half handle=side*(1-smoothstep(.017,.026,abs(length(float2((b-.19)*.94,t.y-2.191))-.063)));
        half occ=saturate(.82*seat+.42*rail+.76*curtain+.38*handle);
        half rearSky=(1-smoothstep(.065,.122,abs(t.y-1.994)))*.49 + .50*smoothstep(1.39,1.97,t.y);
        half3 fill=lerp(half3(.032,.052,.065)*(.69+.72*rearSky),half3(.065,.044,.026),dusk);
        base=fill*(1-occ)*.61;
        glow=reflected*(.295+.38*rim+.08*wet)*(.84+.16*(1-occ))+
          fill*(1-occ)*(.67+.39*dusk)+half3(.205,.137,.079)*ceiling*dusk+
          half3(.106,.076,.031)*(.64*rail+.41*handle)*(.57+.43*dusk);
    }
    half pulse=1-smoothstep(.36,.46,frac(_Motion.w));
    half turn=saturate(sign(p.x)*_Motion.z);
    half beam=.045+.73*smoothstep(.13,.97,dusk)+wet*.162;
    glow+=chrome*reflected*(.41+rim*.44);
    glow+=road*half3(1,.89,.707)*beam;
    glow+=tail*half3(.99,.049,.013)*(.064+.28*dusk+.35*_Motion.y);
    glow+=ind*half3(.95,.282,.012)*(.043+.172*dusk+.565*turn*pulse);
    if(led>.5) {
       float2 pixels=float2(lerp(p.z,p.x,step(4.21,abs(p.z))),p.y)*86;
       float2 grid=frac(pixels)-.5;
       float pitch=max(length(ddx(pixels)),length(ddy(pixels)));
       half lens=lerp(1-smoothstep(.29,.48,length(grid)),.716,smoothstep(.12,.92,pitch));
       glow+=base*(.47+lens*1.26);
    }
    half ice=saturate(n.y)*_SnowAmount*.45*smoothstep(2.66,2.86,p.y);
    o.Albedo=lerp(base*(.68+.32*y),half3(.724,.777,.824),ice);
    o.Metallic=.032+.18*panel+.08*window+.66*chrome;
    o.Smoothness=lerp(clamp(.318+.233*panel+.342*chrome+.441*window+.23*(road+tail+ind)+.119*wet-.133*tyre,.16,.83),.23,ice);
    o.Occlusion=.52+.48*y;
    o.Emission=glow+panel*base*_SkyTint.rgb*.074;
    o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
