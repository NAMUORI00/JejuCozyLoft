using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using Object=UnityEngine.Object;
namespace JejuCozyLoft.Editor {
public static partial class JejuGuestLayout {
    static Transform SpringPrefab(string asset,string name,Vector3 pos){
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(F+"Spring_"+asset+".prefab");
        if(!prefab)throw new Exception("Missing built mesh "+asset);
        var t=((GameObject)PrefabUtility.InstantiatePrefab(prefab,root)).transform;
        t.name=name;t.position=pos;Record(t);return t;
    }
    static void SpringRod(string name,Vector3 a,Vector3 b,float diameter,Material m){
        var rod=Shape(name,(a+b)/2,V(diameter,(b-a).magnitude/2,diameter),m,false,PrimitiveType.Cylinder);
        rod.transform.up=(b-a).normalized;
    }
    static void SpringHeight(Transform t,float bottom,float top){
        var r=t.GetComponent<Renderer>();float factor=(top-bottom)/r.bounds.size.y;
        var s=t.localScale;s.y*=factor;t.localScale=s;t.position+=Vector3.up*(bottom-r.bounds.min.y);Record(t);
    }
    static void FinishEntranceJoinery(){
        var h=T("Jungmun_Frame_Top").GetComponent<Renderer>().bounds;
        SpringHeight(T("Entry_Partition_Top"),h.min.y,h.max.y);
        SpringHeight(T("Entry_Partition_Glass"),1.064f,h.min.y+.001f);
        for(int i=0;i<5;i++)SpringHeight(T("Entry_Partition_Slat_"+i),1.06f,h.min.y+.003f);
        SpringHeight(T("Wing_Entry_Head"),h.min.y,h.max.y);
        SpringHeight(T("Wing_Entry_Post"),0,h.min.y+.001f);
        SpringHeight(T("Wing_Entry_Sidelight"),.45f,h.min.y+.002f);
        var wood=M("Mat_WalnutVeneer");var rubber=M("Mat_MetalDark");
        void Plinth(string name,float x1,float x2,float z1,float z2){
            Shape(name,V((x1+x2)/2,-.078f,(z1+z2)/2),V(x2-x1,.17f,z2-z1),wood,true);
        }
        Plinth("VestibuleFrontLeftPlinth",2.125f,3.444f,2.763f,2.925f);
        Plinth("VestibuleFrontRightPlinth",4.376f,4.836f,2.763f,2.925f);
        Plinth("VestibuleCabinetWallPlinth",4.680f,4.83f,1.39f,2.793f);
        Plinth("VestibulePartitionPlinth",2.130f,2.235f,1.395f,2.788f);
        Plinth("VestibuleFixedSidelightPlinth",2.178f,3.093f,1.401f,1.463f);
        var door=T("Entry_Door_Panel");
        var sweep=Shape("EntranceDoorSweeper",V(3.91f,-.0315f,2.839f),V(.874f,.027f,.043f),rubber);sweep.transform.SetParent(door,true);
        // Thin jamb stops bridge the wall return to each edge of the outer door.
        foreach(float x in new[]{3.457f,4.363f})Shape("EntranceJambStop",V(x,.993f,2.854f),V(.040f,2.079f,.044f),wood);
        var entry=T("EntryCeilingDiffuser").GetComponent<Renderer>();float ex=entry.bounds.center.x,ez=entry.bounds.center.z;
        float Ceiling(Transform t,float x,float z){var mf=t.GetComponent<MeshFilter>();return new GroundPatch(t).Height(x,z,-100);}
        float y=Ceiling(T("Ceiling_Wood_Left"),ex,ez);if(y<3)throw new Exception("No ceiling over entry light");
        SpringRod("EntryPendantCable",V(ex,entry.bounds.max.y-.003f,ez),V(ex,y+.012f,ez),.016f,rubber);
        Shape("EntryCeilingRose",V(ex,y-.007f,ez),V(.115f,.024f,.115f),wood,false,PrimitiveType.Cylinder);
        Shape("EntryLampSocket",V(ex,entry.bounds.max.y+.015f,ez),V(.062f,.019f,.062f),rubber,false,PrimitiveType.Cylinder);
        foreach(var suffix in new[]{"0","1"}){
            var cord=T("Kitchen_Island_Cord_"+suffix).GetComponent<Renderer>().bounds;
            Shape("IslandPendantCanopy",V(cord.center.x,3.476f,cord.center.z),V(.078f,.012f,.078f),rubber,false,PrimitiveType.Cylinder);
        }
    }
    static void FinishGardenLights(Scene scene){
        var w=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<JejuTimeWeatherController>(true)).First();
        var lights=w.duskFixtures.Where(v=>v).ToList();var wood=M("Mat_WoodDark");var metal=M("Mat_MetalDark");
        void Hanging(string label,float x,float z,Transform roof,float drop){
            // The underside is the first roof triangle encountered by an upward ray from the deck.
            var mf=roof.GetComponent<MeshFilter>();var m=mf.sharedMesh;var vs=m.vertices.Select(roof.TransformPoint).ToArray();
            float y=float.PositiveInfinity;var tr=m.triangles;
            for(int k=0;k<tr.Length;k+=3){
                var p=vs[tr[k]];var a=vs[tr[k+1]]-p;var b=vs[tr[k+2]]-p;float det=a.x*b.z-a.z*b.x;
                if(Mathf.Abs(det)<1e-7f)continue;
                float u=((x-p.x)*b.z-(z-p.z)*b.x)/det,v=(a.x*(z-p.z)-a.z*(x-p.x))/det;
                if(u>=0&&v>=0&&u+v<=1)y=Mathf.Min(y,p.y+u*a.y+v*b.y);
            }
            if(float.IsInfinity(y))throw new Exception("Unattached lantern "+label);
            float cy=y-drop-.125f;
            Shape(label+"Rose",V(x,y-.004f,z),V(.075f,.014f,.075f),metal);
            SpringRod(label+"Cord",V(x,cy+.113f,z),V(x,y+.003f,z),.011f,metal);
            Shape(label+"Paper",V(x,cy,z),V(.102f,.108f,.102f),w.duskDiffuser,false,PrimitiveType.Cylinder);
            foreach(float yy in new[]{-.121f,.121f})Shape(label+"TimberCap",V(x,cy+yy,z),V(.157f,.016f,.157f),wood);
            foreach(float xx in new[]{-.067f,.067f})foreach(float zz in new[]{-.067f,.067f})Shape(label+"CornerRail",V(x+xx,cy,z+zz),V(.009f,.239f,.009f),wood);
            for(int k=-1;k<=1;k++){float h=cy+k*.062f;
                foreach(float off in new[]{-.066f,.066f}){Shape(label+"Lattice",V(x+off,h,z),V(.009f,.006f,.135f),wood);Shape(label+"Lattice",V(x,h,z+off),V(.135f,.006f,.009f),wood);}
            }lights.Add(Lamp(label+"Glow",V(x,cy-.13f,z),0,1.8f));
        }
        Hanging("DeckHanji",.68f,-4.37f,T("Veranda_Rafter_-0.68"),.085f);
        Hanging("AnnexHanji",.72f,5.66f,T("AnnexRoof"),.142f);
        w.duskFixtures=lights.ToArray();Sync(w);
        var coilDelta=V(-.34f,-.008f,-1.09f);
        foreach(var n in new[]{"CoilStand","CoilSaucer","MosquitoCoil"}){var t=T(n);t.position+=coilDelta;Record(t);}
        Hide(T("CC0_Veranda_TeaTable"));
    }
    static void RoadsideEquipment(){
        foreach(var n in new[]{"WestPullOff","EastPullOff","ServiceDrive","CoastalSpringCourt","BondedDoldam","SideMeadow0","SideMeadow1","SideMeadow2","SideMeadow3"})SpringPrefab(n,n,Vector3.zero);
        foreach(var t in original.Where(t=>t&&(t.name.StartsWith("BasaltStone_")||t.name.StartsWith("Court_Wall_")))){
            var r=t.GetComponent<MeshRenderer>();if(r){r.enabled=false;Record(r);}
        }
        foreach(var n in new[]{"ParkedHatchback","ParkingBay","EastPassingBay"})Hide(T(n));
        var sx=SpringPrefab("SparkM400","HouseSpark2016",V(10.82f,-.2341f,.45f));
        sx.rotation=Quaternion.LookRotation(V(0,.013f,1),V(.031f,1,-.013f).normalized);Record(sx);
        var blue=SpringPrefab("SparkM400","LaneSpark2016",V(-14.2f,.084f,11.95f));
        blue.rotation=Quaternion.LookRotation(V(1,-.03252f,.04365f),V(.032f,1,.012f).normalized);Record(blue);
        var rb=blue.GetComponent<Renderer>();var paints=rb.sharedMaterials;int index=Array.FindIndex(paints,m=>m.name=="Spark_body1");
        paints[index]=Surface("Spark_LaneBlue",new Color(.17f,.30f,.42f),.53f,.23f);rb.sharedMaterials=paints;Record(rb);
        var suv=T("SportageInBay");var oldCenter=V(25.347f,-.27225f,5.865f);
        var oldA=V(2.734f,-.122f,-.365f);var oldB=V(.238f,.263f,1.675f);
        var q=Quaternion.LookRotation(V(1,-.023f,0),V(.023f,1,-.013f))*Quaternion.Inverse(Quaternion.LookRotation(oldA,Vector3.Cross(oldB,oldA)));
        suv.position=V(25.10f,-.295f,5.95f)+q*(suv.position-oldCenter);suv.rotation=q*suv.rotation;Record(suv);
        var annex=T("CourtyardAnnex");
        foreach(var t in annex.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Table")||t.name=="AnchorPlate"))Hide(t);
        var bench=SpringPrefab("SixPlaceBench","SixPlaceBench",V(.72f,-.092f,4.74f));bench.gameObject.AddComponent<MeshCollider>().sharedMesh=bench.GetComponent<MeshFilter>().sharedMesh;
    }
    static void WingUtilities(){
        var metal=M("Mat_MetalDark");var zinc=Surface("SpringZinc",new Color(.42f,.44f,.43f),.39f,.33f);
        var grey=Surface("SpringEnclosure",new Color(.67f,.68f,.64f),.3f,.16f);
        Shape("WingGutterBed",V(6.66f,3.567f,1.684f),V(3.98f,.026f,.112f),zinc);
        foreach(float z in new[]{1.633f,1.736f})Shape("WingGutterRim",V(6.66f,3.601f,z),V(3.99f,.075f,.017f),zinc);
        foreach(float x in new[]{4.68f,8.64f})Shape("WingGutterEnd",V(x,3.60f,1.685f),V(.022f,.084f,.117f),zinc);
        Vector3[] route={V(8.26f,3.57f,1.69f),V(8.26f,3.38f,1.69f),V(8.26f,3.24f,1.607f),V(8.26f,.08f,1.607f),V(8.26f,-.02f,1.76f)};
        for(int i=1;i<route.Length;i++)SpringRod("WingDownpipe",route[i-1],route[i],.083f,zinc);
        foreach(float y in new[]{.36f,1.61f,3.06f})Shape("DownpipeWallClip",V(8.26f,y,1.585f),V(.103f,.027f,.11f),metal);
        foreach(float x in new[]{5.64f,6.37f,7.10f})foreach(float z in new[]{-.98f,.33f}){
            Shape("PVPanelFrame",V(x,3.703f,z),V(.701f,.054f,1.218f),zinc);
            for(int i=0;i<3;i++)for(int k=0;k<5;k++)Shape("PVSiliconCells",V(x+(i-1)*.219f,3.735f,z+(k-2)*.231f),V(.213f,.009f,.224f),M("Mat_SolarBlue"));
            foreach(float zf in new[]{-.43f,.43f})Shape("PVFoot",V(x,3.656f,z+zf),V(.38f,.049f,.097f),metal);
        }
        Shape("PVInverter",V(5.57f,1.48f,1.648f),V(.47f,.58f,.174f),grey);
        Shape("PVDisconnect",V(5.996f,1.49f,1.617f),V(.194f,.294f,.114f),grey);
        Shape("PVInverterDisplay",V(5.57f,1.56f,1.737f),V(.188f,.058f,.012f),metal);
        Shape("PVStatus",V(5.58f,1.56f,1.745f),V(.032f,.008f,.003f),M("MeadowLeaf3"));
        for(int k=0;k<5;k++)Shape("PVInverterLouvre",V(5.57f,1.28f+k*.019f,1.739f),V(.23f,.006f,.008f),metal);
        SpringRod("PVSupply",V(5.57f,3.574f,1.586f),V(5.57f,1.731f,1.586f),.026f,zinc);
        SpringRod("PVReturn",V(5.70f,1.19f,1.603f),V(5.70f,1.01f,1.603f),.025f,zinc);
        SpringRod("PVReturn",V(5.70f,1.01f,1.603f),V(5.995f,1.01f,1.603f),.025f,zinc);
        SpringRod("PVReturn",V(5.995f,1.01f,1.603f),V(5.995f,1.36f,1.603f),.025f,zinc);
        foreach(float y in new[]{2,2.65f,3.26f})Shape("PVCableSaddle",V(5.57f,y,1.568f),V(.066f,.015f,.054f),metal);
    }
    static void FinishRoofAndTrolley(){FitDaylightRoof();SpringPrefab("PantryTrolley","FixedSnackTrolley",Vector3.zero);
            var hit=New("SnackTrolleyFrame",V(4.46f,.379f,-1.16f)).gameObject.AddComponent<BoxCollider>();hit.size=V(.305f,.754f,.39f);
            FinishDeckShadows();PlaceCondenser();FitDoorCloser();FitBedMirror();
        }
    static bool FitSpringVillage(Scene scene){
        bool clearGlass=false;
        foreach(var sheet in original.Where(t=>t && (t.name=="RainOnFixedGlass"||t.name=="RainOnMidGlass"||t.name=="RainOnLeadGlass")).ToArray()){
            UnityEngine.Object.DestroyImmediate(sheet.gameObject);clearGlass=true;
        }
        var climate=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<JejuTimeWeatherController>(true)).First();
        if(climate.rainWindowOverlayMaterial || climate.rainWindowOverlay){
            if(climate.rainWindowOverlay)Hide(climate.rainWindowOverlay.transform);
            climate.rainWindowOverlayMaterial=null;climate.rainWindowOverlay=null;Sync(climate);clearGlass=true;
        }
        bool stormAdded=!root.Find("CoastalThunder");
        if(stormAdded){
            var emitter=New("CoastalThunder",V(-9.6f,14f,-33f)).gameObject;
            var snd=emitter.AddComponent<AudioSource>();snd.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(F+"SpringDistantThunder.wav");snd.playOnAwake=false;snd.loop=false;
            snd.spatialBlend=.68f;snd.rolloffMode=AudioRolloffMode.Linear;snd.minDistance=8;snd.maxDistance=116;snd.dopplerLevel=0;
            climate.thunderSource=snd;Sync(climate);
            var mix=T("HouseSoundTransmission").GetComponent<JejuRoomAcoustics>();
            var lo=emitter.AddComponent<AudioLowPassFilter>();lo.lowpassResonanceQ=1;
            var gain=emitter.AddComponent<AudioReverbFilter>();gain.reverbPreset=AudioReverbPreset.User;gain.room=-10000;gain.roomHF=-10000;gain.roomLF=-10000;gain.reflectionsLevel=-10000;gain.reverbLevel=-10000;gain.dryLevel=0;
            mix.lowpass=mix.lowpass.Concat(new[]{lo}).ToArray();mix.gain=mix.gain.Concat(new[]{gain}).ToArray();Sync(mix);
            var comfort=scene.GetRootGameObjects().SelectMany(go=>go.GetComponentsInChildren<JejuComfortPanelController>(true)).First();
            comfort.worldEffects=comfort.worldEffects.Concat(new[]{snd}).ToArray();Sync(comfort);
        }
        bool micAdded=FitParkedMic();
        bool roofAdded=!root.Find("DaylightRoof");
        bool mediaAdded=!root.Find("MediaEquipment");
        if(mediaAdded){SpringPrefab("MediaEquipment","MediaEquipment",Vector3.zero);Hide(T("CC0_CassettePlayer"));}
        bool joineryAdded=!root.Find("UnderStairJoinery");
        if(joineryAdded){
            var cabinet=SpringPrefab("UnderStairJoinery","UnderStairJoinery",Vector3.zero);
            cabinet.gameObject.AddComponent<MeshCollider>().sharedMesh=cabinet.GetComponent<MeshFilter>().sharedMesh;
            foreach(var t in original.Where(t=>t&&(t.name.StartsWith("UnderStair_")||t.name.StartsWith("UnderLoft_Wardrobe"))))Hide(t);
        }
        bool laundryAdded=!root.Find("LaundryNook");
        if(laundryAdded){
            SpringPrefab("LaundryNook","LaundryNook",Vector3.zero);
            var appliance=New("StylerCollision",V(8.01f,.865f,-2.263f));
            appliance.gameObject.AddComponent<BoxCollider>().size=V(.61f,1.73f,.48f);
            var hamper=New("HamperCollision",V(7.28f,.26f,-2.36f));hamper.gameObject.AddComponent<BoxCollider>().size=V(.46f,.52f,.32f);
            for(int i=0;i<6;i++)Hide(T("Kitchen_WoodSlatDivider_"+i));
        }
        if(root.Find("BondedDoldam")){
            if(roofAdded)FinishRoofAndTrolley();
            bool winterAdded=FinishDeckWinter();
            return stormAdded||clearGlass||winterAdded||laundryAdded||joineryAdded||mediaAdded||roofAdded||micAdded;
        }
        var hill=new GroundPatch(T("Inland_Hallasan"));var land=new GroundPatch(T("Jeju_Hillside_Terrain"));
        float grade=hill.Height(-5.43f,3.54f,land.Height(-5.43f,3.54f,-5));
        SpringPrefab("BoilerCourt","BathWingBoilerAndLPG",V(-5.43f,grade+.04f,3.33f));
        RoadsideEquipment();FinishEntranceJoinery();FinishGardenLights(scene);WingUtilities();
        FitKitchenWindows();FinishGardenPlants();TuneCoastMaterials();FitVanityMirror(scene);if(roofAdded)FinishRoofAndTrolley();FinishDeckWinter();RepairReflectionShaders(scene);
        return true;
    }
}}

