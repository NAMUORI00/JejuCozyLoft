Shader "Jeju/Street joinery"
{
    Properties {
        [NoScaleOffset] _LaneDaylight("Street visibility",2D)="white"{}
        [NoScaleOffset] _Stone("Basalt",2D)="white"{}
        [NoScaleOffset] _Wood("Timber",2D)="white"{}
        [NoScaleOffset] _Lime("Mineral grain",2D)="white"{}
        _SkyTint("Sky",Color)=(.48,.59,.64,1)
        _Night("Night",Range(0,1))=0
        _Wetness("Rain",Range(0,1))=0
        _RainIntensity("Shower",Range(0,1))=0
        _SnowAmount("Snow",Range(0,1))=0
    }
    SubShader {
        Tags {"RenderType"="Opaque"}
        Pass {
            Tags {"LightMode"="ForwardBase"}
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "LaneDaylight.cginc"
            sampler2D _Stone,_Wood,_Lime;
            half4 _SkyTint;
            half _Night,_Wetness,_RainIntensity,_SnowAmount;
            struct MeshPoint {float4 vertex:POSITION;float3 normal:NORMAL;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Vertex {float4 clip:SV_POSITION;float3 p:TEXCOORD0;half3 n:TEXCOORD1;half4 c:COLOR;UNITY_FOG_COORDS(2) UNITY_VERTEX_OUTPUT_STEREO};
            Vertex vert(MeshPoint v){
                Vertex o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.clip=UnityObjectToClipPos(v.vertex);o.n=UnityObjectToWorldNormal(v.normal);
                o.p=mul(unity_ObjectToWorld,v.vertex).xyz;o.c=v.color;
                UNITY_TRANSFER_FOG(o,o.clip);return o;
            }
            half4 frag(Vertex i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n=normalize(i.n),pos=i.p;
                float2 uv=abs(n.y)>.72?pos.xz:(abs(n.x)>abs(n.z)?pos.zy:pos.xy);
                half key=floor(i.c.a*8+.5);
                half2 mask=LaneSky(pos,n);
                half nearFade=1-smoothstep(14,31,distance(pos,_WorldSpaceCameraPos));
                half3 pigment=i.c.rgb;
                half luma=tex2D(_Lime,uv*.64).g;
                float3 edge=tex2D(_Stone,uv*.89).rgb;
                half3 board=tex2D(_Wood,uv*.58).rgb;
                half3 spec=0;
                if(key==1){
                    // Broken-joint masonry on raised foundations, with thin recessed beds.
                    float2 blocks=uv*float2(1.82,4.32);
                    blocks.x+=floor(blocks.y)*.45;
                    float brick=frac(sin(dot(floor(blocks),float2(17.19,71.64)))*714.497);
                    float2 bond=min(frac(blocks),1-frac(blocks));
                    float gap=1-smoothstep(.005,.019,min(bond.x*.55,bond.y*.23));
                    pigment*=(.47+3.82*edge)*(.81+.32*brick-.58*gap*nearFade);
                }else if(key==2){
                    pigment*=clamp(.53+board*2.03,.42,1.61);
                }else if(key==6){
                    float2 tile=pos.xz*float2(5,4);
                    half2 cells=abs(frac(tile)-.5);
                    half seal=smoothstep(.429,.50,max(cells.x,cells.y))*nearFade;
                    pigment*=.91+.35*seal;
                    spec=_SkyTint.rgb*.043;
                }else{
                    pigment*=.735+.38*luma;
                    if(key==3 || key==4){
                        float3 v=normalize(_WorldSpaceCameraPos-pos);
                        half edgeView=1-saturate(dot(n,v));
                        spec=_SkyTint.rgb*(.012+.054*edgeView*edgeView);
                    }
                }
                pigment*=1-.23*_Wetness;
                half snow=_SnowAmount*smoothstep(.42,.91,n.y)*lerp(.43,.94,luma);
                pigment=lerp(pigment,half3(.70,.72,.73),snow);
                half3 fill=lerp(half3(.31,.38,.44),half3(.57,.62,.66),saturate(n.y*.6+.34+.15*n.z));
                half3 light=lerp(fill,half3(.039,.055,.075),_Night);
                light+=_LightColor0.rgb*(.045+.476*saturate(dot(n,_WorldSpaceLightPos0.xyz)))*mask.y;
                half3 color=pigment*light*lerp(.47,1,mask.x)+spec;
                if(key==5)color+=half3(1,.59,.24)*(.14+.77*_Night);
                UNITY_APPLY_FOG(i.fogCoord,color);
                return half4(color,1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}

