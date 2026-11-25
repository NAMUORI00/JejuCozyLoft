using System.Collections.Generic;
using UnityEngine;
namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static void ServePancake(){
            foreach(string id in new[]{"Prop_Teapot","Prop_TeaMug_A","Prop_TeaMug_B","Kitchen_Island_Cup","Kitchen_Island_Tray"})Hide(T(id));
            var plate=New("WarmPancake",V(6.02f,.902f,-1.104f));
            var glaze=Surface("BreakfastStoneware",new Color(.79f,.803f,.746f),.52f);
            var crumb=Surface("SouffleCrumb",new Color(.91f,.71f,.422f),.085f);
            var toast=Surface("ToastedGriddleCrust",Color.white,.155f,0,"GriddleCrust");
            void Dish(string name,float[] radii,float[] heights,Material m,bool irregular,bool planar){
                var rings=new List<Vector3[]>();int steps=64;
                for(int j=0;j<radii.Length;j++){
                    var ring=new Vector3[steps];
                    for(int i=0;i<steps;i++){
                        float a=i*2*Mathf.PI/steps;
                        float r=radii[j]*(irregular?1+.013f*Mathf.Sin(5*a+.3f)+.009f*Mathf.Sin(9*a):1);
                        ring[i]=V(r*Mathf.Cos(a),heights[j]+(irregular?.0013f*Mathf.Sin(3*a)*r/.095f:0),r*Mathf.Sin(a));
                    }rings.Add(ring);
                }
                var mesh=RingSurface(rings,name!="GoldenTop",name!="AiryEdge");
                if(planar){var v=mesh.vertices;var uv=mesh.uv;for(int i=0;i<v.Length;i++)uv[i]=new Vector2(.5f+v[i].x/.202f,.5f+v[i].z/.202f);mesh.uv=uv;}
                var part=New(name,plate.position,plate);part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=m;
            }
            Dish("GlazedPlate",new[]{.070f,.076f,.124f,.129f,.127f,.112f,.092f,.001f},new[]{0,.002f,.010f,.016f,.019f,.017f,.010f,.010f},glaze,false,false);
            Dish("AiryEdge",new[]{.078f,.093f,.099f,.100f,.097f},new[]{.0105f,.014f,.019f,.029f,.034f},crumb,true,false);
            Dish("GoldenTop",new[]{.097f,.091f,.061f,.029f,.001f},new[]{.034f,.036f,.0385f,.0395f,.0396f},toast,true,true);
            BakeDetailGroup(plate);
            var steam=Object.Instantiate(T("CoilSmokeAtEmber").gameObject,plate).GetComponent<ParticleSystem>();
            steam.name="GriddleSteam";steam.transform.localPosition=V(0,.040f,0);
            steam.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=steam.main;main.playOnAwake=true;main.loop=true;main.startSpeed=.013f;main.startLifetime=new ParticleSystem.MinMaxCurve(1.05f,1.65f);
            main.startSize=new ParticleSystem.MinMaxCurve(.014f,.029f);main.startColor=new Color(.95f,.94f,.90f,.23f);main.simulationSpace=ParticleSystemSimulationSpace.Local;main.maxParticles=12;
            var shape=steam.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.034f;
            var emission=steam.emission;emission.enabled=true;emission.rateOverTime=4.2f;
            var vel=steam.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.Local;vel.y=.095f;vel.x=.011f;vel.z=.002f;
            var n=steam.noise;n.enabled=true;n.strength=.016f;n.frequency=1.15f;steam.gameObject.SetActive(true);Record(steam);
        }
    }
}
