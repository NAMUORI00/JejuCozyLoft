Shader "Jeju/Split cedar"
{
    Properties {
        _Heat("Glow",Range(0,1))=0
        _Wood("Split grain",2D)="gray"{}
        _Ash("Ash and cinders",2D)="gray"{}
    }
    SubShader {
        Tags{"RenderType"="Opaque"}
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows
        #include "UnityCG.cginc"
        sampler2D _Wood,_Ash;
        half _Heat;
        struct Input{float2 uv_Wood;float3 worldPos;half4 color:COLOR;};
        void surf(Input i,inout SurfaceOutputStandard o){
            float2 uv=i.uv_Wood;
            float2 p=float2(uv.x+.067*sin(uv.y*13+i.color.r*7),uv.y);
            float3 ash=tex2D(_Ash,uv*float2(.39,.81)).rgb;
            float3 timber=tex2D(_Wood,p*float2(.89,.58)).rgb;
            float charcoal=dot(ash,half3(.227,.68,.093));
            float along=saturate(i.color.g);
            float centerMask=smoothstep(.011,.36,uv.y)*(1-smoothstep(.67,.995,uv.y));
            float phase=i.color.r*6.28;
            float cleft=uv.x*7+.269*sin(4*uv.y+phase)+.04*sin(17*uv.y-phase)+.71*charcoal;
            float seam=abs(frac(cleft)-.5);
            float fissure=1-smoothstep(.015,.135,seam);
            float fire=saturate(.23+centerMask*.74+.11*sin(11*uv.x+phase)+.24*charcoal);
            float heat=_Heat*fire*(.84+.11*sin(phase+uv.y*4+_Time.y*1.9)+.037*sin(phase-_Time.y*3));
            float3 bark=lerp(half3(.056,.031,.016)+timber*.406,half3(.023,.019,.017)+ash*.272,fire);
            float3 end=half3(.232,.113,.045)*(.77+.22*sin(uv.y*32+2*charcoal)+.32*charcoal);
            float3 pigment=lerp(bark,end,along);
            pigment*=1-.55*fissure;
            float3 amber=lerp(half3(.372,.028,.001),half3(1.736,.319,.027),heat);
            float red=heat*heat*(.085+fissure*(.88+.74*charcoal))*(1-.71*along);
            if(i.color.b>.7){
                pigment=ash*.33+.019;
                red=_Heat*(.174+.54*fissure+.54*charcoal)*(.441+i.color.r*.47);
            }
            o.Albedo=pigment;
            o.Occlusion=.77;
            o.Smoothness=.087;
            o.Emission=red*amber;
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}

