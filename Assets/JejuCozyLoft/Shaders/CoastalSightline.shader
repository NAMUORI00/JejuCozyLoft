Shader "Jeju/CoastalSightline"
{
    Properties
    {
        _Tint ("Glass tint", Color) = (.66,.77,.79,1)
        _Opacity ("Face opacity", Range(.01,.12)) = .024
        _Edge ("Grazing reflection", Range(0,.4)) = .19
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            // No screen copy or additional reflection camera, even for stacked doors.
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            struct Varyings
            {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                half3 normal:TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            half4 _Tint;
            half _Opacity, _Edge;
            Varyings vert(appdata_base v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 dir=normalize(UnityWorldSpaceViewDir(i.world));
                half3 n=normalize(i.normal);
                half k=1-saturate(abs(dot(dir,n)));
                k*=k; k*=k;
                half3 r=DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,reflect(-dir,n),1.45),unity_SpecCube0_HDR);
                half daylight=saturate(.15+dot(_LightColor0.rgb,half3(.24,.58,.18)));
                return half4(lerp(_Tint.rgb*daylight,r,.45+.4*k),_Opacity+_Edge*k);
            }
            ENDCG
        }
    }
}
