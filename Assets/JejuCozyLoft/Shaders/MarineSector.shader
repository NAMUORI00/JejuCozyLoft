Shader "Jeju/Marine Sector Beam" {
Properties { _Strength ("Night visibility",Range(0,1))=0 }
SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
Pass { Blend SrcAlpha One ZWrite Off Cull Off
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_instancing
#include "UnityCG.cginc"
float _Strength;
struct A{float4 pos:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
struct B{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
B vert(A v){B o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;return o;}
half4 frag(B i):SV_Target{return half4(.91,.83,.64,.053*_Strength*pow(saturate(1-i.uv.x),1.7));}
ENDCG
}}}
