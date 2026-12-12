Shader "Coast/Shopfront glass"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-14" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct app { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct vary {
                float4 p:SV_POSITION;
                float3 world:TEXCOORD0;
                half3 n:TEXCOORD1;
                float2 pane:TEXCOORD2;
                UNITY_FOG_COORDS(3)
                UNITY_VERTEX_OUTPUT_STEREO
            };
            vary vert(app i) {
                vary o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_OUTPUT(vary,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p=UnityObjectToClipPos(i.vertex);
                o.n=UnityObjectToWorldNormal(i.normal);
                o.world=mul(unity_ObjectToWorld,i.vertex).xyz;
                o.pane=i.uv;
                UNITY_TRANSFER_FOG(o,o.p);
                return o;
            }
            half4 frag(vary i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 v=normalize(_WorldSpaceCameraPos-i.world);
                half3 n=normalize(i.n);
                half f=1-saturate(abs(dot(n,v)));
                half3 r=reflect(-v,n);
                half3 probe=DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,r,2.22),unity_SpecCube0_HDR);
                half3 sky=max(ShadeSH9(half4(0,.97,.243,1)),half3(.042,.058,.084));
                half3 silver=lerp(half3(.21,.29,.32)*sky, min(probe,sky*1.4),.66);
                half rim=1-smoothstep(0,.061,min(i.pane.y,1-i.pane.y));
                half cloud=smoothstep(.01,.46,r.y);
                half4 c=half4(silver+sky*cloud*.252,.083+.254*f*f+.063*rim+.045*cloud);
                UNITY_APPLY_FOG(i.fogCoord,c);
                return c;
            }
            ENDCG
        }
    }
    FallBack Off
}
