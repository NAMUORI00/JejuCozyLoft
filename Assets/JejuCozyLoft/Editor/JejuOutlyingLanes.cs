using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;
using Trim=JejuWaterfront.Trim;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    [MenuItem("Jeju/Loft/Restore the uphill lanes")]
    public static void FitOuterLanes(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=A+"Scenes/JejuCozyLoft.unity"||GameObject.Find("Two hillside lanes"))return;
        original=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        root=original.First(t=>t.name=="GuestHouseFixtures");
        var wx=Object.FindObjectOfType<JejuTimeWeatherController>();
        var fringe=new Headlands();
        fringe.Neighbourhood(wx);
        EditorSceneManager.MarkSceneDirty(scene);
    }
    // Keep the original map's broad silhouette. Refit only the small farm lanes and
    // their immediate slopes, below the two independent woodland ridges.
    sealed partial class Headlands {
        readonly Vector3 sky=Vector3.up;
        TopPatch hallasan;
        Transform laneParent;
        readonly List<Bounds> plots=new List<Bounds>();
        void TrimOuterKerb(){
            var t=T("Inland_Hallasan");var f=t.GetComponent<MeshFilter>();
            var copy=Object.Instantiate(f.sharedMesh);
            var pts=copy.vertices;
            int count=0;
            for(int i=0;i<pts.Length;i++){
                var p=t.TransformPoint(pts[i]);
                if(p.x> -53||p.x< -91||p.z<29||p.z>37.2f)continue;
                var limit=32.46f+.092f*(-p.x-56);
                float lower=Smooth(53,61,-p.x)*Smooth(limit-3,limit-1,p.z)*Smooth(limit+2.1f,limit+.12f,p.z);
                if(lower<.001f)continue;
                p.y-=.46f*lower;
                pts[i]=t.InverseTransformPoint(p);count++;
            }
            if(count<12)throw new InvalidOperationException("Road shoulder changed");
            copy.name="Seolchon shoulder undercut";copy.vertices=pts;copy.RecalculateNormals();copy.RecalculateBounds();
            f.sharedMesh=IslandDrive.Save(copy,F+copy.name+".asset");Record(f);
            var mc=t.GetComponent<MeshCollider>();if(mc){mc.sharedMesh=f.sharedMesh;Record(mc);}
            hallasan=new TopPatch(t);
        }
        // Remove the obsolete coarse, overlapping shells and the uniform clump cards.
        // The individual pitched and flat roof homes are built below, with clearance checks.
        TopPatch TerracedSlope(int side,string prefix){
            var t=T(prefix+"Hamlets");var f=t.GetComponent<MeshFilter>();var old=f.sharedMesh;
            var mr=t.GetComponent<MeshRenderer>();
            if(old.subMeshCount!=9||mr.sharedMaterials[0].name!="OreumGrass")throw new Exception("Unexpected back country");
            var v=old.vertices;
            var verts=new List<Vector3>();var ix=new List<int>();
            var ids=new Dictionary<Vector3,int>();
            foreach(int k in new[]{0,2})foreach(int j in old.GetTriangles(k)){
                var p=t.TransformPoint(v[j]);
                float x=Abs(p.x);
                // Hollow out the toe of the slope where the road had clipped through it.
                float roadMargin=Smooth(12,17,p.z)*Smooth(46,40,p.z)*Smooth(111,96,x);
                float terrace=Smooth(83,77,x)*Smooth(-22,-15,p.z)*Smooth(27,20,p.z);
                float ceiling=Lerp(p.y,Min(p.y,-.92f),Max(roadMargin,terrace));
                p.y=ceiling;
                p=t.InverseTransformPoint(p);
                if(!ids.TryGetValue(p,out int id)){id=verts.Count;verts.Add(p);ids[p]=id;}
                ix.Add(id);
            }
            var skin=new Mesh{name=prefix+" inland scoria"};
            skin.SetVertices(verts);skin.SetTriangles(ix,0);skin.RecalculateNormals();skin.RecalculateBounds();
            f.sharedMesh=IslandDrive.Save(skin,F+skin.name+".asset");Record(f);
            mr.sharedMaterials=new[]{T("Oreum_Right").GetComponent<MeshRenderer>().sharedMaterial};
            mr.shadowCastingMode=ShadowCastingMode.Off;Record(mr);
            var trees=T(prefix+"RidgeWoodland").GetComponent<MeshRenderer>();
            trees.enabled=false;Record(trees);
            return new TopPatch(t);
        }
        void FloraScreen(){
            // Trim pre-existing shelter belt clumps projecting through the incoming plots.
            var t=T("VillageShelterbelts");var f=t.GetComponent<MeshFilter>();
            var copy=Object.Instantiate(f.sharedMesh);
            var v=copy.vertices.Select(t.TransformPoint).ToArray();var triangles=copy.triangles;
            var keep=new List<int>();
            for(int j=0;j<triangles.Length;j+=3){
                Vector3 c=(v[triangles[j]]+v[triangles[j+1]]+v[triangles[j+2]])/3;
                if((c.x< -51||c.x>57.15f)&&c.z<21.2f)continue;
                keep.Add(triangles[j]);keep.Add(triangles[j+1]);keep.Add(triangles[j+2]);
            }
            if(keep.Count==triangles.Length){Object.DestroyImmediate(copy);return;}
            copy.name="Courtyard shelter belts";copy.triangles=keep.ToArray();copy.RecalculateBounds();
            f.sharedMesh=IslandDrive.Save(copy,F+copy.name+".asset");Record(f);
        }
        static Color32 Wash(int rgb,float id=0){
            // The facade palette is in linear space. Alpha is a compact surface type.
            return new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)RoundToInt(id*16));
        }
        readonly Color32 dol=Wash(0x191B1A,1),charcoal=Wash(0x151513,2),zinc=Wash(0x272A28,2),timber=Wash(0x4B2D1D,3),opal=Wash(0xB29D79,8);
        void Neighbour(PlotSide district,float z,int bank,float across,float w,float depth,int levels,int no,float skew,bool ridge) {
            int side=district.side;
            float x=district.Axis(z)+side*bank*across;
            // Face the short walk to the lane, with varied orientation and setback.
            var f=Quaternion.Euler(0,skew,0)*Vector3.right*(-side*bank);var right=Vector3.Cross(sky,f);
            Vector3 Pivot(float u,float v)=>V(x,0,z)+right*u+f*v;
            float y=-100,yMin=100;
            var g=district.geo;
            const float eaves=.275f;
            float r=w*.5f,d=depth*.5f;
            Bounds roofBounds=new Bounds(Pivot(0,0),Vector3.zero);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var p=Pivot(i*r,j*d);
                float h=district.Ground(p.x,p.z);
                y=Max(y,h);yMin=Min(yMin,h);
                roofBounds.Encapsulate(Pivot(i*(r+eaves),j*(d+eaves)));
            }
            if(y-yMin>1.02f||yMin< -3.41f)throw new Exception("Steep plot "+no+" "+y+" "+yMin);
            foreach(var other in plots){
                float offset=Vector3.Distance(other.ClosestPoint(roofBounds.center),roofBounds.ClosestPoint(other.center));
                if(roofBounds.Intersects(other)||offset<.26f)throw new Exception("Touching roof "+no+" "+roofBounds+" "+other);
            }
            plots.Add(roofBounds);y+=.226f;
            const float floor=2.71f;
            float high=levels*floor;
            Vector3 P(float u,float h,float v)=>Pivot(u,v)+sky*(y+h);
            void Box(float u,float h,float v,float a,float b,float c,Color32 col){
                g.Beam(P(u-a*.5f,h,v),P(u+a*.5f,h,v),sky,c,b,col);
            }
            var walls=new[]{Wash(0x8F8068),Wash(0xB3A184),Wash(0x885344,4),Wash(0x6F6051),Wash(0xA6A094),Wash(0x9D8E79),Wash(0x643C30,4)};
            var accent=new[]{Wash(0x28322F,2),Wash(0x332C2A,2),Wash(0x20262B,2),Wash(0x482F28,2)};
            var lintel=accent[no%accent.Length];var finish=walls[no%walls.Length];
            float plinth=y-yMin+.38f;
            Box(0,-plinth*.5f,0,w+.2f,plinth,depth+.19f,dol);
            Box(0,high*.5f,0,w,high,depth,finish);
            Box(0,.067f,0,w+.09f,.139f,depth+.11f,dol);
            for(int j=1;j<levels;j++)Box(0,j*floor,0,w+.092f,.115f,depth+.086f,lintel);
            float lead=no%2==0?-1:1;float doorX=lead*(r-.887f);
            var doorway=P(doorX,0,d);
            Box(doorX,1.047f,d+.032f,1.084f,2.093f,.077f,charcoal);
            Box(doorX,1.01f,d+.079f,.881f,2.008f,.04f,timber);
            Box(doorX,1.46f,d+.104f,.63f,.54f,.032f,Wash(0x262C2A,5));
            Box(doorX+.31f,.99f,d+.127f,.048f,.43f,.047f,zinc);
            Box(doorX,2.186f,d+.383f,1.81f,.098f,.92f,lintel);
            Box(doorX,2.126f,d+.48f,.45f,.051f,.12f,opal);
            // A porch and the entry passage share the same datum.
            Box(doorX,-.113f,d+.365f,1.62f,.285f,.75f,dol);
            district.StepWalk(doorway+f*.756f,f,no);
            for(int j=0;j<levels;j++){
                float centreY=j*floor+1.39f;
                for(int wall=0;wall<4;wall++){
                    var face=wall==0?f:wall==1?-f:wall==2?right:-right;
                    var flat=Vector3.Cross(sky,face);float reach=wall<2?d:r;
                    float span=wall<2?w:depth;
                    bool front=wall==0;
                    int count=front&&j==0?1:span>4.76f?2:1;
                    for(int unit=0;unit<count;unit++){
                        float hor=front&&j==0?-lead*.681f:(unit-(count-1)*.5f)*span*.47f;
                        float width=front&&j==0?Min(2.12f,span*.44f):Min(1.87f,span*.342f);
                        float height=wall>=2&&no%3==1?.844f:1.21f;
                        var p=V(x,y+centreY-(wall==1?.097f:0),z)+face*(reach+.018f)+flat*hor;
                        bool on=((no*7+j*19+wall*5+unit*3)%13)<6;
                        var pane=on?Wash(0x232D32,6):Wash(0x192632,5);
                        void Panel(Vector3 pivot,float widthM,float heightM,float depthM,Color32 c){
                            g.Beam(pivot-flat*widthM*.5f,pivot+flat*widthM*.5f,sky,depthM,heightM,c);
                        }
                        Panel(p,width+.112f,height+.12f,.059f,charcoal);
                        var q=p+face*.032f;
                        g.Quad(q-flat*width*.5f-sky*height*.5f,q+flat*width*.5f-sky*height*.5f,q+flat*width*.5f+sky*height*.5f,q-flat*width*.5f+sky*height*.5f,face,pane,no*.42f,j*1.83f);
                        Panel(p+face*.047f,.046f,height,.039f,lintel);
                        Panel(p+face*.055f-sky*(height*.5f+.069f),width+.26f,.086f,.18f,lintel);
                    }
                }
            }
            if(ridge){
                float lift=R(.76f,1.21f);
                var dark=accent[(no+1)%accent.Length];
                Box(0,high,0,w+.32f,.184f,depth+.36f,timber);
                foreach(int b in new[]{-1,1}){
                    var e=high+.11f;
                    var a=P(-r-eaves,e,b*(d+eaves));
                    var q=P(r+eaves,e,b*(d+eaves));
                    var c=P(r+eaves,e+lift,0);var l=P(-r-eaves,e+lift,0);
                    g.Quad(a,q,c,l,sky,dark);
                    g.Beam(a,q,sky,.126f,.184f,dark);
                    g.Beam(a,l,right,.115f,.126f,dark);
                    g.Beam(q,c,right,.115f,.126f,dark);
                    for(int end=-1;end<=1;end+=2){
                        // Split each gable at its crown. A small flat fillet keeps a valid winding.
                        Vector3 foot=P(end*r,high+.041f,b*d),inner=P(end*r,high+.041f,0);
                        Vector3 top=P(end*r,e+lift+.007f,0),lip=P(end*r,e+lift*(eaves/(d+eaves))+.008f,b*d);
                        g.Quad(foot,inner,top,lip,right*end,finish);
                    }
                }
                g.Beam(P(-r-.29f,high+lift+.162f,0),P(r+.29f,high+lift+.162f,0),sky,.164f,.142f,zinc);
            }else{
                Box(0,high+.02f,0,w+.41f,.239f,depth+.36f,lintel);
                Box(0,high+.154f,0,w-.27f,.058f,depth-.25f,Wash(0x264039));
                foreach(int sign in new[]{-1,1}){
                    Box(0,high+.241f,(d-.058f)*sign,w,.184f,.153f,finish);
                    Box((r-.058f)*sign,high+.24f,0,.153f,.186f,depth-.247f,finish);
                }
                if(no%3!=1){
                    Box(-r+.991f,high+.631f,-d+.84f,1.49f,1.04f,1.34f,finish);
                    Box(-r+.991f,high+1.181f,-d+.84f,1.62f,.123f,1.39f,lintel);
                    Box(-r+.96f,high+.586f,-d+1.518f,.661f,.85f,.04f,zinc);
                }
                var tilt=Vector3.Lerp(sky,Vector3.back,.38f).normalized;
                for(int p=0;p<2;p++){
                    var a=P(r-1.13f,high+.62f,d-1.04f+p*(-1.55f));
                    g.Beam(a-right*.76f,a+right*.76f,tilt,1.37f,.055f,Wash(0x121F2F,7));
                    g.Beam(a-right*.36f-sky*.45f,a-right*.36f, right,.083f,.061f,zinc);
                    g.Beam(a+right*.36f-sky*.45f,a+right*.36f, right,.083f,.061f,zinc);
                }
            }
            // Downpipe, a modest exterior unit and a tiled string course catch raking sunlight.
            Box(-r+.107f,high*.5f,-d-.065f,.076f,high+.15f,.073f,zinc);
            Box(r+.185f,.57f,-.61f,.39f,.69f,.96f,Wash(0x8C8880,2));
            for(int k=0;k<3;k++)Box(r+.398f,.433f+k*.116f,-.61f,.037f,.041f,.741f,charcoal);
            for(int s=-1;s<=1;s+=2){
                float u=doorX+s*.974f;
                var st=Pivot(u,d+.9f);
                float len=s<0?u+r+.16f:r+.16f-u;
                if(len>.27f)district.Fence(st,st+right*s*len,.58f);
            }
            district.Hedge(Pivot(lead*-r*.91f,d+1.18f),R(.54f,1.02f));
            district.Hedge(Pivot(lead*r*.79f,-d-1.19f),R(.87f,1.43f));
        }
        sealed class PlotSide {
            readonly Headlands owner;
            public readonly int side;
            public readonly TopPatch ridge;
            public readonly Trim geo=new Trim();
            public readonly VillageSurface paving=new VillageSurface();
            public readonly VillageSurface service=new VillageSurface();
            readonly Vector3 up=Vector3.up;
            public float Ground(float x,float z)=>Max(owner.ground.Height(x,z,-15),Max(ridge.Height(x,z,-20),owner.hallasan.Height(x,z,-20)));
            public float Axis(float z){
                float turn=Smooth(-16,8,z),join=Smooth(7,20,z);
                return side*(side>0?Lerp(65.31f+2.62f*turn+.524f*Sin(.236f*z+1.44f),67.76f,join):
                                    Lerp(62.58f-1.44f*turn+.723f*Sin(.203f*z-.752f),63.443f,join));
            }
            public PlotSide(Headlands a,int direction,TopPatch slope){owner=a;side=direction;ridge=slope;}
            // The short wind-protected lanes meet the gaps between the existing stone verge walls.
            float Threshold(float x){
                float lo=18,hi=26;
                for(int k=0;k<17;k++){
                    float z=(lo+hi)/2;
                    if(owner.highway.Height(x,z,-98)>-5)hi=z;else lo=z;
                }
                return hi;
            }
            float Approach(float x,float z){
                float ground=Ground(x,z);
                float elevation=owner.ground.Height(Axis(z),z,-10);
                // The dense centre line follows local grade. Raise the shoulder on the
                // uphill side to keep the driveway out of the rough shoulder.
                float bed=Max(elevation+.113f,ground+.047f);
                if(z<16)return bed;
                float entry=Threshold(x);
                float top=owner.highway.Height(x,entry+.022f,-100);
                if(top< -5)throw new Exception("No sidewalk tie at "+x+", "+entry);
                float ratio=Smooth(16,entry,z);
                float y=Lerp(bed,top+.006f,ratio);
                return Max(y,ground+.016f);
            }
            public void Pave(){
                var a=new Vector3[6];var b=new Vector3[6];
                var offsets=new[]{-2.03f,-1.85f,-1.72f,1.32f,1.48f,2.03f};
                int[] tags={VillageSurface.Kerb,VillageSurface.Gutter,VillageSurface.Lane,VillageSurface.Kerb,VillageSurface.Alley};
                float[] fronts=offsets.Select(u=>Threshold(Axis(24)+side*u*.744f)+.017f).ToArray();
                float prev=0,run=0;
                for(int i=0;i<=79;i++){
                    for(int j=0;j<a.Length;j++){
                        float z=i<=66?Lerp(-16.8f,17,i/66f):Lerp(17,fronts[j],(i-66)/13f);
                        float neck=Smooth(16f,21f,z);
                        float x=Axis(z)+side*offsets[j]*Lerp(1,.744f,neck);
                        float y=Approach(x,z)+(j<2||j>3?.012f:0)*(1-neck);
                        b[j]=V(x,y,z);
                    }
                    if(i>0){
                        run+=Vector3.Distance(b[2],a[2]);
                        for(int j=0;j<tags.Length;j++)
                            paving.Strip(a[j],a[j+1],b[j],b[j+1],tags[j],prev,run,offsets[j],offsets[j+1]);
                        var down=Vector3.down*.61f;
                        foreach(int j in new[]{0,5})paving.Strip(a[j]+down,a[j],b[j]+down,b[j],VillageSurface.Rock,prev,run,0,.61f);
                        prev=run;
                    }
                    if(i==0)paving.Strip(b[0],b[0]-up*.55f,b[5],b[5]-up*.55f,VillageSurface.Rock,0,4,0,.55f);
                    (a,b)=(b,a);
                }
                for(int k=0;k<4;k++){
                    float z=-14.93f+k*10.29f+owner.R(-.63f,.63f);
                    int s=(k%2==1?1:-1)*side;
                    float x=Axis(z)+s*2.213f;
                    service.Lamp(V(x,Ground(x,z)-.072f,z),Vector3.left*s,4.04f);
                }
                var end=V(Axis(-16.94f),0,-17.03f);
                Fence(end-Vector3.right*2.4f,end+Vector3.right*2.4f,.81f);
            }
            public int connected;
            public void StepWalk(Vector3 start,Vector3 f,int no){
                float dist=0;
                float sideRoad=Sign(start.x-Axis(start.z));
                while(dist<6f){
                    var p=start+dist*f;
                    if(Abs(p.x-Axis(p.z))<=2.031f)break;
                    dist+=.048f;
                }
                if(dist>=6)throw new Exception("No lane link "+no);
                var end=start+dist*f;
                end.x=Axis(end.z)+sideRoad*2.018f;
                end.y=Approach(end.x,end.z)+(sideRoad*side>0?.012f:0);
                float dh=start.y-end.y;
                if(dh<-.06f||dh>1.52f||dist<.27f)throw new Exception("Threshold height change "+no+" delta="+dh+" horizontal="+dist);
                int count=Max(1,CeilToInt(Max(.01f,dh)/.164f));
                var run=end-start;run.y=0;
                for(int k=0;k<count;k++){
                    float t0=k/(float)count,t1=(k+1)/(float)count;
                    float drop=dh*(count==1?.44f:(k+1f)/count);
                    var a=start+run*t0-up*(drop+.012f);
                    var b=start+run*t1-up*(drop+.012f);
                    if(k==0)a-=f*.021f;
                    var dir=(b-a).normalized;
                    var c=(a+b)*.5f;
                    float rise=Max(.27f,c.y-Ground(c.x,c.z)+.28f);
                    geo.Beam(a-up*rise*.5f,b-up*rise*.5f,up,1.226f,rise,Wash(0x615B4F,1));
                }
                connected++;
            }
            public void Fence(Vector3 a,Vector3 b,float top){
                int count=Max(1,CeilToInt(Vector3.Distance(a,b)/1.4f));
                for(int k=0;k<count;k++){
                    var l=Vector3.Lerp(a,b,k/(float)count);var r=Vector3.Lerp(a,b,(k+1f)/count);
                    l.y=Ground(l.x,l.z)+top*.5f-.107f;r.y=Ground(r.x,r.z)+top*.5f-.107f;
                    geo.Beam(l,r,up,.26f,top+.214f,owner.dol);
                    var fill=up*(top*.5f+.116f);
                    geo.Beam(l+fill,r+fill,up,.294f,.085f,owner.zinc);
                }
            }
            public void Hedge(Vector3 p,float h){
                float y=Ground(p.x,p.z);
                if(Abs(Axis(p.z)-p.x)<2.51f)return;
                p.y=y;
                owner.PlantLot(p,h);
            }
        }
        void PlantLot(Vector3 p,float h){
            var p0=V(p.x,0,p.z);
            float room=Sqrt(plots.Min(b=>b.SqrDistance(p0)));
            float reach=Min(h*R(1.06f,1.66f),room*1.21f);
            if(reach<.31f)return;
            Plant(p.x,p.z,Min(h,room*1.68f),reach,R(-1.38f,1.56f),false,false,p.y);
        }
        void PineOrchard(PlotSide district,Material mat){
            int side=district.side;
            for(int i=0;i<2980;i++){
                float x=side*R(61,185),z=R(-25,97);
                float top=district.ridge.Height(x,z,-20f);
                if(top< -3.72f)continue;
                float y=district.Ground(x,z);
                if(top<y-.21f||highway.Height(x,z,-80)>-45f)continue;
                if(Abs(x)<94&&z>18.08f&&z<37.2f)continue;
                if(Abs(x)<80&&z> -17.3f&&z<38)continue;
                if(Abs(x)<81&&z>=37&&z<45)continue;
                // Reserve the crest line as a patchy belt instead of identical spheres.
                float patch=PerlinNoise(83.4f+x*.052f,z*.064f+53);
                float field=PerlinNoise(103.18f+x*.145f,z*.142f+73.41f);
                float exposure=Smooth(-3.16f,6.21f,y);
                if(patch*.85f+field*.41f+.13f*exposure<R(.28f,.92f))continue;
                float h=R(2.6f,5.9f)*(.72f+.69f*patch)*(.79f+.24f*exposure);
                bool pine=R(0,1)<(.72f-.42f*patch+.11f*field);
                bool scrub=R(0,1)<.24f;
                if(scrub)h*=.62f;
                Plant(x,z,h,h*(pine?R(.71f,1.13f):R(.84f,1.48f)),R(-1.5f,1.5f),pine,!scrub,y);
            }
            for(int i=0;i<210;i++){
                float u=R(48.4f,89.91f),x=u*side,z=R(-22,20.73f);
                float y=district.Ground(x,z);
                if(y>1.76f||y< -2.92f||z> -16.8f&&Abs(x-district.Axis(z))<3.48f)continue;
                if(Abs(x)<58&&z> -7.8f&&z<8.68f)continue;
                if(Abs(x)<53&&z>=7)continue;
                var p=V(x,0,z);
                float safe=plots.Min(b=>b.SqrDistance(p));
                if(safe<2.47f)continue;
                if(z> -16&&Abs(district.Axis(z)-x)<8f)continue;
                bool high=safe>5.3f&&R(0,1)>.62f;
                float h=high?R(2.61f,5.25f):R(.74f,2.15f);
                Plant(x,z,h,h*(high?.92f:1.38f),R(-1.5f,1.5f),high&&R(0,1)>.41f,high,y);
            }
            var forest=new Mesh{name=side<0?"Western pine glens":"Eastern camellia glens"};
            forest.SetVertices(leaves);forest.SetUVs(0,sheet);forest.SetUVs(1,windAxis);
            forest.SetColors(tints);forest.SetTriangles(fans,0);
            var bounds=forest.bounds;bounds.Expand(.27f);forest.bounds=bounds;
            var node=IslandDrive.Model(forest.name,laneParent,IslandDrive.Save(forest,F+forest.name+".asset"),mat);
            node.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            Debug.Log("RIDGE "+side+" trees="+trees+" shrubs="+low+" faces="+fans.Count/3);
            leaves.Clear();tints.Clear();windAxis.Clear();fans.Clear();sheet.Clear();trees=low=0;
        }
        void ShapeDistrict(int side,Material home,Material paving,Material forest){
            string title=side<0?"Western":"Eastern";
            var h=TerracedSlope(side,title);
            rear[side<0?0:1]=h;var a=new PlotSide(this,side,h);
            a.Pave();
            int number=side<0?0:10;
            var homes=side<0?new (float z,int bank,float offset,float w,float depth,int floors,float skew,bool ridge)[]{
               (17.14f,-1,7.21f,5.26f,4.77f,1,2,true),
               (9.86f,-1,6.45f,5.07f,4.1f,2,-3,false),
               (2.67f,-1,6.37f,4.71f,4.22f,1,-5,true),
               (-4.42f,-1,6.25f,5.41f,4.78f,1,4,false),
               (-11.95f,-1,7.74f,5.17f,4.22f,2,-4,false),
               (15.9f,1,6.72f,5.13f,4.28f,1,2,false),
               (8.94f,1,7.44f,5.04f,4.46f,2,4,true),
               (2.11f,1,6.41f,4.7f,4.22f,1,-2,false),
               (-5.19f,1,7.69f,5.45f,4.66f,1,-3,true),
               (-12.73f,1,6.33f,5.02f,4.00f,1,5,false)
            }:new (float z,int bank,float offset,float w,float depth,int floors,float skew,bool ridge)[]{
               (18.08f,-1,6.47f,5.01f,4.53f,2,4,false),
               (10.66f,-1,7.71f,5.36f,4.63f,1,-2,true),
               (3.46f,-1,6.18f,4.92f,4.22f,2,2,false),
               (-3.97f,-1,6.23f,5.18f,4.08f,1,-5,false),
               (-11.73f,-1,6.44f,5.54f,4.57f,1,2,true),
               (16.96f,1,7.71f,5.12f,4.82f,1,-3,true),
               (9.55f,1,6.83f,5.42f,4.28f,1,2,false),
               (2.31f,1,6.21f,5.02f,4.66f,2,3,false),
               (-4.61f,1,7.34f,4.72f,4.11f,1,4,true),
               (-12.55f,1,7.29f,5.62f,4.72f,1,-3,false)
            };
            foreach(var b in homes)Neighbour(a,b.z,b.bank,b.offset,b.w,b.depth,b.floors,number++,b.skew,b.ridge);
            if(a.connected!=10)throw new Exception("Incomplete branch");
            foreach(int bank in new[]{-1,1}){
                float z0=bank==-1?-16.1f:-16.86f;
                float x0=bank==-1?4.55f:6.62f;
                for(int j=0;j<3;j++){
                    var p=V(a.Axis(z0)+side*bank*(x0+j*1.24f),0,z0);
                    p.y=a.Ground(p.x,p.z);
                    PlantLot(p,1.46f);
                }
            }
            TreesByHomes(a);var houses=IslandDrive.Model(title+" terrace Homes",laneParent,a.geo.Bake(title+" stone courtyard fronts"),home);
            houses.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            var way=a.paving.Build(side<0?"Gamsu hinterland lanes":"Gamsu firth lanes",F,laneParent,paving,a.service.lamps);
            way.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            var lamp=a.service.Build(title+" lane lanterns",F,laneParent,paving,a.service.lamps);
            lamp.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            PineOrchard(a,forest);
            Debug.Log("TERRACE "+side+" entrances="+a.connected+" triangles="+a.geo.ix.Count/3);
        }
        readonly TopPatch[] rear=new TopPatch[2];
        void HeightForTrail(){
            var tr=T("SwitchbackTrailLights");
            var f=tr.GetComponent<MeshFilter>();
            var mesh=Object.Instantiate(f.sharedMesh);var pts=mesh.vertices;
            var mats=tr.GetComponent<MeshRenderer>().sharedMaterials;
            int mid=Array.FindIndex(mats,m=>m.name=="TrailGlass");
            if(mid<0)throw new Exception("Missing trail material");
            var ix=mesh.GetTriangles(mid);
            var shifts=new List<Vector3>();
            var anchors=new List<Vector3>();
            int held=0;
            for(int i=0;i<ix.Length;i+=36){
                var box=new Bounds(tr.TransformPoint(pts[ix[i]]),Vector3.zero);
                for(int j=0;j<36;j++)box.Encapsulate(tr.TransformPoint(pts[ix[i+j]]));
                if(box.size.x>.36f||box.size.z>.36f)throw new Exception("Trail fixture layout changed");
                var p=box.center;
                float hill=rear[p.x>0?1:0].Height(p.x,p.z,-100);
                var q=V(p.x,Max(hill,Max(hallasan.Height(p.x,p.z,-100),ground.Height(p.x,p.z,-100))),p.z);
                if(q.y<-.5f||anchors.Any(a=>(q-a).sqrMagnitude<2.81f)){
                    shifts.Add(Vector3.positiveInfinity);continue;
                }
                anchors.Add(q);
                shifts.Add(q+sky*.91f-p);held++;
            }
            var tagged=new HashSet<int>();
            for(int sub=0;sub<mesh.subMeshCount;sub++){
                var idx=mesh.GetTriangles(sub);var kept=new List<int>();
                if(idx.Length!=shifts.Count*36)throw new Exception("Incomplete lamp");
                for(int k=0;k<idx.Length;k++){
                    var shift=shifts[k/36];if(float.IsInfinity(shift.y))continue;
                    int i=idx[k];kept.Add(i);
                    if(tagged.Add(i))pts[i]+=tr.InverseTransformVector(shift);
                }
                mesh.SetTriangles(kept,sub,false);
            }
            mesh.vertices=pts;mesh.RecalculateBounds();mesh.name="Ridge walk marker datum";
            f.sharedMesh=IslandDrive.Save(mesh,F+mesh.name+".asset");Record(f);
            Debug.Log("RIDGE markers="+held+" original="+shifts.Count);
        }
        void TreesByHomes(PlotSide a){
            var saplings=new IslandOrchard(true){coastalSprays=true};
            int s=a.side;
            var spots=s<0?new Vector3[]{
                V(-51.5f,4.32f,17.86f),V(-50.6f,4.71f,12.26f),V(-47.93f,3.76f,16.32f),
                V(-50.57f,4.25f,-6.13f),V(-54.53f,4.91f,-18.93f),V(-69.2f,4.32f,-18.7f),
                V(-73.86f,4.28f,5.62f),V(-74.94f,3.25f,16.91f),V(-72.93f,3.81f,-1.92f)
            }:new Vector3[]{
                V(49.68f,4.22f,14.5f),V(53.53f,4.37f,19.82f),V(55.04f,4.16f,11.61f),
                V(49.34f,3.48f,19.8f),V(54.18f,4.43f,-12.74f),V(62.56f,4.54f,-17.58f),
                V(78.74f,4.32f,-1.75f),V(78.83f,3.33f,6.72f),V(79.21f,4.52f,-10.6f)
            };
            int count=0;
            for(int k=0;k<spots.Length;k++){
                var p=spots[k];float h=p.y;p.y=0;
                float gap=Sqrt(plots.Min(b=>b.SqrDistance(p)));
                h=Min(h,(gap-.38f)*1.57f);
                if(h<2.41f||highway.Height(p.x,p.z,-60)>-40)continue;
                p.y=a.Ground(p.x,p.z)-.078f;
                saplings.Tree(p,h,k%4==0?1:k%3==0?2:0);count++;
            }
            var grove=saplings.CanopyMesh();
            grove.name=(s>0?"Eastern":"Western")+" lane cherries";
            var obj=IslandDrive.Model(grove.name,laneParent,IslandDrive.Save(grove,F+grove.name+".asset"),
                                        T("Cherry, ginkgo and maple").GetComponent<MeshRenderer>().sharedMaterial);
            obj.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            if(s==1){
                a.Fence(V(45.76f,0,21.01f),V(47.78f,0,18.04f),.6f);
                a.Fence(V(47.78f,0,18.04f),V(47.41f,0,10.42f),.61f);
                a.Fence(V(47.41f,0,10.42f),V(56.86f,0,10.83f),.56f);
                a.Fence(V(56.86f,0,10.83f),V(56.59f,0,21.66f),.63f);
                a.Fence(V(56.59f,0,21.66f),V(49.46f,0,21.14f),.6f);
            }else{
                a.Fence(V(-53.45f,0,19.94f),V(-47.16f,0,19.58f),.54f);
                a.Fence(V(-52.1f,0,-17.66f),V(-51.42f,0,-3.2f),.69f);
            }
            Debug.Log("BLOSSOM plot trees="+count);
        }

        public void Neighbourhood(JejuTimeWeatherController wx){
            ground=new TopPatch(T("Jeju_Hillside_Terrain"));
            highway=new TopPatch(T("Seolchon lanes"));
            TrimOuterKerb();FloraScreen();
            laneParent=New("Two hillside lanes",Vector3.zero);
            var source=T("Village sills W coast").GetComponent<MeshRenderer>().sharedMaterial;
            var skin=new Material(Shader.Find("Jeju/Outlying terraces")){name="Street terrace finishes"};
            foreach(string slot in new[]{"_Wood","_Stone","_Lime"}){
                if(!source.GetTexture(slot))throw new Exception("Street textures missing "+slot);
                skin.SetTexture(slot,source.GetTexture(slot));
            }
            skin=IslandDrive.Save(skin,F+skin.name+".mat");
            var lane=T("Seolchon lanes").GetComponent<MeshRenderer>().sharedMaterial;
            var surface=IslandDrive.Save(new Material(lane){name="Hamlet paving"},F+"Hamlet paving.mat");
            ShapeDistrict(-1,skin,surface,wx.islandWoodland); ShapeDistrict(1,skin,surface,wx.islandWoodland);
            HeightForTrail();
            // The new contact field goes on the new materials only.
            var shade=new LaneHorizon();
            foreach(var r in Object.FindObjectsOfType<MeshRenderer>().Where(m=>m.enabled&&m.GetComponent<MeshFilter>()))shade.Scan(r);
            var daylight=shade.Bake("Outer lane daylight");
            foreach(var m in new[]{surface,skin,T("Jeju_Hillside_Terrain").GetComponent<MeshRenderer>().sharedMaterial}){
                m.SetTexture("_LaneDaylight",daylight);Record(m);AssetDatabase.SaveAssetIfDirty(m);
            }
            wx.villageSurfaces=wx.villageSurfaces.Concat(new[]{skin,surface}).Distinct().ToArray();
            wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Concat(new[]{skin,surface}).Distinct().ToArray();
            Sync(wx);
            Debug.Log("HILLSIDE homes="+plots.Count+" overlap=0");
        }
    }
 }
}

