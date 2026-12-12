using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using UnityEditor;
using System;
using System.Collections.Generic;
using System.Linq;
using O=UnityEngine.Object;
using static UnityEngine.Mathf;
using JejuCozyLoft;
using UdonSharpEditor;

public static class JejuVillageCars
{
    const string Folder="Assets/JejuCozyLoft/GuestFixtures/";
    const string Scene="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity";
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    // Body colours, vehicle dimensions and trim differ on each side of the bay.
    // Vertex alpha identifies the finish. UV2 carries the wheel centres in local space.
    const int Body=0,Ink=1,Rubber=2,Glass=3,Nickel=4,Silver=5,LowBeam=6,Brake=7,Amber=8,Backing=9,Shade=10,Plate=11,Roof=12;
    sealed class Coachwork
    {
        readonly List<Vector3> p=new List<Vector3>();
        readonly List<Vector3> normal=new List<Vector3>();
        readonly List<Color32> paint=new List<Color32>();
        readonly List<int> t=new List<int>();
        readonly List<Vector2> axle=new List<Vector2>();
        readonly bool estate;
        readonly bool lite;
        float spin;
        float Height=>estate?1.477f:1.586f;
        float Rear=>estate?-1.389f:-1.493f;
        float Front=>estate?.449f:.556f;
        const float Hub=.297f,Span=1.198f;
        public Coachwork(bool longRoof,bool low){estate=longRoof;lite=low;}
        Color32 Pigment(int part,float dim){
            int hex=part==Ink?0x222a2b:part==Rubber?0x242428:part==Glass?0x1b343d:
                part==Nickel?0x879293:part==Silver?0xc6c6be:part==LowBeam?0xe8e4d1:part==Brake?0x981d18:
                part==Amber?0xc96912:part==Backing?0x14191c:part==Shade?0x505458:part==Plate?0xdedeca:
                part==Roof?0x273339:0xffffff;
            return new Color32((byte)((hex>>16)*dim),(byte)(((hex>>8)&255)*dim),(byte)((hex&255)*dim),(byte)part);
        }
        void Q(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int code,Vector3 outward,float dim=1,float smooth=0)
        {
            var cross=Vector3.Cross(b-a,d-a);
            if(cross.sqrMagnitude<1e-14f)cross=Vector3.Cross(b-a,c-a);
            if(cross.sqrMagnitude<1e-16f)return;
            bool ok=Vector3.Dot(cross,outward)>0;
            var n=(ok?cross:-cross).normalized;
            if(smooth>0)n=Vector3.Lerp(n,outward.normalized,smooth).normalized;
            int k=p.Count;
            var tint=Pigment(code,dim);
            p.Add(a);p.Add(b);p.Add(c);p.Add(d);
            for(int j=0;j<4;j++){normal.Add(n);paint.Add(tint);axle.Add(new Vector2(spin,0));}
            t.AddRange(ok?new[]{k,k+1,k+2,k,k+2,k+3}:new[]{k,k+2,k+1,k,k+3,k+2});
        }
        void Tube(Vector3 a,Vector3 b,float r,int code,int steps=5)
        {
            Vector3 f=(b-a).normalized;
            Vector3 right=Vector3.Cross(f,Abs(f.y)<.8f?Vector3.up:Vector3.right).normalized*r;
            Vector3 up=Vector3.Cross(f,right);
            Vector3 D(float q)=>right*Cos(q)+up*Sin(q);
            for(int j=0;j<steps;j++){
                Vector3 x=D(2*PI*j/steps),y=D(2*PI*(j+1)/steps);
                Q(a+x,b+x,b+y,a+y,code,x+y);
            }
        }
        void Cube(Vector3 centre,Vector3 half,int code,Quaternion rot){
            Vector3 x=rot*V(half.x,0,0),y=rot*V(0,half.y,0),z=rot*V(0,0,half.z);
            var o=centre-x-y-z;x*=2;y*=2;z*=2;
            Q(o,o+x,o+x+y,o+y,code,-z);
            Q(o+z,o+x+z,o+x+y+z,o+y+z,code,z);
            Q(o,o+x,o+x+z,o+z,code,-y,.7f);
            Q(o+y,o+x+y,o+x+z+y,o+z+y,code,y);
            Q(o,o+y,o+y+z,o+z,code,-x);
            Q(o+x,o+x+y,o+x+y+z,o+x+z,code,x);
        }
        void Box(float x,float y,float z,float w,float h,float d,int code)
            =>Cube(V(x,y,z),V(w,h,d)*.5f,code,Quaternion.identity);

