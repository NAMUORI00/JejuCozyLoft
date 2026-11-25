Shader "Jeju/CoastalMeadow" {
 Properties { _Color("Grass",Color)=(.3,.4,.2,1) }
 SubShader {Tags {"RenderType"="Opaque"} Cull Off
 CGPROGRAM
 #pragma surface surf Lambert vertex:vert addshadow
 #include "UnityCG.cginc"
 fixed4 _Color;
 struct Input {float3 worldPos;};
 void vert(inout appdata_full v){v.normal=normalize(float3(v.normal.x*.16,1,v.normal.z*.16));}
 void surf(Input IN,inout SurfaceOutput o){half tone=.91+.075*sin(IN.worldPos.x*5.1+IN.worldPos.z*2.6);o.Albedo=_Color.rgb*tone;}
 ENDCG
 }Fallback "Diffuse"
}
