Shader "JejuCozyLoft/JejuCinemaSea"
{
    Properties
    {
        _DeepColor ("Deep Sea Color", Color) = (0.04, 0.12, 0.22, 1)
        _ShallowColor ("Shallow Horizon Color", Color) = (0.14, 0.34, 0.46, 1)
        _SkyTint ("Sky Reflection Tint", Color) = (0.76, 0.56, 0.42, 1)
        _Wetness ("Storm Chop", Range(0, 1)) = 0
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
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _DeepColor;
            fixed4 _ShallowColor;
            fixed4 _SkyTint;
            float _Wetness;
            float _SnowAmount;
            float _RainIntensity;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                UNITY_FOG_COORDS(1)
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

            float waveFbm(float2 p, float t)
            {
                // Elongated coastal ocean wave swells (wider along X horizon, tighter along Z depth)
                float2 q1 = float2(p.x * 0.14 + t * 0.18, p.y * 0.46 - t * 0.34);
                float2 q2 = float2(p.x * 0.31 - t * 0.24, p.y * 0.92 - t * 0.52);
                float2 q3 = float2(p.x * 0.72 + t * 0.38, p.y * 1.95 + t * 0.65);
                float n = vnoise(q1) * 0.54 + vnoise(q2 + 13.7) * 0.30 + vnoise(q3 + 29.3) * 0.16;
                return n;
            }

            v2f vert(appdata v)
            {
                v2f o;
                float4 wp = mul(unity_ObjectToWorld, v.vertex);
                float t = _Time.y * (0.75 + _Wetness * 0.55);
                wp.y += sin(wp.z * 0.28 - t * 1.15 + wp.x * 0.06) * 0.10 + cos(wp.x * 0.14 + wp.z * 0.18 - t * 0.85) * 0.07;
                o.worldPos = wp.xyz;
                o.pos = mul(UNITY_MATRIX_VP, wp);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 wp = i.worldPos;
                float t = _Time.y;
                float3 V = normalize(_WorldSpaceCameraPos - wp);

                // Smooth organic FBM ocean normal via finite differences (zero periodic polka-dots!)
                float eps = 0.28;
                float hC = waveFbm(wp.xz, t);
                float hX = waveFbm(wp.xz + float2(eps, 0.0), t);
                float hZ = waveFbm(wp.xz + float2(0.0, eps), t);
                float chop = 0.38 + _Wetness * 0.26 + _RainIntensity * 0.16;
                float3 N = normalize(float3((hC - hX) * chop * 3.0, 1.0, (hC - hZ) * chop * 3.8));

                // Day/Sunset/Night adaptive water luminance driven by active ambient & directional light
                float3 amb = max(UNITY_LIGHTMODEL_AMBIENT.rgb, float3(0.04, 0.06, 0.10));
                float3 sunCol = _LightColor0.rgb;
                float sunLum = dot(sunCol, float3(0.299, 0.587, 0.114));
                float ambLum = dot(amb, float3(0.299, 0.587, 0.114));
                float dayFactor = saturate(sunLum * 0.72 + ambLum * 0.65);

                // Distance from shore (Unity Z matches Blender +Y coastal shore around Z = 36.5)
                float shoreDist = max(0.0, abs(wp.z) - 36.2);
                float shallowMask = 1.0 - saturate(shoreDist / 28.0);

                // Grazing Fresnel + Dynamic 24h Time-Matched Sky Horizon Reflection (no stale sunset probe bleed at night!)
                // A distant screen pixel spans many ripples. Average unresolved normals before Fresnel and specular lighting.
                float rippleFootprint=max(length(ddx(wp.xz)),length(ddy(wp.xz)));
                float unresolved=smoothstep(.22,1.9,rippleFootprint)*dayFactor;
                N=normalize(lerp(N,float3(0,1,0),unresolved*.83));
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

                // Rhythmic advancing coastal wave lines rolling toward the basalt shore & breakwater!
                float waveWarp = (hC - 0.5) * 3.6 + sin(wp.x * 0.08 + t * 0.35) * 1.1;
                float surfPhaseA = frac((shoreDist + waveWarp) * 0.125 + t * (0.14 + _Wetness * 0.06));
                float surfBandA = smoothstep(0.74, 0.90, surfPhaseA) * (1.0 - smoothstep(0.90, 0.99, surfPhaseA));
                float surfZone = 1.0 - saturate(shoreDist / 13.5);
                float shoreKiss = (1.0 - saturate(shoreDist / 2.8)) * smoothstep(0.32, 0.78, hC + 0.28 * sin(t * 1.6 + wp.x * 0.25));

                // Distance to the long axis of the 15.5 m basalt breakwater, in Unity world space.
                float2 breakStart = float2(-17.33, -53.45);
                float2 breakAxis = float2(15.26, -2.70);
                float alongWall = saturate(dot(wp.xz - breakStart, breakAxis) / dot(breakAxis, breakAxis));
                float bwDist = max(0.0, length(wp.xz - (breakStart + alongWall * breakAxis)) - 1.44);
                float wash = 0.50 + 0.50 * sin(t * 1.65 - bwDist * 2.6 + alongWall * 8.0 + hC * 2.4);
                float bwFoam = (1.0 - smoothstep(0.1, 2.5 + _Wetness * 1.4, bwDist))
                               * smoothstep(0.22, 0.84, wash * 0.70 + hC * 0.40);

                float foamMask = saturate(surfBandA * surfZone * (0.55 + 0.45 * hC) + shoreKiss * 0.78 + bwFoam * 0.65);
                float3 foamTint = lerp(amb * 1.45 + float3(0.24, 0.32, 0.42), float3(0.92, 0.94, 0.96), dayFactor);
                waterCol = lerp(waterCol, foamTint, foamMask * (0.58 + _Wetness * 0.22));

                // Shimmering sunset / moonlit specular highlight highway on wave facets
                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float3 H = normalize(L + V);
                float specSharp = pow(saturate(dot(N, H)), 180.0) * 1.35;
                float specSoft = pow(saturate(dot(N, H)), 28.0) * 0.28;
                float3 specCol = sunCol * (specSharp + specSoft) * (1.0 - _Wetness * 0.45);

                // Winter mist veil during snow
                float3 col = waterCol + specCol;
                col = lerp(col, col * 0.82 + amb * 0.55 + float3(0.10, 0.14, 0.18), _SnowAmount * 0.35);

                fixed4 outCol = fixed4(col, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, outCol);
                return outCol;
            }
            ENDCG
        }
    }
    FallBack "Mobile/Diffuse"
}
