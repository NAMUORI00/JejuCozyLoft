using UnityEngine;
namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static void FitSeasonalTrees(JejuTimeWeatherController wx,GroundPatch terrain)
        {
            // Reuse the crossed silhouettes, preserving the two existing atlas tiles.
            // Salt-exposed crowns spread low and lean together, upland pines stand taller.
            foreach(string id in new[]{"Woodland_Oreum_Left","Woodland_Oreum_Right","Woodland_Oreum_FarLeft","VillageShelterbelts"})
            {
                var f=T(id).GetComponent<MeshFilter>();
                var patch=Object.Instantiate(f.sharedMesh);
                var v=patch.vertices;var uv=patch.uv;
                bool hill=id=="VillageShelterbelts";
                for(int k=0;k+7<v.Length;k+=8){
                    Vector3 foot=(v[k]+v[k+1])*.5f;
                    float height=v[k+2].y-foot.y;
                    float shelter=Mathf.PerlinNoise(foot.x*.087f+7,foot.z*.137f+2);
                    float kind=Mathf.Repeat(Mathf.Sin(foot.z*13.406f+foot.x*37.75f)*173.4f,1f);
                    bool pine=kind<(hill?.36f:.65f);
                    float u=pine?.002f:.502f;
                    float spread=hill?(pine?.67f:1.16f):Mathf.Lerp(1.42f,.84f,shelter);
                    float size=hill?(pine?1.43f:1f):(.64f+.47f*shelter+.22f*kind);
                    for(int j=0;j<8;j++){
                        var delta=v[k+j]-foot;
                        float t=uv[k+j].y;
                        v[k+j]=foot+V(delta.x*spread+height*t*(hill?.04f:.19f),delta.y*size-.095f,delta.z*spread+height*t*.045f);
                        uv[k+j].x=u+(j%4==1||j%4==2?.496f:0);
                    }
                }
                patch.vertices=v;patch.uv=uv;patch.RecalculateBounds();
                f.sharedMesh=IslandDrive.Save(patch,F+"Sheltered_"+id+".asset");Record(f);
            }
            var grove=new IslandOrchard(false);
            void Tree(float x,float z,float height,int species)
            {
                var y=terrain.Height(x,z,-100f);
                if(y< -12f)return;
                grove.Tree(V(x,y-.055f,z),height,species);
            }
            // Leave the central view from the glass clear. Separate the three overlapping eastern crowns.
            foreach(string id in new[]{"00","02","04","07"})Hide(T("Planted_JejuGardenTree_"+id));
            Tree(8.9f,-8.05f,4.65f,0);Tree(5.6f,-11.4f,5.37f,1);Tree(-6.58f,-12.7f,4.41f,0);
            Tree(-9.8f,-18.8f,4.85f,2);
            Tree(2.96f,-28.85f,3.7f,1);Tree(23.9f,-28.76f,4.02f,0);
            Tree(-23.91f,-30.21f,3.84f,1);Tree(-32.6f,-27.14f,4.3f,2);
            Tree(35.7f,-27.16f,4.75f,1);
            foreach(string id in new[]{"Planted_CC0_CoastalPine_08","Planted_CC0_CoastalPine_17","Planted_CC0_CoastalPine_11",
                         "Planted_JejuGardenTree_01","Planted_JejuGardenTree_08"})
            {
                var tree=T(id);var p=tree.position;
                if(id.EndsWith("_08")&&id.Contains("Coastal"))p.x=-39.1f;
                if(id.EndsWith("_17")){p.x=39.6f;p.z=-37.4f;}
                p.y=terrain.Height(p.x,p.z,-12)-.09f;
                tree.position=p;Record(tree);
            }
            wx.seasonalHills=M("Inland_Evergreens");
            grove.Finish(wx,root,F);
        }
    }
}
