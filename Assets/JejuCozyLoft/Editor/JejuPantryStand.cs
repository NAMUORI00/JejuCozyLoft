using System.Linq;
using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        // Each profile is built around a real shelf pack. Front artwork follows the curved wall.
        static void StockSeasoningTrays(Transform rack)
        {
            var printed=Surface("RetailSeasoningLabels",Color.white,.34f,0,"PantryPackaging");
            void Package(int cell, Vector3 p, float yaw, float w, float d, float h, float exponent,
                Vector2[] rings, int[] bands)
            {
                var rotation=Quaternion.Euler(0,yaw,0);
                Vector3 Point(float u,float y,float radius)
                {
                    float angle=u*2*Mathf.PI;
                    float x=-Mathf.Sin(angle),z=Mathf.Cos(angle);
                    return p+rotation*V(Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),exponent)*radius*w*.5f,y*h,
                        Mathf.Sign(z)*Mathf.Pow(Mathf.Abs(z),exponent)*radius*d*.5f);
                }
                for(int i=0;i<bands.Length;i++)
                {
                    var bottom=rings[i];var top=rings[i+1];int swatch=bands[i];
                    var shell=CampSurface(32,1,(u,v)=>Point(u,Mathf.Lerp(bottom.x,top.x,v),Mathf.Lerp(bottom.y,top.y,v)));
                    shell.uv=shell.uv.Select(uv=>swatch<0 ?
                        new Vector2((cell%2+.01f+.98f*uv.x)*.5f,1-(cell/2+.99f-.98f*uv.y)*.25f) :
                        new Vector2((swatch*96+48)/1024f,.12f)).ToArray();
                    CampPart(rack,"Package",shell,printed);
                }
            }
            // A value pair is normalized height and radius. Zero-radius ends close each container.
            Vector2 P(float height,float radius)=>new Vector2(height,radius);
            var tub=new[]{P(0,0),P(0,.77f),P(.035f,.81f),P(.73f,.91f),P(.74f,1),P(.95f,.98f),P(1,.94f),P(1,0)};
            var squeeze=new[]{P(0,0),P(0,.66f),P(.055f,.84f),P(.12f,.89f),P(.52f,1),P(.75f,.64f),
                P(.79f,.63f),P(.80f,.72f),P(.95f,.76f),P(1,.65f),P(1,0)};
            const float lower=.129f, upper=.486f;
            Package(2,V(-.114f,lower,-.044f),-7,.140f,.095f,.129f,.25f,tub,new[]{4,4,-1,4,4,4,4});
            Package(3,V(.088f,lower,-.018f),6,.140f,.095f,.129f,.25f,tub,new[]{5,5,-1,5,5,5,5});
            var soy=new[]{P(0,0),P(0,.83f),P(.025f,1),P(.095f,1),P(.51f,1),P(.75f,.97f),P(.81f,.92f),
                P(.86f,.71f),P(.90f,.44f),P(.916f,.43f),P(.925f,.52f),P(.985f,.52f),P(1,.46f),P(1,0)};
            Package(0,V(-.15f,upper,.018f),-5,.082f,.082f,.267f,.95f,soy,new[]{0,0,0,-1,0,0,0,0,7,1,1,1,1});
            Package(4,V(-.022f,upper,.060f),3,.075f,.052f,.178f,.78f,squeeze,new[]{4,4,4,-1,4,4,4,4,4,4});
            Package(5,V(.132f,upper,.047f),-8,.075f,.052f,.178f,.78f,squeeze,new[]{8,8,8,-1,8,8,4,4,4,4});
            var shaker=new[]{P(0,0),P(0,.81f),P(.03f,.95f),P(.12f,1),P(.75f,1),P(.80f,.88f),
                P(.85f,.73f),P(.86f,.93f),P(.98f,.93f),P(1,.85f),P(1,0)};
            Package(1,V(.050f,upper,-.067f),4,.042f,.041f,.106f,.76f,shaker,new[]{7,7,2,-1,2,7,3,3,3,3});
        }

        static bool FitPantryAppliances()
        {
            var stand=root.Find("KitchenSeasoningStand");
            if (stand && UnityEditor.AssetDatabase.GetAssetPath(stand.GetComponent<MeshFilter>().sharedMesh)==F+"Village_StockedPantryShelves.asset") return false;
            if (!stand) stand=New("KitchenSeasoningStand",V(5.176f,0,1.163f));
            var rack=New("StockedPantryShelves",stand.position);
            var oak=M("Mat_WalnutVeneer");var metal=M("SpringSatinAlloy");
            var dark=M("Mat_MetalDark");var ivory=M("Enamel");
            var atlas=Surface("PantryPrintedLabels",Color.white,.17f,0,"PantryLabels");
            void Box(string name,Vector3 p,Vector3 scale,Material m)=>Detail(rack,name,p,scale,m);
            void Round(string name,Vector3 p,float r,float h,Material m)=>
                Detail(rack,name,p,V(2*r,h*.5f,2*r),m,PrimitiveType.Cylinder);
            void Label(int cell,Vector3 p,float w,float h)
            {
                var mesh=CampSurface(1,1,(u,v)=>p+V((u-.5f)*w,(v-.5f)*h,0),true);
                var uv=mesh.uv;
                for(int i=0;i<uv.Length;i++)
                    uv[i]=cell==6?new Vector2(uv[i].x,uv[i].y*.247f):
                        new Vector2((cell%2+uv[i].x*.99f+.005f)*.5f,1-(cell/2+1-uv[i].y*.98f-.01f)*.25f);
                mesh.uv=uv;CampPart(rack,"Face",mesh,atlas);
            }
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
            {
                Box("Leg",V(x*.256f,.414f,z*.178f),V(.021f,.816f,.021f),dark);
                Round("Leveling foot",V(x*.256f,.009f,z*.178f),.017f,.018f,dark);
            }
            for(int i=0;i<3;i++)
            {
                float y=.104f+i*.357f;
                Box("Oak shelf",V(0,y,0),V(.544f,.022f,.383f),oak);
                if(i==2) continue;
                Box("Tray",V(0,y+.018f,-.012f),V(.479f,.014f,.296f),ivory);
                foreach(int s in new[]{-1,1})
                {
                    Box("Raised tray edge",V(s*.236f,y+.045f,-.011f),V(.008f,.053f,.302f),ivory);
                    Box("Tray rail",V(0,y+.040f,s*.147f-.011f),V(.471f,.030f,.007f),ivory);
                }
            }
            StockSeasoningTrays(rack);
            const float top=.829f;
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                Round("Appliance foot",V(x*.173f,top+.007f,z*.116f),.016f,.014f,dark);
            Box("Microwave cabinet",V(0,top+.151f,0),V(.469f,.274f,.325f),ivory);
            Box("Door gasket",V(-.041f,top+.152f,-.167f),V(.365f,.244f,.012f),dark);
            Label(6,V(-.051f,top+.151f,-.174f),.303f,.171f);
            for(int s=-1;s<=1;s+=2) CampTube(rack,V(.099f,top+.151f+s*.080f,-.173f),V(.099f,top+.151f+s*.080f,-.193f),.007f,metal);
            CampTube(rack,V(.099f,top+.067f,-.194f),V(.099f,top+.235f,-.194f),.009f,metal);
            Box("Control bezel",V(.184f,top+.152f,-.165f),V(.073f,.240f,.006f),ivory);
            foreach(float y in new[]{.106f,.192f})
            {
                CampTube(rack,V(.183f,top+y,-.170f),V(.183f,top+y,-.184f),.023f,dark);
                Box("Dial index",V(.184f,top+y+.012f,-.1845f),V(.0025f,.009f,.001f),ivory);
            }
            for(int j=0;j<9;j++) Box("Exhaust slot",V(.146f,top+.2883f,-.055f+j*.012f),V(.094f,.001f,.0035f),dark);
            BakeDetailGroup(rack);
            var filter=stand.GetComponent<MeshFilter>();
            if (!filter) filter=stand.gameObject.AddComponent<MeshFilter>();
            var renderer=stand.GetComponent<MeshRenderer>();
            if (!renderer) renderer=stand.gameObject.AddComponent<MeshRenderer>();
            filter.sharedMesh=rack.GetComponent<MeshFilter>().sharedMesh;
            renderer.sharedMaterials=rack.GetComponent<MeshRenderer>().sharedMaterials;
            Record(filter);Record(renderer);Object.DestroyImmediate(rack.gameObject);
            var collision=stand.GetComponent<BoxCollider>();
            if (!collision) collision=stand.gameObject.AddComponent<BoxCollider>();
            collision.center=V(0,.56f,0);collision.size=V(.545f,1.12f,.39f);
            return true;
        }
    }
}
