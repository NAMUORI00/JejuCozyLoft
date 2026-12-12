using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using O=UnityEngine.Object;
using Trim=JejuWaterfront.Trim;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    // Work on the local instance, never the imported building kit. Spans
    // refer to complete fabricated parts of the surveyed low-poly models.
    sealed class Frontage
    {
        readonly MeshFilter target;
        readonly Mesh product;
        readonly Vector3[] points;
        readonly int[][] faces;
        readonly HashSet<int>[] remove;
        readonly string key;
        public Frontage(string model,int expected,string id=null){
            key=id??model;
            target=T(model).GetComponent<MeshFilter>();
            product=O.Instantiate(target.sharedMesh);
            if(product.vertexCount!=expected || product.blendShapeCount!=0)
                throw new Exception("Review frontage survey at "+model);
            points=product.vertices;
            faces=Enumerable.Range(0,product.subMeshCount).Select(i=>product.GetTriangles(i)).ToArray();
            remove=faces.Select(q=>new HashSet<int>()).ToArray();
        }
        public void Cut(int slot,int first,int count){
            if(first<0 || count<=0 || (first+count)*3>faces[slot].Length)throw new Exception("Missing component "+key);
            for(int j=first;j<first+count;j++)remove[slot].Add(j);
        }
        public void Map(int slot,int first,int count,Func<Vector3,Vector3> move){
            var moved=new HashSet<int>();
            var indices=faces[slot];
            for(int i=first*3;i<(first+count)*3;i++)moved.Add(indices[i]);
            for(int s=0;s<faces.Length;s++)for(int n=0;n<faces[s].Length;n++){
                if(s==slot && n>=first*3 && n<(first+count)*3)continue;
                if(moved.Contains(faces[s][n]))throw new Exception("Shared corner "+key);
            }
            foreach(var i in moved){
                var t=target.transform;
                points[i]=t.InverseTransformPoint(move(t.TransformPoint(points[i])));
            }
        }
        public void Shift(int slot,int first,int count,Vector3 shift)=>Map(slot,first,count,p=>p+shift);
        public void End(){
            product.vertices=points;
            for(int s=0;s<faces.Length;s++){
                if(remove[s].Count==0)continue;
                var kept=faces[s].Where((v,k)=>!remove[s].Contains(k/3)).ToArray();
                product.SetTriangles(kept,s,false);
            }
            product.RecalculateBounds();
            target.sharedMesh=SaveBlockMesh(product,"Seated_"+key);
            AssetDatabase.SaveAssetIfDirty(target.sharedMesh);
            Record(target);
        }
    }

    // Colour and finish share the weather-aware quayside shader. One
    // additional opaque draw per frontage, with no per-part behaviours.
    sealed class Porch
    {
        readonly Trim trim=new Trim();
        public static Color32 Ink(int c,byte tag=40)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,tag);
        public readonly Color32 cedar=Ink(0x895F42,10),oak=Ink(0x68422D,10),endgrain=Ink(0x4B3228,10);
        public readonly Color32 zinc=Ink(0x526260),iron=Ink(0x303A39),aged=Ink(0x776044),gold=Ink(0xB5965F);
        public readonly Color32 felt=Ink(0x23302F,130),glaze=Ink(0xBFC9BE,130),warm=Ink(0xE6C298,100);
        public void H(float x,float y,float z,float w,float h,float d,Color32 c,float bevel=.004f){
            trim.Beam(V(x-w*.5f,y,z),V(x+w*.5f,y,z),Vector3.up,d,h,c,bevel,x*.137f+y*.951f);
        }
        public void Upright(float x,float y,float z,float w,float h,float d,Color32 c,float bevel=.004f){
            trim.Beam(V(x,y-h*.5f,z),V(x,y+h*.5f,z),Vector3.forward,w,d,c,bevel,z*.11f+x*.914f);
        }
        public void Pin(Vector3 a,Vector3 b,float radius,Color32 c,int sides=10){
            trim.Stud(a,b,radius,radius,c,sides);
        }
        public void Strut(Vector3 a,Vector3 b,float width,float height,Color32 c,float bevel=.003f){
            trim.Beam(a,b,Vector3.up,width,height,c,bevel);
        }
        public void Screw(float x,float y,float z,float radius=.008f){
            trim.Stud(V(x,y,z+.002f),V(x,y,z-.006f),radius,radius*.86f,gold,8);
        }
        public void Canopy(float x,float z,float top,float w,float depth,float bearing,Color32 cap){
            // Shallow fall towards the drip and a separate flashing into the plaster.
            float e=z-depth;
            H(x,top-.047f,z-depth*.5f,w-.05f,.063f,depth+.022f,oak);
            H(x,top+.039f,z-.013f,w+.035f,.097f,.057f,cap);
            int edgeStart=trim.v.Count;
            H(x,top-.006f,z-.5f*depth-.01f,w,.022f,depth+.036f,cap);
            var fall=Quaternion.AngleAxis(-2.75f,Vector3.right);
            for(int i=edgeStart;i<trim.v.Count;i++){
                Vector3 edge=V(x,top-.006f,e);
                trim.v[i]=edge+fall*(trim.v[i]-edge);
                trim.n[i]=fall*trim.n[i];
            }
            H(x,top-.03f,e-.023f,w+.018f,.057f,.022f,cap);
            H(x,top-.073f,e-.003f,w-.012f,.051f,.032f,cedar);
            H(x,top-.107f,e+.024f,w-.067f,.018f,.023f,endgrain);
            for(int side=-1;side<=1;side+=2){
                float a=x+side*bearing;
                Upright(a,top-.256f,z-.035f,.075f,.39f,.081f,oak,.005f);
                H(a,top-.113f,z-depth*.49f,.069f,.074f,depth-.041f,cedar);
                Strut(V(a,top-.39f,z-.068f),V(a,top-.131f,e+.097f),.051f,.052f,cedar);
                H(a,top-.423f,z-.078f,.061f,.051f,.014f,iron,.003f);
                Screw(a,top-.42f,z-.085f);
                H(x+side*(w*.5f-.016f),top-.048f,z-depth*.5f,.029f,.064f,depth+.023f,cap,.003f);
            }
        }
        public void BronzeSocket(float px,int direction,float y,float bore){
            // Both gate piers already have physical through-holes. Line the
            // bores without covering the path of the moving wooden rails.
            const int segments=24;
            var centre=V(px,y,6.62f);
            var axis=Vector3.right*direction;
            var inner=Porch.Ink(0x3C3A33);
            var rim=Porch.Ink(0x976F48);
            var face=Porch.Ink(0x786044);
            Vector3 Rad(int i){
                float a=i*Mathf.PI*2/segments;
                return V(0,Mathf.Sin(a),Mathf.Cos(a));
            }
            Vector3 P(int i,float radius,float setback)=>centre+axis*setback+Rad(i)*radius;
            float flange=bore+.026f;
            for(int j=0;j<segments;j++){
                var normal=Rad(j)+Rad(j+1);
                trim.Quad(P(j,bore,-.012f),P(j+1,bore,-.012f),P(j+1,bore,.017f),P(j,bore,.017f),-normal,inner);
                trim.Quad(P(j,bore,.017f),P(j+1,bore,.017f),P(j+1,bore+.005f,.021f),P(j,bore+.005f,.021f),axis-normal*.5f,rim);
                trim.Quad(P(j,bore+.005f,.021f),P(j+1,bore+.005f,.021f),P(j+1,flange-.004f,.021f),P(j,flange-.004f,.021f),axis,face);
                trim.Quad(P(j,flange-.004f,.021f),P(j+1,flange-.004f,.021f),P(j+1,flange,.015f),P(j,flange,.015f),axis+normal,rim);
                trim.Quad(P(j,flange,.015f),P(j+1,flange,.015f),P(j+1,flange,-.003f),P(j,flange,-.003f),normal,inner);
                if(j%6==3)Pin(P(j,bore+.013f,.019f),P(j,bore+.013f,.025f),.004f,aged,7);
            }
        }
        public void Door(float x,float z,float width,float height,float handleX,float handleDepth){
            float y0=.027f;
            foreach(int s in new[]{-1,1}){
                float a=x+s*(width*.5f+.027f);
                Upright(a,(height+y0)*.5f,z-.054f,.065f,height-y0,.128f,endgrain);
                Upright(a,(height+y0)*.5f,z-.123f,.044f,height-y0-.02f,.018f,cedar);
                H(a,.102f,z-.058f,.078f,.15f,.151f,iron);
                for(int j=0;j<2;j++)Screw(a,.245f+j*1.478f,z-.134f,.006f);
            }
            H(x,height+.036f,z-.066f,width+.159f,.079f,.153f,oak);
            H(x,height-.046f,z-.088f,width-.004f,.111f,.073f,endgrain);
            H(x,.051f,z-.11f,width+.014f,.018f,.235f,aged);
            // The pull is proud of the door, on two through-bolted returns.
            Upright(handleX,.946f,handleDepth+.04f,.07f,.407f,.029f,iron);
            foreach(float y in new[]{.836f,1.095f}){
                Pin(V(handleX,y,handleDepth+.034f),V(handleX,y,handleDepth-.038f),.014f,aged);
                Screw(handleX,y,handleDepth-.041f,.012f);
            }
            Pin(V(handleX,.824f,handleDepth-.033f),V(handleX,1.107f,handleDepth-.033f),.013f,gold,12);
            Screw(handleX,.782f,handleDepth+.023f,.013f);
        }
        public void Pipework(float x,float z,float bottom){
            // Casings, two lagged lines and a fall on the drain. All lines
            // return into wall collars and finish behind the fan face.
            float y=bottom+.45f;
            float face=z-.165f;
            foreach(float offset in new[]{-.026f,.022f}){
                var from=V(x-.359f,y+offset*1.45f,face);
                var elbow=V(x-.433f,y+offset*1.45f,face);
                var end=V(x-.433f,y+offset*1.45f,z-.032f);
                Pin(from,elbow,.011f,glaze);
                Pin(elbow,end,.011f,glaze);
            }
            Upright(x-.433f,y,z-.039f,.058f,.169f,.092f,zinc);
            Pin(V(x-.416f,bottom+.297f,z-.12f),V(x-.416f,bottom+.275f,z-.113f),.014f,zinc);
            Pin(V(x-.416f,bottom+.275f,z-.113f),V(x-.416f,-.019f,z-.113f),.011f,glaze);
            H(x-.416f,bottom+.287f,z-.148f,.105f,.028f,.081f,zinc);
            foreach(float dx in new[]{-.231f,.244f}){
                Upright(x+dx,bottom+.124f,z-.037f,.061f,.312f,.067f,iron);
                Screw(x+dx,bottom+.043f,z-.072f,.01f);
                Screw(x+dx,bottom+.227f,z-.072f,.01f);
            }
        }
        public void Build(string name){
            IslandDrive.Model(name,root,trim.Bake(name),T("Walkway fittings").GetComponent<MeshRenderer>().sharedMaterial);
        }
    }

    [MenuItem("Jeju/Loft/Seat the neighbouring houses")]
    public static void SeatLaneHouses(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=A+"Scenes/JejuCozyLoft.unity")throw new Exception("Expected the loft");
        original=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        root=original.Single(t=>t.name=="GuestHouseFixtures");
        if(root.Find("East lane brackets and folded zinc"))return;
        GardenHouseCarpentry();
        WorkshopCarpentry();
        StudioCarpentry();
        EditorSceneManager.MarkSceneDirty(scene);
    }
    static void RehangAC(Transform t,float x,float z,float bottom){
        var b=t.GetComponent<MeshRenderer>().bounds;
        t.position+=V(x-b.center.x,bottom-b.min.y,z+.014f-b.max.z);
        Record(t);
    }
    static void GardenHouseCarpentry(){
        const float wall=14.25f;
        var g=new Porch();
        // Remove the little twin roof over the entrance, old half-sills and
        // unsupported timber. Retain the original tiles and all side windows.
        var legacy=new Frontage("Inland_GardenHouse_RoofTile_Green",240);
        legacy.Cut(0,60,60);legacy.End();
        var house=new Frontage("LanesideGardenHouse",3190);
        house.Cut(1,108,12);
        house.Cut(3,204,24);
        house.Cut(4,432,60);
        // Both slatted leaves flank the same opening. Narrow them just
        // enough to clear the downpipe and the meter at the brick return.
        house.Map(4,0,84,p=>V(6.49f+(p.x-6.45f)*.825f,p.y+.105f,p.z+.022f));
        house.Map(4,84,84,p=>V(9.37f+(p.x-11.99f)*.825f,p.y+.105f,p.z+.022f));
        house.End();
        // Put the meter in the service bay rather than through a shutter.
        var meter=new Frontage("Inland_GardenHouse_MetalDark",600);
        meter.Shift(0,240,60,V(-.166f,0,-.043f));meter.End();
        var plumbing=new Frontage("Inland_GardenHouse_StainlessSteel",240);
        plumbing.Cut(0,0,60);
        plumbing.Shift(0,60,60,V(-.166f,0,-.043f));plumbing.End();
        g.Upright(6.105f,1.647f,14.183f,.059f,1.061f,.103f,g.aged);
        g.H(6.105f,.923f,14.192f,.335f,.426f,.117f,g.iron);
        g.H(6.105f,1.008f,14.036f,.237f,.086f,.02f,g.felt);
        for(int k=0;k<3;k++)g.H(6.105f,.849f-.032f*k,14.031f,.201f,.013f,.025f,g.zinc,.002f);

        var porch=new Frontage("GardenHousePorchJoinery",516);
        // The new lamp sits on the wall between the door and the glass.
        var lamp=V(.558f,0,.018f);
        porch.Cut(0,0,12);porch.Shift(0,12,24,lamp);
        porch.Cut(1,0,24);porch.Shift(1,24,12,lamp);
        porch.Shift(3,0,12,lamp);
        // Align box, spring flowers and supporting brackets as one assembly.
        var planter=V(.108f,-.041f,-.048f);
        porch.Shift(0,36,24,planter);porch.Shift(1,36,12,planter);
        porch.Shift(4,0,12,planter);porch.Shift(5,0,114,planter);
        porch.End();
        g.Upright(12.148f,1.708f,14.197f,.16f,.286f,.126f,g.endgrain);
        foreach(var side in new[]{-1,1})g.Upright(12.148f+side*.047f,1.707f,14.074f,.009f,.17f,.072f,g.aged,.002f);
        g.H(12.148f,1.821f,14.098f,.166f,.022f,.154f,g.zinc);
        g.H(12.148f,1.596f,14.091f,.096f,.012f,.085f,g.warm,.002f);
        // Recess the back edge of the sill and cap it in folded zinc.
        foreach(var win in new[]{V(7.928f,.855f,2.348f),V(11.044f,.855f,1.892f)}){
            g.H(win.x,.862f,14.111f,win.z+.012f,.024f,.134f,g.zinc);
            g.H(win.x,.848f,14.04f,win.z+.015f,.039f,.018f,g.iron);
        }
        g.Canopy(7.928f,wall,2.391f,2.59f,.611f,1.208f,g.zinc);
        foreach(float center in new[]{6.49f,9.37f}){
            foreach(int side in new[]{-1,1}){
                float x=center+side*.141f;
                g.Upright(x,1.528f,14.211f,.051f,1.093f,.091f,g.oak);
                foreach(float y in new[]{1.101f,1.953f}){
                    g.H(x,y,14.074f,.048f,.042f,.023f,g.iron);
                    g.Screw(x,y,14.062f,.006f);
                }
            }
            g.H(center,2.057f,14.187f,.379f,.043f,.137f,g.cedar);
            g.H(center,.995f,14.188f,.376f,.04f,.139f,g.cedar);
        }
        foreach(float x in new[]{7.298f,8.538f}){
            g.Upright(x,.603f,14.213f,.053f,.264f,.088f,g.iron);
            g.H(x,.656f,14.043f,.049f,.033f,.337f,g.iron);
            g.Strut(V(x,.504f,14.193f),V(x,.653f,13.883f),.024f,.026f,g.zinc);
            g.Screw(x,.489f,14.169f);
        }
        g.H(7.928f,.829f,13.817f,1.607f,.028f,.031f,g.cedar);
        foreach(float x in new[]{7.22f,8.636f}){
            g.Upright(x,.747f,13.814f,.038f,.151f,.022f,g.aged);
            g.Screw(x,.707f,13.801f,.006f);
        }
        // Mineral colours, few pale buds, no sharp specular dots behind glass.
        for(int i=0;i<17;i++){
            float x=7.232f+i*.087f;
            var leaf=V(x,.842f,13.879f+Mathf.Sin(i*2.31f)*.019f);
            var tip=leaf+V(.036f*Mathf.Sin(i*8),.091f+.064f*Mathf.Abs(Mathf.Cos(i*5)),.012f);
            g.Pin(leaf,tip,.004f,Porch.Ink(0x52643A,10),5);
            g.Strut(leaf,leaf+V(i%2==0?.045f:-.054f,.062f,-.039f),.026f,.009f,Porch.Ink(0x6C834B,130));
            if(i%3==1)g.Pin(tip,tip+V(0,.018f,-.007f),.017f,Porch.Ink(i%2==1?0xD8A38A:0xE4CB9E,130),7);
        }
        var plinth=new Frontage("Inland_GardenHouse_ConcreteTTP",960);
        plinth.Map(0,180,60,p=>V(12.86f+(p.x-12.587f)*1.09f,p.y-.101f,13.919f+(p.z-13.95f)*1.08f));
        plinth.Shift(0,240,240,V(-.054f,.146f,0));
        plinth.End();
        g.Door(12.854f,wall,1.012f,2.02f,12.506f,14.061f);
        g.Canopy(12.844f,wall,2.311f,1.451f,.68f,.552f,g.iron);
        RehangAC(T("LaneCondenser1"),9.60f,wall,.041f);
        g.Pipework(9.60f,wall,.041f);
        // The second streetlight stays aligned with the back of the walk.
        foreach(var name in new[]{"Inland_LampPole.001","Inland_LampArm.001","Inland_LampHousing.001","Inland_AlleyLight.001"}){
            var item=T(name);item.position+=V(1.163f,0,.051f);Record(item);
        }
        var shoe=V(10.363f,-.256f,12.083f);
        g.Pin(shoe,shoe+Vector3.up*.289f,.086f,g.iron,12);
        g.Pin(shoe+Vector3.up*.267f,shoe+Vector3.up*.302f,.093f,g.zinc,12);
        // Register the side wall privacy screen in a top and bottom channel.
        foreach(float y in new[]{.869f,1.90f})g.H(5.68f,y,18.769f,.244f,.048f,.932f,g.oak);
        foreach(float z in new[]{18.302f,19.224f})g.Upright(5.696f,1.384f,z,.208f,1.081f,.039f,g.endgrain);
        g.Build("East lane brackets and folded zinc");
    }
    static void WorkshopCarpentry(){
        const float wall=12.1f;
        var g=new Porch();
        // Move the pole, arm, lamp and diffuser together, leaving the step,
        // porch and the full sweep of the door unobstructed.
        Vector3 postDelta=V(-1.218f,0,-.053f);
        var post=new Frontage("Fittings 7 Mat_MetalDark",240,"WorkshopLantern");
        post.Shift(0,0,60,postDelta);post.End();
        foreach(var name in new[]{"Inland_LampArm","Inland_LampHousing","Inland_AlleyLight"}){
            var item=T(name);item.position+=postDelta;Record(item);
        }
        var foot=V(-5.418f,-.24f,11.377f);
        g.Pin(foot,foot+Vector3.up*.289f,.086f,g.iron,12);
        g.Pin(foot+Vector3.up*.267f,foot+Vector3.up*.302f,.093f,g.zinc,12);

        var old=new Frontage("Inland_CourtyardHouse_RoofTile_Dark",240);
        old.Cut(0,60,60);old.End();
        var pipe=new Frontage("Inland_CourtyardHouse_StainlessSteel",240);
        pipe.Cut(0,0,60);pipe.End();
        var work=new Frontage("LanesideStoneWorkshop",2772);
        work.Cut(1,48,12);
        work.Shift(2,384,156,V(-.155f,0,0));
        work.Shift(3,516,12,V(-.057f,0,0));
        work.End();

        g.Door(-4.046f,wall,.883f,1.897f,-4.331f,11.937f);
        g.Canopy(-4.06f,wall,2.156f,1.327f,.644f,.495f,g.aged);
        foreach(float y in new[]{.857f,2.031f}){
            g.H(-5.171f,y,11.934f,1.073f,.047f,.088f,g.endgrain);
            foreach(float x in new[]{-5.659f,-4.684f}){
                g.H(x,y,12.019f,.057f,.039f,.182f,g.iron);
                g.Screw(x,y,11.89f);
            }
        }
        // The valance hangs from a roller on a wall ledger. Both braces
        // terminate on framing outside the glass, including the short return.
        g.H(-8.282f,2.161f,12.049f,2.383f,.111f,.121f,g.oak);
        g.Pin(V(-9.478f,2.166f,11.982f),V(-7.097f,2.166f,11.982f),.047f,g.zinc,14);
        g.H(-8.282f,2.227f,12.023f,2.394f,.029f,.195f,g.zinc);
        foreach(float x in new[]{-9.437f,-7.18f}){
            g.Upright(x,1.994f,12.052f,.062f,.453f,.123f,g.iron);
            g.Screw(x,2.104f,11.986f);g.Screw(x,1.843f,11.986f);
        }
        g.Pin(V(-9.463f,2.009f,11.565f),V(-7.106f,2.009f,11.565f),.017f,g.aged);
        g.H(-9.835f,.93f,12.079f,.331f,.419f,.076f,g.zinc);
        g.H(-9.835f,1.011f,11.927f,.218f,.083f,.022f,g.felt);
        foreach(float y in new[]{1.251f,2.055f}){
            g.H(-9.835f,y,12.058f,.063f,.024f,.109f,g.aged);
        }
        RehangAC(T("LaneCondenser-1"),-6.89f,wall,.139f);
        g.Pipework(-6.89f,wall,.139f);
        // The exposed bench rests on stone shoes. Give its shade rafters
        // mechanical connections to the masonry rather than a butt joint.
        foreach(float z in new[]{13.075f,14.365f,15.655f}){
            g.Upright(-3.548f,2.229f,z,.073f,.444f,.104f,g.endgrain);
            foreach(float y in new[]{.572f,1.093f,2.291f})
                g.Pin(V(-3.531f,y,z),V(-3.438f,y,z),.017f,g.aged);
        }
        g.H(-3.537f,.404f,14.331f,.086f,.134f,1.915f,g.endgrain);
        foreach(float z in new[]{13.518f,15.106f})
            g.H(-3.394f,.452f,z,.384f,.04f,.256f,g.oak);
        g.Build("Workshop roller screen and porch");
    }

    static void StudioCarpentry(){
        var g=new Porch();
        const float wall=19.80f;
        var roof=new Frontage("Inland_Studio_RoofTile_Blue",240);
        roof.Cut(0,60,60);roof.End();
        var plumbing=new Frontage("Inland_Studio_StainlessSteel",240);
        plumbing.Cut(0,0,60);plumbing.End();
        var studio=new Frontage("LanesideClayStudio",480);
        studio.Shift(1,0,72,V(-.858f,0,0));
        studio.Shift(2,12,72,V(-.21f,0,0));
        studio.Shift(2,84,72,V(-1.273f,0,0));studio.End();
        var entry=T("Inland_Studio_WoodDark");
        var s=entry.localScale;s.x*=.887f;
        var centre=entry.GetComponent<MeshRenderer>().bounds.center;
        entry.localScale=s;
        entry.position+=V(-10.053f,centre.y,centre.z)-entry.GetComponent<MeshRenderer>().bounds.center;
        Record(entry);
        g.Door(-10.053f,wall,.789f,1.897f,-10.294f,19.668f);
        g.Canopy(-10.053f,wall,2.124f,1.183f,.591f,.426f,g.zinc);
        g.H(-13.291f,2.439f,19.767f,1.122f,.102f,.082f,g.endgrain);
        g.H(-13.291f,2.527f,19.727f,1.174f,.039f,.181f,g.oak);
        foreach(float x in new[]{-14.70f,-12.143f})foreach(float y in new[]{.39f,1.89f,2.729f}){
            g.H(x,y,19.764f,.077f,.029f,.107f,g.iron);
        }
        foreach(float y in new[]{1.26f,2.05f})g.H(-14.432f,y,19.76f,.064f,.029f,.106f,g.aged);
        g.H(-14.432f,1.01f,19.625f,.226f,.096f,.024f,g.iron);
        g.Build("Pottery studio rain fittings");
    }
 }
}
