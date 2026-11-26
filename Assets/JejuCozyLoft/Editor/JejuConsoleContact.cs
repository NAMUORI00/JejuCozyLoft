using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        // Bake ambient contact into the receiver's UVs. The feet stay on the cabinet when a local close-up is held.
        static bool FitConsoleFrameContact()
        {
            var top=T("MediaConsole_Top");
            var filter=top.GetComponent<MeshFilter>();
            if(AssetDatabase.GetAssetPath(filter.sharedMesh)==F+"Village_ConsoleReceiverUV.asset") return false;
            var receiver=top.GetComponent<Renderer>();
            var box=receiver.bounds;
            var ends=new List<Vector2>();
            foreach(string id in new[]{"ConsolePictureFrame","AmberAvatarPortraitFrame","SageAvatarPortraitFrame"})
            {
                var frame=T(id);
                foreach(var piece in new[]{"PaperWindowMat","OriginalIllustration"})
                {
                    var r=frame.Find("InclinedFrame/"+piece).GetComponent<Renderer>();
                    r.shadowCastingMode=ShadowCastingMode.Off;Record(r);
                }
                foreach(var path in new[]{"InclinedFrame/WalnutFrameBack","FoldingFrameStand"})
                {
                    var part=frame.Find(path);
                    var verts=part.GetComponent<MeshFilter>().sharedMesh.vertices.Select(part.TransformPoint).ToArray();
                    float low=verts.Min(v=>v.y);
                    var edge=verts.Where(v=>v.y<=low+.00015f).Distinct().OrderBy(v=>Vector3.Dot(v,part.right)).ToArray();
                    var a=edge.First();var b=edge.Last();
                    ends.Add(new Vector2(a.x,a.z));ends.Add(new Vector2(b.x,b.z));
                }
            }
            var mesh=Object.Instantiate(filter.sharedMesh);
            mesh.uv=mesh.vertices.Select(v=>{
                var p=top.TransformPoint(v);
                return new Vector2((p.x-box.min.x)/box.size.x,(p.z-box.min.z)/box.size.z);
            }).ToArray();
            filter.sharedMesh=SaveBlockMesh(mesh,"ConsoleReceiverUV");Record(filter);
            const int width=1024,height=256;
            var pixels=new Color32[width*height];
            for(int y=0;y<height;y++) for(int x=0;x<width;x++)
            {
                var p=new Vector2(box.min.x+box.size.x*(x+.5f)/width,box.min.z+box.size.z*(y+.5f)/height);
                float shade=0;
                for(int i=0;i<ends.Count;i+=2)
                {
                    var ab=ends[i+1]-ends[i];
                    float u=Mathf.Clamp01(Vector2.Dot(p-ends[i],ab)/Mathf.Max(.000001f,ab.sqrMagnitude));
                    float d=(p-ends[i]-u*ab).magnitude;
                    shade=Mathf.Max(shade,.44f*Mathf.Exp(-d*d/.000027f)+.23f*Mathf.Exp(-d*d/.00036f));
                }
                // Tight contact at the feet also attenuates the tabletop under direct room light.
                float visibility=1f-.65f*shade;
                pixels[y*width+x]=new Color(visibility,visibility,visibility,1);
            }
            const string pathAO=F+"ConsoleFrameContact.png";
            var tex=new Texture2D(width,height,TextureFormat.RGB24,false,true);
            tex.SetPixels32(pixels);tex.Apply();File.WriteAllBytes(pathAO,tex.EncodeToPNG());Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(pathAO);
            var importer=(TextureImporter)AssetImporter.GetAtPath(pathAO);
            importer.sRGBTexture=false;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Trilinear;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            const string matPath=F+"ConsoleTopWithContact.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if(!mat){mat=new Material(receiver.sharedMaterial);AssetDatabase.CreateAsset(mat,matPath);}
            var contact=AssetDatabase.LoadAssetAtPath<Texture2D>(pathAO);
            mat.SetTexture("_MainTex",contact);mat.SetTexture("_OcclusionMap",contact);
            mat.EnableKeyword("_OCCLUSIONMAP");mat.SetFloat("_OcclusionStrength",1);
            receiver.receiveShadows=true;receiver.sharedMaterial=mat;Record(mat);Record(receiver);
            return true;
        }
    }
}
