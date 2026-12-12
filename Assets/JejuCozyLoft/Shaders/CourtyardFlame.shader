Shader "Jeju/Courtyard Flame"
{
    Properties { _Burn ("Burning intensity", Range(0,1)) = 1
        _Tint ("Flame tint",Color)=(1,.82,.52,1) }
    SubShader {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Pass {
            Cull Back
            ZWrite Off
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            fixed4 _Tint;
            float _Burn;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float phase:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v) {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(v2f,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float h=v.uv.y,phase=v.color.r*6.283, t=_Time.y*.78;
                float flutter=sin(t*4.4+phase)+.4*sin(t*8.7+phase+h*3);
                float wave=sin(h*7.7-t*4.1+phase)*sin(h*2.75);
                v.vertex.x+=h*h*.045*flutter+.032*wave;
                v.vertex.z+=h*h*.032*cos(t*3.9+phase+h)+.017*sin(h*8+t*3.7+phase)*sin(h*2.9);
                v.vertex.y+=h*h*.066*(sin(t*5.3+phase)+.28*sin(t*11.1+phase));
                float breath=.81+.095*sin(t*2.3+phase)+.047*sin(t*3.7-phase);
                v.vertex.y=.375+(v.vertex.y-.375)*_Burn*breath;
                o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.phase=phase;return o;
            }
            fixed4 frag(v2f i):SV_Target {
                float h=i.uv.y;
                float band=sin(i.uv.x*18.85+sin(h*6-_Time.y*4)+i.phase)*.075;
                float lick=sin(i.uv.x*12.566+sin(h*9+i.phase-_Time.y*3.6)*1.1+i.phase);
                float heat=saturate(h+band+.13*lick);
                float3 c=lerp(float3(1.30,.66,.14),float3(1.04,.12,.012),smoothstep(.05,.83,heat))*_Tint.rgb;
                float a=(1-smoothstep(.40,1,h+.15*lick))*(.48+.11*sin(i.phase+_Time.y*5-h*7))*(.8+.2*lick);
                a*=smoothstep(0,.36,_Burn)*lerp(.65,1,_Burn);
                return float4(c*a,a);
            }
            ENDCG
        }
    }
    Fallback Off
}
