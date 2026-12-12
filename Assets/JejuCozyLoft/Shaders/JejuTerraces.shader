Shader "Jeju/Outlying terraces"
{
 Properties{
  [NoScaleOffset] _Stone("Basalt",2D)="white"{}
  [NoScaleOffset] _Wood("Pine",2D)="white"{}
  [NoScaleOffset] _Lime("Lime",2D)="white"{}
  [NoScaleOffset] _LaneDaylight("Occlusion and setbacks",2D)="white"{}
  _SkyTint("Sky",Color)=(.57,.68,.82,1)
  _Night("Night",Range(0,1))=0
  _Wetness("Rain",Range(0,1))=0
  _RainIntensity("Mist",Range(0,1))=0
  _SnowAmount("Snow",Range(0,1))=0
 }
 SubShader{
  Tags {"RenderType"="Opaque"}
  Pass{
   Tags {"LightMode"="ForwardBase"}
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #pragma multi_compile_fog
   #include "LaneDaylight.cginc"
   sampler2D _Stone,_Wood,_Lime;
   half4 _SkyTint;
   half _Night,_Wetness,_RainIntensity,_SnowAmount;
   struct In {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;half4 tint:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Out {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;half4 tint:COLOR;UNITY_FOG_COORDS(3) UNITY_VERTEX_OUTPUT_STEREO};
   Out vert(In v){
    Out o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.p);o.n=UnityObjectToWorldNormal(v.n);
    o.p=mul(unity_ObjectToWorld,v.p).xyz;o.tint=v.tint;o.uv=v.uv;
    UNITY_TRANSFER_FOG(o,o.pos);return o;
   }
   half4 frag(Out i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 n=normalize(i.n),v=normalize(UnityWorldSpaceViewDir(i.p));
    float3 p=i.p;
    float distanceToEye=length(UnityWorldSpaceViewDir(p));
    half kind=floor(i.tint.a*15.9375+.5);
    half3 pigment=i.tint.rgb;
    float2 uv=abs(n.y)>.74?p.xz:(abs(n.x)>abs(n.z)?p.zy:p.xy);
    float2 spot=i.uv;
    half2 mask=LaneSky(p,n);
    half fine=1-smoothstep(.016,.119,length(fwidth(uv)));
    half3 stone=tex2D(_Stone,uv*.727).rgb;
    half3 wood=tex2D(_Wood,uv*.73).rgb;
    half lime=tex2D(_Lime,uv*.631).g;
    float3 spec=0;
    half edge=1-saturate(dot(n,v));
    float3 lit=0;
    float warmth=frac(sin(dot(floor(p.xz*.1),float2(122.5,44.72)))*234.837);
    if(kind==1||kind==4){
        float2 tile=uv*(kind==1?float2(1.74,4.86):float2(3.93,10.13));
        tile.x+=floor(tile.y)*.5;
        half scale=frac(sin(dot(floor(tile),float2(41.18,17.37)))*2431.721);
        float2 q=.5-abs(frac(tile)-.5);
        float gap=(1-smoothstep(.0,.063,min(q.x*2.25,q.y)))*fine;
        float3 texel=kind==1?.53+2.3*stone:.87+.41*lime;
        pigment*=texel*(.816+.31*scale*fine+.13*(1-fine));
        pigment=lerp(pigment,kind==1?pigment*.43:float3(.48,.44,.35),gap*.49);
    }else if(kind==2||kind==7){
        float2 gap=.5-abs(frac(uv*float2(4,3))-.5);
        float seam=kind==2?gap.x:min(gap.x,gap.y);
        pigment*=.856+.38*lime+.23*fine*(1-smoothstep(.012,.038,seam));
        spec=_SkyTint.rgb*(.006+.067*edge*edge)*(.69+.45*_Wetness);
    }else if(kind==3){
        pigment*=clamp(.43+2.93*wood,.63,1.41);
    }else if(kind==5||kind==6){
        float curtain=.53+.29*sin(spot.x*7.33)*cos(spot.y*.91)+fine*.16*sin(spot.x*23.4);
        float sky=smoothstep(-.68,.78,reflect(-v,n).y+.11*sin(p.x*1.45+p.z*2.67));
        spec=lerp(float3(.009,.014,.015),_SkyTint.rgb*(.123+.19*edge*edge),sky)*(1-.46*_Night);
        pigment*=.36+.39*curtain;
        float3 lamp=lerp(float3(1,.48,.206),float3(1,.745,.428),warmth);
        if(kind==6)lit=lamp*(_Night*.69+.013)*(.24+.46*curtain);
    }else if(kind==8){
        lit=half3(1,.563,.294)*_Night*.96;
    }else{
        pigment*=.74+.45*lime+.03*sin(p.y*3.3);
    }
    float up=saturate(n.y);
    pigment*=1-.28*_Wetness;
    pigment=lerp(pigment,float3(.62,.68,.71),_SnowAmount*smoothstep(.27,.95,up)*(.68+.27*lime));
    half3 fill=lerp(half3(.38,.42,.48),half3(.64,.68,.71),.39+.35*n.y+.13*n.z);
    float3 daylight=lerp(fill,half3(.045,.076,.137),_Night);
    daylight+=_LightColor0.rgb*(.061+.57*saturate(dot(n,_WorldSpaceLightPos0.xyz)))*mask.y;
    float3 rgb=pigment*daylight*lerp(.46,1,mask.x)+spec+lit;
    half air=1-exp2(-distanceToEye*(.00131+.0046*_RainIntensity+.003*_SnowAmount));
    rgb=lerp(rgb,lerp(_SkyTint.rgb*half3(.61,.66,.68),half3(.017,.026,.056),_Night),air*.69);
    UNITY_APPLY_FOG(i.fogCoord,rgb);return half4(rgb,1);
   }
   ENDCG
  }
 }
}
