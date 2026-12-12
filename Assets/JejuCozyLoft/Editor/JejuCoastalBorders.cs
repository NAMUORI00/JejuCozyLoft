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
            var vein=new List<Vector2>();
            void Node(Vector3 p,Color tint,float weight,float group,float seed,float across,float along)
            {
                points.Add(p);colours.Add(new Color(tint.r,tint.g,tint.b,seed));
                uv.Add(new Vector2(group,weight));
                vein.Add(new Vector2(across,along));
            }
            void Tri(int a,int b,int c){tris.Add(a);tris.Add(b);tris.Add(c);}
            void Stem(Vector3 p,Vector3 q,float r,float w0,float w1,Color tone)
            {
                var axis=(q-p).normalized;
                var side=Vector3.Cross(axis,Vector3.right).normalized;
                var other=Vector3.Cross(axis,side);
                int k=points.Count;
                for(int j=0;j<3;j++){
                    float t=2.0943951f*j;
                    var v=side*Mathf.Cos(t)+other*Mathf.Sin(t);
                    var c=tone*(.71f+.169f*Mathf.Cos(t+.23f));
                    Node(p+v*r,c,w0,2.47f,0,0,0);
                    Node(q+v*(r*.75f),c*1.17f,w1,2.47f,0,0,1);
                    int a=k+j*2,b=k+((j+1)%3)*2;
                    Tri(a,b,a+1);Tri(a+1,b,b+1);
                }
            }
            // A short petiole opens into a broad leaf with a folded centre,
            // a pair of bent shoulders and a downturned tip. Colours carry
            // underside shade, not a hard shadow painted into the texture.
            void Blade(Vector3 foot,Vector3 dir,float span,float width,Color tint,float lift,float flex)
            {
                int n=points.Count;
                float twist=Range(-.23f,.23f),seed=Range(.042f,.987f);
                float curl=Range(.166f,.389f);
                var right=Vector3.Cross(up,dir).normalized;
                void StemPoint(float t,float side,float broad,float depth){
                    var p=foot+dir*(span*t)+up*(span*(lift*t+.155f*Mathf.Sin(Mathf.PI*t)-curl*t*t*t));
                    p+=side*width*broad*(right+up*twist)+up*(depth*width);
                    float bright=.466f+.495f*t+.197f*side*twist+depth*.31f;
                    Node(p,tint*bright,flex+t*.073f,2+Mathf.Abs(side)*.4f,seed,side,t);
                }
                StemPoint(0,0,0,0);
                for(int j=0;j<3;j++){
                    float t=j==0?.208f:j==1?.488f:.755f;
                    float s=j==0?.73f:j==1?1:.671f;
                    StemPoint(t-.018f,-1,s,.054f+twist*.177f);
                    StemPoint(t,0,0,.196f);
                    StemPoint(t+.017f,1,s*.941f,.012f-twist*.128f);
                }
                StemPoint(1,0,0,0);
                Tri(n,n+1,n+2);Tri(n,n+2,n+3);
                for(int j=0;j<2;j++)for(int e=0;e<2;e++){
                    int k=n+1+j*3+e;
                    Tri(k,k+3,k+4);Tri(k,k+4,k+1);
                }
                Tri(n+7,n+10,n+8);Tri(n+8,n+10,n+9);
            }
            void Floret(Vector3 core,Vector3 face,float radius,Color tint,float spin,float flex,float seed)
            {
                var basis=Vector3.Cross(Mathf.Abs(face.x)>.8f?Vector3.forward:Vector3.right,face).normalized;
                var side=Vector3.Cross(face,basis);
                int origin=points.Count;
                Node(core,Color.Lerp(tint,new Color(.757f,.662f,.347f),.246f),flex,3,seed,0,0);
                for(int j=0;j<20;j++){
                    float angle=spin+j*(Mathf.PI/10);
                    var radial=basis*Mathf.Cos(angle)+side*Mathf.Sin(angle);
                    float length=j%5==0?.272f:(j%5==1||j%5==4)?.783f:.994f;
                    float lip=j%5==0?.048f:(j%5==1||j%5==4)?.277f:.164f;
                    float light=.84f+.18f*Vector3.Dot(radial,up)+.043f*Mathf.Sin(angle*4.7f);
                    var p=core+radius*(radial*length+face*lip);
                    Node(p,tint*light,flex,3+length,seed,Mathf.Cos(angle)*length,Mathf.Sin(angle)*length);
                    Tri(origin,origin+j+1,origin+(j+1)%20+1);
                }
            }
            void Bush(Vector3 basePos,float height,float diameter,Color tint)
            {
                var green=Color.Lerp(new Color(.048f,.135f,.063f),new Color(.143f,.259f,.08f),Range(0,1));
                float spin=Range(0,6.28f);
                var bole=Color.Lerp(green,new Color(.32f,.214f,.107f),.415f);
                int heads=diameter<.64f?3:4;
                for(int j=0;j<heads;j++){
                    var dir=Radial(spin+j*2.39996f);
                    float h=height*Range(.711f,1.019f);
                    float spread=diameter*Range(.18f,.329f);
                    if(j==0){h=height*.983f;spread*=.418f;}
                    var baseStem=basePos+dir*(.097f*diameter);
                    var fork=basePos+dir*(spread*.794f)+up*(h*.49f);
                    var tip=basePos+dir*spread+up*(h*.893f);
                    Stem(baseStem,fork,.0115f,0,.41f,bole);
                    Stem(fork,tip,.0085f,.41f,.804f,bole);
                    float angle=spin+1.471f*j+Range(-.22f,.22f);
                    for(int n=0;n<4;n++){
                        float f=n==0?.29f:n==1?.487f:n==2?.681f:.85f;
                        var node=f<.49f?Vector3.Lerp(baseStem,fork,f/.49f):Vector3.Lerp(fork,tip,(f-.49f)/.403f);
                        var blade=Radial(angle+n*1.564f);
                        float span=diameter*(n==3?.202f:.282f)*Range(.874f,1.114f);
                        for(int sign=-1;sign<=1;sign+=2){
                            var mid=(blade*sign+dir*.322f).normalized;
                            Blade(node,mid,span,span*Range(.31f,.417f),green*Range(.924f,1.36f)*(.79f+.29f*f),
                                Range(.059f,.397f),f*.89f);
                        }
                    }
                    float radius=Range(.093f,.145f)*diameter+.011f;
                    var hue=Color.Lerp(tint,new Color(.594f,.588f,.882f),Range(.029f,.292f));
                    float season=Range(.012f,.984f);
                    // Spiral points wrap around each head. A short calyx connects
                    // each individual floret to the flowering shoot.
                    for(int f=0;f<11;f++){
                        float y=(f+.035f)/10.23f;
                        var normal=(Radial(angle+f*2.39996f)*Mathf.Sqrt(1-y*y)+up*y).normalized;
                        var centre=tip+radius*normal;
                        float light=.684f+.384f*y+Range(-.061f,.09f);
                        int k=points.Count;
                        var edge=Vector3.Cross(normal,up).normalized*.004f;
                        Node(tip+edge,green*.45f,.804f,2.47f,0,0,0);
                        Node(tip-edge,green*.55f,.804f,2.47f,0,0,0);
                        Node(centre,green*.883f,.832f,2.47f,0,0,1);
                        Tri(k,k+2,k+1);
                        Floret(centre,(normal+up*.135f).normalized,radius*Range(.491f,.642f),hue*light,angle+f*.74f,.832f,season);
                    }
                }
            }
            // Root the billows in the actual triangulated slope. A flat linear
            // approximation had suspended some of the lower mustard stalks.
            var ground=GameObject.Find("Jeju_Hillside_Terrain");
            var source=ground?ground.GetComponent<MeshFilter>().sharedMesh:null;
            Vector3[] land=null;int[] faces=null;
            if(source&&source.isReadable){
                land=source.vertices;faces=source.triangles;
                for(int n=0;n<land.Length;n++)land[n]=ground.transform.TransformPoint(land[n]);
            }
            Vector3 Rooted(Vector3 p,float depth){
                if(land==null)return p;
                float highest=float.NegativeInfinity;
                for(int n=0;n<faces.Length;n+=3){
                    var a=land[faces[n]];var b=land[faces[n+1]]-a;var c=land[faces[n+2]]-a;
                    float determinant=b.x*c.z-b.z*c.x;
                    if(Mathf.Abs(determinant)<.00001f)continue;
                    var q=p-a;
                    float u=(q.x*c.z-q.z*c.x)/determinant;
                    float v=(b.x*q.z-b.z*q.x)/determinant;
                    if(u<-.0001f||v<-.0001f||u+v>1.0001f)continue;
                    highest=Mathf.Max(highest,a.y+b.y*u+c.y*v);
                }
                if(!float.IsNegativeInfinity(highest))p.y=highest-depth;
                return p;
            }
            var sky=new Color(.117f,.254f,.542f);
            var violet=new Color(.34f,.21f,.52f);
            var pearl=new Color(.67f,.62f,.39f);
            void Border(Vector3 a,Vector3 b,int count,float h)
            {
                for(int j=0;j<count;j++) {
                    var p=Vector3.Lerp(a,b,(j+Range(.1f,.9f))/count);
                    Bush(Rooted(p,.061f),h*Range(.72f,1.12f),Range(.51f,.95f),j%5==0?pearl:Color.Lerp(sky,violet,Range(0,1)));
                }
            }
            void Bake(string id)
            {
                var mesh=new Mesh();
                if(points.Count>=65000||points.Count!=vein.Count)throw new System.Exception("Flower bed budget "+id+" "+points.Count);
                mesh.SetVertices(points);mesh.SetColors(colours);mesh.SetUVs(0,uv);mesh.SetUVs(1,vein);mesh.SetTriangles(tris,0);
                mesh.RecalculateNormals();mesh.RecalculateBounds();
                var saved=SaveBlockMesh(mesh,id);
                AssetDatabase.SaveAssetIfDirty(saved);
                if(!meshOnly){
                    var bed=New(id,Vector3.zero);
                    bed.gameObject.AddComponent<MeshFilter>().sharedMesh=saved;
                    var r=bed.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=M("Inland_Evergreens");
                    r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                }
                points.Clear();uv.Clear();vein.Clear();colours.Clear();tris.Clear();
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
                    p=Rooted(p,.052f);
                    var axis=V(Range(-.11f,.11f),Range(.49f,.864f),Range(-.1f,.1f));
                    var bud=p+axis;
                    var tint=new Color(.196f,.327f,.095f);
                    Stem(p,bud,.0056f,0,.949f,tint);
                    var facing=Radial(Range(0,6.28f));
                    for(int a=1;a<=3;a++)
                        Blade(p+axis*(a*.205f),Radial(j+k*.701f+a*2.39f),Range(.083f,.13f),.028f,tint,.321f,.194f*a);
                    float spread=Range(.022f,.037f);
                    for(int a=0;a<3;a++){
                        var spur=Radial(k+a*2.095f);
                        var petal=bud+spread*(spur*.931f+up*(a==2?1.26f:.315f));
                        Stem(bud,petal,.0021f,.949f,.969f,tint);
                        Floret(petal,(spur*.63f+up+facing*.362f).normalized,spread*.92f,
                            new Color(.943f,.64f,.033f)*Range(.843f,1.042f),a+k,.969f,Range(.035f,.992f));
                    }
                }
            }
            Bake("SeawardHydrangeas");
            Border(V(-1.41f,-.25f,3.50f),V(-1.42f,-.23f,7.15f),7,1.02f);
            int bank=0;
            foreach(var bed in CourtBeds()){
                for(int j=0;j<bed.count;j++){
                    float x=((j+Range(.411f,.589f))/bed.count-.5f)*bed.length;
                    var p=bed.Point(x,.156f,Range(-.023f,.023f));
                    var tint=bank%4==1?pearl:Color.Lerp(sky,violet,Range(.146f,.866f));
                    Bush(p,Range(.528f,.793f),Range(.49f,.652f),tint);
                }
                bank++;
            }
            Border(V(6.23f,-.32f,13.27f),V(11.81f,-.32f,13.27f),8,.89f);
            Border(V(-10f,-.31f,11.52f),V(-5.7f,-.31f,11.52f),7,.91f);
            Bake("LaneHydrangeas");
        }
    }
}
