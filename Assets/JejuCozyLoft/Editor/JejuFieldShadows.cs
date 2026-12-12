using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    sealed partial class Croft
    {
        // Footprints are baked in an editor pass. A single lookup grounds all
        // the changing foliage without using hundreds of realtime shadows.
        sealed class SoilMap {
            public const int W=1024,H=256;
            const float scale=5.12f;
            public byte[] data;
            readonly float origin;
            readonly int channels;
            public SoilMap(float start,bool upland=false){
                origin=start;channels=upland?2:1;
                data=new byte[H*W*channels];
                for(int i=0;i<data.Length;i+=channels)data[i]=255;
            }
            public void Mark(Vector3 p,float a,float b,float outer,float weight,float field=0){
                float x=(p.x+100)*scale-.5f,z=(p.z-origin)*scale-.5f;
                a*=scale;b*=scale;outer=Max(.76f,outer*scale);
                int x0=Max(0,FloorToInt(x-a-outer)),x1=Min(W-1,CeilToInt(x+a+outer));
                int z0=Max(0,FloorToInt(z-b-outer)),z1=Min(H-1,CeilToInt(z+b+outer));
                for(int j=z0;j<=z1;j++)for(int i=x0;i<=x1;i++){
                    float dx=Max(0,Abs(i-x)-a),dz=Max(0,Abs(j-z)-b);
                    float k=SmoothStep(1,0,Clamp01(Sqrt(dx*dx+dz*dz)/outer));
                    int id=(j*W+i)*channels;
                    data[id]=(byte)Min(data[id],RoundToInt(255*(1-weight*k)));
                    if(channels==2)data[id+1]=(byte)Max(data[id+1],RoundToInt(255*field*k));
                }
            }
            public Texture2D Store(string tag){
                var tex=new Texture2D(W,H,channels==2?TextureFormat.RG16:TextureFormat.R8,true,true){
                    name=tag,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
                };
                tex.SetPixelData(data,0);tex.Apply(true);
                return IslandDrive.Save(tex,F+tag+".asset");
            }
        }
        readonly SoilMap lowlands=new SoilMap(-54),uplands=new SoilMap(60,true);
        void GroundLight(JejuTimeWeatherController wx){
            var turf=T("Jeju_Hillside_Terrain").GetComponent<Renderer>().sharedMaterial;
            var prev=turf.GetTexture("_RootField") as Texture2D;
            if(!prev||prev.width!=SoilMap.W||prev.height!=SoilMap.H||prev.format!=TextureFormat.R8)
                throw new Exception("Field shelter map");
            var existing=prev.GetRawTextureData();
            for(int j=0;j<lowlands.data.Length;j++)lowlands.data[j]=Min(existing[j],lowlands.data[j])==existing[j]?existing[j]:lowlands.data[j];
            var rr=T("Jeju_Reed_Cards");var reeds=rr.GetComponent<MeshFilter>().sharedMesh;
            var group=reeds.triangles.Distinct().ToArray();
            var uv=reeds.uv;var v=reeds.vertices;
            foreach(int i in group)if(uv[i].y<.01f&&Abs(uv[i].x-.5f)<.06f)
                lowlands.Mark(rr.TransformPoint(v[i]),.081f,.054f,.414f,.548f);
            foreach(var g in plots){
                int rows=CeilToInt(2*g.l/.44f);
                for(int j=0;j<=rows;j++)for(int k=-2;k<=2;k++){
                    var q=g.P(k*g.b*.451f,0,Lerp(-g.l,g.l,j/(float)rows));
                    lowlands.Mark(q,.17f,.154f,.535f,.64f);
                }
            }
            foreach(var p in parent.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("Shearwater ")))
                lowlands.Mark(p.transform.position,.25f,.24f,p.bounds.size.x*.62f,.47f);
            foreach(var site in new[]{V(-41,0,73),V(8,0,86),V(54,0,81),V(-68,0,91)}){
                uplands.Mark(site+V(4.44f,0,4.25f),8.11f,8.19f,2.85f,0,.957f);
            }
            var trees=T("InlandGardenTrees");
            var mesh=trees.GetComponent<MeshFilter>().sharedMesh;
            v=mesh.vertices;
            var indices=new HashSet<int>(mesh.triangles);
            for(int j=0;j+7<v.Length;j+=8)if(indices.Contains(j)){
                var p=trees.TransformPoint((v[j]+v[j+1])*.5f);
                if(p.z<59||p.z>110)continue;
                float r=Clamp((v[j]-v[j+1]).magnitude*.53f,.51f,2.44f);
                uplands.Mark(p,0,0,r,.45f);
            }
            var floor=lowlands.Store("Shelter beneath the wild grasses");
            var belt=uplands.Store("Around the high farms");
            if(!wx.ridgeTop.HasProperty("_TerraceShade"))throw new Exception("Farming belt shader");
            turf.SetTexture("_RootField",floor);Record(turf);AssetDatabase.SaveAssetIfDirty(turf);
            wx.ridgeTop.SetTexture("_TerraceShade",belt);Record(wx.ridgeTop);AssetDatabase.SaveAssetIfDirty(wx.ridgeTop);
            Debug.Log("FIELD LIGHT "+group.Length+" reed points "+uplands.data.Count(x=>x<251&&x>4)+" graduated shadows");
        }
    }
 }
}
