Shader "Jeju/Loaf Footlights"
{
    Properties { _Draw ("Trace",Range(0,1))=1 _Glow ("Glow",Float)=1 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            float _Draw,_Glow,_Spread;
            float4 _BandsLow,_BandsHigh;
            struct Vertex { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Pixel { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 plane:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Pixel vert(Vertex v){
                Pixel o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                if(v.uv.x>.5){
                    int band=(int)(v.uv.x-.5);
                    float4 levels=band<4 ? _BandsLow : _BandsHigh;
                    float amplitude=levels[band % 4];
                    v.vertex.xz*=max(.55,_Spread);
                    v.vertex.y=lerp(.018,.035+.55*amplitude,v.uv.y);
                }
                o.pos=UnityObjectToClipPos(v.vertex);o.color=v.color;o.plane=v.vertex.xz;return o;
            }
            fixed4 frag(Pixel i):SV_Target {float arc=frac(atan2(i.plane.y,i.plane.x)/6.2831853+1.0);
                float trace=saturate((_Draw-arc)*32+.004);return fixed4(i.color.rgb,i.color.a*trace*_Glow);}
            ENDCG
        }
    }
}