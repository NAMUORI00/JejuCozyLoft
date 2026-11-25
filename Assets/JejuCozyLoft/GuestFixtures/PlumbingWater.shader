Shader "Jeju/Fixture Water" {
 Properties { _Color("Water tint",Color)=(.46,.65,.65,.34) _Jet("Running stream",Float)=0 _Pouring("Faucet open",Float)=0 }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
 CGPROGRAM
 #pragma surface surf Standard alpha:fade keepalpha
 #pragma target 3.0
 #include "UnityCG.cginc"
 struct Input { float3 worldPos; float3 viewDir; };
 fixed4 _Color;
 half _Jet, _Pouring;
 void surf(Input i,inout SurfaceOutputStandard o) {
   float2 p=i.worldPos.xz;
   float t=fmod(_Time.y,120.0);
   float2 d=p-float2(-6.445,2.807);
   float r=length(d);
   float drift=sin(31*d.x-22*d.y+1.9*t)*.37+sin(27*d.y+2.7*t)*.18;
   float phase=108*r-10*t+drift;
   float2 slope=sin(float2(39*p.x+26*p.y+t*1.7,23*p.x-31*p.y-t*1.4))*.04;
   slope+=d/max(.017,r)*cos(phase)*exp(-r*3.2)*.27*_Pouring;
   float streak=sin(i.worldPos.y*91+t*14+p.x*53+p.y*17);
   o.Normal=normalize(float3(lerp(slope,float2(.07*streak,.04*streak),_Jet),1));
   o.Albedo=_Color.rgb;
   o.Smoothness=.93; o.Metallic=.09;
   float fresnel=pow(1-saturate(abs(dot(normalize(i.viewDir),o.Normal))),3);
   o.Alpha=saturate(_Color.a+.31*fresnel+_Jet*.07*streak);
   float ring=pow(saturate(.5+.5*cos(phase)),8)*exp(-8*r)*(.70+.26*sin(27*d.y-35*d.x+2.1*t))*_Pouring*(1-_Jet);
   o.Emission=_Color.rgb*(.04+_Jet*.10)+float3(.18,.21,.20)*ring;
   o.Alpha=saturate(o.Alpha+.18*ring);
 }
 ENDCG
 }
 Fallback "Transparent/Diffuse"
}