        // A convex surround and a separate inset lens, on the front or rear plane.
        void Lens(float x,float y,float z,float w,float h,float r,int code,int frame,float bevel,int face)
        {
            int steps=lite?2:4;
            Vector3 Rim(int j,float dd,float width,float radius){
                int k=j%(steps*4),corner=k/steps;
                float angle=(corner+(k%steps)/(steps-1f))*.5f*PI;
                int sx=corner==0||corner==3?1:-1,sy=corner<2?1:-1;
                return V(x+sx*(w*.5f-r)+Cos(angle)*radius*width,y+sy*(h*.5f-r)+Sin(angle)*radius*width,z+face*dd);
            }
            for(int j=0;j<4*steps;j++){
                var a=Rim(j,0,1,r);var b=Rim(j+1,0,1,r);
                var c=Rim(j+1,bevel,.992f,r*.87f);var d=Rim(j,bevel,.992f,r*.87f);
                var e=Rim(j+1,bevel+.002f,1,r*.67f);var f=Rim(j,bevel+.002f,1,r*.67f);
                var n=V(0,0,face);
                if(!lite)Q(a,b,c,d,frame,Vector3.Lerp(n,((a+b)*.5f-V(x,y,z)).normalized,.58f));
                Q(d,c,e,f,frame,n);
                var mid=V(x,y,z+face*(bevel+.003f));
                Q(f,e,mid,mid,code,n);
            }
        }
        float Shoulder(float z)=>.792f+.014f*Cos(z*5.18f)-.107f*SmoothStep(0,1,InverseLerp(1.49f,1.78f,Abs(z)));
        float Sill(float z)=>.935f+.077f*InverseLerp(1.381f,-1.49f,z)-.087f*SmoothStep(0,1,InverseLerp(.866f,1.77f,z));
        float Side(float z,float y)=>Shoulder(z)-.034f*Clamp01((y-.74f)/.206f)-.019f*(1-InverseLerp(.26f,.447f,y));
        float Arch(float z)
        {
            float dz=Abs(Abs(z)-Span);
            return dz<.366f?.294f+Sqrt(Max(0,.366f*.366f-dz*dz)):.222f;
        }

