using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitConsolePortraits()
        {
            bool changed = false;
            foreach (var id in new[]{"Home_Coaster_1","Home_Coaster_2"}) {
                var coaster = T(id);
                if (coaster.gameObject.activeSelf) { Hide(coaster); changed = true; }
            }
            var top = T("MediaConsole_Top").GetComponent<Renderer>().bounds;
            string[] prints = {"AmberAvatarPortrait", "SageAvatarPortrait"};
            for (int i=0; i<prints.Length; i++) {
                var path = F + prints[i] + ".png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.maxTextureSize != 1024) {
                    importer.maxTextureSize = 1024; importer.SaveAndReimport();
                }
                var position = V(top.min.x + (i == 0 ? .102f : .281f), top.max.y, i == 0 ? 2.508f : 2.493f);
                changed |= FitStandingPicture(prints[i]+"Frame", prints[i], prints[i]+"Print", position,
                    Quaternion.Euler(0,i == 0 ? -22 : 22,0), i==0?.132f:.143f,.007f);
            }
            return changed;
        }

        static bool CloseSpeakerCabinets()
        {
            var filter = T("WallMonitorLeft").GetComponent<MeshFilter>();
            var mesh = filter.sharedMesh;
            var wood = mesh.GetTriangles(0).ToList();
            var vertices = mesh.vertices.ToList();
            float bottom = wood.Min(i => vertices[i].y);
            bool OnBase(int i) => Mathf.Abs(vertices[i].y-bottom) < .00005f;
            for (int i=0; i<wood.Count; i+=3)
                if (OnBase(wood[i]) && OnBase(wood[i+1]) && OnBase(wood[i+2])) return false;
            var rim = wood.Where(OnBase).Select(i=>vertices[i]).Distinct().OrderBy(p=>Mathf.Atan2(p.z,p.x)).ToArray();
            var normals = mesh.normals.ToList(); var uv = mesh.uv.ToList();
            int center = vertices.Count;
            void Add(Vector3 p) {
                vertices.Add(p); normals.Add(Vector3.down);
                uv.Add(new Vector2(p.x/.207f+.5f,p.z/.159f+.5f));
            }
            Add(V(0,bottom,0));
            foreach(var p in rim) Add(p);
            for(int i=0;i<rim.Length;i++) wood.AddRange(new[]{center,center+1+i,center+1+(i+1)%rim.Length});
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0,uv);
            mesh.SetTriangles(wood,0); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            Record(mesh);
            return true;
        }
    }
}
