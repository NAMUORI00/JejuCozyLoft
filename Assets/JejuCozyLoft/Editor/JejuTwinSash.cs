using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using O=UnityEngine.Object;
using Trim=JejuWaterfront.Trim;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    [MenuItem("Jeju/Loft/Fit the panoramic roof crossing")]
    public static void FitRoofCrossing()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=A+"Scenes/JejuCozyLoft.unity")throw new Exception("Expected the loft");
        original=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        root=original.Single(t=>t.name=="GuestHouseFixtures");
        var access=T("KitchenSealedRooflight").GetComponent<JejuAtticAccess>();
        FitPanoramicWindow(access);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    static void FitPanoramicWindow(JejuAtticAccess access)
    {
        var west=access.sash;
        var track=west.parent;
        var eastGlass=track.parent.Find("East fixed light");
        if((track.position-V(.08f,6.79f,-1.872f)).magnitude>.02f || !eastGlass || !access.windowHandle)
            throw new Exception("Panorama frame moved");
        var glass=eastGlass.GetComponent<Renderer>().bounds;
        const float jamb=1.707f;
        var size=eastGlass.localScale;
        size.x=glass.max.x-jamb;
        eastGlass.localScale=size;
        eastGlass.position=V(jamb+size.x*.5f,glass.center.y,glass.center.z);
        Record(eastGlass);

        // Both leaves run in the outside channel. The traditional timber
        // centre post stays put and separates the two clear openings.
        var mf=west.GetComponent<MeshFilter>();
        var scale=west.localScale;
        scale.x=1.093f/mf.sharedMesh.bounds.size.x;
        west.localScale=scale;
        west.localPosition=Vector3.zero;
        Record(west);
        if(!access.eastSash){
            var other=New("East sliding leaf",track.position,track);
            other.gameObject.AddComponent<MeshFilter>().sharedMesh=mf.sharedMesh;
            var mr=other.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterials=west.GetComponent<MeshRenderer>().sharedMaterials;
            access.eastSash=other;
        }
        access.eastClosed=V(1.10f,0,0);
        access.eastSash.localPosition=access.eastClosed;
        access.eastSash.localScale=scale;
        Record(access.eastSash);
        access.sashTravel=1.051f;
        var material=T("Walkway fittings").GetComponent<MeshRenderer>().sharedMaterial;
        Color32 Colour(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,40);
        var steel=Colour(0x3E4544);
        var brass=Colour(0xBC955F);
        var patina=Colour(0x745839);
        void FitMetal(Transform parent,Trim kit,string title,Vector3 factor){
            var child=parent.Find(title);
            if(child)O.DestroyImmediate(child.gameObject);
            var trim=IslandDrive.Model(title,parent,kit.Bake(title),material);
            trim.localScale=factor;
        }
        var rails=new Trim();
        foreach(int side in new[]{-1,1}){
            float from=side<0?-1.599f:1.656f;
            float to=side<0?-.566f:2.695f;
            foreach(int end in new[]{-1,1}){
                float y=end*1.108f;
                rails.Beam(V(from,y,.036f),V(to,y,.036f),Vector3.up,.126f,.022f,steel,.002f);
                rails.Beam(V(from,y-end*.009f,-.0235f),V(to,y-end*.009f,-.0235f),Vector3.up,.006f,.030f,steel,.001f);
            }
            var kit=new Trim();
            float x=-side*.53f;
            // Flush inside escutcheons pass behind the fixed mullions.
            // The wider hand grips face the open air.
            kit.Beam(V(x,-.586f,.021f),V(x,-.33f,.021f),Vector3.forward,.028f,.0035f,patina,.0012f);
            kit.Beam(V(x,-.544f,.0234f),V(x,-.372f,.0234f),Vector3.forward,.011f,.002f,brass,.0008f);
            kit.Beam(V(x,-.59f,-.021f),V(x,-.326f,-.021f),Vector3.forward,.03f,.007f,steel,.002f);
            foreach(float y in new[]{-.552f,-.364f}){
                kit.Stud(V(x,y,-.023f),V(x,y,-.057f),.012f,.0075f,patina,12);
                kit.Stud(V(x,y,-.054f),V(x,y,-.065f),.009f,.006f,brass,12);
            }
            kit.Stud(V(x,-.556f,-.055f),V(x,-.36f,-.055f),.009f,.009f,brass,12);
            FitMetal(side<0?west:access.eastSash,kit,side<0?"West sash pull":"East sash pull",
                V(1f/scale.x,1f/scale.y,1f/scale.z));
        }
        FitMetal(track,rails,"End tracks for the outer bays",Vector3.one);
        // One stationary trigger on the entire panorama, projecting just past
        // both sides of the glass and wood. Never stretch a moving handle.
        var touch=access.windowHandle;
        touch.transform.SetParent(track,false);
        touch.transform.localScale=Vector3.one;
        touch.transform.localPosition=Vector3.zero;
        touch.transform.localRotation=Quaternion.identity;
        Record(touch.transform);
        access.paneTouch=touch.GetComponent<BoxCollider>();
        access.paneTouch.center=V(.55f,-.012f,.032f);
        access.paneTouch.size=V(4.268f,2.173f,.302f);
        access.paneTouch.isTrigger=true;access.paneTouch.enabled=false;
        Record(access.paneTouch);
        touch.InteractionText="창문 열고 건너기";
        touch.gateway=access;touch.isWindowHandle=true;
        Sync(touch);
        var proxy=UdonSharpEditorUtility.GetBackingUdonBehaviour(touch);
        proxy.InteractionText=touch.InteractionText;proxy.proximity=2.6f;
        Record(proxy);
        access.sillButton.gameObject.SetActive(false); Record(access.sillButton.gameObject);
        access.windowBlocker.enabled=true;Record(access.windowBlocker);
        Physics.SyncTransforms();
        Vector3 Rest(float x,float z,string support){
            var ray=new Ray(V(x,6.33f,z),Vector3.down);
            if(!Physics.Raycast(ray,out RaycastHit hit,1.7f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
               hit.collider.name!=support)throw new Exception("Check landing "+support);
            var seat=hit.point+Vector3.up*.042f;
            var obstructions=Physics.OverlapCapsule(seat+Vector3.up*.219f,seat+Vector3.up*1.69f,.215f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            if(obstructions.Length>0)throw new Exception("Check headroom near "+obstructions[0].name);
            return seat;
        }
        // The mattress occupies the first bay. Use the clear inside aisle,
        // and place outgoing visitors well back from the sloped roof edge.
        access.insideStep=Rest(.46f,.255f,"HideoutFloor");
        access.outsideStep=Rest(.08f,-2.445f,"Roof_Slope_Right");
        var audio=track.GetComponent<AudioSource>();
        if(!audio)audio=track.gameObject.AddComponent<AudioSource>();
        audio.playOnAwake=false;audio.loop=false;audio.volume=.126f;
        audio.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(A+"Audio/GlassOpen.wav");
        audio.spatialBlend=1f;audio.minDistance=.95f;audio.maxDistance=4.2f;
        audio.rolloffMode=AudioRolloffMode.Linear;audio.dopplerLevel=0f;
        if(!audio.clip)throw new Exception("Missing sliding audio");
        access.glideAudio=audio;
        Record(audio);Sync(access);
    }
 }
}
