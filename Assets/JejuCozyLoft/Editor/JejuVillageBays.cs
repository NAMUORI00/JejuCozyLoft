using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;
using Trim=JejuWaterfront.Trim;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    // Horizontal courses are baked separately from the trim. No vehicle
    // animation, additional materials or texture copies are needed here.
    sealed partial class LaneBays
    {
        readonly GableWalk g=new GableWalk();
        readonly Trim paving=new Trim();
        Trim t=>g.stone;
        readonly GroundPatch soil=new GroundPatch(StreetMesh("Jeju_Hillside_Terrain").transform);
        static readonly Vector3 x=Vector3.right,y=Vector3.up,z=Vector3.forward;
        readonly Color32 cast=GableWalk.Swatch(0x46443f,1),steel=GableWalk.Swatch(0x807b73,1),
            white=GableWalk.Swatch(0xcfc4ae,1),amber=GableWalk.Swatch(0xd7a249,1),rubber=GableWalk.Swatch(0x302e2d,1);
        Vector3[] coast;
        Vector3 Edge(int k)=>coast[k*10+8];
        void Pave(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int id)
        {
            // Split a bend at its shared diagonal to give a single continuous
            // ramp even where the lane falls away across the slope.
            void Tri(Vector3 q,Vector3 r,Vector3 s)
            {
                Vector3 normal=Vector3.Cross(r-q,s-q);
                if(Abs(normal.y)<.000001f)return;
                if(normal.y<0){var swap=r;r=s;s=swap;normal=-normal;}
                normal.Normalize();
                foreach(var p in new[]{q,r,s}){
                    paving.ix.Add(paving.v.Count);
                    paving.v.Add(p);paving.n.Add(normal);
                    paving.uv.Add(new Vector2(p.x*.997f+p.z*.083f,p.z*.997f-p.x*.083f));
                    paving.paint.Add(new Color32((byte)(id*16),0,0,255));
                }
            }
            Tri(a,b,c);Tri(a,c,d);
        }
        void Wall(Vector3 a,Vector3 b,Vector3 outward,float deep=1.142f)
        {
            t.Quad(a,b,b-y*deep,a-y*deep,outward,g.baseRock);
        }
        void Kerb(Vector3 a,Vector3 b,float rise=.142f,float width=.139f)
        {
            Vector3 d=(b-a).normalized;
            t.Beam(a+y*(rise*.5f-.044f)-d*.0031f,b+y*(rise*.5f-.044f)+d*.0031f,y,width,rise+.082f,g.lava,.011f);
            t.Beam(a+y*rise+d*.0021f,b+y*rise-d*.0021f,y,width+.026f,.051f,g.coping,.009f);
        }
        void Drain(Vector3 a,Vector3 b,float width=.139f)
        {
            var axis=(b-a).normalized;
            var cross=Vector3.Cross(y,axis).normalized;
            float len=Vector3.Distance(a,b);
            t.Beam(a-y*.012f,b-y*.012f,y,width,.041f,cast,.004f);
            foreach(int s in new[]{-1,1}){
                var q=cross*(s*(width*.5f-.009f))+y*.0075f;
                t.Beam(a+q,b+q,y,.014f,.011f,steel);
            }
            int n=Max(2,FloorToInt(len/.046f));
            for(int j=0;j<n;j++){
                var p=Vector3.Lerp(a,b,(j+.5f)/n)+y*.0081f;
                var d=cross*(width*.5f-.011f);
                t.Beam(p-d,p+d,y,.018f,.0097f,steel);
            }
        }
        void Dash(Vector3 a,Vector3 b,float width=.058f)
        {
            t.Beam(a-y*.004f,b-y*.004f,y,width,.019f,white,.003f);
        }
        void Move(string name,Vector3 offset)
        {
            var obj=StreetMesh(name).transform;
            obj.position+=offset;
            Record(obj);
        }
        void LowerGutter()
        {
            var gutter=StreetMesh("Gamsu coastal road");
            var mesh=O.Instantiate(gutter.sharedMesh);
            coast=mesh.vertices;
            if(coast.Length<1730||Abs(Edge(73).x+9.64f)>.04f)throw new Exception("Check the harbour bend");
            // Ease into both the public side lane and the parallel bay.
            // Keep the drainage slot and the coast-side promenade intact.
            for(int k=70;k<=87;k++){
                float u=Min(1,Min((k-69)*.5f,(88-k)*.5f));
                coast[k*10+7].y-=.058f*u;
                coast[k*10+8].y-=.056f*u;
            }
            mesh.vertices=coast;mesh.RecalculateBounds();
            BindRefit(gutter,RefitMesh(mesh,"Harbour dropped kerb"));
            var gcol=gutter.GetComponent<MeshCollider>();
            if(!gcol)throw new Exception("Harbour surface requires collision");
            if(gcol.sharedMesh!=gutter.sharedMesh){
                var lowered=O.Instantiate(gcol.sharedMesh);
                var old=lowered.vertices;
                if(old.Length!=1730)throw new Exception("Check coastal solid");
                for(int k=70;k<=87;k++)for(int j=7;j<=8;j++){
                    int n=k*10+j;
                    if(Vector3.Distance(old[n],coast[n])>.079f)
                        throw new Exception("Harbour surface gap "+k);
                    old[n]=coast[n];
                }
                lowered.vertices=old;lowered.RecalculateBounds();
                gcol.sharedMesh=RefitMesh(lowered,"Dropped kerb collision");Record(gcol);
            }
        }

        void LaneMouth()
        {
            var f=StreetMesh("Seolchon lanes");
            var mesh=f.sharedMesh;
            var v=InStreet(f.name);
            if(v.Length!=8000||Abs(v[7392].x+11.323f)>.01f)throw new Exception("Check the side lane");
            // Old connector is a single skew quad spanning over the gutter.
            var m=WithoutParts(mesh,(slot,a,b,c)=>a>=7392&&a<7396);
            BindRefit(f,RefitMesh(m,"Market lane opening"));
            var guard=f.GetComponent<MeshCollider>();
            if(guard && guard.sharedMesh!=f.sharedMesh){
                var shape=guard.sharedMesh;
                Debug.Log("BAY_PAVING physical "+shape.vertexCount+" "+shape.name);
                if(shape.vertexCount>=7396 && (shape.vertices[7392]-v[7392]).sqrMagnitude<.0009f)
                    guard.sharedMesh=RefitMesh(WithoutParts(shape,(slot,i,j,k)=>i>=7392&&i<7396),"Market entry collision");
                else throw new Exception("Unexpected market solid");
                Record(guard);
            }
            Vector3 a=v[7392],b=v[7393];
            Vector3 left=Edge(71);
            for(int k=71;k<75;k++){
                float p=(k-71)/4f;
                Pave(Vector3.Lerp(a,b,p),Vector3.Lerp(a,b,p+.25f),Edge(k+1),Edge(k),0);
            }
            Pave(b,Edge(75),Layby(75,4),Layby(75,4),0);
            // Complete the truncated footway round the inside of the bend.
            var at=v[7379];var outAt=v[7382];
            var corner=a+V(-.791f,.069f,.291f);
            var tip=Edge(70);
            Pave(at,outAt,corner,a+y*.07f,2);Pave(a+y*.07f,corner,tip,left,2);
            Wall(at,a+.07f*y,x);Wall(a+.07f*y,left,x);
            Wall(outAt,corner,-x);Wall(corner,tip,-x);
            Kerb(outAt,corner,.107f);Kerb(corner,tip,.061f);
            Drain(Vector3.Lerp(left,Edge(72),.148f)+z*.095f,
                Vector3.Lerp(left,Edge(72),.874f)+z*.095f);
        }
        // The existing bay is cambered by 2.4 percent across its width.
        static float Level(float X,float Z)=>-.00454314f*X+.024f*Z-3.833988f;
        Vector3 Upper(float X,float Z)=>V(X,Level(X,Z),Z);
        Vector3 Layby(int k,int j){
            var a=Edge(k);float u=j/4f;
            float taper=k==75?.84f:k==76?.215f:k==86?.78f:k==85?.185f:0;
            float X=a.x-u*.192f;
            float Z=Lerp(a.z,-28.133f+.083f*X-3.129f*taper,u);
            float h=Lerp(a.y,Level(X,Z),Clamp01(1.91f*j));
            return V(X,h,Z);
        }
        void LowerSpace()
        {
            // A real set-down parallel to the harbour. The strip starts
            // exactly on the back edge of the gutter, including both tapers.
            for(int k=75;k<86;k++){
                for(int j=0;j<4;j++)Pave(Layby(k,j),Layby(k+1,j),Layby(k+1,j+1),Layby(k,j+1),5);
                Vector3 a=Layby(k,4),b=Layby(k+1,4);
                Wall(a,b,z,1.35f);
                Kerb(a,b,.156f);
                if(k<77||k>=84)continue;
                Vector3 bank=a+z*.436f;Vector3 far=b+z*.436f;
                bank.y=Max(a.y+.073f,soil.Height(bank.x,bank.z,-50));
                far.y=Max(b.y+.073f,soil.Height(far.x,far.z,-50));
                t.Quad(a+y*.093f,b+y*.093f,far,bank,y,g.peat);
                Wall(bank,far,z);
                if(k==77)Wall(a,bank,-x);
                if(k==83)Wall(b,far,x);
                Vector3 plant=.25f*(a+b+far+bank)+y*.038f+x*.131f*Sin(k*72);
                g.Grass(plant,.22f+.093f*Sin(k*3),k);
                if(k%3==1)g.Clover(plant,.182f,k);
            }
            Wall(InStreet("Seolchon lanes")[7393],Layby(75,4),-x);Wall(Layby(86,0),Layby(86,4),x);
            for(int k=77;k<84;k++){
                var a=Layby(k,1);var b=Layby(k+1,1);
                if(k==78||k==83)Drain(a,b);else if(k%2==1)Dash(a,Vector3.Lerp(a,b,.517f));
            }
            foreach(int s in new[]{-1,1}){
                float xx=-4.537f+s*2.652f;
                var p=Upper(xx,-29.089f+.083f*xx);
                var dir=V(.994f,-.00254f,.083f);
                var normal=V(-.083f,.024f,.995f);
                Dash(p-normal*1.066f,p+normal*(s<0?.247f:.711f));
                Dash(p-normal*1.066f,p-normal*1.066f-s*dir*.48f);
            }
            Move("Bay crossover",V(.633f,-.0054f,.053f));
        }

        void UpperSpace()
        {
            var lay=StreetMesh("HarborLaybys");
            var p=InStreet(lay.name);
            if(p.Length!=1176)throw new Exception("Check road cut");
            var remaining=WithoutParts(lay.sharedMesh,(id,a,b,c)=>id!=0||a>=294);
            remaining.subMeshCount=1;
            var mr=lay.GetComponent<MeshRenderer>();mr.sharedMaterials=new[]{mr.sharedMaterial};Record(mr);
            BindRefit(lay,RefitMesh(remaining,"Uphill pull-in"));
            var padCollision=lay.GetComponent<MeshCollider>();
            if(!padCollision)throw new Exception("Missing original parking collider");
            padCollision.sharedMesh=lay.sharedMesh;
            Record(padCollision);
            // The old bank was a dark polygon dropping off into thin air.
            // A stepped retaining wall now seats the outer edge on the hill.
            for(int k=0;k<48;k++){
                var a=p[245+k];var b=p[246+k];
                Wall(a,b,z*-1.0f);
                if(k<3 || k>=45)continue;
                var d=Vector3.Cross(y,b-a).normalized;
                Kerb(a+d*.032f,b+d*.032f,k<6||k>41?.061f:.123f,.108f);
                if(k%3==1 || k%5==0 || k<7 || k>40)continue;
                var q=a+d*(.328f+.157f*Cos(k*2.69f));
                float ground=soil.Height(q.x,q.z,-20);
                if(ground>q.y-.08f||ground<q.y-1.21f)continue;
                q.y=ground-.038f;
                g.Grass(q,.274f+.069f*Sin(k*4),k+60);
                if(k%3==1)g.Clover(q,.173f,k+21);
            }
            foreach(int at in new[]{11,31})Drain(p[at+49],p[at+52],.113f);
            Move("CoastCasper",V(-.417f,-.0485f,-.259f));
        }

        void East()
        {
            var f=StreetMesh("EastPullOff");
            var src=f.sharedMesh;
            var m=O.Instantiate(src);var v=m.vertices;
            if(v.Length!=216)throw new Exception("Eastern market bay");
            // Keep the original crossfall under both axles. Extend the short
            // wedge behind the rear to leave enough hard standing for a bumper.
            for(int i=0;i<v.Length;i++){
                if(Abs(v[i].x-27.32f)>.03f)continue;
                float u=Clamp01((v[i].z-7.016f)/.945f);
                bool face=v[i].z<6.791f;
                if(u>.805f)continue;
                float z0=Lerp(4.63f,7.725f,Clamp01(u/.75f));
                float y0=Lerp(-.338f,-.259f,Pow(Clamp01(u/.75f),2.35f));
                v[i]=V(v[i].x,face?-.446f:y0,face?4.308f:z0);
            }
            m.vertices=v;m.RecalculateBounds();
            BindRefit(f,RefitMesh(m,"Eastern yard apron"));
            var apron=f.GetComponent<MeshCollider>();
            if(apron){apron.sharedMesh=f.sharedMesh;Record(apron);}
            var srcPt=V(26.338f,-.343f,4.458f);
            var at=V(27.315f,-.338f,4.63f);
            Kerb(V(24.678f,-.315f,3.694f),srcPt,.105f);
            Kerb(srcPt,at,.105f);
            Kerb(at,V(27.343f,-.314f,6.232f),.101f);
            // Compensate for the slope in the mesh with a simple cut stone toe.
            Wall(at,V(27.343f,-.314f,6.232f),x,.29f);
            // A line of bricks sweeps away from the shopfront at the rear end.
            var delta=V(-.19f,.0093f,.274f);
            Move("SportageInBay",delta);Move("Slip road alloy and tyres",delta);
            var east=new GroundPatch(f.transform);
            Vector3 At(float u,float w)=>V(u,east.Height(u,w,-.68f),w);
            Drain(At(23.261f,7.432f),At(24.035f,7.432f));
            Dash(At(22.39f,6.886f),At(22.39f,7.236f));
            Dash(At(22.39f,7.236f),At(22.916f,7.236f));
            Dash(At(27.017f,7.197f),At(27.017f,6.81f));
            Dash(At(27.017f,7.197f),At(26.524f,7.197f));
        }

        public void Build()
        {
            LowerGutter();
            LaneMouth();
            LowerSpace();
            UpperSpace();
            East();
            var root=GameObject.Find("Quay masonry and shutters").transform.parent;
            IslandDrive.Model("Ashlar walls and gullies",root,t.Bake("Drains and retaining stone"),M("Breeze through the cuttings"));
            var pad=IslandDrive.Model("Curved layby and market entry",root,paving.Bake("Quayside paver infills"),
                StreetMesh("Seolchon lanes").GetComponent<MeshRenderer>().sharedMaterial);
            pad.gameObject.AddComponent<MeshCollider>().sharedMesh=pad.GetComponent<MeshFilter>().sharedMesh;
            Physics.SyncTransforms();
            Debug.Log("BAY_PAVING: "+t.ix.Count/3+" small fittings, "+paving.ix.Count/3+" apron triangles");
        }
    }
    public static void FitCoastBays()
    {
        if(GameObject.Find("Ashlar walls and gullies"))return;
        new LaneBays().Build();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
}
