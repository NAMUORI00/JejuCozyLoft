using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using Trim=JejuWaterfront.Trim;
using O=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    public static void FitKitchenGardens(){
        var s=SceneManager.GetActiveScene();
        if(s.path!=A+"Scenes/JejuCozyLoft.unity")throw new Exception("Garden site");
        if(GameObject.Find("Field walls and winter greens"))return;
        original=s.GetRootGameObjects().SelectMany(v=>v.GetComponentsInChildren<Transform>(true)).ToArray();
        root=original.First(x=>x.name=="GuestHouseFixtures");
        new Croft().Restore(O.FindObjectOfType<JejuTimeWeatherController>());
        EditorSceneManager.MarkSceneDirty(s);
    }
    // Each parcel follows the terrain. Posts and soil touch the measured slope,
    // while the ridge and the small door are kept straight between the end hoops.
    sealed partial class Croft
    {
        readonly Vector3 up=Vector3.up;
        readonly GroundPatch hill=new GroundPatch(T("Jeju_Hillside_Terrain"));
        Transform parent;
        Material farm;
        Trim batch;
        System.Random random=new System.Random(85417);
        float R(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)random.NextDouble());
        static Color32 Dye(int hex,int type=1,float k=1f){
            Color tint=new Color(((hex>>16)&255)/255f,((hex>>8)&255)/255f,(hex&255)/255f).linear;
            tint*=k;tint.a=type/16f;return tint;
        }
        sealed class Plot {
            public Vector3 centre,x,z;
            public float b,l,fall,sill,start,rise,low,crown;
            public bool small;
            public int number;
            public Vector3 P(float u,float y,float v)=>centre+x*u+z*v+Vector3.up*(y+fall*v);
            public Vector3 Local(Vector3 p){
                Vector3 a=p-centre;
                return V(Vector3.Dot(a,x),a.y,Vector3.Dot(a,z));
            }
            public bool Hits(Vector3 p,float margin=0){
                var a=Local(p);
                return Abs(a.x)<b+margin&&Abs(a.z)<l+margin;
            }
            public Plot(Croft owner,int id,float east,float north,float angle,float radius,float length){
                number=id;small=id==2;
                centre=owner.Sample(V(east,0,north));
                b=radius;l=length;
                x=Quaternion.Euler(0,angle,0)*Vector3.right;
                z=Quaternion.Euler(0,angle,0)*Vector3.forward;
                fall=(owner.Sample(centre+length*z).y-owner.Sample(centre-length*z).y)/(2*length);
                low=20;float top=-20;
                for(int k=0;k<5;k++)for(int j=0;j<9;j++){
                    Vector3 p=P(b*(k-2)*.5f,0,l*(j-4)*.25f);
                    float relief=owner.Sample(p).y-p.y;
                    top=Max(top,relief);low=Min(low,relief);
                }
                low-=.09f;start=top+.042f;sill=start+(small?.224f:.379f);
                rise=small?.42f:1.21f+.036f*(id%3);
                crown=small?.614f:.847f+.05f*(id%4);
            }
        }
        Plot[] plots;
        Vector3 Sample(Vector3 p){
            float y=hill.Height(p.x,p.z,-50);
            if(y< -18)throw new Exception("No garden surface "+p);
            return V(p.x,y,p.z);
        }
        void Begin(){batch=new Trim();}
        void Save(string name,bool cast=true){
            if(batch.v.Count==0)throw new Exception(name);
            var obj=IslandDrive.Model(name,parent,batch.Bake(name),farm);
            obj.GetComponent<Renderer>().shadowCastingMode=cast?ShadowCastingMode.On:ShadowCastingMode.Off;
            Debug.Log("CROFT "+name+" tris="+batch.ix.Count/3);
        }
        void SiteMaterials(JejuTimeWeatherController wx){
            var shader=Shader.Find("Jeju/Farmstead");
            if(!shader||!shader.isSupported||ShaderUtil.ShaderHasError(shader))throw new Exception("Farm film shader");
            var m=new Material(shader){name="Breeze through the cuttings"};
            var src=M("Street joinery");
            foreach(string key in new[]{"_Stone","_Wood","_Lime","_LaneDaylight"}){
                if(!src||!src.GetTexture(key))throw new Exception("Missing texture "+key);
                m.SetTexture(key,src.GetTexture(key));
            }
            m.SetTexture("_Forest",wx.ridgeTop.GetTexture("_ForestCanopy"));
            m.SetTexture("_Earth",wx.ridgeTop.GetTexture("_FieldEarth"));
            farm=IslandDrive.Save(m,F+m.name+".mat");
            wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Concat(new[]{farm}).Distinct().ToArray();
            wx.villageSurfaces=wx.villageSurfaces.Concat(new[]{farm}).Distinct().ToArray();
            Sync(wx);
        }

        // Recover whole connected components from the material batches. Only the
        // obsolete hoops, orchard and foliage which crossed the new walls are retired.
        int Retire(string name,Func<Bounds,int,bool> pick){
            Transform t=T(name);
            var filter=t.GetComponent<MeshFilter>();var src=filter.sharedMesh;
            if(src.subMeshCount!=1)throw new Exception("Parts of "+t.name);
            var tr=src.triangles;
            var v=src.vertices;
            var map=Enumerable.Range(0,v.Length).ToArray();
            int Find(int j){int k=j;while(map[k]!=k)k=map[k];while(j!=k){int q=map[j];map[j]=k;j=q;}return k;}
            var weld=new Dictionary<Vector3,int>();
            for(int i=0;i<v.Length;i++){
                if(weld.TryGetValue(v[i],out int p))map[i]=p;else weld.Add(v[i],i);
            }
            for(int i=0;i<tr.Length;i+=3){
                int a=Find(tr[i]);
                map[Find(tr[i+1])]=a;
                map[Find(tr[i+2])]=a;
            }
            var keep=new List<int>();int removed=0;
            foreach(var group in Enumerable.Range(0,tr.Length/3).GroupBy(j=>Find(tr[j*3]))){
                var face=group.SelectMany(j=>new int[]{tr[3*j],tr[3*j+1],tr[3*j+2]}).ToArray();
                var b=new Bounds(t.TransformPoint(v[face[0]]),Vector3.zero);
                foreach(int j in face)b.Encapsulate(t.TransformPoint(v[j]));
                if(pick(b,face.Length/3))removed++;else keep.AddRange(face);
            }
            if(removed==0)return 0;
            if(keep.Count==0){
                var rr=t.GetComponent<MeshRenderer>();rr.enabled=false;Record(rr);
            }else{
                var m=O.Instantiate(src);m.name="Garden clearance "+name;m.triangles=keep.ToArray();
                var final=IslandDrive.Save(m,F+m.name+".asset");
                filter.sharedMesh=final;Record(filter);
                foreach(var c in t.GetComponents<MeshCollider>())if(c.sharedMesh==src){c.sharedMesh=final;Record(c);}
            }
            return removed;
        }
        void Prepare(){
            plots=new[]{
                new Plot(this,2,7.18f,-30.955f,103,.855f,1.74f),
                new Plot(this,7,-37.68f,-23.10f,10,1.378f,2.31f),
                new Plot(this,9,38.746f,-21.64f,-19,1.353f,2.172f),
                new Plot(this,11,-35.244f,-14.125f,12,1.296f,2.18f)
            };
            var old=new List<Vector3>();
            foreach(var g in plots){
                var renderer=T("JejuGreenhouse_"+g.number).GetComponent<MeshRenderer>();
                old.Add(renderer.bounds.center);renderer.enabled=false;Record(renderer);
            }
            bool OldRow(Bounds b)=>b.center.x< -29&&b.center.x> -39&&b.center.z< -20&&b.center.z> -30;
            int hoops=Retire("Vista_Kit_MetalDark",(b,k)=>k==52&&old.Any(q=>(q-b.center).sqrMagnitude<7.34f));
            int fruit=Retire("Vista_Kit_OrangeAccent",(b,k)=>k==20&&OldRow(b));
            int bark=Retire("Vista_Kit_WoodDark",(b,k)=>k==20&&OldRow(b));
            int crowns=Retire("Vista_Kit_FoliageGreen",(b,k)=>k==80&&OldRow(b));
            Debug.Log("CROFT PARTS "+hoops+" ties "+fruit+" fruit "+bark+" stems "+crowns+" crowns");
            if(hoops!=24||fruit!=40||bark!=6||crowns!=3)throw new Exception("Parcel geometry");
            bool Near(Bounds b){
                float margin=Min(1.23f,b.extents.magnitude*.78f)+.195f;
                if(plots.Any(g=>g.Hits(b.center,margin)))return true;
                // No reed cards or hedge fronds through the pantry or windows.
                var pantry=Quaternion.Euler(0,8,0)*(b.center-V(31f,-2.574f,-23.25f));
                if(pantry.y<2.05f && pantry.y>-1.94f && Abs(pantry.x-3.834f)<.75f+margin &&
                   Abs(pantry.z-.361f)<.597f+margin)return true;
                return OldRow(b)&&b.center.x< -30.2f&&b.center.z< -22.46f&&b.center.z> -28.37f;
            }
            int reeds=Retire("Jeju_Reed_Cards",(b,k)=>Near(b));
            int shrubs=Retire("Woodland_Coastal windbreak",(b,k)=>Near(b));
            Debug.Log("CROFT CLIPPINGS "+reeds+" reeds "+shrubs+" windbreak sprays");
            void Tree(string name,float x,float z,float scale){
                Transform t=T(name);var r=t.GetComponent<Renderer>();
                float level=r.bounds.min.y;
                var q=t.position;
                var site=Sample(V(x,0,z));
                t.position=site+up*((q.y-level)*scale-.065f);
                t.localScale*=scale;
                Record(t);
            }
            Tree("CC0_EdgeGrass_22",4.72f,-30.05f,.882f);
            Tree("CC0_CoastalPine_16",36.27f,-25.04f,.891f);
            Tree("CC0_CoastalPine_09",-38.19f,-18.39f,.929f);
        }
        void RestorePlots(){
            foreach(var g in plots){
                Begin();HoopHouse(g);Save("Coastal beds "+g.number);
            }
        }
        public void Restore(JejuTimeWeatherController wx){
            parent=New("Field walls and winter greens",Vector3.zero);
            SiteMaterials(wx);
            Prepare();
            RestorePlots();
            Orchard();
            Grass(wx);
            PineBreak();
            Knolls();
            Passes(wx);
            GroundLight(wx);
        }

        void Part(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 aim,Color32 color,float u0,float v0,float u1,float v1,Vector3 n0=default,Vector3 n1=default){
            int k=batch.v.Count;
            Vector3 side=Vector3.Cross(b-a,d-a);
            if(side.sqrMagnitude<.00000001f)side=Vector3.Cross(c-b,d-b);
            side.Normalize();
            bool rev=Vector3.Dot(aim,side)<0;
            if(rev)side=-side;
            bool curved=n0.sqrMagnitude>.01f;
            batch.v.AddRange(new[]{a,b,c,d});
            batch.n.AddRange(curved?new[]{n0,n0,n1,n1}:new[]{side,side,side,side});
            batch.paint.AddRange(new[]{color,color,color,color});
            batch.uv.AddRange(new[]{new Vector2(u0,v0),new Vector2(u1,v0),new Vector2(u1,v1),new Vector2(u0,v1)});
            batch.ix.AddRange(rev?new[]{k,k+2,k+1,k,k+3,k+2}:new[]{k,k+1,k+2,k,k+2,k+3});
        }
        void Panel(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 aim,Color32 color){
            Part(a,b,c,d,aim,color,0,0,Vector3.Distance(a,b),Vector3.Distance(b,c));
        }
        void Pole(Vector3 a,Vector3 b,float radius,Color32 c,int sides=6){
            if((a-b).sqrMagnitude>.000001f)batch.Stud(a,b,radius,radius,c,sides,false);
        }
        void Rail(Vector3 a,Vector3 b,Vector3 guide,float wide,float height,Color32 c){
            batch.Beam(a,b,guide,wide,height,c);
        }
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color32 hue,Vector3 aim){
            int k=batch.v.Count;
            var n=Vector3.Cross(b-a,c-a).normalized;
            if(Vector3.Dot(n,aim)<0){var t=b;b=c;c=t;n=-n;}
            batch.v.AddRange(new[]{a,b,c});
            batch.n.AddRange(new[]{n,n,n});batch.paint.AddRange(new[]{hue,hue,hue});
            batch.uv.AddRange(new[]{Vector2.zero,Vector2.right,new Vector2(.5f,1)});
            batch.ix.AddRange(new[]{k,k+1,k+2});
        }
        void HoopHouse(Plot g){
            var metal=Dye(0x9A9D95);var zinc=Dye(0x626462);
            var cord=Dye(0x454640);var tie=Dye(0x626352);
            var net=Dye(g.number==7?0xEBEBDA:g.number==9?0xD7E2DE:g.small?0xDCDAC6:0xe0e0d8,3);
            var baseTone=net;baseTone.a=112;
            var baseBand=Dye(0xA59D83,10);
            var dark=Dye(0x383934);var seal=Dye(0xD2CDB0);
            var wood=Dye(0x74533D,2);
            float b=g.b,l=g.l;
            Vector3 P(float u,float y,float v)=>g.P(u,y,v);
            int spans=g.small?5:g.number==9?6:7, rings=g.small?12:18;
            float step=2*l/spans;
            Vector3 Norm(int n){
                float a=n*PI/rings;
                return (-g.x*(Cos(a)/b)+up*(Sin(a)/g.crown)-g.z*g.fall*Sin(a)/g.crown).normalized;
            }
            Vector3 Arc(int n,float z,float puff=0){
                float a=n*PI/rings;
                return P(-b*Cos(a),g.rise+g.crown*Sin(a),z)+Norm(n)*puff;
            }
            float puff=g.small?.013f:.024f;
            for(int n=0;n<rings;n++){
                var normal=Norm(n)+Norm(n+1);
                for(int k=0;k<spans*2;k++){
                    float a=-l+k*step*.5f,c=a+step*.5f;
                    float ripple=k%2==0?puff:0;
                    Part(Arc(n,a,ripple),Arc(n,c,puff-ripple),Arc(n+1,c,puff-ripple),Arc(n+1,a,ripple),normal,net,
                        a,.10f+n*.208f,c,.10f+(n+1)*.208f,Norm(n),Norm(n+1));
                }
                for(int k=0;k<=spans;k++){
                    float z=k*step-l,r=k==0||k==spans?.018f:.0085f;
                    var a=Arc(n,z,puff+.007f);var c=Arc(n+1,z,puff+.007f);
                    if(k==0||k==spans)Pole(a,c,r,metal,5);
                    else{
                        Vector3 d=g.z*r;
                        Panel(a-d,a+d,c+d,c-d,normal,k%3==0?tie:cord);
                    }
                }
            }
            foreach(int n in new[]{rings/3,2*rings/3,rings/2}){
                var a=Arc(n,-l,-.04f);var c=Arc(n,l,-.04f);
                Pole(a,c,.016f,zinc,5);
            }
            // Buried skirts and a windward opening expose a narrow row of greens.
            foreach(int sign in new[]{-1,1}){
                float x=sign*b;var axis=g.x*sign;
                float bottom=g.small?g.start+.052f:g.sill;
                float rolled=g.small?bottom:g.rise*(sign<0?.721f:.837f);
                float sideX=x+sign*puff;
                Part(P(sideX,g.low,-l),P(sideX,g.low,l),P(sideX,bottom,l),P(sideX,bottom,-l),axis,baseBand,-l,g.low,l,bottom);
                Part(P(sideX,rolled,-l),P(sideX,rolled,l),P(sideX,g.rise,l),P(sideX,g.rise,-l),axis,baseTone,-l,rolled,l,g.rise);
                Pole(P(sideX+sign*.02f,rolled,-l-.036f),P(sideX+sign*.02f,rolled,l+.036f),g.small?.025f:.042f,Dye(0xCCC9AE),8);
                Pole(P(sideX,g.rise,-l-.061f),P(sideX,g.rise,l+.061f),.015f,zinc);
                Pole(P(sideX,bottom,-l),P(sideX,bottom,l),.014f,dark);
                for(int j=0;j<=spans;j++){
                    float z=-l+j*step;
                    Pole(P(sideX,g.low,z),P(sideX,g.rise,z),.014f,j%3==0?zinc:metal);
                }
                if(!g.small){
                    // Side crank, cap and the short handle on the access end.
                    Vector3 seat=P(sideX+sign*.015f,rolled,-l-.068f);
                    batch.Stud(seat+.047f*g.z,seat-.041f*g.z,.065f,.072f,g.number==7?Dye(0x3D655F):Dye(0x465864),8,true);
                    Pole(seat-.041f*g.z,seat-.128f*g.z,.011f,metal);
                    var tip=seat-.128f*g.z-.116f*up+axis*.06f;
                    Pole(seat-.128f*g.z,tip,.012f,zinc);
                    Pole(tip,tip-.071f*g.z,.019f,dark);
                }
            }
            foreach(int sign in new[]{-1,1}){
                float z=sign*l,ez=z+.038f*sign;
                Vector3 end=sign*g.z;
                var summit=P(0,g.rise,z);
                for(int n=0;n<rings;n++){
                    var a=Arc(n,z,puff);var c=Arc(n+1,z,puff);
                    Tri(summit,a,c,net,end);
                    int at=batch.uv.Count-3;
                    for(int k=at;k<at+3;k++){
                        var loc=g.Local(batch.v[k]);
                        batch.uv[k]=new Vector2(loc.x,loc.y);
                    }
                }
                float gap=sign<0&&!g.small?.472f:0;
                if(gap==0)Part(P(-b-puff,g.low,z),P(b+puff,g.low,z),P(b+puff,g.rise,z),P(-b-puff,g.rise,z),end,baseTone,-b,g.low,b,g.rise);
                else foreach(int s in new[]{-1,1}){
                    float a=gap*s,c=(b+puff)*s;
                    Part(P(a,g.low,z),P(c,g.low,z),P(c,g.rise,z),P(a,g.rise,z),end,baseTone,a,g.low,c,g.rise);
                }
                foreach(float h in (g.small?new[]{g.rise*.61f,g.rise+.21f}:new[]{g.sill,.891f,g.rise+.086f,g.rise+.511f})){
                    float width=h<g.rise?b:b*Sqrt(1-Pow((h-g.rise)/g.crown,2));
                    foreach(int s in new[]{-1,1}){
                        float a=gap*s,c=width*s;
                        Pole(P(a,h,ez),P(c,h,ez),.0085f,cord,4);
                    }
                }
                if(gap>0){
                    float head=g.rise+g.crown*.691f;
                    foreach(int s in new[]{-1,1}){
                        float x=gap*s;
                        Rail(P(x,g.low,ez),P(x,head+.13f,ez),end,.052f,.061f,zinc);
                        Pole(P(x,head-.191f,ez+.016f*sign),P((b-.119f)*s,g.start+.072f,ez),.011f,metal,5);
                    }
                    Rail(P(-.652f,head,ez),P(1.172f,head,ez),up,.07f,.058f,metal);
                    Rail(P(-gap,g.start,ez),P(gap,g.start,ez),up,.216f,.077f,Dye(0x615C4A,2));
                    float slide=g.number==7?.28f:g.number==9?.53f:.127f;
                    float left=-gap+slide,right=gap+slide;
                    float face=ez-.069f;
                    Color32 door=Dye(0xbfc4b0,7);
                    Part(P(left,g.start,face),P(right,g.start,face),P(right,head,face),P(left,head,face),end,door,0,g.start,.944f,head);
                    foreach(float x in new[]{left,right})Rail(P(x,g.start,face),P(x,head,face),end,.036f,.054f,zinc);
                    foreach(float y in new[]{g.start+.07f,g.rise*.69f,head-.043f})
                        Rail(P(left,y,face),P(right,y,face),up,.053f,.043f,y<g.rise?zinc:metal);
                    float pull=left+.066f;
                    Pole(P(pull,.935f,face-.055f),P(pull,1.12f,face-.055f),.016f,dark);
                    foreach(float y in new[]{.935f,1.12f})Pole(P(pull,y,face-.055f),P(pull,y,face),.018f,metal);
                    Panel(P(-gap,g.rise,-l-.004f),P(gap,g.rise,-l-.004f),P(gap,head,-l-.004f),P(-gap,head,-l-.004f),end,Dye(0x3d4236,7));
                }
            }
            // Compact soil beds below the left and right vents, with access between.
            foreach(int s in new[]{-1,1}){
                float x=(g.small?.445f:.795f)*s,r=g.small?.21f:.421f;
                float height=g.small?g.start:g.sill-.127f;
                float z=l-.089f;
                Panel(P(x-r,height,-z),P(x+r,height,-z),P(x+r,height,z),P(x-r,height,z),up,Dye(0x48392b,6));
                foreach(float dx in new[]{r,-r})
                    Panel(P(x+dx,g.low,-z),P(x+dx,g.low,z),P(x+dx,height,z),P(x+dx,height,-z),g.x*dx,wood);
                if(!g.small)for(int i=0;i<19;i++){
                    float along=-z+.14f+i*(2*z-.28f)/18;
                    Vector3 q=P(x+s*.16f+R(-.082f,.065f),height,along);
                    Greens(q,R(.29f,.49f),5);
                }
            }
            if(!g.small){
                // A shadowed interior and a thin aisle keep the partially open doors readable.
                Panel(P(-.39f,g.start,-l),P(.39f,g.start,-l),P(.39f,g.start,l),P(-.39f,g.start,l),up,Dye(0x423729,6));
                foreach(int s in new[]{-1,1}){
                    float x=s*.50f;
                    Panel(P(x,g.start,-l+.052f),P(x,g.start,l),P(x,g.rise,l),P(x,g.rise,-l+.052f),g.x*s,Dye(0x293529,6));
                }
            }
        }

        Vector3 Azimuth(float a)=>V(Sin(a),0,Cos(a));
        void Leaf(Vector3 root,Vector3 tip,float w,Vector3 facing,Color32 hue,float uplift){
            Vector3 across=Vector3.Cross(tip-root,facing).normalized;
            var spine=Vector3.Lerp(root,tip,.508f);var ridge=spine+up*uplift;
            var a=spine-across*w;var b=spine+across*w;
            int k=batch.v.Count;
            batch.v.AddRange(new[]{root,a,ridge,b,tip});
            batch.uv.AddRange(new[]{new Vector2(.5f,0),new Vector2(0,.54f),new Vector2(.5f,.54f),new Vector2(1,.54f),new Vector2(.5f,1)});
            var n=Vector3.Cross(across,tip-root).normalized;
            for(int u=0;u<5;u++){
                batch.n.Add(u==1?(n-across*.48f).normalized:u==3?(n+across*.48f).normalized:n);
                batch.paint.Add(hue);
            }
            batch.ix.AddRange(new[]{k,k+1,k+2,k,k+2,k+3,k+1,k+4,k+2,k+2,k+4,k+3});
        }
        void Greens(Vector3 root,float height,int leaves){
            float offset=R(0,PI*2);
            for(int k=0;k<leaves;k++){
                Vector3 dir=Azimuth(offset+k*2.40f);
                float spread=R(.27f,.545f);
                var tone=Dye(k%3==0?0x6F8947:0x526C38,4,R(.63f,1.16f));
                Leaf(root,root+(dir*spread+up*R(.57f,1.04f))*height,.204f*height,up-dir*.47f,tone,.079f*height);
            }
        }
        void Mandarin(Vector3 p,float r,Color32 golden){
            const int n=7;
            int k=batch.v.Count;
            // A compact oblate fruit with a dimple and a short stem, directly
            // below the terminal twig. Reuse smooth normals across the rings.
            for(int j=0;j<3;j++){
                float h=(j-1)*.706f;
                for(int a=0;a<n;a++){
                    var v=Azimuth(PI*2*a/n);
                    var normal=(v*(j==1?1:.668f)+up*h).normalized;
                    batch.v.Add(p+r*(v*(j==1?.997f:.688f)+up*(h*.91f)));
                    batch.n.Add(normal);batch.uv.Add(Vector2.zero);batch.paint.Add(golden);
                }
            }
            for(int i=0;i<2;i++){
                batch.v.Add(p+r*up*(i==0?-.913f:.803f));batch.n.Add(i==0?-up:up);
                batch.uv.Add(Vector2.zero);batch.paint.Add(golden);
            }
            for(int a=0;a<n;a++){
                int x=k+a,t=k+(a+1)%n;
                for(int row=0;row<2;row++){
                    int q=row*n;batch.ix.AddRange(new[]{x+q,t+q,t+q+n,x+q,t+q+n,x+q+n});
                }
                batch.ix.AddRange(new[]{k+3*n,t,x,k+3*n+1,x+2*n,t+2*n});
            }
        }
        void Citrus(float x,float z,float size,float head){
            var p=Sample(V(x,0,z));
            lowlands.Mark(V(x,0,z),.183f*size,.16f*size,1.16f*size,.676f);
            var branch=Dye(0x674C36,2);var bark=Dye(0x493828,2);
            var crotch=p+(Azimuth(head)*.096f+up*.565f)*size;
            batch.Stud(p-up*.095f,crotch,.094f*size,.056f*size,bark,8,false);
            int fruits=0;
            for(int limb=0;limb<8;limb++){
                float phi=head+limb*2.39985f;
                var axis=Azimuth(phi);var tangent=Azimuth(phi+PI*.5f);
                float radial=(limb<5?.571f:.311f)*size;
                float height=(limb<5?.47f:.99f)*size;
                var fork=crotch+axis*(radial*.58f)+up*(height*.82f);
                batch.Stud(crotch,fork,.038f*size,.023f*size,bark,5,false);
                for(int twig=0;twig<6;twig++){
                    float tier=twig<3?.21f:.507f;
                    var dir=Azimuth(phi+(twig%3-1)*.65f+R(-.14f,.14f));
                    var tip=fork+(dir*R(.38f,.581f)+up*(R(-.114f,.154f)+tier))*size;
                    var middle=Vector3.Lerp(fork,tip,.575f)+tangent*(R(-.103f,.116f)*size);
                    batch.Stud(fork,middle,.016f*size,.011f*size,branch,4,false);
                    batch.Stud(middle,tip,.011f*size,.0065f*size,branch,4,false);
                    if((twig+limb)%3==1){
                        float r=R(.047f,.06f)*size;
                        var stem=Vector3.Lerp(middle,tip,.816f);
                        var drop=stem-up*(.058f*size);
                        Pole(stem,drop,.005f,bark,4);
                        Mandarin(drop-up*(r*.739f),r,Dye(fruits%4==0?0xd3992a:0xE99520,5,R(.76f,1.19f)));
                        fruits++;
                    }
                    for(int leaf=0;leaf<9;leaf++){
                        var d=Azimuth(leaf*2.4f+phi)+axis*.32f;
                        Vector3 from=Vector3.Lerp(middle,tip,Min(1,.241f+.135f*leaf));
                        Vector3 to=from+(d*R(.173f,.29f)+up*R(-.146f,.146f))*size;
                        float variation=R(.63f,1.16f)*(.78f+.24f*(to.y-p.y)/size);
                        Leaf(from,to,R(.055f,.084f)*size,up-d*.47f,Dye(leaf%3==1?0x849649:leaf%5==0?0x496238:0x476F38,4,variation),size*R(.024f,.071f));
                    }
                }
            }
            Debug.Log("CROFT Tree "+p+" attached="+fruits);
        }
        // Dry-set field walls. Irregular shoulders and smaller locking stones
        // deliberately leave slight openings between the upper rocks.
        void Basalt(Vector3 centre,Vector3 line,float length,float deep,float height,float tilt=0){
            lowlands.Mark(centre,.095f,.095f,.395f,.592f);
            var fore=Vector3.Cross(up,line).normalized;
            var shade=Dye(R(0,1)<.25f?0x554F46:0x484949,0,R(.71f,1.22f));
            const int n=6;
            Vector3[] a=new Vector3[n],b=new Vector3[n],c=new Vector3[n];
            float twist=R(-.21f,.21f);
            for(int j=0;j<n;j++){
                float theta=PI*2*j/n+twist;
                Vector3 offset=line*Cos(theta)*length*R(.94f,1.12f)+fore*Sin(theta)*deep*R(.96f,1.18f);
                Vector3 grade=up*(tilt*Vector3.Dot(offset,line));
                a[j]=centre+offset*R(.64f,.93f)-up*height+grade;
                b[j]=centre+offset+up*R(-.45f,.47f)*height+grade;
                c[j]=centre+offset*R(.41f,.87f)+up*height*R(.691f,1.171f)+grade;
            }
            for(int j=0;j<n;j++){
                int k=(j+1)%n;
                Vector3 axis=(b[j]+b[k])*.5f-centre;
                Panel(a[j],a[k],b[k],b[j],axis,shade);
                Panel(b[j],b[k],c[k],c[j],axis,shade);
                Tri(c[j],c[k],centre+up*height*1.081f,shade,up);
            }
        }
        void Wall(Vector3 a,Vector3 b,int rows=2){
            var line=(b-a).normalized;
            var length=(b-a).magnitude;
            var depth=Vector3.Cross(up,line);
            for(int j=0;j<rows;j++){
                float x=0;
                while(x<length-.02f){
                    float w=Min(length-x,R(j>0?.241f:.287f,j>0?.408f:.503f));
                    if(length-x-w<.165f)w=length-x;
                    var v=Sample(a+line*(x+.5f*w)+depth*R(-.029f,.03f));
                    float slope=(Sample(v+line*.21f).y-Sample(v-line*.21f).y)/.42f;
                    float h=j==0?.173f:j==1?.122f:.096f;
                    Basalt(v+up*(j==0?.047f:j==1?.263f:.415f),line,w*.569f,R(.144f,.204f)*(1-.095f*j),h,slope);
                    x+=w;
                }
            }
        }
        void Orchard(){
            Begin();
            Citrus(-36.27f,-26.36f,.702f,.93f);
            Citrus(-35.02f,-25.69f,1.18f,1.33f);
            Citrus(-34.615f,-23.55f,1.076f,3.11f);
            Citrus(-34.355f,-21.62f,.922f,1.65f);
            Wall(V(-35.86f,0,-26.84f),V(-33.82f,0,-27.11f),3);
            Wall(V(-33.82f,0,-27.11f),V(-33.36f,0,-24.6f),3);
            Wall(V(36.50f,0,-19.636f),V(39.94f,0,-18.457f));
            Wall(V(39.94f,0,-18.457f),V(41.138f,0,-22.56f));
            Save("The citrus rows");
        }
    }
 }
}
