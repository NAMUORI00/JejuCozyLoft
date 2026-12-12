using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static void FitVistaGlass()
        {
            // Only these four surfaces use the facade treatment, never signs or foliage.
            foreach(string name in new[]{"DistrictLimeRender","VillaClayBrick","DistrictQuietGlass","DistrictWarmGlass"}) {
                var material=M(name);
                if(!material || !material.HasProperty("_Exterior"))continue;
                material.SetFloat("_Exterior",name=="DistrictLimeRender"?1:name=="VillaClayBrick"?2:3);
                Record(material);
                AssetDatabase.SaveAssetIfDirty(material);
            }
            var path=F+"CoastalSightline.mat";
            var glass=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!glass) {
                glass=new Material(Shader.Find("Jeju/CoastalSightline"));
                AssetDatabase.CreateAsset(glass,path);
            }
            foreach(var t in original.Where(t=>t)) {
                var n=t.name;
                if (!(n.StartsWith("Terrace_CafeDoor_") || n.StartsWith("RidgePanorama") ||
                      n.StartsWith("RidgeSideLight") || n=="East fixed light" || n=="Loft_BackWin_Glass" ||
                      n=="KitchenCourtWindow" || n=="Wing_WindowGlass" || n=="RoofWindowSash" ||
                      n=="Bath_Clerestory_Glass" || n=="ClerestoryGlass")) continue;
                var r=t.GetComponent<MeshRenderer>();
                if(!r) continue;
                var mats=r.sharedMaterials;
                if(!mats.Any(m=>m && m.name=="Mat_GlassClear"))continue;
                r.sharedMaterials=mats.Select(m=>m && m.name=="Mat_GlassClear"?glass:m).ToArray();
                Record(r);
            }
        }

        // Flower borders baked into two static, collider-free meshes. UV0.x > 1
        // selects the vertex-colour branch of the existing weather-aware trees.
        [MenuItem("Jeju/Loft/Rebuild garden meshes")]
        public static void RefreshFlowerBeds()
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.path==A+"Scenes/JejuCozyLoft.unity" && !Application.isPlaying)
                PlantCozyBorders(true);
        }

        static void PlantCozyBorders(bool meshOnly=false)
        {
            var rng=new System.Random(1214);
            float Range(float low,float high)=>Mathf.Lerp(low,high,(float)rng.NextDouble());
            var points=new List<Vector3>();
            var colours=new List<Color32>();
            var uv=new List<Vector2>();
            var tris=new List<int>();
            var up=Vector3.up;
            Vector3 Radial(float angle)=>V(Mathf.Cos(angle),0,Mathf.Sin(angle));
            void Vertex(Vector3 p,Color c,float flex,float u=2) {
                points.Add(p);colours.Add(new Color(c.r,c.g,c.b,1));uv.Add(new Vector2(u,flex));
            }
            void Leaf(Vector3 p,Vector3 axis,float width,Color c,float bend) {
                var side=Vector3.Cross(axis,up).normalized*width;
                var mid=p+axis*.52f+up*(width*.55f);
                int k=points.Count;
                Vertex(p,c*.31f,0);Vertex(mid-side,c*.64f,bend*.5f,2.4f);
                Vertex(p+axis,c*1.02f,bend);Vertex(mid+side,c*.83f,bend*.5f,2.4f);
                tris.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            void Blossom(Vector3 p,Color tone,float size,float bend)
            {
                int k=points.Count;
                // A shallow cup per floret. Encode distance from the centre in
                // the spare UV range rather than increasing the triangle count.
                Vertex(p+up*size*.10f,tone*.81f,bend,3);
                float angle=Range(0,6);
                for(int j=0;j<8;j++){
                    var dir=Radial(angle+j*.785398f);
                    float radius=(j%2==0?1:.79f)*size;
                    Vertex(p+dir*radius+up*Range(.01f,.43f)*size,tone*Range(.76f,1.07f),bend,4);
                    tris.Add(k);tris.Add(k+j+1);tris.Add(k+(j+1)%8+1);
                }
            }
            void Bush(Vector3 basePos,float height,float diameter,Color tint)
            {
                var green=Color.Lerp(new Color(.048f,.145f,.064f),new Color(.185f,.296f,.081f),Range(0,1));
                float spin=Range(0,6);
                for(int j=0;j<30;j++){
                    var dir=Radial(spin+j*2.4f);
                    float level=Range(.15f,.93f);
                    var p=basePos+dir*Range(.03f,.24f)*diameter;
                    Leaf(p,dir*(diameter*(.58f-level*.42f))+up*height*level,
                         Range(.046f,.127f)*diameter,green*Range(.7f,1.3f),level);
                }
                for(int j=0;j<5;j++) {
                    var dir=Radial(spin+j*2.39f);
                    var tip=basePos+dir*(diameter*Range(.055f,.34f))+up*height*Range(.66f,1.06f);
                    Leaf(basePos,tip-basePos,.016f,green,.8f);
                    for(int b=0;b<3;b++) {
                        var branch=Radial(spin+b*2.1f+j*1.45f);
                        Leaf(Vector3.Lerp(basePos,tip,.73f),branch*.151f+up*.045f,.06f,green,.78f);
                    }
                    float cap=diameter*Range(.068f,.117f);
                    for(int f=0;f<12;f++) {
                        float y=(f+.5f)/12;
                        var q=tip+cap*(Radial(f*2.4f)*Mathf.Sqrt(1-y*y)+up*y);
                        float shade=.46f+.56f*y+.13f*Mathf.Sin(spin+f*2.4f);
                        Blossom(q,tint*(Range(.87f,1.1f)*shade),cap*.61f,.8f);
                    }
                }
            }
            var sky=new Color(.135f,.288f,.57f);
            var violet=new Color(.34f,.21f,.52f);
            var pearl=new Color(.67f,.62f,.39f);
            void Border(Vector3 a,Vector3 b,int count,float h)
            {
                for(int j=0;j<count;j++) {
                    var p=Vector3.Lerp(a,b,(j+Range(.1f,.9f))/count);
                    Bush(p,h*Range(.72f,1.12f),Range(.51f,.95f),j%5==0?pearl:Color.Lerp(sky,violet,Range(0,1)));
                }
            }
            void Bake(string id)
            {
                var mesh=new Mesh();
                mesh.SetVertices(points);mesh.SetColors(colours);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);
                mesh.RecalculateNormals();mesh.RecalculateBounds();
                var saved=SaveBlockMesh(mesh,id);
                AssetDatabase.SaveAssetIfDirty(saved);
                if(!meshOnly){
                    var bed=New(id,Vector3.zero);
                    bed.gameObject.AddComponent<MeshFilter>().sharedMesh=saved;
                    var r=bed.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=M("Inland_Evergreens");
                    r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                }
                points.Clear();uv.Clear();colours.Clear();tris.Clear();
            }
            // Lower through the centre of the deck to retain the lighthouse sightline.
            Border(V(-5.2f,-.18f,-5.84f),V(-1.48f,-.18f,-5.82f),7,1.10f);
            Border(V(.29f,-.20f,-5.82f),V(3.8f,-.26f,-5.94f),7,1.085f);
            Border(V(5.88f,-.38f,-4.29f),V(8.66f,-.46f,-4.33f),5,1.04f);
            // Small groups of mustard flowers on the seaward slope.
            for(int j=0;j<17;j++) {
                float x=Range(-8,8),z=Range(-10.2f,-6.16f);
                for(int k=0;k<16;k++){
                    var p=V(x+Range(-.92f,.92f),-.51f+.105f*(z+7),z+Range(-.49f,.49f));
                    var axis=V(Range(-.11f,.11f),Range(.55f,.93f),Range(-.1f,.1f));
                    Leaf(p,axis,.016f,new Color(.175f,.28f,.04f),1);
                    Blossom(p+axis,new Color(.98f,.62f,.026f),Range(.026f,.049f),1);
                }
            }
            Bake("SeawardHydrangeas");
            Border(V(-1.41f,-.25f,3.50f),V(-1.42f,-.23f,7.15f),7,1.02f);
            Border(V(-.91f,-.25f,7.48f),V(1.84f,-.25f,7.48f),5,.99f);
            Border(V(3.84f,-.25f,7.48f),V(8.66f,-.25f,7.48f),9,1);
            Border(V(9.03f,-.31f,6.8f),V(9.12f,-.32f,2.87f),7,1.10f);
            Border(V(6.23f,-.32f,13.27f),V(11.81f,-.32f,13.27f),8,.89f);
            Border(V(-10f,-.31f,11.52f),V(-5.7f,-.31f,11.52f),7,.91f);
            Bake("LaneHydrangeas");
        }
    }
}
