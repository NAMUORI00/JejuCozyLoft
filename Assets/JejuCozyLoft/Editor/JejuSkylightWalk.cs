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
            if (access.roofLanding) return FitAtticPane(access);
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
            access.sash=sash;
            return FitAtticPane(access);
        }

        static bool FitAtticPane(JejuAtticAccess access)
        {
            if (access.sillButton) return FitRooflightFace(access) | FitBedsideWindow(access);
            var sash=access.sash;
            var track=sash.parent;
            var opening=access.windowBlocker;
            var size=opening.size;
            var trim=M("Mat_MetalDark");
            var fixedLight=T("RidgePanorama-1");
            var glass=fixedLight.GetComponent<Renderer>().sharedMaterial;
            // The sliding leaf rides on the parallel track with a rebate on all four edges.
            // The fixed glass behind the slide pocket remains continuous throughout travel.
            float w=size.x+.056f,h=size.y+.048f;
            var parts=New("RoofWindowSash",sash.position,track);
            Detail(parts,"Glass",Vector3.zero,V(w-.042f,h-.044f,.012f),glass);
            foreach(float side in new[]{-1f,1f}){
                Detail(parts,"Stile",V(side*(w-.032f)*.5f,0,0),V(.032f,h,.040f),trim);
                Detail(parts,"Rail",V(0,side*(h-.032f)*.5f,0),V(w-.064f,.032f,.040f),trim);
            }
            BakeDetailGroup(parts);
            var mf=sash.GetComponent<MeshFilter>();
            if(!mf)mf=sash.gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh=parts.GetComponent<MeshFilter>().sharedMesh;
            var mr=sash.GetComponent<MeshRenderer>();
            if(!mr)mr=sash.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterials=parts.GetComponent<MeshRenderer>().sharedMaterials;
            Record(mf);Record(mr);Object.DestroyImmediate(parts.gameObject);

            var fixedBounds=fixedLight.GetComponent<Renderer>().bounds;
            float offset=fixedBounds.center.z-track.position.z;
            var eastGlass=track.parent.Find("East fixed light").GetComponent<Renderer>().bounds;
            access.sashTravel=eastGlass.max.x-.008f-(track.position.x+w*.5f);
            float channelDepth=Mathf.Abs(offset)+fixedBounds.extents.z*2f+.056f;
            var channels=New("Attic glazing channels",track.position,track);
            foreach(float side in new[]{-1f,1f}){
                Detail(channels,"Recessed track",V(access.sashTravel*.5f,side*(h*.5f+.001f),offset*.5f),
                    V(w+access.sashTravel,.046f,channelDepth),trim);
                Detail(channels,"Jamb seal",V(side*(size.x*.5f+.014f),0,offset*.5f),
                    V(.024f,h,channelDepth),trim);
            }
            BakeDetailGroup(channels);
            var button=access.windowHandle;
            if(!button)button=New("Operable attic glass",sash.position,sash).gameObject.AddUdonSharpComponent<JejuAtticAccess>();
            button.gameObject.name="Operable attic glass";
            button.transform.localPosition=Vector3.zero;
            var hit=button.GetComponent<BoxCollider>();
            if(!hit)hit=button.gameObject.AddComponent<BoxCollider>();
            // The use volume protrudes past the blocking glass and fixed light on both faces.
            hit.isTrigger=true;
            hit.size=V(w-.04f,h-.06f,Mathf.Max(.30f,channelDepth+.12f));
            button.gateway=access;button.isWindowHandle=true;button.InteractionText="창문 열기";Sync(button);
            access.windowHandle=button;
            var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(button);backing.proximity=1.85f;Record(backing);
            var step=New("Attic sill assist",opening.transform.position+V(0,-size.y*.5f,-.10f),track);
            var stepHit=step.gameObject.AddComponent<BoxCollider>();stepHit.size=V(size.x-.12f,.12f,.20f);stepHit.isTrigger=true;
            access.sillButton=step.gameObject.AddUdonSharpComponent<JejuAtticAccess>();
            access.sillButton.gateway=access;access.sillButton.isSill=true;
            access.sillButton.InteractionText="창턱 오르기";Sync(access.sillButton);
            step.gameObject.SetActive(false);
            Sync(access);
            FitRooflightFace(access);
            FitBedsideWindow(access);
            return true;
        }
        static bool FitBedsideWindow(JejuAtticAccess access)
        {
            var track=access.sash.parent;
            var pillow=T("HideoutPillowNorthPercale").GetComponent<Renderer>().bounds;
            // The structural posts of the south panorama divide the bedside glazing into four
            // real bays. Choose the bay under the pillow and park behind the adjacent fixed pane.
            float[] posts = { -1.53f, -.47f, .63f, 1.72f, 2.79f };
            int bay = 0;
            while (bay < posts.Length - 3 && posts[bay + 1] <= pillow.center.x) bay++;
            float x = (posts[bay] + posts[bay + 1]) * .5f;
            float travel = (posts[bay + 2] - posts[bay]) * .5f;
            var grip=access.windowHandle.GetComponent<BoxCollider>();
            var use=UdonSharpEditorUtility.GetBackingUdonBehaviour(access.windowHandle);
            if (Mathf.Abs(track.position.x-x)<.001f && Mathf.Abs(access.sashTravel-travel)<.001f &&
                track.Find("Bedside double track") && grip.size.x < .12f) return false;
            var walk=track.parent;
            float half=access.windowBlocker.size.x*.5f;
            float left=x-half,right=x+half;
            void Shift(Transform t){var p=t.position;p.x=x;t.position=p;Record(t);}
            void Jamb(string name,bool west)
            {
                var c=walk.Find(name).GetComponent<BoxCollider>();
                float a=west ? c.bounds.min.x : right, b=west ? left : c.bounds.max.x;
                var p=c.transform.position;p.x=(a+b)*.5f;c.transform.position=p;
                var size=c.size;size.x=b-a;c.size=size;Record(c.transform);Record(c);
            }
            void Glazing(Transform t,bool west)
            {
                var glass=t.GetComponent<Renderer>().bounds;
                float a=west ? glass.min.x : right,b=west ? left : glass.max.x;
                var p=t.position;p.x=(a+b)*.5f;t.position=p;
                var scale=t.localScale;scale.x*= (b-a)/glass.size.x;t.localScale=scale;Record(t);
            }
            Jamb("West jamb",true);Jamb("East jamb",false);
            Glazing(T("RidgePanorama-1"),true);Glazing(walk.Find("East fixed light"),false);
            Shift(walk.Find("Window sill"));Shift(walk.Find("Window lintel"));Shift(access.windowBlocker.transform);Shift(track);
            var sash = access.sash;
            var leaf = sash.GetComponent<MeshFilter>().sharedMesh.bounds;
            float stileWidth = .032f;
            var leafScale = sash.localScale;
            leafScale.x = (posts[bay+1]-posts[bay]) / (leaf.size.x-stileWidth);
            var fixedPane = T("RidgePanorama-1").GetComponent<Renderer>().bounds;
            // Seat the top and bottom rails inside the timber head and sill.
            leafScale.y = fixedPane.size.y / (leaf.size.y - .026f);
            sash.localScale = leafScale;
            var trackPosition = track.position;
            trackPosition.y = fixedPane.center.y;
            track.position = trackPosition;
            Record(sash); Record(track);
            access.sashTravel = travel;
            var oldChannels = track.Find("Attic glazing channels");
            if (oldChannels) { oldChannels.gameObject.SetActive(false); Record(oldChannels.gameObject); }
            var channels = New("Bedside double track",track.position,track);
            var trim = M("Mat_MetalDark");
            var pocketOffset = fixedPane.center.z - track.position.z;
            float run = posts[bay+2] - posts[bay] + stileWidth;
            foreach (float side in new[] {-1f,1f})
            {
                float railY = side * (fixedPane.extents.y + .003f);
                float runCenter = (posts[bay] + posts[bay+2])*.5f - x;
                Detail(channels,"Track bed",V(runCenter,railY,pocketOffset*.5f),
                    V(run,.022f,Mathf.Abs(pocketOffset)+.054f),trim);
                Detail(channels,"Track lip",V(runCenter,railY-side*.009f,-.0235f),
                    V(run,.030f,.006f),trim);
            }
            BakeDetailGroup(channels);
            Sync(access);
            // The two jambs still seal the wall. Only the moving stile accepts a nearby hand or pointer.
            grip.center=V(-(leaf.size.x-stileWidth)*.5f,0,.032f);grip.size=V(.095f,access.windowBlocker.size.y-.16f,.25f);
            grip.enabled=false;use.proximity=.55f;Record(grip);Record(use);
            return true;
        }

        static bool FitRooflightFace(JejuAtticAccess access)
        {
            if (access.hatchPivot.Find("Rooflight glass touch")) return false;
            var face = New("Rooflight glass touch",access.hatchPivot.position,access.hatchPivot);
            face.localRotation = Quaternion.identity;
            face.localPosition = V(0,0,.438f);
            var hit = face.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.size = V(1.18f,.065f,.81f);
            var touch = face.gameObject.AddUdonSharpComponent<JejuAtticAccess>();
            touch.gateway = access; touch.isHatchFace = true; touch.InteractionText = "채광창"; Sync(touch);
            var udon = UdonSharpEditorUtility.GetBackingUdonBehaviour(touch);
            udon.proximity = 2.65f; Record(udon);
            access.windowHandle.InteractionText = "잡고 밀기"; Sync(access.windowHandle);
            return true;
        }
    }
}
