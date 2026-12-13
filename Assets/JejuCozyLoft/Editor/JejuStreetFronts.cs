using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;
using Trim=JejuWaterfront.Trim;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    sealed class WalkFronts
    {
        static readonly Vector3 y=Vector3.up,x=Vector3.right,z=Vector3.forward;
        readonly GableWalk b=new GableWalk();
        Trim trim=>b.stone;
        readonly Color32 wood=GableWalk.Swatch(0x835d40,2),end=GableWalk.Swatch(0x534338,2),
            frame=GableWalk.Swatch(0x565855,1),glass=GableWalk.Swatch(0x3c565e,1),
            bronze=GableWalk.Swatch(0x967a55,1),flax=GableWalk.Swatch(0xbda782,0);
        VillageStreet way;
        static Vector3 Shift(Vector3 p)
        {
            if(p.x< -10.98f||p.x> -4.03f||p.z<32.47f||p.z>33.76f)return p;
            float f=1-Clamp01(Abs(p.x+7.485f)/3.379f);
            return p-z*(.564f*SmoothStep(0,1,f));
        }
        static Mesh Adjust(Component c,Mesh src,string name,Func<int,Vector3,Vector3> change)
        {
            var mesh=O.Instantiate(src);
            var v=src.vertices;
            var t=c.transform;
            int count=0;
            for(int i=0;i<v.Length;i++)
            {
                var p=t.TransformPoint(v[i]);var q=change(i,p);
                if((p-q).sqrMagnitude<.00000001f)continue;
                v[i]=t.InverseTransformPoint(q);count++;
            }
            if(count<4)throw new Exception("No matching surface "+name);
            mesh.vertices=v;mesh.RecalculateBounds();
            return RefitMesh(mesh,name);
        }
        static void Repair(string id,string label,Func<int,Vector3,Vector3> change)
        {
            var f=StreetMesh(id);
            BindRefit(f,Adjust(f,f.sharedMesh,label,change));
        }
        void ShapeEdges()
        {
            // The studio rear and foundation used to occupy most of
            // the lower pavement. Hold all the front window and joinery datums.
            foreach(string part in new[]{"ConcreteTTP","PlasterWall","RoofTile_Blue"})
                Repair("Inland_Studio_"+part,"Pottery rear "+part,(i,p)=>p.z>22?p-z*2.08f:p);
            Repair("Seolchon lanes","Pottery and stair recess",(i,p)=>Shift(p));
            var guard=GameObject.Find("Village walk limits").GetComponent<MeshCollider>();
            guard.sharedMesh=Adjust(guard,guard.sharedMesh,"Entry niche guard",(i,p)=>Shift(p));
            Record(guard);
            way=new VillageStreet();
            // Keep the door access clear of the last wall cap.
            var f=StreetMesh("VillageGardenWalls");
            if(f.sharedMesh.vertexCount!=1440)throw new Exception("Recheck orchard masonry");
            var o=WithoutParts(f.sharedMesh,(s,a,b,c)=>(a>=504&&a<528)||(a>=1224&&a<1248));
            BindRefit(f,RefitMesh(o,"Orchard gate return"));
            f=StreetMesh("NeighbourParcelWalls");
            if(f.sharedMesh.vertexCount!=46682)throw new Exception("Recheck corner house wall");
            // Leave a short right-angle toe. The original second row went
            // through the window-boxes and the drain elbow of the house.
            bool Remove(int k)=>k>=38480&&k<39312 || k>=39520&&k<40352 || k>=40560&&k<41392;
            var parcel=WithoutParts(f.sharedMesh,(s,a,b,c)=>Remove(a));
            BindRefit(f,RefitMesh(parcel,"Trimmed orchard gable"));
            // Move the complete standard (lamp, cantilever and foot) to
            // the kerb. Keep the light bar in line with its own column.
            Repair("StreetFurniture","Cycle lane standards",(i,p)=>
                i>=72&&i<=95 || i>=360&&i<408?p-z*.305f:
                i>=96&&i<=119 || i>=408&&i<456?p-z*.314f:p);
            foreach(var pt in new[]{V(-13.5f,.441f,30.81f),V(4,.486f,32.38f)})
            {
                trim.Stud(pt-y*.56f,pt+y*.131f,.107f,.099f,b.baseRock);
                trim.Stud(pt+y*.117f,pt+y*.157f,.102f,.09f,frame);
            }
            // Move both the stone troughs and their flowers parallel to
            // the gable. Leave a drainage slot between the sill and the wall.
            Vector3 SetBack(Vector3 p)=>p+V(-.331f,0,.256f);
            Repair("Village sills E villas","Recessed window boxes",(i,p)=>i>=9456&&i<9600?SetBack(p):p);
            Repair("Courtyard leaves E villas","Flowers by the entry",(i,p)=>i>=4984&&i<5344?SetBack(p):p);
            // One buried rock pierced the right edge of the green path.
            Repair("Vista_Kit_JejuBasalt","Tucked high water stones",(i,p)=>
                p.x>23.5f&&p.x<25.11f&&p.z< -40.04f&&p.z> -41.83f&&p.y< -3.84f?p-y*.422f:p);
        }

        void Shelf(float at,float h,float depth,float width,float height,float thickness,Color32 color,float bevel=.007f)
        {
            var p=V(at,h,depth);
            trim.Beam(p-x*width*.5f,p+x*width*.5f,y,thickness,height,color,bevel);
        }
        void Potter()
        {
            // Kiln room. Rear glazing kept at shoulder height on the working
            // side. A real reveal surrounds the dark privacy glass.
            const float wall=21.72f;
            Shelf(-12.15f,.325f,wall+.023f,5.218f,.467f,.072f,b.baseRock);
            Shelf(-12.15f,.573f,wall+.033f,5.222f,.049f,.098f,b.coping);
            Shelf(-12.15f,2.936f,wall+.052f,5.29f,.093f,.122f,end);
            for(int i=0;i<2;i++)
            {
                float c=-13.224f+2.13f*i;
                Shelf(c,2.019f,wall+.031f,1.536f,.712f,.077f,end);
                Shelf(c,2.019f,wall+.071f,1.428f,.614f,.016f,glass);
                foreach(int dir in new[]{-1,1})
                {
                    Shelf(c+.729f*dir,2.012f,wall+.086f,.036f,.647f,.061f,wood);
                    Shelf(c+.361f*dir,2.012f,wall+.083f,.021f,.647f,.037f,wood);
                    Shelf(c,2.019f+.319f*dir,wall+.081f,1.511f,.038f,.065f,wood);
                    Shelf(c,2.019f+.116f*dir,wall+.091f,1.478f,.016f,.021f,frame);
                    Shelf(c+.482f*dir,2.461f,wall+.071f,.046f,.152f,.157f,wood);
                }
                Shelf(c,2.012f,wall+.083f,.044f,.631f,.044f,wood);
                Shelf(c,2.534f,wall+.081f,1.68f,.056f,.201f,wood);
                Shelf(c,2.559f,wall+.095f,1.744f,.022f,.222f,frame);
                Shelf(c,1.637f,wall+.079f,1.632f,.064f,.181f,b.coping);
            }
            const float spout=-9.798f;
            trim.Stud(V(spout,.118f,21.824f),V(spout,3.098f,21.824f),.037f,.037f,frame,10);
            foreach(float h in new[]{.276f,1.482f,2.873f})
            {
                Shelf(spout,h,21.762f,.042f,.023f,.086f,frame);
                trim.Stud(V(spout,h-.014f,21.824f),V(spout,h+.014f,21.824f),.043f,.043f,bronze);
            }
            Shelf(spout,.118f,21.862f,.243f,.118f,.277f,b.baseRock);
            for(int j=-3;j<=3;j++)Shelf(spout+j*.028f,.182f,21.927f,.016f,.014f,.117f,frame,.003f);
            // Air vent with recessed horizontal louvres.
            Shelf(-12.196f,.935f,21.744f,1.044f,.393f,.079f,b.coping);
            for(int j=0;j<6;j++)Shelf(-12.196f,.811f+j*.047f,21.794f,.926f,.024f,.032f,frame);
        }
        Vector3 EndOfBed(Vector3 a,bool north)
        {
            float X=a.x;
            if(north)
            {
                // The stone landing projects from each stoop to the drain.
                if(X> -8.94f&&X< -6.57f)return V(X,.675f,33.186f);
                if(X> -2.08f&&X<.197f)return V(X,.695f,34.428f);
                if(X>13.74f&&X<16.041f)return V(X,.669f,36.566f);
                float depth=X< -15.11f?1.56f:X< -6.63f?.365f:X<3.56f?.43f:
                    X<5.01f?.579f:X<14.01f?1.39f:1.8f;
                return a+z*depth+y*(depth*.114f-.037f);
            }
            if(X> -14.79f&&X< -9.39f)return V(X,.059f,21.691f);
            float d=X< -17.78f?1.15f:X< -8.65f?1.041f:X<.69f?a.z-21.228f:
                X<8.07f?1.125f:X<15.32f?a.z-23.829f:X<21.2f?Max(.301f,a.z-23.81f-(X-15.25f)*.217f):1.44f;
            return a-z*d-y*.104f;
        }
        bool Entry(float x0,bool north)
        {
            return north? x0> -8.76f&&x0< -6.595f||x0> -2.11f&&x0<.188f||x0>13.7f&&x0<16.129f
               : x0> -15.142f&&x0< -14.56f || x0>.57f&&x0<2.18f||x0>5.7f&&x0<7.46f;
        }
        void Garden(Vector3[] line,int start,int finish,bool north)
        {
            int sign=north?1:-1;
            Vector3 outwards=z*sign;
            for(int i=start;i<finish;i++)
            {
                if(!north&&(i==51||i==52) || north&&i>=53&&i<56)continue;
                const int pieces=5;
                for(int m=0;m<pieces;m++)
                {
                    Vector3 a=VillageStreet.At(line,i+m/(float)pieces);
                    Vector3 d=VillageStreet.At(line,i+(m+1f)/pieces);
                    float X=(a.x+d.x)*.5f;
                    bool entry=Entry(X,north);
                    var r=EndOfBed(a,north);var s=EndOfBed(d,north);
                    bool planter=(!north&&X> -8.63f&&X<.48f||north&&X>10.05f&&X<13.68f);
                    float lip=entry?.003f:planter?.129f:.064f;
                    Vector3 p=a+outwards*.116f+y*lip;
                    Vector3 q=d+outwards*.116f+y*lip;
                    var u=a+y*lip;var v=d+y*lip;
                    trim.Quad(a-y*.526f,d-y*.526f,v,u,-outwards,b.lava);
                    trim.Quad(u,v,q,p,y,entry?b.coping:b.ash);
                    Vector3 f=p-y*(entry?0:.028f);Vector3 g=q-y*(entry?0:.028f);
                    if(!entry)trim.Quad(p,q,g,f,outwards,b.coping);
                    trim.Quad(f,g,s,r,y,entry?b.ash:b.peat);
                    trim.Quad(r,s,s-y*.54f,r-y*.54f,outwards,b.lava);
                    bool last=i==finish-1&&m==pieces-1||!north&&i==50&&m==4||north&&i==52&&m==4;
                    bool first=i==start&&m==0||!north&&i==53&&m==0||north&&i==56&&m==0;
                    // Small stop ends close entry cheeks and the sluice at
                    // the ends. Leave no exposed paper-thin edge in snow.
                    float Mid(int index,int step)
                    {
                        float t=index+(step+.5f)/pieces;
                        return VillageStreet.At(line,t).x;
                    }
                    if(first||(!entry&&Entry(Mid(i,m-1),north)))
                    {
                        trim.Quad(u,p,p-y*.595f,u-y*.595f,-x,b.baseRock);
                        trim.Quad(f,r,r-y*.54f,f-y*.54f,-x,b.baseRock);
                    }
                    if(last||(!entry&&Entry(Mid(i,m+1),north)))
                    {
                        trim.Quad(v,q,q-y*.595f,v-y*.595f,x,b.baseRock);
                        trim.Quad(g,s,s-y*.54f,g-y*.54f,x,b.baseRock);
                    }
                    if(entry||north&&X>0&&X<3.06f||Abs(r.z-f.z)<.171f)continue;
                    float scale=Min(Abs(s.z-g.z),Abs(r.z-f.z));
                    int seed=i*13+m*89;
                    bool tree=(!north&&(Abs(X+16.43f)<.566f||Abs(X+6.49f)<.491f||
                        Abs(X-13.77f)<.491f||Abs(X-22.05f)<.54f))||(north&&Abs(X+15.57f)<.58f);
                    bool empty=(north&&(X< -17.96f||X> -6.98f&&X< -3.76f||X>16.62f))||
                        (!north&&X> -8.62f&&X< -7.295f);
                    if(tree||empty)continue;
                    if(m!=1&&scale>.232f)
                    {
                        var front=Vector3.Lerp(f,g,.494f+.186f*Sin(seed));
                        var rear=Vector3.Lerp(r,s,.501f);
                        var point=Vector3.Lerp(front,rear,.27f+.113f*Cos(seed));
                        float size=Min(scale*.42f,.194f+.167f*Pow(Sin(seed*.541f),2));
                        if(north&&X> -15&&X<0)size*=.676f;
                        b.Grass(point-y*.017f,size,seed);
                        if(i%3==0 && m==3)b.Clover(point-y*.023f,size,seed);
                        if(scale>.741f&&seed%3==0)
                        {
                            var stone=Vector3.Lerp(front,rear,.606f);
                            trim.Stud(stone-y*.155f,stone+y*.067f,.186f,.136f,b.lava,7);
                        }
                    }
                }
            }
        }

        // Paths between the houses break up otherwise continuous blue snow.
        // Crossfall and height at every joint come from the same ground as
        // the nearby plantings. Short transverse slabs give a readable scale.
        void GardenPath(Vector3 p, Vector3 q,float width,GroundPatch surface)
        {
            int count=CeilToInt((q-p).magnitude/.547f);
            Vector3 forward=VillageStreet.Flat(q-p).normalized;
            Vector3 across=Vector3.Cross(y,forward);
            float Surface(Vector3 a)
            {
                float h=surface.Height(a.x,a.z,-50);
                if(h< -40)throw new Exception("Garden path outside ground "+a);
                return h+.055f;
            }
            for(int i=0;i<count;i++)
            {
                Vector3 a=Vector3.Lerp(p,q,i/(float)count)+forward*.004f;
                Vector3 d=Vector3.Lerp(p,q,(i+1f)/count)-forward*.004f;
                a.y=Surface(a);d.y=Surface(d);
                trim.Beam(a-y*.083f,d-y*.083f,y,width,.166f,i%4==1?b.ash:b.coping,.008f);
            }
        }

        public void Fit()
        {
            ShapeEdges();Potter();
            Garden(way.south,36,64,false);
            Garden(way.north,39,61,true);
            var hill=new GroundPatch(StreetMesh("Inland_Hallasan").transform);
            GardenPath(V(-16.419f,0,33.45f),V(-16.51f,0,40.01f),1.031f,hill);
            GardenPath(V(-5.999f,0,33.862f),V(-5.681f,0,41.451f),.916f,hill);
            GardenPath(V(17.585f,0,36.99f),V(17.79f,0,43.14f),1.098f,hill);
            GardenPath(V(6.93f,0,37.303f),V(7.809f,0,42.614f),.776f,hill);
            var owner=GameObject.Find("Quay masonry and shutters").transform.parent;
            IslandDrive.Model("Studio and town doorsteps",owner,trim.Bake("Coastal pottery and sunken beds"),M("Breeze through the cuttings"));
            Physics.SyncTransforms();
            Debug.Log("POTTERY_STREET garden triangles "+trim.ix.Count/3);
        }
    }
    public static void FitTownFronts()
    {
        if(GameObject.Find("Studio and town doorsteps"))return;
        new WalkFronts().Fit();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
}
