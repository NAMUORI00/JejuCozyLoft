Shader "Jeju/SilveredVanity"
{
    Properties {
        _MainTex ("Tint", 2D) = "white" {}
        [HideInInspector] _ReflectionTex0 ("Left eye", 2D) = "black" {}
        [HideInInspector] _ReflectionTex1 ("Right eye", 2D) = "black" {}
    }
    SubShader {
        Tags { "Queue"="Geometry+1" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Pass {
            ZWrite On ZTest LEqual Cull Back
            Blend Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _ReflectionTex0,_ReflectionTex1;
            struct Input {float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Output {float4 pos:SV_POSITION;float4 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO};
            Output vert(Input v){Output o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(Output,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.vertex);o.uv=ComputeNonStereoScreenPos(o.pos);return o;}
            half4 frag(Output v):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(v);
                half4 pixel=unity_StereoEyeIndex==0?tex2Dproj(_ReflectionTex0,UNITY_PROJ_COORD(v.uv)):tex2Dproj(_ReflectionTex1,UNITY_PROJ_COORD(v.uv));
                half light=dot(pixel.rgb,half3(.2126,.7152,.0722));return half4(lerp(pixel.rgb,light.xxx,.10)*half3(.90,.92,.91)+half3(.017,.020,.019),1);
            }
            ENDCG
        }
    }
}
