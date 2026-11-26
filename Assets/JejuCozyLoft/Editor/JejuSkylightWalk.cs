using System.Collections.Generic;
using System.Linq;
using UdonSharpEditor;
using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        // Retain the authored roof surfaces. Only the eaves and the sky above them bound the accessible area.
        static bool FitSkylightWalk()
        {
            var access=T("KitchenSealedRooflight").GetComponent<JejuAtticAccess>();
            if (access.roofLanding) return false;
            var walk=New("RooftopAccess",Vector3.zero);
            var trim=M("Mat_MetalDark");
            Rect Plan(float x0,float x1,float z0,float z1)=>Rect.MinMaxRect(x0,z0,x1,z1);
            var sections=new[]{Plan(-3.59f,4.80f,-2.92f,2.92f),Plan(4.80f,8.52f,-2.71f,1.56f)};
            BoxCollider Block(string name,Vector3 center,Vector3 size)
            {
                var hit=New(name,center,walk).gameObject.AddComponent<BoxCollider>();
                hit.size=size;
                return hit;
            }
            foreach(string id in new[]{"Roof_Slope_Left","Roof_Slope_Right","Roof_Ridge_Cap"})
            {
                var slope=T(id);
                var collider=slope.GetComponent<MeshCollider>();
                if(!collider)collider=slope.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh=slope.GetComponent<MeshFilter>().sharedMesh;
                collider.enabled=true;Record(collider);
            }
            // The vertical cladding below the dormer windows meets the sloped tiles.
            // Take these faces from the existing model without adding collision to the furnishings.
            var room=T("RidgeHideout");
            var skirt=Object.Instantiate(room.GetComponent<MeshFilter>().sharedMesh);
            var vertices=skirt.vertices;
            for(int sub=0;sub<skirt.subMeshCount;sub++)
            {
                var triangles=skirt.GetTriangles(sub);var kept=new List<int>();
                for(int i=0;i<triangles.Length;i+=3)
                {
                    if(vertices[triangles[i]].y>5.20f || vertices[triangles[i+1]].y>5.20f || vertices[triangles[i+2]].y>5.20f)continue;
                    kept.Add(triangles[i]);kept.Add(triangles[i+1]);kept.Add(triangles[i+2]);
                }
                skirt.SetTriangles(kept,sub,false);
            }
            var cladding=New("Dormer apron collision",room.position,walk);
            cladding.rotation=room.rotation;cladding.localScale=room.lossyScale;
            cladding.gameObject.AddComponent<MeshCollider>().sharedMesh=SaveBlockMesh(skirt,"DormerApronCollision");
            foreach(var r in sections)
                Block("Overhead flight barrier",V(r.center.x,9.52f,r.center.y),V(r.width,.20f,r.height));
            // Only the outer footprint is fenced. The two pitches meet freely across the kitchen gable.
            var eaves=new[]{
                new Vector2(-3.59f,-2.92f),new Vector2(4.80f,-2.92f),new Vector2(4.80f,-2.71f),
                new Vector2(8.52f,-2.71f),new Vector2(8.52f,1.56f),new Vector2(4.80f,1.56f),
                new Vector2(4.80f,2.92f),new Vector2(-3.59f,2.92f),new Vector2(-3.59f,-2.92f)};
            for(int i=1;i<eaves.Length;i++)
            {
                var delta=eaves[i]-eaves[i-1];var mid=(eaves[i]+eaves[i-1])*.5f;
                Block("Eave flight barrier",V(mid.x,6.59f,mid.y),V(Mathf.Abs(delta.x)+.08f,6.10f,Mathf.Abs(delta.y)+.08f));
            }
            // Retain the old height limit outside the house.
            var headroom=T("UpperLimit").Find("HideoutHeadroom");
            foreach(var old in headroom.GetComponents<BoxCollider>().Where(c=>c.enabled).ToArray())
            {
                var bounds=old.bounds;var rect=Plan(bounds.min.x,bounds.max.x,bounds.min.z,bounds.max.z);
                if(!sections.Any(rect.Overlaps))continue;
                var pieces=new List<Rect>{rect};
                foreach(var cut in sections)
                {
                    var next=new List<Rect>();
                    foreach(var p in pieces)
                    {
                        if(!p.Overlaps(cut)){next.Add(p);continue;}
                        var lo=Vector2.Max(p.min,cut.min);var hi=Vector2.Min(p.max,cut.max);
                        void Add(float x0,float x1,float z0,float z1)
                        { if(x1>x0+.0001f && z1>z0+.0001f)next.Add(Plan(x0,x1,z0,z1)); }
                        Add(p.xMin,lo.x,p.yMin,p.yMax);Add(hi.x,p.xMax,p.yMin,p.yMax);
                        Add(lo.x,hi.x,p.yMin,lo.y);Add(lo.x,hi.x,hi.y,p.yMax);
                    }
                    pieces=next;
                }
                old.enabled=false;Record(old);
                foreach(var p in pieces)Block("Upper limit",V(p.center.x,bounds.center.y,p.center.y),V(p.width,bounds.size.y,p.height));
            }
            access.roofAreas=sections.Select(r=>new Bounds(V(r.center.x,6.47f,r.center.y),V(r.width+.04f,6.02f,r.height+.04f))).ToArray();
            access.roofJoin=new Bounds(V(4.78f,4.46f,-.58f),V(1.18f,1.85f,4.14f));
            access.kitchenAccess=new Bounds(V(6.58f,1.65f,-.58f),V(3.72f,3.70f,4.08f));
            access.roofLanding=New("KitchenHatchLanding",V(6.07f,WingTop(.37f)+.045f,.37f),walk);
            access.roofLanding.rotation=Quaternion.Euler(0,-90,0);

            var skylight=access.transform;
            var glass=skylight.GetComponent<Renderer>().sharedMaterial;
            var hingeLine=New("Rooflight hinge",skylight.position+skylight.rotation*V(0,.026f,-.438f),walk);
            hingeLine.rotation=skylight.rotation;
            access.hatchPivot=New("KitchenAwningSash",hingeLine.position,hingeLine);
            var lid=access.hatchPivot;
            // Build in hinge space, keeping the original framed opening and click surface.
            Detail(lid,"Glass",V(0,0,.438f),V(1.19f,.012f,.817f),glass);
            foreach(float x in new[]{-.616f,.616f})Detail(lid,"Side",V(x,0,.438f),V(.042f,.047f,.918f),trim);
            foreach(float z in new[]{0f,.876f})Detail(lid,"Rail",V(0,0,z),V(1.192f,.047f,.042f),trim);
            foreach(float x in new[]{-.43f,.43f})
            {
                var pin=Detail(lid,"Hinge barrel",V(x,0,0),V(.056f,.081f,.056f),M("SpringZinc"),PrimitiveType.Cylinder);
                pin.localRotation=Quaternion.Euler(0,0,90);
            }
            BakeDetailGroup(lid);
            skylight.GetComponent<Renderer>().enabled=false;Record(skylight.GetComponent<Renderer>());

            const float left=.66f,right=1.69f,sill=5.713f,head=7.821f;
            var oldWall=T("HideoutEndWall-1").GetComponent<BoxCollider>();var end=oldWall.bounds;
            oldWall.enabled=false;Record(oldWall);
            BoxCollider Wall(float x0,float x1,float y0,float y1,string name)
                =>Block(name,V((x0+x1)*.5f,(y0+y1)*.5f,end.center.z),V(x1-x0,y1-y0,end.size.z));
            Wall(end.min.x,left,end.min.y,end.max.y,"West jamb");
            Wall(right,end.max.x,end.min.y,end.max.y,"East jamb");
            Wall(left,right,end.min.y,sill,"Window sill");Wall(left,right,head,end.max.y,"Window lintel");
            access.windowBlocker=Wall(left,right,sill,head,"Closed window barrier");
            var oldPane=T("RidgePanorama-1");var paneBounds=oldPane.GetComponent<Renderer>().bounds;
            void FixedPane(Transform pane,float x0,float x1)
            {
                var size=pane.localScale;size.x=x1-x0;pane.localScale=size;
                var p=pane.position;p.x=(x0+x1)*.5f;pane.position=p;Record(pane);
            }
            var east=Object.Instantiate(oldPane,walk);east.name="East fixed light";
            FixedPane(east,right,paneBounds.max.x);FixedPane(oldPane,paneBounds.min.x,left);
            var track=New("RoofWindowTrack",V((left+right)*.5f,(sill+head)*.5f,-1.872f),walk);
            var sash=New("RoofWindowSash",track.position,track);
            float h=head-sill,w=right-left;
            Detail(sash,"Glass",Vector3.zero,V(w-.044f,h-.056f,.011f),glass);
            foreach(float side in new[]{-1f,1f}){
                Detail(sash,"Stile",V(side*(w-.026f)*.5f,0,0),V(.026f,h,.034f),trim);
                Detail(sash,"Rail",V(0,side*(h-.028f)*.5f,0),V(w-.052f,.028f,.034f),trim);
            }
            var knob=V(-.35f,-.39f,-.082f);
            foreach(float y in new[]{-.083f,.083f})Detail(sash,"Handle foot",knob+V(0,y,.030f),V(.031f,.032f,.073f),trim);
            Detail(sash,"Handle",knob,V(.033f,.204f,.037f),M("Mat_MetalBrass"));
            BakeDetailGroup(sash);access.sash=sash;
            var handle=New("Open attic window",sash.TransformPoint(knob),sash);
            var hit=handle.gameObject.AddComponent<BoxCollider>();hit.isTrigger=true;hit.size=V(.25f,.41f,.17f);
            var button=handle.gameObject.AddUdonSharpComponent<JejuAtticAccess>();
            access.windowHandle=button;button.gateway=access;button.isWindowHandle=true;button.InteractionText="창문 열기";Sync(button);
            var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(button);backing.proximity=1.65f;Record(backing);
            access.southCurtain=T("RidgeSouthHandGrip").GetComponent<JejuRailGrip>().rail;
            Sync(access);
            return true;
        }
    }
}
