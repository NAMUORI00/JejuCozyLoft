Shader "Jeju/Farmstead"
{
 Properties {
    [NoScaleOffset] _LaneDaylight("Street visibility",2D)="white"{}
    [NoScaleOffset] _Stone("Basalt",2D)="white"{}
    [NoScaleOffset] _Wood("Boards",2D)="white"{}
    [NoScaleOffset] _Lime("Soft grain",2D)="white"{}
    [NoScaleOffset] _Forest("Lower canopy",2D)="white"{}
    [NoScaleOffset] _Earth("Field soil",2D)="white"{}
    _SkyTint("Air",Color)=(.48,.59,.64,1)
    _Night("Night",Range(0,1))=0
    _Wetness("Rain",Range(0,1))=0
    _RainIntensity("Shower",Range(0,1))=0
    _SnowAmount("Snow",Range(0,1))=0
    _CrownGust("Wind",Vector)=(0,0,0,0)
 }
 SubShader {
    Tags {"RenderType"="Opaque" "Queue"="Geometry"}
    Pass {
     Tags {"LightMode"="ForwardBase"}
     Cull Off
     CGPROGRAM
     #pragma vertex vert
     #pragma fragment frag
     #pragma multi_compile_instancing
     #pragma multi_compile_fog
     #pragma target 3.5
     #include "LaneDaylight.cginc"
     sampler2D _Stone,_Wood,_Lime,_Forest,_Earth;
     half4 _SkyTint;
     half _Night,_Wetness,_RainIntensity,_SnowAmount;
     float4 _CrownGust;
     struct Corner {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0; half4 pigment:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
     struct Note {float4 clip:SV_POSITION; float3 w:TEXCOORD0;half3 n:TEXCOORD1;float2 uv:TEXCOORD2;half4 c:COLOR;UNITY_FOG_COORDS(3) UNITY_VERTEX_OUTPUT_STEREO};
     Note vert(Corner v){
        Note o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
        float type=floor(v.pigment.a*16+.5);
        if(type==4){
            float wind=sin(dot(w.xz,float2(.84,.32))+(_Time.y+_CrownGust.y)*1.87);
            w.xz+=float2(.004,.0016)*wind*saturate(v.uv.y)*(1+2.2*_CrownGust.x);
        }
        o.clip=UnityWorldToClipPos(w);o.w=w;o.n=UnityObjectToWorldNormal(v.normal);
        o.uv=v.uv;o.c=v.pigment;UNITY_TRANSFER_FOG(o,o.clip);return o;
     }
     half4 frag(Note i, fixed side:VFACE):SV_Target {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float3 p=i.w;
        float3 n=normalize(i.n);
        if(side<0)n=-n;
        float3 viewer=_WorldSpaceCameraPos-p;
        float dist=length(viewer);
        float3 v=viewer/max(.001,dist);
        float type=floor(i.c.a*16+.5);
        float close=1-smoothstep(8,24,dist);
        float3 L=normalize(_WorldSpaceLightPos0.xyz+float3(.0001,.0,.0));
        float3 halfAngle=normalize(v+L);
        float2 screen=abs(n.x)>abs(n.z)?p.zy:p.xy;
        float2 uv=abs(n.y)>.67?p.xz:screen;
        float2 lightmap=LaneSky(p,n);
        float3 paint=i.c.rgb;
        float satin=0;
        float3 emit=0;
        float3 spec=0;
        float snowFactor=.89;
        float wrap=.12;
        float wet=_Wetness;
        float night=_Night;
        float grain=tex2D(_Lime,uv*.73).g;
        if(type==3||type==7||type==10){
            // Off-white agricultural film, with darker plants visible through the
            // lower layers. The front can be partially rolled up without sorting.
            float2 q=i.uv;
            float fold=q.x+.057*sin(q.y*4.26+q.x*6.37);
            float soft=tex2D(_Lime,float2(fold*.39,q.y*1.18)+.53).r;
            float crinkle=tex2D(_Lime,float2(fold*.42,q.y*6.71)+float2(.3,.03)).g;
            float crease=sin(q.y*43.7+q.x*3.03+soft*3.81+1.31*sin(4.5*q.x+q.y));
            float pull=sin(6.24*q.x+.26*sin(7*q.y));
            float leaf=dot(tex2D(_Forest,screen*float2(.337,.46)).rgb,float3(.27,.62,.11));
            float roof=type==3?smoothstep(.10,.78,n.y):0;
            float stain=type==7?1-smoothstep(-.04,.38,q.y+leaf*.46):0;
            float shadow=type==3?1-roof:1-smoothstep(.44,1.67,q.y+.44*leaf);
            paint*=lerp(float3(.38,.44,.365),float3(1.05,1.08,1.09),.91-.63*shadow+.15*roof);
            paint=lerp(paint,float3(.014,.035,.016)+leaf*float3(.21,.34,.134),shadow*(.46-.16*leaf));
            paint*=lerp(float3(1,1,1),float3(.34,.307,.25),saturate(stain));
            paint*=.79+.23*soft+.19*crinkle+.042*crease*close+.036*pull;
            float edge=1-saturate(dot(v,n));
            float specular=pow(saturate(dot(n,halfAngle)+close*(.039*crease+.13*(crinkle-.44))),16);
            spec=(_SkyTint.rgb*(.045+.19*edge*edge+.054*roof)+_LightColor0.rgb*.195*lightmap.y*specular)*(.87+.24*soft+.28*wet);
            wet*=.34;
            if(type==10){paint*=.42;spec*=.35;}
            if(side<0){paint*=.36;spec*=.17;}
            wrap=.31;
        }else if(type==0||type==12){
            // Blend the scanned rock over the planes of each block, avoiding seams.
            float3 basalt=tex2D(_Stone,uv*.78+p.y*.036).rgb;
            float3 split=tex2D(_Stone,p.xz*.67+p.y*.42).rgb;
            paint*=clamp(.522+4.9*lerp(basalt,split,.25),.46,1.95);
            if(type==12){
                float2 blocks=screen*float2(1.92,4.29);
                blocks.x+=floor(blocks.y)*.417;
                float2 bond=min(frac(blocks),1-frac(blocks));
                paint*=1-.53*(1-smoothstep(.01,.046,min(bond.x,bond.y*.57)))*close;
            }
            satin=.09*wet;
        }else if(type==1){
            paint*=.76+.46*grain;
            satin=.4+.12*wet;
        }else if(type==2){
            float3 board=tex2D(_Wood,i.uv*float2(.58,1.09)+.49).rgb;
            paint*=clamp(.44+board*2.98,.47,1.76);
        }else if(type==4){
            float vein=1-smoothstep(0,.057,abs(i.uv.x-.51));
            float taper=smoothstep(.07,.78,i.uv.y);
            paint*=.59+.53*taper+close*.16*vein+.076*grain;
            paint*=lerp(float3(1,1,1),float3(.62,.85,.97),.69*_SnowAmount);
            wrap=.435;satin=.098;snowFactor=.648;
        }else if(type==5){
            paint*=.863+.32*grain;
            wrap=.25;satin=.19;snowFactor=.42;
        }else if(type==6){
            paint*=clamp(.33+tex2D(_Earth,p.xz*.76).rgb*4.25,.36,1.55);
            wet=min(.93,1.30*wet);
        }else if(type==13){
            float3 foliage=tex2D(_Forest,uv*.131).rgb;
            paint=lerp(paint*float3(.46,.56,.55),foliage*float3(.79,.93,.79),.56);
            wrap=.3;
        }else if(type==8){
            float u=i.uv.x*9.5;
            float power=1-smoothstep(.061,.64,fwidth(u));
            float joint=smoothstep(.46,.495,abs(frac(u)-.5));
            paint*=.76+.395*grain+.132*cos(u*6.283)*power-joint*.29*power;
            satin=.14+.23*wet;
        }else if(type==15){
            // Warm iron slip, faint horizontal throwing marks and a broad
            // skylight reflection. Fade fine lines before they can alias in VR.
            float rings=i.uv.y*27;
            float resolved=close*(1-smoothstep(.12,.42,fwidth(rings)));
            float track=sin(6.2831853*rings+.62*grain)*resolved;
            float edge=1-saturate(dot(n,v));
            float glaze=saturate(.63+.29*grain+.037*track);
            paint*=.865+.356*grain+.056*track;
            spec=_SkyTint.rgb*(.022+.116*edge*edge)*glaze*(.72+.36*wet);
            satin=.235*glaze+.107*wet;
            snowFactor=.74;wrap=.22;
        }else if(type==14){
            emit=paint*float3(.82,.61,.357);
            paint*=.08;wet=0;snowFactor=0;
        }else if(type==9){
            float edge=pow(1-saturate(dot(n,v)),3);
            spec=_SkyTint.rgb*(.071+.34*edge);
            emit=paint*float3(1.06,.537,.22)*night;
            paint=lerp(float3(.032,.054,.071),paint,.312+.048*grain);
            wet=0;
        }else{
            paint*=.78+.432*grain;
        }
        paint*=1-.236*wet;
        float frost=_SnowAmount*smoothstep(.33,.93,n.y)*snowFactor;
        paint=lerp(paint,float3(.71,.77,.81),saturate(frost*(.82+.27*grain)));
        float access=lerp(.48,1,lightmap.x);
        float lambert=saturate((dot(n,L)+wrap)/(1+wrap));
        float3 fill=lerp(float3(.298,.331,.382),float3(.585,.616,.66),saturate(n.y*.57+.368+.124*n.z));
        float3 light=lerp(fill,float3(.042,.061,.094)*(.72+.375*n.y),night);
        light+=_LightColor0.rgb*(.043+.61*lambert)*lightmap.y;
        spec+=_LightColor0.rgb*pow(saturate(dot(n,halfAngle)),29)*satin*lightmap.y*.46;
        float3 c=(paint*light+spec)*access+emit;
        UNITY_APPLY_FOG(i.fogCoord,c);
        return half4(c,1);
     }
     ENDCG
    }
    UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
