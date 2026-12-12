Shader "Coast/Interior safety glass"
{
    Properties
    {
        _Tint("Iron tint and minimum opacity",Color)=(.32,.47,.48,.043)
        _Roughness("Reflection blur",Range(1,6))=2.4
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-9" "IgnoreProjector"="True" }
        Pass
        {
            // Only used on closed panels. Shade the entering face once, so
            // the same probe does not wash out the case and the stairs.
            ZWrite Off Cull Back Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            half4 _Tint;
            half _Roughness;
            struct app {
                float4 p:POSITION;
                float3 n:NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct vary {
                float4 p:SV_POSITION;
                float3 world:TEXCOORD0;
                half3 n:TEXCOORD1;
                UNITY_FOG_COORDS(2)
                UNITY_VERTEX_OUTPUT_STEREO
            };
            vary vert(app i){
                vary o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_OUTPUT(vary,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p=UnityObjectToClipPos(i.p);
                o.world=mul(unity_ObjectToWorld,i.p).xyz;
                o.n=UnityObjectToWorldNormal(i.n);
                UNITY_TRANSFER_FOG(o,o.p);
                return o;
            }
            half4 frag(vary i):SV_Target{
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n=normalize(i.n);
                float3 v=normalize(_WorldSpaceCameraPos-i.world);
                half3 dir=reflect(-v,n);
                half3 env=DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,dir,_Roughness),unity_SpecCube0_HDR);
                half3 ambient=max(ShadeSH9(half4(0,1,0,1)),half3(.026,.035,.056));
                half f=1-saturate(dot(n,v));
                half fresnel=f*f*(.19+.33*f*f*f);
                half edge=abs(n.y);
                half3 face=min(env,ambient*1.31+.048);
                // The ambient probe also supplies a broad horizon when there
                // is no local reflection cubemap, including in mirrors.
                half h=smoothstep(-.42,.48,dir.y);
                half3 sky=ambient*lerp(.25,1.47,h)+half3(.037,.051,.062)*(.48+h);
                half3 tint=lerp(face,sky*(_Tint.rgb+.59),.57+.23*edge);
                half4 c=half4(tint,_Tint.a+fresnel+.128*edge);
                UNITY_APPLY_FOG(i.fogCoord,c);
                return c;
            }
            ENDCG
        }
    }
    FallBack Off
}
