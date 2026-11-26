using System.Linq;
using UnityEngine;
using UnityEditor;
using Object = UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool ClearHerbalShop()
        {
            var plinth=T("JejuLocalMart_Plinth").GetComponent<MeshRenderer>();
            var from=plinth.bounds.center;
            const float east=14.2f, north=-8.8f;
            if (Mathf.Abs(from.x-east)<.01f && Mathf.Abs(from.z-north)<.01f) return false;
            var ground=new GroundPatch(T("Jeju_Hillside_Terrain"));
            float dy=ground.Height(east,north,-100f)-ground.Height(from.x,from.z,-100f);
            var move=V(east-from.x,dy,north-from.z);
            // Storefront fittings share meshes with the convenience store across the village.
            var footprint=plinth.bounds;footprint.Expand(V(.10f,8f,1.1f));
            void ClearOldLighting(Renderer r) {
                r.lightmapIndex=-1;r.realtimeLightmapIndex=-1;Record(r);
                GameObjectUtility.SetStaticEditorFlags(r.gameObject,GameObjectUtility.GetStaticEditorFlags(r.gameObject)
                    & ~(StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.ContributeGI));
                Record(r.gameObject);
            }
            foreach(var t in original.Where(t=>t && t.name.StartsWith("Vista_ShopKit_"))) {
                var f=t.GetComponent<MeshFilter>();var src=f.sharedMesh;var vertices=src.vertices;
                int fitted=0;
                for(int i=0;i<vertices.Length;i++) {
                    if(!footprint.Contains(t.TransformPoint(vertices[i]))) continue;
                    vertices[i]+=t.InverseTransformVector(move);fitted++;
                }
                if(fitted==0)continue;
                var m=Object.Instantiate(src);m.vertices=vertices;m.RecalculateBounds();
                f.sharedMesh=SaveBlockMesh(m,"HerbalLot"+t.name.Substring(14));Record(f);
                var hit=t.GetComponent<MeshCollider>();if(hit){hit.sharedMesh=f.sharedMesh;Record(hit);}
                ClearOldLighting(t.GetComponent<Renderer>());
            }
            foreach(var t in original.Where(t=>t && t.name.StartsWith("JejuLocalMart_"))) {
                t.position+=move;Record(t); ClearOldLighting(t.GetComponent<Renderer>());
            }
            return true;
        }
    }
}
