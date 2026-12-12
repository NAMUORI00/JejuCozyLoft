Shader "Jeju/VillageWindows"
{
    Properties {
        _MainTex("Surface", 2D)="white"{}
        _Color("Surface colour", Color)=(1,1,1,1)
        _EmissionColor("Interior light",Color)=(0,0,0,1)
        _Shade("Diffuse fill",Range(0,1))=.35
        [Enum(Plain,0,Lime,1,Brick,2,Windows,3,Sign,4)] _Exterior("Exterior detail",Float)=0
        _WidePanel("Large backlit panel",Range(0,1))=0
        _Night("Night",Range(0,1))=0
    }
    SubShader {
        Tags {"RenderType"="Opaque" "Queue"="Geometry"}
        Pass {
            Tags {"LightMode"="ForwardBase"}
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _MainTex;float4 _MainTex_ST;half4 _Color,_EmissionColor;half _Shade,_Night,_Exterior,_WidePanel;
            struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;half lambert:TEXCOORD1;float3 world:TEXCOORD3; half3 n:TEXCOORD4; UNITY_FOG_COORDS(2) UNITY_VERTEX_OUTPUT_STEREO};
            V vert(appdata_base a) {V o;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.p=UnityObjectToClipPos(a.vertex);
                o.world=mul(unity_ObjectToWorld,a.vertex).xyz; o.n=UnityObjectToWorldNormal(a.normal);
                o.uv=TRANSFORM_TEX(a.texcoord,_MainTex);o.lambert=saturate(dot(UnityObjectToWorldNormal(a.normal),_WorldSpaceLightPos0.xyz));UNITY_TRANSFER_FOG(o,o.p);return o;}
            half4 frag(V i):SV_Target {UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 tex=tex2D(_MainTex,i.uv).rgb;
                half3 daylight=_Shade+(.38*i.lambert)*_LightColor0.rgb;
                half3 ambient=lerp(daylight,half3(.038,.051,.075),_Night);
                half3 color=tex*(_Color.rgb*ambient+_EmissionColor.rgb);
                if(_Exterior>3.5) {
                    // A satin face and rolled edge. Night light stays behind the printed lettering.
                    float2 p=frac(i.uv);
                    float2 lip=min(p,1-p);
                    float nearFade=1-smoothstep(10,36,distance(_WorldSpaceCameraPos,i.world));
                    float printLum=dot(tex,half3(.25,.63,.12));
                    float stroke=smoothstep(.10,.8,printLum);
                    float edge=min(lip.x*4.2,lip.y);
                    float rim=(1-smoothstep(.012,.034,edge))*nearFade;
                    float sheen=saturate(dot(normalize(i.n),normalize(_WorldSpaceCameraPos-i.world)));
                    float edgeLight=.036*pow(1-sheen,2)*nearFade;
                    float relief=(ddy(printLum)-.55*ddx(printLum))*nearFade;
                    half3 enamel=tex*_Color.rgb*(daylight*.90+.11);
                    half3 light=half3(1,.86,.68)*(.25+.42*stroke);
                    half3 dusk=tex*(light+.28*_EmissionColor.rgb)*lerp(1,.64,_WidePanel);
                    color=lerp(enamel,dusk,_Night);
                    color*=.93+.07*smoothstep(.01,.43,lip.y);
                    color=color*(1-.33*rim)+(.038*rim+edgeLight)*(1-.72*_Night);
                    color+=clamp(relief,-.35,.35)*.085*color;
                } else if(_Exterior>.5) {
                    float2 uv=abs(i.n.z)>abs(i.n.x)?i.world.xy:i.world.zy;
                    float distanceFade=smoothstep(14,68,length(i.world.xz));
                    half3 air=lerp(half3(.31,.425,.52),half3(.023,.036,.054),_Night);
                    if(_Exterior<2.5) {
                        float variation=sin(dot(i.world.xz,float2(.16,.13)));
                        float base=smoothstep(-.26,.86,uv.y);
                        float mottling=sin(uv.x*2.7+uv.y*1.15)*sin(uv.y*3-uv.x*1.18);
                        color*=lerp(half3(.76,.81,.83),half3(1.02,1.10,1.18),base);
                        float eave=smoothstep(.78,1.0,i.uv.y)*saturate(1-abs(i.n.y));
                        color*=(1+.037*mottling+.05*variation)*(1-.14*eave);
                        if(_Exterior>1.5) {
                            float2 courses=uv*float2(2.87,7.3);
                            courses.x+=floor(courses.y)*.5;
                            float2 edge=abs(frac(courses)-.5);
                            float mortar=smoothstep(.425,.5,max(edge.x,edge.y));
                            color*=1+.19*(mortar-.2)*(1-smoothstep(10,32,length(i.world.xz)));
                        }
                    } else {
                        // Frame and pleated curtain in the building's window UVs.
                        float2 window=abs(i.uv-.5)*2;
                        float frame=smoothstep(.89,.99,max(window.x,window.y));
                        float pleat=.5+.5*sin(43*i.uv.x)*(1-smoothstep(.008,.055,fwidth(i.uv.x)));
                        float curtain=smoothstep(.52,.68,window.x);
                        float sky=smoothstep(.28,.86,i.uv.y);
                        color*=.78+.22*sky+.27*curtain*pleat;
                        color+=half3(.055,.108,.156)*sky*(1-_Night);
                        color+=half3(.052,.039,.019)*curtain*pleat*(1-.71*_Night);
                        float lip=smoothstep(.69,1,i.uv.y);
                        color*=(1-.45*frame)*(1-.23*lip);
                        color+=half3(.012,.017,.021)*saturate(1-window.y)*(1-_Night);
                    }
                    color=lerp(color,air,distanceFade*.34);
                }
                UNITY_APPLY_FOG(i.fogCoord,color);return half4(color,1);}
            ENDCG
        }
    }
}
