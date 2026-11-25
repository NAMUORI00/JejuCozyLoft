using System.Linq;
using UnityEngine;
using UdonSharpEditor;
using VRC.SDK3.Components;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitRidgeWindows()
        {
            if (root.Find("RidgeEastRail")) return false;
            const float lift=.85f;
            foreach(var id in new[]{"RidgeHideout","RidgeWindowNook"}){
                var t=T(id);var f=t.GetComponent<MeshFilter>();var m=Object.Instantiate(f.sharedMesh);
                var a=m.vertices;
                for(int i=0;i<a.Length;i++){
                    var p=t.TransformPoint(a[i]);
                    p.y+=lift*Mathf.InverseLerp(id=="RidgeWindowNook"?6.15f:5.68f,6.98f,p.y);
                    a[i]=t.InverseTransformPoint(p);
                }
                m.vertices=a;m.RecalculateBounds();
                f.sharedMesh=SaveBlockMesh(m,id+"Raised");Record(f);
            }
            void Taller(BoxCollider hit){
                hit.size+=Vector3.up*lift;hit.center+=Vector3.up*(lift/2); Record(hit);
            }
            Taller(T("RidgeRoomBoundary").GetComponent<BoxCollider>());
            var access=T("KitchenSealedRooflight").GetComponent<JejuAtticAccess>();access.ridgeHeight+=lift;Sync(access);
            foreach(int side in new[]{-1,1}){
                var roof=T("HideoutCeiling"+side);roof.position+=Vector3.up*lift;Record(roof);
                foreach(var part in new[]{"HideoutEndWall","HideoutSideWall"})Taller(T(part+side).GetComponent<BoxCollider>());
                foreach(var part in new[]{"RidgePanorama","RidgeSideLight"}){
                    var t=T(part+side);var s=t.localScale;
                    s.y+=lift;t.localScale=s;t.position+=Vector3.up*lift*.5f;Record(t);
                }
            }

            foreach(string end in new[]{"South","North","West","East"}){
                bool lateral=end=="West" || end=="East";
                int side=end=="South" || end=="West"?-1:1;
                var axis=lateral?Vector3.forward:Vector3.right;
                var normal=lateral?Vector3.right:Vector3.forward;
                var center=lateral?V(side<0?-1.495f:2.713f,6.986f+lift,0):V(.63f,6.986f+lift,side*1.62f);
                float half=lateral?1.74f:2.09f;
                float full=half/2.08f;
                var r=Quaternion.Euler(0,lateral?-90:0,0);
                var rail=lateral?New("Ridge"+end+"Rail",center).gameObject.AddUdonSharpComponent<JejuDoorController>():
                    T("Ridge"+end+"CurtainPull").GetComponent<JejuDoorController>();
                if(lateral)SpringRod("Ridge"+end+"Track",center-axis*half,center+axis*half,.021f,M("Mat_MetalDark"));
                for(int i=0;i<2;i++){
                    float sign=i==0?-1:1;
                    var leaf=lateral?SpringPrefab("RidgeDrapery","Ridge"+end+"Curtain"+i,center):
                        (i==0?rail.slideLeafMid:rail.slideLeafLead);
                    var open=center+axis*(sign*half*.887f)+normal*(sign*.015f);
                    var shut=center+axis*(sign*(half*.5f-.008f))+normal*(sign*.015f);
                    var stretch=V(full,1+lift/1.347f,lateral?.56f:1f);
                    var gather=V(full*.224f,stretch.y,stretch.z);
                    leaf.SetPositionAndRotation(open,r);leaf.localScale=gather;Record(leaf);
                    if(i==0){rail.slideLeafMid=leaf;rail.midClosedLocalPos=leaf.parent.InverseTransformPoint(shut);
                        rail.midOpenLocalPos=leaf.localPosition;rail.midClosedLocalScale=stretch;rail.midOpenLocalScale=gather;}
                    else{rail.slideLeafLead=leaf;rail.leadClosedLocalPos=leaf.parent.InverseTransformPoint(shut);
                        rail.leadOpenLocalPos=leaf.localPosition;rail.leadClosedLocalScale=stretch;rail.leadOpenLocalScale=gather;}
                }
                rail.isSlidingDoor=true;rail.alsoScaleLeaves=true;rail.startOpen=true;rail.isOpen=true;Sync(rail);
                // The grip follows the leading edge of this window only.
                var closed=center-normal*side*(lateral?.155f:.092f);
                var opened=closed+axis*(half*.776f);
                opened.y=closed.y=6.32f;
                if(end=="West")opened.y=closed.y=5.95f;
                var grip=New("Ridge"+end+"HandGrip",opened);
                var rod=Shape("Grip",opened,V(.027f,.068f,.027f),M("Mat_MetalBrass"),false,PrimitiveType.Capsule);
                rod.transform.SetParent(grip,true);
                var hit=grip.gameObject.AddComponent<BoxCollider>();hit.isTrigger=true;hit.size=V(.12f,.23f,.12f);
                var rb=grip.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
                grip.gameObject.layer=LayerMask.NameToLayer("Pickup");
                var pick=grip.gameObject.AddComponent<VRCPickup>();pick.AutoHold=VRCPickup.AutoHoldMode.No;
                pick.proximity=1.75f;pick.InteractionText="커튼 손잡이 잡고 밀기";
                var driver=grip.gameObject.AddUdonSharpComponent<JejuRailGrip>();driver.openPoint=opened;driver.closedPoint=closed;driver.rail=rail;Sync(driver);
            }
            return true;
        }
    }
}
