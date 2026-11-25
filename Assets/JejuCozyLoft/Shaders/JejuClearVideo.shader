Shader "Jeju/ClearVideoScreen"
{
    Properties {
        _MainTex("Video", 2D)="black"{}
        _MirrorFlip("Mirror flip", Int)=1
        _AspectRatio("Screen aspect", Float)=1.7777778
    }
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+1" "IgnoreProjector"="True" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Packages/net.kwxxw.yama-stream/Assets/Shaders/YamaPlayerShader.cginc"
            sampler2D _MainTex; float4 _MainTex_TexelSize; float _AspectRatio; int _MirrorFlip, _VRChatMirrorMode;
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Out vert(appdata_base v) {
                Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; return o;
            }
            half4 frag(Out i):SV_Target {
                return half4(GetTexture(_MainTex,i.uv,_MainTex_TexelSize,_AspectRatio,_MirrorFlip!=0 && _VRChatMirrorMode!=0).rgb,1);
            }
            ENDCG
        }
    }
}

