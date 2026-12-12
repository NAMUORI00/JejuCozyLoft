#ifndef SUMMIT_RELIEF
#define SUMMIT_RELIEF
sampler2D _Survey;
float4 _LandChart, _RidgeClimate, _CrownCycle, _AlpineLight, _RidgeWater;

// Terrain chart aligned to the two local sight lines. Direction, moisture and
// time of day are shared with the house, independent of the Unity shadow range.
float3 SummitColor(float3 chartPosition, float3 leaf, float airmass)
{
    float2 uv = chartPosition.xz*_LandChart.xy + _LandChart.zw;
    float4 basin = tex2D(_Survey,uv);
    float altitude = saturate(basin.a*1.025);
    float night = _RidgeClimate.x, dusk = _RidgeClimate.y;
    float cloud = saturate(_RidgeClimate.z);
    float rain = _RidgeWater.z;
    float snowfall = _RidgeWater.y;
    float snowpack = _RidgeWater.x;
    float rim = basin.b-.5;
    float2 grad = (basin.rg-.5)*float2(4.1,3.4);
    float stone = length(grad);
    float3 norm = normalize(float3(-grad.x,.91,-grad.y));
    float3 diffuse = normalize(lerp(normalize(_AlpineLight.xyz+float3(.001,.001,.001)),
                           float3(-.63,.63,-.45),.52+.37*night));
    float grazing=dot(norm, diffuse);
    float west = saturate(.47*norm.x-.28*norm.z+.62*norm.y);
    float oblique = dot(norm,normalize(float3(-.79,.45,-.38)));
    float ridge = saturate(.19+.36*grazing+.22*oblique+.24*west+.92*rim);
    float slope = lerp(ridge,.42,.34*cloud);
    float crown = saturate(dot(leaf,float3(.4,1.54,.31)));
    float patch = saturate(.38+rim*1.12+.66*(crown-.25)+.37*(oblique-.55));
    float high = smoothstep(.47,.914,altitude+.064*rim);
    float3 summer = lerp(float3(.022,.061,.060),float3(.077,.15,.101),patch);
    float3 spring = lerp(float3(.029,.069,.073),float3(.142,.186,.107),patch);
    float3 autumn = lerp(float3(.061,.074,.061),float3(.218,.108,.041),patch);
    float3 winter = lerp(float3(.039,.061,.063),float3(.109,.116,.097),patch);
    float4 season=_CrownCycle;
    float3 woods=summer*season.y+spring*season.x+autumn*season.z+winter*season.w;
    float cliff = smoothstep(.59,1.33,stone+.13*rim);
    float3 basalt=lerp(float3(.055,.072,.079),float3(.213,.196,.164),slope);
    float3 scrub=lerp(woods,float3(.105,.126,.099),high*.62);
    float3 earth=lerp(scrub,basalt,saturate(.93*cliff+.45*high));
    earth*=.38+.938*slope+.183*crown+.28*rim;
    earth*=lerp(float3(1,1.015,1),float3(.48,.764,1.136),.72*high+.26);
    earth*=1-.144*rain;
    // A cold front settles in bowls first. The shorter rock faces stay exposed
    // as snow moves below the treeline. Separate the cap from blowing snow.
    float edge=lerp(.934,.593,sqrt(saturate(snowpack)));
    float hollow=altitude-rim*.102+.067*(crown-.37)-.054*norm.x-.085*cliff;
    float bed=smoothstep(edge-.095,edge+.10,hollow)*smoothstep(.012,.53,snowpack);
    float veil=snowfall*smoothstep(.17,.72,hollow)*(.32+.39*patch);
    float flanks=saturate(max(bed,veil)*(1-.83*cliff));
    float3 snow=lerp(float3(.242,.336,.437),float3(.848,.896,.932),saturate(.11+.95*ridge));
    float3 surface=lerp(earth,snow,flanks);
    surface*=lerp(float3(1,1,1),float3(.71,.826,.967),cloud*.74);
    // Fine haze separates the line of oreums from the blue shield. Moisture
    // lightens the distant valley floor, not the close tree line.
    float valley=smoothstep(.16,.56,altitude)*(1-smoothstep(.57,.84,altitude));
    float haze=saturate(.152+.39*airmass+.029*valley+.061*(1-ridge)
               +.208*rain+.106*cloud+.164*_RidgeWater.w);
    float3 blue=lerp(float3(.097,.199,.339),float3(.158,.251,.361),1-smoothstep(.25,.875,altitude));
    blue=lerp(blue,float3(.205,.244,.291),cloud*.66);
    float3 lit=lerp(surface,blue,haze*(1-.496*flanks));
    float scale = saturate(.19+.81*high)*(1-flanks)*(.96-.60*cloud);
    lit=lerp(lit,lit*float3(.71,.881,1.057),scale);
    float3 sunsetRidge=lit*float3(.795,.54,.493)+float3(.066,.038,.065)*(.65+.34*airmass);
    sunsetRidge+=float3(.137,.061,.024)*saturate(rim+.58)*slope*high;
    lit=lerp(lit,sunsetRidge,dusk*(1-.71*cloud));
    float3 shade=lerp(float3(.0037,.0064,.0125),float3(.0127,.0211,.0388),saturate(.55*ridge+.19*patch+.44*airmass));
    shade*=.883+.46*rim+.169*crown;
    shade+=float3(.0016,.0023,.0038)*valley*airmass;
    shade=lerp(shade,float3(.051,.073,.111)*(.52+.88*ridge),flanks*.86);
    shade=lerp(shade,float3(.016,.022,.032),cloud*.29+rain*.22);
    float3 finalColor=lerp(lit,shade,night);
    return max(.0007,finalColor*lerp(.62,1.174,saturate(_RidgeClimate.w*.827)));
}
#endif
