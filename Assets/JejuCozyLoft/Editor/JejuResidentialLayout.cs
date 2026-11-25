using System;
using System.Collections.Generic;
using System.Linq;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using VRC.SDK3.Components;

namespace JejuCozyLoft.Editor
{
    public static class JejuResidentialLayout
    {
        const string Base = "Assets/JejuCozyLoft";
        static readonly Vector3 CounterOffset = new Vector3(3.67f, 0f, -0.62f);
        static readonly Vector3 IslandOffset = new Vector3(3.65f, 0f, -0.60f);

        public static void Apply(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            var world = roots.Single(x => x.name == "WorldRoot");
            if (world.transform.Find("KitchenWing") != null) return;
            var parts = roots.SelectMany(x => x.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform Find(string name) => parts.First(x => x.name == name);
            foreach (string name in new[] { "Architecture", "Furniture_1F", "Furniture_2F_Loft" })
            {
                var module = Find(name).gameObject;
                if (PrefabUtility.IsPartOfPrefabInstance(module))
                    PrefabUtility.UnpackPrefabInstance(module, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            }
            foreach (var t in parts)
            {
                string n = t.name;
                if (n.StartsWith("Kitchen_Island_") || n.StartsWith("Seat_Kitchen_Island_") ||
                    n.StartsWith("Prop_Tea") || n.StartsWith("Prop_Tangerine"))
                {
                    t.position += IslandOffset;
                    if (n.StartsWith("Kitchen_Island_Cord_"))
                    {
                        t.localScale = Vector3.Scale(t.localScale,new Vector3(1f,1.50f/2.15f,1f));
                        t.position -= Vector3.up * 0.325f;
                    }
                }
                else if (n.StartsWith("Kitchen_") || n.StartsWith("CC0_Kitchen_") || n.StartsWith("Home_KitchenOut") ||
                         n.StartsWith("SFX_WashTower") || n.StartsWith("WashTower_"))
                {
                    // A correctly assembled drum carries its laundry and drum mesh with it.
                    if (t.parent == null || t.parent.name != "WashTower_DrumPivot") t.position += CounterOffset;
                }
            }
            FitEntryAndBath(parts);
            Find("Wall_Left").gameObject.SetActive(false);
            Find("JejuGardenTree_04").position+=new Vector3(4.25f,0,.40f);
            Find("JejuGardenTree_05").position+=new Vector3(-3.65f,0,.25f);
            var originalLeaves=Find("Jeju_DeciduousTree_Leaves").gameObject;originalLeaves.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(originalLeaves);
            Find("Roof_Bath_Annex").gameObject.SetActive(false);
            Find("Baseboard_Left_Main").gameObject.SetActive(false);
            var wingAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Base + "/Models/KitchenWing.fbx");
            var wing = (GameObject)PrefabUtility.InstantiatePrefab(wingAsset, world.transform);
            wing.name = "KitchenWing";
            var localSurfaces=CreateInlandMaterials();
            foreach (var mr in wing.GetComponentsInChildren<MeshRenderer>())
            {
                string materialName = mr.sharedMaterial.name;
                if (mr.name.StartsWith("Court_Wall_") || mr.name.StartsWith("Court_GatePier")) materialName="Mat_JejuBasalt_Outdoor";

                var material = AssetDatabase.LoadAssetAtPath<Material>(Base + "/Materials/" + materialName + ".mat");
                if (material == null) throw new InvalidOperationException("Unknown kitchen surface: " + materialName);
                if(mr.name=="Inland_Hallasan")material=localSurfaces[0];
                else if(mr.name.StartsWith("Inland_") && materialName=="Mat_PlasterWall")material=localSurfaces[1];
                else if(mr.name.StartsWith("Court_Wall_") || mr.name.StartsWith("Court_GatePier"))material=localSurfaces[2];
                else if(mr.name=="Inland_Lane")material=localSurfaces[3];
                var surfaces=mr.sharedMaterials;
                for(int i=1;i<surfaces.Length;i++)
                {
                    var shared=AssetDatabase.LoadAssetAtPath<Material>(Base+"/Materials/"+surfaces[i].name+".mat");
                    if(shared!=null)surfaces[i]=shared;
                }
                surfaces[0]=material;
                mr.sharedMaterials=surfaces;
                GameObjectUtility.SetStaticEditorFlags(mr.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic |
                    StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.BatchingStatic);
                if(mr.name.StartsWith("Inland_")){
                    GameObjectUtility.SetStaticEditorFlags(mr.gameObject,StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.BatchingStatic);
                    mr.lightProbeUsage=LightProbeUsage.BlendProbes;
                }
                if (mr.name=="Court_Floor" || mr.name.StartsWith("Wing_Wall_") || mr.name.StartsWith("Wing_Junction_") || mr.name == "Wing_Floor" ||
                    mr.name == "Wing_WindowGlass" || mr.name == "Wing_Ceiling" || mr.name.StartsWith("Wing_Entry_")) mr.gameObject.AddComponent<BoxCollider>();
                PrefabUtility.RecordPrefabInstancePropertyModifications(mr.gameObject);
                PrefabUtility.RecordPrefabInstancePropertyModifications(mr);
            }
            var light = new GameObject("BakedFill_Kitchen");
            light.transform.SetParent(wing.transform);
            light.transform.position = new Vector3(6.55f,2.95f,-0.35f);
            var fill = light.AddComponent<Light>();
            fill.type=LightType.Point; fill.lightmapBakeType=LightmapBakeType.Baked;
            fill.intensity=1.65f; fill.range=6.7f; fill.color=new Color(1f,.92f,.80f);
            var probes = Find("Jeju_LightProbeGroup").GetComponent<LightProbeGroup>();
            var positions = probes.probePositions.ToList();
            foreach(float x in new[]{5.2f,7.9f})
                foreach(float z in new[]{-2.1f,.95f})
                    foreach(float y in new[]{.4f,1.65f,2.8f})
                        positions.Add(probes.transform.InverseTransformPoint(new Vector3(x,y,z)));
            probes.probePositions=positions.ToArray();
            var kill=Find("Interior_ParticleKillBox").GetComponent<BoxCollider>();
            var area = kill.bounds; area.Encapsulate(new Vector3(8.52f,2f,0f));
            area.Encapsulate(new Vector3(-6.96f,2f,0f));
            kill.center=kill.transform.InverseTransformPoint(area.center); kill.size=area.size;

            void Attach(string pivot, Func<string,bool> select)
            {
                var target=Find(pivot);
                foreach(var mesh in parts.Where(p=>p!=target && p.GetComponent<MeshRenderer>()!=null && select(p.name)))
                    if(mesh.parent!=target) mesh.SetParent(target,true);
            }
            Attach("Bath_Door_Pivot", n=>n=="Bath_Door_Panel" || n.StartsWith("Bath_Door_Frost") || n.StartsWith("Bath_Door_Handle"));
            Attach("Entry_SteelDoor_Pivot", n=>n.StartsWith("Entry_Door_") && n!="Entry_Door_Threshold");
            Attach("Jungmun_Mid_Pivot", n=>n.StartsWith("Jungmun_Leaf_Mid_"));
            Attach("Jungmun_Lead_Pivot", n=>n.StartsWith("Jungmun_Leaf_Lead_"));
            Attach("Terrace_CafeDoor_Mid_Pivot", n=>n.StartsWith("Terrace_CafeDoor_Mid_"));
            Attach("Terrace_CafeDoor_Lead_Pivot", n=>n.StartsWith("Terrace_CafeDoor_Lead_"));
            Attach("WashTower_DrumPivot", n=>n=="WashTower_WashDrum" || n.StartsWith("WashTower_Laundry"));
            Attach("FairyLights_Group", n=>n.StartsWith("FairyBulb_"));
            foreach(var pair in new[]{new[]{"Bath_Door_Panel","Bath_Door_Pivot","SFX_BathDoor"},new[]{"Entry_Door_Panel","Entry_SteelDoor_Pivot","SFX_SteelEntryDoor"}})
            {
                var leaf=Find(pair[0]).gameObject;
                var hinge = Find(pair[1]);
                // Keep the interactable collider on the leaf even after it swings open.
                if(leaf.GetComponent<BoxCollider>()==null) leaf.AddComponent<BoxCollider>();
                var ctrl=leaf.GetComponent<JejuDoorController>() ?? leaf.AddUdonSharpComponent<JejuDoorController>();
                bool bath = pair[0]=="Bath_Door_Panel";
                ctrl.pivotTransform=hinge; ctrl.isSlidingDoor=false; ctrl.startOpen=false;
                ctrl.closedAngle=0; ctrl.openAngle=bath ? 80f : 82f;
                var v=leaf.GetComponent<MeshRenderer>().bounds.center-hinge.position;
                var dest=Find(bath?"Bath_Floor_Tile":"Entry_Ext_Stoop").GetComponent<MeshRenderer>().bounds.center-hinge.position;
                if(Vector3.Dot(Quaternion.Euler(0,-ctrl.openAngle,0)*v,dest)>Vector3.Dot(Quaternion.Euler(0,ctrl.openAngle,0)*v,dest)) ctrl.openAngle=-ctrl.openAngle;
                ctrl.doorBlockingColliders=new Collider[0]; ctrl.sfxSource=Find(pair[2]).GetComponent<AudioSource>();
                ctrl.openClip=AssetDatabase.LoadAssetAtPath<AudioClip>(Base+"/Audio/sfx_door_open.wav");
                ctrl.closeClip=AssetDatabase.LoadAssetAtPath<AudioClip>(Base+"/Audio/sfx_door_close.wav");
                ctrl.closedInteractionText=bath?"화장실 문 열기":"현관문 열기"; ctrl.openInteractionText=bath?"화장실 문 닫기":"현관문 닫기";
                UdonSharpEditorUtility.CopyProxyToUdon(ctrl);
                EditorUtility.SetDirty(ctrl);
            }
            var slide=Find("Jungmun_InteractTrigger").GetComponent<JejuDoorController>();
            var fixedGlass=Find("Jungmun_Leaf_Fixed_Glass").GetComponent<MeshRenderer>().bounds.center;
            foreach(var pivot in new[]{slide.slideLeafMid,slide.slideLeafLead})
            {
                var pos=pivot.position;
                pos.x=fixedGlass.x+(pivot == slide.slideLeafMid ? .025f : .05f);
                pivot.position=pos;
            }
            slide.midOpenLocalPos=slide.slideLeafMid.localPosition;
            slide.leadOpenLocalPos=slide.slideLeafLead.localPosition;
            UdonSharpEditorUtility.CopyProxyToUdon(slide);
            EditorUtility.SetDirty(slide);
            var mirror=Find("JejuTerraceMirrorSystem").GetComponent<JejuMirrorController>();
            mirror.mirrorStatusLabels=new[]{Find("VerandaWindow_MirrorUI_Canvas"),Find("VerandaOutside_MirrorUI_Canvas")}
                .Select(t=>t.GetComponentsInChildren<UnityEngine.UI.Text>(true).First(q=>q.name=="MirrorSideLabel")).ToArray();
            UdonSharpEditorUtility.CopyProxyToUdon(mirror);
            EditorUtility.SetDirty(mirror);
            BuildBoundaries(world.transform);
            var descriptor=roots.SelectMany(g=>g.GetComponentsInChildren<VRCSceneDescriptor>(true)).First();
            descriptor.RespawnHeightY=-2f;
            var first=Find("SpawnPoint");
            var spawnPositions=new[]{new Vector3(3.99f,-.02f,1.96f),new Vector3(3.30f,-.02f,2.33f),new Vector3(2.60f,-.02f,1.92f)};
            var spawnPoints=new Transform[spawnPositions.Length];
            for(int i=0;i<spawnPoints.Length;i++)
            {
                var t=i==0?first:new GameObject("EntrySpawn_"+(i+1)).transform;
                if(i>0)t.SetParent(first.parent,false);
                t.position=spawnPositions[i];
                var view=new Vector3(4.12f,t.position.y,.45f)-t.position;
                t.rotation=Quaternion.LookRotation(view);
                spawnPoints[i]=t;
            }
            descriptor.spawns=spawnPoints;
            descriptor.spawnOrder=VRC.SDKBase.VRC_SceneDescriptor.SpawnOrder.Sequential;
            var camera=Find("Main Camera");
            camera.SetPositionAndRotation(first.position+Vector3.up*1.55f,first.rotation);
            EditorUtility.SetDirty(descriptor);
            PrefabUtility.RecordPrefabInstancePropertyModifications(descriptor);
            foreach(var t in parts.Where(t=>t!=null && PrefabUtility.IsPartOfPrefabInstance(t)))
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            FitCoastalWeather(parts,localSurfaces);
            JejuFrontageDetails.Apply(scene);
            ApplyFinishes();
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void FitEntryAndBath(Transform[] parts)
        {
            // Resize along the mesh axis aligned with the requested world axis, preserving the opposite edge.
            void Span(Transform t, Vector3 axis, float delta,float shift)
            {
                var renderer=t.GetComponent<MeshRenderer>();
                var old=renderer.bounds;
                float width=Vector3.Dot(old.size,axis);
                var local=t.InverseTransformDirection(axis);
                var weights=new Vector3(Mathf.Abs(local.x),Mathf.Abs(local.y),Mathf.Abs(local.z));
                int index=weights.x>weights.y && weights.x>weights.z?0:weights.y>weights.z?1:2;
                var scale=t.localScale; scale[index]*=(width+delta)/width; t.localScale=scale;
                t.position+=old.center+axis*shift-renderer.bounds.center;
            }
            foreach(var t in parts)
            {
                string n=t.name;
                if(n=="Floor_1F_EntryBridge" || n=="Floor_Entryway_Tile" || n=="Entry_Step_Trim_N") Span(t,Vector3.right,.86f,-.43f);
                else if(n=="Floor_1F_Main") Span(t,Vector3.right,-.86f,-.43f);
                else if(n.StartsWith("Entry_Partition_") || n.StartsWith("RosterPanel_") || n=="Entry_RosterPanel_Canvas" || n=="Entry_Step_Trim") t.position+=Vector3.left*.86f;
                else if(n=="Bath_Floor_Tile" || n=="Bath_Ceiling" || n=="Bath_Wall_North" || n=="Bath_Wall_South") Span(t,Vector3.right,.90f,-.45f);
                else if(n.StartsWith("Bath_Wall_East") || n.StartsWith("Bath_Clerestory") || n.StartsWith("Bath_Shower_") || n.StartsWith("Bath_Tub_") || n.StartsWith("CC0_Bath_") || n.StartsWith("Shower_") || n=="Bath_VentFan" || n=="Bath_Water_Surface" || n=="Bath_Faucet_Stream_Particles" || n=="Bath_WarmSteam_Particles" || n=="Bathtub_Faucet_Interact" || n=="SFX_Shower_Loop" || n=="SFX_BathFill_Loop") t.position+=Vector3.left*.90f;
                else if(n.StartsWith("Bath_Toilet_") || n.StartsWith("Bath_Towel")) t.position+=Vector3.left*.55f;
                else if(n.StartsWith("Bath_Vanity_") || n.StartsWith("Bath_Mirror_") || n=="Bath_CeilingLight" || n=="Lamp_Bathroom") t.position+=Vector3.left*.40f;
                else if(n=="RefProbe_Bathroom"){
                    t.position+=Vector3.left*.45f;
                    t.GetComponent<ReflectionProbe>().size+=Vector3.right*.90f;
                }
                else if(n=="Bath_Door_JambN" || n=="Bath_Door_Handle" || n=="Bath_Door_FrostStrip" || n=="Bath_Switch_Plate") t.position+=Vector3.back*.18f;
                else if(n=="Wall_Right_OverBathDoor" || n=="Bath_Door_Header" || n=="Bath_Door_Panel" || n=="Bath_Threshold") Span(t,Vector3.forward,.18f,-.09f);
                else if(n=="Wall_Right_North" || n=="Baseboard_Right_North") Span(t,Vector3.forward,-.18f,-.09f);
            }
        }

        static void BuildBoundaries(Transform world)
        {
            var shell=new GameObject("WalkableEnvelope").transform; shell.SetParent(world,false);
            void Box(string name,Vector3 center,Vector3 size)
            {
                var go=new GameObject(name); go.transform.SetParent(shell,false);
                go.transform.position=center; go.AddComponent<BoxCollider>().size=size;
            }
            // Corners of the joined main house, balcony, kitchen, entrance landing and bathroom in world X/Z.
            Vector2[] corners={
                new Vector2(-3.46f,-2.86f),new Vector2(-3.43f,-2.86f),new Vector2(-3.43f,-4.78f),
                new Vector2(1.53f,-4.78f),new Vector2(1.53f,-2.86f),new Vector2(4.76f,-2.86f),
                new Vector2(4.76f,-2.65f),new Vector2(8.44f,-2.65f),new Vector2(8.44f,1.48f),
                new Vector2(4.76f,1.48f),new Vector2(4.76f,7.10f),new Vector2(-.92f,7.10f),
                new Vector2(-.92f,2.86f),new Vector2(-3.46f,2.86f),new Vector2(-3.46f,3.14f),
                new Vector2(-6.88f,3.14f),new Vector2(-6.88f,.42f),new Vector2(-3.46f,.42f)};
            for(int i=0;i<corners.Length;i++){
                var a=corners[i]; var b=corners[(i+1)%corners.Length]; var m=(a+b)*.5f;
                Box("Perimeter_"+i,new Vector3(m.x,2.65f,m.y),new Vector3(Mathf.Abs(b.x-a.x)+.16f,7.5f,Mathf.Abs(b.y-a.y)+.16f));
            }
            void Slab(string name,float x0,float x1,float z0,float z1,float top){
                Box(name,new Vector3((x0+x1)*.5f,top-.16f,(z0+z1)*.5f),new Vector3(x1-x0,.32f,z1-z0));
            }
            Slab("MainFoundation",-3.53f,4.84f,-2.94f,2.94f,-.075f);
            Slab("KitchenFoundation",4.67f,8.50f,-2.72f,1.55f,-.025f);
            Slab("BathFoundation",-6.94f,-3.40f,.36f,3.20f,-.035f);
            Slab("LandingFoundation",3.00f,4.80f,2.78f,3.91f,-.065f);
            Slab("CourtFoundation",-.99f,4.83f,2.77f,7.18f,-.16f);
            Slab("DeckFoundation",-3.49f,1.59f,-4.84f,-2.77f,-.025f);
            Box("UpperLimit",new Vector3(.8f,6.15f,1.16f),new Vector3(15.8f,.30f,12.49f));
        }

        static Material[] CreateInlandMaterials()
        {
            Material Make(string name,string baseName,Color color,bool mountain=false)
            {
                var path=Base+"/Materials/Inland_"+name+".mat";
                var m=AssetDatabase.LoadAssetAtPath<Material>(path);
                var shader=Shader.Find("Jeju/InlandLandscape");
                if(shader==null)throw new InvalidOperationException("Landscape shader missing");
                if(m==null){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
                var source=AssetDatabase.LoadAssetAtPath<Material>(Base+"/Materials/Mat_"+baseName+".mat");
                m.mainTexture=source.mainTexture; m.color=color;
                if (mountain)
                    m.SetTexture("_ForestCanopy", AssetDatabase.LoadAssetAtPath<Texture2D>(Base + "/Textures/hallasan_forest.png"));
                m.SetFloat("_Mountain",mountain?1f:0f);EditorUtility.SetDirty(m);
                return m;
            }
            return new[]{
                Make("Hallasan","OreumFar",Color.white,true),
                Make("MineralRender","PlasterWall",new Color(.94f,.94f,.90f)),
                Make("Basalt","JejuBasalt_Outdoor",new Color(.49f,.49f,.46f)),
                Make("Lane","ConcreteTTP",new Color(.48f,.49f,.50f))};
        }

        static void FitCoastalWeather(Transform[] parts,Material[] localSurfaces)
        {
            var weather=parts.Select(t=>t.GetComponent<JejuTimeWeatherController>()).First(c=>c!=null);
            ParticleSystem DistantLayer(ParticleSystem source,string name,bool snow)
            {
                var ps=UnityEngine.Object.Instantiate(source);
                ps.name=name;
                ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.transform.position=new Vector3(-5f,snow?6.0f:7.3f,-24f);
                var shape=ps.shape;
                shape.scale=new Vector3(31f,15f,.75f);
                var main=ps.main;
                main.startSize=snow?new ParticleSystem.MinMaxCurve(.035f,.081f):new ParticleSystem.MinMaxCurve(.027f,.046f);
                main.startLifetime=snow?new ParticleSystem.MinMaxCurve(4.3f,6.2f):new ParticleSystem.MinMaxCurve(.55f,.85f);
                main.startColor=snow?new Color(.91f,.95f,1f,.61f):new Color(.78f,.86f,.94f,.40f);
                main.maxParticles=snow?440:270;
                var noise=ps.noise; noise.strength=snow ? .38f : .16f;noise.frequency=snow ? .19f : .27f;
                var emission=ps.emission; emission.rateOverTime=snow?64f:240f;
                var renderer=ps.GetComponent<ParticleSystemRenderer>();
                if(!snow){renderer.lengthScale=6.2f;renderer.velocityScale=.029f;}
                return ps;
            }
            weather.harborRainParticles=DistantLayer(weather.rainParticles,"Harbor_Rain",false);
            weather.harborSnowParticles=DistantLayer(weather.snowParticles,"Harbor_Snow",true);
            ParticleSystem CourtyardLayer(ParticleSystem source,string name,bool snow)
            {
                var ps=DistantLayer(source,name,snow);
                ps.transform.SetPositionAndRotation(new Vector3(1.93f,snow?4.1f:5.25f,5.48f),Quaternion.identity);
                var shape=ps.shape;shape.scale=new Vector3(5.16f,3.38f,.22f);shape.rotation=new Vector3(90f,0,0);
                var main=ps.main;main.maxParticles=snow?175:130;
                main.startSize=snow?new ParticleSystem.MinMaxCurve(.016f,.043f):new ParticleSystem.MinMaxCurve(.020f,.036f);
                var emission=ps.emission;emission.rateOverTime=snow?29f:119f;
                return ps;
            }
            weather.courtRainParticles=CourtyardLayer(weather.rainParticles,"Court_Rain",false);
            weather.courtSnowParticles=CourtyardLayer(weather.snowParticles,"Court_Snow",true);
            weather.outdoorWeatherMaterials=weather.outdoorWeatherMaterials.Concat(localSurfaces).ToArray();
            weather.reedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Base+"/Materials/Mat_ReedPlumeAlpha.mat");
            UdonSharpEditorUtility.CopyProxyToUdon(weather);
            EditorUtility.SetDirty(weather);
        }

        static void ApplyFinishes()
        {
            void Finish(string kind,float normal,float repeat,params string[] names)
            {
                string prefix=Base+"/Textures/finish_"+kind;
                var bump=AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"_norm.png");
                var gloss=AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"_metsmooth.png");
                if(!bump || !gloss) throw new InvalidOperationException("Missing surface maps: "+kind);
                foreach(string name in names){
                    var m=AssetDatabase.LoadAssetAtPath<Material>(Base+"/Materials/Mat_"+name+".mat");
                    if(m==null) throw new InvalidOperationException("Missing material: "+name);
                    m.SetTexture("_MetallicGlossMap",gloss); m.EnableKeyword("_METALLICGLOSSMAP"); m.SetFloat("_GlossMapScale",1f);
                    if(m.GetTexture("_BumpMap")==null){m.SetTexture("_BumpMap",bump);m.SetFloat("_BumpScale",normal);m.EnableKeyword("_NORMALMAP");}
                    // Detail UVs are independent of the albedo so labels and wood grain retain their original scale.
                    if(m.HasProperty("_DetailNormalMap")){
                        m.SetTexture("_DetailNormalMap",bump);
                        m.SetTextureScale("_DetailAlbedoMap",new Vector2(repeat,repeat));
                        m.SetFloat("_DetailNormalMapScale",normal*.55f);m.EnableKeyword("_DETAIL_MULX2");
                    }
                    EditorUtility.SetDirty(m);
                }
            }
            Finish("brushed",.16f,5f,"StainlessSteel","BambuAluminum","MetalDark");
            Finish("lacquer",.12f,6f,"CabinetCashmere","CabinetSage","KeycapAlpha","ObsidianBlack");
            Finish("woven",.21f,7f,"WovenRug","CushionA","CushionB","CushionCream");
            Finish("kraft",.24f,5f,"ParcelKraft");
        }
    }
}

