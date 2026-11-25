Shader "Jeju/CoilSnow" {
 Properties {_SnowAmount("Accumulated snow",Range(0,1))=0 _Color("Snow",Color)=(.81,.855,.91,1)}
 SubShader{Tags {"Queue"="AlphaTest" "RenderType"="TransparentCutout"}
 CGPROGRAM
 #pragma surface surf Lambert addshadow
 half _SnowAmount;fixed4 _Color;struct Input{float3 worldPos;};
 void surf(Input IN,inout SurfaceOutput o){float2 p=IN.worldPos.xz;half a=sin(p.x*106+sin(p.y*66))*.16+sin(p.y*143+p.x*31)*.09;clip(_SnowAmount-(.28+a));half grain=sin(98*p.x+75*p.y)*.018;o.Albedo=_Color.rgb+grain;}
 ENDCG
 }Fallback "Transparent/Cutout/Diffuse"
}
