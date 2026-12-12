using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

namespace JejuCozyLoft.Editor
{
    // Rebuild after major changes to the furniture layout. Neither the meshes nor
    // the scene are edited. The menu only updates the two maps and named finishes.
    public static class JejuLoftFinish
    {
        const string Folder="Assets/JejuCozyLoft/";
        const string Out=Folder+"GuestFixtures/";
        const int X=256, Y=144, Z=128;
        static readonly Vector3 Origin=new Vector3(-7,-.5f,-4);

        static T Save<T>(T value,string id) where T:UnityEngine.Object
        {
            var path=Out+id+".asset";
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            value.name=id;
            if(!asset) { AssetDatabase.CreateAsset(value,path); return value; }
            EditorUtility.CopySerialized(value,asset);
            UnityEngine.Object.DestroyImmediate(value);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

        // Rasterize triangles along their dominant axis. Clip the iteration
        // bounds before the loops since some terrain meshes extend for kilometres.
        static void Stamp(float[] field,Vector3 a,Vector3 b,Vector3 c)
        {
            var ab=b-a; var ac=c-a; var cross=Vector3.Cross(ab,ac);
            int w=Abs(cross.x)>Abs(cross.z)?0:2;
            if(Abs(cross.y)>Abs(cross[w])) w=1;
            if(Abs(cross[w])<.00001f)return;
            int u=(w+1)%3,v=(u+1)%3;
            var dim=new Vector3Int(X,Y,Z);
            var low=Vector3.Min(a,Vector3.Min(b,c));
            var high=Vector3.Max(a,Vector3.Max(b,c));
            if(high[w]<0 || low[w]>=dim[w])return;
            int x0=Max(0,FloorToInt(low[u])),x1=Min(dim[u]-1,FloorToInt(high[u]));
            int y0=Max(0,FloorToInt(low[v])),y1=Min(dim[v]-1,FloorToInt(high[v]));
            float inv=1/cross[w];
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                float du=x+.5f-a[u],dv=y+.5f-a[v];
                float s=(du*ac[v]-dv*ac[u])*inv, t=(dv*ab[u]-du*ab[v])*inv;
                if(s<-.0001f||t<-.0001f||s+t>1.0001f)continue;
                int z=FloorToInt(a[w]+s*ab[w]+t*ac[w]);
                if(z<0||z>=dim[w])continue;
                int ix=w==2?x+X*(y+Y*z):w==1?y+X*(z+Y*x):z+X*(x+Y*y);
                field[ix]=1;
            }
        }
        static void Smooth(float[] src,float[] dest,int stride,int n)
        {
            int block=stride*n;
            for(int start=0;start<src.Length;start+=block)
            for(int c=0;c<n;c++){
                int low=c<1?0:stride, high=c==n-1?0:stride;
                int offset=start+c*stride;
                for(int i=offset;i<offset+stride;i++)
                    dest[i]=.25f*(src[i-low]+src[i+high]+2*src[i]);
            }
        }
        static Texture3D Contact(MeshRenderer[] renderers)
        {
            var volume=new Bounds(Origin+new Vector3(8,4.5f,4),new Vector3(16,9,8));
            var field=new float[X*Y*Z];
            var scratch=new float[field.Length];
            foreach(var r in renderers) {
                if(!r.enabled || !r.gameObject.activeInHierarchy || !volume.Intersects(r.bounds)
                   || r.bounds.size.sqrMagnitude<.0064f || r.bounds.size.sqrMagnitude>1100)continue;
                if(r.GetComponentInParent<VRC.SDKBase.VRC_Pickup>() || r.GetComponentInParent<Animator>())continue;
                bool moving=false;
                for(var tr=r.transform;tr;tr=tr.parent){
                    string label=tr.name.ToLowerInvariant();
                    if(label.Contains("pivot")||label.Contains("cafedoor")||label.Contains("jungmun")
                        ||label.Contains("curtain")||label.Contains("mirror")||label.Contains("pickup")
                        ||label.Contains("sash")||label.Contains("sliding")||label.Contains("foldingdoor")){moving=true;break;}
                }
                if(moving)continue;
                var f=r.GetComponent<MeshFilter>(); if(!f||!f.sharedMesh)continue;
                var mesh=f.sharedMesh; var verts=mesh.vertices;
                var matrix=r.localToWorldMatrix;
                for(int k=0;k<verts.Length;k++)verts[k]=(matrix.MultiplyPoint3x4(verts[k])-Origin)*16;
                var mats=r.sharedMaterials;
                for(int j=0;j<Min(mats.Length,mesh.subMeshCount);j++){
                    if(!mats[j] || mats[j].renderQueue>2450 || mesh.GetTopology(j)!=MeshTopology.Triangles)continue;
                    var ix=mesh.GetTriangles(j);
                    for(int i=0;i<ix.Length;i+=3)Stamp(field,verts[ix[i]],verts[ix[i+1]],verts[ix[i+2]]);
                }
            }
            for(int i=0;i<2;i++){
                Smooth(field,scratch,1,X);Smooth(scratch,field,X,Y);Smooth(field,scratch,X*Y,Z);
                var tmp=field;field=scratch;scratch=tmp;
            }
            var map=new Texture3D(X,Y,Z,TextureFormat.R8,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var bytes=new byte[field.Length];
            for(int i=0;i<field.Length;i++)bytes[i]=(byte)RoundToInt(255*field[i]);
            map.SetPixelData(bytes,0);map.Apply(false);
            return Save(map,"LoftContact");
        }
        static Texture2D FinishMap()
        {
            const int n=512;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=2};
            var channels=new Color32[n*n];
            float Fold(float x,float y){
                float u=x+.21f*Sin(2*y+x)+.082f*Sin(y*4-3*x);
                float v=y+.14f*Cos(2*x+3*y)+.052f*Cos(7*x-y);
                float f=Sin(5*v+2*u)*.14f+Sin(9*v-u)*.095f+Sin(16*v+u*3)*.035f;
                return f*(.69f+.30f*Cos(x*2-y))+.084f*Sin(4*u+2*v)+.075f*Sin(7*u-3*v);
            }
            const float step=2*PI/n;
            for(int j=0;j<n;j++)for(int i=0;i<n;i++){
                float x=i*step,y=j*step;
                float warp=y+.061f*Sin(2*x+y)+.017f*Sin(5*x+2*y)+.01f*Cos(7*x-5*y);
                float line=.14f*Sin(17*warp+Sin(x+4*y))+.10f*Cos(33*warp+x)+.05f*Sin(68*warp-x*2)+.08f*Cos(5*y-x);
                float fold=Fold(x,y);
                channels[j*n+i]=new Color(.5f+line,.5f+fold,.5f+6*(fold-Fold(x+step,y)),.5f+6*(fold-Fold(x,y+step)));
            }
            tex.SetPixels32(channels);tex.Apply(true);
            return Save(tex,"LoftWovenGrain");
        }
        [MenuItem("Jeju/Loft/Bake soft furniture finishes")]
        public static void Bake()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=Folder+"Scenes/JejuCozyLoft.unity"||Application.isPlaying) return;
            var shader=Shader.Find("Jeju/LoftSurface");
            if(!shader || ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("LoftSurface shader needs attention.");
            var renderers=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).ToArray();
            var field=Contact(renderers);var pattern=FinishMap();
            var materials=renderers.SelectMany(r=>r.sharedMaterials)
                .Where(m=>m && AssetDatabase.GetAssetPath(m).StartsWith(Folder)).Distinct().ToArray();
            int count=0;
            void Assign(string names,Vector4 amount,Vector4 balance,Vector4 options)
            {
                var list=new HashSet<string>(names.Split(' '));
                foreach(var m in materials.Where(m=>list.Contains(m.name))){
                    if((m.shader.name!="Standard" && m.shader!=shader)||m.renderQueue!=2000||m.IsKeywordEnabled("_EMISSION"))continue;
                    m.shader=shader;
                    m.shaderKeywords=new[]{"_NORMALMAP","_METALLICGLOSSMAP","_OCCLUSIONMAP"}
                        .Where(k=>m.GetTexture(k=="_NORMALMAP"?"_BumpMap":k=="_METALLICGLOSSMAP"?"_MetallicGlossMap":"_OcclusionMap")).ToArray();
                    if(m.name=="Mat_WalnutVeneer" || m.name=="KitchenShellQuartz"){
                        bool desk=m.name=="Mat_WalnutVeneer";
                        var top=renderers.FirstOrDefault(r=>r.name==(desk?"Workbench_Return_Top":"DiningIsland"));
                        if(top){
                            var b=top.bounds;
                            m.SetVector("_LipBounds",new Vector4(b.min.x,b.min.z,b.max.x,b.max.z));
                            m.SetFloat("_LipHeight",b.max.y);
                            m.EnableKeyword("_SOFT_RIM");
                        }
                    }
                    m.SetTexture("_ContactField",field);m.SetTexture("_TouchMap",pattern);
                    // Leave the original palette colour for the Udon comfort menu.
                    var tone=m.name=="Mat_TileBacksplash"?new Vector4(.98f,1.32f,1.36f,.31f):balance;
                    m.SetVector("_Finish",amount);m.SetVector("_Balance",tone);m.SetVector("_Settings",options);
                    EditorUtility.SetDirty(m);AssetDatabase.SaveAssetIfDirty(m);count++;
                }
            }
            Assign("Mat_PlasterWall",Vector4.zero,new Vector4(1.02f,1.25f,1.43f,.02f),new Vector4(.57f,.43f,.19f,0));
            Assign("Mat_WoodFloor",new Vector4(.32f,.08f,0,0),new Vector4(1.07f,1.12f,1.15f,.28f),new Vector4(.74f,.59f,.39f,0));
            Assign("Mat_WalnutVeneer CabinetOak SpringThresholdWalnut RidgeCeilingWood SpringTimber",
                new Vector4(.56f,.10f,0,0),new Vector4(1.14f,1.24f,1.27f,.27f),new Vector4(.56f,1.18f,.47f,0));
            Assign("SpringCabinetFace Mat_CabinetSage Mat_CabinetCashmere",
                new Vector4(.14f,.07f,0,0),new Vector4(.97f,1.11f,1.17f,.19f),new Vector4(.54f,1.4f,.32f,0));
            Assign("PercaleSage PercaleIvory PercaleTurnback RidgeClayLinen Spring_LinenBlue Mat_CushionA Mat_CushionB Mat_CushionCream CampDownShell CampDownLining",
                new Vector4(.06f,.34f,0,0),new Vector4(1.06f,1.15f,1.20f,.09f),new Vector4(.67f,1.24f,.21f,.23f));
            Assign("RidgeFlatweave Mat_WovenRug RidgeLinenCurtain RidgeLinenHem LivingBlackoutCotton",
                new Vector4(.18f,.16f,0,0),new Vector4(.99f,1.08f,1.12f,.14f),new Vector4(.39f,1.6f,.20f,.12f));
            Assign("KitchenShellQuartz BathWallPorcelain Mat_BathTile Mat_TileBacksplash EntryPorcelain PlumbingPorcelain",
                new Vector4(.025f,.075f,.045f,.04f),new Vector4(1.01f,1.22f,1.35f,.4f),new Vector4(.58f,2.18f,.51f,.04f));
            Assign("Mat_WashTowerBeige Mat_WashTowerSage Mat_StainlessSteel SpringSatinAlloy Mat_MetalBrass",
                Vector4.zero,new Vector4(1,1.08f,1.13f,.08f),new Vector4(.36f,.6f,.61f,0));
            var basalt=materials.FirstOrDefault(m=>m.name=="SpringBasalt");
            if(basalt && basalt.HasProperty("_CoastalStone")){
                basalt.SetFloat("_CoastalStone",1);
                EditorUtility.SetDirty(basalt);
                AssetDatabase.SaveAssetIfDirty(basalt);
            }
            Debug.Log("Loft finishes saved: "+count);
        }
    }
}

