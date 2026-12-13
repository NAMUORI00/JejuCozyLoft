Shader "JejuCozyLoft/JejuCinemaSea"
{
    Properties
    {
        [NoScaleOffset] _Relief ("Baked shore heights", 2D) = "black" {}
        _Passage ("Ship position and heading",Vector) = (0,0,0,0)
        _ReefDistance ("Shoreline clearance", 2D) = "white" {}
        [NoScaleOffset] _SlopeField ("Windward wave spectrum",2D)="gray"{}
        _DeepColor ("Deep Sea Color", Color) = (0.04, 0.12, 0.22, 1)
        _ShallowColor ("Shallow Horizon Color", Color) = (0.14, 0.34, 0.46, 1)
        _SkyTint ("Sky Reflection Tint", Color) = (0.76, 0.56, 0.42, 1)
        _Wetness ("Storm Chop", Range(0, 1)) = 0
        [HideInInspector] _CrownGust ("Wind and clock", Vector) = (0,0,0,0)
        _SnowAmount ("Winter Mist", Range(0, 1)) = 0
        _RainIntensity ("Rain Ripples", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _ReefDistance;
            fixed4 _DeepColor;
            fixed4 _ShallowColor;
            fixed4 _SkyTint;
            float _Wetness;
            float4 _CrownGust;
            float _SnowAmount;
            float _RainIntensity;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                UNITY_FOG_COORDS(1)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            #include "JejuSeaDetail.cginc"
            #include "SeaLens.cginc"
            #include "TideSparkle.cginc"
            #include "JejuChannel.cginc"

            // Rounded footprint of a moored hull. The three boats are part of
            // the static neighbourhood mesh, metres in Unity XZ.
            float HullDistance(float2 p, float2 centre, float2 axis)
            {
                float2 v = p-centre;
                float2 q = abs(float2(dot(v,axis),dot(v,float2(-axis.y,axis.x))));
                return length(max(q-float2(1.32,.34),0))-.24;
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 wp = mul(unity_ObjectToWorld, v.vertex);
                wp.y += SeaSwell(wp.xz, _Time.y);
                o.worldPos = wp.xyz;
                o.pos = mul(UNITY_MATRIX_VP, wp);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 wp = i.worldPos;
                float t = _Time.y;
                float3 V = normalize(_WorldSpaceCameraPos - wp);

                float rippleFootprint = max(length(ddx(wp.xz)),length(ddy(wp.xz)));
                float unresolved = smoothstep(.17,1.65,rippleFootprint);
                float wind = saturate(_CrownGust.x);
                SeaSurface surf = SeaDetail(wp.xz,t,rippleFootprint,wind);
                WaterLens pond=ReadSeaLens(wp.xz,surf.normal.xz,t,wind);
                float3 N=normalize(surf.normal+float3(pond.slope.x,0,pond.slope.y));
                float hC = surf.height;
                float glimmer = smoothstep(.37,.72,surf.grain + N.z*.72);
                float chopLight = lerp(.16+.84*glimmer,.50,unresolved);
                float2 longUV = float2(dot(wp.xz,float2(.13,.042)),dot(wp.xz,float2(-.024,.26)));
                float reach = vnoise(longUV+float2(t*.091,t*-.22));
                float wavelets = smoothstep(.30,.76,reach+.68*N.z+.34*(surf.grain-.5));
                float horizonMask = smoothstep(.012,.13,rippleFootprint)*(1-smoothstep(1.3,5,rippleFootprint));

                // Day/Sunset/Night adaptive water luminance driven by active ambient & directional light
                float3 amb = max(UNITY_LIGHTMODEL_AMBIENT.rgb, float3(0.04, 0.06, 0.10));
                float3 sunCol = _LightColor0.rgb;
                float sunLum = dot(sunCol, float3(0.299, 0.587, 0.114));
                float ambLum = dot(amb, float3(0.299, 0.587, 0.114));
                float dayFactor = saturate(sunLum * 0.72 + ambLum * 0.65);

                // Distance from shore (Unity Z matches Blender +Y coastal shore around Z = 36.5)
                float shoreDist = max(0.0, abs(wp.z) - 36.2);
                float shallowMask = 1.0 - saturate(shoreDist / 28.0);

                float ndotv = saturate(dot(N, V));
                float fresnel = pow(1.0 - ndotv, 3.4);
                float3 skyReflect = lerp(amb * 1.15, _SkyTint.rgb * (0.65 + 0.45 * dayFactor), 0.78);

                float3 deepCol = _DeepColor.rgb * (0.28 + dayFactor * 0.92);
                float3 shalCol = _ShallowColor.rgb * (0.30 + dayFactor * 0.92);
                float3 waterCol = lerp(deepCol, shalCol, saturate(shallowMask * 0.72 + fresnel * 0.35));
                waterCol = lerp(waterCol, skyReflect, saturate(fresnel * 0.80 + 0.12));

                // Subtle organic elongated wave ribbon shading (no circular blobs)
                float swellRibbon = smoothstep(0.56, 0.82, hC) * (0.045 + _Wetness * 0.055);
                waterCol += (amb * 0.85 + sunCol * 0.35) * swellRibbon * (1.0-unresolved*.86);

                // Blue-green shallows, with blue sky overhead and a brighter reflected horizon.
                float3 R = reflect(-V,N);
                float exposure = saturate(.11+dayFactor);
                float overcast = saturate(_RainIntensity+.8*_SnowAmount);
                float shelf = vnoise(wp.xz*.19+float2(2,7));
                float3 shallows = lerp(float3(.008,.046,.099),float3(.010,.200,.182),
                                      shallowMask*(.41+.59*shelf))*(.25+.92*exposure);
                float3 zenith = skyReflect*lerp(float3(.20,.43,.76),float3(.49,.58,.65),overcast);
                float3 reflected = lerp(skyReflect,zenith,smoothstep(.02,.79,R.y));
                float3 body = lerp(waterCol,shallows,.64-.31*overcast);
                body *= .70+.42*hC+.18*surf.grain;
                waterCol = lerp(body,reflected,.10+.69*fresnel);
                // Offshore crossings modulate reflected light, not the base albedo.
                float facets = saturate(.46 + N.z*2.65 + (surf.grain-.5)*.86);
                waterCol *= lerp(.77,1.19,facets);
                // A modest colour shift in daylight keeps distant wavelets quiet.
                waterCol *= lerp(float3(1,1,1),float3(.85,1.045,1.065),saturate(sunLum*1.6)*(1-overcast));
                float crestLight = smoothstep(.78,.99,facets)*smoothstep(.4,.76,hC);
                waterCol += skyReflect*crestLight*(.29-.18*overcast);
                float shoal = (1-overcast)*exposure*shallowMask;
                waterCol += float3(.0,.068,.068)*shoal*facets;

                // Reflected hulls darken the waterline and break into streaks
                // below it. Only evaluate in the mooring basin.
                float hullFoam = 0;
                UNITY_BRANCH if (abs(wp.x+11)<8 && abs(wp.z+49)<5)
                {
                    float2 xz = wp.xz + N.xz*.48;
                    float hull = min(HullDistance(xz,float2(-7.5,-49),float2(.990,-.139)),
                                 min(HullDistance(xz,float2(-11.2,-50.4),float2(.978,-.208)),
                                     HullDistance(xz,float2(-14.2,-48.2),float2(.927,-.375))));
                    float contactShadow = 1-smoothstep(-.08,.65+.42*surf.grain,hull);
                    waterCol *= 1-.70*contactShadow;
                    hullFoam = (1-smoothstep(.0,.17,abs(hull)))*.26*glimmer;
                }

                // The L-shaped walkway runs from the slipway to the lighthouse.
                float2 elbow = float2(-1.82,-55.79);
                float2 run = float2(-16.5,-53.45)-elbow;
                float2 arm = float2(1.96,-40.34)-elbow;
                float2 rel = wp.xz-elbow;
                float2 toRun = rel-run*saturate(dot(rel,run)/dot(run,run));
                float2 toArm = rel-arm*saturate(dot(rel,arm)/dot(arm,arm));
                float bwDist = max(0,sqrt(min(dot(toRun,toRun),dot(toArm,toArm)))-1.20);
                float wash = saturate(.53+.56*sin(t*1.33 - bwDist*2.60 + wp.x*.44 + hC*3));
                float lace = smoothstep(.29,.73,surf.grain + .26*(shelf-.5) + .24*N.z);
                float runup = .11 + (.35 + .60*_Wetness)*wash + .32*lace;
                float contact = 1-smoothstep(.0,runup,bwDist);
                float retreat = 1-smoothstep(.08,.94+_Wetness,bwDist);
                float bwFoam = (contact*.68 + retreat*.40*wash)*(.09+.91*lace);
                waterCol *= 1-.53*exp2(-bwDist*1.30)*(.64+.7*surf.grain);
                float waveWarp = (hC-.5)*2.6 + sin(wp.x*.18+t*.31)*.84;
                float band = sin((shoreDist+waveWarp)*1.07+t*1.16);
                float surfZone = 1-smoothstep(1,10.5,shoreDist);
                float surfBand = smoothstep(.78,.99,band)*surfZone*(.14+.71*lace);
                float shoreKiss = (1-smoothstep(.06,1.85,shoreDist))*lace;
                float whitecaps = smoothstep(.60,.82,hC)*lace*wind*wind;
                float foamMask = saturate(surfBand+shoreKiss+bwFoam+hullFoam+.57*whitecaps)*(1-unresolved);

                float3 foamTint = lerp(amb * 1.45 + float3(0.24, 0.32, 0.42), float3(0.92, 0.94, 0.96), dayFactor);
                waterCol = lerp(waterCol, foamTint, foamMask * (0.58 + _Wetness * 0.22));

                // Shimmering sunset / moonlit specular highlight highway on wave facets
                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float3 H = normalize(L + V);
                float specSharp = pow(saturate(dot(N, H)), 131.0) * .98;
                float specSoft = pow(saturate(dot(N, H)), 25.0) * .30;
                float3 specCol = sunCol * (specSharp + specSoft) * (1.0 - _Wetness * 0.45);

                // Winter mist veil during snow
                float3 col = waterCol + specCol*(.35+1.12*chopLight);
                // The lantern at the head of the breakwater, seen across the harbour.
                float night = 1-smoothstep(.28,.56,_SkyTint.b);
                float beacon = SeaLight(wp.xz,float2(-16.5,-54),.31,.098,.152,
                    smoothstep(.29,.75,surf.grain + N.z + .47*(hC-.5)));
                col += float3(.91,.56,.23)*beacon*(.022+.43*night)*(1-.85*overcast);
                float mist = (1-exp2(-.008*length(wp.xz-_WorldSpaceCameraPos.xz)))*overcast;
                col = lerp(col,_SkyTint.rgb*.71,.39*mist);
                // A thin stripe of broken water on gusty crests, with a
                // low-frequency fallback beyond the resolution of the ripple field.
                col *= 1 + horizonMask*(wavelets-.5)*(.34+.23*wind);
                float tips = smoothstep(.69,.96,surf.grain+.52*N.z)*smoothstep(.55,.79,hC);
                col += foamTint*tips*(.019+.27*wind*wind)*(1-unresolved);
                col += float3(.104,.145,.174)*surf.rain*(.72+dayFactor);
                col = lerp(col, col * 0.82 + amb * 0.55 + float3(0.10, 0.14, 0.18), _SnowAmount * 0.35);

                // Measured waterline of the basalt shelves. Filter out high wave frequencies offshore.
                float2 atlas=(wp.xz+float2(176,193))/float2(352,176);
                float shelfDistance=tex2D(_ReefDistance,atlas).r*12;
                float shoreAir=1-smoothstep(.29,1.9,rippleFootprint);
                float reefRoll=sin(t*1.115+shelfDistance*1.91 + hC*2.5 + wp.x*.16+wp.z*.09);
                float lee=smoothstep(53,82,-wp.x)*(1-smoothstep(31,54,-wp.z));
                float swash=(.44+.47*(.5+.5*reefRoll)+.65*wind+.41*_Wetness)*(1-.62*lee);
                float roughness=saturate(.42+surf.grain*.75+N.x*.65);
                float broken=smoothstep(.49,.87,roughness+.13*sin(wp.x*2.1+wp.z*1.6+hC*2.7));
                float tongue=(1-smoothstep(.21,swash+.26*broken,shelfDistance))*(.36+.58*broken);
                float edge=1-smoothstep(.1,3.4,shelfDistance);
                float tideRetreat=edge*smoothstep(.58,1,reefRoll)*(.22+.48*broken);
                float occlusion=1-smoothstep(.44,10.2,shelfDistance-(surf.grain-.5)*1.87);
                float3 bluebase=lerp(float3(.008,.03,.042),float3(.011,.145,.136),dayFactor);
                col=lerp(col,bluebase,.48*occlusion*(1-.23*overcast));
                col=lerp(col,foamTint*(.63+.17*dayFactor),saturate(tongue+tideRetreat)*(.63+.27*shoreAir)*(1-.65*lee));
                // All angular offsets are derived in world space. No screen reflection,
                // hidden camera, or change of direction between eyes.
                ChannelRay ray=ChannelMirror(wp,V,N,surf.grain,hC,rippleFootprint);
                float sun=dayFactor;
                col=ChannelLand(col,ray,sun,overcast);
                UNITY_BRANCH if(abs(wp.x+11)<13 && wp.z> -57 && wp.z< -36){
                    col=ChannelTenders(col,ray,float2(-7.5,-49),float2(.990,-.139),sun,night);
                    col=ChannelTenders(col,ray,float2(-11.2,-50.4),float2(.978,-.208),sun,night);
                    col=ChannelTenders(col,ray,float2(-14.2,-48.2),float2(.927,-.375),sun,night);
                }
                UNITY_BRANCH if(wp.z> -58 && abs(wp.x+16.5)<31){
                    col=ChannelPost(col,ray,float2(-16.5,-54),1.35,8.33,sun,night,wind,1,t);
                }
                UNITY_BRANCH if(wp.z< -91){
                    col=ChannelPost(col,ray,float2(-64,-150),1.56,26.2,sun,night,wind,0,t);
                    col=ChannelPost(col,ray,float2(34,-168),1.56,26.8,sun,night,wind,0,t);
                    UNITY_BRANCH if(abs(_Passage.w)>.001){
                        col=ChannelWake(col,ray,sun,hC,t,foamTint);
                    }
                }
                // The glancing light on a capillary wave is cooler than foam.
                float capillary=smoothstep(.13,.39,dot(N.xz,float2(-.92,.59))+.155*(surf.grain-.5));
                col+=skyReflect*capillary*sun*(.109+.135*wind)*(1-unresolved);
                float inshore=max(shallowMask,1-smoothstep(2,12,shelfDistance));
                col=BrokenLight(col,pond,N,V,sun,overcast,inshore,L.xz,wind);
                float bioHour=frac((_Time.y+_CrownGust.y)/64.0)*6.2831853;
                float bloomLine=max(occlusion,1-smoothstep(.76,6.3,abs(wp.x-.73)+.52*abs(wp.z+49.4)));
                col=BackOfShoal(col,wp.xz,V,N.xz,surf.grain,float2(5.274,-49.379),float2(.29237,-.95630),
                    _RainIntensity,night,wind,rippleFootprint,bioHour);
                col+=AgitatedLight(wp.xz,N.xz,surf.grain,hC,foamMask+tideRetreat,bloomLine,V.y,
                    night,_Wetness,wind,_RainIntensity,_SnowAmount,rippleFootprint,bioHour);
                // Compress high values without dimming the warm afternoon colour.
                half peak=max(col.r,max(col.g,col.b));
                half extra=max(0,peak-.68h);
                col*=min(1.0h,(.68h+extra/(1+3.1h*extra))/max(.001h,peak));
                fixed4 outCol = fixed4(col, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, outCol);
                return outCol;
            }
            ENDCG
        }
    }
    FallBack "Mobile/Diffuse"
}
