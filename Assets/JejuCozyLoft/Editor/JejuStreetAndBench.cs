using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool MatchFullLengthMirrorToVanity(JejuMirrorController controller)
        {
            var vanity = controller.vanityMirror;
            var living = controller.mirrorHQ;
            var source = new SerializedObject(vanity.GetComponent<VRC.SDKBase.VRC_MirrorReflection>());
            var reflection = living.GetComponent<VRC.SDKBase.VRC_MirrorReflection>();
            var target = new SerializedObject(reflection);
            foreach (var setting in new[] {
                "m_ReflectLayers", "mirrorResolution", "maximumAntialiasing", "m_DisablePixelLights",
                "TurnOffMirrorOcclusion", "customShader", "cameraClearFlags", "customSkybox", "customClearColor"
            })
                target.CopyFromSerializedPropertyIfDifferent(source.FindProperty(setting));

            bool changed = target.ApplyModifiedPropertiesWithoutUndo();
            if (changed) Record(reflection);
            var surface = living.GetComponent<MeshRenderer>();
            var silveredGlass = vanity.GetComponent<MeshRenderer>().sharedMaterial;
            if (surface.sharedMaterial != silveredGlass)
            {
                surface.sharedMaterial = silveredGlass;
                Record(surface);
                changed = true;
            }
            return changed;
        }

        static bool FitStreetAndBench(Scene scene)
        {
            var main=original.Where(t=>t).Select(t=>t.GetComponent<JejuMirrorController>()).First(c=>c&&c.defaultFullLength);
            bool mirrorChanged=MatchFullLengthMirrorToVanity(main);
            if(root.Find("GardenGableSoffits")) return FitLaneMarkingsAndLining(scene) || mirrorChanged;
            var all=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MeshRenderer>(true)).ToArray();
            MeshRenderer Find(string n)=>all.First(r=>r.name==n);
            void Disable(MeshRenderer r){r.enabled=false;Record(r);}
            foreach(var id in new[]{"KitchenGasAndExtraction","KitchenSpunPendants","PantryRiceSupply","MortisedCounterStools","ElectronicsServiceTools","GardenGableSoffits","WingGableLinings","EasternHamlets","WesternHamlets","NeighbourParcelWalls","VillageOverheadLines"})
                SpringPrefab(id,id,Vector3.zero);
            var stay=SpringPrefab("FoldedDoorStay","FoldedDoorStay",Vector3.zero);
            stay.SetParent(Find("Entry_Door_Stopper").transform.parent,true);Record(stay);
            var cafe=Find("BaramgyeolCafe");var dining=Find("DoldamCharcoalGrill");
            var cafeRoom=SpringPrefab("CafeRoom","CafeRoom",cafe.transform.position);cafeRoom.rotation=cafe.transform.rotation;Record(cafeRoom);
            var grill=SpringPrefab("CharcoalDiningRoom","CharcoalDiningRoom",V(2.85f,dining.bounds.max.y-4.37f,37.3f));grill.rotation=Quaternion.Euler(0,3,0);Record(grill);
            // Retain the restaurant's masonry plinth, separate entrance approach and roof flues.
            var originalGrill=dining.GetComponent<MeshFilter>();var shell=UnityEngine.Object.Instantiate(originalGrill.sharedMesh);
            for(int sub=0;sub<shell.subMeshCount;sub++){
                var t=shell.GetTriangles(sub);var v=shell.vertices;var keep=new List<int>();
                for(int j=0;j<t.Length;j+=3){
                    float y=(dining.transform.TransformPoint(v[t[j]]).y+dining.transform.TransformPoint(v[t[j+1]]).y+dining.transform.TransformPoint(v[t[j+2]]).y)/3-grill.position.y;
                    if(y<.125f||y>3.51f)keep.AddRange(new[]{t[j],t[j+1],t[j+2]});
                }shell.SetTriangles(keep,sub,false);
            }
            originalGrill.sharedMesh=SaveBlockMesh(shell,"GrillPlinthAndFlues");Record(originalGrill);
            var obsolete=new HashSet<string>{"Kitchen_RangeHood","Kitchen_Induction_Glass","Kitchen_Burner_A","Kitchen_Burner_B","IslandCounterStools","Entry_Door_Stopper","BaramgyeolCafe","GrillDiningWindow","CoastalGardenCanopies","Solder_Iron_Handle","Solder_Iron_Tip","Solder_Iron_Cord","GardenWalls"};
            foreach(var r in all)
                if(obsolete.Contains(r.name)||r.name.StartsWith("Wing_HeaderTrim_")||r.name.StartsWith("Kitchen_Island_Shade_")||r.name.StartsWith("Kitchen_Island_Bulb_")||r.name.StartsWith("PowerWire_")||r.name.StartsWith("Inland_ServiceCable")||(r.name.StartsWith("Multimeter_")&&!r.name.Contains("Lead"))) Disable(r);
            Find("Kitchen_RangeHood_Flue").sharedMaterial=M("SpringSatinAlloy");Record(Find("Kitchen_RangeHood_Flue"));
            foreach(var r in all.Where(r=>r.enabled&&r.name.StartsWith("Roof_Slope_")&&r.bounds.max.x>4.84f))TrimRoofAtWing(r);
            main.mirrorLQ.SetActive(false);main.mirrorHQ.SetActive(false);Record(main.mirrorLQ);Record(main.mirrorHQ);
            ReplantCanopies(all);
            FinishRoadHierarchy(all);
            // Closed static shells alone qualify as occluders. Keep stand-alone props, moving cloth and foliage
            // under normal camera frustum culling, including when their original FBX pivot is outside the view.
            foreach(var r in scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MeshRenderer>(true))){
                var go=r.gameObject;var flags=GameObjectUtility.GetStaticEditorFlags(go);
                bool solid=r.enabled&&go.activeInHierarchy&&r.name.StartsWith("Wall_")&&!r.name.Contains("Door")&&!r.name.Contains("Glass")&&r.bounds.size.magnitude>2;
                var after=flags&~StaticEditorFlags.OccluderStatic;
                if(solid)after|=StaticEditorFlags.OccluderStatic;
                bool protectedView=r.name.Contains("Canop")||r.name.Contains("Tree")||r.name.Contains("Pine")||r.name.Contains("Condenser")||r.name.Contains("Bedside")||r.name.Contains("Curtain");
                if(protectedView){after &= ~StaticEditorFlags.OccludeeStatic;r.allowOcclusionWhenDynamic=false;Record(r);}
                if(flags!=after){GameObjectUtility.SetStaticEditorFlags(go,after);Record(go);}
            }
            FitLaneMarkingsAndLining(scene);
            return true;
        }

        struct RoofVertex {public Vector3 p,n;public Vector2 uv,light;}
        static void TrimRoofAtWing(MeshRenderer r)
        {
            var mf=r.GetComponent<MeshFilter>();var src=mf.sharedMesh;
            var vv=src.vertices;var nn=src.normals;var uv=src.uv;var lm=src.uv2;
            var dst=new Mesh();var p=new List<Vector3>();var n=new List<Vector3>();var u=new List<Vector2>();var l=new List<Vector2>();var groups=new List<List<int>>();
            Vector3 World(RoofVertex v)=>r.transform.TransformPoint(v.p);
            List<RoofVertex> Clip(List<RoofVertex> input,Func<RoofVertex,float> distance,bool inside){
                var result=new List<RoofVertex>();if(input.Count==0)return result;
                var a=input[input.Count-1];var da=distance(a)*(inside?1:-1);
                foreach(var b in input){float db=distance(b)*(inside?1:-1);
                    if((da>=0)!=(db>=0)){var t=da/(da-db);result.Add(new RoofVertex{p=Vector3.Lerp(a.p,b.p,t),n=Vector3.Lerp(a.n,b.n,t).normalized,uv=Vector2.Lerp(a.uv,b.uv,t),light=Vector2.Lerp(a.light,b.light,t)});}
                    if(db>=0)result.Add(b);a=b;da=db;
                }return result;
            }
            Func<RoofVertex,float>[] planes={a=>World(a).x-4.78f,a=>World(a).z+2.68f,a=>1.51f-World(a).z,a=>4.36f+(World(a).z+.58f)*(.74f/2.23f)-World(a).y,a=>4.36f-(World(a).z+.58f)*(.74f/2.23f)-World(a).y};
            for(int sub=0;sub<src.subMeshCount;sub++){
                var idx=new List<int>();groups.Add(idx);var tri=src.GetTriangles(sub);
                for(int j=0;j<tri.Length;j+=3){
                    var poly=new List<RoofVertex>();for(int k=j;k<j+3;k++){int i=tri[k];poly.Add(new RoofVertex{p=vv[i],n=nn[i],uv=uv.Length==vv.Length?uv[i]:Vector2.zero,light=lm.Length==vv.Length?lm[i]:Vector2.zero});}
                    foreach(var plane in planes){
                        var keep=Clip(poly,plane,false);int first=p.Count;
                        if(keep.Count>=3){foreach(var v in keep){p.Add(v.p);n.Add(v.n);u.Add(v.uv);l.Add(v.light);}for(int k=1;k<keep.Count-1;k++)idx.AddRange(new[]{first,first+k,first+k+1});}
                        poly=Clip(poly,plane,true);if(poly.Count<3)break;
                    }
                }
            }
            dst.SetVertices(p);dst.SetNormals(n);dst.SetUVs(0,u);if(lm.Length>0)dst.SetUVs(1,l);dst.subMeshCount=groups.Count;
            for(int k=0;k<groups.Count;k++)dst.SetTriangles(groups[k],k,false);dst.RecalculateBounds();dst.RecalculateTangents();
            mf.sharedMesh=SaveBlockMesh(dst,r.name=="Roof_Slope_Left"?"JoinedWingRoof":"JoinedWingCeiling");Record(mf);
        }

        static void ReplantCanopies(MeshRenderer[] originals)
        {
            var leaves=M("Mat_TreeLeafCanopy");
            foreach(var trunk in originals.Where(r=>r.enabled&&r.gameObject.activeInHierarchy&&r.sharedMaterial&&r.sharedMaterial.name.StartsWith("Mat_CC0_island_tree")&&(r.name.StartsWith("JejuGardenTree_")||r.name.StartsWith("CC0_CoastalPine_")))){
                var filter=trunk.GetComponent<MeshFilter>();var mesh=filter.sharedMesh;var vertices=mesh.vertices;
                var points=mesh.GetTriangles(0).Distinct().Select(i=>trunk.transform.TransformPoint(vertices[i])).ToArray();
                if(points.Length==0)continue;
                var bounds=trunk.bounds;
                var tips=points.Where(v=>v.y>bounds.min.y+bounds.size.y*.60f).OrderByDescending(v=>v.y).ToArray();
                if(tips.Length==0)continue;
                var pos=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();var normals=new List<Vector3>();
                var random=new System.Random(trunk.name.Aggregate(37,(seed,ch)=>unchecked(seed*31+ch)));
                var centers=new List<Vector3>();
                for(int attempt=0;attempt<900&&centers.Count<74;attempt++){
                    var q=tips[random.Next(tips.Length)];
                    if(centers.Any(e=>(q-e).sqrMagnitude<Mathf.Pow(bounds.size.y*.078f,2)))continue;
                    centers.Add(q);
                    for(int spray=0;spray<4;spray++){
                        float angle=(float)random.NextDouble()*6.283f;
                        var outward=V(Mathf.Cos(angle),0,Mathf.Sin(angle));var right=Vector3.Cross(Vector3.up,outward);
                        float length=bounds.size.y*(.139f+.053f*(float)random.NextDouble());
                        var foot=q-outward*.058f;var head=q+(outward*.71f+Vector3.up*.79f)*length;
                        var side=right*length*.48f;var start=pos.Count;
                        foreach(var v in new[]{foot-side,foot+side,head+side,head-side}){pos.Add(v-bounds.center);normals.Add((outward*.45f+Vector3.up*.8f).normalized);}
                        uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
                        indices.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
                    }
                }
                var foliage=new Mesh();foliage.SetVertices(pos);foliage.SetNormals(normals);foliage.SetUVs(0,uv);foliage.SetTriangles(indices,0);foliage.RecalculateBounds();foliage.RecalculateTangents();
                var target=New("Crown_"+trunk.name,bounds.center);target.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(foliage,"Crown_"+trunk.name);
                target.SetParent(trunk.transform,true);var rr=target.gameObject.AddComponent<MeshRenderer>();rr.sharedMaterial=leaves;rr.allowOcclusionWhenDynamic=false;
            }
        }

        static void FinishRoadHierarchy(MeshRenderer[] all)
        {
            var concrete=Surface("ResidentialConcrete",Color.white,.15f,0,"ResidentialConcreteLabel");concrete.mainTextureScale=Vector2.one*1.8f;Record(concrete);
            var asphalt=M("ScannedRoad");var asphaltCopy=M("BusRouteAsphalt");
            if(!asphaltCopy){asphaltCopy=new Material(asphalt);AssetDatabase.CreateAsset(asphaltCopy,F+"BusRouteAsphalt.mat");}
            asphaltCopy.color=new Color(.55f,.57f,.59f);Record(asphaltCopy);
            foreach(var r in all.Where(r=>r.name=="CrossVillageRoad"||r.name=="Jeju_Olle_CobbleLane"||new[]{"SurveyedGateLane","EastLane","WestLane","GateLaneLink","WestPullOff","EastPullOff"}.Contains(r.name))){
                var mats=r.sharedMaterials;for(int j=0;j<mats.Length;j++)if(mats[j]&&mats[j].name=="ScannedRoad")mats[j]=asphaltCopy;else if(mats[j]&&mats[j].name=="ScannedLane")mats[j]=concrete;
                r.sharedMaterials=mats;Record(r);
            }
            var rd=new GroundPatch(all.First(r=>r.name=="CrossVillageRoad").transform);float Axis(float x)=>28.6f+2.15f*Mathf.Sin(x*.044f);
            var v=new List<Vector3>();var uv=new List<Vector2>();var groups=new[]{new List<int>(),new List<int>()};
            void Decal(Vector2[] corners,int sub,GroundPatch surface,float lift){
                int k=v.Count;foreach(var q in corners)v.Add(V(q.x,surface.Height(q.x,q.y,-.3f)+lift,q.y));uv.AddRange(new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right});
                bool up=Vector3.Cross(v[k+1]-v[k],v[k+2]-v[k]).y>0;groups[sub].AddRange(up?new[]{k,k+1,k+2,k,k+2,k+3}:new[]{k,k+2,k+1,k,k+3,k+2});
            }
            Vector2 RoadPoint(float x,float offset)=>new Vector2(x,Axis(x)+offset);
            for(float x=3.4f;x<14.2f;x+=1.6f)
                Decal(new[]{RoadPoint(x,.47f),RoadPoint(x+.91f,.47f),RoadPoint(x+.91f,.58f),RoadPoint(x,.58f)},0,rd,.028f);
            Decal(new[]{RoadPoint(7.91f,2.61f),RoadPoint(10.0f,2.61f),RoadPoint(10.0f,1.09f),RoadPoint(7.91f,1.09f)},1,rd,.026f);
            var geo=new Mesh();geo.SetVertices(v);geo.SetUVs(0,uv);geo.subMeshCount=2;for(int i=0;i<2;i++)geo.SetTriangles(groups[i],i,false);geo.RecalculateBounds();geo.RecalculateNormals();
            var go=New("BusStopRoadPaint",Vector3.zero).gameObject;go.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(geo,"BusStopRoadPaint");
            var glyph=Surface("BusRoadStencil",Color.white,.06f,0,"BusPaint");glyph.SetFloat("_Mode",1);glyph.SetOverrideTag("RenderType","TransparentCutout");glyph.EnableKeyword("_ALPHATEST_ON");glyph.renderQueue=2450;Record(glyph);
            var rr=go.AddComponent<MeshRenderer>();rr.sharedMaterials=new[]{M("Paper"),glyph};rr.shadowCastingMode=ShadowCastingMode.Off;
        }
    }
}
