using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.Linq;
using VRC.SDK3.Components;
using O=UnityEngine.Object;
using static UnityEngine.Mathf;

// A small ferry boarding point on the protected landward side of the working
// harbour. The upper walk remains continuous, the sea wall stays intact.
public static class MooringSteps
{
    const string Destination="wrld_43b265b4-58c3-4c87-a2c9-8ec7af59d164";
    const string CrossingName="GO TO SEA";
    const string Name="Water taxi berth";
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static Vector3 U=Vector3.up;
    static readonly Vector3 N=new Vector3(-.258819f,0,.965926f).normalized;
    static readonly Vector3 R=Vector3.Cross(U,N);
    static readonly Vector3 Origin=V(-8.174f,-4.46f,-40.267f);
    static Color32 Ink(int c,byte kind)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,kind);
    static Vector3 Base(float x,float z){
        var p=Origin+R*x+N*z;
        var road=GameObject.Find("Gamsu coastal road").GetComponent<MeshCollider>();
        if(!road.Raycast(new Ray(p+2*U,-U),out var hit,3.0f)||hit.normal.y<.95f)throw new Exception("Promenade at "+p);
        return hit.point;
    }
    public static void Fit(){
        var scene=SceneManager.GetActiveScene();
        if(!scene.path.EndsWith("/JejuCozyLoft.unity") || O.FindObjectsOfType<VRCPortalMarker>(true).Length!=0)
            throw new Exception("Expected the loft before adding the crossing");
        var root=new GameObject(Name).transform;
        root.SetParent(GameObject.Find("Harbour rest stops").transform,false);
        var trim=new JejuWaterfront.Trim();
        var bronze=Ink(0x9b7440,40);var steel=Ink(0x334340,40);
        var enamel=Ink(0x386466,130);var flax=Ink(0xb49a73,160);
        var cap=Ink(0xefd6a5,100);
        // The boards follow measured pavement crossfall within a couple cm.
        for(int j=0;j<9;j++){
            float z=-.512f+j*.142f;
            var c=Ink(new[]{0x856449,0x8d7053,0x816047,0x896a4e}[j%4],10);
            var left=Base(-1.15f,z);var right=Base(1.15f,z);
            trim.Beam(left+U*.008f,right+U*.008f,U,.138f,.034f,c,.004f);
            foreach(int sign in new[]{-1,1}){
                var p=Vector3.Lerp(left,right,.5f+sign*.377f);
                trim.Stud(p+U*.024f,p+U*.026f,.009f,.009f,bronze,6);
            }
        }
        // Low mooring posts and a loose side line, with an open central path.
        foreach(int s in new[]{-1,1}){
            var a=Base(1.035f*s,-.415f);var b=Base(1.035f*s,.50f);
            foreach(var p in new[]{a,b}){
                trim.Stud(p+U*.014f,p+U*.074f,.108f,.104f,steel,12);
                trim.Stud(p+U*.061f,p+U*.513f,.071f,.067f,enamel,14);
                trim.Stud(p+U*.412f,p+U*.435f,.073f,.073f,bronze,12);
                trim.Stud(p+U*.482f,p+U*.539f,.067f,.067f,cap,12);
                trim.Stud(p+U*.537f,p+U*.567f,.086f,.086f,steel,14);
                trim.Stud(p+U*.566f,p+U*.6f,.085f,.021f,bronze,14);
                for(int j=0;j<3;j++){
                    float y=.307f+j*.025f;
                    trim.Stud(p+y*U,p+(y+.026f)*U,.082f,.082f,flax,14);
                }
            }
            Vector3 Line(float t)=>Vector3.Lerp(a,b,t)+U*(.343f-.131f*Sin(PI*t));
            for(int j=0;j<10;j++)trim.Stud(Line(j*.1f),Line((j+1)*.1f),.016f,.016f,flax,7,false);
        }
        var wood=GameObject.Find("Walkway fittings").GetComponent<MeshRenderer>().sharedMaterial;
        IslandDrive.Model("Bronze tie posts and salt cedar",root,trim.Bake("Salt cedar boarding step"),wood);
        var at=new GameObject("Crossing to Tide House").transform;
        at.SetParent(root,false);at.SetPositionAndRotation(Base(0,0)+.026f*U,Quaternion.LookRotation(N,U));
        var trigger=at.gameObject.AddComponent<BoxCollider>();
        trigger.center=U;trigger.size=V(1,2,1);trigger.isTrigger=true;
        var marker=at.gameObject.AddComponent<VRCPortalMarker>();
        marker.world=VRC.SDKBase.VRC_PortalMarker.VRChatWorld.None;
        marker.roomId=Destination;marker.customPortalName=CrossingName;
        marker.useDefaultPresentation=true;
        EditorUtility.SetDirty(marker); FitApproach(); EditorSceneManager.MarkSceneDirty(scene);
        Validate();
    }
    public static void FitApproach(){
        var marker=O.FindObjectsOfType<VRCPortalMarker>(true).Single();
        var gate=O.FindObjectsOfType<JejuCozyLoft.JejuOlleGate>().Single();
        if(marker.roomId!=Destination)throw new Exception("Unexpected ferry destination");
        // Keep the SDK marker at scene root for a shared destination instance.
        marker.customPortalName=CrossingName;
        EditorUtility.SetDirty(marker);
        marker.transform.SetParent(null,true);
        marker.gameObject.SetActive(false);
        gate.tidePortal=marker.gameObject;
        UdonSharpEditor.UdonSharpEditorUtility.CopyProxyToUdon(gate);
        EditorUtility.SetDirty(marker.gameObject);
        EditorUtility.SetDirty(marker.transform);
        EditorUtility.SetDirty(gate);
        EditorUtility.SetDirty(UdonSharpEditor.UdonSharpEditorUtility.GetBackingUdonBehaviour(gate));
        EditorSceneManager.MarkSceneDirty(gate.gameObject.scene);
    }
    public static void Validate(){
        Physics.SyncTransforms();
        var marker=O.FindObjectsOfType<VRCPortalMarker>(true).Single();
        var trigger=marker.GetComponent<BoxCollider>();
        if(marker.roomId!=Destination||marker.customPortalName!=CrossingName||
           marker.world!=VRC.SDKBase.VRC_PortalMarker.VRChatWorld.None||!marker.useDefaultPresentation||
           marker.gameObject.activeSelf||marker.transform.parent||!trigger||!trigger.isTrigger||trigger.size!=V(1,2,1)||
           !GameObject.Find(Name)||O.FindObjectsOfType<JejuCozyLoft.JejuOlleGate>().Single().tidePortal!=marker.gameObject)
            throw new Exception("World crossing link");
        var tr=marker.transform;
        int samples=0;
        void Walk(Vector3 pt,bool approach){
            var blockers=Physics.OverlapCapsule(pt+U*.304f,pt+U*1.575f,.234f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            if(blockers.Any())throw new Exception("Pier clearance "+pt+" "+blockers[0].name);
            var q=tr.InverseTransformPoint(pt);
            if(!approach && Abs(q.z)<1.02f)throw new Exception("Portal too close to the through lane");
            samples++;
        }
        for(int i=-15;i<=15;i++){
            Walk(Base(i*.102f,1.39f),false);
            Walk(Base(i*.102f,1.79f),false);
        }
        for(int k=0;k<=14;k++){
            foreach(float x in new[]{-.32f,0f,.32f}) Walk(Base(x,k*.114f),true);
        }
        Debug.Log("BERTH_OK one SDK portal, ground="+tr.position+" clear="+samples+" approach=landward");
    }
}
