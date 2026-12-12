Shader "Jeju/InlandEvergreens"
{
    Properties
    {
        [NoScaleOffset] _Survey("Mountain relief",2D)="gray"{}
        [HideInInspector] _LandChart("Survey projection",Vector)=(0,0,0,0)
        [HideInInspector] _RidgeClimate("Time and sky",Vector)=(0,0,0,1)
        [HideInInspector] _AlpineLight("Raking light",Vector)=(.6,.7,-.4,0)
        [HideInInspector] _RidgeWater("Moisture",Vector)=(0,0,0,0)
        [HideInInspector] _CrownCycle("Seasons",Vector)=(0,1,0,0)
        _Seasons ("Spring summer autumn winter",Vector)=(0,1,0,0)
        _MainTex ("Evergreen cutouts", 2D) = "white" {}
        _SkyTint ("Horizon", Color) = (.55,.66,.8,1)
        _RainIntensity ("Rain", Range(0,1)) = 0
        _Wetness ("Wetness", Range(0,1)) = 0
        _SnowAmount ("Snow", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "Summit.cginc"
            sampler2D _MainTex;
            half4 _SkyTint,_Seasons;
            half _Wetness, _SnowAmount, _RainIntensity;
            struct Vertex { float4 vertex:POSITION; float2 uv:TEXCOORD0; float2 vein:TEXCOORD1; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD2; float2 vein:TEXCOORD3; half4 petal:COLOR; UNITY_FOG_COORDS(1) UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Vertex v)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.petal=v.color; o.vein=v.vein;
                if (v.uv.x>1.5) {
                    float bend=sin(dot(o.world.xz,float2(.71,.39))+_Time.y*1.9);
                    v.vertex.xz+=float2(.010,.005)*bend*v.uv.y;
                }
                o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; UNITY_TRANSFER_FOG(o,o.pos); return o;
            }
            fixed4 frag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                half light=max(dot(_SkyTint.rgb,half3(.21,.72,.07)),.64*dot(_LightColor0.rgb,half3(.21,.72,.07)));
                half day=smoothstep(.035,.64,light);
                half3 ambient=lerp(half3(.13,.17,.22),half3(1.08,1.10,1.04),day);
                if(i.uv.x>1.5) {
                    // Retain woody, arching stems in winter. A seed per leaf or
                    // flower head prevents individual triangles from blinking.
                    half view=length(UnityWorldSpaceViewDir(i.world));
                    half nearPlant=1-smoothstep(1.82,6.2,view);
                    half blossom=step(2.9,i.uv.x);
                    half stem=(1-blossom)*step(2.445,i.uv.x);
                    half winter=saturate(_Seasons.w*.91+_SnowAmount*.441);
                    half autumn=saturate(_Seasons.z);
                    half fold=abs(i.vein.x);
                    half denominator=max(.019,fwidth(i.vein.x));
                    half mainVein=1-smoothstep(.019,.062+denominator,fold);
                    half phase=frac(i.vein.y*4.12-fold*.69+fold*fold*.267);
                    half runs=1-smoothstep(.019,.093+denominator,abs(phase-.5));
                    half veinMask=(1-smoothstep(.075,.4,denominator))*(.12*mainVein+.066*runs*(1-fold*.641));
                    half height=saturate(i.uv.y);
                    half3 base=i.petal.rgb;
                    if(blossom>.5){
                        half centre=1-smoothstep(.003,.155+denominator*.26,i.uv.x-3);
                        half petal=smoothstep(.05,.58,i.uv.x-3)*(1-smoothstep(.62,1,i.uv.x-3));
                        base=lerp(base,half3(.899,.711,.296),centre*.344*nearPlant);
                        base=lerp(base,base*half3(.96,.81,.627)+half3(.114,.082,.044),autumn);
                        base*=.946+.145*nearPlant*petal;
                    }else if(stem<.5){
                        half late=saturate(autumn*(.482+.572*i.petal.a));
                        base*=1+veinMask*nearPlant-.033*fold;
                        base=lerp(base,base*half3(1.188,1.042,.934),_Seasons.x);
                        base=lerp(base,base*half3(1.381,.738,.482)+half3(.093,.031,.006),late);
                    }
                    half shed=saturate(winter*(.799+.305*blossom)+autumn*(.108+.276*blossom));
                    clip(stem+1.015-shed-i.petal.a);
                    half3 border=base*ambient*(1-.176*_Wetness);
                    border=lerp(border,ambient*half3(.125,.196,.116),(.18-.145*blossom)*(1-nearPlant));
                    half snow=saturate(_SnowAmount*1.15)*smoothstep(.292,.933,height);
                    border=lerp(border,half3(.606,.703,.766)*ambient,snow*(1-.872*stem));
                    UNITY_APPLY_FOG(i.fogCoord,border);
                    return half4(border,1);
                }
                half4 tex=tex2D(_MainTex,i.uv); clip(tex.a-.42);
                // Individually tinted windbreak crowns. The tree line thins before the salt-wet shelves.
                UNITY_BRANCH if(i.world.z < -32 && i.petal.b<.92){
                    float distanceToEye=length(UnityWorldSpaceViewDir(i.world));
                    float foliage=saturate(dot(tex.rgb,half3(.22,.68,.10))*4.5);
                    float tuft=smoothstep(.09,.92,i.uv.y);
                    float slope=saturate(.36*i.petal.r+.52*i.petal.g+.44*(i.petal.b-.5));
                    half3 dark=lerp(half3(.012,.039,.034),half3(.035,.054,.014),slope);
                    half3 lightLeaf=lerp(half3(.059,.128,.084),half3(.189,.259,.063),slope);
                    float broad=step(.5,i.uv.x);
                    float leafing=broad*smoothstep(.31,.87,i.petal.a)*tuft;
                    lightLeaf=lerp(lightLeaf,half3(.352,.187,.094),leafing*_Seasons.z);
                    lightLeaf=lerp(lightLeaf,half3(.314,.287,.142),leafing*_Seasons.x*.6);
                    half3 canopy=lerp(dark,lightLeaf,saturate(.19*tuft+.94*foliage));
                    canopy*=lerp(.52,1.21,tuft)*(.76+.36*i.petal.b)*(1-.22*_Wetness-.29*leafing*_Seasons.w);
                    canopy=lerp(canopy,half3(.58,.66,.69),_SnowAmount*smoothstep(.48,.95,i.uv.y)*.85);
                    canopy*=lerp(half3(.069,.108,.16),half3(.94,1.04,.95),day);
                    float haze=1-exp2(-distanceToEye*(.0024+.0048*_RainIntensity+.0034*_SnowAmount));
                    canopy=lerp(canopy,lerp(half3(.015,.03,.062),_SkyTint.rgb*half3(.51,.62,.69),day),haze*.72);
                    UNITY_APPLY_FOG(i.fogCoord,canopy);
                    return half4(canopy,1);
                }
                half surface=saturate(dot(tex.rgb,half3(.22,.66,.12))*2.8);
                half3 leaf=lerp(tex.rgb*(1-.13*_Wetness),lerp(tex.rgb,half3(.72,.78,.82),surface),_SnowAmount*.57);
                // Distant crowns pick up the same ambient green and air light as the slope below them.
                float district=smoothstep(.24,.78,.5+.24*sin(i.world.x*.217+i.world.z*.12)+.26*cos(i.world.z*.34-i.world.x*.082));
                float deciduous=smoothstep(.48,.52,i.uv.x)*district;
                float tip=smoothstep(.22,.72,i.uv.y);
                float evergreen=1-deciduous;
                leaf*=lerp(half3(1,1,1),half3(.73,.92,.97),evergreen*.75);
                float island=1-smoothstep(-61,-27,i.world.z);
                float windbreak=.5+.5*sin(i.world.x*.62+i.world.z*.31);
                leaf*=lerp(half3(1,1,1),half3(.47,.64,.61)+.19*windbreak,island);
                float seasonal=deciduous*tip*(1-_SnowAmount);
                float glow=dot(leaf,half3(.25,.67,.08));
                leaf=lerp(leaf,half3(.69,.80,.32)*(.18+glow),seasonal*_Seasons.x*.66);
                leaf=lerp(leaf,lerp(half3(.54,.123,.036),half3(.87,.49,.08),district)*(.26+glow),seasonal*_Seasons.z*.91);
                leaf=lerp(leaf,half3(.89,.558,.49)*(.20+glow),seasonal*_Seasons.x*island*smoothstep(.68,.97,windbreak)*.77);
                leaf*=1-.42*deciduous*_Seasons.w;
                half distanceBlend=smoothstep(48,85,i.world.z);
                half3 farLeaf=(half3(.078,.123,.085)+leaf*.56)*ambient;
                half3 rgb=lerp(leaf*ambient,farLeaf,distanceBlend);
                // Broad patches vary across the intersecting cards. Shade the roots,
                // leaving sunlit crowns and progressively cooler distant foliage.
                float patch=.5+.5*sin(dot(i.world.xz,float2(.36,.49))+i.world.y*.54);
                half crown=smoothstep(.14,.86,i.uv.y);
                rgb*=lerp(half3(.44,.62,.61),half3(.97,1.07,.90),crown)*lerp(.83,1.12,patch);
                rgb+=day*crown*patch*half3(.032,.023,.008)*(1-_SnowAmount);
                half depth=smoothstep(13,92,length(i.world.xz))*day;
                rgb=lerp(rgb,_SkyTint.rgb*half3(.55,.69,.79),depth*(.23+.15*_Wetness));
                UNITY_APPLY_FOG(i.fogCoord,rgb);
                UNITY_BRANCH if(i.world.z>71 && _AlpineLight.w>.5){
                    float3 hill=SummitColor(i.world,tex.rgb,smoothstep(85,192,i.world.z));
                    float topcover=saturate(.25*crown+.36*_RidgeWater.x+.29*tex.g);
                    float modulation=.80+.213*topcover+.162*crown+.055*patch;
                    rgb=lerp(rgb,hill*modulation,smoothstep(72,115,i.world.z));
                } return half4(rgb,1);
            }
            ENDCG
        }
    }
}

