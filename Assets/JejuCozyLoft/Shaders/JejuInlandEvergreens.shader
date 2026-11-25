Shader "Jeju/InlandEvergreens"
{
    Properties
    {
        _MainTex ("Evergreen cutouts", 2D) = "white" {}
        _SkyTint ("Horizon", Color) = (.55,.66,.8,1)
        _RainIntensity ("Rain", Range(0,1)) = 0
        _Wetness ("Wetness", Range(0,1)) = 0
        _SnowAmount ("Snow", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _MainTex;
            half4 _SkyTint;
            half _Wetness, _SnowAmount;
            struct Vertex { float4 vertex:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float inland:TEXCOORD2; UNITY_FOG_COORDS(1) UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Vertex v)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.inland=mul(unity_ObjectToWorld,v.vertex).z; UNITY_TRANSFER_FOG(o,o.pos); return o;
            }
            fixed4 frag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 tex=tex2D(_MainTex,i.uv); clip(tex.a-.42);
                half light=max(dot(_SkyTint.rgb,half3(.21,.72,.07)),.64*dot(_LightColor0.rgb,half3(.21,.72,.07)));
                half day=smoothstep(.035,.64,light);
                half3 ambient=lerp(half3(.13,.17,.22),half3(1.08,1.10,1.04),day);
                half surface=saturate(dot(tex.rgb,half3(.22,.66,.12))*2.8);
                half3 leaf=lerp(tex.rgb*(1-.13*_Wetness),lerp(tex.rgb,half3(.72,.78,.82),surface),_SnowAmount*.57);
                // Distant crowns pick up the same ambient green and air light as the slope below them.
                half distanceBlend=smoothstep(48,85,i.inland);
                half3 farLeaf=(half3(.078,.123,.085)+leaf*.56)*ambient;
                half3 rgb=lerp(leaf*ambient,farLeaf,distanceBlend); UNITY_APPLY_FOG(i.fogCoord,rgb); return half4(rgb,1);
            }
            ENDCG
        }
    }
}

