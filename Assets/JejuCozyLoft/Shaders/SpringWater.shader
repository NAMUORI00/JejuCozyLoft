Shader "Jeju/SpringWater" {
 Properties { _Color("Spring water",Color)=(.16,.38,.38,1) }
 SubShader {Tags {"RenderType"="Opaque"} 
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 fixed4 _Color;struct Input{float3 worldPos;};
 void surf(Input IN,inout SurfaceOutputStandard o){float2 p=IN.worldPos.xz;half a=sin(10*p.x+15*p.y+_Time.y*1.2+sin(p.x*5)), b=sin(5*p.x-18*p.y-_Time.y*.86);o.Normal=normalize(half3(.045*a,.055*b,1));o.Albedo=_Color.rgb*(.72+.09*a*b);o.Smoothness=.68;o.Metallic=.09;}
 ENDCG
 }Fallback "Diffuse"
}
