using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UdonSharp;
using O=UnityEngine.Object;

// Final assembly of small fixed details. No scripts or new runtime behaviours on the meshes.
// Source objects, colliders, pivots, LODs, lightmaps and all interactive assemblies remain independent.
public static class CoastalDetails
{
    const string Label="Fixed joinery and fittings";
    const string AssetPath="Assets/JejuCozyLoft/GuestFixtures/Coastal fittings.asset";
    static readonly HashSet<string> Opaque = new HashSet<string>{
        "Standard","Jeju/LoftSurface","JejuCozyLoft/JejuStandardTwoSided","Custom/JejuOutdoorWeather"
    };
    static HashSet<Transform> MovingParts(){
        var dynamicParts=new HashSet<Transform>();
        void Register(object value){
            if(value is GameObject g && g)dynamicParts.Add(g.transform);
            if(value is Component c && c)dynamicParts.Add(c.transform);
            if(value is Array items)foreach(var child in items)Register(child);
        }
        foreach(var script in O.FindObjectsOfType<UdonSharpBehaviour>(true)){
            if(!script)continue;
            dynamicParts.Add(script.transform);
            foreach(var f in script.GetType().GetFields(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance)){
                if(f.IsStatic || (!f.IsPublic && !Attribute.IsDefined(f,typeof(SerializeField))))continue;
                Register(f.GetValue(script));
            }
        }
        foreach(var block in O.FindObjectsOfType<Rigidbody>(true).Cast<Component>()
            .Concat(O.FindObjectsOfType<Animator>(true)).Concat(O.FindObjectsOfType<Animation>(true))
            .Concat(O.FindObjectsOfType<LODGroup>(true)).Concat(O.FindObjectsOfType<VRC.Udon.UdonBehaviour>(true)))
            dynamicParts.Add(block.transform);
        return dynamicParts;
    }
    static bool Fixed(MeshRenderer r,HashSet<Transform> distinct){
        if(!r.enabled || !r.gameObject.activeInHierarchy||r.HasPropertyBlock()||r.GetComponentInParent<Canvas>()||r.isPartOfStaticBatch)return false;
        if(r.shadowCastingMode==ShadowCastingMode.ShadowsOnly||!r.GetComponent<MeshFilter>()?.sharedMesh)return false;
        for(var t=r.transform;t!=null;t=t.parent){
            if(distinct.Contains(t))return false;
            var n=t.name.ToLowerInvariant();
            if(n.Contains("mirror")||n.Contains("pickup")||n.Contains("folding")||n.Contains("screen")||
               n.Contains("interact")||n.Contains("sliding")||n.Contains("awningstrut")||n.Contains("curtain")||
               n.Contains("doorleaf")||n.Contains("glass")||n.Contains("bicycle")||n.Contains("drawer")||n.Contains("curtain")||
               n.Contains("access panel")||n.Contains("pickup")||n.Contains("blanket panel"))return false;
        }
        return true;
    }
    static bool Eligible(MeshRenderer r){
        if(r.lightmapIndex>=0 || r.realtimeLightmapIndex>=0 || r.sharedMaterials.Length!=1)return false;
        var m=r.sharedMaterial;
        var mesh=r.GetComponent<MeshFilter>().sharedMesh;
        if(!m || m.renderQueue>2400||!Opaque.Contains(m.shader.name)||mesh.subMeshCount!=1||mesh.vertexCount>4500)return false;
        var tr=r.transform;
        if(tr.localToWorldMatrix.determinant<0)return false;
        var parent=tr.parent;
        if(!parent)return false;
        var n=tr.root.name;
        if(n=="01 | House on the water")return r.bounds.size.sqrMagnitude<98;
        if(n=="GuestHouseFixtures"||n=="WorldRoot")return r.bounds.size.sqrMagnitude<64;
        return false;
    }
    static void Touch(Component c){
        EditorUtility.SetDirty(c);
        if(PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);
    }
    static Vector3Int Sector(Vector3 p,float size)=>new Vector3Int(Mathf.RoundToInt(p.x/size),Mathf.RoundToInt((p.y-1.45f)/2.85f),Mathf.RoundToInt(p.z/size));
    static Transform Group(string name,Transform parent){
        var tr=new GameObject(name).transform;tr.SetParent(parent,false);return tr;
    }
    static void Reef(){
        
    }
    static void FineLODs(Transform group,MeshRenderer[] fixedSet){
        // Keep all lightmapped desk parts at their original transforms and atlas coordinates.
        // A desk is under two metres away during use, but was still drawn from the distant shore.
        foreach(var cluster in fixedSet.Where(r=>r.transform.parent&&r.transform.parent.name=="VRSetup_Desk"&&r.bounds.size.magnitude<.36f)
            .GroupBy(r=>new{region=Sector(r.bounds.center,1.8f),tiny=r.bounds.size.magnitude<.13f})){
            if(cluster.Count()<4)continue;
            var root=Group("Desk detail range",group);
            var lod=root.gameObject.AddComponent<LODGroup>();
            var list=cluster.Cast<Renderer>().ToArray();
            lod.SetLODs(new[]{new LOD(cluster.Key.tiny?.051f:.031f,list)});
            Bounds b=list[0].bounds;foreach(var r in list)b.Encapsulate(r.bounds);
            lod.localReferencePoint=root.InverseTransformPoint(b.center);
            lod.size=1f;
        }
    }
    public static void Fit(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity"||GameObject.Find(Label))return;
        if(AssetDatabase.LoadAssetAtPath<Mesh>(AssetPath))throw new InvalidOperationException("Previous fitting mesh exists");
        Reef();
        var group=Group(Label,null);
        var protectedParts=MovingParts();
        var all=O.FindObjectsOfType<MeshRenderer>().Where(r=>Fixed(r,protectedParts)).ToArray();
        var fit=all.Where(Eligible).ToList();
        FineLODs(group,all);
        var batches=fit.GroupBy(r=>new{r.sharedMaterial,r.shadowCastingMode,r.receiveShadows,r.lightProbeUsage,r.reflectionProbeUsage,
            r.gameObject.layer,section=Sector(r.bounds.center,r.transform.root.name=="GuestHouseFixtures"?5.2f:4.15f),r.transform.root})
            .Where(g=>g.Count()>=3)
            .OrderBy(g=>g.Key.sharedMaterial.name).ThenBy(g=>g.Key.section.x).ThenBy(g=>g.Key.section.y).ThenBy(g=>g.Key.section.z).ToArray();
        int original=0,count=0;
        foreach(var batch in batches){
            var items=batch.OrderBy(r=>r.name).ThenBy(r=>r.bounds.center.x).ThenBy(r=>r.bounds.center.z).ToArray();
            var b=items[0].bounds;
            foreach(var source in items)b.Encapsulate(source.bounds);
            var child=Group("Fittings "+count+" "+batch.Key.sharedMaterial.name,group);
            child.position=b.center;child.gameObject.layer=batch.Key.layer;
            var parts=items.Select(source=>new CombineInstance{
                mesh=source.GetComponent<MeshFilter>().sharedMesh,transform=child.worldToLocalMatrix*source.localToWorldMatrix,
                subMeshIndex=0}).ToArray();
            var mesh=new Mesh{name=child.name};
            if(parts.Sum(part=>part.mesh.vertexCount)>64000)mesh.indexFormat=IndexFormat.UInt32;
            mesh.CombineMeshes(parts,true,true,false);
            if(mesh.GetIndexCount(0)!=parts.Sum(part=>(long)part.mesh.GetIndexCount(0)))throw new Exception("Lost indices: "+child.name);
            if(count==0){mesh.name="Coastal fittings";AssetDatabase.CreateAsset(mesh,AssetPath);}
            else AssetDatabase.AddObjectToAsset(mesh,AssetPath);
            child.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var render=child.gameObject.AddComponent<MeshRenderer>();
            render.sharedMaterial=batch.Key.sharedMaterial;render.shadowCastingMode=batch.Key.shadowCastingMode;
            render.receiveShadows=batch.Key.receiveShadows;render.lightProbeUsage=batch.Key.lightProbeUsage;
            render.reflectionProbeUsage=batch.Key.reflectionProbeUsage;
            if(Vector3.Distance(render.bounds.center,b.center)>.06f||Vector3.Distance(render.bounds.size,b.size)>.12f)
                Debug.Log("Fitting bounds tightened "+child.name+" "+b+" "+render.bounds);
            foreach(var source in items){source.enabled=false;Touch(source);}
            original+=items.Length;count++;
        }
        if(count>0){
            AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(AssetPath));
            AssetDatabase.ImportAsset(AssetPath);
        }
        Debug.Log("ASSEMBLY "+original+" to "+count+" from "+fit.Count+" compatible, "+protectedParts.Count+" protected transforms.");
        EditorSceneManager.MarkSceneDirty(scene);
    }
}

