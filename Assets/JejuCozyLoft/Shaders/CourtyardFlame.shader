Shader "Jeju/Courtyard Flame"
{
    Properties {
        _Burn ("Burning intensity", Range(0,1)) = 1
        _Tint ("Flame tint",Color)=(1,.82,.52,1)
    }
    SubShader {
        Tags {"RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True"}
        Pass {
            Cull Back
            ZWrite Off
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma target 3.0
            #include "UnityCG.cginc"
            half4 _Tint;
            float _Burn;
            struct InPoint {float4 vertex:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 state:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
            V vert(InPoint v){
                V o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(V,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float h=v.uv.y,phase=v.color.r*6.283185,t=_Time.y;
                float3 q=v.vertex.xyz;
                o.uv=v.uv;
                if(v.color.g<.25){
                    // A few small cinders lift, slow down, then disappear before the next cycle.
                    float age=frac(.29*t+phase*2.51+v.color.b);
                    float life=saturate(age*(2.64+.75*v.color.b));
                    float drift=life*life;
                    q.y+=.44*(1.6*life-.62*drift)*(.64+.72*v.color.b);
                    q.x+=.05*life*sin(phase+life*6.19)+.090*drift;
                    q.z+=.062*life*cos(phase-4*life)-.014*drift;
                    o.state=float4(phase,life,0,1);
                }else{
                    float flutter=sin(t*3.54+phase)+.42*sin(t*8.3+phase+3*h);
                    float wave=sin(h*6.91-t*5.24+phase)*sin(h*2.91);
                    q.x+=h*h*(.039*flutter+.017)+.027*wave;
                    q.z+=h*h*.031*cos(t*3.23+phase+h)+.014*sin(h*8+t*3.69+phase)*sin(h*2.9);
                    float breath=.95+.111*sin(t*2.57+phase)+.066*sin(t*4.09-phase);
                    q.y=.375+(q.y-.375)*_Burn*breath+.047*h*h*_Burn*flutter;
                    float2 eye=normalize(ObjSpaceViewDir(float4(q,1)).xz+float2(.0001,0));
                    float2 radial=float2(cos(6.283185*v.uv.x),sin(6.283185*v.uv.x));
                    o.state=float4(phase,dot(radial,eye),breath,0);
                }
                o.pos=UnityObjectToClipPos(float4(q,1));return o;
            }
            half4 frag(V i):SV_Target{
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float phase=i.state.x,t=_Time.y;
                if(i.state.w>.5){
                    half age=i.state.y;
                    half fade=smoothstep(.02,.16,age)*(1-smoothstep(.28,.99,age))*_Burn;
                    return half4(float3(1.24,.39,.043)*fade,fade*.64);
                }
                float h=i.uv.y;
                float angle=i.uv.x*6.283185;
                float roll=sin(2*angle+sin(h*6.61+phase-t*3.38)+phase);
                float rise=h*12.683-t*5.365+phase;
                float stream=.44*sin(rise+2.13*roll)+.32*sin(2.17*rise+3*angle)+.24*cos(4*angle-rise*.67);
                float contour=h+.144*roll+.154*stream;
                half rim=abs(i.state.y);
                half gradient=smoothstep(.01,.71,rim);
                half base=smoothstep(-.035,.234,h);
                half tip=1-smoothstep(.21,.93,contour);
                half inner=(1-smoothstep(.065,.59,h+.20*stream))*gradient;
                half veil=saturate(.395+.23*roll-.204*stream);
                half alpha=base*tip*(.053+.38*gradient)*(.49+.65*veil);
                alpha*=smoothstep(0,.285,_Burn)*lerp(.66,1,_Burn);
                half3 flame=lerp(half3(1.51,.225,.022),half3(1.92,1.13,.27),inner);
                flame=lerp(flame,half3(1.46,.097,.008),smoothstep(.39,.81,contour));
                flame*=_Tint.rgb;
                return half4(flame*alpha,alpha*.84);
            }
            ENDCG
        }
    }
    Fallback Off
}

