using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace JejuCozyLoft.Editor{
public static partial class JejuGuestLayout{
    static bool FinishDeckWinter(){
        if(root.Find("CitrusCrown"))return false;
        var w=root.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<JejuTimeWeatherController>(true)).First();
        SpringPrefab("CitrusCrown","CitrusCrown",Vector3.zero);Hide(T("TangerineTree_Leaves"));
        SpringPrefab("BathWingRenderSkin","BathWingRenderSkin",Vector3.zero);
        foreach(var t in original.Where(t=>t&&(t.name.StartsWith("Bath_Wall_")||t.name.StartsWith("Wing_BathFascia_")))){
            var mf=t.GetComponent<MeshFilter>();if(!mf)continue;var source=mf.sharedMesh;
            var vertices=source.vertices.Select(t.TransformPoint).ToArray();var copy=UnityEngine.Object.Instantiate(source);
            for(int i=0;i<source.subMeshCount;i++){
                var tri=source.GetTriangles(i);var keep=new List<int>();for(int k=0;k<tri.Length;k+=3){
                    var a=vertices[tri[k]];var b=vertices[tri[k+1]];var c=vertices[tri[k+2]];var p=(a+b+c)/3;
                    bool wallFace=(Mathf.Abs(a.z-b.z)<.002f&&Mathf.Abs(a.z-c.z)<.002f&&(p.z<.365f||p.z>3.195f))||(Mathf.Abs(a.x-b.x)<.002f&&Mathf.Abs(a.x-c.x)<.002f&&p.x< -6.932f);
                    if(!wallFace){keep.Add(tri[k]);keep.Add(tri[k+1]);keep.Add(tri[k+2]);}
                }copy.SetTriangles(keep,i);
            }mf.sharedMesh=SaveBlockMesh(copy,"BathExterior_"+t.name);Record(mf);
        }
        foreach(float z in new[]{1.426f,2.493f})
            Shape("ShoeCabinetEndPanel",V(4.518f,1.17f,z),V(.306f,2.126f,.019f),M("CabinetOak"),true);
        Shape("ShoeCabinetWallScribe",V(4.681f,1.17f,1.425f),V(.025f,2.126f,.024f),M("CabinetOak"));
        var leaf=M("SpringCitrusLeaf");w.citrusLeaves=leaf;
        var basalt=M("SpringBasalt");var originalMat=M("Mat_JejuBasalt_Outdoor");
        basalt.shader=originalMat.shader;basalt.CopyPropertiesFromMaterial(originalMat);basalt.color=new Color(.78f,.80f,.81f);basalt.SetFloat("_BaseSmoothness",.17f);basalt.SetFloat("_ShadowFloor",.27f);Record(basalt);
        w.outdoorWeatherMaterials=w.outdoorWeatherMaterials.Where(m=>m).Concat(new[]{basalt}).Distinct().ToArray();
        var snow=Surface("SpringCoilSnow",new Color(.81f,.855f,.91f));snow.shader=Shader.Find("Jeju/CoilSnow");snow.SetFloat("_SnowAmount",0);Record(snow);w.coilSnow=snow;
        var dish=T("CoilSaucer").GetComponent<Renderer>().bounds;var center=dish.center;
        var drift=Shape("IncenseSnowCap",V(center.x,dish.max.y+.0045f,center.z),V(.169f,.037f,.170f),snow,false,PrimitiveType.Sphere);
        var ash=T("MosquitoCoil").GetComponent<Renderer>().bounds;
        var ps=New("CoilSmokeAtEmber",V(center.x-.02f,ash.max.y+.003f,center.z-.060f)).gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var m=ps.main;m.playOnAwake=false;m.startLifetime=new ParticleSystem.MinMaxCurve(1.35f,2.1f);m.startSize=new ParticleSystem.MinMaxCurve(.014f,.024f);m.startSpeed=0;m.startColor=new Color(.68f,.70f,.70f,.29f);m.maxParticles=16;m.simulationSpace=ParticleSystemSimulationSpace.World;
        var sh=ps.shape;sh.enabled=false;var vel=ps.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.World;vel.x=.027f;vel.y=.136f;vel.z=-.021f;
        var noise=ps.noise;noise.enabled=true;noise.strength=.025f;noise.frequency=.67f;noise.scrollSpeed=.21f;
        var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.54f,1,2.7f));
        var col=ps.colorOverLifetime;col.enabled=true;var grad=new Gradient();grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.80f,.17f),new GradientAlphaKey(.28f,.65f),new GradientAlphaKey(0,1)});col.color=grad;
        var smoke=M("SpringSmoke");if(!smoke){smoke=new Material(Shader.Find("Particles/Standard Unlit"));AssetDatabase.CreateAsset(smoke,F+"SpringSmoke.mat");smoke.SetFloat("_Mode",2);smoke.SetFloat("_SrcBlend",5);smoke.SetFloat("_DstBlend",10);smoke.SetFloat("_ZWrite",0);smoke.EnableKeyword("_ALPHABLEND_ON");smoke.renderQueue=3000;smoke.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(A+"Textures/fx_soft_glow.png");Record(smoke);}
        var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=smoke;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;w.incenseSmoke=ps;Sync(w);
        return true;
    }
}}

