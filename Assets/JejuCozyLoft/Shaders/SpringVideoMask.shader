Shader "Jeju/VideoPanelMask"
{
    SubShader
    {
        Tags { "Queue"="Overlay+20" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite Off
            ZTest LEqual
            Cull Back
            ColorMask A
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct v2f { float4 pos:SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata_base input)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(input.vertex);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target { return fixed4(0,0,0,98.0/255.0); }
            ENDCG
        }
    }
}
