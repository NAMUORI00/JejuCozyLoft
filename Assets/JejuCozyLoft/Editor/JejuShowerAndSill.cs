using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FinishShowerAndWindow()
        {
            bool changed=false;
            if(!root.Find("BedHeadElectricalModule")){
                var module=New("BedHeadElectricalModule",V(-.22f,2.68f,-2.790f));
                var enamel=Surface("BedsideSwitchIvory",new Color(.80f,.78f,.70f),.32f);
                var rocker=Surface("BedsideSwitchRocker",new Color(.73f,.71f,.64f),.37f);
                var dark=M("Mat_ObsidianBlack");
                GameObject Part(string id,Vector3 local,Vector3 size,Material mat,PrimitiveType type=PrimitiveType.Cube){
                    var part=Shape(id,module.position+local,size,mat,false,type);part.transform.SetParent(module,true);
                    part.GetComponent<Renderer>().allowOcclusionWhenDynamic=false;return part;
                }
                Part("BedsideDoublePlate",V(0,0,.009f),V(.166f,.109f,.018f),enamel);
                Part("BedsideToggleRecess",V(-.042f,0,.0185f),V(.055f,.070f,.003f),dark);
                var key=Part("BedsideToggle",V(-.042f,0,.0215f),V(.052f,.066f,.006f),rocker);key.transform.localRotation=Quaternion.Euler(-3,0,0);
                foreach(float y in new[]{-.024f,.024f}){
                    var socket=Part("BedsideSocketRim",V(.042f,y,.018f),V(.043f,.003f,.043f),rocker,PrimitiveType.Cylinder);socket.transform.localRotation=Quaternion.Euler(90,0,0);
                    var recess=Part("BedsideSocketWell",V(.042f,y,.0204f),V(.034f,.0009f,.034f),enamel,PrimitiveType.Cylinder);recess.transform.localRotation=socket.transform.localRotation;
                    foreach(float dx in new[]{-.0095f,.0095f}){
                        var pin=Part("BedsideContact",V(.042f+dx,y,.0216f),V(.0055f,.0007f,.0055f),dark,PrimitiveType.Cylinder);pin.transform.localRotation=socket.transform.localRotation;
                    }
                }
                foreach(var id in new[]{"Loft_BedDimmer_Plate","Loft_BedDimmer_Rocker","Loft_BedOutlet_Plate","Loft_BedOutlet_Out_+0.026","Loft_BedOutlet_Out_-0.026"}){
                    var oldFace=T(id).GetComponent<MeshRenderer>();oldFace.enabled=false;Record(oldFace);
                }
                changed=true;
            }
            if(!root.Find("TiedHouseholdBag")){
                var floor=T("Floor_Entryway_Tile").GetComponent<Renderer>().bounds;
                SpringPrefab("TiedHouseholdBag","TiedHouseholdBag",V(2.44f,floor.max.y,1.72f));
                changed=true;
            }
            if(!root.Find("TerraceJambWeatherstrip")){
                var jamb=T("Terrace_DoorFrame_R").GetComponent<Renderer>().bounds;
                var lead=T("Terrace_CafeDoor_Lead_RailB").GetComponent<Renderer>().bounds;
                Shape("TerraceJambWeatherstrip",V(jamb.max.x+.0055f,jamb.center.y,lead.center.z),V(.024f,jamb.size.y,.038f),M("Mat_ObsidianBlack"));
                changed=true;
            }
            if(root.Find("TerraceDrainedThreshold"))return FitShowerHardware() || changed;
            var panelNames=new[]{"Loft_BedOutlet_Out_+0.026","Loft_BedOutlet_Out_-0.026","Loft_BedOutlet_Plate","Loft_BedDimmer_Plate","Loft_BedDimmer_Rocker"};
            foreach(var n in panelNames){
                var obj=T(n);var flags=GameObjectUtility.GetStaticEditorFlags(obj.gameObject);
                GameObjectUtility.SetStaticEditorFlags(obj.gameObject,flags & ~(StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic|StaticEditorFlags.ContributeGI));
                var r=obj.GetComponent<MeshRenderer>();r.allowOcclusionWhenDynamic=false;r.lightmapIndex=-1;r.lightProbeUsage=LightProbeUsage.BlendProbes;Record(r);Record(obj.gameObject);
            }

            var near=T("Terrace_DoorFrame_L").GetComponent<Renderer>().bounds;
            var far=T("Terrace_DoorFrame_R").GetComponent<Renderer>().bounds;
            var span=near.center.x-far.center.x+.025f;
            var x=(near.center.x+far.center.x)/2;
            var metal=M("Mat_SteelAnthracite");var rubber=M("Mat_ObsidianBlack");
            Shape("TerraceDrainedThreshold",V(x,.001f,-2.826f),V(span,.021f,.167f),metal);
            foreach(var name in new[]{"Fixed","Mid","Lead"}){
                var lower=T("Terrace_CafeDoor_"+name+"_RailB");var b=lower.GetComponent<Renderer>().bounds;
                Shape("TerraceGuide"+name,V(x,.013f,b.center.z),V(span,.011f,.011f),metal);
                var seal=Shape("TerraceBrush"+name,V(b.center.x,b.min.y-.0035f,b.center.z+.007f),V(b.size.x+.002f,.022f,.010f),rubber);
                seal.transform.SetParent(lower,true);Record(seal.transform);
            }
            var shower=T("Shower_Mixer_Interact").GetComponent<JejuBathFixtureController>();
            var old=shower.flowVisual.GetComponent<Renderer>();if(old)Object.DestroyImmediate(old);
            var filter=shower.flowVisual.GetComponent<MeshFilter>();if(filter)Object.DestroyImmediate(filter);
            var ps=shower.primaryWaterParticles;ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            // Each nozzle emits separate, short falling streaks. The flow has no renderer fixed in space.
            var pos=new List<Vector3>();var normals=new List<Vector3>();var indices=new List<int>();
            for(int ring=0;ring<4;ring++){
                int count=new[]{1,8,14,21}[ring];
                for(int j=0;j<count;j++){
                    float a=Mathf.PI*2*j/count+ring*.37f;var v=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                    var center=v*(ring*.035f);var normal=(Vector3.forward+v*(ring*.012f)).normalized;
                    int first=pos.Count;
                    for(int k=0;k<3;k++){
                        float t=k*2*Mathf.PI/3;pos.Add(center+new Vector3(Mathf.Cos(t),Mathf.Sin(t),0)*.0008f);normals.Add(normal);indices.Add(first+k);
                    }
                }
            }
            var emitter=new Mesh{name="RainheadOrifices"};emitter.SetVertices(pos);emitter.SetNormals(normals);emitter.SetTriangles(indices,0);emitter.RecalculateBounds();
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Mesh;shape.mesh=SaveBlockMesh(emitter,"RainheadOrifices");shape.meshShapeType=ParticleSystemMeshShapeType.Vertex;shape.normalOffset=0;shape.alignToDirection=false;shape.randomDirectionAmount=.015f;shape.sphericalDirectionAmount=0;
            var main=ps.main;main.startSpeed=new ParticleSystem.MinMaxCurve(1.8f,2.5f);main.startSize=new ParticleSystem.MinMaxCurve(.0020f,.0043f);main.startLifetime=new ParticleSystem.MinMaxCurve(.58f,.72f);
            main.startColor=new ParticleSystem.MinMaxGradient(new Color(.79f,.85f,.87f,.37f),new Color(.90f,.93f,.94f,.60f));main.maxParticles=900;
            var emission=ps.emission;emission.rateOverTime=1160;
            var noise=ps.noise;noise.enabled=true;noise.strength=.018f;noise.frequency=.75f;noise.scrollSpeed=.22f;noise.quality=ParticleSystemNoiseQuality.Low;
            var ages=ps.colorOverLifetime;ages.enabled=true;var fade=new Gradient();
            fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(.4f,0),new GradientAlphaKey(1,.10f),new GradientAlphaKey(.81f,.69f),new GradientAlphaKey(.2f,1)});ages.color=fade;
            var streaks=ps.GetComponent<ParticleSystemRenderer>();streaks.renderMode=ParticleSystemRenderMode.Stretch;streaks.lengthScale=3.2f;streaks.velocityScale=.010f;streaks.cameraVelocityScale=0;streaks.minParticleSize=0;streaks.maxParticleSize=.024f;
            Record(ps);Record(streaks);
            FitShowerHardware();
            return true;
        }
    }
}
