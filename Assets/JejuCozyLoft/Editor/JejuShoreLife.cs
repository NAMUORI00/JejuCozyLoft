using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        [MenuItem("Jeju/Loft/Fit Samyang streets and hearth")]
        public static void RefreshShore()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=A+"Scenes/JejuCozyLoft.unity")return;
            original=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            root=original.First(t=>t.name=="GuestHouseFixtures");
            if(FitShoreLife())EditorSceneManager.MarkSceneDirty(scene);
        }
        static bool FitShoreLife()
        {
            if(root.Find("Gamsu coastal road"))return false;
            var wx=T("JejuSystems").GetComponent<JejuTimeWeatherController>();
            if(!wx)wx=T("JejuSystems").GetComponent<JejuComfortPanelController>().timeWeatherController;
            var ground=new GroundPatch(T("Jeju_Hillside_Terrain"));
            ReplotCottages(ground);
            FitHearth();
            BuildCoastalDrive(wx,ground);
            FitSeasonalTrees(wx,ground);
            Sync(wx);
            BindWorldPalette();
            return true;
        }

        // Offset the legs only. Keep the basalt pad, rounded steel rim and split logs in proportion.
        static void FitHearth()
        {
            var f=T("CourtyardFireBowl").GetComponent<JejuCourtyardFire>();
            var body=f.GetComponent<MeshFilter>();
            var mesh=Object.Instantiate(body.sharedMesh);
            var v=mesh.vertices;
            const float drop=.157f;
            for(int i=0;i<v.Length;i++)v[i].y-=drop*Mathf.InverseLerp(.025f,.262f,v[i].y);
            mesh.vertices=v;mesh.RecalculateBounds();mesh.RecalculateNormals();
            body.sharedMesh=SaveBlockMesh(mesh,"LowHearth");Record(body);
            f.burning.transform.localPosition-=Vector3.up*drop;
            f.smoke.transform.localPosition-=Vector3.up*drop;
            f.crackle.transform.localPosition-=Vector3.up*drop;
            f.glow.transform.localPosition=V(0,.50f,0);
            f.glow.color=new Color(1,.50f,.218f);f.glow.range=2.86f;f.glow.intensity=.94f;
            var col=f.GetComponent<CapsuleCollider>();
            col.radius=.324f;col.height=.65f;col.center=V(0,.325f,0);
            Record(col);Record(f.burning.transform);Record(f.glow);Record(f.glow.transform);
            Record(f.smoke.transform);Record(f.crackle.transform);
            var hearth=New("Charred log ends",f.transform.position,f.transform);
            var bark=M("Mat_WoodDark");
            if(!bark)bark=M("Mat_MetalDark");
            for(int i=0;i<5;i++)
            {
                float a=i*2.4f;
                var p=V(Mathf.Cos(a)*.175f,.207f,Mathf.Sin(a)*.175f);
                var q=V(-p.x*.30f,.32f+.013f*(i%3),-p.z*.30f);
                Beam(hearth,p,q,.049f,.046f,bark);
            }
            BakeDetailGroup(hearth);
        }

        // Blender batches trim by material. Recover each disconnected part by its authored
        // centre, so doors, glass, wall lights and solar cells travel with the correct house.
        static void ReplotCottages(GroundPatch terrain)
        {
            var delta=new Vector3[32];
            float Grade(float x,float z)=>terrain.Height(x,z,-50);
            void MoveLot(int id,float x,float z,float u,float w)
            {
                float rise=Grade(u,w)-Grade(x,z);
                if(Mathf.Abs(rise)>3)throw new Exception("Check plot "+id);
                delta[id]=V(u-x,rise,w-z);
            }
            MoveLot(1,25.5f,-25,31,-23.25f);
            MoveLot(2,15,-29.5f,14.05f,-30.97f);
            MoveLot(3,28,-38,32.1f,-38.9f);
            MoveLot(6,-28.5f,-24.5f,-28.8f,-24.0f);
            MoveLot(7,-19.5f,-30.5f,-19.9f,-31.9f);
            MoveLot(8,-33.5f,-36,-36,-38.1f);
            MoveLot(9,36,-17,36.75f,-14.2f);
            MoveLot(10,22.5f,-19.5f,26.5f,-14.4f);
            MoveLot(11,-25.5f,-19,-29.55f,-15.15f);
            MoveLot(12,19.5f,-25.5f,21.35f,-23.9f);
            MoveLot(22,9.72f,-32.06f,8.1f,-30.6f);
            MoveLot(27,-25.36f,-30.28f,-37.7f,-23.5f);
            MoveLot(29,30.9f,-19.9f,38.45f,-22.2f);
            delta[31]=delta[11];
            var anchors=File.ReadAllLines(A+"Editor/CoastalHouseParts.csv").Select(l=>l.Split(','))
                .GroupBy(c=>c[0]).ToDictionary(g=>g.Key,g=>g.Select(c=>(id:int.Parse(c[1]),
                    p:V(float.Parse(c[2],CultureInfo.InvariantCulture),float.Parse(c[3],CultureInfo.InvariantCulture),float.Parse(c[4],CultureInfo.InvariantCulture)))).ToArray());
            int matched=0;
            foreach(var t in original)
            {
                if(!t)continue;
                string n=t.name;
                if(n.StartsWith("JejuRural_") || n.StartsWith("JejuModVilla_") || n.StartsWith("JejuDoljip_") ||
                    n.StartsWith("JejuPen_") || n.StartsWith("JejuGreenhouse_") || n.StartsWith("CC0_ModVillaAC_"))
                {
                    if(int.TryParse(n.Split('_').Last(),out int id)&&id<=12)
                    {
                        if(n.StartsWith("JejuGreenhouse_"))id+=20;
                        if(delta[id]!=Vector3.zero){t.position+=delta[id];Record(t);}
                    }
                }
                if(!n.StartsWith("Vista_Kit_") || !anchors.TryGetValue(n.Substring(10),out var slots))continue;
                var f=t.GetComponent<MeshFilter>(); if(!f)continue;
                var src=f.sharedMesh;
                var v=src.vertices;
                var parents=Enumerable.Range(0,v.Length).ToArray();
                int Find(int i){while(parents[i]!=i){parents[i]=parents[parents[i]];i=parents[i];}return i;}
                var seen=new Dictionary<Vector3,int>();
                for(int k=0;k<v.Length;k++)
                {
                    if(seen.TryGetValue(v[k],out int j))parents[k]=Find(j);
                    else seen.Add(v[k],k);
                }
                var tri=src.triangles;
                for(int k=0;k<tri.Length;k+=3)
                {
                    int a=Find(tri[k]);parents[Find(tri[k+1])]=a;parents[Find(tri[k+2])]=a;
                }
                int changed=0;
                foreach(var part in Enumerable.Range(0,v.Length).GroupBy(Find))
                {
                    var box=new Bounds(t.TransformPoint(v[part.First()]),Vector3.zero);
                    foreach(int k in part)box.Encapsulate(t.TransformPoint(v[k]));
                    int id=-1;float best=.064f*.064f;
                    foreach(var slot in slots)
                    {
                        float d=(box.center-slot.p).sqrMagnitude;
                        if(d<best){best=d;id=slot.id;}
                    }
                    if(id<0)continue;
                    matched++;
                    if(delta[id]==Vector3.zero)continue;
                    var shift=t.InverseTransformVector(delta[id]);
                    foreach(int k in part)v[k]+=shift;
                    changed++;
                }
                if(changed==0)continue;
                var mesh=Object.Instantiate(src);mesh.vertices=v;mesh.RecalculateBounds();
                f.sharedMesh=SaveBlockMesh(mesh,"Plot_"+n.Substring(10));Record(f);
            }
            Debug.Log("Samyang house parts matched "+matched);
            void MoveTree(string name,float x,float z)
            {
                var t=T(name);var p=t.GetComponent<Renderer>().bounds.center;
                var offset=V(x-p.x,Grade(x,z)-Grade(p.x,p.z),z-p.z);
                t.position+=offset;Record(t);
                var crown=original.FirstOrDefault(b=>b&&b.name=="Crown_"+name);
                if(crown && !crown.IsChildOf(t)){crown.position+=offset;Record(crown);}
            }
            MoveTree("JejuGardenTree_11",4.61f,-29.7f);
            MoveTree("CC0_HillShrub_15",-37,-18.9f);
            MoveTree("CC0_HillShrub_25",36.6f,-18.3f);
            MoveTree("CC0_CoastalPine_17",39.34f,-39.45f);
            MoveTree("JejuGardenTree_10",-34.9f,-20.35f);
        }
    }
}
