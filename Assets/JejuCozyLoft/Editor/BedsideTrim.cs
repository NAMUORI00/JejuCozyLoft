using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

// Stock European-size sockets. The return on each rim stops through the floor
// of its well. There are no occluded cover discs behind the plug apertures.
public static class BedsideTrim
{
    const string Folder="Assets/JejuCozyLoft/GuestFixtures/";
    const string Rim="Recessed socket rims", Plate="Ivory bedside plate";
    class Turning
    {
        readonly Transform t;
        readonly List<Vector3> points=new List<Vector3>();
        readonly List<Vector3> normals=new List<Vector3>();
        readonly List<Vector2> tex=new List<Vector2>();
        readonly List<int> faces=new List<int>();
        public Turning(Transform space){t=space;}

        int Put(Vector3 pos,Vector3 normal){
            int index=points.Count;
            points.Add(t.InverseTransformPoint(pos));
            normals.Add(t.InverseTransformDirection(normal.normalized));
            tex.Add(new Vector2((pos.x-.065f)/.166f,(pos.y-2.7765f)/.109f));
            return index;
        }
        void Strip(int start,int count){
            for(int i=0;i<count;i++){
                int a=start+i*2,b=start+(i+1)%count*2;
                faces.Add(a);faces.Add(b);faces.Add(b+1);
                faces.Add(a);faces.Add(b+1);faces.Add(a+1);
            }
        }

        public void Collar(float y){
            // True annular section, with a rolled outer edge and a short
            // taper on the room side. Back edge embeds in the backplate.
            var profile=new[]{
                new Vector2(.0215f,-2.774f),new Vector2(.0215f,-2.7665f),
                new Vector2(.02123f,-2.7657f),new Vector2(.02062f,-2.76522f),
                new Vector2(.01992f,-2.7651f),new Vector2(.01794f,-2.7651f),
                new Vector2(.01734f,-2.76535f),new Vector2(.0167f,-2.7661f),
                new Vector2(.01649f,-2.7671f),new Vector2(.01649f,-2.7735f)
            };
            const int n=36;
            for(int j=1;j<profile.Length;j++){
                int start=points.Count;
                var a=profile[j-1];var b=profile[j];
                var dir=(b-a).normalized;
                for(int i=0;i<n;i++){
                    float angle=2*PI*i/n;
                    var radial=new Vector3(Cos(angle),Sin(angle),0);
                    var normal=radial*dir.y-Vector3.forward*dir.x;
                    Put(radial*a.x+new Vector3(.19f,y,a.y),normal);
                    Put(radial*b.x+new Vector3(.19f,y,b.y),normal);
                }
                Strip(start,n);
            }
        }

        public void PreserveKey(Mesh old){
            // Keep the existing switch recess, including its tilt and travel.
            var tri=old.triangles;var v=old.vertices;var n=old.normals;
            int start=faces.Count;
            var oldToNew=new Dictionary<int,int>();
            for(int j=0;j<tri.Length;j+=3){
                if(t.TransformPoint(v[tri[j]]).x>.145f)continue;
                for(int k=0;k<3;k++){
                    int index=tri[j+k];var p=t.TransformPoint(v[index]);
                    if(p.x>.145f)throw new InvalidOperationException("One piece switch");
                    if(!oldToNew.TryGetValue(index,out int next))
                        oldToNew.Add(index,next=Put(p,t.TransformDirection(n[index])));
                    faces.Add(next);
                }
            }
            if(faces.Count-start!=36)throw new InvalidOperationException("Switch was updated");
        }

        public void Ivory(){
            const int n=9;
            Vector3 Corner(int k,out Vector3 radial){
                int corner=k/n;
                float a=PI*.5f*(corner+(k%n)/(n-1f));
                radial=new Vector3(Cos(a),Sin(a),0);
                return new Vector3(.148f+(corner==0||corner==3 ? .075f : -.075f),
                                   2.831f+(corner<=1 ? .0465f : -.0465f),0);
            }
            // 8 mm plan radius, 3 mm rolled lip. Both planes retain their
            // original mounting depth.
            var profile=new[]{
                new Vector2(.008f,-2.79f),new Vector2(.008f,-2.775f),
                new Vector2(.0077f,-2.77376f),new Vector2(.0071f,-2.77287f),
                new Vector2(.00615f,-2.77222f),new Vector2(.005f,-2.772f)
            };
            for(int j=1;j<profile.Length;j++){
                int start=points.Count;
                var a=profile[j-1];var b=profile[j];var d=(b-a).normalized;
                for(int k=0;k<4*n;k++){
                    var center=Corner(k,out var radial);
                    var normal=radial*d.y-Vector3.forward*d.x;
                    Put(center+radial*a.x+Vector3.forward*a.y,normal);
                    Put(center+radial*b.x+Vector3.forward*b.y,normal);
                }
                Strip(start,4*n);
            }
            for(int side=0;side<2;side++){
                var p=profile[side==0?0:profile.Length-1];
                var normal=side==0?Vector3.back:Vector3.forward;
                int hub=Put(new Vector3(.148f,2.831f,p.y),normal);
                for(int k=0;k<4*n;k++){
                    var center=Corner(k,out var radial);
                    Put(center+radial*p.x+Vector3.forward*p.y,normal);
                    int a=hub+1+k,b=hub+1+(k+1)%(4*n);
                    faces.Add(hub);faces.Add(side==0?b:a);faces.Add(side==0?a:b);
                }
            }
            // Behind each return, keep a single ivory floor for the two
            // pin sockets. Omit the old floating cylinder backs.
            foreach(float y in new[]{2.807f,2.855f}){
                var center=new Vector3(.19f,y,-2.7687f);
                int hub=Put(center,Vector3.forward);
                for(int k=0;k<36;k++){
                    float a=k*PI/18;
                    Put(center+.017f*new Vector3(Cos(a),Sin(a),0),Vector3.forward);
                    faces.Add(hub);faces.Add(hub+1+k);faces.Add(hub+1+(k+1)%36);
                }
            }
        }
        public void Finish(string name){
            var mesh=new Mesh{name=name};
            mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetUVs(0,tex);
            mesh.SetTriangles(faces,0);mesh.RecalculateTangents();mesh.RecalculateBounds();
            var f=t.GetComponent<MeshFilter>();
            f.sharedMesh=IslandDrive.Save(mesh,Folder+name+".asset");
            EditorUtility.SetDirty(f);
            if(PrefabUtility.IsPartOfPrefabInstance(f))PrefabUtility.RecordPrefabInstancePropertyModifications(f);
        }
    }
    [MenuItem("Jeju/Loft/Refit bedside sockets")]
    public static void Fit(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity"||EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the loft");
        var plate=GameObject.Find("Fittings 0 BedsideSwitchIvory").GetComponent<MeshFilter>();
        var rock=GameObject.Find("Fittings 1 BedsideSwitchRocker").GetComponent<MeshFilter>();
        if(rock.sharedMesh.name==Rim&&plate.sharedMesh.name==Plate)return;
        var box=plate.GetComponent<MeshRenderer>().bounds;
        if((box.center-new Vector3(.148f,2.831f,-2.77935f)).sqrMagnitude>1e-9f ||
           rock.GetComponent<MeshCollider>()||plate.GetComponent<MeshCollider>())
            throw new InvalidOperationException("Original mounting needed");
        var rim=new Turning(rock.transform);
        rim.PreserveKey(rock.sharedMesh);
        rim.Collar(2.807f);rim.Collar(2.855f);
        var trim=new Turning(plate.transform);
        trim.Ivory();trim.Finish(Plate);rim.Finish(Rim);
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
