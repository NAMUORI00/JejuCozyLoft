Shader "Jeju/Sea Salt Foil"
{
    Properties
    {
        _Color("Tint",Color)=(1,1,1,1)
        _MainTex("Original printed atlas",2D)="white"{}
        _BumpMap("Pouch creases",2D)="bump"{}
        _MetallicGlossMap("Foil",2D)="black"{}
        _PrintBox("Local XZ scale and offset",Vector)=(1,1,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #include "UnityCG.cginc"
        sampler2D _MainTex,_BumpMap,_MetallicGlossMap;
        float4 _PrintBox;
        fixed4 _Color;
        struct Input { float2 uv_MainTex; float3 pouch; };
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.pouch=float3(v.vertex.xz*_PrintBox.xy+_PrintBox.zw, v.normal.y);
        }
        float slice(float2 p, float slope, float2 scale, out float pattern)
        {
            p.y+=slope*p.x;
            p/=scale;
            float rad=length(p);
            float rim=rad+.037*sin(9*p.x+1.5*p.y)+.024*cos(10*p.y);
            pattern=.93+.053*sin(12*p.x+3*p.y)+.05*p.y-.3*smoothstep(.78,.98,rim);
            return 1-smoothstep(.96,1.025,rim);
        }
        void surf(Input IN,inout SurfaceOutputStandard o)
        {
            // Coordinates move with the wrapper, including the four consumption stages.
            float2 p=IN.pouch.xy;
            if(IN.pouch.z<0) p.x=1-p.x;
            float edge=min(p.y,1-p.y);
            float side=min(p.x,1-p.x);
            float close=1-smoothstep(.008,.032,fwidth(p.x));
            float face=smoothstep(.018,.096,side);
            float wave=.022*sin(6.283*p.x-.8);
            float band=p.y-wave;
            half3 coral=half3(.665,.106,.060);
            half3 gold=half3(1,.592,.137);
            half3 color=coral*(.88+.14*p.y);
            color=lerp(color,half3(.031,.14,.145),1-smoothstep(.163,.17,band));
            color=lerp(color,gold,.89*(1-smoothstep(.005,.010,abs(band-.197))));
            color=lerp(color,gold,.92*(1-smoothstep(.002,.007,abs(band-.875))));
            color=lerp(color,half3(.51,.039,.021),smoothstep(.895,.902,band));
            // Read the Korean logotype from the existing atlas. Crop out the baked background.
            float2 labelUV=(p-float2(.50,.647))*float2(.242,.354)+float2(.539,.329);
            half3 ink=tex2D(_MainTex,clamp(labelUV,float2(.393,.229),float2(.68,.416))).rgb;
            float title=smoothstep(.116,.68,ink.g)*face*smoothstep(.541,.559,p.y)*(1-smoothstep(.837,.857,p.y));
            float shadow=saturate((.108-ink.g)*10)*face*smoothstep(.5,.55,p.y)*(1-smoothstep(.77,.81,p.y));
            color=lerp(color*(1-.36*shadow),half3(1,.836,.48),title);
            float2 typeUV=(p-float2(.5,.091))*float2(.269,.39)+float2(.539,.272);
            float letters=tex2D(_MainTex,clamp(typeUV,float2(.4,.25),float2(.67,.287))).g;
            color=lerp(color,half3(.99,.83,.48),face*smoothstep(.12,.44,letters)*(1-smoothstep(.027,.042,abs(p.y-.091))));
            float k;
            float mask=slice(p-float2(.40,.373),.22,float2(.18,.101),k);
            color=lerp(color,half3(.84,.38,.064)*k,mask);
            mask=slice(p-float2(.581,.35),-.17,float2(.202,.098),k);
            color=lerp(color,gold*k,mask);
            mask=slice(p-float2(.464,.293),.047,float2(.166,.076),k);
            color=lerp(color,half3(.99,.68,.217)*k,mask);
            // Sparse salt grains on the lower artwork fade before they can shimmer.
            float2 salt=p*float2(34,47);
            float seed=frac(sin(dot(floor(salt),float2(21.34,77.56)))*253.41);
            float grain=(1-smoothstep(.025,.136,length(frac(salt)-.5)))*step(.75,seed);
            color+=.19*grain*close*smoothstep(.216,.24,p.y)*(1-smoothstep(.45,.475,p.y))*face;
            float seam=1-smoothstep(.016,.03,edge);
            float pleat=sin(163*p.x+2*sin(21*p.y));
            float folds=(.5+.5*cos(15*p.x-4*p.y))*(1-smoothstep(.04,.20,edge));
            float fold=close*(.026*pleat*(seam+folds)+.029*sin(36*p.x+sin(9*p.y))*(1-face));
            color*=1+fold-.11*seam-.058*folds;
            half3 n=UnpackNormal(tex2D(_BumpMap,IN.uv_MainTex));
            half4 gloss=tex2D(_MetallicGlossMap,IN.uv_MainTex);
            o.Albedo=color*_Color.rgb;
            o.Normal=normalize(half3(.41*n.xy+half2(fold*2,0),1));
            o.Metallic=.035+.10*gloss.r+.065*seam;
            o.Smoothness=.27+.16*gloss.a+.054*title-.048*folds;
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Standard"
}