        void Skin()
        {
            var stations=new SortedSet<float>{-1.778f,-1.742f,-1.678f,-1.587f,-.676f,-.353f,0,.36f,.689f,1.59f,1.688f,1.744f,1.778f};
            int segments=lite?10:19;
            foreach(int axleSide in new[]{-1,1}){
                stations.Add(axleSide*Span-.373f);stations.Add(axleSide*Span+.373f);
                for(int j=0;j<=segments;j++)stations.Add(axleSide*Span+.3655f*Cos(j*PI/segments));
            }
            var rows=stations.ToArray();
            Vector3 Floor(int sign,float z,int row){
                float min=Arch(z),max=Sill(z);
                float y=row==0?min:row==1?min+.059f:row==2?Lerp(min+.059f,max,.368f):row==3?max-.108f:row==4?max-.063f:max;
                float x=Side(z,y)+(row==0?-.016f:row==1?.003f:row==2?-.006f:row==3?.004f:row==4?.005f:.0f);
                return V(sign*x,y,z);
            }
            for(int j=0;j<rows.Length-1;j++){
                float a=rows[j],b=rows[j+1];
                foreach(int sign in new[]{-1,1}){
                    var side=V(sign,0,0);
                    bool wheel=Arch(a)>.25f||Arch(b)>.25f;
                    for(int k=0;k<5;k++){
                        var m=Floor(sign,a,k);var n=Floor(sign,b,k);
                        var u=Floor(sign,b,k+1);var v=Floor(sign,a,k+1);
                        Vector3 orientation=side+Vector3.forward*Clamp(-(Shoulder(b)-Shoulder(a))/(b-a),-1.52f,1.52f);
                        Q(m,n,u,v,k==0?Rubber:Body,orientation,k==0?.94f:k==1?.915f:k==3?.965f:1,k==0?0:.48f);
                    }
                    var f=Floor(sign,a,0);var g=Floor(sign,b,0);
                    Q(f,g,g-side*.163f,f-side*.163f,Backing,Vector3.down);
                    if(wheel)Q(f-side*.142f,g-side*.142f,V(sign*.623f,.18f,b),V(sign*.623f,.18f,a),Backing,side);
                    var belt=Floor(sign,a,5);var next=Floor(sign,b,5);
                    var pa=V(sign*.568f,belt.y+.037f,a);var pb=V(sign*.568f,next.y+.037f,b);
                    Q(belt,next,pb,pa,Body,Vector3.up);
                    Q(pa,pb,V(0,pb.y+.024f,b),V(0,pa.y+.024f,a),Body,Vector3.up);
                }
            }
            Box(0,.232f,0,1.278f,.104f,3.48f,Backing);
            foreach(int s in new[]{-1,1}){
                float z=s*1.778f;var n=V(0,0,s);
                for(int row=0;row<5;row++)
                    Q(Floor(-1,z,row),Floor(1,z,row),Floor(1,z,row+1),Floor(-1,z,row+1),row==0?Rubber:Body,n);
                float y=Sill(z);
                Q(V(-.66f,y-.003f,z),V(.66f,y-.003f,z),V(.568f,y+.037f,z),V(-.568f,y+.037f,z),Body,n);
                Q(V(-.568f,y+.037f,z),V(.568f,y+.037f,z),V(.0f,y+.061f,z),V(.0f,y+.061f,z),Body,n);
                Box(s*.785f,.312f,0,.039f,.072f,1.618f,Ink);
                if(!lite)Box(s*.803f,.342f,0,.024f,.014f,1.56f,Nickel);
                foreach(int axleSide in new[]{-1,1}){
                    // Rolled edges follow the tyre, leaving a real opening rather than an inset disc.
                    Vector3 Ring(float q,float r,float off){
                        float depth=Span*axleSide+r*Cos(q);
                        return V((Shoulder(depth)+off)*s,Hub+r*Sin(q),depth);
                    }
                    for(int j=0;j<segments;j++){
                        float a=j*PI/segments,b=(j+1)*PI/segments;
                        Q(Ring(a,.331f,.003f),Ring(a,.378f,.011f),Ring(b,.378f,.011f),Ring(b,.331f,.003f),Rubber,V(s,0,0));
                        Q(Ring(a,.33f,.003f),Ring(b,.33f,.003f),Ring(b,.33f,-.091f),Ring(a,.33f,-.091f),Ink,V(0,-Sin(a),-Cos(a)));
                        Q(Ring(a,.377f,.011f),Ring(b,.377f,.011f),Ring(b,.399f,.002f),Ring(a,.399f,.002f),estate?Body:Shade,V(s,0,0));
                    }
                }
            }
        }
        Vector3 GlassLine(int sign,float u,float h,float push=0){
            float rear=Lerp(-1.587f,Rear,h),front=Lerp(.954f,Front,h);
            float z=Lerp(rear,front,u);
            float x=Lerp(.736f,.627f,h)+.021f*Sin(h*PI)+.013f*Sin(u*PI);
            float along=Lerp(Sill(z)+.018f,Height-.044f-.041f*Pow(Abs(2*u-1),3),h);
            return V(sign*(x+push),along,z);
        }
        void Greenhouse(){
            int bands=lite?3:6;
            float[] cuts=estate?new[]{0,.024f,.18f,.216f,.498f,.563f,.943f,.967f,1}:new[]{0,.045f,.119f,.169f,.493f,.575f,.933f,.975f,1};
            foreach(int side in new[]{-1,1}){
                var sideN=V(side,.132f,0);
                for(int j=0;j<cuts.Length-1;j++){
                    float a=cuts[j],b=cuts[j+1];
                    Vector3 Point(float u,float h)=>GlassLine(side,u,h);
                    var down=Vector3.down*.105f;
                    Q(Point(a,0)+down,Point(a,0),Point(b,0),Point(b,0)+down,Body,sideN);
                    Q(Point(a,.049f),Point(b,.049f),Point(b,0),Point(a,0),estate?Nickel:Ink,sideN);
                    Q(Point(a,.948f),Point(a,1),Point(b,1),Point(b,.948f),Backing,sideN);
                    int tab=j==0||j==7?Body:j==2||j==4||j==6?Ink:Glass;
                    for(int k=0;k<bands;k++){
                        float p=Lerp(.049f,.948f,k/(float)bands),q=Lerp(.049f,.948f,(k+1f)/bands);
                        Q(Point(a,p),Point(a,q),Point(b,q),Point(b,p),tab,sideN,1,.32f);
                    }
                    var edge0=Point(a,1);var edge1=Point(b,1);
                    var corner0=edge0+V(-side*.057f,.041f,0);var corner1=edge1+V(-side*.057f,.041f,0);
                    Q(edge0,edge1,corner1,corner0,estate?Roof:Body,V(side,.85f,0));
                    Q(corner0,corner1,V(0,corner1.y+.032f,corner1.z),V(0,corner0.y+.032f,corner0.z),estate?Roof:Body,Vector3.up);
                }
                foreach(float z in new[]{.696f,-.267f,-1.166f}){
                    float lower=Max(.366f,Arch(z)+.063f),upper=Sill(z)+.013f;
                    for(int j=0;j<4;j++){
                        float a=Lerp(lower,upper,j*.25f),b=Lerp(lower,upper,(j+1)*.25f);
                        float aa=z+(.89f-a)*.157f,bb=z+(.89f-b)*.157f;
                        Q(V(side*(Side(aa,a)+.009f),a,aa),V(side*(Side(aa,a)+.009f),a,aa+.008f),
                            V(side*(Side(bb,b)+.009f),b,bb+.008f),V(side*(Side(bb,b)+.009f),b,bb),Ink,sideN);
                    }
                }
                foreach(float z in new[]{-.993f,-.126f}){
                    float h=Sill(z)-.122f,x=Side(z,h);
                    Box(side*(x+.003f),h,z,.028f,.046f,.19f,Ink);
                    Box(side*(x+.0175f),h+.01f,z,.024f,.029f,.16f,estate?Nickel:Body);
                }
                if(!estate){
                    Box(side*.485f,Height+.043f,-.454f,.042f,.046f,1.689f,Nickel);
                    foreach(int j in new[]{-1,1})Box(side*.485f,Height+.005f,-.454f+.749f*j,.057f,.097f,.156f,Ink);
                }
                var mirror=V(side*.865f,1.068f,.643f);
                Tube(V(side*.714f,.994f,.681f),mirror,.033f,Ink);
                Cube(mirror,V(.102f,.058f,.056f),estate?Roof:Body,Quaternion.Euler(0,-side*12,0));
                Cube(mirror+V(.009f*side,0,-.057f),V(.091f,.049f,.009f),Nickel,Quaternion.Euler(0,-side*12,0));
                if(!lite)Box(side*.892f,1.067f,.698f,.117f,.019f,.022f,Silver);
            }
            foreach(int sign in new[]{-1,1}){
                float u=sign==1?1:0;
                Vector3 Pane(float x,float h){
                    var q=GlassLine(1,u,h);
                    return V(q.x*x,q.y+.022f*(1-x*x),q.z+sign*.065f*(1-x*x));
                }
                int cells=lite?6:12;
                for(int i=0;i<cells;i++){
                    float StripX(int k){if(k==0)return -1;if(k==cells)return 1;return Mathf.Lerp(-.913f,.913f,(k-1f)/(cells-2));}
                    float x=StripX(i),y=StripX(i+1);
                    float[] h=Enumerable.Range(0,bands+1).Select(k=>Lerp(.049f,.948f,k/(float)bands)).Prepend(0f).Append(1f).ToArray();
                    for(int j=0;j<h.Length-1;j++){
                        var n=V(0,sign>0?.56f:.21f,sign);
                        int kind=i==0||i==cells-1?Body:j==0?Ink:j==h.Length-2?(estate?Roof:Body):Glass;
                        Q(Pane(x,h[j]),Pane(y,h[j]),Pane(y,h[j+1]),Pane(x,h[j+1]),kind,n);
                    }
                    Vector3 at=Pane(x,0),to=Pane(y,0);
                    Q(at+Vector3.down*.104f,to+Vector3.down*.104f,to,at,Body,V(0,0,sign));
                    Vector3 a=Pane(x,1),b=Pane(y,1);
                    var lip=V(0,.038f,-sign*.135f);
                    Q(a,b,b+lip,a+lip,estate?Roof:Body,V(0,1,sign));
                }
            }
            if(!lite){
                // Both blades follow the bowed screen instead of clipping at the middle.
                Vector3 Blade(float x,float h,bool front){
                    var q=GlassLine(1,front?1:0,h);float u=x/q.x;
                    return V(x,q.y+.022f*(1-u*u),q.z+(front?1:-1)*(.078f-.065f*u*u));
                }
                for(int k=0;k<5;k++){
                    float a=k*.2f,b=a+.2f;
                    Tube(Blade(-.522f+.633f*a,.125f+.025f*a,true),Blade(-.522f+.633f*b,.125f+.025f*b,true),.008f,Ink,4);
                    Tube(Blade(.164f+.396f*a,.114f+.025f*a,true),Blade(.164f+.396f*b,.114f+.025f*b,true),.008f,Ink,4);
                    Tube(Blade(-.29f+.52f*a,.175f+.054f*a,false),Blade(-.29f+.52f*b,.175f+.054f*b,false),.011f,Ink,4);
                }
            }
            Box(0,Height-.097f,Front-.24f,1.14f,.084f,.51f,Ink);
            Box(0,Height-.097f,Rear+.243f,1.14f,.084f,.51f,Ink);
            Box(0,Height-.068f,Rear-.033f,1.259f,.048f,.135f,estate?Roof:Body);
            Box(0,Height-.081f,Rear-.107f,.53f,.03f,.019f,Brake);
        }

