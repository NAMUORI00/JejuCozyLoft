using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    [MenuItem("Jeju/Loft/Seat the village shopfronts")]
    public static void FitShops(){
        var sc=SceneManager.GetActiveScene();
        if(sc.path!=A+"Scenes/JejuCozyLoft.unity")throw new Exception("Expected the loft");
        original=sc.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
        root=original.Single(t=>t.name=="GuestHouseFixtures");
        if(root.Find("Coffee mill and bay"))return;
        var cafe=T("CafeRoom");
        var grill=T("CharcoalDiningRoom");
        if((grill.position-V(-23.8f,1.24603f,36.4f)).magnitude>.003f)throw new Exception("Changed dining footprint");
        // Shift the end wall away from the lower garden's corner planter.
        // The pedestrian strip stays in place, as does the parked car.
        if(Mathf.Abs(cafe.position.x-20f)>.01f)throw new Exception("Review coffee shop lot");
        cafe.position+=V(-1.16f,0,.07f);Record(cafe);
        var grass=T("CafeLaneSedges").GetComponent<MeshFilter>();
        var blades=UnityEngine.Object.Instantiate(grass.sharedMesh);
        var pts=blades.vertices;
        if(pts.Length!=62280)throw new Exception("Update grass group stride");
        var blocked=new HashSet<int>();
        for(int j=0;j<pts.Length;j++){
            var q=cafe.InverseTransformPoint(grass.transform.TransformPoint(pts[j]));
            if(Mathf.Abs(q.x)<2.741f && q.z> -1.63f && q.z<1.643f)blocked.Add(j/5);
        }
        for(int s=0;s<blades.subMeshCount;s++){
            var q=blades.GetTriangles(s);
            var kept=new List<int>();
            for(int j=0;j<q.Length;j+=3){
                int key=q[j]/5;
                if(q[j+1]/5!=key||q[j+2]/5!=key)throw new Exception("Grass stride");
                if(!blocked.Contains(key))kept.AddRange(new[]{q[j],q[j+1],q[j+2]});
            }
            blades.SetTriangles(kept,s);
        }
        grass.sharedMesh=SaveBlockMesh(blades,"Seated_CoffeeSedges");
        AssetDatabase.SaveAssetIfDirty(grass.sharedMesh);Record(grass);
        DivideGardenPlots(grill);
        ShopStructure(cafe,false);
        ShopStructure(grill,true);
        EditorSceneManager.MarkSceneDirty(sc);
    }

    static void DivideGardenPlots(Transform grill){
        // All faces of cottage 17 including planters, sill boards, stair,
        // utility runs and solar array. Its old lot ran through the dining room.
        Vector3 delta=V(-4.77f,.245f,1.20f);
        var shape=new Frontage("WestInlandHomes",24540,"RidgeHome");
        shape.Shift(0,360,72,delta);
        shape.Shift(1,300,60,delta);
        shape.Shift(2,780,156,delta);
        shape.Shift(3,180,36,delta);
        shape.Shift(4,60,12,delta);
        shape.Shift(5,2100,420,delta);
        shape.Shift(6,2580,624,delta);
        shape.Shift(8,120,60,delta);
        shape.Shift(10,360,180,delta);
        shape.Shift(11,600,120,delta);
        shape.Shift(12,492,108,delta);
        shape.End();
        var leaves=new Frontage("Courtyard leaves W ridge",5688,"RidgeGarden");
        leaves.Shift(0,1656,306,delta);leaves.End();
        var porch=new Frontage("Village sills W ridge",18080,"RidgeSills");
        porch.Shift(0,4996,1516,delta);porch.End();

        var stone=T("DoldamCharcoalGrill");
        var foundation=new Frontage(stone.name,1416);
        // Retain the flues and drop the uneven remains of the old cantilever.
        foundation.Cut(0,12,12);foundation.Cut(1,0,2);foundation.Cut(7,0,2);
        foundation.Map(0,0,12,p=>p-Vector3.up*(p.y<.60f?.55f:.068f));
        foundation.End();
        var move=V(-21.42f,1.591f,37.82f)-grill.position;
        stone.position+=move;Record(stone);
        grill.position+=move;Record(grill);
    }

    static void ShopStructure(Transform t,bool meal){
        var shell=new Frontage(t.name,meal?6052:3704);
        var g=new Porch();
        var stone=Porch.Ink(0x635F59,70);
        float f=meal?-1:1, x=meal?4.2f:2.56f,z=meal?2.85f:1.475f;
        float door=meal?0:1.92f, radius=meal?.603f:.60f;
        void Map(int slot,int face,int count,Func<Vector3,Vector3> project){
            shell.Map(slot,face,count,p=>t.TransformPoint(project(t.InverseTransformPoint(p))));
        }
        void Move(int slot,int face,int count,float a,float b,float c){
            shell.Shift(slot,face,count,t.TransformVector(V(a,b,c)));
        }
        // Ceiling and floor terminate inside the thickness of the plaster.
        // The edge trim sits in front of both lintels, independent of view depth.
        Vector3 Inset(Vector3 p)=>V(p.x-Mathf.Sign(p.x)*.078f,p.y,p.z-Mathf.Sign(p.z)*.060f);
        Map(1,0,12,Inset);
        Map(meal?4:5,0,12,Inset);
        Map(2,0,12,p=>V(p.x-Mathf.Sign(p.x)*.021f,p.y,p.z));
        Map(2,meal?36:72,12,p=>V(p.x-Mathf.Sign(p.x)*.031f,p.y,p.z));
        if(!meal){
            // At the side bay only the jambs can reach the ends of the wall.
            Map(2,48,24,p=>V(p.x-Mathf.Sign(p.x)*.005f,p.y,p.z));
            Map(3,0,12,p=>V(p.x-.012f,p.y,p.z));
        }
        // Seat the skirting below the new sill rather than leaving the
        // floor's end grain exposed along a street-facing elevation.
        g.H(0,.159f,f*(z+.007f),x*2+.036f,.106f,.155f,g.endgrain);
        int rail=meal?3:4, bottom=meal?84:0;
        // Rebuild the knee wall as two independent bays with a full height doorway.
        shell.Cut(0,12,12);
        shell.Cut(rail,bottom,12);
        Map(rail,bottom+12,12,p=>V(p.x+Mathf.Sign(p.x)*.007f,p.y,p.z+f*.043f));
        float[] jambs=meal?new[]{-4.2f,-2.41f,-radius,radius,2.41f,4.2f}:new[]{-x,-1.28f,0f,door-radius,x};
        var panes=new ShopfrontPanes();
        for(int j=0;j<jambs.Length;j++){
            float a=jambs[j];
            // The restaurant lost one upright to the new centre entrance.
            int first=meal?12*j:12*(j+1);
            Map(3,first,12,p=>V(a+Mathf.Sign(p.x-(meal?-x+1.4f*j:-x+1.28f*j))*.044f,
                p.y<1f?.201f:p.y, f*(z+.019f)+Mathf.Sign(p.z-z*f)*.084f));
            g.Upright(a,1.345f,f*(z+.112f),.043f,2.236f,.024f,g.aged);
            if(j==0)continue;
            float left=jambs[j-1],w=a-left,m=(left+a)*.5f;
            bool opening=Mathf.Abs(m-door)<.04f;
            if(!opening){
                g.H(m,.353f,f*(z+.002f),w-.063f,.297f,.144f,stone,.008f);
                g.H(m,.527f,f*(z+.018f),w-.075f,.063f,.227f,g.iron);
                g.H(m,.572f,f*(z+.031f),w-.071f,.031f,.19f,g.cedar);
            }
            panes.Window(V(left+.021f,opening?.298f:.554f,(z+.02f)*f),V(a-.021f,2.464f,(z+.02f)*f),Vector3.forward*f);
            g.H(m,2.322f,f*(z+.018f),w-.077f,.049f,.104f,g.endgrain);
        }
        if(meal)shell.Cut(3,72,12);
        float wDoor=jambs[meal?3:4]-jambs[meal?2:3]-.112f;
        float centre=meal?door:door+.02f;
        foreach(int dir in new[]{-1,1}){
            g.Upright(centre+dir*(wDoor-.068f)*.5f,1.244f,f*(z+.019f),.068f,2.078f,.093f,g.cedar);
            g.H(centre+dir*(wDoor-.068f)*.5f,.788f,f*(z+.074f),.057f,.162f,.024f,g.aged);
        }
        g.H(centre,.309f,f*(z+.016f),wDoor-.105f,.21f,.092f,g.oak);
        g.H(centre,2.253f,f*(z+.016f),wDoor-.105f,.084f,.092f,g.oak);
        g.H(centre,1.012f,f*(z+.016f),wDoor-.105f,.054f,.086f,g.cedar);
        g.H(centre,.204f,f*(z+.087f),wDoor+.044f,.038f,.325f,g.zinc);
        float handle=centre+f*(wDoor*.5f-.04f);
        g.H(handle,1.225f,f*(z+.07f),.054f,.61f,.021f,g.iron);
        foreach(float y in new[]{1.025f,1.441f})g.Pin(V(handle,y,f*(z+.079f)),V(handle,y,f*(z+.159f)),.018f,g.aged);
        g.Pin(V(handle,.98f,f*(z+.153f)),V(handle,1.489f,f*(z+.153f)),.018f,g.gold);
        // Roof drip, boxed sign and awning are all carried by the masonry.
        float signW=meal?5.12f:2.80f, signH=meal?.54f:.46f;
        Move(meal?5:6,0,2,0,meal?.023f:0,f*(meal?.057f:.033f));
        g.H(0,meal?2.999f:2.976f,f*(z+.088f),signW+.063f,signH+.05f,.074f,g.aged);
        g.H(0,3.372f,f*(z+.112f),x*2+.25f,.054f,.041f,g.zinc);
        g.H(0,2.635f,f*(z+.461f),x*2+.134f,.086f,.031f,g.oak);
        g.H(0,2.593f,f*(z+.436f),x*2+.14f,.018f,.055f,g.aged);
        foreach(float a in jambs){
            g.Strut(V(a,2.417f,f*(z+.093f)),V(a,2.647f,f*(z+.417f)),.041f,.042f,g.zinc);
            g.H(a,2.625f,f*(z+.248f),.049f,.047f,.387f,g.iron);
        }
        if(meal)DiningFittings(g);
        else CafeFittings(g,panes,Move,Map);
        shell.End();
        string key=meal?"Samgyeop porch and embers":"Coffee mill and bay";
        g.Build(key);
        var kit=root.Find(key);
        kit.SetParent(t,false);Record(kit);
        var wx=UnityEngine.Object.FindObjectOfType<JejuTimeWeatherController>();
        var art=kit.GetComponent<MeshRenderer>();
        string shaderName="Coast/Shop plaster";
        var plaster=Shader.Find(shaderName);
        if(!plaster||ShaderUtil.ShaderHasError(plaster))throw new Exception("Lime wash missing");
        var wall=t.GetComponent<MeshRenderer>();
        var mats=wall.sharedMaterials;
        var newWall=new Material(plaster){name=meal?"Dining room wash":"Cafe wash",mainTexture=mats[2].mainTexture,color=mats[2].color};
        newWall.SetVector("_Bay",new Vector4(x,z,f,meal?1:0));
        mats[2]=IslandDrive.Save(newWall,F+newWall.name+".mat");
        wall.sharedMaterials=mats;Record(wall);
        var dry=AssetDatabase.LoadAssetAtPath<Material>(F+"Sheltered shop fittings.mat");
        if(!dry){
            dry=new Material(art.sharedMaterial){name="Sheltered shop fittings"};
            dry.SetFloat("_Inside",1);
            dry=IslandDrive.Save(dry,F+"Sheltered shop fittings.mat");
        }
        art.sharedMaterial=dry;Record(art);
        wx.villageSurfaces=wx.villageSurfaces.Concat(new[]{mats[2],dry}).Distinct().ToArray();
        Sync(wx);
        panes.Seat(t,meal?"Dining gallery panes":"Coffee bay panes");
    }

    sealed class ShopfrontPanes{
        readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();
        readonly List<Vector2> u=new List<Vector2>();
        readonly List<int> tris=new List<int>();
        public void Window(Vector3 a,Vector3 b,Vector3 normal){
            int s=v.Count;
            v.Add(a);v.Add(V(b.x,a.y,b.z));v.Add(b);v.Add(V(a.x,b.y,a.z));
            u.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
            for(int i=0;i<4;i++)n.Add(normal);
            tris.AddRange(new[]{s,s+1,s+2,s+2,s+3,s});
        }
        public void Seat(Transform t,string key){
            var m=new Mesh{name=key};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,u);m.SetTriangles(tris,0);
            var mat=AssetDatabase.LoadAssetAtPath<Material>(F+"Clear shop glass.mat");
            if(!mat){
                var shader=Shader.Find("Coast/Shopfront glass");
                if(!shader || ShaderUtil.ShaderHasError(shader))throw new Exception("Glazing shader unavailable");
                mat=IslandDrive.Save(new Material(shader){name="Clear shop glass"},F+"Clear shop glass.mat");
            }
            var go=IslandDrive.Model(key,t,IslandDrive.Save(m,F+key+".asset"),mat);
            var r=go.GetComponent<MeshRenderer>();
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;Record(r);
        }
    }

    static void CafeFittings(Porch g,ShopfrontPanes panes,
        Action<int,int,int,float,float,float> shift,Action<int,int,int,Func<Vector3,Vector3>> map){
        shift(6,2,2,-.037f,0,0);
        g.H(-2.585f,2.73f,0,.059f,.426f,2.162f,g.aged);
        g.H(-2.598f,.702f,0,.234f,.077f,2.582f,g.zinc);
        g.H(-2.557f,2.462f,0,.146f,.073f,2.49f,g.endgrain);
        for(int i=-1;i<=1;i++){
            g.Upright(-2.551f,1.573f,i*1.185f,.101f,1.779f,.063f,g.endgrain);
            g.Upright(-2.611f,1.574f,i*1.185f,.024f,1.751f,.04f,g.aged);
        }
        panes.Window(V(-2.537f,.716f,-1.19f),V(-2.537f,2.448f,1.19f),Vector3.left);
        // Leave an actual aisle between the counter and the street door.
        Vector3 Shorten(Vector3 p)=>V(-.288f+(p.x+.36f)*.614f,p.y,p.z-.049f);
        map(3,72,12,Shorten);
        map(1,12,12,Shorten);
        for(int side=0;side<2;side++){
            float tx=-1.73f+side*1.017f;
            int cap=48+216*side,post=48+96*side;
            float dx=tx-(side==0?-1.64f:-.49f);
            map(1,cap,192,p=>V(tx+(p.x-(side==0?-1.64f:-.49f))*.836f,p.y,p.z-.009f));
            shift(4,post,24,dx,0,-.009f);
            shift(4,post+72,24,dx,0,-.009f);
            shift(9,side*216,216,dx,0,-.009f);
            // Visible support for the socket, wiring and ceramic shade.
            g.Pin(V(tx,3.175f,.631f),V(tx,3.227f,.631f),.074f,g.iron,14);
            g.Pin(V(tx,2.509f,.631f),V(tx,2.592f,.631f),.037f,g.aged,12);
            g.Pin(V(tx,2.395f,.631f),V(tx,2.413f,.631f),.087f,g.warm,14);
            g.Pin(V(tx,.197f,.631f),V(tx,.238f,.631f),.193f,g.iron,16);
            for(int seat=0;seat<2;seat++){
                float dz=seat==0?.048f:-.109f;
                shift(1,cap+192+12*seat,12,dx,0,dz);
                shift(4,post+24+24*seat,24,dx,0,dz);
            }
            // Hand-thrown tumblers, saucers and a small folded linen.
            g.H(tx+.024f,.865f,.734f,.273f,.007f,.143f,Porch.Ink(0xA8926A,160),.001f);
            g.Pin(V(tx-.023f,.864f,.695f),V(tx-.023f,.879f,.695f),.083f,g.glaze,14);
            g.Pin(V(tx-.023f,.879f,.695f),V(tx-.023f,.966f,.695f),.044f,g.glaze,12);
            g.Pin(V(tx-.023f,.966f,.695f),V(tx-.023f,.969f,.695f),.036f,g.endgrain,12);
        }
        // Timber undercounter panels sit on a recessed toe-kick.
        for(int i=0;i<12;i++)g.Upright(-.196f+i*.131f,.645f,.01f,.109f,.746f,.032f,i%3==1?g.aged:g.oak);
        g.H(.525f,.246f,-.019f,1.56f,.079f,.035f,g.iron);
        g.H(.524f,1.036f,.003f,1.605f,.036f,.042f,g.aged);
        // The old blank appliance is now the body of an espresso machine.
        shift(8,0,12,-.745f,.006f,-.044f);
        g.H(.856f,1.142f,-.02f,.53f,.043f,.151f,g.iron);
        g.H(.856f,1.302f,-.052f,.453f,.202f,.03f,g.felt);
        g.H(.856f,1.456f,-.049f,.528f,.099f,.074f,g.aged);
        for(int k=0;k<2;k++){
            float x=.735f+k*.221f;
            g.Pin(V(x,1.348f,-.021f),V(x,1.412f,-.021f),.049f,g.zinc);
            g.Pin(V(x,1.377f,.005f),V(x-.027f,1.377f,.113f),.012f,g.iron);
            g.Pin(V(x,1.16f,.006f),V(x,1.239f,.006f),.044f,g.glaze);
            g.Pin(V(x,1.457f,-.018f),V(x,1.457f,.002f),.013f,g.warm);
        }
        g.H(.847f,1.522f,-.235f,.526f,.035f,.359f,g.iron);
        g.Pin(V(1.206f,1.109f,-.226f),V(1.206f,1.418f,-.226f),.064f,g.zinc,12);
        g.Pin(V(1.206f,1.382f,-.226f),V(1.206f,1.543f,-.226f),.088f,g.endgrain,12);
        g.Pin(V(1.206f,1.54f,-.226f),V(1.206f,1.564f,-.226f),.1f,g.iron,12);
        // Glazed pastry case, two racks and a few buns.
        g.H(.125f,1.146f,-.184f,.711f,.078f,.371f,g.cedar);
        foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
            g.Upright(.125f+sx*.33f,1.362f,-.184f+sz*.16f,.025f,.393f,.025f,g.aged);
        g.H(.125f,1.562f,-.184f,.708f,.022f,.368f,g.oak);
        g.H(.125f,1.536f,-.064f,.652f,.019f,.034f,g.warm);
        panes.Window(V(-.203f,1.17f,-.024f),V(.452f,1.553f,-.024f),Vector3.forward);
        for(int row=0;row<2;row++){
            g.H(.125f,1.195f+row*.173f,-.177f,.64f,.023f,.293f,g.glaze);
            for(int k=0;k<3+row;k++){
                float x=.125f+(k-1-row*.5f)*.154f,y=1.206f+row*.173f;
                g.Pin(V(x,y,-.176f),V(x,y+.073f,-.176f),.063f,Porch.Ink(row==1?0xA86B3D:0x6C4530,160));
                g.Pin(V(x,y+.073f,-.176f),V(x,y+.091f,-.176f),.045f,Porch.Ink(0xD7A567,160));
            }
        }
        for(int i=0;i<2;i++){
            float y=1.67f+.43f*i;
            foreach(float x in new[]{-1.15f,.619f,2.065f}){
                g.Upright(x,y-.09f,-1.392f,.037f,.209f,.041f,g.iron);
                g.H(x,y-.038f,-1.29f,.041f,.039f,.217f,g.iron);
                g.Strut(V(x,y-.174f,-1.376f),V(x,y-.046f,-1.201f),.019f,.022f,g.aged);
            }
            // Soft task light on the underside of the back shelves.
            g.H(.48f,y-.034f,-1.164f,3.446f,.024f,.028f,g.warm);
            foreach(float x in new[]{-.61f,-.30f,.03f,.38f,1.38f}){
                g.Pin(V(x,y+.145f,-1.25f),V(x,y+.149f,-1.25f),.045f,g.oak);
                g.Pin(V(x+.039f,y+.062f,-1.25f),V(x+.09f,y+.062f,-1.25f),.008f,g.glaze,8);
                g.Pin(V(x+.039f,y+.115f,-1.25f),V(x+.09f,y+.115f,-1.25f),.008f,g.glaze,8);
                g.Pin(V(x+.084f,y+.063f,-1.25f),V(x+.084f,y+.115f,-1.25f),.008f,g.glaze,8);
            }
            foreach(float x in new[]{-.961f,.773f,.953f,1.841f}){
                var c=i==0?g.felt:g.cedar;
                g.Pin(V(x,y+.019f,-1.272f),V(x,y+.238f,-1.272f),.08f,c,12);
                g.Pin(V(x,y+.222f,-1.272f),V(x,y+.257f,-1.272f),.083f,g.aged,12);
                g.Pin(V(x,y+.078f,-1.272f),V(x,y+.155f,-1.272f),.0815f,g.glaze,12);
            }
        }
        // Wall-mounted rack for the filters and the next batch of coffee.
        g.H(2.349f,1.377f,-.29f,.246f,.051f,1.189f,g.oak);
        g.H(2.402f,1.724f,-.29f,.118f,.052f,1.167f,g.cedar);
        for(int j=0;j<4;j++){
            float z=-.733f+j*.268f;
            g.Pin(V(2.316f,1.39f,z),V(2.316f,1.613f,z),.082f,j%2==1?g.felt:g.glaze,12);
            g.Pin(V(2.316f,1.604f,z),V(2.316f,1.637f,z),.087f,g.cedar,12);
        }
        foreach(float z in new[]{.182f,-.738f}){
            g.Upright(2.421f,1.457f,z,.071f,.656f,.046f,g.endgrain);
            g.Strut(V(2.422f,1.142f,z),V(2.263f,1.367f,z),.031f,.039f,g.aged);
        }
        g.H(1.885f,.083f,1.738f,1.437f,.182f,.468f,Porch.Ink(0x716F68,70));
        g.H(1.899f,.153f,1.79f,1.388f,.049f,.409f,g.zinc);
    }

    static void DiningFittings(Porch g){
        var basalt=Porch.Ink(0x514E4B,70);
        var granite=Porch.Ink(0x8C877B,70);
        // Take the difference in elevation in seven risers, keeping the
        // foot of the flight on the property side of the upper pavement.
        const float front=-3.868f;
        g.H(0,-.398f,-3.356f,2.19f,1.076f,1.024f,basalt,.009f);
        g.H(0,.142f,-3.397f,2.202f,.067f,.958f,granite);
        g.H(0,.181f,-3.334f,1.059f,.015f,.538f,g.felt);
        for(int i=0;i<6;i++){
            float z=front-(i+.5f)*.295f,y=.167f-(i+1)*.17f;
            g.H(0,y-.668f,z,2.17f+.011f*i,1.297f,.321f,basalt,.006f);
            g.H(0,y-.029f,z-.018f,2.184f+.011f*i,.061f,.331f,granite,.006f);
            g.H(0,y+.002f,z-.127f,2.109f,.006f,.022f,g.zinc,.001f);
        }
        foreach(int side in new[]{-1,1}){
            float a=side*.997f;
            for(int j=0;j<4;j++){
                float z=j==0?-3.021f:j==1?front+.077f:j==2?front-.832f:front-1.642f;
                float start=j<2?.161f:j==2?-.356f:-.868f;
                float top=j<2?1.074f:j==2?.571f:.103f;
                g.Upright(a,(start+top)*.5f,z,.039f,top-start,.042f,g.iron);
                g.H(a,start+.034f,z,.118f,.036f,.125f,g.aged);
            }
            for(int j=0;j<3;j++){
                float y=1.067f-j*.332f;
                g.H(a,y,-3.419f,.047f,.052f,.846f,j==0?g.cedar:g.iron,.006f);
                g.Strut(V(a,y,-3.808f),V(a,y-1.007f,front-1.718f),.054f,.055f,j==0?g.cedar:g.iron,.009f);
            }
            // Two shallow wall lanterns, no additional realtime lights.
            float bx=side*2.914f;
            g.H(bx,2.982f,-2.955f,.228f,.379f,.093f,g.endgrain);
            g.H(bx,2.983f,-3.051f,.162f,.264f,.119f,g.warm);
            g.H(bx,3.128f,-3.049f,.227f,.045f,.215f,g.iron);
            g.H(bx,2.842f,-3.044f,.211f,.038f,.19f,g.iron);
            g.H(bx,2.981f,-3.113f,.175f,.026f,.012f,g.aged);
        }
        foreach(float left in new[]{-2.95f,-.99f,1.1f,2.99f}){
            g.Pin(V(left,.195f,-1.23f),V(left,.244f,-1.23f),.196f,g.iron,14);
            g.Pin(V(left,3.175f,-1.23f),V(left,3.229f,-1.23f),.134f,g.zinc,14);
            g.Pin(V(left,1.985f,-1.23f),V(left,2.006f,-1.23f),.132f,g.warm,14);
            for(int i=-1;i<=1;i+=2){
                float x=left+i*.237f,z=-1.23f+i*.126f;
                g.Pin(V(x,.858f,z),V(x,.881f,z),.085f,g.glaze,12);
                g.Pin(V(x,.881f,z),V(x,.908f,z),.066f,i==1?g.aged:g.felt,12);
                g.Pin(V(x,.858f,z-i*.263f),V(x,.957f,z-i*.263f),.039f,g.zinc);
            }
        }
        // Low warm timber wainscot, utensils and a pass shelf behind the tables.
        g.H(0,1.199f,1.937f,6.664f,.063f,.736f,g.oak);
        g.H(0,.564f,1.593f,6.542f,.058f,.051f,g.aged);
        g.H(0,1.066f,1.586f,6.54f,.043f,.061f,g.endgrain);
        g.H(0,2.233f,2.579f,6.624f,.114f,.466f,g.cedar);
        g.H(0,2.149f,2.425f,6.514f,.051f,.064f,g.warm);
        for(int i=-4;i<=4;i++){
            float x=i*.732f;
            g.Upright(x,.672f,1.572f,.043f,.914f,.037f,g.cedar);
            g.Upright(x,2.41f,2.732f,.072f,1.557f,.109f,g.endgrain);
            g.Pin(V(x,1.217f,1.905f),V(x,1.374f,1.905f),.097f,g.zinc,12);
            for(int j=0;j<3;j++){
                float a=x+.108f*j-.108f;
                g.Pin(V(a,2.28f,2.5f),V(a,2.512f,2.5f),.047f,g.felt);
                g.Pin(V(a,2.511f,2.5f),V(a,2.596f,2.5f),.019f,g.aged);
            }
        }
    }
 }
}
