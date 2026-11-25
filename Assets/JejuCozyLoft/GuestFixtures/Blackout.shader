Shader "Jeju/BlackoutLinen" {
Properties { _MainTex("Fabric",2D)="white"{} _Color("Dye",Color)=(.19,.23,.24,1) _Pattern("Star pattern",Range(0,1))=1 _BumpMap("Weave",2D)="bump"{} }
SubShader { Tags {"RenderType"="Opaque" "Queue"="Geometry"} Cull Off ZWrite On
CGPROGRAM
#pragma surface surf Lambert fullforwardshadows addshadow
#pragma target 3.0
sampler2D _MainTex; half4 _Color; half _Pattern;
struct Input {float2 uv_MainTex;};
void surf(Input i,inout SurfaceOutput o){
    half3 tex=tex2Dbias(_MainTex,float4(i.uv_MainTex,0,.55)).rgb;
    o.Albedo=lerp(_Color.rgb*(.72+.28*tex.g),_Color.rgb*.64+tex*.39,_Pattern);
    o.Alpha=1;
}
ENDCG
}
Fallback "Diffuse"
}
