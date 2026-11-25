Shader "Jeju/AdjustableMirror"
{
    Properties {
        _MirrorOpacity ("Opacity", Range(0,1)) = 1
        _AvatarCutout ("Use reflection alpha", Float) = 0
        _MainTex ("Tint", 2D) = "white" {}
        [HideInInspector] _ReflectionTex0 ("Left eye", 2D) = "black" {}
        [HideInInspector] _ReflectionTex1 ("Right eye", 2D) = "black" {}
    }
    SubShader {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass {
            ZWrite Off ZTest LEqual Cull Back
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            half _MirrorOpacity, _AvatarCutout;
            sampler2D _ReflectionTex0,_ReflectionTex1;
            struct Input {float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Output {float4 pos:SV_POSITION;float4 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO};
            Output vert(Input v){Output o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(Output,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.vertex);o.uv=ComputeNonStereoScreenPos(o.pos);return o;}
            half4 frag(Output v):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(v);
                half4 pixel=unity_StereoEyeIndex==0?tex2Dproj(_ReflectionTex0,UNITY_PROJ_COORD(v.uv)):tex2Dproj(_ReflectionTex1,UNITY_PROJ_COORD(v.uv));
                if (_AvatarCutout > .5) { clip(pixel.a-.0039); return pixel * _MirrorOpacity; }
                return half4(pixel.rgb * _MirrorOpacity, _MirrorOpacity);
            }
            ENDCG
        }
    }
}
