using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UdonSharpEditor;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static void OutfitCamp(Transform tent, Material fly, Material patch)
        {
            var kit = New("FourSeasonKit", tent.position, tent);
            var quilt = Surface("CampDownShell",new Color(.21f,.40f,.41f),.28f,0,"TouringRipstop");
            quilt.mainTextureScale = new Vector2(8,4);
            var liner = Surface("CampDownLining",new Color(.78f,.51f,.30f),.18f,0,"TouringRipstop");
            liner.mainTextureScale = new Vector2(6,4);
            var trim = M("CampBoundEdges");
            var amber = Surface("CampLanternDiffuser",new Color(.98f,.84f,.59f),.27f);
            amber.EnableKeyword("_EMISSION");
            amber.SetColor("_EmissionColor",new Color(.62f,.35f,.12f));
            AddCampBedding(kit,quilt,liner,trim);
            Vector3 lamp = AddCampChargingKit(kit,amber,trim);
            BakeDetailGroup(kit);

            var light = New("USB lantern light",kit.TransformPoint(lamp),kit).gameObject.AddComponent<Light>();
            light.type=LightType.Point;
            light.color=new Color(1f,.75f,.48f);
            light.range=1.32f;
            light.intensity=.56f;
            light.shadows=LightShadows.None;
            var weather=original.Select(t=>t ? t.GetComponent<JejuTimeWeatherController>() : null).First(w=>w);
            weather.interiorLights=weather.interiorLights.Where(l=>l).Append(light).ToArray();
            weather.hanjiGlowMaterials=weather.hanjiGlowMaterials.Where(m=>m).Append(amber).Distinct().ToArray();
            AddCampSeats(kit);
            WeatherproofCamp(kit,weather,fly,patch);
            Sync(weather);
        }

        // A rounded perimeter with a flat base reads as both a stitched pad and a moulded battery case.
        static void CampSoftCase(Transform kit,string name,Vector3 centre,Vector3 size,Material material)
        {
            Vector3 ShapePoint(float u,float v)
            {
                float angle=u*2*Mathf.PI, latitude=(v-.5f)*Mathf.PI;
                float Rounded(float value,float exponent) => Mathf.Sign(value)*Mathf.Pow(Mathf.Abs(value),exponent);
                float span=Mathf.Pow(Mathf.Max(0,Mathf.Cos(latitude)),.21f);
                return centre + .5f*Vector3.Scale(size,V(Rounded(Mathf.Cos(angle),.27f)*span,
                    Rounded(Mathf.Sin(latitude),.46f),Rounded(Mathf.Sin(angle),.27f)*span));
            }
            CampPart(kit,name,CampSurface(36,10,ShapePoint),material);
        }

        static void AddCampBedding(Transform kit,Material quilt,Material liner,Material trim)
        {
            var pad=M("CampJuniperCanvas");
            var front=M("CampOatCanvas");
            // The 1.92 m sleeping bag runs across the back of the 2.16 m floor.
            CampSoftCase(kit,"Insulated sleeping pad",V(0,.087f,-.43f),V(1.98f,.075f,.77f),pad);
            foreach(float x in new[]{-.54f,.26f})
                CampSoftCase(kit,"Floor cushion",V(x,.085f,.30f),V(.75f,.077f,.63f),front);
            CampSoftCase(kit,"Lined hood base",V(-.699f,.147f,-.43f),V(.51f,.045f,.59f),liner);
            const float centreZ=-.43f;
            Vector3 Cover(float across,float along)
            {
                float z=across*2-1;
                float start=-.69f+.19f*(1-z*z);
                float foot=.96f-.10f*z*z;
                float x=Mathf.Lerp(start,foot,along);
                float body=Mathf.SmoothStep(0,1,along);
                float width=Mathf.Lerp(.348f,.242f,body);
                float dome=Mathf.Pow(Mathf.Max(0,1-z*z),.64f);
                float arc=along*9.5f+.12f*z*z;
                float seam=Mathf.Sin(arc*Mathf.PI);
                float loft=(1f-Mathf.Exp(-seam*seam*10f))*.024f;
                float endTaper=1-.83f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.90f,1,along));
                return V(x,.156f+dome*(.086f+loft)*endTaper,centreZ+width*z);
            }
            CampPart(kit,"Box baffled down shell",CampSurface(18,114,Cover,true),quilt);
            CampPart(kit,"Sleeping bag underside",CampSurface(10,20,(u,v)=>{
                var p=Cover(u,v);return V(p.x,.124f,p.z);
            },true),quilt);
            CampPart(kit,"Insulated footbox",CampSurface(18,3,(u,v)=>{
                var p=Cover(u,1);
                return V(p.x+.016f*Mathf.Sin(v*Mathf.PI),Mathf.Lerp(.125f,p.y,v),p.z);
            },true),quilt);
            CampPart(kit,"Padded draft collar",CampSurface(18,6,(u,v)=>{
                Vector3 p=Cover(u,0);
                return p+V(-.045f*v,.011f*Mathf.Sin(v*Mathf.PI)-.019f*v,0);
            },true),liner);
            for(int side=0;side<=1;side++)
            {
                int edge=side;
                CampPart(kit,"Bag sidewall",CampSurface(30,3,(u,v)=>{
                    var p=Cover(edge,u);return V(p.x,Mathf.Lerp(.119f,p.y,v),p.z);
                },true),quilt);
            }
            // A raised horseshoe rim leaves the lined head opening visible.
            Func<float,Vector3> hood=t=>{
                float a=Mathf.Lerp(.37f*Mathf.PI,1.63f*Mathf.PI,t);
                return V(-.648f+.285f*Mathf.Cos(a),.18f+.023f*Mathf.Sin(t*Mathf.PI),centreZ+.302f*Mathf.Sin(a));
            };
            for(int i=0;i<24;i++)
                CampTube(kit,hood(i/24f),hood((i+1)/24f),.025f,quilt);
            CampSoftCase(kit,"Hood pillow",V(-.72f,.187f,centreZ),V(.31f,.084f,.39f),M("Ivory"));
            Vector3 zip=Cover(1,.26f);
            for(int i=0;i<26;i++)
                CampTube(kit,Cover(1,i/26f),Cover(1,(i+1)/26f),.0039f,trim);
            CampTube(kit,zip,zip+V(-.035f,-.010f,.012f),.0044f,M("SpringSatinAlloy"));
        }

        static Vector3 AddCampChargingKit(Transform kit,Material amber,Material trim)
        {
            Material metal=M("SpringSatinAlloy");
            var warmgrey=M("CampOatCanvas");
            var graphite=Surface("CampPowerGraphite",new Color(.28f,.31f,.30f),.36f,.26f);
            // Everything sits on a small zipped gear pad along the right wall.
            CampSoftCase(kit,"Gear wallet",V(.814f,.063f,.222f),V(.285f,.037f,.49f),trim);
            CampSoftCase(kit,"USB power bank",V(.81f,.099f,.33f),V(.086f,.032f,.149f),graphite);
            Detail(kit,"Power key",V(.854f,.100f,.354f),V(.0035f,.006f,.023f),trim);
            Vector3 port=V(.81f,.101f,.255f);
            Detail(kit,"Recessed USB-C port",port,V(.012f,.005f,.003f),trim);
            Detail(kit,"USB-C plug collar",port+V(0,0,-.009f),V(.012f,.006f,.018f),metal);
            Detail(kit,"Moulded connector",port+V(0,0,-.018f),V(.014f,.009f,.021f),trim);
            for(int i=0;i<4;i++)
                Detail(kit,"Charge indicator",V(.784f+i*.008f,.1153f,.367f),V(.003f,.0014f,.003f),amber);
            Vector3 foot=V(.825f,.083f,.073f);
            void Cylinder(string name,float y,float diameter,float height,Material material)
            {
                Detail(kit,name,foot+Vector3.up*y,V(diameter,height*.5f,diameter),material,PrimitiveType.Cylinder);
            }
            Cylinder("Weighted lantern foot",.014f,.087f,.028f,trim);
            Cylinder("Charge socket housing",.042f,.080f,.038f,warmgrey);
            Cylinder("Diffuser lower ring",.058f,.082f,.004f,metal);
            Cylinder("Frosted LED lens",.093f,.072f,.074f,amber);
            Cylinder("Lens upper ring",.130f,.081f,.005f,metal);
            Cylinder("Vented lantern cap",.139f,.083f,.022f,trim);
            for(int i=0;i<4;i++)
            {
                float a=i*Mathf.PI*.5f;
                Vector3 rib=foot+V(.037f*Mathf.Cos(a),0,.037f*Mathf.Sin(a));
                CampTube(kit,rib+Vector3.up*.057f,rib+Vector3.up*.132f,.0023f,metal);
            }
            Vector3 Handle(float t)=>foot+V(.033f*Mathf.Cos(Mathf.PI*t),.147f+.044f*Mathf.Sin(Mathf.PI*t),0);
            for(int i=0;i<12;i++) CampTube(kit,Handle(i/12f),Handle((i+1)/12f),.0028f,metal);
            Vector3 socket=foot+V(0,.036f,.040f);
            Detail(kit,"Lantern charging plug",socket+V(0,0,.010f),V(.014f,.008f,.026f),trim);
            Vector3 start=port+V(0,0,-.027f), end=socket+V(0,0,.023f);
            Vector3 Cable(float t)
            {
                float k=1-t;
                return k*k*k*start+3*k*k*t*V(.741f,.079f,.163f)+3*k*t*t*V(.879f,.084f,.185f)+t*t*t*end;
            }
            for(int i=0;i<18;i++) CampTube(kit,Cable(i/18f),Cable((i+1)/18f),.0023f,trim);
            return foot+Vector3.up*.112f;
        }

        static void AddCampSeats(Transform kit)
        {
            foreach(float x in new[]{-.54f,.26f})
            {
                var seat=New(x<0?"Left floor cushion":"Right floor cushion",kit.TransformPoint(V(x,.118f,.30f)),kit);
                var station=seat.gameObject.AddComponent<VRC.SDK3.Components.VRCStation>();
                station.seated=true;
                station.PlayerMobility=VRC.SDKBase.VRCStation.Mobility.Immobilize;
                station.stationEnterPlayerLocation=New("Seat",seat.position,seat);
                station.stationExitPlayerLocation=New("Exit",kit.TransformPoint(V(x,.02f,1.53f)),seat);
                var box=seat.gameObject.AddComponent<BoxCollider>();
                box.center=V(0,.065f,0);box.size=V(.61f,.17f,.52f);box.isTrigger=true;
                var use=seat.gameObject.AddUdonSharpComponent<JejuCampFloorSeat>();
                use.station=station;use.seatAnchor=station.stationEnterPlayerLocation;
                use.eyeClearance=x<0?.68f:.75f;
                Sync(use);
                var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(use);
                backing.InteractionText="방석에 앉아 불멍하기";backing.proximity=1.70f;
                Record(backing);
            }
        }

        static void WeatherproofCamp(Transform kit,JejuTimeWeatherController weather,Material fly,Material patch)
        {
            var gravel=T("CampGravel").GetComponent<Renderer>();
            const string gravelPath=F+"CampShelteredGravel.mat";
            var variant=AssetDatabase.LoadAssetAtPath<Material>(gravelPath);
            if(!variant){
                variant=new Material(M("ScannedShoulder"));
                AssetDatabase.CreateAsset(variant,gravelPath);
            }
            variant.SetVector("_DryFootprint",new Vector4(kit.position.x,kit.position.z-.05f,1.19f,1.14f));
            gravel.sharedMaterial=variant;Record(gravel);Record(variant);
            var cloth=Shader.Find("Jeju/Weatherproof Fly");
            fly.shader=cloth;patch.shader=cloth;Record(fly);Record(patch);
            weather.courtyardShelter=kit;
            weather.outdoorWeatherMaterials=weather.outdoorWeatherMaterials.Where(m=>m).Concat(new[]{fly,patch,variant}).Distinct().ToArray();

            // Stacked trigger volumes follow the roof profile. They belong only to weather simulation.
            BoxCollider Shield(string name,float y,float width,float height,float depth,float z)
            {
                var t=New(name,kit.TransformPoint(V(0,y,z)),kit);
                t.gameObject.layer=2;
                var box=t.gameObject.AddComponent<BoxCollider>();
                box.isTrigger=true;box.size=V(width,height,depth);
                return box;
            }
            var shields=new[]{Shield("Dry hem",.17f,2.46f,.59f,2.48f,-.04f),
                Shield("Dry shoulders",.61f,2.18f,.55f,2.28f,-.055f),
                Shield("Dry ridge",.967f,1.48f,.53f,2.05f,-.06f)};
            var layers=new[]{weather.rainParticles,weather.rainSplashParticles,weather.snowParticles,
                weather.courtRainParticles,weather.courtSnowParticles,weather.eavesRainDripParticles,
                weather.eavesSlowDripParticles,weather.eavesRainSplashParticles,weather.eavesSnowDriftParticles,
                weather.breezePetalsParticles,weather.treeShedLeavesParticles};
            foreach(var ps in layers.Where(layer=>layer).Distinct()){
                var trigger=ps.trigger;trigger.enabled=true;
                trigger.inside=ParticleSystemOverlapAction.Kill;trigger.enter=ParticleSystemOverlapAction.Kill;
                foreach(var shield in shields) trigger.AddCollider(shield);
                Record(ps);
            }
            foreach(var ps in new[]{weather.courtRainParticles,weather.courtSnowParticles}){
                var pos=ps.transform.position;ps.transform.position=V(3.97f,pos.y,4.54f);
                var shape=ps.shape;shape.scale=V(9.26f,5.25f,.22f);
                var main=ps.main;main.maxParticles=ps==weather.courtRainParticles?260:350;
                var emission=ps.emission;emission.rateOverTime=ps==weather.courtRainParticles?244f:62f;
                Record(ps.transform);Record(ps);
            }
        }
    }
}
