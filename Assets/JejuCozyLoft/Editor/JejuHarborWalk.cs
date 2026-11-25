using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static void Beam(Transform group,Vector3 a,Vector3 b,float width,float height,Material material)
        {
            var part=Detail(group,"Member",(a+b)/2,V(width,height,(b-a).magnitude),material);
            part.localRotation=Quaternion.LookRotation(b-a);
        }
        static void RemoveDetailFaces(Transform t,string name,Func<Vector3,Vector3,Vector3,bool> discard)
        {
            var f=t.GetComponent<MeshFilter>();var m=UnityEngine.Object.Instantiate(f.sharedMesh);
            var v=m.vertices.Select(t.TransformPoint).ToArray();
            for(int s=0;s<m.subMeshCount;s++){
                var ix=m.GetTriangles(s);var kept=new List<int>();
                for(int j=0;j<ix.Length;j+=3)if(!discard(v[ix[j]],v[ix[j+1]],v[ix[j+2]])){
                    kept.Add(ix[j]);kept.Add(ix[j+1]);kept.Add(ix[j+2]);
                }
                m.SetTriangles(kept,s,false);
            }
            f.sharedMesh=SaveBlockMesh(m,name);Record(f);
        }
        static Mesh CastArmourUnit()
        {
            var vertices=new List<Vector3>();var tris=new List<int>();
            Vector3[] axes={V(0,1,0),V(.943f,-.333f,0),V(-.4715f,-.333f,.8165f),V(-.4715f,-.333f,-.8165f)};
            foreach(var axis in axes){
                var rot=Quaternion.FromToRotation(Vector3.up,axis);
                int k=vertices.Count;
                for(int ring=0;ring<4;ring++){
                    float radius=new[]{.36f,.355f,.244f,.198f}[ring],height=new[]{-.065f,.18f,.89f,.98f}[ring];
                    for(int j=0;j<10;j++){
                        float a=j*Mathf.PI/5;
                        vertices.Add(rot*V(radius*Mathf.Cos(a),height,radius*Mathf.Sin(a)));
                    }
                }
                for(int i=0;i<3;i++)for(int j=0;j<10;j++){
                    int a=k+i*10+j,b=k+i*10+(j+1)%10;
                    tris.AddRange(new[]{a,a+10,b,b,a+10,b+10});
                }
                for(int j=1;j<9;j++)tris.AddRange(new[]{k+30,k+31+j,k+30+j});
            }
            var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        static void FitHarborWalk()
        {
            var land=new GroundPatch(T("Jeju_Hillside_Terrain"));var walk=New("HarborCapAndApproach",Vector3.zero);
            var concrete=M("ResidentialConcrete");var metal=M("SpringSatinAlloy");var wood=M("SpringTimber");
            var rubber=M("Mat_MetalDark");var stone=M("SpringBasalt");
            // Original breakwater armour and its crown wall were welded into a town-wide concrete mesh.
            // Cut just the harbour's offshore concrete, preserving the slipway near (-1.8,-43.2).
            bool AtHarbor(Vector3 p)=>p.z< -39.8f && p.x> -21.2f && p.x<14;
            RemoveDetailFaces(T("Vista_Kit_ConcreteTTP"),"HarborConcreteRemainder",(a,b,c)=>{
                return AtHarbor((a+b+c)/3);
            });
            Beam(walk,V(-1.72f,-5.76f,-40.1f),V(-1.8f,-6.95f,-45.8f),3.05f,.40f,concrete);
            Vector3[] axis={V(1.92f,land.Height(1.92f,-37.9f,-6.0f)+.15f,-37.9f),V(1.96f,-5.64f,-40.34f),V(.05f,-5.64f,-48.15f),V(-1.82f,-5.64f,-55.79f),V(-8.74f,-5.64f,-54.61f),V(-16.50f,-5.64f,-53.45f)};
            for(int i=1;i<axis.Length;i++){
                var a=axis[i-1];var b=axis[i];var dir=(b-a).normalized;var left=Vector3.Cross(Vector3.up,dir).normalized;
                Beam(walk,a-dir*.18f-Vector3.up*.15f,b+dir*.18f-Vector3.up*.15f,2.40f,.30f,concrete);
                int count=Mathf.CeilToInt((b-a).magnitude/2.2f);
                for(int j=0;j<count;j++){
                    var p=Vector3.Lerp(a,b,(j+.5f)/count);
                    Beam(walk,p-left*1.12f,p+left*1.12f,.019f,.01f,stone);
                }
                // Outboard wall on the right while walking towards the light.
                var outward=-left;
                Beam(walk,a+outward*1.09f+Vector3.up*.18f,b+outward*1.09f+Vector3.up*.18f,.29f,.42f,concrete);
                if(i<axis.Length-1){
                    int bays=Mathf.Max(1,Mathf.RoundToInt((b-a).magnitude/1.85f));
                    for(int j=0;j<bays;j++){
                        var p=Vector3.Lerp(a,b,(float)j/bays)+left*1.05f;
                        Detail(walk,"RailPost",p+Vector3.up*.40f,V(.044f,.82f,.044f),metal);
                    }
                    for(int j=1;j<=2;j++)Beam(walk,a+left*1.05f+Vector3.up*(j*.40f),b+left*1.05f+Vector3.up*(j*.40f),.039f,.039f,metal);
                }
            }
            // Cap the turn with a landing so the inner edges have a continuous walking surface.
            Detail(walk,"ElbowLanding",axis[3]-Vector3.up*.155f,V(2.45f,.302f,2.42f),concrete);
            var rng=new System.Random(214);var armour=CastArmourUnit();
            foreach(int i in new[]{2,3,4,5}){
                var a=axis[i-1];var b=axis[i];var dir=(b-a).normalized;var outer=-Vector3.Cross(Vector3.up,dir).normalized;
                int count=Mathf.CeilToInt(Vector3.Distance(a,b)/1.14f);
                for(int row=0;row<2;row++)for(int j=0;j<count;j++){
                    var p=Vector3.Lerp(a,b,(j+(row==0?.23f:.74f))/count)+outer*(1.63f+row*.83f+.20f*(float)rng.NextDouble());
                    p.y=-6.43f-row*.43f+.15f*(float)rng.NextDouble();
                    var piece=New("WaveBlock",p,walk);piece.rotation=Quaternion.Euler((float)rng.NextDouble()*52f,360*(float)rng.NextDouble(),(float)rng.NextDouble()*75-29);
                    piece.localScale=Vector3.one*(.95f+.24f*(float)rng.NextDouble());
                    piece.gameObject.AddComponent<MeshFilter>().sharedMesh=armour;piece.gameObject.AddComponent<MeshRenderer>().sharedMaterial=M("Mat_ConcreteTTP");
                }
            }
            BakeDetailGroup(walk);UnityEngine.Object.DestroyImmediate(armour);
        }
    }
}
