using System;
using System.Collections.Generic;
using System.Linq;
using JejuCozyLoft;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using O=UnityEngine.Object;

// The two sliding leaves share the centre rebate. No fixed obstruction
// remains between the two side lights when the pulls move apart.
public static class RidgeOpening
{
    const string Folder="Assets/JejuCozyLoft/GuestFixtures/";
    const string Frame="Ridge walnut surround";
    const string East="Room side meeting seal";
    const string West="Weather side meeting seal";
    static void Record(O o){
        EditorUtility.SetDirty(o);
        if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    }
    static void EndSeal(Transform sash,bool room){
        var kit=new JejuWaterfront.Trim();
        var c=new Color32(62,51,42,160);
        float x=room?-.5489f:.5489f;
        float z=room ? .0069f : -.0069f;
        kit.Beam(new Vector3(x,-1.087f,z),new Vector3(x,1.087f,z),Vector3.forward,.0062f,.0131f,c,.0009f);
        var id=room?East:West;
        var surface=GameObject.Find("Walkway fittings").GetComponent<MeshRenderer>().sharedMaterial;
        var strip=IslandDrive.Model(id,sash,kit.Bake(id),surface);
        var s=sash.localScale;
        strip.localScale=new Vector3(1/s.x,1/s.y,1/s.z);
    }
    static bool InPost(Vector3 p){
        return Mathf.Abs(p.x-.63f)<.030f && p.y>5.659f && p.y<7.891f && Mathf.Abs(p.z+1.80f)<.046f;
    }
    static void ClearPost(MeshFilter f){
        var before=f.sharedMesh;
        if(before.name==Frame)return;
        var mesh=O.Instantiate(before);
        var vertices=mesh.vertices.Select(f.transform.TransformPoint).ToArray();
        int removed=0;
        for(int sub=0;sub<mesh.subMeshCount;sub++){
            var src=mesh.GetTriangles(sub);
            var dst=new List<int>(src.Length);
            for(int i=0;i<src.Length;i+=3){
                if(InPost(vertices[src[i]])&&InPost(vertices[src[i+1]])&&InPost(vertices[src[i+2]])){
                    removed++;
                }else{
                    dst.Add(src[i]);dst.Add(src[i+1]);dst.Add(src[i+2]);
                }
            }
            if(src.Length!=dst.Count)mesh.SetTriangles(dst,sub,false);
        }
        if(removed!=12)throw new InvalidOperationException("Check central post faces "+removed);
        mesh.name=Frame;
        f.sharedMesh=IslandDrive.Save(mesh,Folder+Frame+".asset");
        Record(f);
    }
    [MenuItem("Jeju/Loft/Free the centre of the roof opening")]
    public static void Fit(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity"||EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the loft");
        var h=O.FindObjectsOfType<JejuAtticAccess>(true).Single(q=>q.sash&&q.eastSash);
        var oak=GameObject.Find("RidgeHideout").GetComponent<MeshFilter>();
        if(oak.sharedMesh.name==Frame){Validate();return;}
        if(!h.paneTouch || !h.windowBlocker || !h.windowBlocker.enabled || h.sash.localPosition.sqrMagnitude>1e-7f ||
           (h.eastSash.localPosition-h.eastClosed).sqrMagnitude>1e-7f || GameObject.Find(East)||GameObject.Find(West))
            throw new InvalidOperationException("Expected closed sash pair");
        ClearPost(oak);
        EndSeal(h.sash,false);
        EndSeal(h.eastSash,true);
        Validate();
        EditorSceneManager.MarkSceneDirty(scene);
    }
    public static void Validate(){
        var r=GameObject.Find("RidgeHideout").GetComponent<MeshFilter>();
        if(r.sharedMesh.name!=Frame)throw new InvalidOperationException("Check the ridge");
        var vertices=r.sharedMesh.vertices.Select(r.transform.TransformPoint).ToArray();
        var tris=r.sharedMesh.triangles;
        for(int i=0;i<tris.Length;i+=3)
            if(InPost(vertices[tris[i]])&&InPost(vertices[tris[i+1]])&&InPost(vertices[tris[i+2]]))
                throw new InvalidOperationException("Fixed mullion in opening");
        var west=GameObject.Find(West).GetComponent<Renderer>().bounds;
        var east=GameObject.Find(East).GetComponent<Renderer>().bounds;
        if(west.max.x<east.min.x || west.max.z>east.min.z || east.size.y<2.1f ||
           Mathf.Abs((east.center.x+west.center.x)*.5f-.63f)>.001f)
            throw new InvalidOperationException("Interlock was not seated");
        Physics.SyncTransforms();
        var blocks=Physics.RaycastAll(new Vector3(.63f,6.46f,-1.53f),Vector3.back,.54f,~0,QueryTriggerInteraction.Ignore);
        Debug.Log("CENTRE_GATE colliders "+string.Join(", ",blocks.Select(q=>q.collider.name))+" seals "+west.max.x+" "+east.min.x);
    }
}
