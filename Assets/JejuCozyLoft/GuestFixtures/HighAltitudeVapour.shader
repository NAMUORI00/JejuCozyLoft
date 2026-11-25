Shader "Jeju/HighAltitudeVapour"{
SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
Pass { CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_instancing
#include "UnityCG.cginc"
struct a {float4 vertex:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
struct v {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
v vert(a p){v o;UNITY_SETUP_INSTANCE_ID(p);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(p.vertex);o.uv=p.uv;return o;}
fixed4 frag(v p):SV_Target {float a=p.uv.x;float h=abs(p.uv.y-.5)*2;float ripple=.05*sin(a*39)+.038*sin(a*71);float edge=1-smoothstep(.12,.97,h+ripple);return fixed4(.84,.87,.92,edge*(1-smoothstep(.05,1,a))*.56*smoothstep(0,.04,a));}
ENDCG } } }
