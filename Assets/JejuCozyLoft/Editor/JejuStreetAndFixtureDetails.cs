using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitShowerHardware()
        {
            if (root.Find("RainShowerHardware")) return false;
            var shower = T("Shower_Mixer_Interact").GetComponent<JejuBathFixtureController>();
            var cap = T("Bath_Shower_RainHead").GetComponent<Renderer>();
            cap.enabled = false; Record(cap);
            SpringPrefab("RainShowerHardware", "RainShowerHardware", shower.primaryWaterParticles.transform.position);
            SpringPrefab("BathHandsetKit", "BathHandsetKit", T("Mixer").GetComponent<Renderer>().bounds.center);
            return true;
        }

        static bool FitTrackerStation()
        {
            if (root.Find("TrackerChargingRack")) return false;
            foreach (var t in original.Where(t => t && (t.name.StartsWith("SlimeVR_Lower_") || t.name.StartsWith("SlimeVR_Upper_")
                || t.name.StartsWith("SlimeVR_Decal_") || t.name.StartsWith("SlimeVR_Strap_") || t.name.StartsWith("SlimeVR_LED_")
                || t.name == "SlimeVR_Dock_Tray" || t.name == "Elec_Cord_SolderToStrip" || t.name == "Elec_Cord_WBStripToWall"))) Hide(t);
            SpringPrefab("TrackerChargingRack", "TrackerChargingRack", Vector3.zero);
            return true;
        }

        static void PlaceLoftLightsAndSpeakers()
        {
            var slab=T("Loft_Floor_Slab").GetComponent<Renderer>().bounds;
            var targets=new[]{slab.center.x+1.16f,slab.center.x,slab.center.x-1.16f};
            for(int i=0;i<3;i++)
                foreach(string part in new[]{"Baffle","Trim","Glow"}){
                    var t=T("Loft_Downlight"+part+"_"+i);var center=t.GetComponent<Renderer>().bounds.center;
                    t.position+=V(targets[i]-center.x,0,slab.center.z-center.z);Record(t);
                }
            foreach(string n in new[]{"UnderLoft_Downlight_A","UnderLoft_Downlight_B"}){
                var r=T(n).GetComponent<Renderer>();r.enabled=false;Record(r);
            }
            for(int i=0;i<2;i++){
                var speaker=SpringPrefab("WallMonitorSpeaker",i==0?"WallMonitorLeft":"WallMonitorRight",V(i==0?-3.142f:4.421f,3.555f,2.526f));
                speaker.localScale=Vector3.one*1.23f;
                speaker.rotation=Quaternion.Euler(-17,i==0?-24:28,0);Record(speaker);
            }
            SpringPrefab("WallMonitorBrackets","WallMonitorBrackets",Vector3.zero);
        }

        static void AdjustGardenTrees(Func<float,float,float> ground)
        {
            // Reposition each complete tree about its basal vertices. Imported pivots are not necessarily at the root.
            void MoveTree(string id,float dx,float dz,float width){
                var t=T(id);var trunk=t.GetComponent<MeshRenderer>();var mesh=t.GetComponent<MeshFilter>().sharedMesh;
                var min=trunk.bounds.min.y;
                var sample=mesh.vertices.Select(t.TransformPoint).Where(v=>v.y<min+.085f).ToArray();
                if(sample.Length==0)return;
                var foot=sample.Aggregate(Vector3.zero,(sum,v)=>sum+v)/sample.Length;
                var local=t.InverseTransformPoint(foot);
                var destination=foot+V(dx,ground(foot.x+dx,foot.z+dz)-ground(foot.x,foot.z),dz);
                t.localScale=Vector3.Scale(t.localScale,V(width,1,width));
                t.position+=destination-t.TransformPoint(local);Record(t);
            }
            MoveTree("JejuGardenTree_07",-4.85f,-1.65f,.83f);
            MoveTree("JejuGardenTree_02",.83f,-.65f,.87f);
            // Brighter leaf edges retain their coverage through the mip chain on both sides of the card.
            foreach(var mat in new[]{M("Mat_TreeLeafCanopy"),M("Inland_Evergreens"),M("CoastalPineNeedles")}){
                if(!mat||!mat.mainTexture)continue;
                var imp=AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(mat.mainTexture)) as TextureImporter;
                float cut=mat.name=="Inland_Evergreens"?.42f:mat.name=="CoastalPineNeedles"?.27f:.29f;
                if(mat.HasProperty("_Cutoff")){mat.SetFloat("_Cutoff",cut);Record(mat);}
                if(imp){imp.mipmapEnabled=true;imp.mipMapsPreserveCoverage=true;imp.alphaTestReferenceValue=cut;imp.alphaIsTransparency=true;imp.filterMode=FilterMode.Trilinear;imp.anisoLevel=4;imp.SaveAndReimport();}
            }
            var crowns=root.gameObject.scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MeshRenderer>(true))
                .Where(r=>r.name.StartsWith("Crown_")&&r.enabled&&r.gameObject.activeInHierarchy).ToArray();
            foreach(var crown in crowns){
                var tree=crown.transform.parent;
                var trunk=tree.GetComponent<MeshRenderer>();
                var bounds=trunk.bounds;
                var points=tree.GetComponent<MeshFilter>().sharedMesh.vertices.Select(tree.TransformPoint).Where(v=>v.y<=bounds.min.y+.10f).ToArray();
                if(points.Length==0)continue;
                var foot=points.Aggregate(Vector3.zero,(sum,v)=>sum+v)/points.Length;
                foot.y=ground(foot.x,foot.z);
                int seed=tree.name.Aggregate(17,(a,c)=>(a*31+c)&0x7fff);
                string type=seed%2==0?"GardenBroadleafA":"GardenBroadleafB";
                var replacement=SpringPrefab(type,"Planted_"+tree.name,foot);
                float h=bounds.size.y;
                float spread=Mathf.Clamp((bounds.size.x+bounds.size.z)*.5f/h,.79f,1.24f);
                replacement.localScale=V(h*spread,h,h*spread);
                replacement.rotation=Quaternion.Euler(0,seed%360,0);Record(replacement);
                var rr=replacement.GetComponent<MeshRenderer>();rr.allowOcclusionWhenDynamic=false;Record(rr);
                trunk.enabled=false;crown.enabled=false;Record(trunk);Record(crown);
            }
        }

        static void FixCafeLettering()
        {
            var r=T("CafeRoom").GetComponent<MeshRenderer>();var f=r.GetComponent<MeshFilter>();
            var mesh=UnityEngine.Object.Instantiate(f.sharedMesh);var uv=mesh.uv;var p=mesh.vertices;var n=mesh.normals;
            int sub=Array.FindIndex(r.sharedMaterials,m=>m&&m.name=="CafeLettering");
            foreach(int i in mesh.GetTriangles(sub).Distinct()){
                if(n[i].x<-.8f)uv[i].x=1-uv[i].x;
                p[i]+=n[i]*.015f;
            }
            mesh.uv=uv;mesh.vertices=p;mesh.RecalculateBounds();mesh.RecalculateTangents();
            f.sharedMesh=SaveBlockMesh(mesh,"ReadableCafeFascia");Record(f);
            var tex=(TextureImporter)AssetImporter.GetAtPath(F+"BaramgyeolSign.png");tex.filterMode=FilterMode.Trilinear;tex.wrapMode=TextureWrapMode.Clamp;tex.anisoLevel=8;tex.SaveAndReimport();
        }

        static void PlaceStreetSignals(JejuTimeWeatherController weather,Func<float,float,float> ground)
        {
            var signal=M("JunctionSignalLenses");
            if(!signal){signal=new Material(Shader.Find("Jeju/Timed Junction Lens"));AssetDatabase.CreateAsset(signal,F+"JunctionSignalLenses.mat");}
            var shell=M("Mat_MetalDark");var galv=M("SpringSatinAlloy");
            var pos=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            void Head(string id,float x,float z,float heading,bool side){
                float y=ground(x,z);
                var origin=V(x,y,z);var yaw=Quaternion.Euler(0,heading,0);
                Vector3 W(float a,float b,float c)=>origin+yaw*V(a,b,c);
                float mount=side?2.19f:4f;
                SpringRod(id+"Mast",W(0,-.04f,0),W(0,mount+.15f,0),side?.074f:.107f,galv);
                if(!side)SpringRod(id+"Arm",W(0,mount+.12f,0),W(-1.22f,mount+.12f,0),.068f,galv);
                float hx=side?0:-1.13f;
                var housing=Shape(id+"Head",W(hx,mount,side?-.08f:0),side?V(.31f,.62f,.16f):V(.82f,.29f,.20f),shell);
                housing.transform.rotation=yaw;
                for(int j=0;j<3;j++){
                    if(side && j==1)continue;
                    float cx=side?0:hx+(1-j)*.26f;
                    float cy=side?mount+(1-j)*.15f:mount;
                    float cz=side?-.163f:-.103f;
                    var code=new Vector2((j+.5f)/3,side?.75f:.25f);
                    void Disk(float px,float py,float r){
                        int k=pos.Count;pos.Add(W(px,py,cz));uv.Add(code);
                        for(int i=0;i<=20;i++){
                            float a=i*Mathf.PI/10;pos.Add(W(px+r*Mathf.Cos(a),py+r*Mathf.Sin(a),cz));uv.Add(code);
                            if(i>0)tri.AddRange(new[]{k,k+i+1,k+i});
                        }
                    }
                    void Stroke(float x1,float y1,float x2,float y2,float width){
                        var v=new Vector2(y2-y1,x1-x2).normalized*width;int k=pos.Count;
                        pos.Add(W(cx+x1+v.x,cy+y1+v.y,cz));pos.Add(W(cx+x1-v.x,cy+y1-v.y,cz));
                        pos.Add(W(cx+x2+v.x,cy+y2+v.y,cz));pos.Add(W(cx+x2-v.x,cy+y2-v.y,cz));
                        for(int n=0;n<4;n++)uv.Add(code);
                        tri.AddRange(new[]{k,k+1,k+2,k+2,k+1,k+3});
                    }
                    if(side){
                        float stride=j==0?.016f:.058f;Disk(cx,cy+.078f,.024f);
                        Stroke(0,.045f,0,-.016f,.024f);
                        foreach(int s in new[]{-1,1}){
                            Stroke(s*.009f,-.014f,s*stride,-.095f,.012f);
                            Stroke(s*.017f,.038f,s*(stride+.012f),-.003f,.009f);
                        }
                    }else Disk(cx,cy,.096f);
                    var brow=Shape(id+"Visor"+j,W(cx,cy+.115f,cz-.033f),V(.210f,.016f,.09f),shell);brow.transform.rotation=yaw;
                }
            }
            Head("CrossWestbound",-.87f,BusRoadZ(-.87f)+3.10f,-95,false);Head("CrossEastbound",.87f,BusRoadZ(.87f)-3.10f,85,false);
            Head("WalkNorth",-.64f,BusRoadZ(-.64f)+3.42f,0,true);Head("WalkSouth",.64f,BusRoadZ(.64f)-3.42f,180,true);
            var o=New("ControlledCrossingLenses",Vector3.zero);var g=new Mesh();g.SetVertices(pos);g.SetUVs(0,uv);g.SetTriangles(tri,0);g.RecalculateBounds();
            o.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(g,"JunctionLensFaces");o.gameObject.AddComponent<MeshRenderer>().sharedMaterial=signal;
            weather.junctionSignals=signal;
        }

        static bool FinishStreetAndLivingDetails(Scene scene)
        {
            if(root.Find("WallMonitorLeft"))return false;
            var coast=new GroundPatch(T("Jeju_Hillside_Terrain"));var hill=new GroundPatch(T("Inland_Hallasan"));
            float Ground(float x,float z)=>hill.Height(x,z,coast.Height(x,z,-.3f));
            PlaceLoftLightsAndSpeakers();
            AdjustGardenTrees(Ground);
            foreach(var side in new[]{"Eastern","Western"}){
                var id=side+"RidgeWoodland";var trees=SpringPrefab(id,id,Vector3.zero).GetComponent<MeshRenderer>();
                trees.shadowCastingMode=ShadowCastingMode.Off;trees.allowOcclusionWhenDynamic=false;Record(trees);
            }
            FixCafeLettering();
            SpringPrefab("GardenHousePorchJoinery","GardenHousePorchJoinery",Vector3.zero);
            var carport=T("SolarCarport").GetComponent<MeshRenderer>();
            var roof=carport.GetComponent<MeshFilter>();int sub=Array.FindIndex(carport.sharedMaterials,m=>m&&m.name=="SolarCarportGlass");
            var p=roof.sharedMesh.vertices;var center=roof.sharedMesh.GetTriangles(sub).Select(i=>roof.transform.TransformPoint(p[i]).y).ToArray();
            var header=SpringPrefab("SolarCanopyHeaders","SolarCanopyHeaders",V(.73f,(center.Min()+center.Max())*.5f-2.777f,15.75f));
            header.rotation=Quaternion.Euler(0,-4,0);Record(header);

            var dining=T("CharcoalDiningRoom");var old=dining.position;
            var dst=V(-23.8f,Ground(-23.8f,36.4f)+.17f,36.4f);var delta=dst-old;
            dining.position=dst;Record(dining);
            var plinth=T("DoldamCharcoalGrill");plinth.position+=delta;Record(plinth);
            var originalHome=T("WestGardenFlats");var home=UnityEngine.Object.Instantiate(originalHome.gameObject,root);
            home.name="GateLaneResidence";home.transform.localScale=Vector3.one*.83f;
            var homeBox=home.GetComponent<Renderer>().bounds;
            home.transform.position+=V(.25f-homeBox.center.x,Ground(.25f,37.65f)-homeBox.min.y-.24f,37.65f-homeBox.center.z);Record(home.transform);
            var oldStop=T("BusShelter");Hide(oldStop);
            SpringPrefab("WindbreakBusShelter","WindbreakBusShelter",V(7.32f,Ground(7.32f,33.89f)+.06f,33.89f));
            var weather=scene.GetRootGameObjects().SelectMany(t=>t.GetComponentsInChildren<JejuTimeWeatherController>(true)).First();
            var lamps=new List<Light>(weather.duskFixtures??new Light[0]);
            for(int i=2;i<=6;i++){
                float x=-66+i*17.5f,z=28.6f+2.15f*Mathf.Sin(x*.044f)+3.72f;
                var l=Lamp("BusRouteLamp"+i,V(x,Ground(x,z)+4.628f,z-.89f),0,10.8f);
                l.type=LightType.Spot;l.spotAngle=106;l.transform.rotation=Quaternion.Euler(74,180,0);l.color=new Color(1,.865f,.693f);l.enabled=false;lamps.Add(l);
            }
            weather.duskFixtures=lamps.ToArray();Sync(weather);

            var concrete=M("ResidentialConcrete");
            foreach(var r in scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MeshRenderer>(true)).Where(r=>r.enabled)){
                if(!new[]{"SurveyedGateLane","EastLane","WestLane","GateLaneLink","WestPullOff","EastPullOff","ServiceDrive"}.Contains(r.name))continue;
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++)if(mats[i]&&(mats[i].name=="ScannedLane"||mats[i].name=="ScannedRoad"||mats[i].name=="CoastAsphalt"))mats[i]=concrete;
                r.sharedMaterials=mats;r.lightmapIndex=-1;r.realtimeLightmapIndex=-1;r.lightProbeUsage=LightProbeUsage.BlendProbes;
                var flags=GameObjectUtility.GetStaticEditorFlags(r.gameObject);GameObjectUtility.SetStaticEditorFlags(r.gameObject,flags&~StaticEditorFlags.ContributeGI);
                Record(r);Record(r.gameObject);
            }
            return true;
        }
    }
}
