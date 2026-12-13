using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    sealed partial class LaneBays
    {
        void Recess(Mesh src,Component part,bool solid)
        {
            var copy=O.Instantiate(src);var p=copy.vertices;
            if(p.Length<7392||Abs(p[7301].x+6.454f)>.01f)throw new Exception("Check shop walk layout");
            Vector3[] edge={p[7296],p[7312],p[7328],p[7344]};
            // On both meshes feather the front of the kerb to 13 mm.
            // Keep the footway at full width and the back level unbroken.
            for(int i=0;i<p.Length;i++){
                for(int j=0;j<edge.Length;j++){
                    if((p[i]-edge[j]).sqrMagnitude<.000001f){
                        p[i].y-=.057f;break;
                    }
                }
            }
            copy.vertices=p;copy.RecalculateBounds();
            if(solid){
                ((MeshCollider)part).sharedMesh=RefitMesh(copy,"Shop driveway crossing solid");
                Record(part);
            }else BindRefit((MeshFilter)part,RefitMesh(copy,"Shop driveway crossing"));
        }
        void MovePole()
        {
            var lamp=V(-10.18f,0,-24.928f);
            lamp.y=soil.Height(lamp.x,lamp.z,-50);
            Vector3 shift=lamp-V(-9.80f,-2.972f,-23.60f);
            foreach(string piece in new[]{"Arm","Base","Pole","Glow","Hood"})
                Move("AlleyStreetLamp_"+piece+"_03",shift);
            t.Stud(lamp-y*.207f,lamp+y*.043f,.147f,.138f,g.lava,12);
            t.Stud(lamp+y*.029f,lamp+y*.057f,.142f,.133f,g.ash,12);
            var pole=V(-6.915f,0,-21.692f);
            pole.y=soil.Height(pole.x,pole.z,-50);
            Vector3 slide=pole-V(-8.50f,-2.974f,-23.60f);
            int total=0;
            foreach(string kind in new[]{"ChromeMirror","MultimeterYellow","ObsidianBlack","OrangeAccent"})
            {
                var item=StreetMesh("Vista_Kit_"+kind);var origin=item.sharedMesh;
                var clone=O.Instantiate(origin);var t0=item.transform;
                var positions=clone.vertices;
                bool[] on=new bool[positions.Length];
                for(int n=0;n<positions.Length;n++){
                    Vector3 p=t0.TransformPoint(positions[n]);
                    if(p.x< -8.905f||p.x> -8.027f||p.z< -23.93f||p.z> -23.13f||p.y< -3.32f||p.y>.185f)continue;
                    on[n]=true;total++;
                    positions[n]=t0.InverseTransformPoint(p+slide);
                }
                var ix=origin.triangles;
                for(int n=0;n<ix.Length;n+=3)
                    if(on[ix[n]]!=on[ix[n+1]]||on[ix[n]]!=on[ix[n+2]])throw new Exception("Check mirror "+kind);
                clone.vertices=positions;clone.RecalculateBounds();
                BindRefit(item,RefitMesh(clone,"Shop mirror "+kind));
            }
            if(total!=548)throw new Exception("Expected four mirror parts, measured vertices "+total);
            t.Stud(pole-y*.17f,pole+y*.134f,.12f,.11f,g.lava,10);
            t.Stud(pole+y*.12f,pole+y*.161f,.119f,.107f,g.coping,10);
        }
        Vector3[] road,ramp;
        Vector3 Apron(float u,float t0)
        {
            // Parked car end follows the actual end of the graded parking slab.
            // The flared entrance spans three complete paving stones.
            int k=Min(2,(int)(u*3));
            var a=Vector3.Lerp(ramp[0],ramp[541],u);
            var d=Vector3.Lerp(road[7349-k*16],road[7349-(k+1)*16],u*3-k);
            float len=(d-a).magnitude;
            Vector3 side=Vector3.Lerp(new Vector3(.99f,0,-.14f),new Vector3(.917f,0,-.31f),u);
            var b=a+side*(len*.273f);
            var c=d+V(-.76f,0,.69f)*(len*.237f);
            float s=1-t0;
            var point=s*s*s*a+3*s*s*t0*b+3*s*t0*t0*c+t0*t0*t0*d;
            float height=Lerp(a.y,d.y,t0);
            float ground=soil.Height(point.x,point.z,-50);
            if(ground< -8)throw new Exception("Market ground");
            float soften=Min(1f,Min(s,t0)*9);
            point.y=Lerp(height,Max(ground+.035f,height-.034f*Sin(PI*t0)),soften);
            return point;
        }
        void Widen()
        {
            road=InStreet("Seolchon lanes");
            ramp=InStreet("Third parking space");
            if(Abs(ramp[541].z+19.027f)>.01f || Abs(road[7317].x+7.407f)>.01f)throw new Exception("Check market slab");
            var f=StreetMesh("Seolchon lanes");
            var col=f.GetComponent<MeshCollider>();
            Recess(f.sharedMesh,f,false);
            Recess(col.sharedMesh,col,true);
            f=StreetMesh("CoastalShopWalks");
            if(f.sharedMesh.vertexCount!=1683)throw new Exception("Check path batch");
            BindRefit(f,RefitMesh(WithoutParts(f.sharedMesh,(m,a,b,c)=>a>=561&&a<1122),"Paths round the store"));
            const int steps=20,columns=9;
            var line=new Vector3[steps+1,columns+1];
            for(int j=0;j<=steps;j++)
            for(int k=0;k<=columns;k++)
                line[j,k]=Apron(k/(float)columns,j/(float)steps);
            float min=10;
            for(int j=0;j<steps;j++){
                for(int k=0;k<columns;k++)
                    Pave(line[j,k],line[j+1,k],line[j+1,k+1],line[j,k+1],5);
                var a=line[j,0];var b=line[j+1,0];
                var c=line[j,columns];var d=line[j+1,columns];
                var sweep=(b-a+d-c).normalized;
                var normal=Vector3.Cross(sweep,y).normalized;
                min=Min(min,Vector3.Dot(normal,c-a));
                Wall(a,b,-normal,.644f);Wall(c,d,normal,.644f);
                if(j>=2&&j<steps-1)Kerb(c+normal*.034f,d+normal*.034f,.084f);
                if(j>9&&j<steps-1)Kerb(a-normal*.035f,b-normal*.035f,.067f);
                if(j%3==0&&j>1&&j<17){
                    var stem=.5f*(c+d)+normal*.276f;
                    stem.y=soil.Height(stem.x,stem.z,-50)-.017f;
                    g.Grass(stem,.173f+.031f*Cos(j),j*13);
                }
            }
            if(min<2.218f)throw new Exception("Check clear driveway width "+min);
            for(int i=0;i<columns;i++)Drain(line[16,i],line[16,i+1],.109f);
            Move("Harbour blue hatchback",V(0,-.003f,0));
            Debug.Log("SHOP_APRON "+min+" m graded opening, paving "+paving.ix.Count/3);
        }

        void ClearMargin(string name,string key)
        {
            var f=StreetMesh(name);var s=f.sharedMesh;
            var v=InStreet(name);
            var strip=Enumerable.Range(0,17).Select(j=>Apron(.5f,j/16f)).ToArray();
            var edge=Enumerable.Range(0,17).Select(j=>(Apron(1,j/16f)-Apron(0,j/16f)).magnitude*.5f).ToArray();
            var crop=new bool[v.Length];
            for(int i=0;i<v.Length;i++){
                var p=v[i];
                if(p.x< -13.7f||p.x> -5.98f||p.z> -18.2f||p.z< -25.49f)continue;
                for(int j=0;j<strip.Length;j++)
                    if((p-strip[j]).sqrMagnitude<Pow(edge[j]+.18f,2)){crop[i]=true;break;}
            }
            int[] ids=s.triangles;
            bool again=true;
            while(again){
                again=false;
                for(int i=0;i<ids.Length;i+=3){
                    int a=ids[i],b=ids[i+1],c=ids[i+2];
                    if(crop[a]==crop[b] && crop[a]==crop[c])continue;
                    crop[a]=crop[b]=crop[c]=true;again=true;
                }
            }
            int n=crop.Count(m=>m);
            if(n>s.vertexCount/4 || n==0)throw new Exception(name+" review grass crop "+n);
            BindRefit(f,RefitMesh(WithoutParts(s,(j,a,b,c)=>crop[a]),key));
            Debug.Log("SHOP_APRON clipped "+n+" vertices in "+name);
        }
        void ShadeStand()
        {
            // The original tabletop was knee high after the verge was graded.
            // Carry it on a bolted cast pedestal, clear of the tyre sweep.
            var centre=StreetMesh("JejuConvStore_ParasolPole").GetComponent<Renderer>().bounds.center;
            centre.y=soil.Height(centre.x,centre.z,-50)+.092f;
            var top=StreetMesh("JejuConvStore_TableTop").GetComponent<Renderer>().bounds;
            Move("JejuConvStore_TableTop",y*(centre.y+.74f-top.max.y));
            Vector3 At(float h)=>centre+y*h;
            t.Stud(At(-.235f),At(-.014f),.363f,.349f,g.lava,12);
            t.Stud(At(-.018f),At(0),.353f,.342f,g.coping,12);
            t.Stud(At(-.003f),At(.037f),.239f,.225f,cast,16);
            t.Stud(At(.036f),At(.113f),.15f,.079f,cast,16);
            t.Stud(At(.1f),At(.657f),.073f,.061f,rubber,16);
            t.Stud(At(.608f),At(.643f),.068f,.071f,steel,16);
            t.Stud(At(.64f),At(.684f),.082f,.217f,cast,16);
            t.Stud(At(.737f),At(.753f),.055f,.049f,steel,16);
            for(int i=0;i<4;i++){
                float a=i*PI*.5f+.32f;
                var off=(x*Cos(a)+z*Sin(a))*.186f;
                t.Stud(At(.033f)+off,At(.05f)+off,.016f,.014f,steel,6);
            }
        }
        public void OpenMarket()
        {
            Widen();
            MovePole();
            ShadeStand();
            ClearMargin("Jeju_Reed_Cards","Reeds round the driveway");
            ClearMargin("Sandwort and shore asters","Asters round the driveway");
            var root=GameObject.Find("Quay masonry and shutters").transform.parent;
            IslandDrive.Model("Gutter at the shop",root,t.Bake("Shop yard drain"),M("Breeze through the cuttings"));
            var pad=IslandDrive.Model("Shop apron",root,paving.Bake("Market drive"),
                StreetMesh("Seolchon lanes").GetComponent<MeshRenderer>().sharedMaterial);
            pad.gameObject.AddComponent<MeshCollider>().sharedMesh=pad.GetComponent<MeshFilter>().sharedMesh;
            Physics.SyncTransforms();
        }
    }
    public static void FitShopDrive()
    {
        if(GameObject.Find("Gutter at the shop"))return;
        new LaneBays().OpenMarket();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
}
