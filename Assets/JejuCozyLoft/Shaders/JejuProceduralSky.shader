Shader "Custom/JejuProceduralSky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.18, 0.44, 0.80, 1)
        _HorizonColor ("Horizon Color", Color) = (0.76, 0.88, 0.96, 1)
        _GroundColor ("Ground Color", Color) = (0.18, 0.20, 0.22, 1)
        _SunDir ("Sun Direction", Vector) = (-0.25, 0.42, 0.85, 0)
        _SunColor ("Sun Color", Color) = (1.0, 0.88, 0.68, 1)
        _SunSize ("Sun Size", Range(0.01, 0.25)) = 0.048
        _HorizonGlow ("Horizon Glow", Range(0, 2)) = 0.55
        _MarinePhase ("Night sky phase", Float) = 0
        _StarIntensity ("Star Intensity", Range(0, 1)) = 0.0
        _CloudTint ("Cloud Sunlit Tint", Color) = (1.0, 0.96, 0.92, 1)
        _CloudShadowTint ("Cloud Shadow Tint", Color) = (0.64, 0.72, 0.84, 1)
        _CloudFlow ("Coastal air flow", Vector) = (0,1,0,1)
        _CoastalSky ("Rainbow, stratus, offshore bank, sheet lightning", Vector) = (0,0,0,0)
        _DistantLightning ("Distant cloud illumination", Range(0,0.25)) = 0
        _CloudCoverage ("Cloud Coverage", Range(0, 1)) = 0.42
        [NoScaleOffset] _SunsetTex ("Sunset Panoramic", 2D) = "black" {}
        [NoScaleOffset] _StarryTex ("Starry Panoramic", 2D) = "black" {}
        [NoScaleOffset] _RainyTex ("Rainy Panoramic", 2D) = "black" {}
        _SunsetWeight ("Sunset Blend", Range(0, 1)) = 0.0
        _NightWeight ("Night Blend", Range(0, 1)) = 0.0
        _OvercastWeight ("Weather Overcast", Range(0, 1)) = 0.0
        _SnowTint ("Snow Overcast Tint", Range(0, 1)) = 0.0
        _SkyRotation ("Sky Rotation", Range(0, 1)) = 0.5
        _Exposure ("Sky Exposure", Range(0.2, 1.6)) = 0.90
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _ZenithColor;
            fixed4 _HorizonColor;
            fixed4 _GroundColor;
            float4 _SunDir;
            fixed4 _SunColor;
            half _SunSize;
            half _HorizonGlow;
            half _StarIntensity;
            fixed4 _CloudTint;
            fixed4 _CloudShadowTint;
            half _CloudCoverage;
            float4 _CloudFlow;
            half _DistantLightning;
            float4 _CoastalSky;
            sampler2D _SunsetTex;
            sampler2D _StarryTex;
            sampler2D _RainyTex;
            half _SunsetWeight;
            half _NightWeight;
            half _OvercastWeight;
            half _SnowTint;
            half _SkyRotation;
            half _Exposure;

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float hash31(float3 p)
            {
                p = frac(p * float3(443.897, 441.423, 437.195));
                p += dot(p, p.yzx + 19.19);
                return frac((p.x + p.y) * p.z);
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

            float fbm4(float2 p)
            {
                float s = 0.0;
                float a = 0.5;
                float2x2 rot = float2x2(0.80, -0.60, 0.60, 0.80);
                for (int k = 0; k < 4; k++)
                {
                    s += a * vnoise(p);
                    p = mul(rot, p) * 2.05 + float2(17.3, 9.7);
                    a *= 0.5;
                }
                return s;
            }

            // A small blue open cluster in a quieter part of the sky. Angular pixel
            // coverage keeps the same stars visible in both eyes at different resolutions.
            float clusterStar(float2 p,float2 centre,float radius,float aa)
            {
                float2 delta=p-centre;
                float width=max(radius,aa);
                float r2=dot(delta,delta)/(width*width);
                float area=saturate(radius*radius/(width*width));
                return area*(exp2(-1.8*r2)+.075*exp2(-.10*r2));
            }

            // Zenith-centred stereographic map. Each eye samples the same set of
            // celestial directions. Angular filtering conserves light as each star
            // passes through fractional pixel coverage without a screen-space dither.
            float3 islandStars(float3 d,float spacing,float radius,float phase,float footprint,float field){
                float density=1+d.y;
                float2 cell=d.xz*(spacing/density)+phase;
                float3 r=frac(floor(cell).xyx*float3(.1093,.1251,.1321)+float3(phase,.28,.59));
                r+=dot(r,r.zxy+21.77);
                float3 seed=frac((r.xxy+r.yzz)*r.zyx);
                float2 delta=(frac(cell)-lerp(.18,.82,seed.xy))*(density/spacing);
                float u=frac(seed.x*13.37+seed.y*57.2);
                float mass=u*u;mass*=mass;mass*=mass;
                float size=radius*(.482+.826*mass);
                float area=size*size;
                float width=area+.47*footprint*footprint;
                float rr=dot(delta,delta)/width;
                float rare=step(.903,u);
                float fill=saturate(.182*density*density+.24*field);
                float energy=step(seed.z,fill)*area/width;
                float starProfile=exp2(-1.81*rr)+(.012+.029*rare)*exp2(-.105*rr);
                float spectrum=frac(seed.x*6.33+seed.y*3.46);
                float3 tint=lerp(float3(.498,.673,.998),float3(1,.767,.478),smoothstep(.39,.95,spectrum));
                return tint*starProfile*energy*(.161+.741*mass);
            }
            float _MarinePhase;
            #include "JejuMeteors.cginc"

            half3 HarbourNight(half3 rgb, half night)
            {
                rgb = max(rgb, 0.0h);
                half luma = dot(rgb, half3(.2126h, .7152h, .0722h));
                half mid = smoothstep(.035h, .43h, luma);
                half toe = 1.0h - smoothstep(.008h, .15h, luma);
                rgb *= lerp(.91h, 1.085h, mid) + toe * lerp(.12h, .40h, night);
                // A single gain preserves the hue of the solar disc, gold reflections and violet aurora.
                half peak = max(max(rgb.r, rgb.g), rgb.b);
                half excess = max(peak - .68h, 0.0h);
                half shoulder = .68h + excess / (1.0h + 3.125h * excess);
                return rgb * min(1.0h, shoulder / max(peak, .001h));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir);
                float y = d.y;

                // 1. Base Procedural Sky Gradient + Atmospheric Mie Sun Scattering
                float upT = saturate(pow(max(y, 0.0), 0.52));
                fixed3 daySky = lerp(_HorizonColor.rgb, _ZenithColor.rgb, upT);
                float downT = saturate(-y * 3.0);
                daySky = lerp(daySky, _GroundColor.rgb, step(y, 0.0) * downT);

                float hGlow = exp(-abs(y) * 7.5) * _HorizonGlow;
                daySky += _HorizonColor.rgb * hGlow * 0.34;

                float3 sdir = normalize(_SunDir.xyz);
                float sunDot = max(dot(d, sdir), 0.0);
                float noon = smoothstep(.13,.68,sdir.y)*(1-saturate(_SunsetWeight+_NightWeight))*(1-_OvercastWeight);
                float mieHalo = (pow(sunDot, 16.0) * .42 + pow(sunDot, 5.0) * .14)*(1-.25*noon);
                daySky += _SunColor.rgb * mieHalo * smoothstep(-0.10, 0.12, y);

                float skyTransmission = 1;
                float cloudMass = .42;
                float silverEdge = 0;
                float highCloud = 0;
                // 2. Animated 4-Octave FBM Cumulus + High Cirrus Clouds (Sunlit Rim + Shaded Base)
                if (y > 0.005 && _CloudCoverage > 0.01)
                {
                    float2 cuv = d.xz / (y + 0.19);
                    // Stretch the upper sheet across the lower deck. Reuse the upper
                    // noise to erode the lower edges instead of adding another FBM.
                    float cirrus = fbm4(float2(cuv.x*2.9,cuv.y*1.18)-_CloudFlow.zw);
                    float2 baseUV = cuv*.87 + _CloudFlow.xy + (cirrus-.45)*float2(.38,.21);
                    float cumulus = fbm4(baseUV);
                    float rimSample = fbm4(baseUV + sdir.xz*.105);
                    float fine = vnoise(cuv*float2(12.7,17.3) + _CloudFlow.xy*14.6);
                    cumulus += (fine-.5)*.066 + (cirrus-.46)*.14;
                    cloudMass = lerp(.42,cumulus,smoothstep(.005,.062,y));
                    highCloud = (cirrus-.46)*smoothstep(.005,.1,y);
                    silverEdge = saturate((cumulus-rimSample)*3.4)*smoothstep(.005,.07,y);

                    float thLow = 0.62 - _CloudCoverage * 0.38;
                    float cMask = smoothstep(thLow, thLow + 0.24, cumulus);
                    float wispMask = smoothstep(0.56, 0.84, cirrus) * 0.55;
                    float totalCloud = saturate(max(cMask, wispMask)) * smoothstep(0.005, 0.12, y) * (1.0 - smoothstep(0.65, 1.0, y)*0.65);

                    float litFactor = saturate(0.45 + (cumulus - rimSample) * 3.2 + sunDot * 0.35);
                    fixed3 cloudCol = lerp(_CloudShadowTint.rgb, _CloudTint.rgb, litFactor);
                    float rim = 4*cMask*(1-cMask)*silverEdge;
                    cloudCol *= .75+.36*litFactor;
                    half twilightRim = saturate(_SunsetWeight)*(1-_OvercastWeight);
                    cloudCol = lerp(cloudCol,cloudCol*half3(1.12,.80,.86)
                               + half3(.32,.091,.025)*rim,twilightRim);
                    cloudCol += _SunColor.rgb*rim*(.16+.45*mieHalo);
                    cloudCol *= lerp(1.0, .085, saturate(_NightWeight));
                    skyTransmission=1-.96*totalCloud;
                    daySky = lerp(daySky, cloudCol, totalCloud * 0.82);
                }

                // Spherical atmosphere sampled from the normalized view ray in both eyes.
                // Remove the photographic horizon bands that cut across the modeled terrain.
                float haze = exp(-max(y,0) * 6.0);
                float twilight = saturate(_SunsetWeight);
                fixed3 clearSky = daySky + fixed3(.16,.055,.018) * twilight * haze * (.35+.65*pow(sunDot,4));
                // Rolling stratocumulus below the upper cloud deck. A continuous
                // direction field avoids a longitude seam and stays fixed in stereo.
                half3 colRainy = half3(.35,.43,.52);

                UNITY_BRANCH if (_OvercastWeight > .001)
                {
                    float2 lowUV = d.xz/(max(y,0)+.29)*1.61 + _CloudFlow.xy*1.26;
                    float low = fbm4(lowUV + (cloudMass-.42)*.42);
                    float mass = smoothstep(.23,.70,low*.62+cloudMass*.38+.2*highCloud);
                    float opening = 1-smoothstep(.12,.60,mass);
                    float2 veilUV = d.xz*float2(14,19) + d.y*float2(1.9,2.7) + _CloudFlow.xy;
                    float fall = .72*vnoise(veilUV) + .28*vnoise(veilUV*4.7);
                    float rainVeil = smoothstep(.24,.76,low+.50*(fall-.5))
                             * smoothstep(-.015,.055,y)*(1-smoothstep(.10,.35,y));
                    half3 lowLight = lerp(half3(.43,.55,.65),half3(.13,.19,.28),upT);
                    colRainy = lowLight * (.95-.59*mass+.18*silverEdge);
                    colRainy += half3(.10,.128,.15)*opening*(.46+mieHalo);
                    colRainy += half3(.086,.105,.124)*rainVeil;
                    colRainy *= 1-.20*mass*smoothstep(.65,1,_OvercastWeight);
                    colRainy *= lerp(1.0,.72,_NightWeight);
                }
                // Subtle Live Sun / Moon Disc + Extra Sparkle Stars Over Clear Skies
                float clearVis = 1.0 - saturate(_OvercastWeight * 0.92);
                float disc = smoothstep(1.0 - _SunSize * 0.08, 1.0 - _SunSize * 0.02, sunDot);
                // A gibbous moon with shaded maria and a soft terminator, fixed on the sky sphere.
                float lunar = 0;
                if (_NightWeight > .01 && sunDot > .998) {
                    float3 east=normalize(cross(float3(0,1,0),sdir));
                    float radius=sqrt(max(.00002,2*_SunSize*.0095));
                    float2 uv=float2(dot(d,east),dot(d,cross(sdir,east)))/radius;
                    float r2=dot(uv,uv);
                    float limb=1-smoothstep(1-fwidth(r2),1+fwidth(r2),r2);
                    float relief=vnoise(uv*4.1+13)*.68+vnoise(uv*11.2+4)*.32;
                    float maria=smoothstep(.31,.63,relief+.1*uv.y);
                    float lit=saturate(dot(float3(uv,sqrt(saturate(1-r2))),normalize(float3(-.46,.18,.87))));
                    lunar=limb*(.12+.88*smoothstep(-.015,.69,lit))*(.53+.47*maria);
                }
                // Retain the loft's daylight exposure and the original warm sunset.
                float lunarVisibility=lerp(.08,1.0,skyTransmission);
                float celestialDisc=lerp(disc,lunar*lunarVisibility,_NightWeight);
                float halo=lerp(.28-.10*noon,.092*lunarVisibility,_NightWeight);
                clearSky+=_SunColor.rgb*(celestialDisc*(.85-.33*noon)+pow(sunDot,28.0)*halo)*smoothstep(-.04,.06,y)*clearVis;

                if (y > 0.03 && _StarIntensity > 0.01)
                {
                    float2 polar=float2(atan2(d.x,-d.z)*.159154943+.5,asin(clamp(y,0,1))*.63661977);
                    // Explicit gradients keep the longitude seam from leaking the lowest mip.
                    float2 dx=ddx(polar),dy=ddy(polar);dx.x-=round(dx.x);dy.x-=round(dy.x);
                    // Separate the photograph's low-frequency dust from the light
                    // sources. Keep the original dark lanes, colour and orientation.
                    float3 broad=tex2Dlod(_StarryTex,float4(polar,0,4.19)).rgb;
                    float3 source=tex2Dgrad(_StarryTex,polar,dx,dy).rgb;
                    float3 galaxy=lerp(broad,min(source,broad*1.074+.00024),.594);
                    galaxy=max(0,galaxy-.0046)*float3(.71,.782,.896);
                    float veil=skyTransmission*clearVis*smoothstep(.024,.18,y)*_StarIntensity;
                    // Separate the warm galactic core from its blue outer dust without lifting the empty sky.
                    float dust=dot(galaxy,float3(.22,.68,.10));
                    float dustLane=smoothstep(.010,.095,dust)*(1-smoothstep(.12,.42,dust));
                    float core=pow(saturate(dot(d,normalize(float3(-.08,.41,-1)))),6);
                    galaxy*=lerp(float3(.85,.98,1.13),float3(1.41,1.09,.91),core*dustLane);
                    float angle=clamp(max(length(ddx(d)),length(ddy(d))),.00021,.0075);
                    float bridge=smoothstep(.005,.098,dust);
                    float3 points=islandStars(d,43,.00136,.746,angle,bridge);
                    points+=islandStars(d,94,.000734,.413,angle,bridge)*.93;
                    clearSky+=(galaxy+points*1.58)*veil*(1-.54*pow(sunDot,145));
                    float3 streaks=TideMeteor(d,_MarinePhase,8,9);
                    if(_MarinePhase>=24 && _MarinePhase<48){
                        float peak=_MarinePhase-24;
                        streaks+=TideMeteor(d,peak,2.40,57);
                        streaks+=TideMeteor(d,peak+.20,4.8,81);
                        streaks+=TideMeteor(d,peak+.09,6,105);
                    }
                    float3 axis=normalize(float3(.58,.80,-.62));
                    float alignment=dot(axis,d);
                    if(alignment>.995) {
                        float3 right=normalize(cross(float3(0,1,0),axis));
                        float2 tangent=float2(dot(d,right),dot(d,cross(axis,right)));
                        float aa=clamp(length(fwidth(tangent))*.52,.00025,.004);
                        float stars=clusterStar(tangent,float2(-.022,.006),.00136,aa)
                                   +clusterStar(tangent,float2(-.011,.015),.00106,aa)
                                   +clusterStar(tangent,float2(.004,.006),.00175,aa)
                                   +clusterStar(tangent,float2(.016,-.008),.00129,aa)
                                   +clusterStar(tangent,float2(.021,-.012),.00102,aa)
                                   +clusterStar(tangent,float2(.011,.018),.00084,aa);
                        clearSky+=veil*(float3(.39,.56,.82)*stars+float3(.002,.003,.007)*exp(-dot(tangent,tangent)*1400));
                    }
                    clearSky+=streaks*veil;

                }

                // 4. Rainy / Snowy Overcast Sky Blend (Day/Twilight/Night Luminance Responsive)
                float diurnalDim = lerp(1.05, 0.42, saturate(_NightWeight));
                fixed3 rainSky = colRainy * (_Exposure * 0.82 * diurnalDim);
                // Diffuse winter light fills the darker gaps and whitens the horizon.
                half3 snowSky = (colRainy*half3(.78,.83,.90) + half3(.20,.235,.29)
                               + .078*haze + .035*highCloud) * (_Exposure*.93*diurnalDim);
                fixed3 weatherSky = lerp(rainSky, snowSky, saturate(_SnowTint));

                fixed3 finalSky = lerp(clearSky, weatherSky, saturate(_OvercastWeight));
                float coastalSheet=pow(saturate(dot(d,normalize(float3(-.36,.36,-1)))),5.0)*smoothstep(-.02,.18,y);
                if (_DistantLightning > .001 && d.z < -.15 && y > .02) {
                    float2 p = d.xy / max(.15,-d.z);
                    float channel = -.36 + .12*(p.y-.30) + .027*sin(39*p.y) + .009*sin(93*p.y);
                    float width = max(fwidth(p.x),.0014);
                    float fork = channel + .27*(.33-p.y);
                    float boltIntensity = (1-smoothstep(width,width*2.6,abs(p.x-channel)))*smoothstep(.045,.15,p.y)*(1-smoothstep(.47,.54,p.y));
                    boltIntensity += .46*(1-smoothstep(width,width*2.2,abs(p.x-fork)))*smoothstep(.16,.23,p.y)*(1-smoothstep(.32,.34,p.y));
                    finalSky += fixed3(.73,.82,1)*_DistantLightning*(coastalSheet + boltIntensity);
                }
                if (_CoastalSky.y > .001) {
                    float stratus = fbm4(d.xz / (max(y,0)+.30)*.75 + _CloudFlow.xy*.65);
                    float cover = smoothstep(.22,.63,stratus) * smoothstep(-.055,.035,y);
                    finalSky = lerp(finalSky,_HorizonColor.rgb*diurnalDim*(.49+.25*stratus),.64*cover*_CoastalSky.y);
                }
                if (_CoastalSky.z > .001) {
                    float bank = pow(saturate(dot(d,normalize(float3(-.35,.11,-1)))),8.0)
                               * smoothstep(-.018,.045,y)*(1-smoothstep(.20,.38,y));
                    float clouds = smoothstep(.24,.67,fbm4(d.xz*2.2+d.xy*float2(1.3,7.5)+_CloudFlow.xy*.45));
                    finalSky = lerp(finalSky,half3(.065,.078,.109)*_Exposure,bank*clouds*_CoastalSky.z*.85);
                    finalSky += half3(.32,.41,.58)*bank*(.26+.74*clouds)*_CoastalSky.w;
                }
                if (_CoastalSky.x > .001 && y > .0) {
                    // Primary bow around the anti-solar direction, red on the outside.
                    float mu = dot(d,-sdir);
                    float3 bands = saturate(1-abs(mu-float3(.741,.752,.764)) / .016);
                    finalSky += bands*bands*float3(.21,.18,.19)*_CoastalSky.x*smoothstep(0,.055,y);
                }
                // A common RGB gain keeps the hue of sunlit cloud edges.
                float peak=max(max(finalSky.r,finalSky.g),finalSky.b);
                float high=max(peak-.64,0);
                finalSky*=lerp(1,(min(peak,.64)+high/(1+3.1*high))/max(peak,.0001),noon);
                finalSky=lerp(finalSky,HarbourNight(finalSky,_NightWeight),smoothstep(.06,.93,_NightWeight));
                return fixed4(saturate(finalSky), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
