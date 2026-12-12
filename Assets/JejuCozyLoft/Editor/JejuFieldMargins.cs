using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    sealed partial class Croft
    {
        void Grass(JejuTimeWeatherController wx){
            Transform t=T("Jeju_Reed_Cards");var mf=t.GetComponent<MeshFilter>();
            var rr=t.GetComponent<MeshRenderer>();var old=rr.sharedMaterial;
            if(old!=wx.reedMaterial||!old.HasProperty("_ReedContour"))throw new Exception("Unlinked reeds");
            var material=new Material(old){name="Marram by the walls"};
            material.SetFloat("_ReedContour",1);
            material.SetFloat("_Cutoff",.477f);
            material.SetFloat("_RootOcclusion",.573f);
            var blades=IslandDrive.Save(material,F+material.name+".mat");
            rr.sharedMaterial=blades;Record(rr);
            if(!wx.outdoorWeatherMaterials.Contains(old))throw new Exception("Grass weather");
            wx.reedMaterial=blades;
            wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Select(z=>z==old?blades:z).ToArray();
            Sync(wx);

            var m=O.Instantiate(mf.sharedMesh);
            m.name="Wild grass roots";
            var v=m.vertices;var u=m.uv;
            var site=new Headlands.TopPatch(T("Jeju_Hillside_Terrain"));
            int n=0,ncut=0,missing=0;
            float above=0,below=0;
            var ids=m.triangles.Distinct().ToArray();
            foreach(int i in ids){
                var p=t.TransformPoint(v[i]);
                float floor=site.Height(p.x,p.z,-100);
                if(floor< -15){missing++;continue;}
                // The grass mesh bends in three courses. Set the bottom course
                // below local grade and leave the flower heads free of clipping.
                float h=Clamp01(u[i].y),root=1f-SmoothStep(0,1,h);
                float clearance=p.y-floor;
                if(h<.01f){
                    n++;if(clearance>.001f)ncut++;
                    above=Max(above,clearance);below=Min(below,clearance);
                    p.y=floor-.047f;
                }else if(h<.91f){
                    float baseRise=Clamp((.325f*h-.047f-clearance)*root,-.17f,.14f);
                    p.y+=baseRise;
                }
                v[i]=t.InverseTransformPoint(p);
            }
            Debug.Log("GARDEN ROOTS feet="+n+" above="+ncut+" range="+below+".."+above+" outside="+missing+" samples="+string.Join(", ",ids.Take(10).Select(j=>u[j]+"/"+v[j])));
            if(n<800)throw new Exception("Grass UV topology");
            m.vertices=v;m.RecalculateBounds();
            mf.sharedMesh=IslandDrive.Save(m,F+m.name+".asset");Record(mf);
        }
        // The bare source trunks carried six bark submeshes but no needle cards.
        // Reuse the wind-shaped black pine mesh and its two shared materials.
        void PineBreak(){
            var src=T("Pine_Inland_CoastalPine");var mesh=src.GetComponent<MeshFilter>().sharedMesh;
            var rr=src.GetComponent<MeshRenderer>();var mats=rr.sharedMaterials;
            if(mesh.subMeshCount!=2||mats[1].name!="CoastalPineNeedles")throw new Exception("Sea pine crown");
            var woods=New("Windbreak around the fields",Vector3.zero,parent);
            int replaced=0;
            foreach(var t in original.Where(q=>q.name.StartsWith("JejuGardenTree_")||q.name.StartsWith("CC0_CoastalPine_")).OrderBy(q=>q.name)){
                var r=t.GetComponent<MeshRenderer>();
                if(!r||!r.enabled||!t.gameObject.activeInHierarchy||!r.sharedMaterial||r.sharedMaterial.name!="Mat_CC0_pine_tree_01_0")continue;
                var old=r.bounds;
                var ground=Sample(old.center);
                var name="Shearwater "+t.name;
                var o=New(name,ground,woods);
                var f=o.gameObject.AddComponent<MeshFilter>();f.sharedMesh=mesh;
                var leaves=o.gameObject.AddComponent<MeshRenderer>();leaves.sharedMaterials=mats;
                float angle=137.508f*replaced+21;
                o.rotation=Quaternion.Euler(0,angle,0)*src.rotation;
                o.localScale=src.lossyScale;
                var size=leaves.bounds.size;
                float height=Clamp(old.size.y*R(.87f,1.01f),2.56f,5.46f);
                float diameter=Min(height*R(.644f,.834f),Min(old.size.x,old.size.z)*.92f);
                if(t.name=="CC0_CoastalPine_16")diameter=2.22f;
                if(t.name=="CC0_CoastalPine_09")diameter=2.78f;
                if(t.name=="JejuGardenTree_10")diameter=1.91f;
                if(t.name=="JejuGardenTree_11")diameter=2.16f;
                float width=diameter/Max(size.x,size.z);
                o.localScale=Vector3.Scale(o.localScale,V(width,height/size.y,width));
                var b=leaves.bounds;
                o.position+=ground-V(b.center.x,b.min.y+.14f,b.center.z);
                var lod=o.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.024f,new Renderer[]{leaves})});lod.RecalculateBounds();
                r.enabled=false;Record(r);replaced++;
                Debug.Log("GARDEN PINE "+t.name+" site="+ground+" old="+old.size+" new="+leaves.bounds.size);
            }
            if(replaced!=9)throw new Exception("Unexpected garden pines "+replaced);
        }
    }
 }
}

