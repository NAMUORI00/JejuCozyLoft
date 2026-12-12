Shader "Jeju/Basalt headland" {
 Properties {
  _Forest("Laurel canopy",2D)="white"{}
  _Basalt("Lava grain",2D)="white"{}
  _Cliff("Jointed rock",Range(0,1))=0
  _SkyTint("Air light",Color)=(.52,.65,.72,1)
  _Wetness("Rain",Range(0,1))=0
  _SnowAmount("Snow",Range(0,1))=0
  _RainIntensity("Mist",Range(0,1))=0
 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Tags {"LightMode"="ForwardBase"}
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   sampler2D _Forest,_Basalt;
   half _Wetness,_SnowAmount,_Cliff,_RainIntensity;
   half4 _SkyTint;
   struct In {float4 vertex:POSITION;float3 normal:NORMAL;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Out {float4 pos:SV_POSITION;float3 p:TEXCOORD0;half3 n:TEXCOORD1;half3 rock:COLOR;UNITY_FOG_COORDS(2) UNITY_VERTEX_OUTPUT_STEREO};
   Out vert(In v){
     Out o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
     o.pos=UnityObjectToClipPos(v.vertex);o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
     o.n=UnityObjectToWorldNormal(v.normal);o.rock=v.color.rgb;
     UNITY_TRANSFER_FOG(o,o.pos);
     return o;
   }
   half4 frag(Out i):SV_Target{
     UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
     float3 p=i.p;
     half3 n=normalize(i.n);
     float h=p.y+6.80;
     float2 coord=float2(dot(p,float3(.37,.09,-.72)),p.y*.67+p.x*.12+p.z*.16);
     half rockBase=tex2D(_Basalt,coord*.22).g;
     half sparkle=tex2D(_Basalt,coord*.97+float2(2,8)).g;
     half strata=saturate(.78+1.8*(rockBase-.23)+.85*(sparkle-.21));
     half wetEdge=1-smoothstep(.04,.89,h+.38*(rockBase-.26));
     half lit=saturate(dot(n,normalize(_WorldSpaceLightPos0.xyz))*.93+.045);
     half day=smoothstep(.038,.61,max(dot(_SkyTint.rgb,half3(.22,.67,.11)),dot(_LightColor0.rgb,half3(.21,.71,.08))*.67));
     half up=saturate(n.y);
     half3 hemi=lerp(half3(.042,.064,.102),half3(.48,.61,.71),day)*(.61+.39*up);
     half3 light=hemi+_LightColor0.rgb*(.085+.86*lit);
     half scale=lerp(.89,.65+.68*i.rock.g,_Cliff);
     half3 lava=lerp(half3(.031,.035,.041),half3(.164,.148,.135),saturate(strata*scale*.88));
     half intertidal=1-smoothstep(.025,.76,abs(h-.75+.27*strata));
     lava=lerp(lava,half3(.10,.095,.043)*strata,intertidal*.51);
     lava*=lerp(.55,1,smoothstep(.05,1,h))*(1-.26*_Wetness);
     lava*=lerp(1,.44+.62*i.rock.r,_Cliff);
     float2 q=p.xz+float2(.12,-.075)*p.y;
     float2 steep=float2(.63*p.x+.89*p.z,p.y-.22*p.x+.08*p.z);
     half slopeMask=1-smoothstep(.27,.76,up);
     float2 rotated=float2(.76*q.x-.65*q.y,.65*q.x+.76*q.y);
     half3 forest=tex2D(_Forest,q*.039).rgb;
     half3 shoots=tex2D(_Forest,rotated*.081+.11).rgb;
     half3 scrub=tex2D(_Forest,steep*.051).rgb;
     half mass=saturate(lerp((forest.g*2.34+shoots.g*1.15),scrub.g*3.6,slopeMask));
     half3 trees=lerp(half3(.019,.044,.028),half3(.109,.185,.059),mass);
     trees*=.70+.34*strata+.19*shoots.g;
     half growth=smoothstep(2.0,5.4,h+1.95*(mass-.41))*smoothstep(.09,.72,up+mass*.24);
     growth=lerp(growth,smoothstep(.47,.99,i.rock.b)*smoothstep(1.6,4.5,h)*mass*.58,_Cliff);
     if(_Cliff>.5&&p.z>-52&&abs(p.x)<43){
        float2 surface=p.xz*.49+float2(.07,.22)*p.y;
        half fine=tex2D(_Basalt,surface).g;
        half uneven=tex2D(_Basalt,surface*2.03).g;
        half chipped=smoothstep(.055,.18,uneven);
        half3 stone=half3(.072,.069,.062)*(.28+1.47*fine+.75*uneven)*(.75+.37*chipped);
        float crack=1-smoothstep(.02,.13,abs(fine-.125));
        stone*=.98-.24*crack;
        lava=stone*lerp(half3(.27,.42,.39),half3(.86,.83,.8),smoothstep(.08,1.28,h+uneven*.5));
        lava*=.73+.47*i.rock.r;
     }
     half3 base=lerp(lava,trees,growth);
     base=lerp(base,half3(.53,.62,.70),smoothstep(.24,.97,_SnowAmount+.24*(strata-.5))*up*up*smoothstep(.75,2.8,h));
     half3 col=base*light;
     col+=half3(.061,.117,.153)*wetEdge*(.36+.64*strata)*day;
     float d=length(_WorldSpaceCameraPos.xz-p.xz);
     half air=(1-exp2(-d*(.0024+.0048*_RainIntensity+.0034*_SnowAmount)));
     col=lerp(col,lerp(half3(.015,.03,.062),_SkyTint.rgb*half3(.51,.62,.69),day),air*.72);
     UNITY_APPLY_FOG(i.fogCoord,col);
     return half4(col,1);
   }
   ENDCG
  }
 }
}

