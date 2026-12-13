using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using Trim=JejuWaterfront.Trim;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    sealed class YardStone
    {
        readonly GableWalk b=new GableWalk();
        Trim t=>b.stone;
        static readonly Vector3 x=Vector3.right,y=Vector3.up,z=Vector3.forward;
        static readonly Color32 oak=GableWalk.Swatch(0x905d3c,2),oiled=GableWalk.Swatch(0x603e2c,2),
            bronze=GableWalk.Swatch(0x9b7550,1),iron=GableWalk.Swatch(0x414348,1),
            zinc=GableWalk.Swatch(0x969592,1),blue=GableWalk.Swatch(0x465d71,1),
            navy=GableWalk.Swatch(0x303948,1),enamel=GableWalk.Swatch(0x696e68,1),
            ceramic=GableWalk.Swatch(0xc59475,0),gate=GableWalk.Swatch(0xA65B3E,1);
        readonly GroundPatch hill=new GroundPatch(StreetMesh("Jeju_Hillside_Terrain").transform);
        Transform root;

        void Brick(Vector3 p,Vector3 axis,float w,float h,float d,Color32 color,float bevel=.008f)
        {
            t.Beam(p-axis*w*.5f,p+axis*w*.5f,y,d,h,color,bevel);
        }
        void Contact(string id,Vector3 p,Vector3 size,float angle=0)
        {
            var obj=new GameObject(id);
            obj.transform.SetParent(root,false);
            obj.transform.SetPositionAndRotation(p,Quaternion.Euler(0,angle,0));
            obj.AddComponent<BoxCollider>().size=size;
        }
        void Slab(float xo,float zo,float width,float depth,float top,float bottom,Color32 colour,float bevel=.009f)
        {
            Brick(V(xo,(top+bottom)*.5f,zo),x,width,top-bottom,depth,colour,bevel);
        }
        void StoneStep(float xo,float zo,float width,float depth,float top,int count)
        {
            Slab(xo-.007f,zo,width-.047f,depth-.028f,top-.038f,-.299f,b.baseRock);
            for(int i=0;i<count;i++)
            {
                float d=depth/count;
                Slab(xo,zo+d*(i+.5f-.5f*count),width,d-.0055f,top,top-.051f,
                    i%3==1?b.stair:b.coping,.006f);
            }
            float bottom=-.27f;
            Contact("Workshop paving",V(xo,(top+bottom)*.5f,zo),V(width,top-bottom,depth));
        }
        void ClearSills()
        {
            var f=StreetMesh("SideMeadow2");
            var s=f.sharedMesh;
            if(s.vertexCount!=7175)throw new Exception("Check workshop verge");
            var p=InStreet(f.name);
            var lift=new bool[p.Length/7];
            for(int k=0;k<p.Length;k++)
            {
                var q=p[k];
                bool onLanding=q.x> -3.59f&&q.x< -1.984f&&q.z>12.46f&&q.z<16.099f;
                bool crossing=q.x> -3.269f&&q.x< -2.272f&&q.z>16.05f&&q.z<18.123f;
                if(onLanding||crossing)lift[k/7]=true;
            }
            var mesh=WithoutParts(s,(m,a,b,c)=>{
                if(a/7!=b/7||a/7!=c/7)throw new Exception("Unexpected meadow mesh");
                return lift[a/7];
            });
            BindRefit(f,RefitMesh(mesh,"Grass beside the workshop"));
        }
        void Bench()
        {
            ClearSills();
            // The seat boards end 7 cm behind the edge of the original piers.
            // Add a bullnose and two bearers in contact with all four boards.
            Brick(V(-3.153f,.4985f,14.32f),z,1.99f,.057f,.09f,oak,.012f);
            Brick(V(-3.151f,.434f,14.32f),z,1.328f,.082f,.078f,oiled);
            foreach(int k in new[]{-1,1}){
                float a=14.31f+k*.79f;
                Slab(-3.307f,a,.423f,.267f,.108f,-.064f,b.lava);
                Slab(-3.307f,a,.431f,.279f,.129f,.088f,b.coping);
                Brick(V(-3.308f,.451f,a),x,.42f,.043f,.236f,oiled);
                t.Stud(V(-3.111f,.455f,a),V(-3.091f,.455f,a),.008f,.008f,bronze,8);
            }
            // A 47.9 cm seat on a two-rise stoop. Use overlapping cores and
            // separate cap faces to avoid coplanar edges at each riser.
            StoneStep(-2.983f,14.289f,1.154f,2.823f,.048f,5);
            StoneStep(-2.212f,14.289f,.387f,2.831f,-.086f,5);
            StoneStep(-2.974f,12.693f,1.165f,.363f,-.086f,2);
            StoneStep(-2.974f,15.886f,1.165f,.363f,-.086f,2);
            // Lead from the porch across the yard to the garden platform.
            for(int i=0;i<4;i++){
                float px=-2.835f+.045f*i;
                float pz=16.312f+i*.478f;
                float top=-.189f+.006f*Sin(i*3.61f);
                Slab(px,pz,.753f,.441f,top,-.266f,i%2==0?b.coping:b.ash,.015f);
                b.Grass(V(px+.501f,-.229f,pz+.058f),.187f,i+91);
            }
            foreach(int u in new[]{-1,1})
            foreach(int v in new[]{-1,1}){
                float px=-2.64f+.435f*u,pz=18.95f+.72f*v;
                Slab(px,pz,.211f,.225f,-.177f,-.322f,b.baseRock);
                Slab(px,pz,.174f,.19f,-.158f,-.198f,b.coping);
                Slab(px,pz,.142f,.146f,.036f,-.014f,oiled);
                t.Stud(V(px+.064f*u,.011f,pz),V(px+.077f*u,.011f,pz),.011f,.011f,bronze);
            }
            foreach(int sign in new[]{-1,1})
                Brick(V(-2.64f+.414f*sign,.069f,18.95f),z,1.362f,.077f,.072f,oak);
            Contact("Resting deck",V(-2.64f,-.052f,18.95f),V(1.106f,.416f,1.73f));
            Contact("Stone bench",V(-3.311f,.299f,14.32f),V(.403f,.456f,1.981f));
            // A small terracotta herb pot gives the threshold a lived-in end.
            var p=V(-3.177f,.048f,15.478f);
            t.Stud(p,p+y*.212f,.103f,.146f,ceramic,14);
            t.Stud(p+y*.194f,p+y*.236f,.158f,.155f,gate,14);
            t.Stud(p+y*.231f,p+y*.241f,.138f,.139f,b.peat,14);
            b.Grass(p+y*.234f,.244f,73);
            b.Clover(p+y*.232f,.206f,14);
        }

        void Cistern(int home,Vector3 foot)
        {
            var house=StreetMesh("JejuRural_BodyLow_"+home).transform;
            var outwards=house.right;
            var side=house.forward;
            var k=house.lossyScale.x;
            float width=1.069f*k;
            var ground=new float[9];
            for(int j=0;j<9;j++){
                var w=foot+width*.5f*((j%3-1)*outwards+(j/3-1)*side);
                ground[j]=hill.Height(w.x,w.z,-50);
            }
            float baseY=foot.y-.93f;
            float floor=ground.Min()-.101f;
            float crown=Max(ground.Max()+.073f,baseY+.153f);
            if(floor< -6 || crown>foot.y-.31f || k<.8f || k>1.01f)
                throw new Exception("Check tank foundation "+home);
            Vector3 Local(float a,float h,float v)=>foot+(outwards*a+side*v)*k+y*h;
            // Close the whole footprint, also on the downhill side. The
            // lower course is dark lava. The cut cap runs past all four edges.
            Brick(foot+y*((floor+crown)*.5f-foot.y),outwards,width-.036f,crown-floor,width-.036f,b.baseRock,.015f);
            Brick(foot+y*(crown-foot.y+.011f),outwards,width,.075f,width,b.coping,.013f);
            Brick(foot+y*(crown-foot.y+.067f),outwards,width-.086f,.041f,width-.086f,b.lava);
            Brick(foot-y*.009f,outwards,.986f*k,.073f,.986f*k,enamel);
            var rad=.46f*k;
            foreach(float h in new[]{.068f,.32f,.64f,.879f}){
                t.Stud(foot+y*h,foot+y*(h+.038f),rad+.014f,rad+.018f,blue,12,false);
                t.Stud(foot+y*(h+.038f),foot+y*(h+.05f),rad+.018f,rad-.003f,navy,12,false);
                t.Stud(foot+y*(h-.011f),foot+y*h,rad-.003f,rad+.014f,navy,12,false);
            }
            t.Stud(foot+y*.932f,foot+y*.972f,rad+.026f,rad+.021f,blue,12);
            t.Stud(foot+y*.971f,foot+y*1.013f,rad+.021f,rad*.52f,navy,12);
            t.Stud(foot+y*1.012f,foot+y*1.069f,.153f*k,.158f*k,iron,16);
            t.Stud(foot+y*1.05f,foot+y*1.075f,.161f*k,.161f*k,enamel,16);
            // Service hatch, louvres and stainless pull.
            float rise=foot.y-crown-.194f;
            float h0=-.089f-.5f*rise;
            Brick(Local(.452f,h0,0),side,.712f*k,rise,.032f,iron);
            Brick(Local(.478f,h0,0),side,.677f*k,rise-.033f,.025f,enamel);
            for(int i=0;i<5;i++)
                Brick(Local(.495f,h0+rise*(.091f+i*.059f),-.048f),side,.406f*k,.014f,.019f,iron,.004f);
            Brick(Local(.523f,h0,.252f),side,.029f,.115f,.033f,zinc);
            foreach(float hh in new[]{-.041f,.041f})
                t.Stud(Local(.482f,h0+hh,.252f),Local(.523f,h0+hh,.252f),.008f,.008f,iron);
            // The pipe rests on brackets tied to the wall and reaches a real
            // union below the tank. Do not leave an open end over the grass.
            void Line(Vector3 a,Vector3 d,float radius,Color32 metal)
                =>t.Stud(a,d,radius,radius,metal,10);
            var valve=Local(-.674f,.219f,-.058f);
            Line(Local(-.425f,.219f,-.058f),valve,.03f,zinc);
            Line(valve,Local(-.674f,-.274f,-.058f),.032f,zinc);
            Line(Local(-.674f,-.274f,-.058f),Local(-1.036f,-.274f,-.058f),.032f,zinc);
            Line(Local(-.712f,.219f,-.058f),Local(-.626f,.219f,-.058f),.049f,bronze);
            Line(Local(-.674f,-.057f,-.058f),Local(-.674f,.047f,-.058f),.049f,bronze);
            Line(Local(-.674f,0,-.056f),Local(-.674f,0,-.176f),.013f,iron);
            Brick(Local(-.674f,0,-.177f),outwards,.123f,.026f,.024f,gate);
            Line(Local(-.933f,-.274f,-.058f),Local(-1.001f,-.274f,-.058f),.087f,iron);
            var pipe=Local(-.843f,.688f,.106f);
            Line(Local(-.405f,.688f,.106f),pipe,.026f,enamel);
            Line(pipe,Local(-.843f,-.215f,.106f),.027f,enamel);
            Line(Local(-.843f,-.215f,.106f),Local(-.989f,-.215f,.106f),.027f,enamel);
            foreach(float hh in new[]{.086f,.557f}){
                Brick(Local(-.908f,hh,.106f),outwards,.19f,.028f,.055f,iron);
                Line(Local(-.843f,hh-.021f,.106f),Local(-.843f,hh+.021f,.106f),.037f,zinc);
            }
            // Standpipe visible from the street.
            Line(Local(.405f,.081f,-.157f),Local(.515f,.081f,-.157f),.031f,bronze);
            Line(Local(.405f,.839f,-.157f),Local(.515f,.839f,-.157f),.031f,bronze);
            Line(Local(.499f,.066f,-.157f),Local(.499f,.854f,-.157f),.015f,zinc);
            foreach(float hh in new[]{.128f,.431f,.786f})
                Line(Local(.499f,hh,-.157f),Local(.499f,hh+.025f,-.157f),.024f,iron);
            float height=foot.y+1-floor;
            Contact("Cistern and pump",foot+y*(1-height*.5f),V(k,height,k),house.eulerAngles.y);
            Debug.Log("YARD_CISTERN "+home+" toe "+floor+" slab "+crown+" to soil "+ground.Min()+".."+ground.Max());
        }
        public void Set()
        {
            var owner=GameObject.Find("Quay masonry and shutters").transform.parent;
            root=new GameObject("Side yards and storage").transform;
            root.SetParent(owner,false);
            Bench();
            Cistern(2,V(17.789f,-3.368f,-30.596f));
            Cistern(7,V(-17.4605f,-3.009f,-31.877f));
            Cistern(9,V(40.454f,-.402f,-13.566f));
            Cistern(11,V(-26.125f,-.558f,-16.696f));
            IslandDrive.Model("Workshop yard and pump stands",root,t.Bake("Inshore water tanks"),M("Breeze through the cuttings"));
            Debug.Log("YARD_STONE triangles "+t.ix.Count/3);
        }
    }
    public static void FitWorkshopYards()
    {
        if(GameObject.Find("Side yards and storage"))return;
        new YardStone().Set();
        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
}