        void FrontEnd()
        {
            // Edge trim around the headlamp pockets, fog lamps and the intake.
            Lens(0,.569f,1.774f,estate?1.13f:.958f,estate?.25f:.353f,.086f,Backing,Nickel,.027f,1);
            for(int i=0;i<(estate?3:4);i++)Box(0,.493f+i*.057f,1.808f,estate?1:.847f,.015f,.012f,Shade);
            if(!lite)for(int j=-5;j<=5;j++)Box(j*.069f,.58f,1.809f,.012f,estate?.169f:.223f,.012f,Ink);
            Box(0,.299f,1.782f,1.228f,.10f,.041f,Ink);
            Box(0,.279f,1.812f,1.151f,.039f,.039f,Nickel);
            foreach(int s in new[]{-1,1}){
                if(estate){
                    Lens(s*.474f,.762f,1.762f,.399f,.118f,.045f,Nickel,Ink,.033f,1);
                    Box(s*.456f,.793f,1.806f,.346f,.018f,.022f,LowBeam);
                    Box(s*.556f,.748f,1.809f,.137f,.037f,.018f,LowBeam);
                    Lens(s*.542f,.391f,1.778f,.238f,.096f,.042f,Shade,Ink,.038f,1);
                }else{
                    Lens(s*.563f,.565f,1.765f,.243f,.243f,.118f,Nickel,Ink,.049f,1);
                    Lens(s*.563f,.565f,1.821f,.173f,.173f,.079f,Glass,LowBeam,.011f,1);
                    Lens(s*.563f,.562f,1.837f,.099f,.099f,.045f,LowBeam,Nickel,.013f,1);
                    Lens(s*.532f,.807f,1.761f,.269f,.079f,.037f,LowBeam,Ink,.041f,1);
                }
                if(!lite){
                    Box(s*.652f,.795f,1.794f,.038f,.032f,.025f,Amber);

                }
                Lens(s*.546f,.819f,-1.777f,.289f,.185f,.056f,Brake,Ink,.026f,-1);
                Box(s*.55f,.78f,-1.812f,.193f,.027f,.019f,Nickel);
                Box(s*.533f,.863f,-1.816f,.218f,.027f,.012f,Brake);
                Box(s*.618f,.338f,-1.801f,.162f,.044f,.043f,Brake);
                Box(s*.752f,.849f,-1.622f,.061f,.123f,.152f,Brake);
            }
            Box(0,.344f,-1.79f,1.33f,.149f,.053f,Ink);
            Box(0,.317f,-1.823f,1.168f,.051f,.067f,Nickel);
            Lens(0,.667f,-1.777f,.699f,.225f,.047f,Shade,Body,.02f,-1);
            Box(0,.871f,-1.78f,.866f,.032f,.045f,estate?Ink:Silver);
            for(int face=-1;face<=1;face+=2){
                float h=face<0?.643f:.424f;
                Box(0,h,face*1.818f,.492f,.131f,.033f,Ink);
                Box(0,h,face*1.838f,.467f,.11f,.012f,Plate);
                Box(face*.212f,h,face*1.848f,.041f,.109f,.009f,Glass);
                if(lite)continue;
                // A pair of numerals and a single syllable. There is no region badge.
                void Stroke(float x,float y,float u,float v){
                    Vector2 vec=new Vector2(u-x,v-y);
                    Cube(V(-(x+u)*.5f*face,h+(y+v)*.5f,face*1.848f),V(vec.magnitude*.52f,.0039f,.002f),Ink,Quaternion.Euler(0,0,Atan2(v-y,-(u-x)*face)*Rad2Deg));
                }
                Stroke(-.069f,.030f,-.069f,-.022f);
                Stroke(-.069f,-.022f,-.038f,-.022f);
                Stroke(-.027f,.036f,-.027f,-.034f);
                Stroke(-.027f,.004f,-.013f,.004f);
                int[] digits=estate?new[]{6,2,3,8,0,6}:new[]{4,8,1,0,7,5};
                int[] bits={63,6,91,79,102,109,125,7,127,111};
                for(int i=0;i<6;i++){
                    float x=i<2?-.163f+.049f*i:.023f+.0535f*(i-2);
                    int b=bits[digits[i]];
                    void Mark(int code,float x1,float y1,float x2,float y2){
                        if((b&code)!=0)Stroke(x+x1*.016f,y1*.034f,x+x2*.016f,y2*.034f);
                    }
                    Mark(1,-1,1,1,1);Mark(2,1,1,1,0);Mark(4,1,0,1,-1);
                    Mark(8,-1,-1,1,-1);Mark(16,-1,-1,-1,0);Mark(32,-1,1,-1,0);Mark(64,-1,0,1,0);
                }
            }
        }
        void Tyre(int side,int end){
            spin=Span*end;
            int n=lite?14:24;
            Vector3 Disc(float r,float x,float a)=>V(x*side,Hub+r*Cos(a),spin+r*Sin(a));
            var profile=new[]{new Vector2(.626f,.034f),new Vector2(.624f,.236f),new Vector2(.64f,.281f),new Vector2(.658f,.295f),
                new Vector2(.781f,.295f),new Vector2(.801f,.285f),new Vector2(.821f,.254f),new Vector2(.824f,.202f),
                new Vector2(.816f,.186f),new Vector2(.831f,.166f),new Vector2(.815f,.156f),new Vector2(.797f,.157f),
                new Vector2(.799f,.011f)};
            for(int j=0;j<n;j++){
                float a=2*PI*j/n,b=2*PI*(j+1)/n;
                for(int i=0;i+1<profile.Length;i++){
                    float x=profile[i].x,r=profile[i].y,u=profile[i+1].x,v=profile[i+1].y;
                    int kind=i==8||i==9?Nickel:i==10?Shade:i==11?Backing:Rubber;
                    Q(Disc(r,x,a),Disc(r,x,b),Disc(v,u,b),Disc(v,u,a),kind,V(-side*(v-r),(u-x)*Cos(a),(u-x)*Sin(a)));
                }
                Q(Disc(.066f,.835f,a),Disc(.066f,.835f,b),Disc(.001f,.836f,b),Disc(.001f,.836f,a),Silver,V(side,0,0));
                if(!lite&&j%2==1)Q(Disc(.296f,.697f,a),Disc(.296f,.781f,a+.027f),Disc(.296f,.781f,a+.07f),Disc(.296f,.697f,a+.063f),Backing,V(0,Cos(a),Sin(a)));
            }
            int spokes=estate?9:6;
            for(int j=0;j<spokes;j++){
                float a=2*PI*j/spokes;
                Q(Disc(.049f,.833f,a-.32f),Disc(.046f,.833f,a+.34f),Disc(.177f,.823f,a+.16f),Disc(.17f,.828f,a-.106f),Silver,V(side,0,0));
                if(!lite)Q(Disc(.096f,.833f,a-.36f),Disc(.073f,.834f,a-.03f),Disc(.171f,.829f,a-.065f),Disc(.171f,.826f,a-.179f),Nickel,V(side,0,0));
            }
            spin=0;
        }
        public Mesh Form(string id)
        {
            Skin();Greenhouse();FrontEnd();
            foreach(int side in new[]{-1,1})foreach(int axleSide in new[]{-1,1})Tyre(side,axleSide);
            var mesh=new Mesh{name=id};
            mesh.SetVertices(p);mesh.SetColors(paint);mesh.SetNormals(normal);mesh.SetUVs(1,axle);
            mesh.SetTriangles(t,0);mesh.RecalculateBounds();
            Debug.Log("COACHWORK "+id+" triangles="+t.Count/3);
            return IslandDrive.Save(mesh,Folder+id+".asset");
        }
    }


