using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    // Bake sky visibility for the streets and the courtyard once. No runtime camera or render texture.
    static Texture2D BakeStreetContact(Scene scene)
    {
        const int size=512;
        const float left=-38, south=-28, span=72;
        var floor=new float[size*size];var buildings=new float[size*size];var trees=new float[size*size];
        for(int i=0;i<floor.Length;i++)floor[i]=buildings[i]=trees[i]=-30f;
        foreach(var mf in scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MeshFilter>())){
            var r=mf.GetComponent<MeshRenderer>();var mesh=mf.sharedMesh;
            if(!mesh||!r||!r.enabled||r.bounds.max.y< -8 ||r.bounds.min.y>12)continue;
            var b=r.bounds;
            if(b.max.x<left||b.min.x>left+span||b.max.z<south||b.min.z>south+span)continue;
            string n=mf.name.ToLowerInvariant();
            bool ground=r.sharedMaterials.Any(m=>m&&m.shader.name=="Jeju/Scanned Ground")||n=="inland_hallasan";
            bool plant=n.Contains("tree")||n.Contains("pine")||n.Contains("canop")||n.Contains("leaf")||n.Contains("camellia")||n.Contains("grove")||n.Contains("hedge");
            bool solid=n.Contains("house")||n.Contains("wall")||n.Contains("eaves")||n.Contains("roof")||n.Contains("building")||n.Contains("annex")||n.Contains("villa")||n.Contains("carport")||n.Contains("cafe")||n.Contains("grill")||n.Contains("parked")||n.Contains("sportage")||n.Contains("jejucar")||n.Contains("facade")||n.Contains("coasthomes")||n.Contains("inlandhomes");
            if(!(ground||plant||solid))continue;
            var target=solid?buildings:plant?trees:floor;
            var vertices=mesh.vertices;var matrix=mf.transform.localToWorldMatrix;
            for(int i=0;i<vertices.Length;i++){
                var p=matrix.MultiplyPoint3x4(vertices[i]);
                vertices[i]=V((p.x-left)*size/span-.5f,p.y,(p.z-south)*size/span-.5f);
            }
            var tris=mesh.triangles;
            for(int k=0;k<tris.Length;k+=3){
                var a=vertices[tris[k]];var u=vertices[tris[k+1]]-a;var v=vertices[tris[k+2]]-a;
                float det=u.x*v.z-u.z*v.x;if(Mathf.Abs(det)<.0001f)continue;
                int xmin=Mathf.Max(0,Mathf.CeilToInt(a.x+Mathf.Min(0,Mathf.Min(u.x,v.x))));
                int xmax=Mathf.Min(size-1,Mathf.FloorToInt(a.x+Mathf.Max(0,Mathf.Max(u.x,v.x))));
                int zmin=Mathf.Max(0,Mathf.CeilToInt(a.z+Mathf.Min(0,Mathf.Min(u.z,v.z))));
                int zmax=Mathf.Min(size-1,Mathf.FloorToInt(a.z+Mathf.Max(0,Mathf.Max(u.z,v.z))));
                for(int z=zmin;z<=zmax;z++)for(int x=xmin;x<=xmax;x++){
                    float dx=x-a.x,dz=z-a.z;
                    float s=(dx*v.z-dz*v.x)/det,t=(u.x*dz-u.z*dx)/det;
                    if(s<0||t<0||s+t>1.0001f)continue;
                    int p=z*size+x;target[p]=Mathf.Max(target[p],a.y+s*u.y+t*v.y);
                }
            }
        }
        var pixels=new Color32[size*size];float[] radii={.20f,.46f,.94f,1.64f,2.65f,4.2f};
        var offsets=new Vector2Int[16,radii.Length];
        for(int i=0;i<16;i++)for(int k=0;k<radii.Length;k++){
            float angle=(i+.31f)*2*Mathf.PI/16;
            offsets[i,k]=new Vector2Int(Mathf.RoundToInt(Mathf.Cos(angle)*radii[k]*size/span),Mathf.RoundToInt(Mathf.Sin(angle)*radii[k]*size/span));
        }
        for(int z=0;z<size;z++)for(int x=0;x<size;x++){
            int p=z*size+x;float f=floor[p],occlusion=0;
            if(f> -20)for(int i=0;i<16;i++){
                float highest=0;
                for(int k=0;k<radii.Length;k++){
                    int j=Mathf.Clamp(z+offsets[i,k].y,0,size-1)*size+Mathf.Clamp(x+offsets[i,k].x,0,size-1);
                    float wall=Mathf.Max(0,buildings[j]-f-.05f),leaf=Mathf.Max(0,trees[j]-f-.12f);
                    float d=radii[k];highest=Mathf.Max(highest,Mathf.Max(wall/Mathf.Sqrt(d*d+wall*wall),.58f*leaf/Mathf.Sqrt(d*d+leaf*leaf))*(1-.10f*k));
                }
                occlusion+=highest/16f;
            }
            byte value=(byte)Mathf.RoundToInt(255*(1-.47f*occlusion));
            pixels[p]=new Color32(value,value,value,255);
        }
        string path=F+"LaneSkyVisibility.png";var tex=new Texture2D(size,size,TextureFormat.RGB24,false,true);
        tex.SetPixels32(pixels);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.sRGBTexture=false;importer.mipmapEnabled=true;
        importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
}

