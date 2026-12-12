Shader "Jeju/VillageWindows"
{
    Properties {
        [NoScaleOffset] _LaneDaylight("Street visibility",2D)="white"{}
        [NoScaleOffset] _Lime("Lime and brick grain",2D)="white"{}
        [NoScaleOffset] _Rooms("Curtains and room depth",2D)="gray"{}
        _Wetness("Rain on walls",Range(0,1))=0
        _SnowAmount("Snow",Range(0,1))=0
        _RainIntensity("Shower",Range(0,1))=0
        _SkyTint("Sky",Color)=(.55,.61,.68,1)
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
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "LaneDaylight.cginc"
            sampler2D _Lime,_Rooms;
            half4 _SkyTint;
            half _Wetness,_RainIntensity,_SnowAmount;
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
                    float3 worldN=normalize(i.n);
                    float2 uv=abs(i.n.z)>abs(i.n.x)?i.world.xy:i.world.zy;
                    if(abs(i.n.y)>.72)uv=i.world.xz;
                    float2 plane=normalize(worldN.xz+float2(.0001,0));
                    float lineKey=floor(dot(plane,i.world.xz)*3.0+.5);
                    float key=frac(sin(lineKey*1.872+2.61)*453.413);
                    half2 mask=LaneSky(i.world,worldN);
                    float2 scaleUV=uv*.518;
                    half damp=tex2D(_Lime,scaleUV*.229).r;
                    half shade=(.45+.55*mask.y)*lerp(.57,1,mask.x);
                    float day=1-_Night;
                    float gap=1-smoothstep(17,61,distance(i.world,_WorldSpaceCameraPos));
                    if(_Exterior<2.5) {
                        half pebble=tex2D(_Lime,scaleUV).g;
                        half grainLine=tex2D(_Lime,scaleUV*float2(1.45,.175)).r;
                        half3 daylightTint=lerp(half3(.45,.56,.66),half3(.94,.91,.84),.44+.44*worldN.y);
                        float3 shadeTint=lerp(float3(.705,.745,.78),float3(.965,.92,.84),key);
                        if(_Exterior>1.5)shadeTint=lerp(float3(1.0,.89,.8),float3(1.02,1.13,1.16),key);
                        float3 pigment=lerp(_Color.rgb,shadeTint*.59,.46);
                        half mottle=clamp(.681+.38*pebble+.16*damp,.766,1.08);
                        half3 direct=_LightColor0.rgb*(.04+.437*i.lambert)*mask.y;
                        half3 fill=lerp(daylightTint*(.455+.068*worldN.x-.067*worldN.z),half3(.037,.052,.074),_Night);
                        color=pigment*(fill+direct)*mottle*lerp(.61,1,mask.x);
                        float salt=saturate((.61-grainLine)*1.85)*(.48+.52*gap);
                        color*=1-.073*salt-.119*_Wetness;
                        color*=lerp(half3(.77,.83,.94),half3(1,1,1),mask.y);
                        float base=smoothstep(-.26,.86,uv.y);
                        color*=lerp(half3(.72,.77,.81),half3(1,1,1.02),base);
                        color=lerp(color,lerp(half3(.036,.047,.081),half3(.58,.62,.69),day),smoothstep(.46,.83,worldN.y)*_SnowAmount*.76);
                        float eave=smoothstep(.78,1,i.uv.y)*saturate(1-abs(i.n.y));
                        color*=1-.26*eave;
                        if(_Exterior>1.5) {
                            float2 courses=uv*float2(2.87,7.3);
                            courses.x+=floor(courses.y)*.5;
                            float2 edge=abs(frac(courses)-.5);
                            float mortar=smoothstep(.425,.5,max(edge.x,edge.y));
                            float brick=frac(sin(dot(floor(courses),float2(17.355,14.28)))*8414.462);
                            color*=1+(.22*(mortar-.2)+.16*(brick-.5))*(1-smoothstep(9,33,distance(i.world,_WorldSpaceCameraPos)));
                        }
                    } else {
                        // A small depth offset inside each sealed room, independent of the glass face.
                        float2 pane=i.uv;
                        float roomId=floor(pane.x*.5);
                        float on=step(1.5,pane.y)*step(1,roomId);
                        if(roomId>.5)pane-=float2(roomId*2,on*2);
                        float2 window=abs(pane-.5)*2;
                        float frame=smoothstep(.89,.99,max(window.x,window.y));
                        float lip=smoothstep(.69,1,pane.y);
                        float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                        float facing=saturate(dot(worldN,eye));
                        float2 right=float2(-plane.y,plane.x);
                        float2 oblique=float2(dot(eye.xz,right),eye.y);
                        float2 roomUV=clamp(pane-.12*oblique/max(.63,facing),.015,.985);
                        float unit=fmod(floor(key*4)+step(.6,_Shade),4);
                        if(roomId>.5)unit=roomId-1;
                        float2 atlasCell=float2(fmod(unit,2),floor(unit*.5));
                        half3 room=tex2Dbias(_Rooms,float4((atlasCell+roomUV)*.5,0,.25)).rgb;
                        half3 glow=lerp(_EmissionColor.rgb,half3(.38,.203,.084),on);
                        half3 lampColor=glow*(.26+room*2.63)*(.71+.45*key);
                        float3 reflected=reflect(-eye,worldN);
                        float band=smoothstep(-.047,.39,reflected.y+.08*(damp-.5));
                        half3 reflectedSky=lerp(half3(.024,.039,.032),_SkyTint.rgb*(.26+.15*band),band);
                        half fresnel=.07+.42*pow(1-facing,3);
                        half3 view=lerp(room*half3(.56,.553,.549)*(.58+.49*shade)+reflectedSky*.41,lampColor,_Night);
                        view+=_SkyTint.rgb*(fresnel+.031)*(.19+.31*band);
                        color=lerp(color,view,.94);
                        color*=1-.42*frame-.10*lip;
                        color+=half3(.011,.015,.021)*saturate(1-window.y)*day;
                    }
                    half3 air=lerp(half3(.31,.425,.52),half3(.023,.036,.054),_Night);
                    color=lerp(color,air,(1-gap)*.185);
                }
                UNITY_APPLY_FOG(i.fogCoord,color);return half4(color,1);}
            ENDCG
        }
    }
}
