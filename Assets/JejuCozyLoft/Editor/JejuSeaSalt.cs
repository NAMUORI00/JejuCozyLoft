using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using JejuCozyLoft;
using VRC.SDK3.Components;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

// Both islands share the same low-contrast packet, serving animation and hand interaction.
public static class JejuSeaSalt
{
    const string Store="Assets/JejuCozyLoft/GuestFixtures/";
    const string ScenePath="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity";
    static readonly Vector3 Y=Vector3.up;
    public static void Fit()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=ScenePath)throw new Exception("Check the room before furnishing it");
        var snack=Object.FindObjectsOfType<JejuSnackPickup>(true).SingleOrDefault(x=>!x.drink);
        
        if(!snack||!snack.objectSync||!snack.wrapping||!snack.pickup)throw new Exception("Bag setup");
        if(snack.opening)Object.DestroyImmediate(snack.opening);
        var lid=snack.wrapping.GetComponentsInChildren<MeshRenderer>(true).Single(x=>x.name=="SnackBag.001");
        snack.sealedLip=lid.gameObject;
        snack.pouchGrip=snack.GetComponent<BoxCollider>();
        var t=new GameObject("Torn paper rim").transform;
        t.SetParent(snack.transform,false);
        t.SetParent(snack.wrapping,true);
        var paper=Enamel("Rolled silver",0xB6B4A8,.324f,.46f);
        var dark=Enamel("Open lining",0x4C4230,.18f,.041f);
        var gold=Enamel("Toasted potato",0xE7A63F,.124f,0);
        var bright=Enamel("Sea salt potato",0xF2C165,.111f,0);
        IslandDrive.Model("Foil turnback",t,Rim(false),paper);
        IslandDrive.Model("Packet inside",t,Rim(true),dark);
        var wafer=PotatoSlice();
        snack.chips=new GameObject[4];
        for(int j=0;j<4;j++){
            var chip=IslandDrive.Model("Crisp "+(j+1),t,wafer,(j&1)==0?gold:bright);
            chip.localPosition=new Vector3((j-1.5f)*.0286f,.207f+(j%3)*.0055f,(j%2==0?1:-1)*.0071f);
            chip.localRotation=Quaternion.Euler(-12+j*8,8-j*12,-9+j*12);
            chip.localScale=Vector3.one*(.96f+.04f*(j%3));
            snack.chips[j]=chip.gameObject;
        }
        snack.opening=t.gameObject;
        snack.opening.SetActive(false);
        snack.pickup.UseText="포장 열기";
        UdonSharpEditorUtility.CopyProxyToUdon(snack);
        EditorUtility.SetDirty(snack);EditorUtility.SetDirty(snack.pickup);EditorUtility.SetDirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(snack));
        EditorSceneManager.MarkSceneDirty(scene);
    }
    static Material Enamel(string id,int hex,float smooth,float metal){
        var mat=new Material(Shader.Find("Standard")){name=id,enableInstancing=true};
        mat.color=new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
        mat.SetFloat("_Glossiness",smooth);mat.SetFloat("_Metallic",metal);
        return IslandDrive.Save(mat,Store+id+".mat");
    }
    static Mesh Save(string id,List<Vector3> v,List<int> tri){
        var mesh=new Mesh{name=id,vertices=v.ToArray(),triangles=tri.ToArray()};
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        return IslandDrive.Save(mesh,Store+id+".asset");
    }
    static Mesh Rim(bool bottom){
        var v=new List<Vector3>();var tri=new List<int>();
        const int rings=52;
        float[] widths=bottom?new[]{.0001f,.072f,.073f}:new[]{.071f,.079f,.077f,.074f};
        float[] depths=bottom?new[]{.0001f,.023f,.023f}:new[]{.006f,.024f,.026f,.023f};
        float[] levels=bottom?new[]{.210f,.213f,.217f}:new[]{.191f,.208f,.218f,.217f};
        for(int r=0;r<levels.Length;r++)for(int k=0;k<rings;k++){
            float a=k*2*PI/rings;
            float uneven=Sin(a*14)*.0014f+(k%2)*.0025f-.0021f;
            v.Add(new Vector3(Cos(a)*widths[r],levels[r]+uneven,Sin(a)*depths[r]));
            if(r==0)continue;
            int i=r*rings+k,j=r*rings+(k+1)%rings;
            tri.AddRange(new[]{i-rings,i,j,i-rings,j,j-rings});
        }
        if(bottom)tri.Reverse();
        return Save(bottom?"Foil pocket":"Opened pouch lip",v,tri);
    }
    static Mesh PotatoSlice(){
        var v=new List<Vector3>();var tri=new List<int>();
        const int arcs=22,steps=6;
        for(int side=0;side<2;side++)for(int r=0;r<=steps;r++)for(int j=0;j<arcs;j++){
            float a=j*2*PI/arcs;
            float s=(.018f+(float)r/steps)*(.95f+.047f*Sin(a*4)+.039f*Cos(a*7));
            float x=Cos(a)*s,y=Sin(a)*s;
            float bend=(x*x-.84f*y*y)*.0061f+.00079f*Sin(12*x+3*y);
            v.Add(new Vector3(.0203f*x,.0235f*y,bend+(.5f-side)*.00133f));
            int i=side*(steps+1)*arcs+r*arcs+j,k=i-j+(j+1)%arcs;
            if(r>0)tri.AddRange(side==0?new[]{i-arcs,i,k,i-arcs,k,k-arcs}:new[]{i-arcs,k,i,i-arcs,k-arcs,k});
            if(side==1&&r==steps){
                int offset=(steps+1)*arcs;
                tri.AddRange(new[]{i-offset,i,k,i-offset,k,k-offset});
            }
        }
        return Save("Folded potato slice",v,tri);
    }
}

