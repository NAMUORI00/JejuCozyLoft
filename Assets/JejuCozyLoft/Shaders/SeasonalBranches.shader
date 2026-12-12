Shader "Jeju/Seasonal Branches"
{
 Properties {
  _MainTex("Leaf and twig",2D)="white"{}
  _Seasons("Spring summer autumn winter", Vector)=(0,1,0,0)
  _Canopy("Wind, night, frost, rainfall", Vector)=(0,0,0,0)
  _Distant("Offshore",Float)=0
 }
 SubShader{
  Tags {"RenderType"="Opaque" "DisableBatching"="True"}
  Pass{
   Tags{"LightMode"="ForwardBase"}
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   sampler2D _MainTex;
   float4 _Seasons,_Canopy;
   float _Distant;
   struct In {float2 tex:TEXCOORD0;float4 vertex:POSITION; float3 normal:NORMAL;float3 pivot:TEXCOORD2;float4 tint:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Out {float3 botanical:TEXCOORD3;float4 pos:SV_POSITION;half3 rgb:TEXCOORD0;float3 world:TEXCOORD1;UNITY_FOG_COORDS(2) UNITY_VERTEX_OUTPUT_STEREO};
   Out vert(In v)
   {
    Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(Out,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.botanical=float3(v.tex,step(.01,v.tint.a)*(1-_Distant)*step(-.1,v.tex.x));
    float ridge=step(1.9,v.tex.x);
    o.botanical.x-=2*ridge;
    o.botanical.z+=ridge;
    float3 col=v.tint.rgb;
    float3 n=UnityObjectToWorldNormal(v.normal);
    float sun=.25+.68*saturate(dot(n,_WorldSpaceLightPos0.xyz)*.56+.44);
    if(v.tint.a>.01){
     float delay=(v.tint.g-.5)*.19;
     float loss=smoothstep(.04,.98,_Seasons.w+delay);
     float size=1-smoothstep(v.tint.a*.86,v.tint.a*.86+.14,loss);
     float3 offset=(v.vertex.xyz-v.pivot)*size;
     v.vertex.xyz=v.pivot+offset;
     v.vertex.xz+=float2(1,.6)*sin(v.pivot.x*3+v.pivot.z+_Time.y*1.8)*.047*_Canopy.x*size;
     float cherry=1-step(.32,v.tint.r),gold=step(.32,v.tint.r)*(1-step(.65,v.tint.r));
     float3 green=lerp(float3(.054,.134,.045),float3(.165,.29,.067),v.tint.g);
     float3 spring=lerp(float3(.215,.343,.087),float3(.79,.442,.46),cherry*smoothstep(.09,.55,v.tint.b));
     float3 fall=lerp(float3(.535,.102,.033),float3(.704,.391,.045),saturate(gold+v.tint.g*.45));
     col=lerp(green,spring,smoothstep(.1,.98,_Seasons.x+delay));
     col=lerp(col,fall,smoothstep(.1,.96,_Seasons.z-delay));
     col*=.58+.49*v.tint.b;
     col=lerp(col,float3(.68,.73,.74),_Canopy.z*saturate(n.y+.12));
    } else col=lerp(col,float3(.41,.42,.44),saturate(n.y)*_Canopy.z*.54);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    float3 street=col*float3(.29,.185,.119)*_Distant*_Canopy.y;
    col*=lerp(float3(.60,.64,.69),float3(.11,.164,.23),_Canopy.y)+_LightColor0.rgb*sun*.72;
    col+=street;
    col=lerp(col,col*float3(.48,.548,.526)*(.77+.34*v.tint.g)+float3(.006,.011,.012),ridge);
    col*=1-.24*_Canopy.w;
    o.rgb=lerp(col,lerp(half3(.39,.50,.61),half3(.032,.052,.084),_Canopy.y),.24*_Distant);
    o.pos=UnityObjectToClipPos(v.vertex);
    UNITY_TRANSFER_FOG(o,o.pos);return o;
   }
   half4 frag(Out i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half3 c=i.rgb;
    if(i.botanical.z>.5){
     float hillside=step(1.5,i.botanical.z);
     half4 leaves=tex2Dbias(_MainTex,float4(i.botanical.xy,0,lerp(-.62,-.32,hillside)));
     clip(leaves.a-(.215+.052*hillside));
     half shade=saturate(dot(leaves.rgb,half3(.22,.64,.14))*3.14);
     c*=.45+.86*shade;
     c=lerp(c,c*half3(.36,.27,.18),saturate((leaves.r-leaves.g)*17));
    }
    float3 p=i.world;
    if(i.botanical.z>1.5)c=lerp(c,lerp(half3(.194,.265,.326),half3(.014,.024,.041),_Canopy.y),.135);
    float fine=sin(p.x*38+p.z*21)*sin(p.y*41+p.z*16);
    c*=1+.087*fine*(1-smoothstep(6,21,length(UnityWorldSpaceViewDir(p))));
    UNITY_APPLY_FOG(i.fogCoord,c);return half4(c,1);
   }
   ENDCG
  }
 }
}
