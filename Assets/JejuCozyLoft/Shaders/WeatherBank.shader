Shader "Jeju/WeatherBank"
{
    Properties
    {
        _Weather ("Density and shared wind phase", Vector) = (0,1,0,0)
        _MistTint ("Air light", Color) = (.56,.63,.69,1)
        _Shaft ("Rain curtain", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            float4 _Weather, _MistTint;
            float _Shaft;
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Vary { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Vary vert(Vertex v)
            {
                Vary o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.pos); o.world=mul(unity_ObjectToWorld,v.pos).xyz; o.uv=v.uv;return o;
            }
            float hash(float2 p) { p=frac(p*float2(.1031,.0973));p+=dot(p,p.yx+33.33);return frac((p.x+p.y)*p.x); }
            float noise(float2 p)
            {
                float2 k=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(hash(k),hash(k+float2(1,0)),f.x),
                            lerp(hash(k+float2(0,1)),hash(k+1),f.x),f.y);
            }
            half4 frag(Vary i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p=float2(i.world.x*.048+i.world.z*.032,i.world.y*.21)+_Weather.yz*.85;
                float n=.70*noise(p)+.30*noise(p*2.31+1.7);
                float x=abs(i.uv.x*2-1);
                float h=i.uv.y+(n-.5)*.37;
                float taper=(1-smoothstep(.59,1,x))*smoothstep(.0,.21,h)*(1-smoothstep(.57,1,h));
                taper*=smoothstep(0,.12,i.uv.y)*(1-smoothstep(.9,1,i.uv.y));
                // Wind-sheared filaments dissolve into the base of the rain curtain.
                float lane = i.world.x*.59+i.world.z*.23+i.world.y*.085;
                float2 fall = float2(lane,i.world.y*.013)+_Weather.yz*.38;
                float streak = noise(fall);
                float thin = noise(fall*float2(3.41,1.74)+n*.53);
                float mist = .19+.57*smoothstep(.23,.79,n+.13*(thin-.5));
                float shaft = (.06+.36*streak+.18*thin)*smoothstep(.02,.46,i.uv.y+.12*streak);
                float density = lerp(mist,shaft,_Shaft);
                half3 tint = _MistTint.rgb*(.80+.33*n+.09*thin);
                return half4(tint,saturate(_Weather.x*taper*density));
            }
            ENDCG
        }
    }
}
