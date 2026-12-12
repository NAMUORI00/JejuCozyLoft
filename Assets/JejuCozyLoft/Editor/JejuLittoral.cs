using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    [MenuItem("Jeju/Loft/Complete the tidal margins")]
    public static void FitLittoral(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=A+"Scenes/JejuCozyLoft.unity"||GameObject.Find("Wave cut shelves"))return;
        original=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        root=original.First(t=>t.name=="GuestHouseFixtures");
        var wx=Object.FindObjectOfType<JejuTimeWeatherController>();
        if(!wx.islandWoodland)throw new System.InvalidOperationException("Fit the maritime woodland first");
        new Headlands().Coves(wx);
        EditorSceneManager.MarkSceneDirty(scene);
    }
    sealed partial class Headlands {
        static float Smooth(float lo,float hi,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,x));
        TopPatch ground,road,highway,basalt;
        const int Rows=256,Cols=1024;
        readonly byte[] shelter=Enumerable.Repeat((byte)255,Rows*Cols).ToArray();
        void Shadow(Vector3 p,float half,float density){
            // One contact field for all low foliage, rocks and rough ground. No projector or extra light.
            float x0=(p.x+100)*5.12f-.5f,y0=(p.z+54)*5.12f-.5f;
            float r=Mathf.Max(1,half*5.12f);int n=Mathf.CeilToInt(r);
            for(int j=Mathf.Max(0,(int)y0-n);j<=Mathf.Min(Rows-1,(int)y0+n);j++)
                for(int i=Mathf.Max(0,(int)x0-n);i<=Mathf.Min(Cols-1,(int)x0+n);i++){
                    float d=((i-x0)*(i-x0)+(j-y0)*(j-y0))/(r*r);
                    if(d>1)continue;
                    float occ=density*(1-d)*(1-d);
                    int k=i+Cols*j;
                    shelter[k]=(byte)Mathf.Min(shelter[k],Mathf.RoundToInt(255*(1-occ)));
                }
        }
        static void CutInlet(Transform land){
            // The original western meadow crossed the offshore islet. Only move the seaward
            // part of the old mesh. Keep the surveyed street, houses and lightmap chart UVs.
            var filter=land.GetComponent<MeshFilter>();
            var mesh=Object.Instantiate(filter.sharedMesh);
            mesh.name="Gamsu tidal channel";
            var v=mesh.vertices;
            for(int i=0;i<v.Length;i++){
                var p=land.TransformPoint(v[i]);
                if(Mathf.Abs(p.x)<10.5f&&p.z< -10.63f&&p.z> -27.01f){
                    // Lower the fine lip under the S-bend; retain the original collider and road grade.
                    float axis=-18.08f+.55f*p.x-.0196f*p.x*p.x;
                    float edge=1-Smooth(1.65f,4.32f,Mathf.Abs(p.z-axis));
                    p.y-=.034f*edge;
                    v[i]=land.InverseTransformPoint(p);
                }
                if(p.z>=-17.6f||Mathf.Abs(p.x)<53)continue;
                float west=Smooth(53,84,-p.x),east=Smooth(66,97,p.x);
                float end=Smooth(80,98,Mathf.Abs(p.x));
                float lip=-50.4f+14.35f*west+13.33f*east+5.95f*end;
                lip+=(.53f*Mathf.Sin(p.x*.48f)+.61f*Mathf.Sin(p.x*.29f))*(east+west);
                if(p.x< -55f){
                    // Maintain a narrow strip of open water beside the detached rock stack.
                    lip=Mathf.Min(-24.33f,-49.37f+.784f*(-p.x-58f))+.25f*Mathf.Sin(p.x*.53f);
                }
                float rise=Mathf.Clamp(4.1f/(-19.7f-lip),.22f,1.15f);
                float ceiling=Sea+(p.z-lip)*rise;
                float channel=Mathf.Max(-10.85f,ceiling);
                p.y=Mathf.Lerp(p.y,Mathf.Min(p.y,channel),Smooth(-17.6f,-22.3f,p.z)*Smooth(53,61,Mathf.Abs(p.x)));
                v[i]=land.InverseTransformPoint(p);
            }
            mesh.vertices=v;mesh.RecalculateNormals();mesh.RecalculateBounds();
            filter.sharedMesh=IslandDrive.Save(mesh,F+mesh.name+".asset");Record(filter);
            var mc=land.GetComponent<MeshCollider>();
            if(mc){mc.sharedMesh=filter.sharedMesh;Record(mc);}
        }
        float ShoreZ(float x){
            float lo=-55.9f,hi=-17.4f;
            for(int j=0;j<14;j++){
                float z=(lo+hi)*.5f;
                if(ground.Height(x,z,-20)>Sea)hi=z;else lo=z;
            }
            return (lo+hi)*.5f;
        }
        void Shelf(int side){
            // The same terrain contour drives both the lava toe and the foam distance field.
            for(float a=19;a<=97.89f;a+=.285f){
                float x=a*side;
                Outline(V(x,Sea,ShoreZ(x)),.162f);
            }
            for(float a=25.9f;a<97.9f;a+=R(.58f,1.21f)){
                float x=a*side,z=ShoreZ(x);
                float seaLevel=Sea;
                float wind=Mathf.PerlinNoise(a*.113f+side*3.3f,81.65f);
                float level=Mathf.PerlinNoise(42.38f,x*.052f+56.72f);
                float ragged=Smooth(.32f,.64f,wind);
                float scale=R(.69f,1.42f)*(.78f+.36f*ragged);
                float angle=Mathf.Atan2((ShoreZ(x+.25f)-ShoreZ(x-.25f)),.5f);
                float step=angle+R(-.25f,.25f)+side*.36f;
                var front=V(x,seaLevel,z)+V(Mathf.Sin(angle),0,-Mathf.Cos(angle))*R(-.23f,1.09f);
                bool tight=side<0&&a>65;
                if(tight){
                    scale*=.55f;
                    front=V(x,Sea,z+R(.01f,.54f));
                }
                float top=R(.45f,.78f)+level*.46f+ragged*.73f;
                float lit=R(.03f,.72f);
                Rock(front,scale*1.21f,scale*1.28f,top,step,lit);
                Shadow(front,scale*2.39f,.69f);
                if(!tight&&(wind>.33f||R(0,1)<.39f)){
                    var slab=V(x,Sea,z-R(1.19f,2.46f)-ragged*.63f);
                    float width=scale*R(.46f,1.19f);
                    Rock(slab,width,width*R(.78f,1.33f),R(.22f,.63f)*width,step+.57f,lit,5);
                }
                if(!tight&&wind>.5f&&a<76&&R(0,1)<.43f){
                    float w=R(.39f,1.35f);
                    Rock(V(x,Sea,z-R(3.2f,6.31f)),w,w*.71f,w*R(.22f,.86f),step,lit,5);
                }
                if((a>43||a<27.5f||z< -46.1f)&&R(0,1)<.79f){
                    var p=V(x,Sea,z+R(.5f,2.4f));
                    float y=ground.Height(p.x,p.z,Sea);
                    float w=R(.83f,1.72f)*(tight?.6f:1);
                    Rock(p,w,w*.86f,y-Sea+R(.21f,.62f)+ragged*.84f,step,lit,6);
                    Shadow(p,w*2.01f,.75f);
                }
            }
        }
        void Apron(int side){
            var outerHill=new TopPatch(T(side==1?"EasternHamlets":"WesternHamlets"),0);
            // A two-stage slope down to the water under the exposed edge of the back hills.
            // Fade the near cliff into the original grass at the end of the old terrain.
            var last=new Vector3[6];var color=new Color32[6];
            for(int i=0;i<=92;i++){
                float a=95.4f+i*.785f,x=a*side;
                float zOuter=(side<0?-24.28f:-30.55f)+.64f*Mathf.Sin(a*.42f+side);
                zOuter-=side<0?2.75f*Smooth(113,133,a):0;
                float z1=Mathf.Min(-26.57f,zOuter-.9f);
                float z2=12;
                for(int k=0;k<15;k++){
                    float z=(z1+z2)*.5f;
                    if(outerHill.Height(x,z,-100)>-65)z2=z;else z1=z;
                }
                if(z2>11.9f)break;
                float edge=Mathf.Min(zOuter,z2-.23f);
                float gap=Mathf.Max(.62f,z2-edge);
                float mass=Mathf.PerlinNoise(a*.22f,25.8f+side*.33f);
                var next=new Vector3[6];var tint=new Color32[6];
                float high=-4.74f+mass*.52f;
                for(int j=0;j<6;j++){
                    float z=j==0?edge-.45f:j==1?edge+.08f:j==2?edge+.14f+.18f*gap:j==3?edge+.3f+.53f*gap:j==4?z2+.16f:z2+1.1f;
                    float y=j==0?Sea-1.72f:j==1?Sea+.16f:j==2?-5.58f+.94f*mass:j==3?high:j==4?-4.91f:-5.8f;
                    next[j]=V(x,y,z);
                    tint[j]=new Color(j==0?.4f:.89f,mass,j>2?.81f:.12f);
                    if(i>0&&j>0){
                        int k=j-1;
                        if(side==1){
                            Triangle(last[k],last[j],next[j],color[k],color[j],tint[j]);
                            Triangle(last[k],next[j],next[k],color[k],tint[j],tint[k]);
                        }else{
                            Triangle(last[k],next[j],last[j],color[k],tint[j],color[j]);
                            Triangle(last[k],next[k],next[j],color[k],tint[k],tint[j]);
                        }
                    }
                }
                last=next;color=tint;
                Outline(next[1],.4f);
                if(i%2==0||mass>.6f){
                    float r=R(.74f,1.62f);
                    bool narrow=side<0&&a<114;
                    if(narrow)r*=.67f;
                    Rock(V(x,Sea,edge+.17f),r*1.29f,r*.81f,R(.67f,1.75f)+mass*.78f,.17f+R(-.4f,.23f),mass);
                }
            }
        }
        readonly List<Vector3> leaves=new List<Vector3>();
        readonly List<Vector2> sheet=new List<Vector2>(),windAxis=new List<Vector2>();
        readonly List<Color32> tints=new List<Color32>();
        readonly List<int> fans=new List<int>();
        int low,trees;
        bool Clear(float x,float z,float r){
            if(Mathf.Abs(x)>51&&Mathf.Abs(x)<80&&z> -17.35f)return false;
            if(x>-42&&x<-30.6f&&z>-42.8f&&z<-31.4f)return false;
            if(x>26.8f&&x<37.6f&&z>-43.9f&&z<-32.1f)return false;
            for(int i=0;i<=8;i++){
                float u=x+(i==8?0:Mathf.Cos(i*.7854f)*r);
                float v=z+(i==8?0:Mathf.Sin(i*.7854f)*r);
                if(road.Height(u,v,-100)>-60||highway.Height(u,v,-100)>-60)return false;
            }
            return true;
        }
        void Plant(float x,float z,float h,float width,float angle,bool pine,bool large,float baseY=-100){
            float y=baseY> -99?baseY:ground.Height(x,z,-20);
            if(y<Sea+.68f||(baseY< -99&&(basalt.Height(x,z,-30)>y+.17f||!Clear(x,z,.48f+width*.62f))))return;
            float field=Mathf.PerlinNoise(x*.132f+43,z*.139f+58);
            float mass=Mathf.PerlinNoise(x*.089f+113,z*.092f+61);
            float wind=R(.23f,.87f);
            float baseU=pine?.004f:.504f;
            var color=new Color(.14f+field*.84f,.18f+.79f*mass,wind,R(.23f,.91f));
            float cutoff=large?.16f:.36f;
            float reach=width*.5f;
            var pivot=V(x,y-h*cutoff,z);
            var lean=V(h*R(.096f,.238f),h,h*R(-.12f,.022f));
            int count=large?2:3;
            for(int k=0;k<count;k++){
                float theta=angle+3.14159f*k/count;
                var axis=V(Mathf.Cos(theta),0,Mathf.Sin(theta));
                var forward=Vector3.Cross(axis,Vector3.up);
                float yaw=pine?R(-.06f,.06f):R(-.14f,.14f);
                if(!large&&k==2)yaw+=.34f;
                int a=leaves.Count;
                for(int j=0;j<4;j++){
                    float side=j==0||j==3?-1:1;
                    bool upper=j>1;
                    leaves.Add(pivot+axis*reach*side+(upper?lean+forward*h*yaw:Vector3.zero));
                    sheet.Add(new Vector2(baseU+(side>0?.491f:0),upper?.998f:0));
                    windAxis.Add(new Vector2(axis.x,axis.z));tints.Add(color);
                }
                fans.AddRange(new[]{a,a+2,a+1,a,a+3,a+2});
            }
            Shadow(V(x,y,z),width*.83f,large?.51f:.66f);
            if(large)trees++;else low++;
        }
        void Windbreaks(){
            // Preserve the original groups of planted hedges, including the holes left for
            // the road. Reconstruct the low poly clumps from spatially shared corners.
            var t=T("Jeju_Hill_Shrubs");
            var old=t.GetComponent<MeshFilter>().sharedMesh;
            var p=old.vertices.Select(t.TransformPoint).ToArray();
            var ids=Enumerable.Range(0,p.Length).ToArray();
            int Find(int i){while(ids[i]!=i){ids[i]=ids[ids[i]];i=ids[i];}return i;}
            void Join(int i,int j){int a=Find(i),b=Find(j);if(a!=b)ids[Mathf.Max(a,b)]=Mathf.Min(a,b);}
            var points=new Dictionary<Vector3,int>();
            var ind=old.triangles;
            for(int j=0;j<ind.Length;j++){
                int i=ind[j];
                if(points.TryGetValue(p[i],out int v))Join(i,v);else points.Add(p[i],i);
                if(j%3!=0)Join(ind[j-j%3],i);
            }
            int groups=0;
            foreach(var group in ind.GroupBy(Find)){
                Vector3 a=p[group.First()],b=a;
                foreach(int i in group){a=Vector3.Min(a,p[i]);b=Vector3.Max(b,p[i]);}
                var c=(a+b)*.5f;float h=b.y-a.y,w=Mathf.Max(b.x-a.x,b.z-a.z);
                if(w<.24f||w>7)continue;
                groups++;
                for(int k=0;k<5;k++){
                    float theta=k*1.47f+R(-.38f,.38f);
                    float u=c.x+(k>0?w*.37f*Mathf.Cos(theta):0),v=c.z+(k>0?w*.35f*Mathf.Sin(theta):0);
                    var sc=k==0?1.15f:R(.41f,.89f);
                    Plant(u,v,h*sc*1.24f,w*sc*.92f,theta,false,false);
                }
            }
            if(groups<40||low<130)throw new System.Exception("Sparse replacements: "+groups+" / "+low);
            var oldRenderer=t.GetComponent<MeshRenderer>();oldRenderer.enabled=false;Record(oldRenderer);
            for(int side=-1;side<=1;side+=2){
                for(int i=0;i<400;i++){
                    float x=side*R(40.71f,95.83f),z=R(-44.71f,-22.3f);
                    float shore=ground.Height(x,z,-9)-Sea;
                    if(shore<1.14f)continue;
                    float cover=Mathf.PerlinNoise(x*.113f+33.81f,z*.131f+132);
                    if(cover<R(.113f,.719f))continue;
                    bool tall=shore>1.74f&&Mathf.Abs(x)>47.3f&&R(0,1)<(.33f+.46f*cover);
                    float h=tall?R(2.19f,5.67f):R(.67f,2.21f);
                    h*=Mathf.Lerp(.61f,1.16f,cover);
                    Plant(x,z,h,h*(tall?R(.71f,1.04f):R(1.17f,2.01f)),R(-2,2),tall&&R(0,1)<.72f,tall);
                }
                for(float u=26;u<70;u+=R(.42f,1.33f)){
                    float x=u*side,z=ShoreZ(x)+R(3.41f,6.72f);
                    float sc=R(.45f,1.15f);
                    Plant(x,z,sc,sc*R(1.12f,1.65f),R(-2,2),false,false);
                }
            }
            Debug.Log("LITTORAL hedges="+groups+" scrub="+low+" trees="+trees);
        }
        public void Coves(JejuTimeWeatherController wx){
            var land=T("Jeju_Hillside_Terrain");
            CutInlet(land);
            ground=new TopPatch(land);
            road=new TopPatch(T("Gamsu coastal road"));
            highway=new TopPatch(T("Seolchon lanes"));
            var parent=T("Northern lava fingers");
            Shelf(-1);Shelf(1);Apron(-1);Apron(1);
            // Support the stones exposed by the old road cutting below the west railing.
            for(int k=0;k<9;k++){
                var p=V(-27.38f-.48f*k,Sea,-36.02f-k*.145f);
                float height=ground.Height(p.x,p.z,Sea)-Sea;
                Rock(p,R(.48f,.74f),R(.66f,.83f),Mathf.Min(2.12f,height+.76f),.19f,R(.13f,.56f),6);
                Shadow(p,1.13f,.59f);
            }
            var model=new Mesh{name="Gamsu wave cut shelves",indexFormat=pos.Count>65534?IndexFormat.UInt32:IndexFormat.UInt16};
            model.SetVertices(pos);model.SetColors(shade);model.SetTriangles(tri,0);model.RecalculateNormals();model.RecalculateBounds();
            var rock=T("Basalt benches").GetComponent<MeshRenderer>().sharedMaterial;
            var toe=IslandDrive.Model("Wave cut shelves",parent,IslandDrive.Save(model,F+model.name+".asset"),rock);
            toe.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            basalt=new TopPatch(toe);
            Windbreaks();
            var hedge=new Mesh{name="Shore camellias and black pines"};
            hedge.SetVertices(leaves);hedge.SetUVs(0,sheet);hedge.SetUVs(1,windAxis);hedge.SetColors(tints);hedge.SetTriangles(fans,0);
            var box=hedge.bounds;box.Expand(.36f);hedge.bounds=box;
            var grove=IslandDrive.Model("Woodland_Coastal windbreak",parent,IslandDrive.Save(hedge,F+hedge.name+".asset"),wx.islandWoodland);
            grove.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            var sea=T("Jeju_Sea_Far").GetComponent<Renderer>().sharedMaterial;
            var foam=(Texture2D)sea.GetTexture("_ReefDistance");
            if(foam.width!=Width||foam.height!=Height||foam.format!=TextureFormat.R8)throw new System.Exception("Check wave lookup");
            var old=foam.GetPixelData<byte>(0);
            var data=new byte[old.Length];
            for(int i=0;i<data.Length;i++)data[i]=(byte)Mathf.Min(old[i],Mathf.RoundToInt(shelf[i]*(255f/12)));
            Texture2D Mask(string id,int w,int h,byte[] pixels){
                var tex=new Texture2D(w,h,TextureFormat.R8,true,true){name=id,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
                tex.SetPixelData(pixels,0);tex.Apply(true);
                return IslandDrive.Save(tex,F+tex.name+".asset");
            }
            Mask("Inlet foam contour",Width,Height,data);
            var cover=Mask("Maritime root shadows",Cols,Rows,shelter);
            var mr=land.GetComponent<MeshRenderer>();
            var prior=mr.sharedMaterial;
            var meadow=new Material(prior){name="Salt grass and scoria"};
            var lava=rock.GetTexture("_Basalt");
            if(!lava||!meadow.HasProperty("_ShoreBand"))throw new System.Exception("Weather shaders required");
            meadow.SetFloat("_ShoreBand",1);meadow.SetTexture("_SaltRock",lava);meadow.SetTexture("_RootField",cover);
            mr.sharedMaterial=IslandDrive.Save(meadow,F+meadow.name+".mat");Record(mr);
            wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Select(m=>m==prior?mr.sharedMaterial:m).Append(mr.sharedMaterial).Distinct().ToArray();
            Sync(wx);
            Debug.Log("LOW TIDE shelves="+tri.Count/3+" foliage="+fans.Count/3+" wetted margin "+(-ShoreZ(-97.7f))+"m");
        }
    }
 }
}
