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
    static MeshFilter StreetMesh(string id)
    {
        var target=GameObject.Find(id);
        if(!target || !target.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh)
            throw new InvalidOperationException("Street mesh not found "+id);
        return filter;
    }

    static Vector3[] InStreet(string id)
    {
        var f=StreetMesh(id);
        return f.sharedMesh.vertices.Select(f.transform.TransformPoint).ToArray();
    }

    // Cull complete indexed features. Do not edit or reimport any of the shared
    // source meshes. Unused vertex attributes and lightmap UVs stay intact.
    static Mesh WithoutParts(Mesh src,Func<int,int,int,int,bool> remove)
    {
        var clone=O.Instantiate(src);
        for(int m=0;m<src.subMeshCount;m++)
        {
            var tri=src.GetTriangles(m);
            int n=0;
            for(int k=0;k<tri.Length;k+=3)
            {
                if(remove(m,tri[k],tri[k+1],tri[k+2]))continue;
                tri[n++]=tri[k];tri[n++]=tri[k+1];tri[n++]=tri[k+2];
            }
            clone.SetTriangles(tri,0,n,m,false);
        }
        return clone;
    }

    // The masonry material packs the finish in alpha. Keep the tessellation
    // shared across cross sections so there are no overlapping horizontal caps.
    sealed class GableWalk
    {
        public static Color32 Swatch(int hex,int kind=12)
        {
            Color c=new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
            c=c.linear;c.a=kind/16f;return c;
        }
        public readonly Trim stone=new Trim(),path=new Trim();
        static readonly Vector3 up=Vector3.up;
        public readonly Color32 lava=Swatch(0x595852),baseRock=Swatch(0x65625a),
            coping=Swatch(0x817c71,0),stair=Swatch(0xada592,0),
            ash=Swatch(0x827e72),peat=Swatch(0x55493b,6),
            joint=Swatch(0x46443e,1),reed=Swatch(0x687044,1);
        public readonly Vector3[] shore=InStreet("Gamsu coastal road");
        public Vector3 Edge(int k)=>shore[k*10+1];
        public Vector3 Sea(int k)=>Vector3.ProjectOnPlane(Edge(k)-shore[k*10+2],up).normalized;
        public void StoneFace(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal,Color32 col)
        {
            stone.Quad(a,b,c,d,normal,col);
        }

        // A low battered wall. The five narrow changes of section catch low
        // side light without thin superimposed faces or gaps at bends.
        public void Wall(Vector3[] foot,Vector3[] side,float[] height,float width=.307f,float drop=2.56f)
        {
            Vector3[] prev=null;
            for(int i=0;i<foot.Length;i++)
            {
                var p=foot[i];var f=side[i];float h=height[i];
                Vector3 Q(float x,float y)=>p+f*x+up*y;
                Vector3[] q={
                    Q(.009f,-drop),Q(.029f,h-.082f),Q(.003f,h-.082f),Q(.003f,h-.02f),
                    Q(.024f,h),Q(width-.017f,h),Q(width+.004f,h-.02f),
                    Q(width+.004f,h-.082f),Q(width-.02f,h-.082f),Q(width+.04f,-drop)
                };
                if(prev!=null)
                {
                    var outwards=(f+side[i-1]).normalized;
                    for(int t=0;t<9;t++)
                    {
                        var normal=t==0||t==2?-outwards:t==8||t==6?outwards:t==1||t==7?-up:up;
                        var color=t==0||t==8?lava:coping;
                        StoneFace(prev[t],q[t],q[t+1],prev[t+1],normal,color);
                    }
                }
                if(i==0||i==foot.Length-1)
                {
                    Vector3 n=p-foot[i==0?1:i-1];
                    StoneFace(q[0],q[1],q[8],q[9],n,lava);
                    StoneFace(q[2],q[3],q[6],q[7],n,coping);
                    StoneFace(q[3],q[4],q[5],q[6],n,coping);
                }
                prev=q;
            }
        }

        void QuayWall(int start,int end,float h0,float h1)
        {
            var idx=Enumerable.Range(start,end+1-start);
            var d=idx.Select(k=>Sea(k)).ToArray();
            var p=idx.Select(k=>Edge(k)).ToArray();
            var h=idx.Select(k=>SmoothStep(h0,h1,(k-start)/(float)(end-start))+.023f*Sin(k*.73f)).ToArray();
            Wall(p,d,h);
        }

        void BreakwaterEnd(int k,int sign)
        {
            Vector3[] q=InStreet("Hamdeok wave parapet");
            Vector3 A(int i)=>q[k*10+i];
            var target=Edge(k+sign)-Edge(k);
            StoneFace(A(0),A(1),A(8),A(9),target,ash);
            StoneFace(A(2),A(4),A(5),A(7),target,stair);
            // Last span returns perpendicular to the walk and into the stone cap.
            var m=Edge(k)+Sea(k)*.025f;
            var n0=(A(4)+A(5))*.5f;
            var v=Vector3.ProjectOnPlane(target,up).normalized;
            var pillar=Vector3.Lerp(m,n0,.51f);pillar.y=Edge(k).y;
            var front=pillar+v*.28f;
            stone.Beam(pillar-v*.048f-up*.28f,front-up*.28f,up,.506f,2.12f,baseRock,.018f);
            stone.Beam(pillar-v*.058f+up*.811f,front+v*.011f+up*.811f,up,.548f,.081f,coping,.015f);
        }

        public void Clover(Vector3 p,float size,int seed)
        {
            var stem=Swatch(0x556438,1);
            for(int l=0;l<3;l++)
            {
                var outwards=Quaternion.Euler(0,123*l+seed*17,0)*Vector3.right;
                var hub=p+outwards*(.22f*size)+up*size*(1.03f+.17f*l);
                stone.Stud(p,hub,.006f,.0034f,stem,5,false);
                var c=(seed+l)%5==0?Swatch(0xc49478,1):Swatch(0xf0e7cb,1);
                for(int k=0;k<5;k++)
                {
                    var a=Quaternion.Euler(0,72*k+seed,0)*Vector3.right;
                    var b=Vector3.Cross(a,up)*size*.063f;
                    var tip=hub+a*size*.132f+up*size*.041f;
                    StoneFace(hub-b*.18f,hub+b*.18f,tip+b,tip-b,up,c);
                    StoneFace(hub-b*.18f,hub+b*.18f,tip+b,tip-b,-up,c);
                }
                stone.Stud(hub-up*.012f,hub+up*.009f,.012f,.009f,Swatch(0xe5ad53,1),6);
            }
        }

        public void Grass(Vector3 p,float size,int seed)
        {
            for(int i=0;i<14;i++)
            {
                var v=Quaternion.Euler(0,seed*51+i*137.5f,0)*Vector3.forward;
                var side=Vector3.Cross(v,up);
                var a=p+v*size*.081f;
                var b=a+v*size*(.075f+.032f*i)+up*(size*(.65f-.025f*i));
                var c=b+v*size*(.16f+.023f*i)+up*size*(.29f-.027f*i);
                var color=i%3==0?Swatch(0x929254,1):i%3==1?reed:Swatch(0x526145,1);
                var l=side*size*.057f;
                StoneFace(a-l,a+l,b+l,b-l,-v,color);
                StoneFace(a-l,a+l,b+l,b-l,v,color);
                StoneFace(b-l,b+l,c+l*.06f,c-l*.06f,up,color);
                StoneFace(b-l,b+l,c+l*.06f,c-l*.06f,-up,color);
            }
        }

        // The coastal tree was embedded in rock but lacked a shadow at its
        // base. Tapered roots tie it to the slope instead of a flat stump.
        public void GroundPine()
        {
            var root=V(39.60f,-4.805f,-37.40f);
            var bark=Swatch(0x604533,2);
            for(int i=0;i<9;i++)
            {
                var r=Quaternion.Euler(0,137.508f*i,0)*Vector3.forward;
                float length=.47f+.24f*Sin(1.8f*i);
                var tip=root+r*(.294f+length)-up*.132f;
                stone.Stud(root+r*.155f+up*(.168f+.065f*Cos(i*7)),tip,.134f,.037f,bark,8);
                if(i%2==0)
                {
                    var b=root+r*(1.09f+.17f*Cos(i));
                    stone.Stud(b-up*.30f,b+up*(.071f+.126f*Sin(i)),.345f,.186f,lava,7);
                }
                Grass(root+r*(.53f+.149f*Sin(i*.8f))-up*.069f,.395f+.124f*Cos(i),i+17);
            }
        }

        Vector3 p0,u,w;
        Vector3 At(float x,float y,float z)=>p0+u*x+w*z+up*y;
        Vector3 Local(Vector3 p)=>V(Vector3.Dot(u,p-p0),p.y-p0.y,Vector3.Dot(w,p-p0));
        void Approach(bool west)
        {
            p0=west?V(-36,-2.71f,-38.33f):V(32.1f,-2.7346f,-39.84f);
            var rot=Quaternion.Euler(0,west?14:-12,0);
            u=rot*Vector3.right;w=rot*Vector3.forward;
            int start=west?26:128,end=west?37:141,left=west?30:132,right=west?32:135;
            float front=west?3.03f:3.636f,run=west?.245f:.286f;
            int n=west?2:3;
            float rise=west?.13f:.134f;
            float edge=front+n*run,landing=-(n+1)*rise;
            float x0=Local(Edge(left)).x,x1=Local(Edge(right)).x;
            // Solid foundation extends behind the existing porch fascia. The
            // planted shoulders return to the property line at each tread.
            for(int i=start;i<end;i++)
            {
                Vector3 a=Edge(i),b=Edge(i+1);
                var la=Local(a);var lb=Local(b);
                bool passage=i>=left&&i<right;
                float top=passage?landing:-.097f;
                float rear=passage?edge:front-.056f;
                Vector3 c=At(lb.x,top,rear),d=At(la.x,top,rear);
                if(passage)
                {
                    StoneFace(a,b,c,d,up,ash);
                    path.Quad(a,b,c,d,up,ash);
                }
                else
                {
                    float h=west?.18f:.225f;
                    var an=a+up*h;var bn=b+up*h;
                    var depth=west?.126f:.164f;
                    Vector3 ac=an-w*depth,bc=bn-w*depth;
                    var ai=a+up*(h-.074f);var bi=b+up*(h-.074f);
                    StoneFace(a-up*2.79f,b-up*2.79f,bi,ai,w,lava);
                    StoneFace(ai,bi,bn,an,w,ash);
                    StoneFace(an,bn,bc,ac,up,ash);
                    StoneFace(ac,bc,bc-up*.047f,ac-up*.047f,-w,ash);
                    StoneFace(ac-up*.047f,bc-up*.047f,c,d,up,peat);
                    if(i==start||i==right||i==end-1||i==left-1)
                    {
                        bool first=i==start||i==right;
                        var face=first?-u:u;
                        Vector3 z=first?an:bn,r=first?ac:bc,v=first?d:c;
                        StoneFace(z,r,r-up*2.76f,z-up*2.76f,face,baseRock);
                        StoneFace(r-up*.047f,v,v-up*2.76f,r-up*2.76f,face,baseRock);
                    }
                    float depthRoom=(la.z+lb.z)*.5f-rear-depth;
                    if(depthRoom>.29f)
                    {
                        for(int k=0;k<(depthRoom>.58f?3:1);k++)
                        {
                            float t=k==0?.352f+.134f*Sin(i*31.1f):k==1?.806f:.536f;
                            float ratio=k==0?.486f:k==1?.681f:.217f;
                            var p=Vector3.Lerp(Vector3.Lerp(ac,bc,t)-up*.047f,Vector3.Lerp(d,c,t),ratio);
                            var size=Min(.282f+Sin(i*3.672f+k*2.39f)*.084f,depthRoom*.486f)*(k==2?.59f:1);
                            Grass(p-up*.028f,size,i*3+k);
                            if(k==0&&i%3!=1)Clover(p-up*.028f,size,i);
                            if(k==2&&i%2!=0)
                            {
                                var rock=p+u*.107f-up*.018f;
                                stone.Stud(rock-up*.036f,rock+up*.058f,.098f,.067f,baseRock,7);
                            }
                        }
                    }
                }
            }
            for(int i=0;i<n;i++)
            {
                float y=-rise*(i+1),z=front+i*run;
                var l=At(x0,y,z);var r=At(x1,y,z);var dl=w*run;
                // A single bullnose and a recessed riser on each step.
                stone.Beam(l+dl*.5f-up*.034f,r+dl*.5f-up*.034f,up,run,.068f,stair,.009f);
                stone.Beam(l+dl*.455f-up*(.068f+rise*.5f),r+dl*.455f-up*(.068f+rise*.5f),up,run*.891f,rise,ash,.005f);
            }
            StoneFace(At(x0,-.023f,front),At(x1,-.023f,front),At(x1,-rise,front),At(x0,-rise,front),w,baseRock);
            path.Quad(At(x0,0,front),At(x1,0,front),At(x1,landing,edge),At(x0,landing,edge),up,ash);
            path.Quad(At(x0,0,front),At(x1,0,front),At(x1,0,2.21f),At(x0,0,2.21f),up,ash);
            // Only open the existing path guard into the solid porch, never
            // through the facade or down the sides of the foundations.
            void Limit(Vector3 a,Vector3 b,Vector3 normal)
            {
                path.Quad(a-up*.88f,b-up*.88f,b+up*3.26f,a+up*3.26f,normal,ash);
                path.Quad(a-up*.88f,b-up*.88f,b+up*3.26f,a+up*3.26f,-normal,ash);
            }
            Limit(Edge(left),At(x0,0,2.21f),u);
            Limit(Edge(right),At(x1,0,2.21f),-u);
            Limit(At(x0,0,2.21f),At(x1,0,2.21f),w);
        }
        void Existing()
        {
            var old=StreetMesh("Quay masonry and shutters");
            if(old.sharedMesh.vertexCount!=16822)throw new InvalidOperationException("Review porch trim");
            // The earlier path trim contains extra cut fragments at the end of the stream.
            bool Step(int i)=>i>=5384&&i<5768 || i>=11344&&i<11632 || i>=16632&&i<16688 || i>=16698;
            BindRefit(old,RefitMesh(WithoutParts(old.sharedMesh,(s,a,b,c)=>Step(a)||Step(b)||Step(c)),"Shuttered houses by the walk"));
            var wall=StreetMesh("Gamsu seawall");
            bool Obsolete(int slot,Vector3 a,Vector3 b,Vector3 c)
            {
                var p=(a+b+c)/3;
                return slot<=1&&p.z< -34.8f&&Abs(p.x)>28.6f&&Abs(p.x)<30.6f&&p.y> -4;
            }
            var c0=wall.GetComponent<MeshCollider>();
            if(c0.sharedMesh!=wall.sharedMesh)
            {
                c0.sharedMesh=RefitMesh(RefitFaces(c0.sharedMesh,wall.transform,Obsolete),"Harbour seat footprint");
                Record(c0);
            }
            BindRefit(wall,RefitMesh(RefitFaces(wall.sharedMesh,wall.transform,Obsolete),"Open wave wall returns"));
            var verge=StreetMesh("Basalt verges and lamps");
            var tint=verge.sharedMesh.colors;
            var v=InStreet(verge.name);
            var save=WithoutParts(verge.sharedMesh,(s,a,b,c)=>{
                if(Abs(tint[a].r*16-7)>.06f)return false;
                var p=(v[a]+v[b]+v[c])/3;
                return p.z< -15.61f && Abs(p.x)>25 && Abs(p.x)<50;
            });
            BindRefit(verge,RefitMesh(save,"Lane edge details"));
            var guard=GameObject.Find("Village walk limits").GetComponent<MeshCollider>();
            int removed=0;
            var aperture=RefitFaces(guard.sharedMesh,guard.transform,(s,a,b,c)=>{
                var mid=(a+b+c)/3;
                if(mid.z> -33||mid.z< -36.6f)return false;
                foreach(int k in new[]{30,31,132,133,134})
                {
                    var p=Edge(k);
                    var q=Edge(k+1);
                    var g=Vector3.ProjectOnPlane(q-p,up);
                    var y=Vector3.ProjectOnPlane(mid-p,up);
                    if((y-g*Clamp01(Vector3.Dot(y,g)/g.sqrMagnitude)).sqrMagnitude<.0099f)
                    {removed++;return true;}
                }
                return false;
            });
            if(removed!=20)throw new InvalidOperationException("Check porch edge count "+removed);
            guard.sharedMesh=RefitMesh(aperture,"Seaward doorstep access");Record(guard);
        }
        public void Fit()
        {
            Existing();
            QuayWall(0,26,.512f,.356f);
            QuayWall(37,43,.39f,.675f);
            QuayWall(141,172,.415f,.512f);
            BreakwaterEnd(43,-1);BreakwaterEnd(128,1);
            Approach(true);Approach(false);GroundPine();
            var owner=GameObject.Find("Quay masonry and shutters").transform.parent;
            var t=IslandDrive.Model("Two seaward gardens",owner,stone.Bake("Basalt and sea grass"),M("Breeze through the cuttings"));
            t.gameObject.AddComponent<MeshCollider>().sharedMesh=path.Bake("Two sheltered porches");
            Physics.SyncTransforms();
            int count=0;
            foreach(int j in new[]{30,31,132,133,134})
            {
                var position=Vector3.Lerp(Edge(j),Edge(j+1),.5f);
                for(int k=0;k<=12;k++)
                {
                    var q=position+Sea(j)*(.06f*k-.20f);
                    if(!Physics.Raycast(q+up*.86f,-up,out var hit,1.06f,~0,QueryTriggerInteraction.Ignore)||hit.normal.y<.69f)
                        throw new InvalidOperationException("Porch footing "+j+" at "+q);
                    count++;
                }
            }
            Debug.Log("SEAWARD_GARDENS triangles "+stone.ix.Count/3+" footfalls "+count);
        }
    }

    public static void FitQuayGardens()
    {
        if(GameObject.Find("Two seaward gardens"))return;
        new GableWalk().Fit();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
}
