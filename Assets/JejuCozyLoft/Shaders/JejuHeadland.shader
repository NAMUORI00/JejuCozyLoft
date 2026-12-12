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
     // In the splash zone project along the three rock faces. Projecting
     // the cap alone would drag the same cobbles down every vertical seam.
     float nearStone=_Cliff*(1.0-smoothstep(32.0,64.0,length(p-_WorldSpaceCameraPos)));
     float3 dpdx=ddx(p);
     float3 dpdy=ddy(p);
     UNITY_BRANCH if(nearStone>.001){
        half3 weight=abs(n);
        weight*=weight;weight*=weight;
        weight/=max(.001,weight.x+weight.y+weight.z);
        float3 q3=p*.463;
        float3 du=dpdx*.463,dv=dpdy*.463;
        half3 pore=half3(
           tex2Dgrad(_Basalt,q3.zy+.317,du.zy,dv.zy).g,
           tex2Dgrad(_Basalt,q3.xz,du.xz,dv.xz).g,
           tex2Dgrad(_Basalt,q3.xy+.491,du.xy,dv.xy).g);
        half fine=dot(pore,weight);
        // Oblique finer grain breaks up repeating cells, then softens with distance.
        float3 r=float3(.72,-.19,-.68),s=float3(.46,.86,.29);
        float2 roughUV=float2(dot(p,r),dot(p,s))*1.31;
        half uneven=tex2Dgrad(_Basalt,roughUV,float2(dot(dpdx,r),dot(dpdx,s))*1.31,
                                             float2(dot(dpdy,r),dot(dpdy,s))*1.31).g;
        float average=lerp(fine,uneven,.32);
        half flake=smoothstep(.048,.198,average);
        half3 stone=lerp(half3(.029,.033,.037),half3(.093,.089,.081),flake);
        stone*=.66+1.17*average+.41*rockBase;
        half cracks=1-smoothstep(.026,.126,abs(fine-.101));
        stone*=.98-.18*cracks;
        half tide=smoothstep(.16,1.12,h+.48*(fine-.2)+.24*(rockBase-.15));
        half patina=smoothstep(.292,.41,uneven+.44*rockBase)*saturate(1-abs(h-.63)*2.35);
        stone=lerp(stone,half3(.047,.058,.032),.53*patina);
        stone*=lerp(half3(.29,.43,.45),half3(.89,.87,.85),tide);
        stone*=(.73+.47*i.rock.r)*(1-.24*_Wetness);
        lava=lerp(lava,stone,nearStone);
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
