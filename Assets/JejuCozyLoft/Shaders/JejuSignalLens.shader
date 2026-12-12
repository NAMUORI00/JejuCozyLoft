Shader "Jeju/Signal lens" {
 Properties {
    [HDR] _EmissionColor("Fresnel glow",Color)=(0,0,0,1)
    _Origin("Lantern centre",Vector)=(46,21.22,-115,1)
 }
 SubShader {
    Tags {"Queue"="Transparent-5" "RenderType"="Transparent" "IgnoreProjector"="True"}
    CGINCLUDE
    #include "UnityCG.cginc"
    float4 _Origin;
    half4 _EmissionColor;
    struct A{float4 p:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
    struct V{float4 pos:SV_POSITION;float3 world:TEXCOORD0;UNITY_FOG_COORDS(1) UNITY_VERTEX_OUTPUT_STEREO};
    V SectorVertex(A v,float scale){
        V o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        float3 d=mul(unity_ObjectToWorld,v.p).xyz-_Origin.xyz;
        o.world=_Origin.xyz+scale*d;
        o.pos=mul(UNITY_MATRIX_VP,float4(o.world,1));
        UNITY_TRANSFER_FOG(o,o.pos);return o;
    }
    V glass(A v){return SectorVertex(v,1);}
    V flare(A v){return SectorVertex(v,4.62);}
    half4 lens(V i):SV_Target{
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        half y=abs(i.world.y-_Origin.y);
        half peak=1-smoothstep(.208,.52,y);
        half3 c=half3(.187,.142,.078)+_EmissionColor.rgb*half3(.95,.86,.682)*(.345+.66*peak);
        UNITY_APPLY_FOG(i.fogCoord,c);
        return half4(c,1);
    }
    half4 halo(V i):SV_Target{
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float3 gaze=normalize(UnityWorldSpaceViewDir(i.world));
        float3 offset=cross(i.world-_Origin.xyz,gaze);
        float d=dot(offset,offset);
        float light=(exp2(-2.56*d)*.106+exp2(-.79*d)*.033)*(1-smoothstep(1.76,3.13,d));
        half3 c=half3(1,.68,.361)*_EmissionColor.rgb*light;
        UNITY_APPLY_FOG_COLOR(i.fogCoord,c,half4(0,0,0,0));
        return half4(c,1);
    }
    ENDCG
    Pass{
        ZWrite On
        CGPROGRAM
        #pragma vertex glass
        #pragma fragment lens
        #pragma multi_compile_fog
        #pragma multi_compile_instancing
        ENDCG
    }
    Pass{
        ZWrite Off
        Blend One One
        CGPROGRAM
        #pragma vertex flare
        #pragma fragment halo
        #pragma multi_compile_fog
        #pragma multi_compile_instancing
        ENDCG
    }
 }
}
