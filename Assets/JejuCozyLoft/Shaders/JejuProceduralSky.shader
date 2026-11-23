Shader "Custom/JejuProceduralSky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.18, 0.24, 0.42, 1)
        _HorizonColor ("Horizon Color", Color) = (0.96, 0.56, 0.34, 1)
        _GroundColor ("Ground Color", Color) = (0.18, 0.16, 0.20, 1)
        _SunDir ("Sun Direction", Vector) = (0.2, 0.22, 0.95, 0)
        _SunColor ("Sun Color", Color) = (1.0, 0.85, 0.58, 1)
        _SunSize ("Sun Size", Range(0.01, 0.25)) = 0.045
        _HorizonGlow ("Horizon Glow", Range(0, 2)) = 0.65
        _StarIntensity ("Star Intensity", Range(0, 1)) = 0.0
        _CloudTint ("Cloud Tint", Color) = (1.0, 0.72, 0.52, 1)
        _CloudCoverage ("Cloud Coverage", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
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
            half _CloudCoverage;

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

            float hash31(float3 p)
            {
                p = frac(p * float3(443.897, 441.423, 437.195));
                p += dot(p, p.yzx + 19.19);
                return frac((p.x + p.y) * p.z);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float y = d.y;

                // Sky / Ground 3-stop gradient
                float upT = saturate(pow(max(y, 0.0), 0.55));
                fixed3 sky = lerp(_HorizonColor.rgb, _ZenithColor.rgb, upT);
                float downT = saturate(-y * 3.0);
                sky = lerp(sky, _GroundColor.rgb, step(y, 0.0) * downT);

                // Warm horizon band glow
                float hGlow = exp(-abs(y) * 7.0) * _HorizonGlow;
                sky += _HorizonColor.rgb * hGlow * 0.35;

                // Sun / Moon disc & halo
                float3 sdir = normalize(_SunDir.xyz);
                float sunDot = max(dot(d, sdir), 0.0);
                float disc = smoothstep(1.0 - _SunSize * 0.08, 1.0 - _SunSize * 0.02, sunDot);
                float halo = pow(sunDot, 22.0) * 0.45 + pow(sunDot, 6.0) * 0.14;
                sky += _SunColor.rgb * (disc * 1.15 + halo) * smoothstep(-0.08, 0.05, y);

                // Stylized soft horizon cloud wisps
                if (y > 0.01 && _CloudCoverage > 0.01)
                {
                    float2 cuv = d.xz / (y + 0.18);
                    float wave = sin(cuv.x * 1.6 + _Time.y * 0.02) * cos(cuv.y * 1.4 - _Time.y * 0.015);
                    float wave2 = sin(cuv.x * 3.1 - cuv.y * 2.2 + 1.3);
                    float cMask = smoothstep(0.22 - _CloudCoverage * 0.45, 0.78, (wave * 0.5 + wave2 * 0.25 + 0.5));
                    cMask *= smoothstep(0.01, 0.14, y) * smoothstep(0.75, 0.18, y);
                    sky = lerp(sky, _CloudTint.rgb, saturate(cMask * 0.55));
                }

                // Crisp subtle stars at night
                if (y > 0.03 && _StarIntensity > 0.01)
                {
                    float3 cell = floor(d * 145.0);
                    float h = hash31(cell);
                    float star = step(0.9925, h) * smoothstep(0.05, 0.30, y);
                    float twinkle = 0.75 + 0.25 * sin(_Time.y * 2.2 + h * 40.0);
                    sky += fixed3(0.95, 0.96, 1.0) * star * twinkle * _StarIntensity;
                }

                return fixed4(sky, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
