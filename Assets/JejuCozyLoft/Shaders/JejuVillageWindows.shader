Shader "Jeju/VillageWindows"
{
    Properties {
        _MainTex("Surface", 2D)="white"{}
        _Color("Surface colour", Color)=(1,1,1,1)
        _EmissionColor("Interior light",Color)=(0,0,0,1)
        _Shade("Diffuse fill",Range(0,1))=.35
        _Night("Night",Range(0,1))=0
    }
    SubShader {
        Tags {"RenderType"="Opaque" "Queue"="Geometry"}
        Pass {
            Tags {"LightMode"="ForwardBase"}
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _MainTex;float4 _MainTex_ST;half4 _Color,_EmissionColor;half _Shade,_Night;
            struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;half lambert:TEXCOORD1;UNITY_FOG_COORDS(2) UNITY_VERTEX_OUTPUT_STEREO};
            V vert(appdata_base a) {V o;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.p=UnityObjectToClipPos(a.vertex);
                o.uv=TRANSFORM_TEX(a.texcoord,_MainTex);o.lambert=saturate(dot(UnityObjectToWorldNormal(a.normal),_WorldSpaceLightPos0.xyz));UNITY_TRANSFER_FOG(o,o.p);return o;}
            half4 frag(V i):SV_Target {half3 tex=tex2D(_MainTex,i.uv).rgb;
                half3 daylight=_Shade+(.38*i.lambert)*_LightColor0.rgb;
                half3 ambient=lerp(daylight,half3(.038,.051,.075),_Night);
                half3 color=tex*(_Color.rgb*ambient+_EmissionColor.rgb);
                UNITY_APPLY_FOG(i.fogCoord,color);return half4(color,1);}
            ENDCG
        }
    }
}
