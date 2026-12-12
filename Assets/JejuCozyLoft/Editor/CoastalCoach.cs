using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using UdonSharpEditor;
using JejuCozyLoft;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;

// Route vehicle. Keep the surveyed contact points and the Udon transform. A
// single renderer at each LOD includes the seats' reflection layer and hardware.
public static class CoastalCoach
{
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    const string assets="Assets/JejuCozyLoft/";
    const string F=assets+"GuestFixtures/";
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    const int Blue=0,White=1,Tyre=2,Glass=3,Silver=4,Daylight=5,Red=6,Orange=7,LED=8,
        Frame=9,Seal=10,Coal=11,Mid=12,Nickel=13,Letter=14,Plate=15,Stop=16,Steel=17,Port=18,
        Graphite=19,Grey=20,BlueLip=21,SteelDark=22,Ink=23,Reg=24,DarkLamp=25,Hand=26;
    static readonly int[] colors={0x1285c0,0xe3e6e0,0x202023,0x131f2a,0xa9b1b6,0xf8f3df,0xbc241f,
        0xed7722,0x58e8b2,0x13191b,0x282a2b,0x101114,0x6c7376,0xa3a9aa,0xf0ede1,0xe4af26,0x931f19,
        0x656d75,0x103652,0x343a3c,0xc4cac6,0x0963a0,0x45484b,0x131516,0xf3fbfb,0x4a1720,0xc88c45};
    sealed class Shell {
        readonly List<Vector3> pos=new List<Vector3>(),norm=new List<Vector3>();
        readonly List<Color32> dye=new List<Color32>();
        readonly List<Vector2> anim=new List<Vector2>();
        readonly List<int> triangles=new List<int>();
        readonly bool far;
        Vector2 move;
        const float H=.476f,W=1.18f;
        const float Front=2.86f,Rear=-2.49f;
        const float floor=.245f;
        public Shell(bool low){far=low;}
        static Color32 Tint(int mat,float value){
            int rgb=colors[mat];
            return new Color32((byte)Min(255,((rgb>>16)&255)*value),(byte)Min(255,((rgb>>8)&255)*value),
                (byte)Min(255,(rgb&255)*value),(byte)mat);
        }
        int Vertex(Vector3 a,Vector3 n,Color32 c){pos.Add(a);norm.Add(n);dye.Add(c);anim.Add(move);return pos.Count-1;}
        void Tri(int i,int j,int k){triangles.Add(i);triangles.Add(j);triangles.Add(k);}
        void Q(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 facing,int mat,float value=1,float smooth=0f){
            Vector3 g=Vector3.Cross(b-a,d-a);
            if(g.sqrMagnitude<1e-14f)g=Vector3.Cross(c-b,d-b);
            if(g.sqrMagnitude<1e-15f)return;
            bool forward=Vector3.Dot(g,facing)>=0;
            var n=Vector3.Lerp((forward?g:-g).normalized,facing.normalized,smooth).normalized;
            var ink=Tint(mat,value);
            int i=Vertex(a,n,ink);Vertex(b,n,ink);Vertex(c,n,ink);
            if(forward)Tri(i,i+1,i+2);else Tri(i,i+2,i+1);
            if((d-a).sqrMagnitude>1e-12f&&(d-c).sqrMagnitude>1e-12f){
                Vertex(d,n,ink);if(forward)Tri(i,i+2,i+3);else Tri(i,i+3,i+2);
            }
        }
        void Box(Vector3 c,Vector3 dims,int mat,float val=1){
            var x=X*dims.x;var y=Y*dims.y;var z=Z*dims.z;
            var b=c-dims*.5f;
            void Plane(Vector3 a,Vector3 u,Vector3 v,Vector3 d,float k=1)=>Q(a,a+u,a+u+v,a+v,d,mat,val*k);
            Plane(b,x,y,-Z);Plane(b+z,x,y,Z);Plane(b,x,z,-Y,.68f);Plane(b+y,x,z,Y,1.02f);
            Plane(b,y,z,-X);Plane(b+x,y,z,X);
        }
        void Pipe(Vector3 a,Vector3 b,float radius,int mat,int segments=6) {
            var axis=(b-a).normalized;
            var u=Vector3.Cross(axis,Abs(axis.y)<.74f?Y:X).normalized;
            var v=Vector3.Cross(axis,u).normalized;
            Vector3 R(int j)=>radius*(Cos(2*PI*j/segments)*u+Sin(2*PI*j/segments)*v);
            for(int j=0;j<segments;j++){
                Vector3 l=R(j),r=R(j+1);
                Q(a+l,a+r,b+r,b+l,l+r,mat);
            }
        }
        // Face coordinate basis, optionally projected on the curved windscreen.
        void Patch(Vector3 o,Vector3 u,Vector3 v,Vector3 n,float w,float h,float r,int mat,
                   int steps=3,float value=1){
            if(far)steps=1;
            if(r<.0001f || steps==0){
                var x=u*(w*.5f);var y=v*(h*.5f);
                Q(o-x-y,o+x-y,o+x+y,o-x+y,n,mat,value);return;
            }
            r=Min(Min(w,h)*.5f,r);
            Vector3 A(int i){
                int c=(i/(steps+1))%4;
                float a=(c+i%(steps+1)/(float)steps)*.5f*PI;
                return o+u*((c==0||c==3 ? 1:-1)*(w*.5f-r)+Cos(a)*r)+
                    v*((c<2?1:-1)*(h*.5f-r)+Sin(a)*r);
            }
            for(int i=0;i<4*(steps+1);i++)Q(o,A(i),A(i+1),o,n,mat,value);
        }
        void Horizontal(int side,float y,float z,float w,float h,float radius,float lift,int mat,int step=3){
            Patch(V(side*(W+lift),y,z),Z,Y,X*side,w,h,radius,mat,step);
        }
        static float Face(float x,float y,int dir=1){
            // Crown the nose, taper the windscreen, and roll the rear valance.
            return dir*(4.595f-.057f*x*x-.083f*Max(0,y-1.62f)*(dir>0?1:.45f)
                 -.116f*Max(0,.54f-y)-.155f*Max(0,y-2.67f));
        }
        static Vector3 P(float x,float y,int dir,float depth=0)=>V(x,y,Face(x,y,dir)+dir*depth);
        void Bow(float x,float y,int dir,float width,float height,float r,float depth,int mat,int cols=10,int rows=6){
            if(far){cols=Min(cols,4);rows=Min(rows,3);}
            var forward=dir*Z;
            Vector3 Ring(int i,int j){
                float b=Lerp(-1f,1f,(float)j/rows);
                float d=(1-Abs(b))*height*.5f;
                float inset=d>=r?0:r-Sqrt(Max(0,r*r-(r-d)*(r-d)));
                float xx=x+Lerp(-1,1,(float)i/cols)*(width*.5f-inset);
                return P(xx,y+b*height*.5f,dir,depth);
            }
            for(int j=0;j<rows;j++)for(int i=0;i<cols;i++){
                var a=Ring(i,j);var n=forward+X*(a.x*.105f)+Y*(a.y>1.62f?.071f:0f);
                Q(a,Ring(i+1,j),Ring(i+1,j+1),Ring(i,j+1),n,mat,1,.57f);
            }
        }
        void Band(Vector3 o,Vector3 axis,Vector3 up,float width,float height,int mat){
            var along=axis.normalized*width*.5f;var raise=up.normalized*height*.5f;
            var normal=Vector3.Cross(axis,up);
            Q(o-along-raise,o+along-raise,o+along+raise,o-along+raise,normal,mat);
        }
        void Route(Vector3 o,Vector3 right,Vector3 up,float height,int mat){
            // Two ledgers, rounded bends and a single stem. No place names or operator branding.
            float stroke=height*.103f;
            int count=far?2:5;
            void Bar(float a,float b,float c,float d){
                Vector3 p=o+(right*a+up*b)*height,q=o+(right*c+up*d)*height;
                var n=Vector3.Cross(up,right);
                var off=Vector3.Cross(n,(q-p).normalized)*stroke*.5f;
                var over=(q-p).normalized*(stroke*.095f);
                Q(p-off-over,p+off-over,q+off+over,q-off+over,n,mat);
            }
            void Turn(float x,float y,float rx,float ry,float min,float max){
                for(int i=0;i<count;i++){
                    float a=Deg2Rad*Lerp(min,max,(float)i/count),b=Deg2Rad*Lerp(min,max,(i+1f)/count);
                    Bar(x+rx*Cos(a),y+ry*Sin(a),x+rx*Cos(b),y+ry*Sin(b));
                }
            }
            Turn(-.579f,.242f,.207f,.214f,178,-25);
            Bar(-.391f,.152f,-.785f,-.453f);Bar(-.824f,-.45f,-.329f,-.45f);
            Turn(.052f,.246f,.190f,.210f,0,180);
            Turn(.052f,-.246f,.190f,.210f,180,360);
            foreach(float x in new[]{-.138f,.242f})Bar(x,.25f,x,-.25f);
            Bar(.441f,.326f,.651f,.452f);Bar(.634f,.48f,.634f,-.495f);
        }
        void Sidewall(int side){
            var n=X*side;
            Vector3 L(float z,float y,float extra=0)=>V((W+extra)*side,y,z);
            void Rect(float a,float b,float low,float high,int mat,float depth=0){
                Q(L(a,low,depth),L(b,low,depth),L(b,high,depth),L(a,high,depth),n,mat);
            }
            const float paintLine=.012f;
            foreach(int i in new[]{-1,1}){
                var wheel=i<0?Rear:Front;
                int coat=i<0?White:Blue;
                float r=.515f;
                int cut=far?10:22;
                for(int j=0;j<cut;j++){
                    float t=PI*j/cut,u=PI*(j+1)/cut;
                    Vector3 A(float angle,float radius,float deep=0)=>L(wheel-radius*Cos(angle),H+radius*Sin(angle),deep);
                    Vector3 a=A(t,r),b=A(u,r);
                    Q(a,b,L(b.z,1.080f),L(a.z,1.080f),n,coat);
                    Q(a,b,A(u,r,-.28f),A(t,r,-.28f),L(wheel,H)-a,Coal);
                    Q(A(t,r,-.003f),A(u,r,-.003f),A(u,r+.027f,.014f),A(t,r+.027f,.014f),n+(L(wheel,H)-a),coat,.87f);
                    Q(A(t,r+.027f,.014f),A(u,r+.027f,.014f),A(u,r+.043f,.001f),A(t,r+.043f,.001f),n+(a-L(wheel,H)),coat);
                }
                for(int end=-1;end<=1;end+=2){
                    var a=L(wheel+end*r,floor);
                    Q(a,a+Y*(H-floor),a+Y*(H-floor)-.238f*n,a-.238f*n,-Z*end,Coal);
                    Rect(wheel+end*r,wheel+end*(r+.028f),floor,H,coat,.008f);
                }
                Q(L(wheel-r-.014f,.122f),L(wheel-r-.014f,H),L(wheel-r-.014f,H,-.254f),L(wheel-r-.014f,.122f,-.254f),-Z,Tyre);
            }
            Rect(-4.302f,Rear-.515f,floor,1.08f,White);
            Rect(Rear+.515f,paintLine,floor,1.08f,White);
            Rect(paintLine,Front-.515f,floor,1.08f,Blue);
            Rect(Front+.515f,4.302f,floor,1.08f,Blue);
            Rect(-4.302f,paintLine,1.08f,2.69f,White);
            Rect(paintLine,4.302f,1.08f,2.69f,Blue);
            Rect(-4.30f,4.30f,1.079f,1.087f,Grey,.0027f);
            Rect(-4.30f,4.30f,1.082f,1.089f,Seal,.0034f);
            foreach(float z in new[]{-3.799f,-1.766f,-.012f,2.212f,3.415f}){
                Rect(z-.0031f,z+.0031f,.252f,1.08f,SteelDark,.0036f);
                Rect(z+.0031f,z+.0062f,.254f,1.076f,Grey,.0034f);
            }
            Horizontal(side,1.680f,-.06f,8.594f,.09f,.025f,.005f,Coal);
            float top=2.654f,bottom=1.451f;
            Horizontal(side,2.047f,0,8.625f,1.230f,.139f,.008f,Frame);
            float[] edge={-4.255f,-3.162f,-2.032f,-.883f,.242f,1.389f,2.466f,3.441f,4.239f};
            for(int i=0;i<edge.Length-1;i++){
                if(i==7&&side==1)continue;
                float z=(edge[i]+edge[i+1])*.5f,w=edge[i+1]-edge[i];
                Horizontal(side,2.047f,z,w-.042f,top-bottom-.048f,.042f,.014f,Glass,2);
                if(!far){
                    Rect(edge[i],edge[i+1],1.798f,1.839f,Seal,.019f);
                    Rect(edge[i],edge[i+1],1.801f,1.808f,Mid,.021f);
                    Rect(z-.014f,z+.014f,1.488f,1.802f,Seal,.020f);
                    Rect(edge[i]+.047f,edge[i+1]-.032f,1.489f,1.499f,SteelDark,.018f);
                    Box(L(z-.066f,1.672f,.0185f),V(.011f,.03f,.056f),Graphite);
                }
            }
            Route(L(1.265f,.684f,.012f),side*Z,Y,.601f,Letter);
            if(!far){
                Horizontal(side,.404f,-.372f,.162f,.078f,.02f,.008f,Seal);
                Horizontal(side,.411f,-.372f,.127f,.041f,.014f,.010f,Steel);
                for(int i=0;i<9;i++)
                    Horizontal(side,1.151f+i*.029f,-3.919f,.459f,.016f,.006f,.01f,Ink,1);
                for(int i=0;i<3;i++){
                    float z=i==0?-1.22f:i==1?-.417f:2.122f;
                    Horizontal(side,.899f,z,.061f,.034f,.006f,.007f,Nickel);
                    Horizontal(side,.898f,z,.029f,.007f,0,.009f,Seal);
                }
            }
            // Split entrance, stainless thresholds and an amber handrail behind the tint.
            if(side>0){
                Horizontal(side,1.48f,3.857f,.844f,2.372f,.061f,.025f,Frame);
                for(int j=-1;j<=1;j+=2){
                    float z=3.856f+j*.202f;
                    Horizontal(side,1.368f,z,.365f,2.025f,.052f,.031f,Glass);
                    Rect(z-.182f,z+.182f,2.393f,2.417f,Seal,.033f);
                    Rect(z-.163f,z+.162f,.351f,.391f,BlueLip,.035f);
                    Rect(z+j*.113f,z+j*.128f,.663f,1.671f,Hand,.036f);
                }
                Box(L(3.857f,.277f,.014f),V(.042f,.046f,.853f),Silver);
                Rect(3.84f,3.872f,.335f,2.458f,SteelDark,.037f);
                Horizontal(side,1.355f,3.79f,.186f,.176f,.039f,.04f,BlueLip);
                if(!far){
                    Horizontal(side,1.365f,3.793f,.135f,.126f,.03f,.041f,Blue);
                    for(int i=0;i<3;i++)Rect(3.746f+i*.029f,3.767f+i*.029f,1.329f,1.381f,Letter,.044f);
                }
            }
            for(int i=0;i<4;i++){
                float z=i==0?-3.498f:i==1?-1.748f:i==2?.449f:2.075f;
                Horizontal(side,.944f,z,.121f,.076f,.025f,.013f,Seal,2);
                Horizontal(side,.948f,z,.095f,.052f,.021f,.017f,Orange,2);
            }
        }

