using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using Object=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    [MenuItem("Jeju/Loft/Dress the fishing cove")]
    public static void FitFishingCove(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=A+"Scenes/JejuCozyLoft.unity"||GameObject.Find("Fishing cove skiffs"))return;
        original=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        root=original.First(t=>t.name=="GuestHouseFixtures");
        new SkiffYard().Make();
        EditorSceneManager.MarkSceneDirty(scene);
    }
    [MenuItem("Jeju/Loft/Refit the moorings")]
    public static void RefitMoorings(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=A+"Scenes/JejuCozyLoft.unity")throw new System.Exception("Expected coastal loft");
        var craft=GameObject.Find("Fishing cove skiffs").GetComponent<MeshFilter>();
        if(!craft||AssetDatabase.GetAssetPath(craft.sharedMesh)!=F+"Samyang inshore boats.asset")
            throw new System.Exception("Original skiff mesh required");
        if(new SkiffYard().Assemble()!=craft.sharedMesh)throw new System.Exception("Changed mesh reference");
    }
    sealed class SkiffYard {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Vector2> anchors=new List<Vector2>(),types=new List<Vector2>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<int> indices=new List<int>();
        Vector3 origin;Quaternion turn;float afloat;
        const int Salt=0xe3dfc9,White=0xede9d5,Navy=0x203747,Gunmetal=0x38454b,Ocher=0xd29a49;
        const int Black=0x242526,Accent=0xd05628,Steel=0x9aafb0,Glass=0x243943,Buoy=0xf08138;
        void Vertex(Vector3 p,int hex,float shade,int type){
            vertices.Add(origin+turn*p);
            anchors.Add(new Vector2(origin.x,origin.z));types.Add(new Vector2(type,afloat));
            colors.Add(new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,(byte)Mathf.RoundToInt(255*shade)));
        }
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int tint,float shade=1,int type=0){
            int n=vertices.Count;
            Vertex(a,tint,shade,type);Vertex(b,tint,shade,type);Vertex(c,tint,shade,type);Vertex(d,tint,shade,type);
            indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        void Box(Vector3 p,float length,float height,float width,int color,float shade=1,int type=0){
            var a=p+V(-length,-height,-width)*.5f;
            var x=Vector3.right*length;var y=Vector3.up*height;var z=Vector3.forward*width;
            Face(a,a+x,a+x+z,a+z,color,shade*.57f,type);Face(a+y,a+x+y,a+x+y+z,a+y+z,color,shade,type);
            Face(a,a+y,a+y+x,a+x,color,shade*.87f,type);Face(a+z,a+y+z,a+y+x+z,a+x+z,color,shade*.91f,type);
            Face(a,a+y,a+y+z,a+z,color,shade*.8f,type);Face(a+x,a+x+y,a+x+y+z,a+x+z,color,shade*.96f,type);
        }
        void Rod(Vector3 a,Vector3 b,float radius,int color,int n=5,float cap=1,int type=0){
            var v=(b-a).normalized;
            var side=Vector3.Cross(Mathf.Abs(v.y)<.89f?Vector3.up:Vector3.forward,v).normalized*radius;
            var cross=Vector3.Cross(v,side);
            Vector3 D(float t)=>Mathf.Cos(t)*side+Mathf.Sin(t)*cross;
            for(int i=0;i<n;i++){
                var d=D(6.283185f*i/n);var e=D(6.283185f*(i+1)/n);
                Face(a+d,a+e,b+cap*e,b+cap*d,color,1,type);
            }
        }
        void Fender(Vector3 p,float radius,int tint,bool horizontal=false){
            Vector3 D(float a)=>V(Mathf.Cos(a),horizontal?0:Mathf.Sin(a),horizontal?Mathf.Sin(a):0);
            var v=horizontal?Vector3.up:Vector3.forward;
            for(int j=0;j<12;j++){
                Vector3 d=D(j*Mathf.PI/6)*radius,e=D((j+1)*Mathf.PI/6)*radius;
                var w=v*radius*.31f;
                Face(p+d-w,p+e-w,p+e+w,p+d+w,tint,.92f);
                Face(p+d+w,p+e+w,p+e*.51f+w,p+d*.51f+w,tint);
                Face(p+d-w,p+e-w,p+e*.51f-w,p+d*.51f-w,tint);
                Face(p+d*.51f-w,p+e*.51f-w,p+e*.51f+w,p+d*.51f+w,tint,.62f);
            }
        }
        const int Flax=0xb39666, Tar=0x483e34;
        static readonly Vector3 U=Vector3.up;
        static Vector3 Post(int j)=>V(-4.6f-2.55f*j,-5.64f,-54.60f+.44f*j);
        void Disk(Vector3 a,Vector3 b,float radius,int tint,int n=8,float top=1){
            Rod(a,b,radius,tint,n,top);
            var v=(b-a).normalized;
            var side=Vector3.Cross(Mathf.Abs(v.y)<.89f?U:Vector3.forward,v).normalized*radius*top;
            Vector3 P(int k){float h=k*6.283185f/n;return b+Mathf.Cos(h)*side+Mathf.Sin(h)*Vector3.Cross(v,side);}
            for(int j=0;j<n;j+=2){
                Face(P(j),P(j+1),P(j+2),b,tint);
                if(n==4)Face(P(j)-b+a,P(j+1)-b+a,P(j+2)-b+a,a,tint);
            }
        }
        // A single ring at each bend also closes the outside of a curved line.
        void Cable(Vector3[] p,float radius,int tint,bool loop=false,bool fixedEnd=false){
            int count=p.Length;
            const int sides=6;
            int start=vertices.Count;
            Vector3 axis=Vector3.zero;
            for(int j=0;j<count;j++){
                var d=(p[loop?(j+1)%count:Mathf.Min(j+1,count-1)]-p[loop?(j+count-1)%count:Mathf.Max(j-1,0)]).normalized;
                if(j==0)axis=Mathf.Abs(d.y)<.9f?U:Vector3.right;
                axis=Vector3.ProjectOnPlane(axis,d).normalized;
                var other=Vector3.Cross(d,axis);
                for(int k=0;k<sides;k++){
                    float a=6.283185f*k/sides;
                    var q=p[j]+radius*(axis*Mathf.Cos(a)+other*Mathf.Sin(a));
                    Vertex(q,tint,1,0);
                    if(fixedEnd)types[types.Count-1]=new Vector2(0,1-j/(count-1f));
                }
            }
            for(int j=0;j<(loop?count:count-1);j++){
                int t=start+j*sides,u=start+((j+1)%count)*sides;
                for(int k=0;k<sides;k++){
                    int f=(k+1)%sides;
                    indices.AddRange(new[]{t+k,t+f,u+f,t+k,u+f,u+k});
                }
            }
        }
        void Loop(Vector3 p,float r,float thickness,int tint,bool hoop=false){
            const int count=24;
            var points=new Vector3[count];
            for(int j=0;j<count;j++){
                float a=j*6.283185f/count;
                points[j]=p+V(Mathf.Cos(a)*r,hoop?Mathf.Sin(a)*r:0,hoop?0:Mathf.Sin(a)*r);
            }
            Cable(points,thickness,tint,true);
        }
        // The water end follows the same swell and pitch as its hull. The last
        // section is tied to the quay. Damp the displacement along the warp.
        void Warp(Vector3 start,Vector3 end,float sag,int tint,bool fixedEnd=true){
            var points=new Vector3[13];
            for(int j=0;j<=12;j++){
                float t=j/12f;
                points[j]=Vector3.Lerp(start,end,t)-U*(4*sag*t*(1-t));
            }
            Cable(points,.0184f,tint,false,fixedEnd);
        }
        static Vector3 Lip(float x){
            float z=x< -8.55f? -53.425f-(x+8.55f)*.1495f : -53.425f-(x+8.55f)*.1705f;
            return V(x,-5.64f,z);
        }
        static Vector3 Guide(int j)=>Lip(Post(j).x+(j==1?.114f:.153f))+V(0,.111f,.033f);
        void Heel(Vector3 p,int j){
            var turns=new Vector3[55];
            turns[0]=Guide(j);
            for(int k=0;k<54;k++){
                float a=-k*6.283185f/24;
                turns[k+1]=p+V(.152f*Mathf.Sin(a),.151f-.001705f*k,.152f*Mathf.Cos(a));
            }
            Cable(turns,.0174f,Flax);
        }
        void Fairlead(int j){
            var center=Guide(j);
            var plate=center-V(0,.098f,.106f);
            Box(plate,.176f,.044f,.153f,0x414543);
            foreach(int sign in new[]{-1,1}){
                var start=plate+V(sign*.057f,0,.014f);
                Disk(start,start+U*.037f,.021f,Steel,6);
                Rod(start+U*.024f,center+V(.042f*sign,-.026f,0),.0215f,Gunmetal);
            }
            Loop(center,.047f,.0145f,0x887761,true);
            var post=Post(j);
            Heel(post,j);
        }
        void Tie(Vector3 cleat,int post,float sag){
            var low=cleat-U*.065f;
            Disk(low,cleat+U*.023f,.033f,Gunmetal);
            Rod(cleat-Vector3.right*.106f,cleat+Vector3.right*.106f,.022f,Steel,6);
            Loop(cleat-U*.021f,.044f,.0135f,Flax);
            var anchor=Guide(post);
            Warp(cleat-Vector3.forward*.041f-U*.022f,Quaternion.Inverse(turn)*(anchor-origin),sag,Flax);
        }
        void Fitting(int id,float x0,int paint){
            // Aft ladders, rain lips, squeegees and navigation lamps on the cabin.
            foreach(int side in new[]{-1,1}){
                Box(V(x0,1.491f,side*.524f),1.16f,.032f,.099f,paint);
                Box(V(x0,1.077f,side*.502f),1.18f,.041f,.054f,Steel,.82f);
                Box(V(x0-.36f,.856f,.504f*side),.248f,.148f,.021f,Navy);
                for(int k=-1;k<2;k++)Box(V(x0-.36f,.851f+k*.043f,.522f*side),.222f,.012f,.027f,Steel);
                Box(V(x0+.14f,.856f,side*.506f),.056f,.151f,.057f,Gunmetal);
                Rod(V(x0+.141f,.872f,side*.533f),V(x0+.283f,.872f,side*.533f),.013f,Steel,6);
                var pivot=V(x0+.614f,1.062f,side*.296f);
                Disk(pivot-Vector3.right*.025f,pivot+Vector3.right*.002f,.026f,Gunmetal);
                var blade=pivot+V(.002f,.222f,-side*.073f);
                Rod(pivot,blade,.009f,Black);
                Rod(blade+V(0,-.127f,side*.044f),blade+V(0,.127f,-side*.044f),.012f,Black,4);
                var step=V(-1.72f,.352f,side*.26f);
                Disk(step,step+U*.067f,.0815f,Gunmetal);
            }
            for(int j=0;j<4;j++){
                float ht=1.698f+.023f*j;
                var p=V(x0+.397f,ht,-.21f);
                if(j==0)Box(p-U*.048f,.247f,.068f,.213f,paint);
                Disk(p-U*.018f,p,.105f-j*.009f,White,10);
            }
            var mast=V(x0-.19f,1.616f,0);
            Disk(mast,mast+U*.059f,.083f,Gunmetal);
            Rod(mast+V(0,.317f,0),mast+V(0,.461f,.29f),.0125f,Steel);
            Rod(mast+V(0,.317f,0),mast+V(0,.461f,-.29f),.0125f,Steel);
            var pad=V(x0+.228f-.19f,1.616f,-.046f);
            Disk(pad,pad+U*.082f,.036f,Gunmetal);
            // Coil on the tote, not a painted solid cylinder.
            for(int layer=0;layer<2;layer++)for(int k=0;k<3;k++)
                Loop(V(-1.21f,.652f+.025f*layer,-.24f),.061f+.032f*k,.0158f,layer==0?0xb09257:0xd9bb87);
            Rod(V(-1.27f,.679f,-.336f),V(-1.51f,.655f,-.39f),.013f,Flax);
            if(id<2){
                Tie(V(1.866f,.777f,-.237f),id*2,.146f);
                Tie(V(-1.557f,.611f,-.542f),id*2+1,.135f);
            }else{
                Tie(V(1.864f,.775f,-.239f),4,.078f);
                // A small pick-up buoy takes the stern painter on the end berth.
                var buoy=Quaternion.Inverse(turn)*(V(-15.91f,-6.8f,-47.74f)-origin);
                Disk(buoy-U*.127f,buoy+U*.126f,.143f,Buoy,10,.92f);
                Disk(buoy+U*.115f,buoy+U*.163f,.136f,White,10,.88f);
                Disk(buoy+U*.155f,buoy+U*.233f,.119f,Buoy,10,.47f);
                Loop(buoy+U*.256f,.036f,.013f,Tar,true);
                var cleat=V(-1.575f,.611f,-.547f);
                Disk(cleat-U*.078f,cleat+U*.02f,.035f,Gunmetal);
                Rod(cleat-Vector3.right*.091f,cleat+Vector3.right*.091f,.019f,Steel);
                Warp(cleat,buoy+U*.275f,.083f,Flax,false);
            }
        }
        void Hull(int paint,int accent,int id){
            float[] length={-1.89f,-1.58f,-1.01f,-.2f,.81f,1.39f,1.88f,2.18f};
            float[] widths={.47f,.59f,.66f,.70f,.684f,.56f,.265f,.02f};
            float[] sheer={.63f,.567f,.545f,.534f,.567f,.63f,.734f,.87f};
            Vector3 Point(int i,int side,int band){
                float x=length[i],z=side*widths[i],h=sheer[i];
                if(band==0)return V(x*.84f,-.445f,z*.34f);
                if(band==1)return V(x*.93f,-.028f,z*.82f);
                if(band==2)return V(x*.945f,.079f,z*.871f);
                if(band==3)return V(x*.972f,h-.225f,z*.955f);
                if(band==4)return V(x*.983f,h-.123f,z*.992f);
                if(band==5)return V(x,h,z);
                if(band==6)return V(x*.965f,h-.017f,z*.852f);
                return V(x*.949f,.365f,z*.83f);
            }
            int[] tints={0x58342d,0xb64732,Salt,paint,Navy,accent,0x819390};
            for(int i=0;i<7;i++){
                foreach(int side in new[]{-1,1}){
                    for(int k=0;k<7;k++)Face(Point(i,side,k),Point(i+1,side,k),Point(i+1,side,k+1),Point(i,side,k+1),tints[k],k>5?.86f:1f);
                    if(i>4){
                        Rod(Point(i,side,5),Point(i,side,5)+Vector3.up*.22f,.013f,Steel);
                        Rod(Point(i,side,5)+Vector3.up*.22f,Point(i+1,side,5)+Vector3.up*.22f,.014f,Steel);
                    }
                }
                Face(Point(i,-1,7),Point(i,1,7),Point(i+1,1,7),Point(i+1,-1,7),0x58766e,.79f);
                Face(Point(i,-1,0),Point(i,1,0),Point(i+1,1,0),Point(i+1,-1,0),0x382828);
            }
            foreach(int idx in new[]{0,7})for(int band=0;band<7;band++)Face(Point(idx,1,band),Point(idx,-1,band),Point(idx,-1,band+1),Point(idx,1,band+1),tints[band]);
            float x0=.19f-.11f*id;
            Box(V(x0,.696f,0),1.31f,.675f,.977f,Salt);
            Box(V(x0,.537f,0),1.365f,.099f,1.002f,paint);
            Box(V(x0,1.28f,0),1.17f,.525f,.935f,Salt);
            Box(V(x0,1.567f,0),1.46f,.083f,1.18f,paint);
            Box(V(x0,1.516f,0),1.42f,.032f,1.134f,Navy);
            Box(V(x0,1.615f,0),1.28f,.044f,1.07f,0xa5bcc0,.9f);
            foreach(int side in new[]{-1,1}){
                for(int j=0;j<3;j++){
                    float x=x0+(j-1)*.362f;
                    Box(V(x,1.286f,.472f*side),.338f,.354f,.016f,Gunmetal);
                    Box(V(x,1.288f,.486f*side),.304f,.315f,.022f,Glass,.82f,1);
                    Box(V(x0+side*.592f,1.27f,(j-1)*.293f),.028f,.345f,.258f,Glass,.67f,1);
                }
                Box(V(x0,.898f,.498f*side),.85f,.056f,.027f,paint);
                Box(V(x0+.833f,.73f,.45f*side),.24f,.32f,.054f,White);
                Rod(V(x0+.63f,.71f,side*.488f),V(x0+.66f,1.53f,side*.52f),.019f,Steel);
                Rod(V(x0-.56f,1.61f,side*.33f),V(x0-.56f,1.776f,side*.33f),.033f,Steel);
                Box(V(x0-.56f,1.785f,side*.33f),.084f,.067f,.069f,side>0?0xd05b40:0x43bd93,1,2);
                foreach(float x in new[]{-1.19f,.78f}){
                    float z=x>0?.725f:.68f;
                    var hanger=V(x,x>0?.57f:.557f,side*(x>0?.667f:.631f));
                    Disk(hanger-U*.053f,hanger+U*.032f,.034f,Steel);
                    var knot=V(x,.468f,side*(z+.046f));
                    Cable(new[]{hanger+U*.014f,knot,V(x,.398f,side*(z+.054f)),V(x,.386f,side*(z+.026f)),V(x,.381f,side*(z-.024f))},.014f,Flax);
                    Fender(V(x,.308f,side*z),.155f,Black);
                }
            }
            // Rear storage, fish totes, wheelhouse, coil, work lights and aerials.
            Box(V(-1.28f,.482f,-.057f),.67f,.213f,.887f,0x31697a);
            Box(V(-1.28f,.611f,-.057f),.72f,.056f,.89f,0x628581);
            Box(V(-1.34f,.744f,.15f),.37f,.205f,.297f,accent);
            Box(V(-1.34f,.849f,.15f),.41f,.038f,.33f,Ocher);
            Box(V(-1.342f,.873f,.15f),.343f,.013f,.26f,0x6b4426);
            Fitting(id,x0,paint);
            Box(V(1.42f,.565f,0),.48f,.285f,.6f,paint);
            Box(V(1.42f,.745f,0),.483f,.085f,.604f,Salt);
            var pole=V(x0-.19f,1.61f,0);
            float ht=1.05f+.058f*id;
            Rod(pole,pole+Vector3.up*ht,.038f,Steel,6,.54f);
            Rod(pole+V(0,.456f,-.51f),pole+V(0,.456f,.51f),.025f,Salt);
            Rod(pole+V(.228f,0,-.046f),pole+V(.357f,1.31f,-.079f),.014f,Gunmetal,4,.6f);
            Rod(pole+V(0,.63f,0),V(-1.8f,.58f,.4f),.009f,0x827e6e,3);
            Box(pole+V(0,ht,0),.097f,.139f,.099f,0xffd486,1,2);
            Box(pole+V(0,ht+.094f,0),.139f,.035f,.128f,Gunmetal);
            for(int j=-1;j<=1;j++){
                var a=V(-1.73f,.36f,.26f*j);
                Rod(a,a+Vector3.up*.82f,.045f,0x447c82);
                Disk(a+Vector3.up*.64f,a+Vector3.up*.92f,.099f,j==0?Buoy:White,8,.56f);
            }
            Disk(V(.53f,1.608f,.015f),V(.53f,1.765f,.015f),.09f,White,10,.72f);
        }
        void Quay(){
            var a=V(-1.82f,-5.64f,-55.79f);var b=V(-15.15f,-5.64f,-53.66f);
            var dir=(b-a).normalized;
            var inshore=Vector3.Cross(Vector3.up,dir);
            // Socket each removable post in a bolted cast shoe on the deck.
            for(int j=0;j<5;j++){
                var foot=Post(j);
                Disk(foot-U*.012f,foot+U*.039f,.235f,0x353637,12,.92f);
                for(int k=0;k<4;k++){
                    float theta=(k+.5f)*1.57079633f;
                    var h=foot+V(.183f*Mathf.Cos(theta),.034f,.183f*Mathf.Sin(theta));
                    Disk(h,h+U*.021f,.021f,0x93836b,6);
                }
                Fairlead(j);
            }
            var tail=V(-8.519f,-5.64f,-53.583f);
            Disk(tail-U*.012f,tail+U*.861f,.0385f,0x79675a);
            Disk(tail-U*.011f,tail+U*.062f,.074f,Gunmetal);
            Disk(tail+U*.835f,tail+U*.872f,.046f,0xa28c77);
            for(int j=0;j<9;j++){
                float x=-3.24f-j*1.347f;
                var lip=Lip(x);
                var rubber=lip+inshore*.253f-U*.653f;
                // Put the hanger over the coping. A short fork wraps the tyre
                // outside the stone instead of being hidden within the sea wall.
                var bracket=lip-inshore*.085f;
                Disk(bracket-U*.012f,bracket+U*.026f,.072f,Gunmetal);
                var elbow=lip+inshore*.251f+U*.036f;
                Disk(bracket+U*.017f,elbow,.024f,0x646460,6);
                Rod(elbow,rubber+U*.335f,.022f,0xa98b64);
                var joint=rubber+U*.315f;
                Rod(joint+U*.041f,joint-U*.023f,.036f,Gunmetal,6);
                foreach(int sign in new[]{-1,1}){
                    var top=rubber+V(sign*.106f,.23f,.083f);
                    var throat=rubber+V(sign*.054f,.108f,.08f);
                    Cable(new[]{joint,top,throat,throat-Vector3.forward*.148f,joint-Vector3.forward*.047f},.0145f,Flax);
                }
                Fender(rubber,.264f,0x26272a);
                for(int i=-1;i<=1;i++){
                    var x1=lip+dir*(i*.428f)+inshore*.017f;
                    Disk(x1-dir*.196f-U*.122f,x1+dir*.196f-U*.122f,.046f,(j*3+i)%2==0?0xb58232:0x393735,4);
                }
            }
            // Narrow hoops and a louvered service door break up the tall painted tower.
            var center=V(-16.5f,-5.6f,-54);
            foreach(float h in new[]{1.41f,4.08f,5.67f}){
                float r=h<1.9f?1.04f:h<4.5f?.89f:.87f;
                for(int i=0;i<24;i++){
                    Vector3 D(float angle)=>V(r*Mathf.Cos(angle),h,r*Mathf.Sin(angle));
                    Rod(center+D(i*Mathf.PI/12f),center+D((i+1)*Mathf.PI/12f),.023f,0x745950,4);
                }
            }
            // The service door faces the walk and sits in a return against the
            // cylindrical apron, clear of the access ladder on its seaward side.
            var seat=V(-15.587f,-5.64f,-53.297f);
            Box(seat+V(-.136f,.712f,0),.927f,1.471f,.933f,0x66736f);
            Box(seat+V(.341f,.714f,0),.084f,1.459f,.913f,0x495d5e);
            Box(seat+V(.397f,.704f,0),.052f,1.356f,.797f,0x204751);
            Box(seat+V(.403f,.041f,0),.196f,.087f,.916f,0x69716f);
            for(int k=0;k<6;k++)Box(seat+V(.43f,1.011f+k*.045f,0),.034f,.019f,.444f,0x8a9d97);
            foreach(int s in new[]{0,1}){
                Box(seat+V(.439f,.315f+.782f*s,-.373f),.041f,.087f,.077f,Gunmetal);
                var pin=seat+V(.421f,.684f+s*.11f,.292f);
                Rod(pin,pin+Vector3.right*.061f,.012f,Steel);
            }
            Rod(seat+V(.481f,.679f,.292f),seat+V(.481f,.801f,.292f),.013f,Steel);
            Box(seat+V(-.016f,1.467f,0),1.16f,.077f,1.029f,0x435959);
            Box(seat+V(.402f,1.395f,0),.134f,.058f,.211f,0xf7c996,.88f,2);
            foreach(int sign in new[]{-1,1}){
                Box(seat+V(-.077f,1.318f,.468f*sign),.59f,.058f,.032f,0x394849);
                Box(seat+V(.282f,.733f,.469f*sign),.052f,1.45f,.053f,0x405354);
                for(int k=0;k<5;k++)
                    Box(seat+V(-.067f,.869f+k*.071f,.477f*sign),.321f,.034f,.061f,0x495954,.8f);
            }
        }
        public void Make(){
            var wx=Object.FindObjectOfType<JejuTimeWeatherController>();
            foreach(string id in new[]{"TruckBlue","OrangeAccent","ObsidianBlack","MetalDark","CeramicWhite","CamelliaRed"}){
                var t=T("Vista_Kit_"+id);
                RemoveDetailFaces(t,"Cove "+id,(a,b,c)=>{
                    var p=(a+b+c)/3;
                    return p.x> -16.56f&&p.x< -5.1f&&p.z> -51.68f&&p.z< -46.55f&&p.y< -3.43f;
                });
            }
            var light=T("Vista_Kit_FishingLampWarm").GetComponent<MeshRenderer>();
            light.enabled=false;Record(light);
            var material=IslandDrive.Save(new Material(Shader.Find("Jeju/Harbour craft")){name="Small craft enamel"},F+"Small craft enamel.mat");
            var craft=IslandDrive.Model("Fishing cove skiffs",root,Assemble(),material);
            craft.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Append(material).Distinct().ToArray();
            wx.villageSurfaces=wx.villageSurfaces.Append(material).Distinct().ToArray();Sync(wx);
        }
        public Mesh Assemble(){
            var moorings=new[]{V(-6.813f,-6.8f,-50.06f),V(-11.245f,-6.8f,-50.64f),V(-14.587f,-6.8f,-49.71f)};
            var bearings=new[]{9.7f,8.6f,87f};
            afloat=1;
            for(int j=0;j<3;j++){
                origin=moorings[j];
                turn=Quaternion.Euler(0,bearings[j],0);
                Hull(new[]{0x285471,0x307975,0x2d5c81}[j],new[]{0xbd7445,0xdbc7a4,0xd9a046}[j],j);
            }
            afloat=0;origin=Vector3.zero;turn=Quaternion.identity;Quay();
            var mesh=new Mesh{name="Samyang inshore boats"};
            mesh.SetVertices(vertices);mesh.SetUVs(0,anchors);mesh.SetUVs(1,types);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
            mesh.RecalculateBounds();var b=mesh.bounds;b.Expand(Vector3.one*.75f);mesh.bounds=b;
            if(vertices.Count>64000)throw new System.Exception("Skiff vertex budget");
            Debug.Log("FLEET "+indices.Count/3+" triangles in a shared draw");
            return IslandDrive.Save(mesh,F+"Samyang inshore boats.asset");
        }
    }
 }
}
