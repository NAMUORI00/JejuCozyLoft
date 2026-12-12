Shader "Coast/Clothbound"
{
    Properties { _Colour ("Ambient sky",Color)=(.78,.892,1,1) }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard noforwardadd
        struct Input { float4 color:COLOR; float3 worldPos; };
        half3 _Colour;
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            float2 grain=float2(i.worldPos.x+.13*i.worldPos.z,i.worldPos.z+.61*i.worldPos.y)*3301;
            float2 fade=1-smoothstep(1.5,3.3,fwidth(grain));
            half weave=.064*dot(sin(grain),fade);
            half3 satin=i.color.rgb*(1+weave);
            o.Albedo=satin;
            o.Emission=satin*_Colour*(.175+.051*i.color.a);
            o.Smoothness=.23+i.color.a*.22;
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
