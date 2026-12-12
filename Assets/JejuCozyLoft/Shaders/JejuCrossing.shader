Shader "Jeju/Channel crossing"
{
 Properties{
   _Passage("Position, gradient, presence",Vector)=(0,0,0,0)
   _SkyTint("Sky",Color)=(.64,.74,.81,1)
   _Wetness("Storm",Range(0,1))=0
   _RainIntensity("Rain",Range(0,1))=0
   _SnowAmount("Snow",Range(0,1))=0
 }
 SubShader{
  Tags {"RenderType"="Opaque" "Queue"="Geometry"}
  Cull Off
  Pass{
   Tags {"LightMode"="ForwardBase"}
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   half4 _SkyTint;float4 _Passage;half _Wetness,_RainIntensity,_SnowAmount;
   struct A{float4 vertex:POSITION;float3 normal:NORMAL;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;float3 p:TEXCOORD0;half3 n:TEXCOORD1;half4 col:COLOR;float3 eye:TEXCOORD2;UNITY_FOG_COORDS(3) UNITY_VERTEX_OUTPUT_STEREO};
   V vert(A v){
    V o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);o.n=UnityObjectToWorldNormal(v.normal);
    o.eye=WorldSpaceViewDir(v.vertex);o.p=v.vertex.xyz;
    o.col=v.color;
    UNITY_TRANSFER_FOG(o,o.pos);return o;
   }
   fixed4 frag(V i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float arrival=abs(_Passage.w);
    if(arrival<.999){
      // At the edge of the channel the vessel emerges through marine haze at full scale.
      float2 index=floor(i.pos.xy);
      clip(arrival-frac(52.982*frac(dot(index,float2(.06711,.00584))))-.0008);
    }
    half3 c=i.col.rgb*i.col.rgb;
    float3 p=i.p;half3 view=normalize(i.eye);half3 n=normalize(i.n);
    n*=dot(n,view)<0?-1:1;
    half tag=i.col.a*255;
    float weather=saturate(_Wetness*.65+_RainIntensity*.34);
    half shade=saturate(n.y*.46+.46);
    half sun=saturate(dot(n,_WorldSpaceLightPos0.xyz));
    float band=fwidth(p.x);
    if(abs(tag-20)<7){
      float edge=1-smoothstep(.069,.156,p.y);
      c=lerp(c,half3(.174,.046,.029),edge*.85);
      float stripe=1-smoothstep(.039,.067+min(.12,fwidth(p.y)),abs(p.y-.936));
      c=lerp(c,half3(.543,.418,.29),stripe*.81);
      c*=.54+.46*smoothstep(.012,.55,p.y);
    }
    if(abs(tag-60)<7){
      float mullion=smoothstep(.39,.489,abs(frac(p.x*1.04)-.5))*(1-smoothstep(.1,.62,band));
      float3 r=reflect(-view,n);
      c=lerp(half3(.009,.026,.038),_SkyTint.rgb*.205,saturate(.24+r.y*.65+abs(n.x)*.27));
      c=lerp(c,half3(.614,.605,.555),mullion);
    }
    if(abs(tag-80)<7){
      float ribs=sin(p.x*32)*(1-smoothstep(.04,.18,band));
      c*=(.89+.119*ribs)*(.83+.17*smoothstep(1.27,1.83,p.y));
    }
    c=lerp(c,half3(.68,.69,.71),saturate(n.y)*_SnowAmount);
    half3 lit=c*(lerp(half3(.245,.29,.366),half3(.65,.715,.754),shade)+_LightColor0.rgb*(.56*sun+.071));
    lit*=1-.15*weather;
    half fog=clamp(.062+.205*(1-arrival)+.25*weather,.04,.48);
    half3 result=lerp(lit,_SkyTint.rgb*.57,fog);
    UNITY_APPLY_FOG(i.fogCoord,result);
    return half4(result,1);
   }
   ENDCG
  }
 }
 FallBack "Diffuse"
}
