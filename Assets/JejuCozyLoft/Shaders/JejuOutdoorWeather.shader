Shader "Custom/JejuOutdoorWeather"
{
    Properties
    {
        _Color ("Base Color", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        [NoScaleOffset] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0, 2)) = 0.35
        _BaseSmoothness ("Base Smoothness", Range(0, 1)) = 0.18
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
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            fixed4 _Color;
            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _BumpMap;
            half _BumpScale;
            half _BaseSmoothness;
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
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.uvLM = v.texcoord1.xy * unity_LightmapST.xy + unity_LightmapST.zw;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldTangent = UnityObjectToWorldDir(v.tangent.xyz);
                float sign = v.tangent.w * unity_WorldTransformParams.w;
                o.worldBinormal = cross(o.worldNormal, o.worldTangent) * sign;
                UNITY_TRANSFER_SHADOW(o, v.texcoord1.xy);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 41.23);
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

            float2 rainRippleOffset(float2 wp, float t)
            {
                float2 off = float2(0.0, 0.0);
                for (int k = 0; k < 2; k++)
                {
                    float2 cell = floor(wp * (3.2 + k * 1.4));
                    float rnd = hash21(cell + k * 19.3);
                    float phase = frac(t * (1.25 + rnd * 0.4) + rnd);
                    float2 localP = frac(wp * (3.2 + k * 1.4)) - 0.5;
                    float dist = length(localP);
                    float ring = sin((dist - phase * 0.45) * 38.0) * exp(-dist * 7.5) * (1.0 - phase) * step(dist, 0.46);
                    float2 dir = dist > 0.001 ? (localP / dist) : float2(0.0, 0.0);
                    off += dir * ring;
                }
                return off * 0.14;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed3 texAlbedo = tex2D(_MainTex, i.uv).rgb * _Color.rgb;
                float3 tNorm = UnpackScaleNormal(tex2D(_BumpMap, i.uv), _BumpScale);

                float3 wT = normalize(i.worldTangent);
                float3 wB = normalize(i.worldBinormal);
                float3 wNBase = normalize(i.worldNormal);
                float3 wN = normalize(wT * tNorm.x + wB * tNorm.y + wNBase * tNorm.z);

                // Organic World-Space Patch Fields (non-uniform wind-blown drifts & puddles)
                float2 driftUV = i.worldPos.xz * _SnowScale + float2(i.worldPos.y * 0.28, -i.worldPos.y * 0.22);
                float snowNoise = fbm3(driftUV * 0.68) * 0.56 + fbm3(driftUV * 2.4 + 4.3) * 0.44;
                float wetNoise = fbm3(i.worldPos.xz * 1.15 + float2(3.7, -1.9));

                float eavesShelter = 1.0 - 0.58 * _EavesDryMask;
                float upMask = smoothstep(0.32, 0.80, wNBase.y);

                // Organic Non-Uniform Snow Drifts (keeps natural stone/grass contrast between drifts)
                float snowThresh = lerp(1.12, 0.30, saturate(_SnowAmount * (0.42 + 0.58 * eavesShelter)));
                float snowMask = saturate((snowNoise + upMask * 0.36 - snowThresh) * 4.2) * upMask * smoothstep(0.01, 0.14, _SnowAmount);

                // Rain Wetness Darkening & Irregular Rippling Puddles on Upward Surfaces
                float wetFactor = saturate(_Wetness * (0.50 + 0.50 * wetNoise) * (1.0 - 0.32 * _EavesDryMask));
                float puddleMask = saturate((wetNoise - 0.42) * 3.6) * smoothstep(0.64, 0.92, wNBase.y) * _Wetness * (1.0 - snowMask * 0.92) * (1.0 - 0.32 * _EavesDryMask);

                fixed3 dampAlbedo = texAlbedo * lerp(1.0, 0.46, wetFactor);
                fixed3 snowAlbedo = lerp(float3(0.86, 0.90, 0.96), float3(0.95, 0.97, 1.00), snowNoise);
                fixed3 albedo = lerp(dampAlbedo, snowAlbedo, snowMask);

                // Puddle Flattening + Raindrop Ripples + Softened Normal Under Snow
                wN = normalize(lerp(wN, wNBase, snowMask * 0.75));
                wN = normalize(lerp(wN, float3(0.0, 1.0, 0.0), puddleMask * 0.85));
                if (_RainIntensity > 0.04 && puddleMask > 0.05)
                {
                    float2 rip = rainRippleOffset(i.worldPos.xz, _Time.y) * _RainIntensity * puddleMask;
                    wN = normalize(wN + float3(rip.x, 0.0, rip.y));
                }

                // Lighting: Baked Lightmap + Dynamic Realtime Sunlight/Moonlight + Dynamic Sky Tint
                fixed3 indirect = max(_SkyTint.rgb * 0.42, fixed3(_ShadowFloor, _ShadowFloor, _ShadowFloor * 1.04));
                #ifdef LIGHTMAP_ON
                    fixed3 lm = DecodeLightmap(UNITY_SAMPLE_TEX2D(unity_Lightmap, i.uvLM));
                    indirect = max(indirect, lm * lerp(1.0, 0.85, _Wetness * 0.35));
                #endif

                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);

                float ndotl = saturate(dot(wN, lightDir));
                fixed3 direct = _LightColor0.rgb * (ndotl * atten);

                // Snow receives soft cool azure sky scattering + crisp crystalline sparkle
                fixed3 snowShadowFill = lerp(float3(0.0, 0.0, 0.0), _SkyTint.rgb * 0.55 + float3(0.18, 0.22, 0.30), snowMask * 0.65);
                fixed3 litCol = albedo * (indirect + direct + snowShadowFill);

                // Rain Specular Glint + Sky Fresnel Reflection on Damp Surfaces & Puddles
                float3 halfDir = normalize(lightDir + viewDir);
                float ndoth = saturate(dot(wN, halfDir));
                float effSmooth = saturate(lerp(_BaseSmoothness, lerp(0.62, 0.94, puddleMask), wetFactor) * (1.0 - snowMask * 0.85));
                float specPow = lerp(12.0, 96.0, effSmooth);
                float wetSpec = pow(ndoth, specPow) * atten * (0.10 + 0.62 * wetFactor + 0.55 * puddleMask) * (1.0 - snowMask * 0.9);
                float fresnel = pow(1.0 - saturate(dot(wN, viewDir)), 3.2) * (0.06 + 0.44 * wetFactor + 0.62 * puddleMask) * (1.0 - snowMask * 0.9);
                litCol += _LightColor0.rgb * wetSpec + max(_SkyTint.rgb, fixed3(0.24, 0.30, 0.38)) * fresnel;

                // Subtle Snow Crystal Micro-Glint under sunlight/moonlight
                float sparkleCell = hash21(floor(i.worldPos.xz * 42.0));
                float sparkle = step(0.965, sparkleCell) * pow(ndoth, 16.0) * snowMask * atten * 0.35;
                litCol += _LightColor0.rgb * sparkle;

                // VR Eye-Comfort Highlight Clamp
                litCol = min(litCol, fixed3(1.05, 1.04, 1.06));
                fixed4 finalCol = fixed4(litCol, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, finalCol);
                return finalCol;
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
