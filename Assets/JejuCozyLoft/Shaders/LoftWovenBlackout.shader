Shader "Jeju/LoftWovenBlackout"
{
    Properties {
        _MainTex ("Woven stars", 2D) = "white" {}
        _Color ("Fabric dye", Color) = (.24,.23,.24,1)
    }
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass {
            Tags { "LightMode"="ForwardBase" }
            Cull Off ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _MainTex;
            fixed4 _Color;
            struct vertex {
                float4 pos : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct fragment {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
                UNITY_FOG_COORDS(2)
                UNITY_VERTEX_OUTPUT_STEREO
            };
            fragment vert(vertex v) {
                fragment o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(fragment,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.pos);
                o.uv=v.uv;
                o.normal=UnityObjectToWorldNormal(v.normal);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            fixed4 frag(fragment i) : SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 motif=tex2Dbias(_MainTex,float4(i.uv,0,.65)).rgb;
                half3 n=normalize(i.normal);
                // Woven pile scatters light similarly on either side; highlights must not
                // flip when the viewer crosses the tangent to a fold.
                half diffuse=abs(dot(n,normalize(_WorldSpaceLightPos0.xyz+float3(0,.0001,0))));
                half3 ambient=max(ShadeSH9(half4(0,1,0,1)),half3(.12,.12,.12));
                half3 light=ambient*.8 + _LightColor0.rgb*(.12+.24*diffuse);
                fixed4 col=fixed4((_Color.rgb*.50+motif*.40)*light,1);
                UNITY_APPLY_FOG(i.fogCoord,col);
                return col;
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
    FallBack Off
}
