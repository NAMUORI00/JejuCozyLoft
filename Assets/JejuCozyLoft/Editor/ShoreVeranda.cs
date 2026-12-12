using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using Trim=JejuWaterfront.Trim;

// A small trained vine, the roof's drip courses and the kitchen sill share one
// static draw and the existing rain and salt material. Positions are in metres.
public static class ShoreVeranda
{
    const string Name="Rain cups and jasmine";
    static readonly Vector3 Up=Vector3.up, Sea=Vector3.back, East=Vector3.right;
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static Color32 Tint(int c,byte kind=10)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,kind);
    static Color32 Brass=>Tint(0xaf8959,40);
    static Color32 Pipe=>Tint(0x554a40,40);
    static Color32 Fold=>Tint(0x43372d,40);
    static Color32 Batten=>Tint(0x775239);
    static Color32 Heart=>Tint(0x59402f);
    static void Washers(Trim m,Vector3 p,float r=.014f){
        m.Stud(p-Sea*.005f,p+Sea*.004f,r,r*.94f,Fold,10);
        m.Stud(p+Sea*.003f,p+Sea*.009f,r*.66f,r*.61f,Brass,6);
    }
    static void Gable(Trim m){
        // The shallow roof is pitched about 1 in 3.6. Tuck the rake just
        // behind the drip edge. Keep the centre seam under its own cap.
        foreach(int side in new[]{-1,1}){
            var a=P(.65f+side*.022f,5.055f,-3.076f);
            var b=P(.65f+side*4.418f,3.837f,-3.076f);
            m.Beam(a,b,Up,.095f,.145f,Heart,.008f);
            var strip=P(0,.075f,-.045f);
            m.Beam(a+strip,b+strip,Up,.047f,.038f,Pipe,.003f);
            for(int k=0;k<9;k++)Washers(m,Vector3.Lerp(a,b,.055f+.112f*k)+Sea*.046f,.012f);
        }
        m.Beam(P(.65f,4.92f,-3.105f),P(.65f,5.24f,-3.105f),Sea,.152f,.102f,Pipe,.015f);
        m.Beam(P(-3.529f,3.832f,-2.962f),P(4.857f,3.832f,-2.962f),Up,.085f,.125f,Heart,.007f);
        m.Beam(P(-3.52f,3.897f,-2.984f),P(4.849f,3.897f,-2.984f),Up,.111f,.027f,Pipe,.003f);
        foreach(float x in new[]{-3.449f,4.773f}){
            m.Beam(P(x,-.035f,-2.955f),P(x,3.781f,-2.955f),Sea,.125f,.077f,Heart,.007f);
            for(int k=0;k<5;k++)Washers(m,P(x,.22f+k*.84f,-2.993f));
        }
        foreach(float x in new[]{-2.15f,.75f})
            m.Beam(P(x,2.752f,-2.948f),P(x,3.775f,-2.948f),Sea,.068f,.054f,Batten,.005f);

        // A small, hooded fanlight under the ridge. The inset is blind on the
        // room side and the vanes tilt downwards to shed water.
        m.Beam(P(.203f,4.293f,-2.947f),P(1.097f,4.293f,-2.947f),Up,.048f,.435f,Tint(0x201b19,70),.006f);
        foreach(float x in new[]{.196f,1.104f}){
            m.Beam(P(x,4.064f,-2.985f),P(x,4.523f,-2.985f),Sea,.064f,.134f,Heart,.007f);
            Washers(m,P(x,4.15f,-3.051f),.01f);
            Washers(m,P(x,4.43f,-3.051f),.01f);
        }
        for(int k=0;k<6;k++){
            float y=4.109f+.072f*k;
            m.Beam(P(.221f,y,-3.015f),P(1.079f,y,-3.015f),Up-.52f*Sea,.102f,.025f,Tint(k%2==1?0x90644a:0x805a3d),.004f);
        }
        m.Beam(P(.12f,4.053f,-2.998f),P(1.18f,4.053f,-2.998f),Up,.165f,.044f,Heart,.005f);
        m.Beam(P(.10f,4.54f,-3.042f),P(1.20f,4.54f,-3.042f),Up-.18f*Sea,.249f,.039f,Pipe,.004f);
    }
    static void Sills(Trim m){
        // All boards sit beyond the useful glass. Small ledges have a return
        // at the wall, two underside brackets and a separate metal drip.
        void Frame(float left,float right,float bottom,float top,float z,Color32 c){
            foreach(float x in new[]{left-.036f,right+.036f}){
                m.Beam(P(x,bottom-.033f,z-.044f),P(x,top+.047f,z-.044f),Sea,.078f,.11f,c,.005f);
                foreach(float y in new[]{bottom+.066f,top-.066f})Washers(m,P(x,y,z-.098f),.010f);
            }
            m.Beam(P(left-.092f,top+.061f,z-.052f),P(right+.092f,top+.061f,z-.052f),Up,.132f,.05f,c,.004f);
            m.Beam(P(left-.121f,top+.101f,z-.10f),P(right+.121f,top+.101f,z-.10f),Up-.122f*Sea,.24f,.021f,Pipe,.003f);
            m.Beam(P(left-.111f,bottom-.037f,z-.087f),P(right+.111f,bottom-.037f,z-.087f),Up,.206f,.061f,c,.006f);
            m.Beam(P(left-.113f,bottom-.037f,z-.192f),P(right+.113f,bottom-.037f,z-.192f),Up,.032f,.05f,Pipe,.003f);
            foreach(float x in new[]{left+.11f,right-.11f})
                m.Beam(P(x,bottom-.154f,z+.007f),P(x,bottom-.058f,z-.124f),Up,.064f,.044f,c,.004f);
        }
        Frame(5.8f,7.96f,1.17f,2.16f,-2.71f,Tint(0x74543f));
        // The narrow loft window has a roof directly beneath it.
        m.Beam(P(-1.53f,3.591f,-3.018f),P(-.07f,3.591f,-3.018f),Up-.10f*Sea,.224f,.035f,Pipe,.003f);
        foreach(float x in new[]{-1.442f,-.158f}){
            m.Beam(P(x,2.859f,-2.964f),P(x,3.583f,-2.964f),Sea,.065f,.101f,Batten,.004f);
            Washers(m,P(x,3.495f,-3.013f),.011f);
        }
        m.Beam(P(4.814f,3.5f,-2.73f),P(8.405f,3.5f,-2.73f),Up,.081f,.11f,Heart,.006f);
        m.Beam(P(8.304f,-.111f,-2.729f),P(8.304f,3.457f,-2.729f),Sea,.109f,.072f,Heart,.005f);
    }
    static void Drainage(Trim m){
        // The near eave drains to a short chain at the stone wall. The ends
        // are lipped and the fall is built into the trough.
        Vector3 Run(float x)=>P(x,2.303f+(x+2.74f)*.0051f,-5.224f);
        var c=Tint(0x705646,40);
        var line=Tint(0x947154,40);
        var a=Run(-3.646f);var b=Run(1.746f);
        m.Beam(a+Sea*.067f,b+Sea*.067f,Up,.022f,.133f,Pipe,.004f);
        m.Beam(a-Sea*.063f,b-Sea*.063f,Up,.028f,.112f,Fold,.004f);
        m.Beam(a-Up*.057f,b-Up*.057f,Up,.127f,.022f,Fold,.003f);
        m.Stud(a+Sea*.072f+Up*.062f,b+Sea*.072f+Up*.062f,.014f,.014f,c,10);
        foreach(var end in new[]{a,b})
            m.Beam(end-Up*.067f,end+Up*.067f,Sea,.03f,.164f,Pipe,.004f);
        for(int k=0;k<8;k++){
            var p=Run(-3.4f+k*.70f);
            m.Beam(p+Sea*.08f-Up*.068f,p-Sea*.153f-Up*.068f,Up,.04f,.023f,c,.002f);
            m.Beam(p-Sea*.15f-Up*.077f,p-Sea*.097f+Up*.036f,Up,.052f,.027f,c,.002f);
            m.Beam(p+Sea*.081f-Up*.077f,p+Sea*.081f+Up*.033f,Sea,.048f,.016f,c,.002f);
            Washers(m,p+Sea*.09f,.011f);
        }
        var spout=Run(-2.74f);
        m.Stud(spout-Up*.05f,spout-Up*.134f,.071f,.038f,Pipe,14);
        m.Stud(spout-Up*.13f,spout-Up*.161f,.048f,.048f,c,14);
        var bowl=P(spout.x,.792f,spout.z-.062f);
        m.Stud(bowl-Up*.035f,bowl+Up*.039f,.113f,.119f,Tint(0x514d46,70),16);
        m.Stud(bowl+Up*.031f,bowl+Up*.071f,.085f,.118f,c,18);
        m.Stud(bowl+Up*.067f,bowl+Up*.075f,.104f,.098f,Fold,18);
        m.Stud(spout-Up*.135f,bowl+Up*.065f,.0095f,.0095f,Pipe,8);
        for(int j=0;j<8;j++){
            var p=Vector3.Lerp(spout-Up*.135f,bowl+Up*.065f,.091f+.118f*j);
            m.Stud(p-Up*.054f,p+Up*.059f,.024f,.064f,c,10,false);
            m.Stud(p+Up*.051f,p+Up*.067f,.065f,.067f,line,10,false);
            // Rolled rim, open throat and a darker inner taper.
            for(int k=0;k<10;k++){
                Vector3 R(int part)=>P(Cos(part*PI*.2f),0,Sin(part*PI*.2f));
                var x=R(k);var y=R(k+1);var lip=p+Up*.067f;
                m.Quad(lip+x*.067f,lip+y*.067f,lip+y*.057f,lip+x*.057f,Up,line);
                m.Quad(lip+x*.057f,lip+y*.057f,p+y*.021f-Up*.041f,p+x*.021f-Up*.041f,Up-x,Fold);
            }
            m.Stud(p-Up*.041f,p-Up*.067f,.03f,.019f,line,10);
        }
    }
    sealed class Arbor
    {
        readonly Trim m;
        readonly System.Random rng=new System.Random(57471);
        readonly Color32[] greens={Tint(0x688449,160),Tint(0x88994f,160),Tint(0x91a95a,160),Tint(0x68864e,160),Tint(0x576d39,160)};
        float Range(float from,float to)=>Lerp(from,to,(float)rng.NextDouble());
        public Arbor(Trim model){m=model;}
        void Leaf(Vector3 p,Vector3 dir,float width,Color32 colour){
            var cross=Vector3.Cross(dir,Sea).normalized*width;
            var mid=p+dir*.46f+Sea*width*.48f;
            var tip=p+dir-Up*width*.32f;
            var vtx=new[]{
                p, Vector3.Lerp(p,mid,.54f)+cross*.71f,mid+cross,
                Vector3.Lerp(mid,tip,.54f)+cross*.6f,tip,
                Vector3.Lerp(mid,tip,.63f)-cross*.56f,mid-cross,
                Vector3.Lerp(p,mid,.57f)-cross*.78f,mid+Sea*width*.29f,mid-Sea*width*.39f
            };
            int start=m.v.Count;
            for(int i=0;i<10;i++){
                var side=i==9?-Sea:Sea;
                m.v.Add(vtx[i]);
                m.n.Add((side*.70f+Up*.56f+(vtx[i]-mid)*7).normalized);
                m.uv.Add(new Vector2((vtx[i].x-p.x)*2f,(vtx[i].y-p.y)*2f));
                m.paint.Add(colour);
            }
            for(int i=0;i<8;i++){
                int a=start+i,b=start+(i+1)%8;
                m.ix.Add(start+8);m.ix.Add(a);m.ix.Add(b);
                m.ix.Add(start+9);m.ix.Add(b);m.ix.Add(a);
            }
        }
        void Flower(Vector3 centre){
            float s=Range(.78f,1.14f);
            var pale=Tint(rng.Next(2)==1?0xf1ead0:0xe9d8b9,160);
            for(int i=0;i<5;i++){
                float a=i*PI*.4f;
                var f=P(Cos(a),Sin(a),0);
                var t=P(-Sin(a),Cos(a),0);
                m.Quad(centre+.004f*s*f,centre+(.021f*f-.010f*t)*s,
                    centre+(.034f*f+.008f*t+.009f*Sea)*s,centre+(.018f*f+.012f*t)*s,Sea,pale);
            }
            m.Stud(centre-Sea*.001f,centre+Sea*.011f,.011f,.007f,Tint(0xcca559,160),6);
        }
        void Sprig(Vector3 p,Vector3 axis,bool flower,int count){
            var wood=Tint(0x705839);
            for(int k=0;k<count;k++){
                var q=p+axis/count+P(Range(-.026f,.026f),Range(-.017f,.025f),Range(-.009f,.013f));
                m.Stud(p,q,.0057f,.0044f,wood,5,false);
                var blade=P((k%2==0?1:-1)*Range(.067f,.124f),Range(-.061f,.084f),Range(-.009f,.044f));
                Leaf(q,blade,Range(.018f,.031f),greens[rng.Next(greens.Length)]);
                p=q;
            }
            if(flower){
                Vector3 outwards=p+Sea*.018f;
                m.Stud(p,outwards,.005f,.004f,wood,5,false);
                Flower(outwards);
                Vector3 bud=outwards+P(.047f,.039f,.015f);
                m.Stud(p,bud,.004f,.003f,wood,5,false);
                Flower(bud);
            }
        }
        void Climb(float x,float ht,float shift,int winding){
            var old=P(x,.643f,-3.193f);
            var wood=Tint(0x574734);
            const int count=20;
            float phase=Range(-PI,PI);
            for(int j=1;j<=count;j++){
                float u=(float)j/count;
                var next=P(x+shift*u+.072f*Sin(phase+u*10.1f),.647f+u*ht,-3.164f-.046f*Cos(u*9+phase));
                m.Stud(old,next,Lerp(.0145f,.0064f,u),Lerp(.014f,.0059f,u),wood,7,false);
                var side=((j+winding)%2==1?1:-1);
                if(j>=2 && rng.Next(7)!=0){
                    var dir=P(side*Range(.105f,.29f),Range(-.028f,.262f),Range(.024f,.099f));
                    Sprig(next,dir,j>4&&rng.Next(5)==0,rng.Next(3,7));
                }
                old=next;
            }
        }
        public void Mount(){
            const float left=2.316f,right=4.298f;
            var zinced=Tint(0x545654,40);
            var fir=Tint(0x956a48);
            var pot=Tint(0x845240,130);
            // Three folded straps carry the planter. Feet and upper lattice
            // are anchored on the actual plaster plane at z = -2.930.
            for(int j=0;j<3;j++){
                float x=left+.135f+j*.856f;
                m.Beam(P(x,.182f,-2.947f),P(x,.787f,-2.947f),Sea,.075f,.072f,zinced,.005f);
                m.Beam(P(x,.426f,-2.96f),P(x,.426f,-3.372f),Up,.072f,.057f,zinced,.005f);
                m.Beam(P(x,.246f,-2.972f),P(x,.414f,-3.303f),Up,.041f,.038f,zinced,.004f);
                m.Beam(P(x,.429f,-3.358f),P(x,.576f,-3.358f),Sea,.061f,.039f,zinced,.004f);
                Washers(m,P(x,.53f,-3.377f));
                Washers(m,P(x,.213f,-2.982f));
                for(int k=0;k<3;k++){
                    float y=.85f+.909f*k;
                    m.Stud(P(x,y,-2.913f),P(x,y,-3.028f),.034f,.024f,zinced,10);
                    m.Stud(P(x,y,-2.915f),P(x,y,-2.954f),.06f,.056f,Pipe,12);
                }
                m.Beam(P(x,.719f,-3.025f),P(x,2.79f,-3.025f),Sea,.071f,.066f,Heart,.005f);
                for(int k=0;k<3;k++)Washers(m,P(x,.85f+.909f*k,-3.057f));
            }
            // An open terracotta trough with a rolled rim and visible soil.
            m.Beam(P(left-.012f,.485f,-3.154f),P(right+.012f,.485f,-3.154f),Up,.379f,.072f,pot,.009f);
            foreach(int side in new[]{-1,1}){
                float z=-3.154f+.159f*side;
                m.Beam(P(left,.594f,z),P(right,.594f,z),Up,.042f,.231f,pot,.005f);
                m.Beam(P(left-.013f,.709f,z),P(right+.013f,.709f,z),Up,.068f,.041f,Tint(0xb87955,130),.005f);
            }
            foreach(float x in new[]{left+.028f,right-.028f}){
                m.Beam(P(x,.599f,-3.011f),P(x,.599f,-3.297f),Up,.049f,.23f,pot,.004f);
                m.Beam(P(x,.701f,-3.016f),P(x,.701f,-3.292f),Up,.073f,.042f,Tint(0xa86f49,130),.005f);
            }
            m.Beam(P(left+.048f,.598f,-3.154f),P(right-.048f,.598f,-3.154f),Up,.294f,.163f,Tint(0x44382b,70),.012f);
            for(int k=0;k<8;k++){
                float y=.934f+.235f*k;
                m.Beam(P(left+.022f,y,-3.074f),P(right-.022f,y,-3.074f),Up,.042f,.044f,k%3==0?Batten:fir,.003f,k*.12f);
                foreach(float x in new[]{2.451f,4.163f})Washers(m,P(x,y,-3.093f),.009f);
            }
            for(int k=0;k<7;k++){
                float x=left+.22f+k*.257f;
                m.Beam(P(x,.85f,-3.106f),P(x,2.697f,-3.106f),Sea,.034f,.029f,Batten,.004f);
            }
            Climb(2.519f,1.675f,.104f,0);
            Climb(2.959f,2.047f,.416f,1);
            Climb(3.35f,1.483f,.35f,0);
            Climb(3.758f,.796f,-.161f,1);
            Climb(4.06f,1.819f,-.028f,1);
            for(int i=0;i<28;i++){
                var shoot=P(Range(2.405f,4.181f),.656f,Range(-3.255f,-3.102f));
                Sprig(shoot,P(Range(-.129f,.124f),Range(.129f,.316f),Range(.016f,.094f)),i%6==0,4);
            }
        }
    }
    [MenuItem("Jeju/Loft/Fit sea-facing joinery")]
    public static void Fit(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity"||EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the loft");
        if(GameObject.Find(Name))return;
        var panel=GameObject.Find("DeckPlaster_Wall_Back_Left").GetComponent<Renderer>();
        var eave=GameObject.Find("Veranda_Eaves_Roof").GetComponent<Renderer>();
        var kitchen=GameObject.Find("KitchenSeaWindowWall").GetComponent<Renderer>();
        if(Abs(panel.bounds.min.z+2.93f)>.001f||Abs(eave.bounds.min.z+5.177f)>.003f||Abs(kitchen.bounds.min.z+2.71f)>.001f)
            throw new InvalidOperationException("Check the wall planes");
        var m=new Trim();
        Gable(m);Sills(m);Drainage(m);new Arbor(m).Mount();
        var src=GameObject.Find("Walkway fittings");
        var material=src.GetComponent<MeshRenderer>().sharedMaterial;
        var parent=GameObject.Find("Sandwort and shore asters").transform.parent;
        var model=IslandDrive.Model(Name,parent,m.Bake(Name),material);
        if((model.TransformPoint(Vector3.one)-Vector3.one).sqrMagnitude>1e-8f||m.v.Count>40000)
            throw new InvalidOperationException("Expected static trim in world space");
        Debug.Log("VERANDA_GARDEN vertices="+m.v.Count+" triangles="+m.ix.Count/3);
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
