Shader "Jeju/CitrusLeaf" {
 Properties {_Color("Leaf",Color)=(.27,.43,.16,1) _MainTex("Leaf UV",2D)="white"{} _SnowAmount("Snow",Range(0,1))=0}
 SubShader {Tags{"RenderType"="Opaque"} Cull Off
 CGPROGRAM
 #pragma surface surf Standard addshadow vertex:vert
 fixed4 _Color;half _SnowAmount;struct Input{float2 uv_MainTex;float3 worldPos;};
 void vert(inout appdata_full v){if(v.normal.y<0)v.normal*=-1;v.normal=normalize(v.normal+float3(0,.39,0));}
 void surf(Input IN,inout SurfaceOutputStandard o){float2 u=IN.uv_MainTex;half center=1-smoothstep(.003,.023,abs(u.x-.5));half side=(1-smoothstep(.06,.16,abs(frac(u.y*10-abs(u.x-.5)*2.6)-.5)))*.07;half tint=.86+.09*sin(IN.worldPos.x*13+IN.worldPos.z*9);o.Albedo=lerp(_Color.rgb*tint*(.89+.21*u.y+side),half3(.44,.53,.20),center*.55);o.Albedo=lerp(o.Albedo,half3(.71,.78,.80),_SnowAmount*.41);o.Metallic=.01;o.Smoothness=.30;}
 ENDCG
 }Fallback "Diffuse"
}
