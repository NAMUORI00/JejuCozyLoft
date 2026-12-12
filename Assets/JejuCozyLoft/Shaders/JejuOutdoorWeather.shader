Shader "Custom/JejuOutdoorWeather"
{
    Properties
    {
        _Color ("Base Color", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        [NoScaleOffset] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0, 2)) = 0.35
        _CoastalStone ("Basalt wall finish", Range(0,1)) = 0
        _BaseSmoothness ("Base Smoothness", Range(0, 1)) = 0.18
        [NoScaleOffset] _MetallicGlossMap ("PBR Smoothness Map (A)", 2D) = "white" {}
        _GlossMapWeight ("Smoothness Map Weight", Range(0, 1)) = 0.0
        _GlossMapScale ("Smoothness Map Scale", Range(0, 1)) = 1.0
        [NoScaleOffset] _OcclusionMap ("Ambient Occlusion (G)", 2D) = "white" {}
        _OcclusionStrength ("Occlusion Strength", Range(0, 1)) = 0.0
        _ShadowFloor ("Min Indirect Light", Range(0.05, 0.5)) = 0.18
        _Wetness ("Wetness", Range(0, 1)) = 0.0
        _SnowAmount ("Snow Accumulation", Range(0, 1)) = 0.0
        _RainIntensity ("Active Rain Ripples", Range(0, 1)) = 0.0
        _SkyTint ("Dynamic Sky Ambient Tint", Color) = (0.36, 0.32, 0.34, 1)
        _SnowScale ("World Patch Scale", Range(0.1, 3.0)) = 0.72
        _EavesDryMask ("Veranda Eaves Shelter (0/1)", Range(0, 1)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 250

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode"="ForwardBase" }

            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            fixed4 _Color;
            half _CoastalStone;
            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _BumpMap;
            half _BumpScale;
            half _BaseSmoothness;
            sampler2D _MetallicGlossMap;
            half _GlossMapWeight;
            half _GlossMapScale;
            sampler2D _OcclusionMap;
            half _OcclusionStrength;
            half _ShadowFloor;
            half _Wetness;
            half _SnowAmount;
            half _RainIntensity;
            fixed4 _SkyTint;
            half _SnowScale;
            half _EavesDryMask;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 texcoord : TEXCOORD0;
                float2 texcoord1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 uvLM : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                float3 worldNormal : TEXCOORD3;
                float3 worldTangent : TEXCOORD4;
                float3 worldBinormal : TEXCOORD5;
                UNITY_SHADOW_COORDS(6)
                UNITY_FOG_COORDS(7)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.uvLM = v.texcoord1.xy * unity_LightmapST.xy + unity_LightmapST.zw;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldTangent = UnityObjectToWorldDir(v.tangent.xyz);
                float tsign = v.tangent.w * unity_WorldTransformParams.w;
                o.worldBinormal = cross(o.worldNormal, o.worldTangent) * tsign;
                UNITY_TRANSFER_SHADOW(o, v.texcoord1.xy);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            // ---------------------------------------------------------------
            // Procedural noise helpers (world-space, texture-free)
            // ---------------------------------------------------------------
            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 41.23);
                return frac(p.x * p.y);
            }

            float2 hash22(float2 p)
            {
                float n = hash21(p);
                return float2(n, hash21(p + n * 17.17 + 5.31));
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

            float fbm3(float2 p)
            {
                float s = 0.0;
                float a = 0.5;
                float2x2 rot = float2x2(0.80, -0.60, 0.60, 0.80);
                for (int k = 0; k < 3; k++)
                {
                    s += a * vnoise(p);
                    p = mul(rot, p) * 2.15 + float2(11.3, 7.1);
                    a *= 0.5;
                }
                return s;
            }

            // Snow surface height: soft drifted undulation + wind-pack grain + fine sugar grain (0..~1)
            float snowHeight(float2 p)
            {
                float h = fbm3(p * 6.5) * 0.58;
                h += vnoise(p * 27.0) * 0.26;
                h += vnoise(p * 83.0) * 0.16;
                return h;
            }

            // Animated raindrop rings, returned as a horizontal normal perturbation
            float2 rainRippleOffset(float2 wp, float t)
            {
                float2 off = float2(0.0, 0.0);
                [unroll]
                for (int k = 0; k < 3; k++)
                {
                    float sc = 3.0 + k * 1.7;
                    float2 g = wp * sc + float2(17.3, 5.1) * k;
                    float2 cell = floor(g);
                    float rnd = hash21(cell + k * 19.3);
                    float phase = frac(t * (0.85 + rnd * 0.55) + rnd * 7.0);
                    float2 jitter = (hash22(cell + 3.1) - 0.5) * 0.42;
                    float2 lp = frac(g) - 0.5 - jitter;
                    float dist = length(lp);
                    float radius = phase * 0.46;
                    float env = exp(-abs(dist - radius) * 15.0) * (1.0 - phase) * (1.0 - phase);
                    float ring = sin((dist - radius) * 48.0) * env * step(dist, 0.5) * step(0.30, rnd);
                    float2 dir = dist > 0.001 ? (lp / dist) : float2(0.0, 0.0);
                    off += dir * ring;
                }
                return off * 0.17;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed3 texAlbedo = tex2D(_MainTex, i.uv).rgb * _Color.rgb;
                float3 tNorm = UnpackScaleNormal(tex2D(_BumpMap, i.uv), _BumpScale);
                // PBR detail maps (neutral by default: weight/strength 0 keeps the legacy look)
                half baseSmooth = lerp(_BaseSmoothness, tex2D(_MetallicGlossMap, i.uv).a * _GlossMapScale, _GlossMapWeight);
                half aoTex = lerp(1.0h, tex2D(_OcclusionMap, i.uv).g, _OcclusionStrength);

                float3 wT = normalize(i.worldTangent);
                float3 wB = normalize(i.worldBinormal);
                float3 wNBase = normalize(i.worldNormal);
                float3 wN = normalize(wT * tNorm.x + wB * tNorm.y + wNBase * tNorm.z);

                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float3 viewVec = _WorldSpaceCameraPos - i.worldPos;
                float camDist = length(viewVec);
                float3 viewDir = viewVec / max(camDist, 0.0001);
                UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);

                // Organic World-Space Patch Fields (non-uniform wind-blown drifts & puddles)
                float2 driftUV = i.worldPos.xz * _SnowScale + float2(i.worldPos.y * 0.28, -i.worldPos.y * 0.22);
                float snowNoise = fbm3(driftUV * 0.68) * 0.56 + fbm3(driftUV * 2.4 + 4.3) * 0.44;
                float wetNoise = fbm3(i.worldPos.xz * 1.15 + float2(3.7, -1.9));
                if (_CoastalStone > .5) {
                    // Reuse the weather fields for broad mineral streaks and a
                    // slightly cooler, more porous base below the capstones.
                    half moss=smoothstep(.43,.78,wetNoise+.14*snowNoise);
                    half foot=1-smoothstep(-.13,.58,i.worldPos.y);
                    half value=dot(texAlbedo,half3(.25,.64,.11));
                    texAlbedo=lerp(texAlbedo,value.xxx,.38)*half3(.68,.81,.92);
                    texAlbedo*=lerp(.84,1.08,snowNoise)*(1-.22*foot);
                    texAlbedo*=lerp(half3(1,1,1),half3(.72,.92,.67),moss*(.25+.57*foot));
                    baseSmooth*=.74;
                }

                float exposedLip = smoothstep(3.35, 5.22, -i.worldPos.z + (wetNoise - 0.5) * 0.32);
                float shelter = _EavesDryMask * (1.0 - exposedLip);
                float eavesShelter = 1.0 - 0.87 * shelter;
                float upMask = smoothstep(0.32, 0.80, wNBase.y);

                // ---------- Snow micro-relief (height, gradient) ----------
                float2 microUV = i.worldPos.xz + float2(i.worldPos.y * 0.37, -i.worldPos.y * 0.23);
                float snowH = 0.5;
                float3 snowGrad = float3(0.0, 0.0, 0.0);
                if (_SnowAmount > 0.01)
                {
                    const float eps = 0.0035;
                    snowH = snowHeight(microUV);
                    float hx = snowHeight(microUV + float2(eps, 0.0));
                    float hz = snowHeight(microUV + float2(0.0, eps));
                    float2 g2 = float2(hx - snowH, hz - snowH) / eps;
                    // fade finest grain with distance (avoids shimmering aliasing)
                    g2 *= (1.0 - smoothstep(10.0, 34.0, camDist) * 0.8);
                    float3 g3 = float3(g2.x, 0.0, g2.y);
                    snowGrad = g3 - wNBase * dot(g3, wNBase);
                }

                // Organic Non-Uniform Snow Drifts, ragged melt edges driven by micro height
                float snowThresh = lerp(1.12, 0.30, saturate(_SnowAmount * (0.42 + 0.58 * eavesShelter)));
                float edgeJitter = (snowH - 0.5) * 0.20;
                float snowMask = saturate((snowNoise + edgeJitter + upMask * 0.36 - snowThresh) * 4.2) * upMask * smoothstep(0.01, 0.14, _SnowAmount);

                // Rain Wetness Darkening & Irregular Puddles on Upward Surfaces
                float wetFactor = saturate(_Wetness * (0.50 + 0.50 * wetNoise) * (1.0 - 0.68 * shelter));
                float puddleMask = saturate((wetNoise - 0.42) * 3.6) * smoothstep(0.64, 0.92, wNBase.y) * _Wetness * (1.0 - snowMask * 0.92) * (1.0 - 0.68 * shelter);

                // Wet albedo: saturated, deeper pigment (water fills pores) + dark pooled water
                float3 dryAlb = texAlbedo;
                float3 wetAlb = pow(max(dryAlb, 0.001), 1.0 + wetFactor * 0.9) * lerp(1.0, 0.70, wetFactor);
                wetAlb *= lerp(1.0, 0.62, puddleMask);
                float3 dampAlbedo = wetAlb;

                // Puddle Flattening + Raindrop Ripples + Snow normal
                wN = normalize(lerp(wN, wNBase, snowMask * 0.70));
                wN = normalize(lerp(wN, float3(0.0, 1.0, 0.0), puddleMask * 0.88));

                if (_RainIntensity > 0.1)
                {
                    float rippleMask = saturate(wetFactor * 1.4 + puddleMask) * smoothstep(0.70, 0.95, wNBase.y)
                                     * (1.0 - snowMask) * (1.0 - 0.86 * shelter) * smoothstep(0.10, 0.30, _RainIntensity);
                    if (rippleMask > 0.02)
                    {
                        float2 rip = rainRippleOffset(i.worldPos.xz, _Time.y) * (_RainIntensity * rippleMask);
                        wN = normalize(wN + float3(rip.x, 0.0, rip.y));
                    }
                }

                // Snow shading normal: soft packed relief
                float3 snowN = normalize(wNBase - snowGrad * 0.045);
                float3 shadeN = normalize(lerp(wN, snowN, snowMask * 0.92));

                // ---------- Lighting inputs ----------
                half skyLevel = saturate(dot(_SkyTint.rgb, half3(.21,.72,.07)) * 2.0);
                fixed3 indirect = max(_SkyTint.rgb * 0.42, _ShadowFloor * lerp(.045, 1.0, skyLevel));
                #ifdef LIGHTMAP_ON
                    fixed3 lm = DecodeLightmap(UNITY_SAMPLE_TEX2D(unity_Lightmap, i.uvLM));
                    indirect = max(indirect, lm * lerp(1.0, 0.85, _Wetness * 0.35));
                #endif

                float ndotl = saturate(dot(wN, lightDir));
                float3 direct = _LightColor0.rgb * (ndotl * atten);

                float3 litBase = dampAlbedo * (indirect * aoTex + direct);

                // ---------- Photoreal snow ----------
                float3 litSnow = float3(0.0, 0.0, 0.0);
                if (snowMask > 0.003)
                {
                    float crest = smoothstep(0.56, 0.80, snowH);
                    float cavity = smoothstep(0.26, 0.58, snowH);          // 0 in crevices, 1 on open surface
                    float ndlS = dot(shadeN, lightDir);
                    float wrapS = saturate((ndlS + 0.30) / 1.30);          // soft subsurface-ish wrap
                    float crisp = saturate(ndlS);

                    float3 warmSun = float3(1.00, 0.965, 0.90);
                    float3 coolFill = float3(0.50, 0.64, 0.92);
                    float3 snowBase = lerp(float3(0.80, 0.86, 0.96), float3(0.965, 0.975, 0.99), cavity);
                    snowBase *= (1.0 + 0.05 * crest);
                    snowBase *= (0.94 + 0.12 * snowNoise);

                    // sun: crisp on crests, soft wrapped in the body
                    float3 sunTerm = _LightColor0.rgb * warmSun * (lerp(wrapS, crisp, crest * 0.7) * atten);
                    // cool scattered sky light, deeper blue in crevices & shadow
                    float skyLum = dot(_SkyTint.rgb, float3(0.3, 0.55, 0.15));
                    float3 skyFill = coolFill * (0.009 + skyLum * 1.08) * (0.45 + 0.55 * saturate(shadeN.y * 0.5 + 0.5));
                    skyFill *= lerp(0.72, 1.0, cavity);
                    float3 crevice = (1.0 - cavity) * float3(0.040, 0.075, 0.150) * (.04 + skyLum);
                    float3 ambS = max(indirect, skyFill * 0.8);
                    litSnow = snowBase * (ambS * float3(0.92, 0.98, 1.08) + sunTerm + skyFill * 0.45) + crevice;

                    // soft grazing sky rim (powder scatter)
                    float ndv = saturate(dot(shadeN, viewDir));
                    litSnow += pow(1.0 - ndv, 4.0) * max(_SkyTint.rgb, float3(.008, .012, .018)) * 0.30;

                    // fine ice-crystal micro-glints: per-cell random facet normals
                    float glintFade = 1.0 - smoothstep(8.0, 32.0, camDist);
                    if (glintFade > 0.01)
                    {
                        float3 halfS = normalize(lightDir + viewDir);
                        float glint = 0.0;
                        [unroll]
                        for (int gk = 0; gk < 2; gk++)
                        {
                            float gs = (gk == 0) ? 58.0 : 131.0;
                            float2 gc = microUV * gs;
                            float2 cid = floor(gc);
                            float2 r2 = hash22(cid + gk * 31.7);
                            float live = step(0.78 - 0.06 * gk, hash21(cid * 1.37 + 9.1));
                            float3 fn = normalize(shadeN + float3(r2.x - 0.5, (r2.y - 0.5) * 0.35, r2.y - 0.5) * 1.5);
                            float lobe = pow(saturate(dot(fn, halfS)), 260.0);
                            float2 fp = frac(gc) - 0.5;
                            float disc = saturate(1.0 - dot(fp, fp) * 5.0);  // keeps each glint a tiny round spark
                            glint += live * lobe * disc * (1.0 + 0.6 * gk);
                        }
                        glint *= atten * glintFade * smoothstep(0.0, 0.25, saturate(dot(wNBase, lightDir) + 0.15));
                        litSnow += _LightColor0.rgb * float3(1.0, 0.98, 1.0) * glint * 1.6;
                    }
                }

                float3 litCol = lerp(litBase, litSnow, snowMask);

                // ---------- Wet basalt / cobble response: sky reflections + sun glints ----------
                float wetStrength = saturate(wetFactor + puddleMask) * (1.0 - snowMask * 0.92);
                if (wetStrength > 0.01 || baseSmooth > 0.3)
                {
                    float3 halfDir = normalize(lightDir + viewDir);
                    float ndoth = saturate(dot(wN, halfDir));
                    float ndv2 = saturate(dot(wN, viewDir));
                    float effSmooth = saturate(lerp(baseSmooth, lerp(0.70, 0.97, puddleMask), wetFactor));
                    effSmooth = lerp(effSmooth, 0.985, puddleMask * puddleMask);
                    effSmooth *= (1.0 - snowMask * 0.9);
                    float specPow = lerp(10.0, 520.0, effSmooth * effSmooth);

                    // sharp sun/moon highlight
                    float wetSpec = pow(ndoth, specPow) * atten * (0.08 + 0.55 * wetFactor + 0.90 * puddleMask) * (specPow * 0.012 + 0.6) * 0.5;
                    wetSpec *= (1.0 - snowMask * 0.9);

                    // sky reflection (analytic dynamic sky + baked probe), Schlick fresnel
                    float3 R = reflect(-viewDir, wN);
                    float3 skyBase = _SkyTint.rgb;
                    float3 horizonC = skyBase * 1.35 + float3(0.06, 0.07, 0.09);
                    float3 zenithC = skyBase * 0.85 + float3(0.02, 0.04, 0.09);
                    float3 skyRefl = lerp(horizonC, zenithC, pow(saturate(R.y), 0.55));
                    skyRefl = max(skyRefl, float3(0.10, 0.13, 0.19));
                    float probeLod = lerp(5.0, 0.0, effSmooth);
                    float4 probeRaw = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, R, probeLod);
                    float3 probeC = DecodeHDR(probeRaw, unity_SpecCube0_HDR);
                    float probeW = saturate(dot(_SkyTint.rgb, float3(0.33, 0.33, 0.33)) * 2.5) * 0.45;
                    float3 refl = skyRefl * (1.0 - probeW) + min(probeC, float3(1.5, 1.5, 1.5)) * probeW;

                    float F0 = lerp(0.035, 0.02, puddleMask);
                    float fres = F0 + (1.0 - F0) * pow(1.0 - ndv2, 5.0);
                    float reflAmt = saturate(fres * (0.35 + 1.4 * puddleMask) + puddleMask * 0.07 + wetFactor * 0.025) * wetStrength;
                    // base glossy sheen even when dry & smooth surfaces
                    reflAmt += fres * baseSmooth * 0.25 * (1.0 - snowMask);
                    reflAmt *= (1.0 - snowMask * 0.9);

                    litCol = litCol * (1.0 - reflAmt * 0.6) + refl * reflAmt;
                    litCol += _LightColor0.rgb * wetSpec * (1-.31*_CoastalStone);
                }

                // VR Eye-Comfort Highlight Clamp
                litCol = min(litCol, float3(1.12, 1.10, 1.12));
                fixed4 finalCol = fixed4(litCol, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, finalCol);
                return finalCol;
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
