using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using VRC.SDKBase.Network;
using O=UnityEngine.Object;
using Trim=JejuWaterfront.Trim;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    [MenuItem("Jeju/Loft/Fit the olle gate")]
    public static void FitOlleGate()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=A+"Scenes/JejuCozyLoft.unity" || O.FindObjectOfType<JejuOlleGate>())return;
        original=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        root=original.First(t=>t.name=="GuestHouseFixtures");
        var owner=New("Olle courtyard latch",V(2.785f,.347f,6.62f));
        var tap=owner.gameObject.AddComponent<BoxCollider>();
        tap.size=V(1.235f,.878f,.208f);
        tap.isTrigger=true;
        var gate=owner.gameObject.AddUdonSharpComponent<JejuOlleGate>();
        gate.insideLanding=New("Inside the jeongnang",V(2.788f,-.036f,5.17f));
        gate.latch=T("RecessedGateStop").GetComponent<BoxCollider>();
        gate.latch.enabled=true;
        // Keep a little toe room for the reader, including the very lowest row.
        // The solid stop must not catch hand or desktop pointers in front of the rails.
        int stopLayer=27;
        if(original.Any(v=>v.gameObject.layer==stopLayer&&v.gameObject!=gate.latch.gameObject)||
           Physics.GetIgnoreLayerCollision(10,stopLayer))throw new Exception("Occupied gate layer");
        gate.latch.gameObject.layer=stopLayer;
        Record(gate.latch.gameObject);
        gate.latch.center=V(0,.4f,-.15f);
        gate.latch.size=V(1.67f,7.5f,.454f);
        Record(gate.latch);

        // Retain both stone posts and all three rails in their original sockets.
        gate.poles=new Transform[3];gate.closed=new Vector3[3];
        for(int i=0;i<3;i++){
            var pole=T("Court_Jeongnang_Rail_"+i);
            GameObjectUtility.SetStaticEditorFlags(pole.gameObject,0);
            gate.poles[i]=pole;gate.closed[i]=pole.position;
            Record(pole.gameObject);
        }
        gate.click=owner.gameObject.AddComponent<AudioSource>();
        gate.click.playOnAwake=false;
        gate.click.volume=.51f;
        gate.click.spatialBlend=1;
        gate.click.rolloffMode=AudioRolloffMode.Linear;
        gate.click.maxDistance=5.2f;
        gate.click.minDistance=.62f;
        gate.moveClip=AssetDatabase.LoadAssetAtPath<AudioClip>(A+"Audio/sfx_sliding_door.wav");
        if(!gate.moveClip)throw new Exception("Sliding rail audio");

        OlleWay(owner);
        OlleReader(owner,gate);
        gate.InteractionText="정낭 열기";
        Sync(gate);
        var udon=UdonSharpEditorUtility.GetBackingUdonBehaviour(gate);
        udon.proximity=2.56f;
        udon.InteractionText="정낭 열기";
        Record(udon);
        ClearStreetNotices();
        var desc=O.FindObjectOfType<VRC.SDK3.Components.VRCSceneDescriptor>();
        desc.interactThruLayers |= 1 << (stopLayer-22);
        var prior=desc.NetworkIDCollection.Where(z=>z.gameObject).Select(z=>(z.gameObject,z.ID)).ToArray();
        var (_,added)=NetworkIDAssignment.ConfigureNetworkIDs(desc,out List<NetworkIDAssignment.SetErrorLocation> issues,NetworkIDAssignment.SetError.InvalidObject);
        foreach(var i in issues)throw new Exception("Unexpected object "+i.location.ID+" "+i.error);
        foreach(var q in prior)if(!desc.NetworkIDCollection.Any(z=>z.gameObject==q.gameObject&&z.ID==q.ID))throw new Exception("Network ID changed");
        Record(desc);
        Physics.SyncTransforms();
        Debug.Log("OLLE three poles, locked, personal reader, no street signs, IDs kept="+prior.Length+" new="+added.Count());
        EditorSceneManager.MarkSceneDirty(scene);
    }

    static void ClearStreetNotices()
    {
        var links=O.FindObjectsOfType<JejuShoreWalk>();
        if (links.Length!=9) throw new Exception("Unexpected street layout");
        // All nine GameObjects were assigned permanent SDK IDs. Keep only inert
        // holders to protect prior network assignments. No display, trigger or target.
        int index=0;
        foreach(var old in links.OrderBy(t=>t.transform.position.x).ThenBy(t=>t.transform.position.z)){
            var obj=old.gameObject;
            var ub=UdonSharpEditorUtility.GetBackingUdonBehaviour(old);
            old.destination=null;
            old.InteractionText="";
            Sync(old);
            ub.InteractionText="";
            ub.enabled=false;
            old.enabled=false;
            Record(ub);Record(old);
            foreach(var hit in obj.GetComponents<Collider>())O.DestroyImmediate(hit);
            for(int i=obj.transform.childCount-1;i>=0;i--)O.DestroyImmediate(obj.transform.GetChild(i).gameObject);
            obj.name="Reserved network ID "+(++index);
            obj.SetActive(false);
            Record(obj);
        }
        // The four blue arrows were baked into a shared street mesh. Remove all
        // faces of their backings and their posts, leaving lights and stone intact.
        var plates=original.Where(t=>t && t.name=="Village direction").ToArray();
        if(plates.Length!=4)throw new Exception("Direction group");
        var centres=plates.Select(t=>t.position-t.forward*(-.034f)).ToArray();
        var verge=T("Basalt verges and lamps").GetComponent<MeshFilter>();
        var mesh=O.Instantiate(verge.sharedMesh);mesh.name="Stone verges";
        var vert=mesh.vertices;var colour=mesh.colors;var tri=mesh.GetTriangles(0);
        var keep=new List<int>();int signs=0,poles=0;
        for(int i=0;i<tri.Length;i+=3){
            Vector3 p=verge.transform.TransformPoint((vert[tri[i]]+vert[tri[i+1]]+vert[tri[i+2]])/3);
            int tag=Mathf.RoundToInt(colour[tri[i]].r*16f);
            bool board=false,post=false;
            if(tag==14||tag==8)foreach(var c in centres){
                float x=Mathf.Abs(p.x-c.x),z=Mathf.Abs(p.z-c.z);
                if(tag==14&&x<.62f&&z<.055f&&Mathf.Abs(p.y-c.y)<.15f)board=true;
                if(tag==8&&x<.046f&&z<.046f&&p.y<c.y+.15f&&p.y>c.y-2.45f)post=true;
            }
            if(board){signs++;continue;}
            if(post){poles++;continue;}
            keep.Add(tri[i]);keep.Add(tri[i+1]);keep.Add(tri[i+2]);
        }
        if(signs!=40||poles!=48)throw new Exception("Direction boards and posts "+signs+" "+poles);
        mesh.SetTriangles(keep,0);
        verge.sharedMesh=IslandDrive.Save(mesh,F+"Stone verges.asset");
        Record(verge);
        foreach(var plate in plates)O.DestroyImmediate(plate.gameObject);
        // Retain the windbreak, roof, seat, glass and lighting only.
        var stop=T("WindbreakBusShelter");var frame=stop.GetComponent<MeshFilter>();
        var renderer=stop.GetComponent<MeshRenderer>();
        var mats=renderer.sharedMaterials;
        if(mats.Length!=8||mats[6].name!="ShelterRouteLabel"||mats[7].name!="ShelterFasciaLabel")
            throw new Exception("Unrecognised shelter");
        var roof=O.Instantiate(frame.sharedMesh);roof.name="Clear windbreak";
        var layer=roof.GetTriangles(1);var pts=roof.vertices;var body=new List<int>();
        for(int t=0;t<layer.Length;t+=3){
            bool InFrame(int index){
                Vector3 p=stop.TransformPoint(pts[layer[index]]);
                return (p.x>7.75f&&p.x<8.51f&&p.z>34.49f&&p.z<34.59f&&p.y>1.7f&&p.y<2.52f)||
                    (p.x>6.22f&&p.x<8.42f&&p.z>32.92f&&p.z<33.025f&&p.y>2.91f&&p.y<3.20f);
            }
            if(InFrame(t)&&InFrame(t+1)&&InFrame(t+2))continue;
            body.Add(layer[t]);body.Add(layer[t+1]);body.Add(layer[t+2]);
        }
        if(layer.Length-body.Count!=72)throw new Exception("Shelter trims "+(layer.Length-body.Count));
        roof.SetTriangles(body,1);roof.subMeshCount=6;
        frame.sharedMesh=IslandDrive.Save(roof,F+roof.name+".asset");
        renderer.sharedMaterials=mats.Take(6).ToArray();
        foreach(var c in stop.GetComponents<MeshCollider>()){
            c.sharedMesh=frame.sharedMesh;Record(c);
        }
        Record(frame);Record(renderer);
        Debug.Log("STREET CLEAN 9 links, 4 arrows and posts, 2 boards");
    }

    static void OlleWay(Transform owner)
    {
        var guard=T("Perimeter_10").GetComponent<BoxCollider>();
        var b=guard.bounds;
        if(Mathf.Abs(b.center.z-7.09f)>.01f || Mathf.Abs(b.center.x-3.89f)>.01f)throw new Exception("Changed yard");
        void Piece(BoxCollider hit,float x0,float x1){
            hit.transform.position=V((x0+x1)*.5f,b.center.y,b.center.z);
            hit.size=V(x1-x0,b.size.y,b.size.z);
            Record(hit);Record(hit.transform);
        }
        Piece(guard,b.min.x,2.187f);
        Piece(New("Yard wall east wing",Vector3.zero,owner).gameObject.AddComponent<BoxCollider>(),3.386f,b.max.x);

        var old=T("Village walk limits").GetComponent<MeshCollider>();
        var copy=O.Instantiate(old.sharedMesh);
        copy.name="Olle pavement opening";
        var v=copy.vertices;var ix=copy.triangles;
        var keep=new List<int>();
        // Three double sided kerb guards only, between two surveyed junctions.
        for(int j=0;j<ix.Length;j+=3){
            var q=(v[ix[j]]+v[ix[j+1]]+v[ix[j+2]])/3f;
            if(q.x>1.796f && q.x<3.63f && q.z>10.08f && q.z<10.24f)continue;
            keep.Add(ix[j]);keep.Add(ix[j+1]);keep.Add(ix[j+2]);
        }
        if(ix.Length-keep.Count!=36)throw new Exception("Kerb opening "+(ix.Length-keep.Count));
        copy.SetTriangles(keep,0);
        old.sharedMesh=IslandDrive.Save(copy,F+copy.name+".asset");
        Record(old);
        // A narrow crossing with a flare to meet the pavement. Both ends overlap
        // the previous invisible rail. Nothing opens into the traffic loop.
        void Side(Vector3 a,Vector3 z){
            var t=New("Gate passage",.5f*(a+z)+Vector3.up*2.61f,owner);
            t.rotation=Quaternion.LookRotation(z-a);
            t.gameObject.AddComponent<BoxCollider>().size=V(.085f,6.3f,Vector3.Distance(a,z)+.136f);
        }
        Side(V(2.118f,0,6.53f),V(2.118f,0,7.49f));
        Side(V(2.118f,0,7.49f),V(1.789f,0,10.136f));
        Side(V(3.46f,0,6.53f),V(3.46f,0,7.49f));
        Side(V(3.46f,0,7.49f),V(3.648f,0,10.21f));
        // A short sill under the drainage seam, without replacing any of the apron.
        var sill=New("Gate sill",V(2.782f,-.185f,7.122f),owner);
        sill.gameObject.AddComponent<BoxCollider>().size=V(1.242f,.119f,.23f);
    }

    static void OlleReader(Transform owner,JejuOlleGate gate)
    {
        var mat=T("Walkway fittings").GetComponent<MeshRenderer>().sharedMaterial;
        var kit=new Trim();
        Color32 Paint(int n,byte a=40)=>new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,a);
        var brass=Paint(0xB99C6C);
        var bronze=Paint(0x6B5948);
        var casework=Paint(0x263637);
        var c=owner.position;
        void Bar(Vector3 at,float w,float h,float d,Color32 col,float round=.005f){
            kit.Beam(at-Vector3.right*w*.5f,at+Vector3.right*w*.5f,Vector3.up,d,h,col,round);
        }
        // Two iron cradles on the courtyard side receive the three moving poles.
        foreach(float x in new[]{4.034f,5.213f}){
            Bar(V(x,.313f,6.79f),.061f,.675f,.077f,bronze);
            foreach(var p in gate.closed){
                Bar(V(x,p.y-.069f,6.697f),.064f,.026f,.274f,casework);
                Bar(V(x,p.y-.034f,6.559f),.063f,.077f,.025f,bronze);
                kit.Stud(V(x,p.y-.034f,6.545f),V(x,p.y-.034f,6.538f),.009f,.008f,brass,8);
            }
            Bar(V(x,.31f,6.85f),.064f,.189f,.205f,bronze);
        }
        // Inlaid studs mark the foot crossing without assigning a public-road zebra.
        for(int i=0;i<2;i++){
            float a=i==0?2.236f:3.324f,z=i==0?1.91f:3.543f;
            for(int j=0;j<6;j++){
                float n=j/5f;
                var at=V(Mathf.Lerp(a,z,n),Mathf.Lerp(-.116f,-.129f,n),7.72f+n*2.183f);
                kit.Stud(at-Vector3.up*.011f,at+Vector3.up*.005f,.038f,.032f,brass,10);
                Bar(at+Vector3.up*.006f,.033f,.004f,.01f,Paint(0xfcd5a2,130),0);
            }
        }
        IslandDrive.Model("Jeongnang bronze and cedar",root,kit.Bake("Jeongnang ironwork"),mat);
        var glass=New("Gate reader",c,owner);
        var canvas=glass.gameObject.AddComponent<Canvas>();
        canvas.renderMode=RenderMode.WorldSpace;
        var rt=(RectTransform)canvas.transform;
        gate.reader=rt;
        rt.sizeDelta=new Vector2(600,870);
        rt.localScale=Vector3.one*.000548f;
        var font=AssetDatabase.LoadAssetAtPath<Font>(A+"Fonts/NanumGothic-Bold.ttf");
        var face=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        var accent=new Color32(248,198,126,255);
        var ivory=new Color32(246,239,216,255);
        var mint=new Color32(134,232,196,255);
        var shadow=new Color32(20,36,38,255);
        var keyPlate=new Color32(51,74,75,255);
        Text Label(string id,string text,int x,int y,int w,int h,int size,Color col){
            var lab=JejuWorldBuilder.MakeLabel(rt,font,id,text,new Vector2(x,y),new Vector2(w,h),size,FontStyle.Normal,col);
            lab.raycastTarget=false;return lab;
        }
        Image Plate(string id,int x,int y,int w,int h,Color col){
            var obj=new GameObject(id,typeof(RectTransform));var area=(RectTransform)obj.transform;
            area.SetParent(rt,false);area.anchoredPosition=new Vector2(x,y);area.sizeDelta=new Vector2(w,h);
            var img=obj.AddComponent<Image>();img.color=col;img.raycastTarget=false;
            if(face){img.sprite=face;img.type=Image.Type.Sliced;}
            return img;
        }
        Plate("Escutcheon",0,0,600,870,shadow);
        Label("Gate","마을 산책",0,373,542,78,51,ivory);
        Plate("Warm rule",-200,371,101,3,accent);
        Plate("Warm rule",200,371,101,3,accent);
        gate.unlit=new Color32(86,111,107,255);
        gate.lit=accent;gate.warn=new Color32(253,151,123,255);gate.good=mint;
        gate.status=Label("Notice","비밀번호 입력",0,296,567,56,38,accent);
        gate.lamps=new Image[11];
        for(int i=0;i<11;i++)gate.lamps[i]=Plate("Indicator",(i-5)*47,235,34,13,gate.unlit);
        void ButtonAt(string label,int x,int y,int w,int h,int size,Color fill,Color ink,string method){
            var text=JejuWorldBuilder.MakeUdonButton(rt,font,label,new Vector2(x,y),new Vector2(w,h),fill,gate,method,face);
            text.fontSize=size;text.fontStyle=FontStyle.Normal;text.color=ink;text.raycastTarget=false;
            var target=text.transform.parent.GetComponent<Button>();
            var bg=target.GetComponent<Image>();
            if(face)bg.type=Image.Type.Sliced;
            target.targetGraphic=bg;
            var tint=target.colors;
            tint.highlightedColor=new Color(1.26f,1.31f,1.27f);
            tint.pressedColor=new Color(.64f,.75f,.65f);
            tint.selectedColor=Color.white;tint.fadeDuration=.062f;
            target.colors=tint;
            target.navigation=new Navigation{mode=Navigation.Mode.None};
            if(target.onClick.GetPersistentEventCount()!=1)throw new Exception("Unbound key");
        }
        for(int i=0;i<9;i++){
            ButtonAt((i+1).ToString(),(i%3-1)*184,134-(i/3)*128,169,114,69,keyPlate,ivory,"_Key"+(i+1));
        }
        ButtonAt("지우기",-184,-250,169,114,38,new Color32(77,68,61,255),ivory,"_Erase");
        ButtonAt("0",0,-250,169,114,69,keyPlate,ivory,"_Key0");
        ButtonAt("확인",184,-250,169,114,43,new Color32(41,111,98,255),ivory,"_Confirm");
        ButtonAt("전체 지우기",-94,-369,349,81,34,new Color32(37,55,55,255),new Color32(213,220,211,255),"_Clear");
        ButtonAt("닫기",184,-369,169,81,34,keyPlate,ivory,"_Dismiss");
        FitTouchSurface(rt);
        rt.gameObject.SetActive(false);
    }
 }
}