    static void Dirty(Component c){
        EditorUtility.SetDirty(c);
        if(PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);
    }
    static void SetMesh(MeshRenderer r,Mesh m,Material mat){
        var f=r.GetComponent<MeshFilter>();
        f.sharedMesh=m;r.sharedMaterials=new[]{mat};
        Dirty(f);Dirty(r);
    }
    static void DressRoad(JejuTimeWeatherController wx)
    {
        var lane=GameObject.Find("Gamsu coastal road").GetComponent<MeshRenderer>();
        var wall=GameObject.Find("Hamdeok wave parapet").GetComponent<MeshRenderer>();
        if(lane.sharedMaterial!=wx.coastalRoad||wall.sharedMaterial!=wx.coastalRoad)
            throw new Exception("Mismatched lane assemblies");
        Mesh Ribbons(MeshRenderer r,string key,bool cap){
            var m=O.Instantiate(r.GetComponent<MeshFilter>().sharedMesh);
            var points=m.vertices;
            if(points.Length%10!=0)throw new Exception("Check road section");
            var uv=new Vector2[points.Length];float dist=0;
            for(int i=0;i<points.Length;i+=10){
                int axis=cap?0:3;
                if(i>0)dist+=Vector3.Distance(points[i+axis],points[i-10+axis]);
                for(int j=0;j<10;j++){
                    float offset=cap?points[i+j].y-points[i].y:Vector3.Distance(points[i+j],points[i+3]);
                    uv[i+j]=new Vector2(dist,offset);
                }
            }
            m.name=key;m.uv=uv;
            return IslandDrive.Save(m,Folder+key+".asset");
        }
        var road=new Material(Shader.Find("Jeju/Waterside paving")){name="Sea-glass footway"};
        Texture Tile(string tag)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Ground"+tag+"Color.jpg");
        road.SetTexture("_Asphalt",Tile("Road"));road.SetTexture("_Pavers",Tile("Pavement"));
        road.SetTexture("_Concrete",Tile("Shoulder"));
        if(!road.GetTexture("_Asphalt")||!road.GetTexture("_Pavers")||!road.GetTexture("_Concrete"))throw new Exception("Check surface maps");
        var prev=wx.coastalRoad;
        var mat=IslandDrive.Save(road,Folder+road.name+".mat");
        SetMesh(lane,Ribbons(lane,"Gamsu wearing course",false),mat);
        SetMesh(wall,Ribbons(wall,"Wave cap texture coordinates",true),mat);
        wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Where(m=>m&&m!=prev).Append(mat).Distinct().ToArray();
        wx.villageSurfaces=wx.villageSurfaces.Where(m=>m&&m!=prev).Append(mat).Distinct().ToArray();
        wx.coastalRoad=mat;
    }
    // Resolve contact at build time. At runtime the only extra work is interpolation
    // between two four-component suspension samples in the same clock as the car.
    static Vector4[] Suspension(Vector3[] path,MeshCollider lane){
        const int samples=4;
        var result=new Vector4[(path.Length-1)*samples+1];
        float max=0;
        for(int step=0;step<result.Length;step++){
            int i=Min(step/samples,path.Length-2);
            float u=step/(float)samples-i;
            var centre=Vector3.Lerp(path[i],path[i+1],u);
            var heading=Vector3.Lerp(path[i+1]-path[Max(0,i-1)],path[Min(path.Length-1,i+2)]-path[i],u);
            var rot=Quaternion.LookRotation(heading);
            var up=rot*Vector3.up;
            Vector4 travel=Vector4.zero;
            for(int a=0;a<4;a++){
                Vector3 p=centre+rot*V(a<2?-.731f:.731f,.002f,a%2==0?-1.198f:1.198f);
                if(lane.Raycast(new Ray(p+up*.42f,-up),out RaycastHit hit,.89f))travel[a]=Clamp(.42f-hit.distance,-.069f,.054f);
                else if(i>=3&&i<path.Length-3)throw new Exception("Wheel left road at "+i);
                else travel[a]=-.013f;
                max=Max(max,Abs(travel[a]));
            }
            result[step]=travel;
        }
        Debug.Log("TYRE TRAVEL "+result.Length+" sample points, peak "+max);
        return result;
    }

