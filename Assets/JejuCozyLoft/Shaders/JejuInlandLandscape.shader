Shader "Jeju/InlandLandscape"
{
    Properties
    {
        [NoScaleOffset] _Survey("Mountain relief",2D)="gray"{}
        [HideInInspector] _LandChart("Survey projection",Vector)=(0,0,0,0)
        [HideInInspector] _RidgeClimate("Time and sky",Vector)=(0,0,0,1)
        [HideInInspector] _AlpineLight("Raking light",Vector)=(.6,.7,-.4,0)
        [HideInInspector] _RidgeWater("Moisture",Vector)=(0,0,0,0)
        [HideInInspector] _CrownCycle("Seasons",Vector)=(0,1,0,0)
        [NoScaleOffset] _TerraceShade("Stepped upland plots",2D)="white"{}
        [NoScaleOffset] _LaneDaylight("Street visibility",2D)="white"{}
        _MainTex ("Surface detail", 2D) = "white" {}
        _Color ("Pigment", Color) = (.7,.72,.73,1)
        _LavaStone ("Lava stone", Range(0,1)) = 0
        _StoneNormal ("Stone pores", 2D) = "bump" {}
        _FacadeGrain ("Lime render grain", 2D) = "gray" {}
        _MineralFacade ("Mineral facade", Range(0,1)) = 0
        _FieldEarth ("Gravel and packed soil",2D) = "gray" {}
        _FieldGround ("Measured field ground", 2D) = "gray" {}
        _ScannedField ("Field scan weight", Range(0,1)) = 0
        _ForestCanopy ("Mountain forest canopy", 2D) = "white" {}
        _SummitRange ("Mountain foot and crest", Vector) = (-0.26,49.458,0,0)
        _AlpineSnow ("Snow above the island snowline", Range(0,1)) = 0
        _Mountain ("Distant mountain", Range(0,1)) = 0
        _Glazing ("Window glazing", Range(0,1)) = 0
        _Pane ("House centre, width, first pane", Vector) = (0,1,0,0)
        _SkyTint ("Horizon", Color) = (.55,.67,.77,1)
        _Wetness ("Wetness", Range(0,1)) = 0
        _SnowAmount ("Snow", Range(0,1)) = 0
        _RainIntensity ("Rain", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "Summit.cginc"
            #include "AutoLight.cginc"
            #include "LaneDaylight.cginc"
            float _AlpineSnow;
            float4 _SummitRange;
            sampler2D _MainTex; float4 _MainTex_ST, _Color, _SkyTint;
            float4 _Pane;
            sampler2D _ForestCanopy, _FieldGround, _FieldEarth; float _ScannedField, _MineralFacade; sampler2D _FacadeGrain;
            sampler2D _TerraceShade;
            sampler2D _StoneNormal; float _LavaStone;
            float _Glazing, _Mountain, _Wetness, _SnowAmount, _RainIntensity;
            struct appdata {float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct v2f {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 normal:TEXCOORD1; float3 world:TEXCOORD2; UNITY_FOG_COORDS(3) SHADOW_COORDS(4) UNITY_VERTEX_OUTPUT_STEREO};
            v2f vert(appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                // Separate thin glazing from its coplanar facade only, before depth testing.
                float4 pos=v.vertex;
                // Window and lining positions are separated in the actual facade mesh.
                o.pos=UnityObjectToClipPos(pos); o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);o.uv=TRANSFORM_TEX(v.uv,_MainTex);
                TRANSFER_SHADOW(o);UNITY_TRANSFER_FOG(o,o.pos);return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n=normalize(i.normal);float3 lightDir=normalize(UnityWorldSpaceLightDir(i.world));
                float day=smoothstep(.045,.65,max(dot(_SkyTint.rgb,float3(.21,.72,.07)),dot(_LightColor0.rgb,float3(.21,.72,.07))*.67));
                float detail=dot(tex2D(_MainTex,i.uv).rgb,float3(.24,.62,.14));
                float hemi=.66+.34*saturate(.50+.50*n.y);
                float3 fill=lerp(float3(.075,.10,.15),float3(.72,.82,.92),day)*hemi;
                float sun=saturate(dot(n,lightDir))*SHADOW_ATTENUATION(i);
                float3 pigment=_Color.rgb*(.46+.84*sqrt(saturate(detail)))*(1-.23*_Wetness);
                float3 surface=pigment*(fill+_LightColor0.rgb*(.24+.67*sun));
                if(_MineralFacade>.5)
                {
                    float2 wallUV=abs(n.x)>abs(n.z)?i.world.zy:i.world.xy;
                    float broad=dot(tex2D(_FacadeGrain,wallUV/3.6).rgb,float3(.21,.72,.07));
                    float grain=tex2D(_FacadeGrain,wallUV*.97).g;
                    float shade=.68+.19*saturate(n.y*.55+n.x*.28+n.z*.22+.38);
                    float baseWeathering=saturate(1-smoothstep(-.18,.40,i.world.y+.035*sin(6*wallUV.x)));
                    float3 lime=float3(.74,.73,.69)*(.94+.45*broad+.20*grain)*(1-.16*baseWeathering);
                    surface=lime*(fill*shade+_LightColor0.rgb*(.10+.48*sun))*(1-.10*_Wetness);
                }
                if(_LavaStone>.5)
                {
                    float3 axis=abs(n);
                    float2 st=axis.y>max(axis.x,axis.z)?i.world.xz:(axis.x>axis.z?i.world.zy:i.world.xy);
                    st*=2.2;
                    float3 basalt=tex2D(_MainTex,st).rgb;
                    float3 pores=UnpackNormal(tex2D(_StoneNormal,st));
                    float grain=dot(basalt,float3(.24,.62,.14));
                    float relief=clamp(.78+.56*(pores.y-pores.x),.35,1.16);
                    surface=(basalt*.60+float3(.041,.043,.041))*(.65+.72*sqrt(saturate(grain)))*relief;
                    surface*=(fill+_LightColor0.rgb*(.18+.52*sun))*(1-.31*_Wetness);
                }
                float3 col=surface;
                float snow=_SnowAmount*smoothstep(.20,.86,n.y);
                if (_Mountain > .5)
                {
                    // Keep the fields at the village edge, then grade into mixed forest and summit scrub.
                    float2 coords=float2(i.world.x*.95+i.world.z*.31,-i.world.x*.31+i.world.z*.95);
                    float2 parcels=coords/float2(9,6), cell=frac(parcels);
                    float variety=frac(sin(dot(floor(parcels),float2(27.17,91.73)))*4176.15);
                    float edge=min(min(cell.x,1-cell.x),min(cell.y,1-cell.y));
                    float furrows=lerp(.5+.5*sin((coords.x*.45+coords.y)*16),.5,smoothstep(28,65,i.world.z));
                    float3 field=lerp(float3(.047,.083,.032),float3(.19,.173,.094),variety);
                    field=lerp(float3(.068,.073,.059),field*(.82+.21*furrows+.22*detail),smoothstep(.008,.035,edge));

                    float3 fieldScan=lerp(tex2D(_FieldGround,coords/2.51).rgb,tex2D(_FieldGround,float2(-coords.y,coords.x)/3.81).rgb,.39);
                    float3 earth=tex2D(_FieldEarth,coords/3.34).rgb;
                    float country=smoothstep(42,74,i.world.z);
                    float wander=sin(.65*coords.x+.39*coords.y)+.74*sin(coords.y*.94-.21*coords.x);
                    float stony=smoothstep(.47,1.38,wander+.45*variety);
                    float3 fieldMix=lerp(fieldScan*float3(.68,.84,.65),earth*float3(.77,.73,.63),.059+.62*stony);
                    field=lerp(field,fieldMix*lerp(.85,1.16,variety),_ScannedField*(.86-.15*country));
                    // Mix a plan view with a north-facing projection so crown detail survives the grazing view.
                    float2 forestUV=float2(coords.x, coords.y*.62 + 1.65*i.world.y);
                    float3 crowns=tex2D(_ForestCanopy,forestUV/28).rgb;
                    float2 rotated=float2(-forestUV.y,forestUV.x);
                    float3 glades=tex2D(_ForestCanopy,rotated/81 + .29).rgb;
                    float3 leaf=lerp(crowns,glades,.34);
                    float luma=dot(leaf,float3(.22,.70,.08));
                    float variation=smoothstep(.07,.60,luma);
                    float3 forest=lerp(float3(.115,.176,.137),float3(.275,.343,.207),variation);
                    forest += (leaf-luma)*float3(.11,.12,.10);
                    float3 crownColor=float3(.025,.061,.035)+leaf*float3(.66,.75,.51)+luma*.18;
                    forest=lerp(forest,crownColor,.61);
                    float altitude=saturate((i.world.y-_SummitRange.x)/max(1,_SummitRange.y-_SummitRange.x));
                    float exposure=smoothstep(.78,.98,altitude + (1-n.y)*.20 + (glades.g-.20)*.17);
                    float rockGrain=tex2D(_MainTex,forestUV*.14).r;
                    float3 scrub=lerp(float3(.149,.184,.132),float3(.30,.281,.220),saturate((1-n.y)*1.65+.32*rockGrain));
                    scrub*=.87+.23*rockGrain;
                    float3 land=lerp(field,lerp(forest,scrub,exposure),smoothstep(40,70,i.world.z));
                    float side=dot(n,normalize(float3(-.72,.42,-.62)));
                    float relief=clamp(.75+.66*side,.52,1.35);
                    float sunFacing=saturate(dot(n,lightDir));
                    land*=relief*(.77+.35*sunFacing)*lerp(.12,1.18,day)*(1-.23*_Wetness);
                    // The distant slopes share the sky's changing light. Keep air perspective weather-dependent.
                    float air=smoothstep(53,232,i.world.z)*(.18+.44*_RainIntensity+.17*_SnowAmount);
                    col=lerp(land,_SkyTint.rgb*lerp(.34,.80,day),air);
                    float inlandDepth=smoothstep(43,178,i.world.z);
                    float aerial=saturate(.57*inlandDepth+.36*smoothstep(.21,.94,altitude));
                    float lumin=dot(col,float3(.22,.68,.10));
                    float3 blueRidge=float3(.078,.155,.241)+lumin*float3(.32,.39,.39);
                    col=lerp(col,blueRidge,aerial*day);
                    float moonContour=saturate(n.y*.48+altitude*.39);
                    col=lerp(lerp(float3(.007,.012,.021),float3(.020,.028,.043),moonContour),col,smoothstep(.05,.74,day));
                    // The exposed basalt ribs stay dark. Snow gathers first on the crater rim,
                    // then in sheltered upper gullies as the front strengthens.
                    float cover=saturate(_AlpineSnow);
                    float band=lerp(.967,.858,cover);
                    float flutes=sin(coords.x*.30+sin(coords.y*.19)*1.6)*.5+.5;
                    float shelter=.040*(flutes-.5)+.033*(rockGrain-.45)+.020*n.z;
                    float rim=smoothstep(band-.018,band+.040,altitude+shelter);
                    float ledges=smoothstep(.36,.91,n.y)*lerp(.68,1,flutes);
                    float3 powder=lerp(float3(.035,.048,.069),float3(.81,.85,.88),day);
                    powder*=lerp(.70,1.05,saturate(.28+.48*n.y+.28*sunFacing));
                    powder=lerp(powder,_SkyTint.rgb*lerp(.28,.72,day),air*.64);
                    col=lerp(col,powder,rim*ledges*sqrt(cover));
                    snow*=1-smoothstep(38,75,i.world.z);
                    UNITY_BRANCH if(_AlpineLight.w>.5 && i.world.z>62){
                        float3 needle=tex2D(_ForestCanopy,forestUV/11.3+float2(.12,.34)).rgb;
                        float3 lofty=SummitColor(i.world,leaf*.704+needle*.296,smoothstep(85,192,i.world.z));
                        float fit=smoothstep(70,111,i.world.z);
                        col=lerp(col,lofty,fit);
                    }
                    UNITY_BRANCH if(i.world.z>60 && i.world.z<110 && abs(i.world.x)<99.8){
                        float2 plots=tex2D(_TerraceShade,(i.world.xz+float2(100,-60))/float2(200,50)).rg;
                        float grass=plots.y*smoothstep(60,64,i.world.z)*(1-smoothstep(106,110,i.world.z));
                        float3 soil=lerp(fieldMix,field,.25)*relief*lerp(.11,1.12,day);
                        soil=lerp(soil,powder,.45*cover);
                        col=lerp(col,soil,grass*.71)*lerp(1,plots.x,.88);
                    }
                }
                col=lerp(col,lerp(float3(.15,.21,.27),float3(.78,.85,.88),day),snow*.85*lerp(.035,1,day));


                if(_Glazing>.5)
                {
                    float right=step(_Pane.x,i.world.x);
                    float center=_Pane.x+lerp(-.22,.19,right)*_Pane.y;
                    float2 uv=saturate(float2((i.world.x-center)/(lerp(.28,.22,right)*_Pane.y)+.5,(i.world.y-1.46)/1.13+.5));
                    if(abs(n.x)>.65) uv=saturate(i.uv);
                    float pane=fmod(_Pane.z+right,4);
                    float2 tile=float2(fmod(pane,2),1-floor(pane*.5));
                    float3 glass=tex2Dbias(_MainTex,float4((tile+lerp(.022,.978,uv))*.5,0,.8)).rgb;
                    float litRoom=lerp(.46,.70,fmod(pane,2));
                    col=glass*lerp(float3(1.42,.97,.58)*litRoom,float3(.95,1.0,1.04),day);
                    float edge=pow(1-saturate(dot(normalize(_WorldSpaceCameraPos-i.world),n)),3);
                    col=lerp(col,_SkyTint.rgb,.075+edge*.32);
                }
                if((_Mountain<.5||i.world.z<71.5) && _Glazing<.5){
                    half2 block=LaneSky(i.world,n);
                    col*=LaneAmbient(block);
                }
                if (_Mountain < .5) { UNITY_APPLY_FOG(i.fogCoord,col); }
                return fixed4(col,1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
    Fallback "Diffuse"
}
