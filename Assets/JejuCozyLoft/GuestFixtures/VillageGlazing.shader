Shader "Jeju/VillageGlazing"
{
    Properties { _Color("Glass",Color)=(.38,.42,.42,1) _EmissionColor("Room glow",Color)=(0,0,0,1) }
    SubShader {
        Tags {"RenderType"="Opaque" "Queue"="Geometry+2"}
        Pass {
            Cull Back ZWrite On Offset -1, -1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            fixed4 _Color,_EmissionColor;
            struct app {float4 vertex:POSITION;float3 normal:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct v2f {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;UNITY_FOG_COORDS(2) UNITY_VERTEX_OUTPUT_STEREO};
            v2f vert(app v){v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 n=UnityObjectToWorldNormal(v.normal);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz+n*.014;
                o.pos=UnityWorldToClipPos(o.world);o.normal=n;UNITY_TRANSFER_FOG(o,o.pos);return o;}
            fixed4 frag(v2f i):SV_Target {UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n=normalize(i.normal),v=normalize(_WorldSpaceCameraPos-i.world);
                float fres=pow(1-saturate(dot(v,n)),3);
                fixed3 amb=max(ShadeSH9(float4(n,1)),.04);
                fixed3 col=_Color.rgb*(.19+.65*amb)+fres*amb*.18+_EmissionColor.rgb*.78;
                UNITY_APPLY_FOG(i.fogCoord,col);return fixed4(col,1);}
            ENDCG
        }
    }
}
