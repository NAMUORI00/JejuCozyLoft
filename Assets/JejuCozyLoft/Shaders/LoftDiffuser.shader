Shader "Coast/Opal and paper"
{
 Properties {
    _MainTex("Fibres",2D)="white"{}
    _Color("Unlit material",Color)=(.87,.84,.75,1)
    [HDR] _EmissionColor("Supply",Color)=(.48,.38,.29,1)
    _Fibre("Fibre weight",Range(0,1))=0
    _Output("Transmission",Range(0,1.5))=.91
 }
 SubShader {
    Tags {"RenderType"="Opaque" "Queue"="Geometry"}
    Pass {
        Tags {"LightMode"="ForwardBase"}
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_fog
        #pragma multi_compile_instancing
        #include "UnityCG.cginc"
        #include "Lighting.cginc"
        sampler2D _MainTex;
        float4 _MainTex_ST;
        half4 _Color,_EmissionColor;
        half _Fibre,_Output;
        struct app {
            float4 v:POSITION;
            half3 n:NORMAL;
            float2 uv:TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct pixel {
            float4 pos:SV_POSITION;
            float3 w:TEXCOORD0;
            half3 n:TEXCOORD1;
            float2 uv:TEXCOORD2;
            UNITY_FOG_COORDS(3)
            UNITY_VERTEX_OUTPUT_STEREO
        };
        pixel vert(app i) {
            pixel o;
            UNITY_SETUP_INSTANCE_ID(i);
            UNITY_INITIALIZE_OUTPUT(pixel,o);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.pos=UnityObjectToClipPos(i.v);
            o.w=mul(unity_ObjectToWorld,i.v).xyz;
            o.n=UnityObjectToWorldNormal(i.n);
            o.uv=TRANSFORM_TEX(i.uv,_MainTex);
            UNITY_TRANSFER_FOG(o,o.pos);
            return o;
        }
        half4 frag(pixel i):SV_Target {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            half3 n=normalize(i.n);
            half edge=1.0h-saturate(dot(n,normalize(UnityWorldSpaceViewDir(i.w))));
            half3 fibre=tex2D(_MainTex,i.uv).rgb;
            half3 stock=lerp(half3(1,1,1),.48h+.70h*fibre,_Fibre);
            // The same soft material remains readable when the supply is off.
            // A thin cylinder shows more falloff than a white paper shade.
            half shade=saturate(.51h+.21h*n.y+.25h*dot(n,_WorldSpaceLightPos0.xyz));
            half3 base=_Color.rgb*(half3(.026h,.031h,.036h)+
                .46h*UNITY_LIGHTMODEL_AMBIENT.rgb*shade+.116h*_LightColor0.rgb*shade);
            half rim=edge*edge;
            half3 glow=_EmissionColor.rgb*_Output*(1.14h-.58h*rim)*(.98h-.107h*n.y);
            glow*=lerp(half3(1,.943h,.86h),half3(1,.903h,.778h),_Fibre);
            half3 col=(base+glow)*stock+.025h*rim*rim;
            col/=1+.36h*max(0,col-.32h);
            UNITY_APPLY_FOG(i.fogCoord,col);
            return half4(col,1);
        }
        ENDCG
    }
 }
}
