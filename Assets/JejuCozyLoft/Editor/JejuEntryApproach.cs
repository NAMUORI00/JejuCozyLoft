using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool PlaceStylerKeepsake()
        {
            var frame = root.Find("StylerKeepsake");
            var scale = Vector3.one * 1.15f;
            if (frame) {
                if (frame.localScale == scale) return false;
                frame.localScale = scale;
                Record(frame);
                return true;
            }
            var cabinet=T("StylerCollision").GetComponent<BoxCollider>();
            // Sheet metal top of the case sits five millimetres above the old collision box.
            var cap=cabinet.bounds.max.y+.005f;
            var anchor=V(cabinet.bounds.max.x-.087f,cap,cabinet.bounds.min.z+.101f);
            FitStandingPicture("StylerKeepsake","SkylightKeepsake","SkylightKeepsakePrint",
                anchor,Quaternion.Euler(0,109,0),.128f,.005f);
            frame = root.Find("StylerKeepsake");
            frame.localScale = scale;
            Record(frame);
            var shader=Shader.Find("Jeju/Shelf Keepsake");
            foreach(var renderer in root.Find("StylerKeepsake").GetComponentsInChildren<MeshRenderer>()){
                var src=renderer.sharedMaterial;
                string path=F+"Styler_"+src.name+".mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}
                mat.mainTexture=src.mainTexture;mat.color=src.color;mat.mainTextureScale=src.mainTextureScale;
                mat.SetFloat("_ShelfHeight",cap);Record(mat);
                renderer.sharedMaterial=mat;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;Record(renderer);
            }
            return true;
        }

        static bool FitEntryApproach()
        {
            if(root.Find("EntryFittedFlagstones"))return false;
            var boundary=T("BondedDoldam");var filter=boundary.GetComponent<MeshFilter>();
            var wall=AssetDatabase.LoadAssetAtPath<Mesh>(F+"Spring_WidenedDoldam.asset");
            if(!wall)throw new System.InvalidOperationException("Missing widened courtyard masonry");
            filter.sharedMesh=wall;Record(filter);
            var hit=boundary.GetComponent<MeshCollider>();
            if(!hit)hit=boundary.gameObject.AddComponent<MeshCollider>();
            hit.sharedMesh=wall;Record(hit);
            // Earlier generators can leave collision on the hidden straight wall.
            foreach(var c in T("Court_Wall_Right").GetComponents<Collider>()){c.enabled=false;Record(c);}
            var old=T("Court_PathPavers");var paving=old.GetComponent<Renderer>().sharedMaterial;Hide(old);
            var stoop=T("Entry_Ext_Stoop");var landing=stoop.GetComponent<Renderer>().bounds;Skin(stoop,paving);
            var a=T("Court_GatePier").GetComponent<Renderer>().bounds;
            var b=T("Court_GatePier.001").GetComponent<Renderer>().bounds;
            float left=Mathf.Min(a.max.x,b.max.x)+.018f,right=Mathf.Max(a.min.x,b.min.x)-.018f;
            float gate=(left+right)*.5f,door=T("Entry_Door_Threshold").GetComponent<Renderer>().bounds.center.x;
            float start=landing.max.z+.006f,end=7.098f;
            var floor=T("Court_Floor").GetComponent<Renderer>().bounds;
            var verts=new List<Vector3>();var uv=new List<Vector2>();var index=new List<int>();
            void Face(Vector3 p,Vector3 q,Vector3 r,Vector3 s){
                var n=Vector3.Cross(q-p,r-p).normalized;int at=verts.Count;
                foreach(var v in new[]{p,q,r,s}){
                    verts.Add(v);
                    uv.Add(Mathf.Abs(n.y)>.5f?new Vector2(v.x,v.z):new Vector2(Mathf.Abs(n.x)>.5f?v.z:v.x,v.y));
                }
                index.AddRange(new[]{at,at+1,at+2,at,at+2,at+3});
            }
            Vector3 Point(float t,float cross,float lift){
                float x=Mathf.Lerp(door,gate,Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.71f,t)));
                return V(x+cross,Mathf.Lerp(landing.max.y,floor.max.y+.012f,t)+lift,Mathf.Lerp(start,end,t));
            }
            const int rows=7;const float joint=.009f, bevel=.004f;
            float half=(right-left)*.5f;
            for(int row=0;row<rows;row++){
                float lo=row/(float)rows+joint/(2*(end-start)),hi=(row+1f)/rows-joint/(2*(end-start));
                float[] cut=row%2==0?new[]{-half,0f,half}:new[]{-half,-half*.52f,half*.52f,half};
                for(int col=1;col<cut.Length;col++){
                    float l=cut[col-1]+joint/2,r=cut[col]-joint/2;
                    Vector3[] rim={Point(lo,l,-bevel),Point(hi,l,-bevel),Point(hi,r,-bevel),Point(lo,r,-bevel)};
                    Vector3[] top={Point(lo+bevel/(end-start),l+bevel,0),Point(hi-bevel/(end-start),l+bevel,0),
                        Point(hi-bevel/(end-start),r-bevel,0),Point(lo+bevel/(end-start),r-bevel,0)};
                    Face(top[0],top[1],top[2],top[3]);
                    for(int i=0;i<4;i++){int j=(i+1)%4;Face(rim[i],rim[j],top[j],top[i]);
                        Face(rim[i]+Vector3.down*.10f,rim[j]+Vector3.down*.10f,rim[j],rim[i]);}
                }
            }
            var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(index,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            var path=New("EntryFittedFlagstones",Vector3.zero);
            path.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(mesh,"EntryFittedFlagstones");
            path.gameObject.AddComponent<MeshRenderer>().sharedMaterial=paving;
            // A continuous surface under the joints prevents individual slab edges catching the player.
            verts.Clear();uv.Clear();index.Clear();
            for(int row=0;row<rows;row++){
                float t=row/(float)rows,u=(row+1f)/rows;
                Face(Point(t,-half,-.001f),Point(u,-half,-.001f),Point(u,half,-.001f),Point(t,half,-.001f));
            }
            var walk=new Mesh();walk.SetVertices(verts);walk.SetTriangles(index,0);walk.RecalculateBounds();
            path.gameObject.AddComponent<MeshCollider>().sharedMesh=SaveBlockMesh(walk,"EntryWalkSurface");
            return true;
        }
    }
}
