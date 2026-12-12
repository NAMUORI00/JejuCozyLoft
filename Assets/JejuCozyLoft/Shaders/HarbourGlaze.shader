Shader "Coast/Moon over slip"
{
    Properties
    {
        _Origin ("Foot of the vessel",Vector)=(0,0,0,1)
        _Sky ("Slip",Color)=(.22,.48,.51,1)
        _Band ("Sea",Color)=(.105,.242,.283,1)
        _Warmth ("Ember",Color)=(.95,.624,.289,1)
        _Pearl ("Porcelain",Color)=(.892,.787,.62,1)
        _Moon ("On deck",Range(0,1))=0
        _Tea ("Poured",Range(0,1))=0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard noforwardadd
        half3 _Sky, _Band, _Warmth, _Pearl;
        half _Moon, _Tea;
        float4 _Origin;
        struct Input { float3 worldPos; float3 worldNormal; };
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float3 p=(i.worldPos-_Origin.xyz)/_Origin.w;
            float2 r=p.xz;
            float lathe=p.y/.068;
            half edge=length(r);
            half3 N=i.worldNormal;
            half3 V=normalize(UnityWorldSpaceViewDir(i.worldPos));
            float brush=min(.024,max(.00032,fwidth(lathe)));
            float horizon=.405+.043*sin(p.z*148+p.x*28)+.029*sin(p.z*263-p.x*105);
            float mountain=.49+.17*exp2(-pow(abs(p.z+.014)*81,1.68))+.037*cos(161*p.z+205*p.x);
            half tideLine=saturate(1-abs(lathe-horizon)/(.019+brush));
            half wood=1-smoothstep(horizon-brush,horizon+brush,lathe);
            half head=smoothstep(mountain-brush,mountain+brush,lathe);
            half3 glaze=lerp(_Band*1.52,_Sky,head);
            glaze=lerp(glaze,_Band,wood);
            glaze=lerp(glaze,_Pearl,tideLine*.77);
            float disc=length(float2(p.z-.0105,p.y-.0475));
            float pen=clamp(fwidth(disc),.0002,.002);
            half sun=1-smoothstep(.0057-pen,.0057+pen,disc);
            half rim=smoothstep(.922-brush,.94+brush,lathe);
            glaze=lerp(glaze,_Warmth,sun);
            glaze=lerp(glaze,_Pearl,rim);
            half foot=1-smoothstep(.06,.081,lathe);
            half3 body=lerp(glaze,_Warmth*.72,foot);
            half inner=1-smoothstep(-.001f,.0003f,dot(r,N.xz));
            body=lerp(body,lerp(_Pearl*.42,_Pearl,saturate(lathe)),inner*.91);
            half farSide=saturate(abs(dot(V,N)));
            half satin=(1-farSide)*(1-farSide);
            half tongue=saturate(.62+.38*lathe);
            body*=tongue;
            half gloss=lerp(.46,.32,foot);
            if(_Tea>.5){
                half ring=1-smoothstep(.023,.031,edge);
                body=lerp(half3(.073,.021,.004),half3(.213,.069,.009),ring);
                gloss=.81;
            }
            o.Albedo=body;
            o.Smoothness=gloss;
            o.Emission=body*(.028+_Moon*.129)+half3(.017,.02,.025)*satin;
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
