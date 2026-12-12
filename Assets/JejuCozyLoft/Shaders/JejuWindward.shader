Shader "Jeju/Maritime woodland"{
 Properties {
  _MainTex("Black pine and camellia",2D)="white"{}
  _Seasons("Year",Vector)=(1,0,0,0)
  _CrownGust("Coastal wind",Vector)=(0,0,0,0)
  _SkyTint("Sky",Color)=(.52,.63,.75,1)
  _Wetness("Surface water",Range(0,1))=0
  _SnowAmount("Snow",Range(0,1))=0
  _RainIntensity("Rain",Range(0,1))=0
 }
 SubShader{
  Tags {"Queue"="AlphaTest" "RenderType"="TransparentCutout" "DisableBatching"="True"}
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
   sampler2D _MainTex;
   half4 _Seasons,_SkyTint;
   float4 _CrownGust;
   half _Wetness,_RainIntensity,_SnowAmount;
   struct Tree{float4 vertex:POSITION;float2 uv:TEXCOORD0;float2 axis:TEXCOORD1;float4 tint:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Canopy{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;float2 axis:TEXCOORD2;half4 patch:COLOR;UNITY_FOG_COORDS(3) UNITY_VERTEX_OUTPUT_STEREO};
   Canopy vert(Tree v){
    Canopy o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float time=_Time.y+_CrownGust.y;
    float move=sin(dot(p.xz,float2(.136,.29))-time*1.16);
    float breath=move+.42*sin(dot(p.xz,float2(.63,.62))-time*1.924);
    float weight=v.uv.y*v.uv.y*(.31+.69*v.tint.b);
    p.xz+=float2(.87,-.35)*breath*weight*(.017+.103*saturate(_CrownGust.x));
    o.world=p;o.uv=v.uv;o.patch=v.tint;o.axis=v.axis;o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
    UNITY_TRANSFER_FOG(o,o.pos);return o;
   }
   half4 frag(Canopy i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float dist=length(UnityWorldSpaceViewDir(i.world));
    float2 q=float2(frac(i.uv.x*2),i.uv.y);
    half4 leafSample=tex2Dbias(_MainTex,float4(i.uv,0,-.33));
    float pine=1-step(.5,i.uv.x);
    float bough=smoothstep(.012,.17,leafSample.g-leafSample.r*.66);
    float sparse=1-smoothstep(.3,.649,i.patch.b);
    half alpha=lerp(.43,.361,smoothstep(58,112,dist))+.04*sparse;
    clip(leafSample.a-alpha);
    float day=smoothstep(.038,.61,max(dot(_SkyTint.rgb,half3(.22,.67,.11)),dot(_LightColor0.rgb,half3(.21,.71,.08))*.67));
    float patch=i.patch.g;
    float mass=saturate(.36*i.patch.r+.29*i.patch.g+.35*i.patch.a);
    float h=smoothstep(.15,.96,q.y);
    float tuft=clamp(dot(leafSample.rgb,half3(.25,.67,.08))*3.2,.053,1);
    float sun=saturate(.52+dot(_WorldSpaceLightPos0.xz,i.axis)*(q.x-.5)*.91+.33*(_WorldSpaceLightPos0.y-.42));
    float ribs=.094*sin(dot(i.world,float3(.71,2.64,.25)))+.045*sin(i.world.x*3.1-i.world.z*.61);
    float scatter=saturate(tuft*.91+.135*h+.096*sun+ribs);
    half3 cold=lerp(half3(.014,.040,.027),half3(.039,.063,.026),mass);
    half3 warm=lerp(half3(.071,.15,.081),half3(.218,.279,.086),mass);
    cold=lerp(cold,half3(.010,.038,.035),pine*.45);
    warm=lerp(warm,half3(.056,.126,.076),pine*.73);
    warm=lerp(warm,half3(.091,.132,.046),.63*sparse);
    float edges=(1-pine)*smoothstep(.25,.83,i.patch.a)*h;
    warm=lerp(warm,lerp(half3(.55,.304,.109),half3(.32,.086,.032),i.patch.r),edges*_Seasons.z*.77);
    warm=lerp(warm,half3(.276,.33,.109),edges*_Seasons.x*.62);
    warm=lerp(warm,half3(.067,.091,.071),_Seasons.w*.51);
    half3 col=lerp(cold,warm,scatter);
    float dark=.61+.25*patch+.16*i.patch.b;
    col*=lerp(.44,1.12,h)*dark*lerp(.84,1.26,sun)*(.88+tuft*.27);
    col=lerp(half3(.058,.044,.03)*(.35+.36*h),col,clamp(.67*bough+.23+.76*tuft,.17,1));
    col*=1-.23*_Wetness;
    float frost=smoothstep(.41,.87,h*.51+scatter*.59+.24*ribs);
    col=lerp(col,half3(.594,.65,.68)*(.52+.46*scatter),saturate(frost*1.41*_SnowAmount));
    col*=lerp(half3(.054,.091,.147),half3(.96,1.03,.99),day);
    float haze=1-exp2(-dist*(.0027+.0064*_RainIntensity+.004*_SnowAmount));
    col=lerp(col,lerp(half3(.015,.03,.062),_SkyTint.rgb*half3(.51,.62,.69),day),haze*.76);
    UNITY_APPLY_FOG(i.fogCoord,col);
    return half4(col,1);
   }
   ENDCG
  }
 }
}