        void Body() {
            // Separate side skins leave actual recesses for all four tyres.
            Box(V(0,.446f,0),V(1.806f,.377f,8.58f),Coal);
            Box(V(0,1.736f,0),V(2.134f,1.248f,8.75f),Coal);
            for(int side=-1;side<=1;side+=2)Sidewall(side);
            foreach(int dir in new[]{1,-1}){
                int lower=dir>0?Blue:White;
                float[] level={floor,.37f,.54f,.90f,1.14f,1.62f,2.19f,2.69f};
                for(int i=0;i<level.Length-1;i++){
                    float a=level[i],b=level[i+1];
                    int paint=a>=2.69f?White:lower;
                    for(int j=0;j<(far?6:16);j++){
                        int count=far?6:16;
                        float l=2.006f*(j/(float)count-.5f),r=2.006f*((j+1)/(float)count-.5f);
                        var n=Z*dir+X*(.064f*(l+r));
                        Q(P(l,a,dir),P(r,a,dir),P(r,b,dir),P(l,b,dir),n,paint,1,.56f);
                    }
                    foreach(var side in new[]{-1,1}){
                        int steps=far?3:6;
                        Vector3 Edge(float y,float turn){
                            float angle=turn*.5f*PI, x=1.003f+.177f*Sin(angle);
                            float deep=Lerp(4.302f,Abs(Face(1.003f,y,dir)),Cos(angle));
                            return V(side*x,y,dir*deep);
                        }
                        for(int j=0;j<steps;j++){
                            float l=j/(float)steps,r=(j+1f)/steps;
                            var n=V(side*Sin((l+r)*PI*.25f),0,dir*Cos((l+r)*PI*.25f));
                            Q(Edge(a,l),Edge(a,r),Edge(b,r),Edge(b,l),n,paint,1,.65f);
                        }
                    }
                }
                Q(V(-1.18f,.245f,4.302f*dir),V(1.18f,.245f,4.302f*dir),P(1.0f,.245f,dir),P(-1.0f,.245f,dir),-Y,Seal);
            }
            // Rounded white roof, shallow crown, visible aluminium edge and two ventilation hatches.
            int around=far?3:7;
            Vector3 Roof(int j,float d){
                float a=j*PI*.5f/around;
                float x=W-.206f+.206f*Cos(a),y=2.686f+.213f*Sin(a);
                float z=Lerp(4.302f,4.164f,Sin(a));
                return V(x,y,d*z);
            }
            foreach(int side in new[]{1,-1}){
                Vector3 R(int j,int d)=>Vector3.Scale(Roof(j,d),V(side,1,1));
                for(int j=0;j<around;j++){
                    float a=(j+.5f)*PI*.5f/around;
                    Q(R(j,-1),R(j,1),R(j+1,1),R(j+1,-1),X*side*Cos(a)+Y*Sin(a),White);
                }
                Box(V(side*1.1835f,2.677f,0),V(.029f,.033f,8.597f),White);
                Box(V(side*1.186f,2.658f,0),V(.024f,.014f,8.468f),Steel);
            }
            for(int dir=-1;dir<=1;dir+=2){
                int count=far?8:16;
                Vector3 Crown(float x,int j){
                    float a=j*PI*.5f/around;
                    return V(x*(1.003f-.029f*Sin(a)),2.686f+.213f*Sin(a),dir*Lerp(4.164f,Abs(Face(x*1.003f,2.686f,dir)),Cos(a)));
                }
                for(int i=0;i<count;i++){
                    float l=2*i/(float)count-1,r=2*(i+1f)/count-1;
                    for(int j=0;j<around;j++){
                        float a=(j+.5f)*PI*.5f/around;
                        Q(Crown(l,j),Crown(r,j),Crown(r,j+1),Crown(l,j+1),Z*dir*Cos(a)+Y*Sin(a),White);
                    }
                }
                foreach(int side in new[]{1,-1}){
                    Vector3 Curve(int j,int k){
                        float a=j*PI*.5f/around,b=k*PI*.5f/around;
                        float x=Lerp(Abs(Crown(1,j).x),Abs(Roof(j,dir).x),Sin(b));
                        float deep=Lerp(Abs(Roof(j,dir).z),Abs(Crown(1,j).z),Cos(b));
                        return V(side*x,2.686f+.213f*Sin(a),dir*deep);
                    }
                    for(int j=0;j<around;j++)for(int k=0;k<around;k++){
                        var q=Curve(j,k);
                        Q(q,Curve(j,k+1),Curve(j+1,k+1),Curve(j+1,k),V(side,.35f,dir),White);
                    }
                }
            }
            Box(V(0,2.879f,0),V(1.951f,.039f,8.332f),White);
            Box(V(0,2.923f,.955f),V(1.483f,.059f,2.842f),Mid);
            // Sweep the HVAC pod rather than representing it by a roof box.
            int spans=far?6:12;
            Vector3 Vent(int index,int ring){
                float a=PI*index/spans;
                float z=new[]{-.544f,-.47f,-.352f,2.198f,2.323f,2.387f}[ring];
                float fade=ring==0||ring==5?.32f:ring==1||ring==4?.83f:1;
                return V(.775f*Sign(Cos(a))*Pow(Abs(Cos(a)),.45f),2.938f+.184f*Pow(Max(0,Sin(a)),.72f)*fade,z);
            }
            for(int j=0;j<spans;j++){
                for(int k=0;k<5;k++)Q(Vent(j,k),Vent(j+1,k),Vent(j+1,k+1),Vent(j,k+1),
                    V(Cos(PI*(j+.5f)/spans),1,k==0?-1:k==4?1:0),White);
                foreach(int end in new[]{0,5}){
                    var l=Vent(j,end);var r=Vent(j+1,end);
                    Q(l,r,V(r.x,2.908f,r.z),V(l.x,2.908f,l.z),end==0?-Z:Z,White);
                }
            }
            if(!far) {
                for(int i=-3;i<=3;i++)Box(V(i*.151f,2.959f,2.388f),V(.112f,.018f,.011f),Graphite);
                foreach(int side in new[]{1,-1}){
                    for(int j=0;j<11;j++)Box(V(.739f*side,3.001f,-.221f+j*.108f),V(.054f,.054f,.026f),SteelDark);
                    for(int j=0;j<8;j++)Box(V(.739f*side,3.001f,1.17f+j*.108f),V(.054f,.054f,.026f),SteelDark);
                }
                foreach(float z in new[]{.264f,1.528f}){
                    Patch(V(0,3.125f,z),X,Z,Y,.96f,.772f,.251f,SteelDark);
                    for(int j=-7;j<=7;j++)Box(V(0,3.131f,z+j*.049f),V(.86f-.013f*Abs(j),.012f,.012f),Nickel);
                }
            }
            foreach(float z in new[]{-3.271f,-1.161f,3.414f}){
                Box(V(0,2.922f,z),V(.804f,.049f,.627f),Steel);
                Box(V(0,2.962f,z),V(.855f,.06f,.661f),White);
                Box(V(0,2.999f,z),V(.79f,.018f,.597f),Grey);
            }
        }
        void Tyres(int side,float hub){
            move=new Vector2(hub,0);
            int count=far?16:36;
            Vector3 A(float radius,float offset,float angle){
                return V(side*offset,H+radius*Sin(angle),hub+radius*Cos(angle));
            }
            void Band(float a,float b,float x,float y,int mat,float val=1){
                for(int j=0;j<count;j++){
                    float l=2*PI*j/count,r=2*PI*(j+1)/count;
                    var mid=A(1,0,(l+r)*.5f)-V(0,H,hub);
                    var n=X*side*(a-b)+mid*(y-x);
                    Q(A(a,x,l),A(a,x,r),A(b,y,r),A(b,y,l),n,mat,val);
                }
            }
            // Original contact patch is 16mm above the origin. Preserve its Y.
            Band(.460f,.460f,.971f,1.161f,Tyre,.91f);
            Band(.460f,.431f,1.161f,1.194f,Tyre);
            Band(.431f,.299f,1.194f,1.203f,Tyre,1.13f);
            Band(.299f,.271f,1.203f,1.19f,Tyre,.86f);
            Band(.272f,.251f,1.19f,1.222f,Silver);
            Band(.251f,.231f,1.222f,1.216f,Nickel);
            Band(.231f,.189f,1.216f,1.182f,Steel);
            Band(.189f,0,1.182f,1.182f,Silver,.84f);
            Band(.111f,.091f,1.181f,1.215f,Steel);
            Band(.091f,0,1.215f,1.215f,Silver);
            if(!far){
                Band(.403f,.398f,1.1977f,1.198f,Graphite);
                Band(.342f,.336f,1.201f,1.201f,Graphite);
                foreach(float x in new[]{1.002f,1.088f,1.135f})
                    Band(.4605f,.4605f,x,x+.008f,Coal);
                int n=hub>0?10:12;
                for(int i=0;i<n;i++){
                    float a=2*PI*i/n;var radial=V(0,Sin(a),Cos(a));
                    var tangent=V(0,-Cos(a),Sin(a));
                    var o=A(.193f,1.1857f,a);
                    Patch(o,radial+side*.439f*X,tangent,side*X,.071f,.053f,.025f,Coal,3);
                    Patch(A(.139f,1.188f,a),radial,tangent,side*X,.036f,.036f,.018f,SteelDark,1);
                    Patch(A(.139f,1.194f,a),radial,tangent,side*X,.022f,.022f,.01f,Silver,1);
                }
            }
            move=Vector2.zero;
        }

