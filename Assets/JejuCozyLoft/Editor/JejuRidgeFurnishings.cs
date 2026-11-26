using System.Collections.Generic;
using System.Linq;
using UdonSharpEditor;
using UnityEngine;
using VRC.SDK3.Components;
using Object = UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitRidgeFabricGrabs()
        {
            if (root.Find("RidgeEastClothGrabLeft")) return false;
            foreach (string end in new[]{"South","North","West","East"}) {
                bool sideWindow = end=="West" || end=="East";
                var old = T("Ridge"+end+"HandGrip");
                var rail = old.GetComponent<JejuRailGrip>().rail;
                if (old.Find("Grip")) Object.DestroyImmediate(old.Find("Grip").gameObject);
                // Retain the synced rail behaviour on the old pull; remove only its interaction and hardware.
                var toggle=rail.GetComponent<BoxCollider>();
                if (toggle) { toggle.enabled=false; Record(toggle); }
                foreach (var part in rail.transform.Cast<Transform>().Where(t=>t.name.EndsWith("Cord")||t.name.EndsWith("Weight")).ToArray())
                    Object.DestroyImmediate(part.gameObject);
                var intoRoom=(end=="West"?Vector3.right:end=="East"?Vector3.left:end=="South"?Vector3.forward:Vector3.back);
                for (int i=0;i<2;i++) {
                    var leaf=i==0?rail.slideLeafMid:rail.slideLeafLead;
                    var pickup=i==1?old.gameObject:Object.Instantiate(old.gameObject,root);
                    if (i==0) pickup.name="Ridge"+end+"ClothGrabLeft";
                    var body=leaf.GetComponent<MeshFilter>().sharedMesh.bounds;
                    Vector3 openCenter=i==0?rail.midOpenLocalPos:rail.leadOpenLocalPos;
                    Vector3 shutCenter=i==0?rail.midClosedLocalPos:rail.leadClosedLocalPos;
                    Vector3 openScale=i==0?rail.midOpenLocalScale:rail.leadOpenLocalScale;
                    Vector3 shutScale=i==0?rail.midClosedLocalScale:rail.leadClosedLocalScale;
                    // The invisible grasp volume follows the hem, including the changing width of the pleats.
                    Vector3 Hem(Vector3 center, Vector3 scale) {
                        float inner=i==0?body.max.x:body.min.x;
                        var p=leaf.parent.TransformPoint(center)+leaf.rotation*V(inner*scale.x,0,body.center.z*scale.z);
                        p+=intoRoom*.026f+(sideWindow?Vector3.forward:Vector3.right)*(i==0?-.080f:.080f);
                        p.y=6.61f;
                        return p;
                    }
                    var grip=pickup.GetComponent<JejuRailGrip>();grip.openPoint=Hem(openCenter,openScale);
                    grip.closedPoint=Hem(shutCenter,shutScale);grip.rail=rail;
                    pickup.transform.position=grip.openPoint;Record(pickup.transform);
                    var hit=pickup.GetComponent<BoxCollider>();
                    hit.size=sideWindow?V(.090f,1.28f,.166f):V(.166f,1.28f,.090f);hit.center=Vector3.zero;Record(hit);
                    var hand=pickup.GetComponent<VRCPickup>();hand.InteractionText="커튼 천 잡고 밀기";Record(hand);
                    Sync(grip);
                }
            }
            return true;
        }

        static bool FitRidgeCurtainReveals()
        {
            if (root.Find("RidgeWestTrackNorth")) return false;
            var cloth = Object.Instantiate(T("RidgeEastCurtain0").GetComponent<MeshFilter>().sharedMesh);
            var vertices = cloth.vertices;
            var bounds = cloth.bounds;
            // Finish both selvages on the track centreline so the two curtains can meet edge to edge.
            for (int i = 0; i < vertices.Length; i++) {
                var v = vertices[i];
                float edge = Mathf.Min(v.x - bounds.min.x, bounds.max.x - v.x);
                v.z *= Mathf.SmoothStep(0, 1, Mathf.Clamp01(edge / .072f));
                vertices[i] = v;
            }
            cloth.vertices = vertices;
            cloth.RecalculateNormals(); cloth.RecalculateBounds(); cloth.RecalculateTangents();
            cloth = SaveBlockMesh(cloth, "RidgeFinishedHems");

            // Solid joinery connects the fixed hems at each return; moving cloth stays inside each track.
            var reveals = New("RidgeWindowReveals",Vector3.zero);
            var walnut = M("Mat_WalnutVeneer");
            foreach (int sx in new[]{-1,1}) foreach(int sz in new[]{-1,1}) {
                float tip = sx < 0 ? -1.388f : 2.648f;
                float side = sx < 0 ? -1.418f : 2.673f;
                float outer = sx < 0 ? -1.53f : 2.79f;
                var outline = new[]{V(tip,0,sz*1.62f),V(side,0,sz*1.563f),V(outer,0,sz*1.563f),
                    V(outer,0,sz*1.80f),V(tip,0,sz*1.80f)};
                for(int edge=0;edge<outline.Length;edge++) {
                    var a=outline[edge];var b=outline[(edge+1)%outline.Length];
                    CampPart(reveals,"Jamb",CampSurface(1,1,(u,v)=>
                        Vector3.Lerp(a,b,u)+Vector3.up*Mathf.Lerp(5.65f,7.865f,v),true),walnut);
                }
            }
            // The touchscreen belongs to the central cabinet, alongside the mirror and below the reading lamp.
            Detail(reveals,"Media stile",V(-1.529f,6.743f,1.030f),V(.131f,2.316f,.220f),walnut);
            BakeDetailGroup(reveals);
            var console=T("RidgeMediaConsoleBacking");
            console.position=V(-1.428f,6.536f,.774f);
            console.localScale=V(.064f,.374f,.647f);Record(console);
            var controls=T("HideoutTelevision").Find("ScreenUI");
            controls.position=V(-1.394f,6.536f,.774f);controls.localScale*=.669f;Record(controls);
            FitTouchSurface((RectTransform)controls.Find("Canvas"));

            foreach (string end in new[]{"West", "East", "South", "North"}) {
                bool lateral = end == "West" || end == "East";
                bool west = end == "West";
                var axis = lateral ? Vector3.forward : Vector3.right;
                var inward = west ? Vector3.right : end == "East" ? Vector3.left :
                    end == "North" ? Vector3.back : Vector3.forward;
                // Coordinates of the usable track between the corner reveals. The west cabinet has
                // its own solid backboard from z=-.92 to +.92, with a separate opening to each side.
                var centre = lateral ? V(west ? -1.418f : 2.673f,7.836f,0) :
                    V(.63f,7.836f,end == "South" ? -1.62f : 1.62f);
                float half = lateral ? 1.563f : 2.018f;
                var rail = T("Ridge"+end+"HandGrip").GetComponent<JejuRailGrip>().rail;
                if (lateral) {
                    var track = T("Ridge"+end+"Track");
                    float left = -half, right = west ? -.940f : half;
                    track.position = centre + axis * ((left + right) * .5f);
                    var size = track.localScale; size.y = (right-left)*.5f; track.localScale = size; Record(track);
                    if (west) SpringRod("RidgeWestTrackNorth",centre + axis*1.144f,centre + axis*half,.021f,M("Mat_MetalDark"));
                }
                for (int i=0; i<2; i++) {
                    bool left = i == 0;
                    float sign = left ? -1f : 1f;
                    float inner = west ? (left ? -.940f : 1.144f) : 0f;
                    float outer = sign * half;
                    float width = Mathf.Abs(outer - inner);
                    var leaf = left ? rail.slideLeafMid : rail.slideLeafLead;
                    var filter = leaf.GetComponent<MeshFilter>();
                    filter.sharedMesh = cloth; Record(filter);
                    // Keep a fixed gathered jamb and a moving hem throughout the interpolation.
                    var deployed = V(width / bounds.size.x, rail.midClosedLocalScale.y, lateral ? .34f : .66f);
                    var gathered = deployed; gathered.x *= west ? .30f : .19f;
                    var shut = centre + axis * ((inner+outer)*.5f - bounds.center.x*deployed.x);
                    var open = centre + axis * (outer - sign*gathered.x*bounds.size.x*.5f - bounds.center.x*gathered.x);
                    leaf.position = open; leaf.localScale = gathered; Record(leaf);
                    if (left) {
                        rail.midOpenLocalPos = leaf.localPosition; rail.midClosedLocalPos = leaf.parent.InverseTransformPoint(shut);
                        rail.midOpenLocalScale = gathered; rail.midClosedLocalScale = deployed;
                    } else {
                        rail.leadOpenLocalPos = leaf.localPosition; rail.leadClosedLocalPos = leaf.parent.InverseTransformPoint(shut);
                        rail.leadOpenLocalScale = gathered; rail.leadClosedLocalScale = deployed;
                    }
                    var grab = T("Ridge"+end+(left ? "ClothGrabLeft" : "HandGrip")).GetComponent<JejuRailGrip>();
                    float hem = left ? bounds.max.x : bounds.min.x;
                    var handInset = axis*(sign*.050f) + inward*.018f;
                    var openGrip = open + axis*(hem*gathered.x) + handInset;
                    var closedGrip = shut + axis*(hem*deployed.x) + handInset;
                    openGrip.y = closedGrip.y = 6.61f;
                    grab.openPoint = openGrip; grab.closedPoint = closedGrip;
                    grab.transform.position = openGrip; Record(grab.transform); Sync(grab);
                }
                Sync(rail);
            }
            return true;
        }

        static bool RestWindowCushions()
        {
            var nook=T("RidgeWindowNook");
            var filter=nook.GetComponent<MeshFilter>();
            if (UnityEditor.AssetDatabase.GetAssetPath(filter.sharedMesh)==F+"Village_SupportedWindowCushions.asset") return false;
            var mesh=Object.Instantiate(filter.sharedMesh); var points=mesh.vertices;
            var normals=mesh.normals; var world=points.Select(nook.TransformPoint).ToArray();
            var materials=nook.GetComponent<Renderer>().sharedMaterials;
            // Remove the two draw batons that were originally baked into the furnishing mesh.
            bool Baton(int i) => Mathf.Abs(world[i].x-2.545f)<.013f &&
                Mathf.Abs(Mathf.Abs(world[i].z)-1.556f)<.013f && world[i].y>6.16f;
            for(int sub=0;sub<mesh.subMeshCount;sub++){
                if(materials[sub].name!="Mat_MetalBrass" && materials[sub].name!="SpringThresholdWalnut")continue;
                var tri=mesh.GetTriangles(sub);var keep=new List<int>();
                for(int k=0;k<tri.Length;k+=3)
                    if(!(Baton(tri[k]) && Baton(tri[k+1]) && Baton(tri[k+2]))){keep.Add(tri[k]);keep.Add(tri[k+1]);keep.Add(tri[k+2]);}
                mesh.SetTriangles(keep,sub,false);
            }
            foreach (var cushion in new[]{("RidgeClayLinen",.08f,-48f),("PercaleIvory",.32f,-44f),("Spring_LinenBlue",1.01f,-49f)}) {
                int sub=System.Array.FindIndex(materials,m=>m.name==cushion.Item1);
                var group=mesh.GetTriangles(sub).Distinct().Where(i=>world[i].x>2.25f && world[i].y>5.64f &&
                    world[i].y<6.15f && Mathf.Abs(world[i].z-cushion.Item2)<.23f).ToArray();
                if (group.Length<100) throw new System.InvalidOperationException("Missing cushion fabric "+cushion.Item1);
                var q=Quaternion.AngleAxis(cushion.Item3,Vector3.forward);
                var pivot=V(2.53f,5.84f,cushion.Item2);
                var rotated=group.Select(i=>pivot+q*(world[i]-pivot)).ToArray();
                // Seat the lower seam in the pad and find where the cushion actually bears against the upper slat.
                float dy=5.690f-rotated.Min(p=>p.y);
                float rear=rotated.Where(p=>Mathf.Abs(p.y+dy-5.877f)<.0365f).Max(p=>p.x);
                var offset=V(2.598f-rear,dy,cushion.Item1=="PercaleIvory" ? .14f : 0f);
                for(int j=0;j<group.Length;j++){
                    int i=group[j];points[i]=nook.InverseTransformPoint(rotated[j]+offset);
                    normals[i]=nook.InverseTransformDirection(q*nook.TransformDirection(normals[i]));
                }
            }
            mesh.vertices=points;mesh.normals=normals;mesh.RecalculateTangents();mesh.RecalculateBounds();
            filter.sharedMesh=SaveBlockMesh(mesh,"SupportedWindowCushions");Record(filter);
            return true;
        }
    }
}
