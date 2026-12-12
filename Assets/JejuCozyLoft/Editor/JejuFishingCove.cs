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
                Box(V(x0-.56f,1.785f,side*.33f),.084f,.067f,.069f,side<0?0xdd5142:0x58b898,1,2);
                foreach(float x in new[]{-1.19f,.78f}){
                    float z=x>0?.725f:.68f;
                    Rod(V(x,.76f,side*.52f),V(x,.35f,side*z),.019f,0xb99567);
                    Fender(V(x,.308f,side*z),.155f,Black);
                }
            }
            // Rear storage, fish totes, wheelhouse, coil, work lights and aerials.
            Box(V(-1.28f,.482f,-.057f),.67f,.213f,.887f,0x31697a);
            Box(V(-1.28f,.611f,-.057f),.72f,.056f,.89f,0x628581);
            Box(V(-1.34f,.744f,.15f),.37f,.205f,.297f,accent);
            Box(V(-1.34f,.849f,.15f),.41f,.038f,.33f,Ocher);
            Box(V(-1.342f,.873f,.15f),.343f,.013f,.26f,0x6b4426);
            Fender(V(-1.22f,.686f,-.248f),.166f,0xd0b884,true);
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
                var a=V(-1.73f,.66f,.26f*j);
                Rod(a,a+Vector3.up*.52f,.045f,0x447c82);
                Rod(a+Vector3.up*.34f,a+Vector3.up*.62f,.099f,j==0?Buoy:White,8,.56f);
            }
            Rod(V(.64f,1.72f,.015f),V(.64f,1.83f,.015f),.109f,White,9,.77f);
        }
        void Quay(){
            var a=V(-1.82f,-5.64f,-55.79f);var b=V(-15.15f,-5.64f,-53.66f);
            var dir=(b-a).normalized;
            var inshore=Vector3.Cross(Vector3.up,dir);
            for(int j=0;j<9;j++){
                var p=Vector3.Lerp(a,b,(j+1)*.104f);
                var rubber=p+inshore*1.328f-Vector3.up*.65f;
                Fender(rubber,.264f,0x26272a);
                Rod(p+inshore*.88f+Vector3.up*.016f,rubber+Vector3.up*.19f,.019f,0x7a6454);
                for(int i=0;i<3;i++){
                    var x=p+dir*(i*.423f)+inshore*1.158f;
                    Rod(x-Vector3.up*.10f,x+dir*.398f-Vector3.up*.10f,.071f,(j*3+i)%2==0?0xd5a448:0x383836,4);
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
            Box(center+V(.13f,.68f,1.418f),.84f,1.49f,.077f,0x576765);
            Box(center+V(.13f,.68f,1.468f),.716f,1.379f,.052f,0x23434a);
            for(int i=0;i<6;i++)Box(center+V(.13f,.91f+.044f*i,1.504f),.435f,.018f,.03f,0x7f9f9e);
            Box(center+V(.13f,1.5f,1.501f),1.01f,.07f,.42f,0x526260);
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
            var moorings=new[]{V(-7.5f,-6.8f,-49),V(-11.2f,-6.8f,-50.4f),V(-14.2f,-6.8f,-48.2f)};
            var bearings=new[]{8f,12f,22f};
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
            var material=IslandDrive.Save(new Material(Shader.Find("Jeju/Harbour craft")){name="Small craft enamel"},F+"Small craft enamel.mat");
            var craft=IslandDrive.Model("Fishing cove skiffs",root,IslandDrive.Save(mesh,F+"Samyang inshore boats.asset"),material);
            craft.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Append(material).Distinct().ToArray();
            wx.villageSurfaces=wx.villageSurfaces.Append(material).Distinct().ToArray();Sync(wx);
            Debug.Log("FLEET "+indices.Count/3+" triangles in a shared draw");
        }
    }
 }
}

