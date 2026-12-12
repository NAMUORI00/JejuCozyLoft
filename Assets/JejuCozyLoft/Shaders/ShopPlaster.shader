Shader "Coast/Shop plaster"
{
    Properties {
        _Color ("Lime", Color) = (.82,.76,.69,1)
        _MainTex ("Wash", 2D)="white"{}
        _Night ("Night",Range(0,1))=0
        _Bay ("Width and depth", Vector)=(2.56,1.475,1,0)
    }
    SubShader {
        Tags {"RenderType"="Opaque" "DisableBatching"="True"}
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard vertex:localPoint
        sampler2D _MainTex;
        half4 _Color;
        float4 _Bay;
        half _Night;
        struct Input {float2 uv_MainTex; float4 room;};
        void localPoint(inout appdata_full v,out Input o){
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.room=float4(v.vertex.xyz,saturate(-dot(v.normal.xz,sign(v.vertex.xz))));
        }
        float bulb(float2 d) {return rcp(1+dot(d,d));}
        void surf(Input i,inout SurfaceOutputStandard o){
            float3 p=i.room.xyz;
            p.z*=_Bay.z;
            float2 gap=_Bay.xy-abs(p.xz);
            float side=i.room.w;
            float depth=p.z+_Bay.y;
            half indoor=side*smoothstep(.14,.39,p.y);
            half corner=saturate(2.4*max(gap.x,gap.y));
            float y=p.y;
            float ledge=2.1+.135*_Bay.w;
            float glow=bulb(float2(1.61*depth,4.6*(y-ledge+.17)));
            glow+=.56*(1-_Bay.w)*bulb(float2(2.3*depth,5.8*(y-1.514)));
            glow*=1-smoothstep(_Bay.x-.96,_Bay.x+.04,abs(p.x-.24));
            float2 distance=float2(_Bay.x-abs(p.x),p.z-.67);
            glow+=.25*bulb(distance)*bulb(float2(.79*(y-1.64),0));
            half3 wash=tex2D(_MainTex,i.uv_MainTex).rgb;
            half luma=dot(wash,half3(.2126,.7152,.0722));
            half3 chalk=lerp(half3(.47,.496,.506),_Color.rgb,.14);
            half3 pigment=chalk*(.73+.412*luma)*lerp(half3(1,1,1),half3(1,.884,.758),indoor);
            half contact=lerp(.73,1,corner)*lerp(.57,1,smoothstep(.15,.74,y))*lerp(1,.78,smoothstep(2.75,3.31,y));
            o.Albedo=pigment*lerp(1,contact,indoor);
            o.Smoothness=.164;
            o.Emission=half3(1,.517,.223)*(.0015+.065*_Night)*indoor*(.21+1.32*glow)*contact;
            o.Occlusion=1;
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
