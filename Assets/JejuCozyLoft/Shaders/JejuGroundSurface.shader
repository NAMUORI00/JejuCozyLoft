Shader "Jeju/Scanned Ground"
{
    Properties
    {
        [NoScaleOffset] _LaneDaylight("Street visibility",2D)="white"{}
        _MainTex ("Measured surface colour", 2D) = "white" {}
        _StreetVisibility ("Baked sky visibility", 2D) = "white" {}
        _Detail ("Normal XY, roughness, occlusion", 2D) = "white" {}
        _OtherColor ("Second ground cover", 2D) = "white" {}
        _Color ("Colour multiplier", Color) = (1,1,1,1)
        _DryFootprint ("Shelter centre XZ and half extents", Vector) = (0,0,0,0)
        [NoScaleOffset] _SaltRock ("Black sand and amygdales",2D)="gray"{}
        [NoScaleOffset] _RootField ("Understory shelter",2D)="white"{}
        [Toggle] _ShoreBand ("Sea-level weathering",Float)=0
        _Meters ("Metres per tile", Float) = 2
        _Vegetation ("Ground cover variation", Range(0,1)) = 0
        _Relief ("Normal strength", Range(0,1)) = 0.6
        _Wetness ("Ground wetness", Range(0,1)) = 0
        _RainIntensity ("Rain intensity", Range(0,1)) = 0
        _SnowAmount ("Snow cover", Range(0,1)) = 0
        _SkyTint ("Ambient sky", Color) = (0.28,0.32,0.36,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 220
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:groundVertex addshadow
        #pragma target 3.0
        #pragma multi_compile_instancing
        #include "UnityCG.cginc"
        #include "LaneDaylight.cginc"
        sampler2D _MainTex, _Detail, _OtherColor, _StreetVisibility;
        fixed4 _Color, _SkyTint;
        half _Relief, _Vegetation, _Wetness, _SnowAmount, _RainIntensity;
        float _Meters;
        half _ShoreBand;
        sampler2D _SaltRock,_RootField;
        float4 _DryFootprint;
        struct Input { float3 worldPos; float surfaceUp; };
        void groundVertex(inout appdata_full v, out Input data)
        {
            UNITY_INITIALIZE_OUTPUT(Input,data);
            float3 n=UnityObjectToWorldNormal(v.normal);
            float3 axis=abs(n.x)<.92 ? float3(1,0,0) : float3(0,0,1);
            float3 tangent=normalize(axis-n*dot(axis,n));
            v.tangent.xyz=normalize(mul((float3x3)unity_WorldToObject,tangent));
            v.tangent.w=-unity_WorldTransformParams.w;
            data.surfaceUp=n.y;
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 position=IN.worldPos.xz;
            float2 uv=position/max(.1,_Meters);
            const float2x2 rot=float2x2(.8,-.6,.6,.8);
            float2 otherUV=mul(rot,uv)*.83+float2(3.73,6.41);
            half patch=saturate(.5+.28*sin(dot(position,float2(.19,.23)))+.24*sin(dot(position,float2(-.36,.12))));
            fixed3 baseA=tex2D(_MainTex,uv).rgb;
            fixed3 baseB=tex2D(_MainTex,otherUV).rgb;
            fixed3 colour=lerp(baseA,baseB,patch*.82);
            if(_Vegetation>.01)
                colour=lerp(colour,tex2D(_OtherColor,otherUV*1.24).rgb,smoothstep(.12,.85,patch)*_Vegetation);
            half4 surface=tex2D(_Detail,uv), other=tex2D(_Detail,otherUV);
            half2 secondNormal=mul(other.rg*2-1,rot);
            half2 slope=lerp(surface.rg*2-1,secondNormal,patch*.82)*_Relief;
            half roughness=lerp(surface.b,other.b,patch*.82);
            half occlusion=lerp(surface.a,other.a,patch*.82);
            half up=saturate(IN.surfaceUp);
            half wet=saturate(_Wetness*(.64+.32*occlusion)+.08*_RainIntensity)*up;
            half snow=smoothstep(.09,.87,_SnowAmount*smoothstep(.25,.82,up)*(.90+.12*patch));
            if (_DryFootprint.z > 0)
            {
                float2 edge=abs(position-_DryFootprint.xy)-_DryFootprint.zw+.22;
                half exposure=smoothstep(.12,.36,length(max(edge,0)));
                wet*=exposure;
                snow*=exposure;
            }
            fixed3 albedo=colour*_Color.rgb*(1-.34*wet);
            half contactShade=1;
            UNITY_BRANCH if(_ShoreBand>.5){
                // A feathered strandline follows elevation, not the long edge of the terrain.
                float2 p=position+IN.worldPos.y*float2(.31,.12);
                half coarse=tex2D(_SaltRock,mul(rot,p)*.27).g;
                half basalt=tex2D(_SaltRock,p*.52+float2(.1,.42)).r;
                half grains=tex2D(_SaltRock,p*1.31).g;
                half density=saturate(.38*patch+basalt*1.52);
                float h=IN.worldPos.y+6.80;
                float band=h+.88*coarse+.23*patch;
                half scoria=1-smoothstep(1.12,2.92,band);
                half slip=1-smoothstep(.07,.64,band);
                half3 cobble=lerp(half3(.033,.036,.034),half3(.151,.128,.108),saturate(coarse*1.25+grains*.87));
                cobble*=lerp(half3(.36,.49,.48),half3(1,1,.96),smoothstep(.09,.84,h+grains*.45));
                cobble*=.74+.51*saturate(basalt*2.74);
                half3 reed=albedo*lerp(half3(.71,.82,.71),half3(1.09,.98,.82),density);
                reed=lerp(reed,lerp(half3(.109,.086,.035),half3(.081,.121,.041),density),.37*(1-smoothstep(2,3.9,band)));
                albedo=lerp(reed,cobble*(1-.37*wet),scoria);
                contactShade=tex2D(_RootField,(position+float2(100,54))/float2(200,50)).r;
                wet=max(wet,slip*.83);
                snow*=smoothstep(.39,1.42,h);
            }
            float2 visibilityUV=(position+float2(38,28))/72;
            half border=saturate(min(min(visibilityUV.x,visibilityUV.y),min(1-visibilityUV.x,1-visibilityUV.y))*24);
            half skyAccess=lerp(1,tex2D(_StreetVisibility,visibilityUV).r,border);
            half2 laneMask=LaneSky(IN.worldPos,float3(0,1,0));
            o.Albedo=lerp(albedo,fixed3(.75,.80,.82),snow)*lerp(.95,1,skyAccess)*LaneAmbient(laneMask);
            // Contact shadow underneath the tripod and between the paving seams.
            float2 hearth=position-float2(6.86,5.61);
            float contact=1-smoothstep(.012,.2375,dot(hearth,hearth));
            o.Albedo*=(1-.485*contact)*lerp(1,contactShade,.84);
            o.Normal=normalize(half3(slope*(1-.38*wet),1));
            o.Metallic=0;
            o.Smoothness=lerp(lerp(clamp(1-roughness,.035,.36),.58,wet),.12,snow);
            o.Occlusion=lerp(lerp(.84,1,occlusion),1,snow)*lerp(.75,1,skyAccess);
            o.Emission=o.Albedo*_SkyTint.rgb*.095;
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}

