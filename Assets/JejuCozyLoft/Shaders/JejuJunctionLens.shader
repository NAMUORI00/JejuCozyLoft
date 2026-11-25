Shader "Jeju/Timed Junction Lens"
{
    Properties { _SignalTime ("Village signal time", Float) = 0 }
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            float _SignalTime;
            struct Vertex {float4 vertex:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Varyings {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; UNITY_FOG_COORDS(1) UNITY_VERTEX_OUTPUT_STEREO};
            Varyings vert(Vertex v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;UNITY_TRANSFER_FOG(o,o.pos);return o; }
            fixed4 frag(Varyings i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t=_SignalTime; bool side=i.uv.y>.5;
                bool green=side?(t>=35 && t<50):(t<30);
                bool amber=!side && (t>=30 && t<33);
                int lens=(int)floor(i.uv.x*3);
                bool on=lens==0?(!green && !amber):lens==1?amber:green;
                half3 tint=lens==0?half3(1,.035,.01):lens==1?half3(1,.52,.012):half3(.018,.95,.28);
                half4 col=half4(on?tint*1.20:half3(.025,.026,.025)+tint*.038,1);
                UNITY_APPLY_FOG(i.fogCoord,col);return col;
            }
            ENDCG
        }
    }
}
