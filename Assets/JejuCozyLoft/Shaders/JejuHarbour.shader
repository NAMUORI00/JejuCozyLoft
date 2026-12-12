Shader "Jeju/Harbour craft"
{
 Properties {
  _SkyTint("Horizon",Color)=(.54,.62,.71,1)
  _SnowAmount("Snow",Range(0,1))=0
  _Wetness("Rain",Range(0,1))=0
  _RainIntensity("Rain front",Range(0,1))=0
  _Night("Night",Range(0,1))=0
 }
 SubShader{
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Cull Off
  Pass{
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   half4 _SkyTint;float _Night,_SnowAmount,_Wetness,_RainIntensity;
   float hash21(float2 p){
     p=frac(p*float2(123.34,456.21));p+=dot(p,p+45.32);return frac(p.x*p.y);
   }
   #include "JejuSeaDetail.cginc"
   struct Input{float4 vertex:POSITION;half4 col:COLOR;float2 mooring:TEXCOORD0;float2 type:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Output{float4 pos:SV_POSITION;half4 col:COLOR;float3 world:TEXCOORD0;float2 type:TEXCOORD1;float3 paint:TEXCOORD3; UNITY_FOG_COORDS(2) UNITY_VERTEX_OUTPUT_STEREO};
   Output vert(Input v){
    Output o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.paint=p;
    if(v.type.y>.001){
     // Evaluate the local tangent of the same swell as the sea mesh. The hull never stretches.
     float2 offset=p.xz-v.mooring;float t=_Time.y;
     float2 k=float2(.06,.28),m=float2(.14,.18);
     float2 tilt=(.10*cos(dot(k,v.mooring)-t*.8625)*k-.07*sin(dot(m,v.mooring)-t*.6375)*m)*(1+.26*_Wetness);
     float2 lean=tilt*.71+float2(.004,.011)*sin(t*1.61+v.mooring.x);
     p.xz-=v.type.y*lean*(p.y+6.80);
     p.y+=v.type.y*(SeaSwell(v.mooring,t)+dot(offset,lean));
    }
    o.world=p;o.type=v.type;o.col=v.col;o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
    UNITY_TRANSFER_FOG(o,o.pos);return o;
   }
   half4 frag(Output i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 dx=ddx(i.world),dy=ddy(i.world);
    half3 n=normalize(cross(dy,dx));half3 view=normalize(UnityWorldSpaceViewDir(i.world));
    n*=dot(n,view)<0?-1:1;
    half sun=saturate(dot(n,normalize(_WorldSpaceLightPos0.xyz)));
    half up=saturate(n.y);half shadow=i.col.a;
    half3 base=i.col.rgb*i.col.rgb;
    half limb=1-saturate(dot(view,n));
    half3 fill=lerp(half3(.46,.53,.64),half3(.078,.116,.169),_Night);
    half3 bounce=fill*(.63+.41*up)+_LightColor0.rgb*(.12+.76*sun);
    float y=i.world.y+6.8;
    half water=1-smoothstep(.0,.35,y);
    // Keep the paint and splash wear on the hull as it pitches. Fade the
    // grain out before a pixel covers an entire speck in either eye.
    float2 local=i.paint.xz+float2(.32,.67)*i.paint.y;
    float grain=hash21(floor(local*59))-.5;
    float brush=sin(local.x*24+local.y*8+sin(local.y*42));
    float seam=sin(local.x*47-local.y*29+brush*2.2);
    half salt=(.74*brush+.26*seam);
    float pixel=max(length(dx),length(dy));
    half fade=1-smoothstep(.003,.014,pixel);
    half ridge=(1-smoothstep(.024,.064,pixel))*salt;
    half3 col=lerp(base,half3(.65,.74,.81),up*_SnowAmount*.89)*bounce*shadow;
    col*=(1+.062*grain*fade+.032*ridge)*(1-.17*_Wetness);
    half wear=(1-smoothstep(.05,.32,i.paint.y+6.80+.049*ridge))*i.type.y;
    col*=lerp(half3(1,1,1),half3(.68,.77,.74),wear);
    half glossy=pow(saturate(dot(reflect(-view,n),normalize(_WorldSpaceLightPos0.xyz))),24);
    col+=_LightColor0.rgb*glossy*(.023+.034*_Wetness)*sun;
    col=lerp(col,col*.37+half3(.003,.019,.026),water*(.73+.09*grain*fade));
    col+=_SkyTint.rgb*limb*limb*.027*(1+_Wetness);
    if(i.type.x>.5&&i.type.x<1.5){
        float3 r=reflect(-view,n);
        col=lerp(half3(.002,.013,.017),_SkyTint.rgb*half3(.133,.187,.25),saturate(.26+r.y+.35*limb));
        half blinds=smoothstep(-.24,.51,sin((i.paint.y+6.8)*19.6));
        half light=lerp(.58+.15*blinds,.95,smoothstep(-5.7,-5.4,i.paint.y));
        col+=half3(.137,.064,.019)*_Night*shadow*light;
        col=lerp(col,_SkyTint.rgb*half3(.31,.39,.46),.12+limb*.32);
        col+=_LightColor0.rgb*glossy*.087;
    }
    if(i.type.x>1.5)col+=base*(.15+2.06*_Night);
    UNITY_APPLY_FOG(i.fogCoord,col);return half4(col,1);
   }
   ENDCG
  }
 }
}
