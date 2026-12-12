using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    sealed partial class Croft
    {
        Headlands.TopPatch north;
        readonly List<Bounds> villageRoofs=new List<Bounds>();
        readonly Vector3 east=Vector3.right;
        Vector3 Grade(Vector3 p){
            float y=north.Height(p.x,p.z,-20);
            if(y<.1f||y>28)throw new InvalidOperationException("Plot misses the slope "+p);
            return V(p.x,y,p.z);
        }
        void Knolls(){
            var old=T("FoothillSettlements").GetComponent<MeshRenderer>();
            if(!old.enabled||old.sharedMaterials.Length!=7)throw new Exception("Hillside inventory");
            old.enabled=false;Record(old);
            north=new Headlands.TopPatch(T("Inland_Hallasan"));
            var sites=new[]{V(-41,0,73),V(8,0,86),V(54,0,81),V(-68,0,91)};
            int walls=0;
            foreach(string side in new[]{"W ridge","E ridge"}){
                // Keep the earlier homes in these batches. Retire the crude distant
                // pads and their old boundary wall, leaving the roadside hedges.
                walls+=Retire("Village sills "+side,(b,k)=>b.center.z>64&&k>=12);
                Retire("Courtyard leaves "+side,(b,k)=>sites.Any(s=>Abs(b.center.x-s.x-4.42f)<1.73f&&Abs(b.center.z-s.z+5.61f)<2.79f));
            }
            int canopy=Retire("InlandGardenTrees",(b,k)=>sites.Any(s=>Abs(b.center.x-s.x-4.42f)<9.1f&&b.center.z-s.z> -4.26f&&b.center.z-s.z<12.45f));
            Debug.Log("RIDGE ORCHARDS "+walls+" foundation blocks and "+canopy+" tree planes");
            if(walls!=120)throw new InvalidOperationException("Hillside structures");
            for(int j=0;j<sites.Length;j++){
                Begin();
                var site=sites[j];
                for(int i=0;i<4;i++){
                    int row=i/2,col=i%2;
                    var p=site+V(8.92f*col+R(-.47f,.37f),0,8.92f*row+R(-.44f,.56f));
                    Cottage(Grade(p),j*4+i,col==0?1:-1,site.z+8.92f*row-3.73f);
                }
                // Contour paths meet at a central uphill stair. Stone walls step
                // down independently instead of forming one exposed concrete pier.
                foreach(int row in new[]{0,1}){
                    float z=site.z+8.92f*row-3.73f;
                    StairLine(V(site.x-2.96f,0,z),V(site.x+12.04f,0,z),1.126f);
                    BlockWall(V(site.x-3.53f,0,z-.692f),V(site.x+3.44f,0,z-.692f),.51f);
                    BlockWall(V(site.x+5.28f,0,z-.692f),V(site.x+12.0f,0,z-.692f),.45f);
                }
                StairLine(site+V(4.38f,0,-6.63f),site+V(4.38f,0,9.53f),1.24f);
                BlockWall(site+V(-3.46f,0,-3.97f),site+V(-3.46f,0,2.41f),.71f);
                BlockWall(site+V(12.16f,0,4.89f),site+V(12.16f,0,11.22f),.663f);
                Save("High pastures "+(j+1),false);
            }
            Debug.Log("UPLAND HOMES "+villageRoofs.Count+" distinct eaves and four contour lanes");
        }
        void StairLine(Vector3 a,Vector3 b,float w){
            float d=Vector3.Distance(a,b);var axis=(b-a)/d;int count=CeilToInt(d/.52f);
            var edge=Vector3.Cross(axis,up)*(w*.5f);var colour=Dye(0x827C71,11);
            Vector3 top=Vector3.zero;
            for(int i=0;i<count;i++){
                var x=Vector3.Lerp(a,b,i/(float)count);var y=Vector3.Lerp(a,b,(i+1)/(float)count);
                uplands.Mark((x+y)*.5f,.39f,.39f,.578f,.442f,1);
                float h=Max(Grade(x).y,Grade(y).y)+.048f;
                Vector3 p=x+up*h,q=y+up*h;
                Panel(p-edge,p+edge,q+edge,q-edge,up,colour);
                if(i>0&&Abs(h-top.y)>.004f)Panel(top+edge,top-edge,p-edge,p+edge,(h>top.y?-axis:axis),Dye(0x56534C,12));
                foreach(int side in new[]{1,-1}){
                    var e=side*edge;
                    Panel(p+e,q+e,q+e-up*.67f,p+e-up*.67f,e,Dye(0x504E47,12));
                }
                top=q;
            }
        }
        void BlockWall(Vector3 a,Vector3 b,float h){
            int count=CeilToInt((b-a).magnitude/.86f);
            Vector3 dir=(b-a).normalized;
            for(int i=0;i<count;i++){
                Vector3 p=Vector3.Lerp(a,b,i/(float)count),q=Vector3.Lerp(a,b,(i+1)/(float)count);
                var y=Grade((p+q)*.5f).y+R(-.061f,.058f)+h;
                uplands.Mark((p+q)*.5f,.156f,.156f,.82f,.637f,1);
                float baseLevel=Min(Grade(p).y,Grade(q).y)-.29f;
                float mid=(y+baseLevel)*.5f;
                Rail(p+up*mid-dir*.012f,q+up*mid+dir*.012f,up,.361f,y-baseLevel,Dye(0x57544B,12,R(.76f,1.08f)));
                Rail(p+up*(y+.026f),q+up*(y+.026f),up,.377f,.085f,Dye(0x81796a,0));
            }
        }
        void Cottage(Vector3 p,int id,int side,float entryZ){
            var t=Quaternion.Euler(0,R(-9.8f,10.4f),0);
            Vector3 x=t*east,f=t*Vector3.back;
            float w=R(2.10f,2.497f),d=R(1.537f,1.835f),eave=R(2.271f,2.716f);
            int style=(id*7+id/3)%5;
            Vector3 P(float u,float y,float v)=>p+x*u+f*v+up*y;
            float low=100,high=-100;
            Bounds roof=new Bounds(p,Vector3.zero);
            for(int i=-1;i<2;i++)for(int j=-1;j<2;j++){
                float h=Grade(P(i*w,0,j*d)).y;
                low=Min(low,h);high=Max(high,h);
                roof.Encapsulate(P(i*(w+.398f),0,j*(d+.43f)));
            }
            foreach(var other in villageRoofs){
                Vector3 delta=other.center-roof.center;
                if(Abs(delta.x)<other.extents.x+roof.extents.x+.51f&&Abs(delta.z)<other.extents.z+roof.extents.z+.51f)
                    throw new Exception("Crowded terraces "+id);
            }
            villageRoofs.Add(roof);
            uplands.Mark(p,w+.098f,d+.128f,1.439f,.619f,1);
            uplands.Mark(p+f*d,w-.13f,.485f,1.16f,.562f,1);
            // Retain against the slope to the rear. On the lower side the long
            // foundation is broken up by two smaller terraces and a set of stairs.
            p.y=Max(p.y+.316f,high-.608f);
            var roofColour=Dye(new[]{0x6d4337,0x475854,0x41424a,0x456776,0x75503f}[style],8);
            var plaster=Dye(new[]{0xB9AE97,0xC0A377,0x9D968C,0xC8BDA8,0xC6B491,0xAD8C74,0xA69B8C}[id%7],11);
            var ink=Dye(0x383430,2);var chestnut=Dye(0x62452E,2);
            var gravel=Dye(0x555552,12);
            var trim=Dye(0x918672,11);
            void Slab(float u,float y,float v,float width,float h,float deep,Color32 c){
                Rail(P(u-width*.5f,y,v),P(u+width*.5f,y,v),up,deep,h,c);
            }
            float baseDepth=p.y-low+.69f;
            Slab(0,-baseDepth*.5f,0,w*2+.27f,baseDepth,d*2+.36f,gravel);
            Slab(0,0,0,w*2+.373f,.127f,d*2+.46f,trim);
            Slab(0,eave*.5f+.05f,0,2*w,eave,2*d,plaster);
            Slab(0,eave-.161f,0,w*2+.051f,.196f,2*d+.054f,Dye(0x615343,2));
            float door=side*(w-.857f),sill=1.23f;
            var lit=Dye(id%3==0?0x333E44:id%2==1?0xAA8968:0x96755C,9);
            Slab(door,.989f,d+.036f,1.037f,1.922f,.077f,chestnut);
            Slab(door,1.34f,d+.089f,.654f,.663f,.055f,lit);
            void Window(float u,float v,float width){
                float front=Sign(v);
                Slab(u,sill,v+.028f*front,width+.138f,1.18f,.135f,ink);
                Slab(u,sill,v+.11f*front,width,1.023f,.045f,lit);
                Slab(u,sill,v+.143f*front,.072f,1.029f,.048f,ink);
                Slab(u,sill-.557f,v+.101f*front,width+.29f,.112f,.248f,trim);
            }
            Window(-side*.694f,d,1.754f);
            Window(-side*.39f,-d,1.218f);
            foreach(int n in new[]{1,-1}){
                float u=n*w;
                Slab(u+n*.061f,sill,.16f,.125f,.98f,1.24f,ink);
                Slab(u+n*.134f,sill,.16f,.046f,.793f,1.098f,lit);
                Slab(u+n*.165f,sill,.16f,.035f,.848f,.063f,ink);
            }

            float pitch=R(.712f,1.108f);
            float W=w+.369f,D=d+.34f;
            if(style==1){
                Slab(0,eave+.095f,0,W*2,.207f,D*2,roofColour);
                foreach(int n in new[]{1,-1}){
                    Slab(0,eave+.25f,n*(D-.127f),W*2-.38f,.327f,.163f,trim);
                    Slab(n*(W-.191f),eave+.25f,0,.154f,.344f,D*2-.122f,trim);
                }
                var slate=Dye(0x303E47,1);
                for(int i=-1;i<=1;i++)Rail(P(i*1.084f,eave+.242f,.56f),P(i*1.084f,eave+.737f,-.832f),up,.985f,.093f,slate);
            }else{
                float ridge=style==0||style==3?W-.17f:W-1.22f;
                Slab(0,eave,0,2*W,.19f,2*D,ink);
                foreach(int n in new[]{1,-1}){
                    Vector3 edge=P(n*ridge,eave+pitch,0);
                    Panel(P(-W,eave+.097f,n*D),P(W,eave+.097f,n*D),P(ridge,eave+pitch,0),P(-ridge,eave+pitch,0),up+n*f,roofColour);
                    Tri(P(n*W,eave+.097f,D),P(n*W,eave+.097f,-D),edge,roofColour,up+n*x);
                    foreach(int v in new[]{1,-1})Pole(P(n*W,eave+.106f,D*v),edge,.059f,ink,4);
                }
                Pole(P(-ridge-.12f,eave+pitch+.016f,0),P(ridge+.12f,eave+pitch+.016f,0),.082f,ink,5);
            }
            if(id%4!=2){
                Slab(-side*1.34f,eave+.42f,-.48f,.421f,1.52f,.512f,plaster);
                Slab(-side*1.34f,eave+1.19f,-.48f,.56f,.14f,.616f,ink);
            }
            Rail(P(door-.84f,2.09f,d+.361f),P(door+.84f,2.09f,d+.361f),up,.799f,.093f,roofColour);
            foreach(int n in new[]{1,-1})Pole(P(door+n*.727f,.023f,d+.617f),P(door+n*.727f,2.07f,d+.617f),.047f,ink,5);
            // A stone landing, a low strip of soil under the windows and steps
            // connected to the actual height of the lane below each front door.
            float ramp=(P(door,0,d).z-entryZ)/Max(.9f,-f.z);
            float pad=Min(.819f,Max(.26f,.38f*ramp));
            float foot=Grade(P(door,0,d+ramp)).y+.093f;
            float depth=Max(.37f,p.y-foot+.404f);
            Slab(door,.034f-depth*.5f,d+pad*.5f,1.64f,depth,pad,gravel);
            Slab(door,.037f,d+pad*.5f,1.69f,.07f,pad+.03f,trim);
            float drop=p.y-foot;
            int steps=Clamp(CeilToInt(drop/.196f),2,11);
            float step=(ramp-pad)/steps;
            for(int i=0;i<steps;i++){
                float level=-drop*(i+1)/steps;
                float height=depth+level;
                Slab(door,level-height*.5f,d+pad+(i+.5f)*step,1.25f,height,step+.015f,i%2==1?Dye(0x726A5C,12):Dye(0x8B8479,12));
            }
            float bench=Min(.548f,drop*.52f);
            float beam=Max(.153f,depth-bench);
            Slab(-side*.833f,-bench-beam*.5f,d+.368f,2.441f,beam,.632f,gravel);
            Slab(-side*.833f,-bench+.01f,d+.38f,2.35f,.068f,.578f,Dye(0x7A703F,6));
            for(int j=-1;j<=1;j++){
                float u=-side*.833f+j*.648f;
                // Small, lower-value leaf fans break up the ledge at a distance.
                for(int g=0;g<6;g++){
                    var a=P(u,-bench+.039f,d+.384f);
                    var axis=Azimuth(g*2.4f+id);
                    var toe=a+axis*R(.191f,.36f)+up*R(.13f,.32f);
                    var leaf=Vector3.Cross(axis,up)*.146f;
                    Tri(a,toe+leaf,toe-leaf,Dye(g%2==0?0x637340:0x7b854C,4),up);
                }
            }
        }
    }
 }
}
