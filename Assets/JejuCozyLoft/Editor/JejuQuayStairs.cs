using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;
using Trim=JejuWaterfront.Trim;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    // Measured in the saved scene. Remove triangles without zeroing vertex
    // streams on the shared course asset. Some renderers share a file but
    // point at different embedded meshes.
    static Mesh RefitFaces(Mesh original,Transform frame,Func<int,Vector3,Vector3,Vector3,bool> drop)
    {
        var points=original.vertices.Select(frame.TransformPoint).ToArray();
        var mesh=O.Instantiate(original);
        for(int k=0;k<mesh.subMeshCount;k++)
        {
            var ix=original.GetTriangles(k);
            var keep=new List<int>(ix.Length);
            for(int j=0;j<ix.Length;j+=3)
            {
                int a=ix[j],b=ix[j+1],c=ix[j+2];
                if(drop(k,points[a],points[b],points[c]))continue;
                keep.Add(a);keep.Add(b);keep.Add(c);
            }
            mesh.SetTriangles(keep,k,false);
        }
        return mesh;
    }

    sealed class DockPath
    {
        static readonly Vector3 up=Vector3.up;
        readonly Trim deck=new Trim(), physics=new Trim();
        static Color32 Tone(int c,byte tag=130)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,tag);
        static readonly Color32 stone=Tone(0x99948b),sand=Tone(0xbfb7a2),salt=Tone(0xd2c5a8),
            metal=Tone(0x95a3a2,40), foot=Tone(0x465558,40), teak=Tone(0x917053,8),
            marker=Tone(0xf6d292,100), edge=Tone(0x4e514e), enamel=Tone(0x306965);
        // A level top spans the full width of the existing storm parapet.
        // Two independent flights share a straight central landing.
        const float top=-3.555f,low=-5.64f;
        static readonly Vector3[] axis={
            V(2.275f,-4.46f,-39.543f), V(2.126f,top,-40.775f),
            V(1.624f,top,-41.86f), V(.741f,low,-45.39f),
            V(-1.82f,low,-55.79f), V(-8.74f,low,-54.61f),
            V(-16.56f,low,-53.44f)
        };
        readonly float[] widths={.98f,.98f,1.03f,1.18f,1.20f,1.20f,1.20f};
        static Vector3 Side(int i)=>Vector3.Cross(up,axis[i+1]-axis[i]).normalized;
        static Vector3 Joint(int i)
        {
            // Keep the approach parallel-sided. Turn on the landing so
            // the inner run never gets steeper and the pavement stays clear.
            if(i<=1)return Side(0);
            if(i==axis.Length-1)return Side(i-1);
            var a=Side(i-1);var b=Side(i);
            return (a+b)/(1+Vector3.Dot(a,b));
        }
        Vector3 At(int i,float side,float inset=0) => axis[i]+Joint(i)*(side*(widths[i]-inset));
        Vector3 Line(int i,float t,int side,float inset=0) => Vector3.Lerp(At(i,side,inset),At(i+1,side,inset),t);
        static void Skin(Trim m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color32 paint)
        {
            m.Quad(a,b,c,d,n,paint);
        }
        void EdgeGuard(int i,int side)
        {
            float Gap(int k)=>side>0 && k>=4?.866f:.106f;
            var a=At(i,side,Gap(i));var b=At(i+1,side,Gap(i+1));
            var U=up*1.19f;var D=-up*.24f;
            foreach(int sign in new[]{1,-1})
                Skin(physics,a+D,b+D,b+U,a+U,Side(i)*sign,stone);
        }
        void Flight(int i,int count)
        {
            bool stairs=axis[i].y!=axis[i+1].y;
            var f=(axis[i+1]-axis[i]); f.y=0;f.Normalize();
            var cross=Side(i);
            var l=At(i,1);var h=At(i,-1);var end=At(i+1,1);var tail=At(i+1,-1);
            // A continuous collision slope lets very small avatars take the
            // steps without a screen jolt. Treads straddle it within 91 mm.
            Skin(physics,l,h,tail,end,up,stone);
            EdgeGuard(i,1);EdgeGuard(i,-1);
            for(int k=0;k<count;k++)
            {
                float t0=(float)k/count,t1=(float)(k+1)/count;
                var a=Line(i,t0,1);var b=Line(i,t0,-1);
                var c=Line(i,t1,-1);var d=Line(i,t1,1);
                var bottom= i==0 ? -4.51f : (i==1 || i==2 ? -5.99f : -6.036f);
                float y=(a.y+c.y)*.5f;
                float delta=c.y-a.y;
                a.y=b.y=c.y=d.y=y;
                var ta=a;var tb=b;var tc=c;var td=d;
                ta.y=tb.y=tc.y=td.y=bottom;
                // Rise and return faces are at shared section planes. No two
                // overlapping deck tops or doubled corner landing slabs.
                Skin(deck,a,b,c,d,up,Tone(stairs?(k%2==0?0xbcb5a5:0xbab3a1):0xaaa395));
                Skin(deck,ta,a,d,td,cross,stone);Skin(deck,tb,b,c,tc,-cross,stone);
                if(stairs)
                {
                    var rise=up*(k==0?.5f:1f)*delta;
                    Skin(deck,a,b,b-rise,a-rise,delta>0?-f:f,sand);
                    if(k==count-1)Skin(deck,d,c,c+delta*.5f*up,d+delta*.5f*up,delta>0?-f:f,sand);
                    // Recessed anti-slip aggregate and a lighter nosing.
                    var lead=delta>0?a:d;var outer=delta>0?b:c;
                    var dir=delta>0?f:-f;
                    var span=(outer-lead).normalized;
                    void Strip(float offset,float depth,Color32 shade)
                    {
                        var from=lead+.054f*span+dir*offset+up*.003f;
                        var to=outer-.054f*span+dir*offset+up*.003f;
                        Skin(deck,from,to,to+dir*depth,from+dir*depth,up,shade);
                    }
                    Strip(.018f,.024f,edge);Strip(.049f,.011f,salt);
                }
                else if(k>0)
                {
                    var q=up*.003f;var x=(b-a).normalized*.02f;
                    Skin(deck,a+q+x,b+q-x,b+q-x+f*.012f,a+q+x+f*.012f,up,edge);
                }
            }
        }
        void Rail(int side)
        {
            // One corner post shared at the intersection of the two offsets.
            // The inner line keeps mooring cleats outboard of the walkway.
            float[] offsets=side<0?new[]{.102f,.102f,.115f,.128f,.136f,.136f,.136f}
                :new[]{.102f,.102f,.119f,.132f,.866f,.866f,.846f};
            bool started=false;
            for(int i=0;i<axis.Length-1;i++)
            {
                var a=At(i,side,offsets[i]);var b=At(i+1,side,offsets[i+1]);
                if(i==5)b=Vector3.Lerp(a,b,side>0?.716f:.794f);
                var length=(b-a).magnitude;
                int bays=i==0?2:i==2?3:CeilToInt(length/1.65f);
                for(int k=started?1:0;k<=bays;k++)
                {
                    float t=(float)k/bays;
                    var p=Vector3.Lerp(a,b,t);
                    var q=p;
                    if(i==0 || i==2)
                    {
                        int count=i==0?5:12;
                        q.y=Lerp(axis[i].y,axis[i+1].y,(Min(count-1,FloorToInt(count*t))+.5f)/count);
                        if(k==bays)q.y=Max(p.y,q.y);
                    }
                    if(side<0 && (i>=3 || i==2&&k==bays))q.y=low+.148f;
                    if(i==0 && k==0)q.y=axis[0].y;
                    deck.Stud(q-up*.093f,q+up*.045f,.072f,.070f,foot,10);
                    deck.Stud(q+up*.044f,q+up*.056f,.059f,.055f,metal,10);
                    deck.Stud(q+up*.028f,p+up*.886f,.026f,.024f,metal,10);
                    deck.Stud(p+up*.766f,p+up*.826f,.0275f,.0275f,enamel,10);
                    if((i<3&&k%2==0)||(i>=3&&k%3==0))
                    {
                        deck.Stud(p+up*.171f,p+up*.282f,.032f,.032f,foot);
                        deck.Stud(p+up*.194f,p+up*.224f,.033f,.033f,marker);
                    }
                }
                started=true;
                foreach(float height in new[]{.356f,.603f,.898f})
                {
                    float radius=height>.8f?.030f:.012f;
                    var cap=height>.8f?(i<3?teak:metal):metal;
                    var d=(b-a).normalized*.010f;
                    deck.Stud(a+up*height-d,b+up*height+d,radius,radius,cap,10);
                }
                if(i>=3 && side<0)
                {
                    var inside=At(i,-1,.246f);var stop=At(i+1,-1,.246f);
                    var edge0=At(i,-1);var edge1=At(i+1,-1);
                    var u=up*.148f;
                    var outwards=Side(i)*side;
                    Skin(deck,inside,inside+u,stop+u,stop,-outwards,stone);
                    Skin(deck,edge0,edge0+u,edge1+u,edge1,outwards,stone);
                    Skin(deck,inside+u,edge0+u,edge1+u,stop+u,up,sand);
                    if(i==3)Skin(deck,inside,edge0,edge0+u,inside+u,-(edge1-edge0),sand);
                }
            }
        }
        public void Install(Transform baseWalk,Transform current=null)
        {
            for(int i=0;i<axis.Length-1;i++)Flight(i,new[]{5,1,12,6,4,4}[i]);
            Rail(-1);Rail(1);
            // Solid cheek on the exposed side of the landing and a closed
            // return in front of the locked lighthouse service hatch.
            var q=At(1,1);var h=At(1,-1);
            Skin(deck,q+up*(-4.508f-top),h+up*(-4.508f-top),h+up*(-5.99f-top),q+up*(-5.99f-top),Vector3.forward,stone);
            var u=At(6,1);var v=At(6,-1);
            Skin(deck,u,v,v-up*.396f,u-up*.396f,Vector3.left,stone);
            foreach(int sign in new[]{1,-1})
            {
                var a=Vector3.Lerp(At(5,1),u,.754f);
                var b=Vector3.Lerp(At(5,-1),v,.753f);
                Skin(physics,a,b,b+up*2.1f,a+up*2.1f,Vector3.right*sign,stone);
            }
            var render=deck.Bake("Tide steps and quay");
            var node=current?current:IslandDrive.Model("Harbour stair and lighthouse quay",baseWalk,render,M("Salt washed cedar"));
            var collider=current?current.GetComponent<MeshCollider>():node.gameObject.AddComponent<MeshCollider>();
            if(current && current.GetComponent<MeshFilter>().sharedMesh!=render)
                throw new Exception("Unexpected harbour renderer");
            collider.sharedMesh=null;
            collider.sharedMesh=physics.Bake("Tide steps walk surface");
        }

        public static void Verify()
        {
            Physics.SyncTransforms();
            int checkedSamples=0;
            for(int i=0;i<axis.Length-1;i++)
            for(int k=0;k<=80;k++)
            {
                if(i==5 && k>50)break;
                float t=k/80f;
                // Centre the test on the actual opening between the rails.
                Vector3 Lane(int k) => axis[k] - Joint(k)*(k>=4?.358f:0);
                var p=Vector3.Lerp(Lane(i),Lane(i+1),t);
                var w=Vector3.Lerp(Joint(i),Joint(i+1),t);
                foreach(float shift in new[]{-.354f,0,.354f})
                {
                    var pos=p+w*shift;
                    var origin=pos+up*.34f;
                    if(!Physics.Raycast(origin,-up,out var hit,.41f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                       || Abs(hit.point.y-pos.y)>.032f || hit.normal.y<.8f)
                        throw new Exception("Quay footing "+pos+" on "+(hit.collider?hit.collider.name:"none")+" "+hit.point);
                    var walls=Physics.OverlapCapsule(pos+up*.396f,pos+up*1.85f,.27f,
                        Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                    if(walls.Length!=0)throw new Exception("Pier obstruction "+walls[0].name+" at "+pos);
                    checkedSamples++;
                }
            }
            Debug.Log("QUAY_STAIRS clear "+checkedSamples+" slope and headroom samples");
        }
    }

    public static void RefitPierEntrance()
    {
        var current=GameObject.Find("Harbour stair and lighthouse quay").transform;
        new DockPath().Install(current.parent,current);
        DockPath.Verify();
        // Check walking past the bottom post in both directions.
        for(int i=0;i<=60;i++)
        {
            float x=Lerp(.7f,3.85f,i/60f);
            var p=V(x,-4.459f,-39.164f-(x-2.112f)*.11f);
            if(Physics.CheckCapsule(p+Vector3.up*.36f,p+Vector3.up*1.83f,.30f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                throw new Exception("Blocked promenade centre "+p);
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    public static void FitPierStairs()
    {
        if(GameObject.Find("Harbour stair and lighthouse quay"))return;
        var walk=GameObject.Find("HarborCapAndApproach").transform;
        var mf=walk.GetComponent<MeshFilter>();
        if(walk.position.sqrMagnitude>.001f || mf.sharedMesh.subMeshCount!=4)throw new Exception("Unexpected dock layout");
        var existing=RefitFaces(mf.sharedMesh,walk,(slot,a,b,c)=>{
            if(slot==3)return false;
            if(slot==0 && Max(a.x,b.x,c.x)<-.18f && Min(a.z,b.z,c.z)>-45.91f)return false;
            return true;
        });
        if(existing.GetIndexCount(0)<18)throw new Exception("Slipway lost");
        // Keep whole armour units outside the cap. The four individual
        // arms of a tetrapod must move together, including submerged vertices.
        var armor=existing.GetTriangles(3).Distinct().OrderBy(n=>n).ToArray();
        if(armor.Length!=58*160)throw new Exception("Harbour armour changed");
        Vector3[] blocks=existing.vertices;
        for(int unit=0;unit<58;unit++)
        {
            var normal=unit<28?V(.971f,0,-.239f):(unit<42?V(-.168f,0,-.986f):V(-.148f,0,-.989f));
            int start=unit*160;
            Vector3 origin=unit<42?V(-1.82f,0,-55.79f):V(-8.74f,0,-54.61f);
            float inset=0;
            for(int k=0;k<160;k++)
            {
                var vertex=blocks[armor[start+k]];
                if(vertex.y<-6.05f)continue;
                inset=Max(inset,1.24f-Vector3.Dot(vertex-origin,normal));
            }
            for(int k=0;k<160;k++)blocks[armor[start+k]]+=normal*inset;
        }
        existing.vertices=blocks;existing.RecalculateBounds();

        // Recess the old exposed masonry shoulders. The grey aggregate cap
        // now overhangs each footing and stops before reaching the boats.
        var masonry=GameObject.Find("Vista_Kit_JejuBasalt").GetComponent<MeshFilter>();
        var rock=O.Instantiate(masonry.sharedMesh);
        var verts=rock.vertices;
        var dir=V(-.2419219f,0,-.9702957f);
        var across=Vector3.Cross(Vector3.up,dir);
        var middle=V(.10f,0,-48.20f);
        int fitted=0;
        for(int i=0;i<verts.Length;i++)
        {
            var p=masonry.transform.TransformPoint(verts[i])-middle;
            float longEdge=Vector3.Dot(p,dir),side=Vector3.Dot(p,across);
            if(Abs(Abs(longEdge)-8.1f)>.08f || Abs(Abs(side)-1.4f)>.08f)continue;
            var q=middle+dir*(longEdge*.969f)+across*(side*.713f)+Vector3.up*(p.y-.062f);
            verts[i]=masonry.transform.InverseTransformPoint(q); fitted++;
        }
        if(fitted!=24)throw new Exception("Check existing masonry "+fitted);
        rock.vertices=verts;rock.RecalculateBounds();
        BindRefit(masonry,RefitMesh(rock,"Recessed basalt pier"));
        var toe=GameObject.Find("Jeju_Breakwater").transform;
        toe.localScale=Vector3.Scale(toe.localScale,V(.966f,1,.729f));
        toe.eulerAngles=V(0,9.03f,0);
        toe.position=V(-9.42f,-6.733f,-54.576f);
        Record(toe);

        BindRefit(mf,RefitMesh(existing,"Slipway and tetrapods"));
        var guard=GameObject.Find("Village walk limits").GetComponent<MeshCollider>();
        int removed=0;
        var opening=RefitFaces(guard.sharedMesh,guard.transform,(slot,a,b,c)=>{
            var q=(a+b+c)/3;
            if(q.z< -39.85f && q.z> -42.26f && q.x>.61f && q.x<3.18f){removed++;return true;}
            return false;
        });
        if(removed<8 || removed>32) throw new Exception("Quay path aperture "+removed);
        guard.sharedMesh=RefitMesh(opening,"Quay stair opening");Record(guard);
        new DockPath().Install(walk);
        DockPath.Verify();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
}
