using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using VRC.SDK3.Components;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool BindSummitTerrain()
        {
            var weather=T("JejuSystems").GetComponent<JejuTimeWeatherController>();
            var terrain=T("Inland_Hallasan").GetComponent<Renderer>();
            if(weather.summitTerrain==terrain && weather.summitMaterial==terrain.sharedMaterial) return false;
            weather.summitTerrain=terrain;
            weather.summitMaterial=terrain.sharedMaterial;
            Sync(weather);
            return true;
        }

        static bool FitWeatherFronts()
        {
            if(root.Find("Coastal weather fronts")) return false;
            var rig=New("Coastal weather fronts",Vector3.zero);
            var weather=Object.FindObjectOfType<JejuTimeWeatherController>();
            var panel=Object.FindObjectOfType<JejuComfortPanelController>();
            var rooms=Object.FindObjectOfType<JejuRoomAcoustics>();
            Material Bank(string name,float shaft)
            {
                var path=F+name+".mat";
                var m=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!m){ m=new Material(Shader.Find("Jeju/WeatherBank"));AssetDatabase.CreateAsset(m,path); }
                m.SetFloat("_Shaft",shaft);Record(m);return m;
            }
            void Sheet(Transform group,Material m,Vector3 center,float width,float height,float yaw)
            {
                var sheet=GameObject.CreatePrimitive(PrimitiveType.Quad);
                sheet.name="Bank layer";Object.DestroyImmediate(sheet.GetComponent<Collider>());
                sheet.transform.SetParent(group,false);sheet.transform.position=center;
                sheet.transform.rotation=Quaternion.Euler(0,yaw,0);sheet.transform.localScale=V(width,height,1);
                var rr=sheet.GetComponent<MeshRenderer>();rr.sharedMaterial=m;rr.shadowCastingMode=ShadowCastingMode.Off;
                rr.receiveShadows=false;rr.lightProbeUsage=LightProbeUsage.Off;rr.reflectionProbeUsage=ReflectionProbeUsage.Off;
            }
            var harbor=New("Harbor fog",Vector3.zero,rig);
            weather.harborBankRoot=harbor.gameObject;weather.harborMist=Bank("HarborFogBank",0);
            for(int i=0;i<4;i++) Sheet(harbor,weather.harborMist,V(-3+3*i,-5.2f+i*.28f,-32-12*i),95+i*15,7+i*.9f,i%2==0?-7:6);

            var hills=New("Low hill cloud",Vector3.zero,rig);
            weather.hillBankRoot=hills.gameObject;weather.hillCloud=Bank("OreumCloudBank",0);
            foreach(string name in new[]{"Oreum_Right","Oreum_Left","Oreum_FarLeft"}){
                var b=T(name).GetComponent<Renderer>().bounds;
                Vector3 facing=Vector3.ProjectOnPlane(b.center,Vector3.up).normalized;
                float yaw=Quaternion.LookRotation(facing).eulerAngles.y;
                for(int i=0;i<2;i++){
                    var p=b.center-facing*(.31f-i*.18f)*Mathf.Max(b.size.x,b.size.z);
                    p.y=b.max.y-1.5f+i;
                    Sheet(hills,weather.hillCloud,p,Mathf.Max(b.size.x,b.size.z)*1.17f,b.size.y*.40f+3,yaw);
                }
            }
            var shaft=New("Passing coastal shower",Vector3.zero,rig);
            weather.showerBankRoot=shaft.gameObject;weather.showerShaft=Bank("CoastalShowerBank",1);
            Sheet(shaft,weather.showerShaft,V(23,10,-36),49,27,-22);
            Sheet(shaft,weather.showerShaft,V(13,11,-45),52,31,-11);
            Sheet(shaft,weather.showerShaft,V(-27,11,37),44,28,18);
            foreach(var group in new[]{harbor,hills,shaft})group.gameObject.SetActive(false);
            weather.summitMaterial=M("Inland_Hallasan");

            // Clone the courtyard system to retain its snow sprites and indoor exclusion triggers.
            var powder=Object.Instantiate(weather.courtSnowParticles,rig);
            powder.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);powder.name="Stone wall powder";
            powder.transform.SetPositionAndRotation(V(2.85f,.44f,7.85f),Quaternion.identity);
            var main=powder.main;main.playOnAwake=false;main.prewarm=false;main.maxParticles=125;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.7f,1.6f);main.startSpeed=0;main.gravityModifier=0;
            main.startSize=new ParticleSystem.MinMaxCurve(.014f,.038f);
            var shape=powder.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.rotation=Vector3.zero;shape.scale=V(8.3f,.48f,1.1f);
            var wind=powder.velocityOverLifetime;wind.enabled=true;wind.space=ParticleSystemSimulationSpace.World;
            wind.x=1.95f;wind.y=-.13f;wind.z=.67f;
            var noise=powder.noise;noise.enabled=true;noise.strength=.18f;
            var emission=powder.emission;emission.rateOverTime=0;
            weather.driftSnow=powder;

            AudioSource Ambience(string name,string clip,Vector3 p,bool loop,float near,float far)
            {
                var t=New(name,p,rig);var a=t.gameObject.AddComponent<AudioSource>();
                a.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(A+"Audio/"+clip+".wav");
                a.volume=0;a.loop=loop;a.playOnAwake=loop;a.dopplerLevel=0;a.spatialBlend=1;a.spatialize=true;
                a.minDistance=near;a.maxDistance=far;a.rolloffMode=AudioRolloffMode.Custom;
                a.SetCustomCurve(AudioSourceCurveType.CustomRolloff,AnimationCurve.EaseInOut(0,1,1,0));
                var v=t.gameObject.AddComponent<VRCSpatialAudioSource>();v.EnableSpatialization=true;
                v.UseAudioSourceVolumeCurve=true;v.Near=near;v.Far=far;v.Gain=0;
                var low=t.gameObject.AddComponent<AudioLowPassFilter>();low.lowpassResonanceQ=1;
                var gain=t.gameObject.AddComponent<AudioReverbFilter>();gain.reverbPreset=AudioReverbPreset.User;
                gain.room=gain.roomLF=gain.roomHF=gain.reflectionsLevel=gain.reverbLevel=-10000;gain.dryLevel=0;
                rooms.lowpass=rooms.lowpass.Append(low).ToArray();rooms.gain=rooms.gain.Append(gain).ToArray();return a;
            }
            weather.drizzleDrops=Ambience("Canvas and eaves","ambient_fine_drizzle",T("CourtTouringDome").position+Vector3.up*1.2f,true,2,19);
            weather.snowWhisper=Ambience("Powder on stone","ambient_windblown_snow",powder.transform.position,true,2,20);
            weather.offshoreRumble=Ambience("Offshore roll","ambient_offshore_rumble",V(-24,7,-96),false,38,245);
            panel.worldEffects=panel.worldEffects.Concat(new[]{weather.drizzleDrops,weather.snowWhisper,weather.offshoreRumble}).Distinct().ToArray();
            if(panel.movieQuietLabel){panel.movieQuietLabel.text="영상 로딩·재생 중에는 BGM만 음소거";Record(panel.movieQuietLabel);}
            Sync(rooms);Sync(panel);Sync(weather);return true;
        }
    }
}
