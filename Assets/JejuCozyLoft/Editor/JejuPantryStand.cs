using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitPantryAppliances()
        {
            if(root.Find("KitchenSeasoningStand")) return false;
            var rack=New("KitchenSeasoningStand",V(5.176f,0,1.163f));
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
                for(int k=0;k<3;k++)
                {
                    int index=i*3+k;float x=(k-1)*.145f;
                    float body=index>3?.206f:.142f;
                    var contents=new[]{M("RidgeClayGlaze"),M("Cardboard"),M("Ivory"),M("CeramicGlaze"),M("Binding"),M("Mat_MetalBrass")};
                    float baseY=y+.025f;
                    Round("Seasoning jar",V(x,baseY+body/2,-.035f),.047f,body,contents[index]);
                    Round("Shoulder",V(x,baseY+body-.004f,-.035f),.044f,.015f,contents[index]);
                    Round("Cap",V(x,baseY+body+.008f,-.035f),index>3?.023f:.048f,.022f,dark);
                    Label(index,V(x,baseY+body*.51f,-.0826f),.076f,.043f);
                }
            }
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
            var collision=rack.gameObject.AddComponent<BoxCollider>();
            collision.center=V(0,.56f,0);collision.size=V(.545f,1.12f,.39f);
            return true;
        }
    }
}
