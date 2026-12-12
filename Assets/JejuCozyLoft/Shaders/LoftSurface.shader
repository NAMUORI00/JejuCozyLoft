Shader "Jeju/LoftSurface"
{
    Properties
    {
        _Color ("World palette", Color) = (1,1,1,1)
        _MainTex ("Base texture", 2D) = "white" {}
        [Normal] _BumpMap ("Surface normal", 2D) = "bump" {}
        _BumpScale ("Normal strength", Range(0,1)) = .35
        _MetallicGlossMap ("Metallic R, smoothness A", 2D) = "white" {}
        _GlossMapScale ("Mapped smoothness", Range(0,1)) = 1
        _Glossiness ("Smoothness", Range(0,1)) = .35
        _Metallic ("Metalness", Range(0,1)) = 0
        _OcclusionMap ("Ambient occlusion", 2D) = "white" {}
        _OcclusionStrength ("Occlusion strength", Range(0,1)) = 1
        [NoScaleOffset] _TouchMap ("Grain, folds, fold slope XY", 2D) = "gray" {}
        [NoScaleOffset] _ContactField ("Room contact field", 3D) = "black" {}
        _Finish ("Grain, folds, fine variation XY", Vector) = (0,0,0,0)
        _Balance ("RGB balance and roughness variation", Vector) = (1,1,1,.03)
        [HideInInspector] _LipBounds ("Worktop limits in XZ", Vector) = (0,0,0,0)
        [HideInInspector] _LipHeight ("Worktop height", Float) = 0
        _Settings ("Contact, texture scale, sheen ceiling, relief", Vector) = (.5,1,.48,.06)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 300
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows
        #pragma shader_feature_local _NORMALMAP
        #pragma shader_feature_local _METALLICGLOSSMAP
        #pragma shader_feature_local _OCCLUSIONMAP
        #pragma shader_feature_local _SOFT_RIM
        #include "UnityStandardUtils.cginc"

        sampler2D _MainTex, _BumpMap, _MetallicGlossMap, _OcclusionMap, _TouchMap;
        sampler3D _ContactField;
        half4 _Color, _Finish, _Balance, _Settings;
        half _BumpScale, _Glossiness, _Metallic, _GlossMapScale, _OcclusionStrength;

        #if defined(_SOFT_RIM)
            float _LipHeight;
            float4 _LipBounds;
        #endif

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 p=IN.worldPos;
            float3 n=normalize(WorldNormalVector(IN,half3(0,0,1)));
            float2 uv=IN.uv_MainTex;
            half4 albedo=tex2D(_MainTex,uv);
            half3 tint=_Color.rgb*_Balance.rgb;
            half falloff=1-smoothstep(1.0,4.5,length(UnityWorldSpaceViewDir(p)));

            // A single continuous world projection avoids changing the size of
            // the grain between two boards. Never quantize or swap axes in VR.
            float2 st=float2(p.x+.61*p.z,p.y+.89*p.z)*_Settings.y;
            half4 detail=tex2D(_TouchMap,st)-.5h;
            half textureTone=dot(_Finish,detail);
            half depth=textureTone*falloff;
            half shadow=1;
            #if defined(_OCCLUSIONMAP)
                shadow=lerp(1,tex2D(_OcclusionMap,uv).g,_OcclusionStrength);
            #endif

            // Probe the free space just above the surface. The cached field is
            // shared across the rooms, with no camera texture or screen effect.
            float3 coord=(p+float3(7,.5,4)+n*.0875)*float3(.0625,1.0/9.0,.125);
            float3 edge=min(coord,1-coord)*float3(16,9,8);
            float inside=smoothstep(.02,.22,min(edge.x,min(edge.y,edge.z)));
            half density=tex3D(_ContactField,coord).r;
            half contact=inside*smoothstep(.035h,.76h,density)*_Settings.x;
            // Compress the brightest diffuse paint by luminance. No framebuffer, LUT,
            // or exposure changes for avatars, video screens or reflected UI.
            half3 baseTint=albedo.rgb*tint;
            half value=dot(baseTint,half3(.2126h,.7152h,.0722h));
            half shoulder=smoothstep(.43h,1.17h,value);
            half cold=(1-smoothstep(.06h,.57h,value))*(1-.62h*contact);
            half3 bounce=lerp(half3(1,1,1),half3(.984h,1.051h,1.139h),cold);
            half3 balanced=baseTint*bounce*half3(.956h,1.014h,1.081h)*(1-.076h*shoulder);
            // Duller cut faces, brighter fibres at grazing angles. Keep the fine
            // yarn pattern band-limited using the existing trilinear cloth map.
            half cloth=smoothstep(.062h,.116h,_Settings.w);
            half wood=smoothstep(.205h,.48h,_Finish.r)*(1-cloth);
            half face=saturate(abs(dot(normalize(UnityWorldSpaceViewDir(p)),n)));
            float2 threadUV=float2(st.y+.27*st.x,st.x-.28*st.y)*5.871;
            half2 linen=tex2D(_TouchMap,threadUV).rg-.5h;
            half yarn=cloth*falloff*dot(linen,half2(.095h,.052h));
            half fuzz=.084h*cloth*(1-face)*(1-face);
            half pore=.064h*wood*falloff*linen.r;
            half3 shade=1-half3(.495h,.464h,.421h)*contact;
            o.Albedo=balanced*max(.66h,1+depth+pore+yarn+fuzz)*shade;
            #if defined(_SOFT_RIM)
                // A 4 mm eased edge with footprint filtering. Limit the effect
                // to the actual worktop even where other objects share veneer.
                float2 gap=min(p.xz-_LipBounds.xy,_LipBounds.zw-p.xz);
                float nearest=min(gap.x,gap.y);
                float lip=max(nearest,abs(p.y-_LipHeight));
                half roll=1-smoothstep(.0007,.0055,lip);
                half fade=falloff*(1-smoothstep(.0015,.009,fwidth(lip)));
                o.Albedo*=1+.18*fade*roll*step(-.002,nearest);
            #endif
            o.Occlusion=shadow*(1-.62h*contact);
            #if defined(_METALLICGLOSSMAP)
                half4 mg=tex2D(_MetallicGlossMap,uv);
                o.Metallic=mg.r;
                half gloss=mg.a*_GlossMapScale;
            #else
                o.Metallic=_Metallic;
                half gloss=_Glossiness;
            #endif
            o.Smoothness=clamp(gloss+depth*_Balance.w+pore*.52h-abs(yarn)*.7h,0,_Settings.z);
            half3 b=half3(0,0,1);
            #if defined(_NORMALMAP)
                b=UnpackScaleNormal(tex2D(_BumpMap,uv),_BumpScale*lerp(.24h,.64h,falloff));
            #endif
            // The last two channels carry a low-amplitude wrinkle gradient.
            // The weave fades out at seating distance and cannot glint.
            b.xy+=(detail.ba*_Settings.w+linen*cloth*.024h)*falloff;
            o.Normal=normalize(b);
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
