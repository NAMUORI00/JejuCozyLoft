using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    // Permanent geometry only. Trains of cars, people, animated objects and
    // moving clouds must not leave their silhouette on the ground.
    public static void FitStreetLightField(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=A+"Scenes/JejuCozyLoft.unity")throw new Exception("Load the complete village");
        var field=new LaneHorizon();
        var surfaces=Object.FindObjectsOfType<MeshRenderer>().Where(r=>r.enabled && r.GetComponent<MeshFilter>()).ToArray();
        foreach(var item in surfaces) field.Scan(item);
        var atlas=field.Bake();
        string[] receivers={"Jeju/Village Paving","Jeju/VillageWindows","Jeju/InlandLandscape","Jeju/Scanned Ground","Jeju/Street joinery"};
        var wx=Object.FindObjectOfType<JejuTimeWeatherController>();
        var lime=AssetDatabase.LoadAssetAtPath<Material>(F+"DistrictLimeRender.mat");
        var sample=surfaces.SelectMany(r=>r.sharedMaterials).First(m=>m&&m.name=="Inland_GlassStudio");
        var sky=new HashSet<Material>(wx.outdoorWeatherMaterials);
        var night=new HashSet<Material>(wx.villageSurfaces);
        foreach(var mat in surfaces.SelectMany(r=>r.sharedMaterials).Where(m=>m && receivers.Contains(m.shader.name)).Distinct()){
            if(mat.shader.name=="Jeju/VillageWindows" && !new[]{"DistrictWarmGlass","DistrictQuietGlass","DistrictLimeRender","VillaClayBrick"}.Contains(mat.name))continue;
            if(mat.shader.name=="Jeju/InlandLandscape" && !new[]{"Inland_MineralRender","Inland_Hallasan","Inland_Basalt"}.Contains(mat.name))continue;
            if(mat.shader.name=="Jeju/Scanned Ground" && !new[]{"ScannedMeadow","ScannedShoulder","ScannedPavement"}.Contains(mat.name))continue;
            if(!mat.HasProperty("_LaneDaylight"))throw new Exception(mat.name+" lacks daylight receiver");
            mat.SetTexture("_LaneDaylight",atlas);
            if(mat.name=="Inland_Hallasan"){
                var turf=AssetDatabase.LoadAssetAtPath<Texture2D>(F+"GroundMeadowColor.jpg");
                var earth=AssetDatabase.LoadAssetAtPath<Texture2D>(F+"GroundShoulderColor.jpg");
                if(!turf||!earth)throw new Exception("Missing ground samples");
                mat.SetTexture("_FieldGround",turf);
                mat.SetTexture("_FieldEarth",earth);
            }
            if(mat.shader.name=="Jeju/Village Paving"){
                foreach(var pair in new[]{("Road","GroundRoad"),("Stone","GroundPavement")}){
                    mat.SetTexture("_"+pair.Item1+"Albedo",AssetDatabase.LoadAssetAtPath<Texture2D>(F+pair.Item2+"Color.jpg"));
                    mat.SetTexture("_"+pair.Item1+"Detail",AssetDatabase.LoadAssetAtPath<Texture2D>(F+pair.Item2+"Detail.png"));
                }
            }
            if(mat.shader.name=="Jeju/VillageWindows"){
                mat.SetTexture("_Lime",lime.mainTexture);
                mat.SetTexture("_Rooms",sample.mainTexture);
                sky.Add(mat);
                night.Add(mat);
            }
            if(mat.shader.name=="Jeju/Street joinery"){sky.Add(mat);night.Add(mat);}
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            Debug.Log("STREET LIGHT FIELD "+AssetDatabase.GetAssetPath(mat));
        }
        wx.outdoorWeatherMaterials=sky.Where(m=>m).ToArray();
        wx.villageSurfaces=night.Where(m=>m).ToArray();
        Sync(wx);
        EditorSceneManager.MarkSceneDirty(scene);
    }
    sealed class LaneHorizon {
        const int W=1536,H=1024,S=W*H;
        const float pitch=180f/W;
        readonly float[] earth=Enumerable.Repeat(-8f,S).ToArray(), roof=Enumerable.Repeat(-8f,S).ToArray();
        readonly byte[] weight=new byte[S], walkway=new byte[S];
        int At(Vector3 p){
            int x=Mathf.Clamp(Mathf.FloorToInt((p.x+90)/pitch),0,W-1);
            int z=Mathf.Clamp(Mathf.FloorToInt((p.z+48)/pitch),0,H-1);
            return x+z*W;
        }
        public float Ground(Vector3 p){return earth[At(p)];}
        public bool OnStreet(Vector3 p){return walkway[At(p)]!=0;}
        public void Scan(MeshRenderer r){
            var b=r.bounds;
            if(b.min.y>19 || b.max.y< -6.5f || b.min.x>90 || b.max.x< -90 || b.min.z>72 || b.max.z< -48) return;
            string id=r.name;
            if(r.GetComponentInParent<Rigidbody>() || id.Contains("Car_") || id.Contains("Taxi") || id.Contains("Oncoming") || id.Contains("Traffic") || id.Contains("Commuter"))return;
            var mf=r.GetComponent<MeshFilter>();
            var m=mf.sharedMesh;
            if(!m) return;
            var mats=r.sharedMaterials;
            Vector3[] v=null;
            for(int f=0;f<Math.Min(m.subMeshCount,mats.Length);f++){
                var mat=mats[f];if(!mat)continue;
                string shader=mat.shader.name,k=mat.name;
                bool road=k=="Village paving"||k=="Hamlet paving";
                bool isGround=k=="Salt grass and scoria" || k=="ScannedMeadow" || k=="Inland_Hallasan" || (road && id!="Basalt verges and lamps" && id!="HarborLaybys") || k=="ScannedShoulder";
                bool tree=shader=="Jeju/Maritime woodland" || shader.Contains("Evergreen") || k.Contains("Camellia") || k.Contains("pine_tree") || k.Contains("Broadleaf") || id.Contains("Tree_") || id.Contains("Foliage") || id.Contains("Canopy");
                bool town=id.EndsWith("Homes") || id.EndsWith("Flats") || id.Contains("House_") || id.Contains("Villa") || id.Contains("Ancillary") || id.Contains("Residence");
                bool obstacle=k=="SpringBasalt" || k=="Inland_Basalt" || k=="DistrictLimeRender" || k=="VillaClayBrick" || k=="SpringZinc" || k=="CourtyardSlate" || k=="SpringTimber" || k=="Inland_MineralRender" ||
                  id.Contains("Lane") || id.Contains("Windbreak") || id.Contains("Roof") || id.Contains("Veranda") || id.Contains("BusStop") || k.Contains("RoofTile") || k.Contains("Street") || id=="Basalt verges and lamps" ||
                  (shader=="Jeju/Street joinery") || k.Contains("Basalt") || k=="Mat_ConcreteTTP";
                if(!(town||obstacle||tree||isGround||road))continue;
                if(v==null){
                    v=m.vertices;
                    var tx=mf.transform.localToWorldMatrix;
                    for(int j=0;j<v.Length;j++){
                        var p=tx.MultiplyPoint3x4(v[j]);
                        v[j]=new Vector3((p.x+90)/pitch-.5f,p.y,(p.z+48)/pitch-.5f);
                    }
                }
                int[] tri=m.GetTriangles(f);
                byte darkness=tree?(byte)124:(byte)255;
                var color=road?m.colors32:null;
                for(int j=0;j<tri.Length;j+=3){
                    int ix=tri[j];
                    bool flat=isGround;
                    if(road&&color.Length==v.Length){
                        int code=Mathf.RoundToInt(color[ix].r*(16f/255));
                        flat=code<7 || (code>=10 && code<14);
                    }
                    Raster(v[ix],v[tri[j+1]],v[tri[j+2]],flat,darkness,road);
                }
            }
        }
        void Raster(Vector3 a,Vector3 b,Vector3 c,bool ground,byte strength,bool road){
            int lx=Math.Max(0,Mathf.CeilToInt(Math.Min(a.x,Math.Min(b.x,c.x))));
            int hx=Math.Min(W-1,Mathf.FloorToInt(Math.Max(a.x,Math.Max(b.x,c.x))));
            int lz=Math.Max(0,Mathf.CeilToInt(Math.Min(a.z,Math.Min(b.z,c.z))));
            int hz=Math.Min(H-1,Mathf.FloorToInt(Math.Max(a.z,Math.Max(b.z,c.z))));
            if(hx<lx || hz<lz)return;
            b-=a;c-=a;
            float det=b.x*c.z-b.z*c.x;if(Math.Abs(det)<.00001f)return;
            float inv=1/det;
            for(int z=lz;z<=hz;z++)for(int x=lx;x<=hx;x++){
                float u=((x-a.x)*c.z-(z-a.z)*c.x)*inv;
                float v=((z-a.z)*b.x-(x-a.x)*b.z)*inv;
                if(u<-.0001f||v<-.0001f||u+v>1.0001f)continue;
                int i=x+z*W;float y=a.y+b.y*u+c.y*v;
                if(ground){if(y>earth[i]) earth[i]=y;if(road)walkway[i]=1;}
                else if(y>roof[i]){roof[i]=y;weight[i]=strength;}
            }
        }
        public Texture2D Bake(string key="Seolchon daylight"){
            const int sectors=12;
            int[] stride={1,2,4,7,11,17,26,39,58,86,126};
            int margins=stride.Last()+2;
            var offsets=new int[sectors,stride.Length];
            var slope=new float[stride.Length];
            for(int d=0;d<sectors;d++){
                double a=d*Math.PI*2/sectors+.15;
                for(int s=0;s<stride.Length;s++){
                    int reach=stride[s];
                    offsets[d,s]=(int)Math.Round(reach*Math.Cos(a))+W*(int)Math.Round(reach*Math.Sin(a));
                    slope[s]=1f/(reach*pitch+.11f);
                }
            }
            var pixels=new Color32[S];
            byte Pack(float x)=>(byte)Math.Max(0,Math.Min(255,(int)(x+.5f)));
            Parallel.For(0,H,z=>{
                for(int x=0;x<W;x++){
                    int px=x+z*W;
                    float h=earth[px];
                    float horizon=0;
                    if(x>1 && z>1 && x<W-2 && z<H-2 && h>-7f){
                        int edge=Math.Min(Math.Min(x,W-1-x),Math.Min(z,H-1-z));
                        for(int d=0;d<sectors;d++){
                            float maxOcc=0;
                            for(int i=0;i<stride.Length;i++){
                                if(edge<margins && edge<=stride[i])break;
                                int k=px+offsets[d,i];
                                float above=(roof[k]-h-.072f)*slope[i];
                                if(above<=0)continue;
                                float occ=above/(.71f+above)*(weight[k]*(1f/255))*(2.15f/(2.15f+pitch*stride[i]));
                                if(occ>maxOcc)maxOcc=occ;
                            }
                            horizon+=maxOcc;
                        }
                    }
                    float access=1f-1.32f*horizon/sectors;
                    pixels[px]=new Color32(Pack(Math.Max(.21f,access)*255),Pack((Math.Max(roof[px],earth[px])+8)*8),weight[px],Pack((h+8)*8));
                }
            });
            var sky=new Texture2D(W,H,TextureFormat.RGBA32,true,true){name=key,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=1};
            sky.SetPixels32(pixels);sky.Apply(true,false);
            return IslandDrive.Save(sky,F+sky.name+".asset");
        }
    }
 }
}

