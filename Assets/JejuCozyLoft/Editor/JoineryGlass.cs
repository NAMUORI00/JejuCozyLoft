using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;

public static class JoineryGlass
{
    const string Kit="Assets/JejuCozyLoft/GuestFixtures/";
    const string Name="Glazing beads and spacers";
    static Vector3 X=>Vector3.right;
    static Vector3 Y=>Vector3.up;
    static Vector3 Z=>Vector3.forward;
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static void Record(O o){
        EditorUtility.SetDirty(o);
        if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    }
    static MeshRenderer Find(string n)=>GameObject.Find(n).GetComponent<MeshRenderer>();
    static Material Glaze(string name,Color glass,float blur){
        var shader=Shader.Find("Coast/Interior safety glass");
        if(!shader||!shader.isSupported||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Missing glazing");
        var m=new Material(shader){name=name};
        m.SetColor("_Tint",glass);
        m.SetFloat("_Roughness",blur);
        return IslandDrive.Save(m,Kit+name+".mat");
    }
    // Seat the visual surface in its rebate while retaining the imported
    // FBX and all original guard, grab and collision references.
    static void Recut(MeshRenderer sheet,Func<Vector3,Vector3> move){
        var filter=sheet.GetComponent<MeshFilter>();
        var t=sheet.transform;
        var next=O.Instantiate(filter.sharedMesh);
        var verts=next.vertices;
        if(verts.Length!=24)throw new InvalidOperationException(sheet.name+" is not a simple panel");
        for(int j=0;j<verts.Length;j++)verts[j]=t.InverseTransformPoint(move(t.TransformPoint(verts[j])));
        next.vertices=verts;next.RecalculateBounds();
        next.name="Seated "+sheet.name;
        filter.sharedMesh=IslandDrive.Save(next,Kit+next.name+".asset");
        Record(filter);
    }
    static void End(MeshRenderer sheet,Vector3 axis,float oldEnd,float newEnd){
        var bounds=sheet.bounds;
        float opposite=Vector3.Dot(bounds.center,axis)*2-oldEnd;
        float factor=(newEnd-opposite)/(oldEnd-opposite);
        if(factor<.79f||factor>1.006f)throw new InvalidOperationException("Check end cut "+sheet.name);
        Recut(sheet,v=>v+axis*((Vector3.Dot(v,axis)-opposite)*(factor-1)));
    }
    static void Move(Transform part,Vector3 delta){
        if(part.GetComponent<Collider>())throw new InvalidOperationException("Expected static fitting");
        part.position+=delta;
        Record(part);
    }
    [MenuItem("Jeju/Loft/Seat stair glass and case")]
    public static void Fit(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity"||EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the loft");
        if(GameObject.Find(Name))return;
        var pane=Find("Loft_GuardGlass_F_+1.91");
        var side=Find("PC_Glass_Side");
        if(Abs(pane.bounds.min.x+2.43f)>.0003f||Abs(side.bounds.max.z+2.223f)>.0003f)
            throw new InvalidOperationException("Check original glass seats");
        var model=new JejuWaterfront.Trim();
        var gasket=new Color32(47,51,49,160);
        var bronze=new Color32(115,86,57,40);
        var rail=Glaze("Polished handrail glass",new Color(.42f,.56f,.53f,.089f),2.43f);
        var cover=Glaze("Graphite case glass",new Color(.29f,.39f,.42f,.061f),1.91f);
        var sheets=O.FindObjectsOfType<MeshRenderer>().Where(r=>r.name.StartsWith("Loft_GuardGlass_",StringComparison.Ordinal)).ToArray();
        if(sheets.Length!=5)throw new InvalidOperationException("Loft railing");
        foreach(var r in sheets){
            r.sharedMaterial=rail;Record(r);
        }
        foreach(var r in new[]{side,Find("PC_Glass_Front")}){
            r.sharedMaterial=cover;Record(r);
        }
        End(pane,X,-2.43f,-2.410f);
        End(Find("Loft_GuardGlass_F_-0.21"),X,.73f,.721f);
        foreach(float x in new[]{-2.412f,.722f}){
            var a=P(x,2.322f,-.785f);var b=P(x,3.24f,-.785f);
            model.Beam(a,b,Z,.014f,.028f,gasket,.002f);
            foreach(float y in new[]{2.452f,3.108f}){
                float centre=x<0?x+.01f:x-.01f;
                var p=P(centre,y,-.785f);
                model.Beam(p-.026f*Y,p+.026f*Y,Z,.054f,.035f,bronze,.004f);
                foreach(int sign in new[]{-1,1})
                    model.Stud(p+Z*(sign*.014f),p+Z*(sign*.023f),.009f,.0075f,gasket,8);
            }
        }
        End(Find("Stair_Baluster_10_0.15"),Y,3.27f,3.144f);
        End(Find("Stair_Baluster_10_0.05"),Y,3.17f,3.144f);
        Recut(side,v=>v+.0042f*Z);
        var screws=O.FindObjectsOfType<MeshRenderer>().Where(r=>r.name.StartsWith("PC_Glass_Screw_",StringComparison.Ordinal)).ToArray();
        if(screws.Length!=4)throw new InvalidOperationException("Case fixings");
        foreach(var screw in screws){
            Move(screw.transform,.0042f*Z);
            var pos=screw.bounds.center;
            model.Stud(P(pos.x,pos.y,-2.2238f),P(pos.x,pos.y,-2.2171f),.0076f,.0066f,gasket,12);
        }
        // A continuous rubber corner bead covers the return.
        model.Beam(P(3.959f,.153f,-2.225f),P(3.959f,.498f,-2.225f),Z,.014f,.016f,gasket,.002f);
        model.Beam(P(4.3984f,.153f,-2.222f),P(4.3984f,.498f,-2.222f),Z,.0086f,.013f,gasket,.002f);
        var parent=GameObject.Find("Rain cups and jasmine").transform.parent;
        var finish=GameObject.Find("Walkway fittings").GetComponent<MeshRenderer>().sharedMaterial;
        var dry=IslandDrive.Save(new Material(finish){name="Bronze sash and rubber"},Kit+"Bronze sash and rubber.mat");
        dry.SetFloat("_Inside",1);dry.SetFloat("_RainIntensity",0);
        dry.SetFloat("_SnowAmount",0);dry.SetFloat("_Wetness",0);
        EditorUtility.SetDirty(dry);AssetDatabase.SaveAssetIfDirty(dry);
        IslandDrive.Model(Name,parent,model.Bake(Name),dry);
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
