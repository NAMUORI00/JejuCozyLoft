// JejuCozyLoft / JejuFoliageWind
// Alpha-cutout two-sided foliage card shader for PC VRChat (Built-in RP, Forward, Linear).
//  - Energy-conserving GGX specular + wrapped Lambert diffuse (thin-blade friendly)
//  - Backlit subsurface translucency (golden sunset light glowing through reed plumes)
//  - Lightmap (incl. CombinedDirectional) / Light-Probe SH ambient + reflection-probe sheen
//  - Smooth world-space coastal wind sway weighted by UV.v (v=0 rooted, v=1 tip)
//  - Weather: _Wetness darkens + glosses, _SnowAmount frosts tips, _SkyTint ambient floor
//  - ForwardBase + ForwardAdd + ShadowCaster (wind + alpha clip) + Meta (lightmapper albedo)
Shader "JejuCozyLoft/JejuFoliageWind"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo (RGB) Alpha (A)", 2D) = "white" {}
        _Cutoff ("Alpha Cutoff", Range(0.01, 0.99)) = 0.42
        _Smoothness ("Smoothness", Range(0, 1)) = 0.30
        _Specular ("Specular F0 (dielectric)", Range(0, 0.16)) = 0.04
        _NormalUpBlend ("Card Normal Up-Bend", Range(0, 1)) = 0.40
        [HideInInspector] _ReedContour ("Coastal reed edges", Float) = 0
        _RootOcclusion ("Root Occlusion Darkening", Range(0, 1)) = 0.50

        [Header(Subsurface Translucency)]
        _SubsurfaceColor ("Subsurface Color", Color) = (1.0, 0.70, 0.36, 1)
        _SubsurfaceStrength ("Subsurface Strength", Range(0, 4)) = 1.25
        _SubsurfaceDistortion ("Subsurface Normal Distortion", Range(0, 1)) = 0.32
        _SubsurfacePower ("Subsurface Falloff Power", Range(1, 16)) = 4.0
        _SubsurfaceAmbient ("Ambient Translucency", Range(0, 1)) = 0.30

        [Header(Wind)]
        _WindDirection ("Wind Direction (XZ, world)", Vector) = (0.86, 0, 0.51, 0)
        _WindStrength ("Wind Bend (m at tip)", Range(0, 0.6)) = 0.12
        _WindSpeed ("Wind Speed", Range(0, 5)) = 1.10
        _WindGustScale ("Gust Band Frequency", Range(0.01, 1)) = 0.16
        [HideInInspector] _CrownGust ("Crown wind and clock offset", Vector) = (0,0,0,0)
        _WindFlutter ("Tip Flutter (m)", Range(0, 0.1)) = 0.016
        _WindUVMask ("Weight Sway By UV.v (1) / Uniform (0)", Range(0, 1)) = 1

        [Header(Dynamic Weather)]
        _Wetness ("Wetness", Range(0, 1)) = 0
        _SnowAmount ("Snow Frost", Range(0, 1)) = 0
        _RainIntensity ("Rain Intensity", Range(0, 1)) = 0
        _SkyTint ("Dynamic Sky Ambient Tint", Color) = (0.36, 0.32, 0.34, 1)
        _SnowColor ("Frost Color", Color) = (0.90, 0.93, 0.98, 1)
        _LeafDensity ("Leaf Canopy Density", Range(0.0, 1.0)) = 1.0
        _AutumnTint ("Seasonal Russet Tint", Range(0.0, 1.0)) = 0.0
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_ST;
    fixed4 _Color;
    half _Cutoff;
    half _Smoothness;
    half _Specular;
    half _NormalUpBlend;
    half _RootOcclusion;
    half _ReedContour;

    // The full plant has a dense lower stem band. Thin it toward the sides
    // using the tips of the same plant so the cutout also matches its shadow.
    half4 JejuTuft(float2 uv)
    {
        half4 tex = tex2D(_MainTex, uv);
        UNITY_BRANCH if (_ReedContour > 0.5)
        {
            float2 f = saturate(uv);
            float radial = abs(f.x * 2.0 - 1.0);
            float stem = f.x + (0.5 - f.x) * f.y * 0.17;
            float2 blades = float2(1.0 - stem, 0.327 + 0.346 * radial * radial + 0.163 * f.y);
            half coverage = tex2D(_MainTex, blades).a;
            // Vary blade height inside the clump. Never cull its entire core at a distance.
            float edge = smoothstep(0.13,0.58,radial);
            float thin = lerp(0.34,0.94,edge);
            float keep = (1.0 - smoothstep(0.78,0.986,radial)) * lerp(1,coverage,thin);
            float peak = 0.93 - radial * radial * 0.84;
            // A softly sloping shoulder breaks up the vertical sides of the old billboard.
            float cut = 1 - smoothstep(peak - .20, peak + .06, f.y);
            tex.a = min(tex.a,keep*cut);
            tex.rgb *= lerp(half3(.81,.88,.76),half3(1.01,1.08,.94),smoothstep(.0,.5,f.y));
        }
        return tex;
    }

    fixed4 _SubsurfaceColor;
    half _SubsurfaceStrength;
    half _SubsurfaceDistortion;
    half _SubsurfacePower;
    half _SubsurfaceAmbient;

    float4 _WindDirection;
    float _WindStrength;
    float _WindSpeed;
    float _WindGustScale;
    float _WindFlutter;
    float4 _CrownGust;
    float _WindUVMask;

    half _Wetness;
    half _SnowAmount;
    half _RainIntensity;
    fixed4 _SkyTint;
    fixed4 _SnowColor;
    half _LeafDensity;
    half _AutumnTint;

    struct appdata_foliage
    {
        float4 vertex : POSITION;
        float3 normal : NORMAL;
        float4 texcoord : TEXCOORD0;
        float4 texcoord1 : TEXCOORD1;
        float4 texcoord2 : TEXCOORD2;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    float JejuPow5(float x)
    {
        float x2 = x * x;
        return x2 * x2 * x;
    }

    float JejuHash21(float2 p)
    {
        p = frac(p * float2(127.1, 311.7));
        p += dot(p, p + 41.23);
        return frac(p.x * p.y);
    }

    float JejuValueNoise2D(float2 p)
    {
        float2 i = floor(p);
        float2 f = frac(p);
        float2 u = f * f * (3.0 - 2.0 * f);
        float a = JejuHash21(i);
        float b = JejuHash21(i + float2(1.0, 0.0));
        float c = JejuHash21(i + float2(0.0, 1.0));
        float d = JejuHash21(i + float2(1.0, 1.0));
        return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
    }

    // Organic smooth botanical canopy leaf shedding / regrowth mask (ZERO square grid blocks!):
    // - density >= 0.995 -> returns 1.0 (zero effect on reeds/grass or full-canopy trees)
    // - density < 0.995  -> smooth continuous multi-scale value noise + outer-tip-first organic shedding
    half JejuLeafKeepMask(float3 worldPos, float2 uv, half density)
    {
        if (density >= 0.995) return 1.0;
        float2 wpSeed = worldPos.xz * 1.15 + worldPos.y * float2(0.83, -0.61);
        float nBroad = JejuValueNoise2D(wpSeed * 1.6);
        float nMid   = JejuValueNoise2D(uv * 3.8 + wpSeed * 0.65);
        float nFine  = JejuValueNoise2D(uv * 8.5 + wpSeed * 1.25);
        // Outer leaves on each twig cluster shed slightly earlier than inner buds near branch base
        float coreBias = 1.0 - saturate(length(uv - float2(0.5, 0.28)) * 1.15);
        float organic = saturate((nBroad * 0.42 + nMid * 0.34 + nFine * 0.14 + coreBias * 0.18 - 0.14) / 0.72);
        float thresh = 1.0 - saturate(density);
        return smoothstep(thresh - 0.10, thresh + 0.10, organic);
    }

    // World-space coastal breeze: rolling gust bands travelling downwind + per-tuft sway + tip flutter.
    // h = 0 at root (fixed), 1 at tip. Quadratic bend keeps the root planted.
    float3 JejuWindOffset(float3 wp, float h)
    {
        float2 d = _WindDirection.xz;
        d = d / max(length(d), 0.0001);
        float2 perp = float2(-d.y, d.x);
        float t = _Time.y * _WindSpeed;

        float along = dot(wp.xz, d);
        float cell = dot(wp.xz, float2(0.731, 1.137));

        float gust = sin(along * _WindGustScale * 6.2831853 - t * 1.35) * 0.5 + 0.5;
        gust = gust * gust * (3.0 - 2.0 * gust);
        float gust2 = sin(along * _WindGustScale * 2.7 - t * 0.63 + 1.7) * 0.5 + 0.5;
        float strength = _WindStrength * (0.30 + 0.50 * gust + 0.20 * gust2);

        float sway = sin(t * 1.9 + cell * 2.3) * 0.65 + sin(t * 3.1 + cell * 4.1) * 0.35;
        float bend = h * h;
        float flutter = sin(t * 7.3 + cell * 9.7 + h * 3.0) * _WindFlutter * h;
        float side = sin(t * 1.3 + cell * 5.0) * strength * 0.25 * bend;

        float2 xz = d * (strength * (0.55 + 0.45 * sway) * bend) + perp * (flutter + side);
        xz *= (1.0 - 0.45 * saturate(_SnowAmount)); // snow-laden plumes sway stiffer
        float drop = dot(xz, xz) * 0.6;             // approximate arc-length: bent tips dip slightly
        return float3(xz.x, -drop, xz.y);
    }

    void JejuApplyWind(inout appdata_foliage v)
    {
        float3 wp = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
        float h = lerp(1.0, saturate(v.texcoord.y), _WindUVMask);
        float3 offset = JejuWindOffset(wp, h);
        if (_CrownGust.x > 0.001)
        {
            // A broad front travels downwind across adjacent crowns. Only the free end
            // of each leaf spray flexes; bark and the base of the spray stay together.
            float2 dir = normalize(_WindDirection.xz + float2(1e-5, 0));
            float along = dot(wp.xz, dir);
            float phase = frac((_Time.y + _CrownGust.y) / 64.0) * 6.2831853;
            float gustBand = 0.5 + 0.5 * sin(phase * 9.0 - along * 0.47);
            float recoil = sin(phase * 17.0 - along * 0.75 + wp.y * 0.58);
            float tip = saturate(v.texcoord.y);
            float flex = _WindStrength * 3.2 * _CrownGust.x * tip * tip
                       * (1.0 - 0.45 * saturate(_SnowAmount));
            float bend = flex * (0.16 + 0.84 * gustBand * gustBand + 0.12 * recoil);
            offset.xz += dir * bend + float2(-dir.y, dir.x) * (0.12 * flex * recoil);
            offset.y -= 0.18 * abs(bend);
        }
        wp += offset;
        v.vertex.xyz = mul(unity_WorldToObject, float4(wp, 1.0)).xyz;
    }

    struct FoliageSurface
    {
        float3 albedo;
        float smooth;
        float3 N;
        float h;
        float snow;
        float wet;
    };

    FoliageSurface JejuBuildSurface(fixed4 tex, float3 worldNormal, float3 worldPos, float h, float facing)
    {
        FoliageSurface s;
        float3 N = normalize(worldNormal);
        N = facing > 0 ? N : -N;
        N = normalize(lerp(N, float3(0.0, 1.0, 0.0), _NormalUpBlend));

        float3 alb = tex.rgb * _Color.rgb;
        alb = lerp(alb, float3(0.46, 0.28, 0.12), saturate(_AutumnTint) * 0.55);
        float wet = saturate(_Wetness);
        alb = pow(max(alb, float3(0.0001, 0.0001, 0.0001)), 1.0 + wet * 0.55) * lerp(1.0, 0.74, wet);
        float treeDistance = smoothstep(6.0,29.0,length(UnityWorldSpaceViewDir(worldPos)));
        float smooth = lerp(_Smoothness,0.65,wet*.78)*(1-.27*treeDistance);
        alb *= lerp(float3(.96,1.03,.90),float3(.74,.88,.86),treeDistance);

        float clump = JejuHash21(floor(worldPos.xz * 3.1));
        float upFacing = saturate(N.y * 0.5 + 0.5);
        float snow = saturate(_SnowAmount) * smoothstep(0.25, 0.95, h) * (0.65 + 0.35 * clump) * lerp(0.6, 1.0, upFacing);
        snow = saturate(snow * 1.15);
        alb = lerp(alb, _SnowColor.rgb, snow * 0.78);
        smooth = lerp(smooth, 0.36, snow);
        N = normalize(lerp(N, float3(0.0, 1.0, 0.0), snow * 0.5));

        s.albedo = alb;
        s.smooth = smooth;
        s.N = N;
        s.h = h;
        s.snow = snow;
        s.wet = wet;
        return s;
    }

    // Direct light: wrapped Lambert + GGX/Smith-correlated specular + backlit translucency
    float3 JejuFoliageDirect(FoliageSurface s, float3 L, float3 V, float3 lightCol, float atten)
    {
        float nlRaw = dot(s.N, L);
        float wrap = saturate((nlRaw + 0.40) / 1.40);
        float nl = saturate(nlRaw);
        float3 diffuse = s.albedo * wrap;

        float3 Hraw = L + V;
        float3 H = Hraw * rsqrt(max(dot(Hraw, Hraw), 1e-6));
        float nh = saturate(dot(s.N, H));
        float nv = saturate(abs(dot(s.N, V)) + 0.0001);
        float lh = saturate(dot(L, H));
        float perceptualRough = max(0.045, 1.0 - s.smooth);
        float a = perceptualRough * perceptualRough;
        float a2 = a * a;
        float dd = nh * nh * (a2 - 1.0) + 1.0;
        float D = a2 / (UNITY_PI * dd * dd + 0.00001);
        float vis = 0.5 / (nl * (nv * (1.0 - a) + a) + nv * (nl * (1.0 - a) + a) + 0.00001);
        float F = _Specular + (1.0 - _Specular) * JejuPow5(1.0 - lh);
        float spec = min(D * vis * F * UNITY_PI * nl, 4.0);

        float3 LtRaw = L + s.N * _SubsurfaceDistortion;
        float3 Lt = LtRaw * rsqrt(max(dot(LtRaw, LtRaw), 1e-6));
        float vt = pow(saturate(dot(V, -Lt)), _SubsurfacePower) * _SubsurfaceStrength;
        float thin = lerp(0.55, 1.0, s.h) * (1.0 - s.snow * 0.6) * (1.0 - s.wet * 0.35);
        float3 sss = _SubsurfaceColor.rgb * sqrt(saturate(s.albedo)) * (vt * thin * atten);

        return lightCol * ((diffuse + spec) * atten + sss);
    }

    float3 JejuFoliageIndirect(float2 uvLM, float3 N)
    {
        float3 amb;
    #if defined(LIGHTMAP_ON)
        half4 lmTex = UNITY_SAMPLE_TEX2D(unity_Lightmap, uvLM);
        half3 lm = DecodeLightmap(lmTex);
        #if defined(DIRLIGHTMAP_COMBINED)
            fixed4 dirTex = UNITY_SAMPLE_TEX2D_SAMPLER(unity_LightmapInd, unity_Lightmap, uvLM);
            lm = lerp(lm, DecodeDirectionalLightmap(lm, dirTex, N), 0.5);
        #endif
        amb = lm;
    #else
        amb = max(float3(0.0, 0.0, 0.0), ShadeSH9(float4(N, 1.0)));
    #endif
        return amb;
    }
    ENDCG

    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" "DisableBatching"="False" }
        LOD 300
        Cull Off

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode"="ForwardBase" }
            ZWrite On

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertBase
            #pragma fragment fragBase
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 uvs : TEXCOORD0;        // xy = albedo uv, zw = lightmap uv
                float4 worldPosH : TEXCOORD1;  // xyz = world pos, w = card height (0 root .. 1 tip)
                float3 worldNormal : TEXCOORD2;
                UNITY_LIGHTING_COORDS(3, 4)
                UNITY_FOG_COORDS(5)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vertBase(appdata_foliage v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                JejuApplyWind(v);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uvs.xy = TRANSFORM_TEX(v.texcoord.xy, _MainTex);
                o.uvs.zw = v.texcoord1.xy * unity_LightmapST.xy + unity_LightmapST.zw;
                o.worldPosH.xyz = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.worldPosH.w = saturate(v.texcoord.y);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                UNITY_TRANSFER_LIGHTING(o, v.texcoord1.xy);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 fragBase(v2f i, float facing : VFACE) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                fixed4 tex = JejuTuft(i.uvs.xy);
                float3 worldPos = i.worldPosH.xyz;
                clip(tex.a * _Color.a - _Cutoff * lerp(1.06,1.0,saturate(_LeafDensity)));

                FoliageSurface s = JejuBuildSurface(tex, i.worldNormal, worldPos, i.worldPosH.w, facing);

                float3 vRaw = UnityWorldSpaceViewDir(worldPos);
                float3 V = vRaw * rsqrt(max(dot(vRaw, vRaw), 1e-6));
                float3 lRaw = UnityWorldSpaceLightDir(worldPos);
                float3 L = lRaw * rsqrt(max(dot(lRaw, lRaw), 1e-6));
                UNITY_LIGHT_ATTENUATION(atten, i, worldPos);

                float3 col = JejuFoliageDirect(s, L, V, _LightColor0.rgb, atten);

                float3 ambient = JejuFoliageIndirect(i.uvs.zw, s.N);
                float skyLevel=saturate(dot(_SkyTint.rgb,float3(.2126,.7152,.0722))*1.55);
                ambient = max(min(ambient, .05 + skyLevel*1.15), _SkyTint.rgb * .18);
                float ao = lerp(1.0 - _RootOcclusion, 1.0, saturate(s.h * 1.5));
                col += s.albedo * ambient * ao;
                col += _SubsurfaceColor.rgb * s.albedo * ambient * (_SubsurfaceAmbient * s.h);

                // Reflection-probe sheen (wet blades pick up the sky)
                float3 R = reflect(-V, s.N);
                float pr = 1.0 - s.smooth;
                float lod = pr * (1.7 - 0.7 * pr) * 6.0;
                half4 envRaw = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, R, lod);
                float3 env = DecodeHDR(envRaw, unity_SpecCube0_HDR);
                float nv = saturate(dot(s.N, V));
                float fres = (_Specular + (1.0 - _Specular) * JejuPow5(1.0 - nv)) * s.smooth * s.smooth;
                col += env * fres * ao * lerp(.13,.78,skyLevel);
                // Low-frequency shade across a crown without new alpha-tested cards.
                float canopy=.5+.5*sin(worldPos.x*1.31+worldPos.z*1.72+sin(worldPos.y*2.25));
                col *= lerp(.82,1.04,canopy)*lerp(.86,1.0,saturate(worldPos.y*.29+.27));

                col = min(col, float3(1.25, 1.25, 1.25)); // VR comfort: no harsh blown highlights on thin cards
                fixed4 c = fixed4(col, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }

        Pass
        {
            Name "FORWARD_DELTA"
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            ZTest LEqual

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertAdd
            #pragma fragment fragAdd
            #pragma multi_compile_fwdadd
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            struct v2fAdd
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 worldPosH : TEXCOORD1;
                float3 worldNormal : TEXCOORD2;
                UNITY_LIGHTING_COORDS(3, 4)
                UNITY_FOG_COORDS(5)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2fAdd vertAdd(appdata_foliage v)
            {
                v2fAdd o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2fAdd, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                JejuApplyWind(v);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord.xy, _MainTex);
                o.worldPosH.xyz = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.worldPosH.w = saturate(v.texcoord.y);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                UNITY_TRANSFER_LIGHTING(o, v.texcoord1.xy);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 fragAdd(v2fAdd i, float facing : VFACE) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                fixed4 tex = JejuTuft(i.uv);
                float3 worldPos = i.worldPosH.xyz;
                clip(tex.a * _Color.a - _Cutoff * lerp(1.06,1.0,saturate(_LeafDensity)));

                FoliageSurface s = JejuBuildSurface(tex, i.worldNormal, worldPos, i.worldPosH.w, facing);
                float3 vRaw = UnityWorldSpaceViewDir(worldPos);
                float3 V = vRaw * rsqrt(max(dot(vRaw, vRaw), 1e-6));
                float3 lRaw = UnityWorldSpaceLightDir(worldPos);
                float3 L = lRaw * rsqrt(max(dot(lRaw, lRaw), 1e-6));
                UNITY_LIGHT_ATTENUATION(atten, i, worldPos);

                float3 col = JejuFoliageDirect(s, L, V, _LightColor0.rgb, atten);
                col = min(col, float3(1.25, 1.25, 1.25));
                fixed4 c = fixed4(col, 1.0);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, fixed4(0, 0, 0, 0));
                return c;
            }
            ENDCG
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing

            struct v2fShadow
            {
                V2F_SHADOW_CASTER;
                float2 uv : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2fShadow vertShadow(appdata_foliage v)
            {
                v2fShadow o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2fShadow, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                JejuApplyWind(v);
                o.uv = TRANSFORM_TEX(v.texcoord.xy, _MainTex);
                o.worldPos = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 fragShadow(v2fShadow i) : SV_Target
            {
                fixed4 tex = JejuTuft(i.uv);
                clip(tex.a * _Color.a - _Cutoff * lerp(1.06,1.0,saturate(_LeafDensity)));
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }

        Pass
        {
            Name "META"
            Tags { "LightMode"="Meta" }
            Cull Off

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertMeta
            #pragma fragment fragMeta
            #include "UnityMetaPass.cginc"

            struct v2fMeta
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
            };

            v2fMeta vertMeta(appdata_foliage v)
            {
                v2fMeta o;
                UNITY_INITIALIZE_OUTPUT(v2fMeta, o);
                o.pos = UnityMetaVertexPosition(v.vertex, v.texcoord1.xy, v.texcoord2.xy, unity_LightmapST, unity_DynamicLightmapST);
                o.uv = TRANSFORM_TEX(v.texcoord.xy, _MainTex);
                o.worldPos = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                return o;
            }

            half4 fragMeta(v2fMeta i) : SV_Target
            {
                fixed4 tex = JejuTuft(i.uv);
                clip(tex.a * _Color.a - _Cutoff * lerp(1.06,1.0,saturate(_LeafDensity)));
                UnityMetaInput mi;
                UNITY_INITIALIZE_OUTPUT(UnityMetaInput, mi);
                mi.Albedo = tex.rgb * _Color.rgb;
                mi.Emission = half3(0, 0, 0);
                return UnityMetaFragment(mi);
            }
            ENDCG
        }
    }
    Fallback "Legacy Shaders/Transparent/Cutout/VertexLit"
}