    public static void Fit(){
        var s=SceneManager.GetActiveScene();
        if(s.path!=Scene)throw new Exception("Loft lanes required");
        var wx=O.FindObjectOfType<JejuTimeWeatherController>();
        if(wx==null||!wx.eastCompact||!wx.westCompact||!wx.passingCar)throw new Exception("Vehicle controller");
        if(wx.coastalRoad.shader.name=="Jeju/Waterside paving")return;
        var shell=new Coachwork(false,false).Form("Island town car");
        var saloon=new Coachwork(true,false).Form("Bay five-door");
        var sky=new List<Material>(wx.outdoorWeatherMaterials);
        var dusk=new List<Material>(wx.villageSurfaces);
        Material Finish(string key,Color paint,bool parked){
            var m=new Material(Shader.Find("Jeju/Coastal enamel")){name=key};
            m.SetColor("_Color",paint);m.SetFloat("_Parked",parked?1:0);
            m=IslandDrive.Save(m,Folder+key+".mat");
            sky.Add(m);dusk.Add(m);
            return m;
        }
        var east=Finish("Shell ivory",new Color(.838f,.806f,.722f),false);
        var west=Finish("Jeju inlet blue",new Color(.232f,.396f,.472f),false);
        var sage=Finish("Sage pearl",new Color(.551f,.579f,.444f),true);
        var chalk=Finish("Stone pearl",new Color(.813f,.803f,.776f),true);
        var graphite=Finish("Seaside graphite",new Color(.324f,.352f,.366f),false);
        var byStore=GameObject.Find("CoastCasper").GetComponent<MeshRenderer>();
        var parked=GameObject.Find("CoastalParkedSportage").transform;
        SetMesh(wx.eastCompact.GetComponent<MeshRenderer>(),shell,east);
        SetMesh(wx.westCompact.GetComponent<MeshRenderer>(),saloon,west);
        SetMesh(byStore,shell,sage);
        wx.eastBody=east;wx.westBody=west;wx.laneCarPaint=graphite;
        foreach(var parent in new[]{parked,wx.passingCar}){
            var past=parent.GetComponentsInChildren<MeshRenderer>(true).Single(f=>f.name=="SportageInBay(Clone)");
            past.enabled=false;Dirty(past);
            var tr=IslandDrive.Model("Bay crossover",parent,saloon,parent==parked?chalk:graphite);
            tr.localScale=V(1.121f,1.092f,1.225f);
        }
        // Do not change parking collision shapes, road splines or passenger destinations.
        wx.outdoorWeatherMaterials=sky.Where(m=>m).Distinct().ToArray();
        wx.villageSurfaces=dusk.Where(m=>m).Distinct().ToArray();
        DressRoad(wx);
        Physics.SyncTransforms();
        var track=GameObject.Find("Gamsu coastal road").GetComponent<MeshCollider>();
        wx.eastSuspension=Suspension(wx.eastTrace,track);
        wx.westSuspension=Suspension(wx.westTrace,track);
        UdonSharpEditorUtility.CopyProxyToUdon(wx);
        EditorUtility.SetDirty(wx);EditorSceneManager.MarkSceneDirty(s);
    }
}
