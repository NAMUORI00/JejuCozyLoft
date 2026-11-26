Shader "Jeju/Loaf Room Dimmer"
{
    Properties { _Strength ("Darkening",Range(0,1))=0 }
    SubShader { Tags{"Queue"="Transparent-30"} Pass {
        Blend DstColor Zero
        ZWrite Off
        Offset -1,-1
        ColorMask RGB
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_instancing
        #include "UnityCG.cginc"
        float4x4 unity_Projector;
        half _Strength;
        struct V {float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
        struct P {float4 pos:SV_POSITION;float4 uv:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
        P vert(V v){P o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
          o.pos=UnityObjectToClipPos(v.vertex);o.uv=mul(unity_Projector,v.vertex);return o;}
        fixed4 frag(P i):SV_Target{
          float2 edge=abs(2*i.uv.xy/i.uv.w-1);
          float dark=_Strength*(1-smoothstep(.85,1,max(edge.x,edge.y)));
          return fixed4(lerp(float3(1,1,1),float3(.080,.097,.159),dark),1);
        }
        ENDCG
    }}
}