        void FaceAndTail(int dir){
            bool front=dir>0;var n=Z*dir;
            // Rolled front & rear fascia. Window edges follow the cowl.
            float yGl=front?1.957f:2.078f,wGl=front?2.098f:1.93f,hGl=front?1.605f:1.064f;
            Bow(0,yGl,dir,wGl+.089f,hGl+.082f,.219f,.034f,Frame,16,14);
            Bow(0,yGl,dir,wGl,hGl,.197f,.045f,Glass,16,14);
            // Backlit route numbers are their own die-cut geometry.
            float y=front?2.535f:2.443f;
            float sign=Face(0,y,dir)+.066f*dir;
            Patch(V(0,y,sign),X,Y,n,.862f,.308f,.041f,Coal);
            Route(V(0,y,sign+.007f*dir),-dir*X,Y,.227f,LED);
            if(front){
                Box(V(0,1.77f,4.645f),V(.024f,1.24f,.021f),Frame);
                if(!far){
                    var card=V(.692f,1.307f,4.632f);
                    Patch(card,X,Y,Z,.359f,.192f,.012f,Blue);
                    Route(card+Z*.0025f,-X,Y,.145f,Letter);
                    // Independent wiper arms, swept only when it rains.
                    foreach(int hand in new[]{-1,1}){
                        var pivot=V(.587f*hand,1.117f,4.660f);
                        Patch(pivot,X,Y,Z,.071f,.071f,.029f,SteelDark);
                        move.y=hand;
                        var knuckle=V(.314f*hand,1.518f,4.679f);
                        Pipe(pivot,knuckle,.0145f,Frame);
                        Pipe(pivot-X*hand*.049f,knuckle-X*hand*.035f,.009f,SteelDark);
                        Pipe(knuckle+V(.122f*hand,-.229f,-.009f),knuckle+V(-.223f*hand,.452f,-.009f),.018f,Frame);
                        move=Vector2.zero;
                    }
                }
            }
            Bow(0,.491f,dir,2.037f,.017f,.003f,.021f,front?BlueLip:Mid,11,1);
            Bow(0,.458f,dir,2.03f,.016f,.005f,.011f,front?Blue:White,12,1);
            if(front){
                Bow(0,.801f,1,1.44f,.063f,.03f,.017f,Frame,12,4);
                Bow(0,.828f,1,1.415f,.016f,.007f,.026f,Silver,12,2);
                Bow(0,.785f,1,1.368f,.012f,.005f,.022f,Silver,12,2);
                var badge=V(0,.811f,4.629f);
                Patch(badge,X,Y,Z,.156f,.110f,.046f,Silver);
                Patch(badge+Z*.004f,X,Y,Z,.130f,.089f,.035f,Port);
                for(int i=0;i<2;i++){
                    var a=badge+V(-.046f,-.012f*i,.007f);
                    for(int j=0;j<5;j++){
                        var b=a+V(.018f,.013f*Sin(j*PI*.5f),0);
                        Pipe(a,b,.0034f,Letter,4);a=b;
                    }
                }
            } else {
                Bow(0,1.227f,-1,1.653f,.207f,.028f,.016f,SteelDark);
                for(int j=0;j<5;j++)Bow(0,1.143f+.042f*j,-1,1.617f,.026f,.01f,.022f,White,10,1);
                Bow(0,1.477f,-1,.528f,.044f,.018f,.016f,Red);
                Bow(0,.768f,-1,1.657f,.516f,.042f,.014f,Steel);
                Bow(0,.768f,-1,1.64f,.487f,.039f,.020f,White);
                Bow(0,.944f,-1,.244f,.065f,.022f,.028f,Mid);
                Bow(0,.939f,-1,.196f,.034f,.013f,.032f,Seal);
                if(!far)foreach(int side in new[]{-1,1})for(int j=0;j<5;j++)
                    Bow(.56f*side,.614f+j*.062f,-1,.361f,.029f,.009f,.026f,Frame,3,2);
            }
            var o=P(0,.393f,dir,.038f);
            Patch(o,X,Y,n,.525f,.173f,.016f,Frame,2);
            Patch(o+n*.002f,X,Y,n,.498f,.153f,.011f,Plate,2);
            Route(o+n*.004f,-dir*X,Y,.113f,Ink);
            foreach(int side in new[]{-1,1}){
                Patch(o+X*side*.208f+n*.003f,X,Y,n,.018f,.018f,.009f,SteelDark,2);
                if(front){
                    Vector3 A(float x,float y,float d)=>P(x*side,y,dir,d);
                    void Taper(float x0,float x1,float y0,float y1,float d,int mat){
                        Q(A(x0,y0,d),A(1.085f,y0,d+.005f),A(1.085f,y1,d+.005f),A(x1,y1,d),n,mat);
                    }
                    Taper(.746f,.981f,.501f,.985f,.024f,Frame);
                    Taper(.768f,.994f,.516f,.961f,.035f,Steel);
                    Taper(.785f,.872f,.529f,.725f,.043f,Silver);
                    Taper(.881f,.999f,.736f,.934f,.044f,Nickel);
                    Taper(.79f,.852f,.534f,.582f,.048f,Daylight);
                    var lamp=A(.96f,.656f,.058f);
                    Patch(lamp,X,Y,Z,.160f,.128f,.053f,Frame);
                    Patch(lamp+Z*.003f,X,Y,Z,.135f,.109f,.053f,Reg);
                    Patch(lamp+Z*.004f,X,Y,Z,.094f,.076f,.036f,Daylight);
                    Patch(A(.997f,.818f,.063f),X,Y,Z,.083f,.096f,.028f,Daylight);
                    Patch(A(1.061f,.732f,.064f),X,Y,Z,.029f,.328f,.014f,Orange);
                } else {
                    var lamp=P(.984f*side,.852f,-1,.031f);
                    Patch(lamp,X,Y,n,.195f,.647f,.072f,Seal);
                    Patch(lamp+n*.004f,X,Y,n,.161f,.604f,.066f,DarkLamp);
                    int[] stack={Grey,Red,Red,Orange};
                    for(int l=0;l<stack.Length;l++){
                        var mid=lamp+n*.008f+Y*(l-1.5f)*.142f;
                        Patch(mid,X,Y,n,.142f,.128f,.055f,stack[l]);
                        if(!far)Patch(mid+n*.002f,X,Y,n,.105f,.029f,.014f,stack[l]==Red?Stop:Nickel);
                    }
                    if(!far&&side>0)Pipe(V(.713f,.232f,-4.125f),V(.713f,.185f,-4.58f),.050f,Steel);
                }
                var corner=V(1.06f*side,2.762f,dir*4.454f);
                Patch(corner,X,Y,n,.122f,.036f,.016f,front?Orange:Red);
                if(front){
                    Vector3 joint=V(side*1.315f,2.397f,4.491f);
                    Pipe(V(side*1.117f,2.469f,4.311f),joint,.024f,Graphite);
                    Pipe(joint,joint-Y*.384f,.023f,Seal);
                    Pipe(joint-Y*.279f,joint-Y*.279f+Z*.159f,.019f,Seal);
                    Vector3 centre=V(side*1.342f,2.094f,4.63f);
                    Box(centre,V(.164f,.375f,.085f),Frame);
                    Patch(centre+Z*.045f,X,Y,Z,.18f,.399f,.073f,Graphite);
                    Patch(centre-Z*.046f,X,Y,-Z,.148f,.329f,.054f,Silver);
                    Pipe(V(side*.848f,2.755f,4.235f),V(side*.848f,2.891f,4.229f),.007f,Ink);
                }
            }
        }
        public Mesh Form(string name){
            Body();FaceAndTail(1);FaceAndTail(-1);
            foreach(int side in new[]{1,-1}){Tyres(side,Rear);Tyres(side,Front);}
            string path=F+name+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);bool create=!mesh;
            if(create)mesh=new Mesh(){name=name};
            else mesh.Clear(false);
            mesh.indexFormat=pos.Count>65534?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(pos);mesh.SetNormals(norm);mesh.SetColors(dye);mesh.SetUVs(1,anim);mesh.SetTriangles(triangles,0);
            mesh.RecalculateBounds();
            if(create)AssetDatabase.CreateAsset(mesh,path);
            EditorUtility.SetDirty(mesh);
            Debug.Log("COACH SHELL "+name+" faces="+triangles.Count/3+" verts="+pos.Count+" bottom="+mesh.bounds.min.y);
            if(Abs(mesh.bounds.min.y-.016f)>.0015f||norm.Any(q=>float.IsNaN(q.x)))throw new Exception("Coach running gear");
            return mesh;
        }
    }
    public static void Fit(){
        var wx=O.FindObjectOfType<JejuTimeWeatherController>();
        if(!wx || wx.gameObject.scene.path!=assets+"Scenes/JejuCozyLoft.unity" || !wx.routeBus || wx.routeBus.GetComponent<LODGroup>())throw new Exception("Coach base");
        var bus=wx.routeBus;
        var face=AssetDatabase.LoadAssetAtPath<Shader>(assets+"Shaders/CoachFinish.shader");
        if(!face||ShaderUtil.ShaderHasError(face))throw new Exception("Coach material");
        string path=F+"Two tone coast service.mat";var finish=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!finish){finish=new Material(face);AssetDatabase.CreateAsset(finish,path);}
        finish.shader=face;
        finish.SetVector("_Motion",new Vector4(0,0,0,0));
        var models=new Renderer[2];
        for(int j=0;j<2;j++){
            var go=bus.gameObject;
            if(j==1){
                go=new GameObject("Distant coast service");
                go.transform.SetParent(bus,false);
                go.AddComponent<MeshFilter>();go.AddComponent<MeshRenderer>();
            }
            var mf=go.GetComponent<MeshFilter>();
            mf.sharedMesh=new Shell(j==1).Form(j==0?"Inlet express":"Inlet express horizon");
            var renderer=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterials=new[]{finish};
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows=true;
            EditorUtility.SetDirty(mf);EditorUtility.SetDirty(renderer);
            models[j]=renderer;
        }
        var lod=bus.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(new[]{new LOD(.129f,new[]{models[0]}),new LOD(.001f,new[]{models[1]})});
        lod.RecalculateBounds();
        wx.coachPaint=finish;
        wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Append(finish).Distinct().ToArray();
        wx.villageSurfaces=wx.villageSurfaces.Append(finish).Distinct().ToArray();
        UdonSharpEditorUtility.CopyProxyToUdon(wx);
        EditorUtility.SetDirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(wx));
        EditorUtility.SetDirty(wx);EditorUtility.SetDirty(finish);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
