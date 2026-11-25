using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        // Ring profiles run bottom to top. A stitched seam keeps the normal continuous across the UV wrap.
        static Mesh RingSurface(List<Vector3[]> rings, bool bottomCap=true, bool topCap=true)
        {
            int sides=rings[0].Length;
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var faces=new List<int>();
            for(int j=0;j<rings.Count;j++){
                for(int i=0;i<=sides;i++){
                    int k=vertices.Count;vertices.Add(rings[j][i%sides]);uv.Add(new Vector2((float)i/sides,(float)j/(rings.Count-1)));
                    if(j+1<rings.Count && i<sides)faces.AddRange(new[]{k,k+sides+1,k+1,k+1,k+sides+1,k+sides+2});
                }
            }
            for(int i=1;i<sides-1;i++){
                int top=(rings.Count-1)*(sides+1);
                if(bottomCap)faces.AddRange(new[]{0,i,i+1});
                if(topCap)faces.AddRange(new[]{top,top+i+1,top+i});
            }
            var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);mesh.RecalculateNormals();
            var normals=mesh.normals;
            for(int j=0;j<rings.Count;j++){
                int i=j*(sides+1);normals[i]=normals[i+sides]=(normals[i]+normals[i+sides]).normalized;
            }
            mesh.normals=normals;mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
        }

        static void FitMandarins()
        {
            var rind=Surface("SatsumaRind",Color.white,.26f,0,"CitrusRind","CitrusRindNormal");
            rind.mainTextureScale=new Vector2(2,1);rind.SetTextureScale("_BumpMap",new Vector2(2,1));rind.SetFloat("_BumpScale",.62f);Record(rind);
            var sepals=Surface("SatsumaCalyx",new Color(.34f,.39f,.105f),.18f);
            var stalk=Surface("SatsumaStem",new Color(.34f,.25f,.105f),.15f);
            var fruit=New("SatsumaMaster",Vector3.zero);
            var rings=new List<Vector3[]>();
            for(int j=0;j<=24;j++){
                float t=Mathf.Lerp(-1.561f,1.561f,j/24f),r=Mathf.Cos(t),h=Mathf.Sin(t);var ring=new Vector3[40];
                for(int i=0;i<ring.Length;i++){
                    float a=2*Mathf.PI*i/ring.Length,lobe=.014f*Mathf.Cos(9*a+.5f)*Mathf.Pow(Mathf.Abs(h),2)+.01f*Mathf.Sin(3*a);
                    float y=.49f*h-h*Mathf.Exp(-r*r/.041f)*(h>0?.107f:.056f);
                    ring[i]=V(.50f*r*(1+lobe)*Mathf.Cos(a),y,.492f*r*(1+lobe)*Mathf.Sin(a));
                }rings.Add(ring);
            }
            void Part(string id,Mesh mesh,Material mat){
                var p=New(id,Vector3.zero,fruit);p.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                p.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            }
            Part("Peel",RingSurface(rings),rind);
            rings.Clear();
            for(int j=0;j<3;j++){
                var ring=new Vector3[30];
                for(int i=0;i<ring.Length;i++){
                    float a=i*2*Mathf.PI/ring.Length,r=j==0?.024f:j==2?.018f:.063f+.056f*Mathf.Pow(.5f+.5f*Mathf.Cos(a*5),2);
                    ring[i]=V(r*Mathf.Cos(a),j==1?.392f+r*r*5.9f:j==2?.418f:.381f,r*Mathf.Sin(a));
                }rings.Add(ring);
            }Part("Calyx",RingSurface(rings),sepals);
            var stem=Detail(fruit,"Stalk",V(.004f,.449f,0),V(.030f,.036f,.032f),stalk,PrimitiveType.Cylinder);
            stem.localRotation=Quaternion.Euler(4,0,-9);BakeDetailGroup(fruit);
            var model=fruit.GetComponent<MeshFilter>().sharedMesh;var materials=fruit.GetComponent<MeshRenderer>().sharedMaterials;
            int n=0;
            foreach(var t in original.Where(t=>t && (t.name.StartsWith("TangerineTree_Fruit_")||new[]{"Prop_Tangerine_1","Prop_Tangerine_2","Prop_Tangerine_3"}.Contains(t.name)))){
                var renderer=t.GetComponent<MeshRenderer>();if(!renderer || !renderer.enabled)continue;
                var b=renderer.bounds;bool tree=t.name.StartsWith("TangerineTree");
                var p=New("MandarinWithCalyx",b.center);
                float v=.99f+.052f*Mathf.Sin(++n*2.38f),height=b.size.y*(.88f+.04f*Mathf.Sin(n));
                p.localScale=V(b.size.x*v,height,b.size.z*v);
                p.position+=Vector3.up*(tree?b.extents.y-.48f*height:-b.extents.y+.45f*height);
                p.rotation=Quaternion.Euler(tree?3*Mathf.Sin(n):12+9*Mathf.Sin(n),n*137.5f,tree?2*Mathf.Cos(n):10*Mathf.Cos(n));
                p.SetParent(t,true);p.gameObject.AddComponent<MeshFilter>().sharedMesh=model;p.gameObject.AddComponent<MeshRenderer>().sharedMaterials=materials;
                renderer.enabled=false;Record(renderer);
            }
            Object.DestroyImmediate(fruit.gameObject);
        }

        static void FitHallRack()
        {
            var rack=New("HungCoatAndTote",Vector3.zero);
            var canvas=Surface("OchreDuckCanvas",new Color(.60f,.47f,.285f),.13f,0,null,"LinenWeave");
            var web=Surface("ToteBinding",new Color(.32f,.245f,.145f),.19f,0,null,"LinenWeave");
            var cloth=Surface("IndigoChoreCoat",new Color(.21f,.285f,.326f),.12f,0,null,"LinenWeave");
            var seam=Surface("ChoreCoatTrim",new Color(.15f,.19f,.21f),.17f,0,null,"LinenWeave");
            var alloy=M("SpringSatinAlloy");
            // Soft folded sections follow gravity from each peg. Each point describes the center, width and depth of a cross section.
            void Fabric(string name,Material mat,float x,float z,float[] ys,float[] widths,float[] depths,float[] offsets,float folding){
                var rings=new List<Vector3[]>();
                for(int j=0;j<ys.Length;j++){
                    var ring=new Vector3[32];
                    for(int i=0;i<ring.Length;i++){
                        float a=2*Mathf.PI*i/ring.Length,wave=Mathf.Sin(a*7+.34f*j)+.35f*Mathf.Cos(11*a-.3f*j);
                        ring[i]=V(x+offsets[j]+widths[j]*Mathf.Sign(Mathf.Cos(a))*Mathf.Pow(Mathf.Abs(Mathf.Cos(a)),.74f),
                            ys[j]+folding*.38f*Mathf.Sin(a*3+.20f*j),z+depths[j]*Mathf.Sin(a)+folding*wave);
                    }rings.Add(ring);
                }
                var g=New(name,Vector3.zero,rack);g.gameObject.AddComponent<MeshFilter>().sharedMesh=RingSurface(rings);g.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            }
            void Ribbon(Material mat,float width,params Vector3[] points){for(int i=1;i<points.Length;i++)Beam(rack,points[i-1],points[i],width,.0045f,mat);}
            Hide(T("Home_CanvasTote"));Hide(T("Home_ToteStrap"));
            var bag=T("Home_CoatPeg_0").GetComponent<Renderer>().bounds;float bx=bag.center.x,bz=bag.min.z+.004f,top=bag.max.y;
            Vector3 B(float x,float y,float z)=>V(bx+x,top+y,bz+z);
            Fabric("CanvasBody",canvas,bx,bz-.026f,new[]{top-.46f,top-.449f,top-.34f,top-.22f,top-.146f},
                new[]{.088f,.127f,.137f,.137f,.125f},new[]{.031f,.044f,.048f,.038f,.024f},new[]{.008f,.008f,.005f,0f,0f},.004f);
            foreach(float z in new[]{-.050f,-.006f})
                Ribbon(web,.014f,B(-.082f,-.19f,z),B(-.068f,-.098f,z),B(-.015f,.002f,.015f),B(.006f,.004f,.015f),B(.048f,-.076f,z),B(.085f,-.19f,z));
            Detail(rack,"PatchPocket",B(.004f,-.342f,-.078f),V(.155f,.128f,.006f),canvas);
            Ribbon(web,.007f,B(-.077f,-.278f,-.082f),B(.08f,-.278f,-.082f));
            var peg=T("Home_CoatPeg_3").GetComponent<Renderer>().bounds;float cx=peg.center.x,cz=peg.min.z-.027f,cy=peg.max.y;
            Vector3 C(float x,float y,float z)=>V(cx+x,cy+y,cz+z);
            Fabric("GatheredCoat",cloth,cx,cz,new[]{cy-.79f,cy-.76f,cy-.50f,cy-.27f,cy-.15f,cy-.083f,cy-.047f},
                new[]{.13f,.153f,.14f,.13f,.143f,.09f,.033f},new[]{.039f,.045f,.056f,.061f,.06f,.035f,.016f},new[]{-.025f,-.025f,-.014f,0f,0f,0f,0f},.009f);
            foreach(int s in new[]{-1,1}){
                Fabric("Sleeve",cloth,cx,cz-.016f,new[]{cy-.62f,cy-.594f,cy-.41f,cy-.28f,cy-.155f,cy-.104f},
                    new[]{.033f,.039f,.045f,.048f,.04f,.02f},new[]{.027f,.031f,.038f,.039f,.034f,.023f},new[]{s*.15f,s*.151f,s*.15f,s*.142f,s*.122f,s*.085f},.003f);
                Ribbon(seam,.027f,C(s*.047f,-.057f,-.012f),C(s*.074f,-.126f,-.049f),C(s*.021f,-.223f,-.065f));
                Ribbon(seam,.009f,C(s*.063f,-.466f,-.058f),C(s*.102f,-.435f,-.049f));
            }
            Ribbon(seam,.012f,C(-.024f,-.064f,.015f),C(-.008f,.003f,.048f),C(.009f,.003f,.048f),C(.023f,-.063f,.015f));
            Ribbon(seam,.012f,C(0,-.218f,-.07f),C(-.005f,-.46f,-.066f),C(-.022f,-.75f,-.054f));
            for(int i=0;i<4;i++)Detail(rack,"Snap",C(-.003f-i*.004f,-.264f-i*.119f,-.072f+i*.003f),V(.014f,.014f,.005f),alloy,PrimitiveType.Sphere);
            BakeDetailGroup(rack);
        }

        static bool FinishEntryAndFruit()
        {
            if(root.Find("HungCoatAndTote"))return false;
            FitHallRack();FitMandarins();
            var trim=New("RainwaterOutlet",Vector3.zero);
            var pipe=T("Downpipe").GetComponent<Renderer>().bounds;var gutter=T("Gutter").GetComponent<Renderer>().bounds;
            var metal=M("Mat_MetalDark");float cx=pipe.center.x,cz=pipe.center.z;
            Detail(trim,"Sump",V(cx,gutter.min.y+.006f,cz),V(.092f,.040f,.073f),metal);
            float lower=pipe.max.y-.012f,upper=gutter.min.y+.012f;
            Detail(trim,"OutletSpigot",V(cx,(lower+upper)*.5f,cz),V(.047f,(upper-lower)*.5f,.047f),metal,PrimitiveType.Cylinder);
            Detail(trim,"Coupling",V(cx,pipe.max.y+.002f,cz),V(.054f,.015f,.054f),metal,PrimitiveType.Cylinder);
            Detail(trim,"PlasterUpperReturn",V(-3.387f,2.9015f,3.073f),V(.026f,.553f,.30f),M("Mat_PlasterWall"));
            BakeDetailGroup(trim);return true;
        }
    }
}
