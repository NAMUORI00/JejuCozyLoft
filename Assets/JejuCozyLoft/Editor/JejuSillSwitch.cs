using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using Trim = JejuWaterfront.Trim;
using O = UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        [MenuItem("Jeju/Loft/Fit the room side window switch")]
        public static void FitWindowSwitch()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != A+"Scenes/JejuCozyLoft.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the loft in edit mode");
            var h = O.FindObjectsOfType<JejuAtticAccess>(true).Single(x => x.hatchPivot);
            FitSillRocker(h);
            Sync(h);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void FitSillRocker(JejuAtticAccess h)
        {
            var button = h.sillButton;
            var handle = h.windowHandle;
            if (!button || !handle || !h.paneTouch || !h.sash ||
                (h.sash.parent.position-V(.08f,6.79f,-1.872f)).sqrMagnitude > .0004f)
                throw new InvalidOperationException("Check window track and crossing controls");

            // Fixed to the panelling between the bed and the flower shelf.
            // The top edge tucks under the sill. The angled face is visible
            // above the low wall both from the aisle and from a seated pose.
            var t = button.transform;
            t.SetParent(h.sash.parent,false);
            t.localScale = Vector3.one;
            t.SetPositionAndRotation(V(.952f,5.59f,-1.704f), Quaternion.Euler(-28f,0,0));
            t.gameObject.name = "Room side roof switch";
            t.gameObject.layer = 0;
            t.gameObject.SetActive(true);
            Record(t); Record(t.gameObject);
            var mat = GameObject.Find("Walkway fittings").GetComponent<MeshRenderer>().sharedMaterial;
            Color32 Ink(int rgb, byte finish=40) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,finish);
            var brass = Ink(0xB59058);
            var seal = Ink(0x302922,130);
            var walnut = Ink(0x66452F,10);
            var cream = Ink(0xF8DBA5,100);

            Transform Part(string id, Trim kit, Vector3 offset)
            {
                var child = t.Find(id);
                var mesh = kit.Bake(id);
                if (!child) child = IslandDrive.Model(id,t,mesh,mat);
                child.localPosition = offset;
                child.localRotation = Quaternion.identity;
                child.localScale = Vector3.one;
                var filter = child.GetComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                Record(child); Record(filter);
                return child;
            }
            void Bar(Trim g, float width, float height, float face, float depth, Color32 colour, float bevel)
            {
                g.Beam(V(-width*.5f,0,face),V(width*.5f,0,face),Vector3.up,depth,height,colour,bevel);
            }
            var kit = new Trim();
            // Wedge follows the incline instead of intersecting the room face.
            Vector3 Pad(float x, float y, bool back)
            {
                var q = V(x,y,-.007f);
                if (!back) return q;
                var at = t.TransformPoint(q);
                at.z = -1.751f;
                return t.InverseTransformPoint(at);
            }
            const float l=.081f, b=.048f;
            foreach (int i in new[]{-1,1})
            {
                kit.Quad(Pad(l*i,-b,true),Pad(l*i,b,true),Pad(l*i,b,false),Pad(l*i,-b,false),Vector3.right*i,walnut);
                kit.Quad(Pad(-l,b*i,true),Pad(l,b*i,true),Pad(l,b*i,false),Pad(-l,b*i,false),Vector3.up*i,walnut);
            }
            Bar(kit,.169f,.103f,-.004f,.012f,seal,.003f);
            Bar(kit,.165f,.099f,.002f,.006f,brass,.002f);
            Bar(kit,.157f,.091f,.005f,.006f,seal,.002f);
            foreach (int side in new[]{-1,1})
                kit.Stud(V(.069f*side,0,.007f),V(.069f*side,0,.009f),.0045f,.0036f,brass,12);
            Part("Sill switch bronze rim",kit,Vector3.zero);

            var key = new Trim();
            Bar(key,.118f,.073f,0,.017f,Ink(0x2A4241,130),.004f);
            // Inlaid roof, eaves and an upward arrow. The rocker and its legend
            // pivot together. No canvas intercepts the use ray.
            void Line(float x,float y,float u,float v, float radius)
            {
                key.Stud(V(x,y,.0085f),V(u,v,.0085f),radius,radius,cream,8);
            }
            Line(-.045f,0,-.029f,.014f,.00145f);
            Line(-.029f,.014f,-.013f,0,.00145f);
            Line(-.029f,-.014f,-.029f,.004f,.00155f);
            Line(-.036f,-.003f,-.029f,.004f,.0014f);
            Line(-.029f,.004f,-.022f,-.003f,.0014f);
            var cap = Part("Sill switch key",key,V(0,0,.0174f));
            var label = cap.Find("Inscription");
            if (!label)
            {
                label = new GameObject("Inscription",typeof(RectTransform),typeof(Canvas)).transform;
                label.SetParent(cap,false);
                var rt = (RectTransform)label;
                rt.sizeDelta = new Vector2(300,152);
                rt.localScale = Vector3.one*.00019f;
                rt.localPosition = V(.022f,0,.0097f);
                rt.localRotation = Quaternion.Euler(0,180,0);
                label.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var font = AssetDatabase.LoadAssetAtPath<Font>(A+"Fonts/NanumGothic-Bold.ttf");
                var text = JejuWorldBuilder.MakeLabel(rt,font,"Roof","지붕",Vector2.zero,rt.sizeDelta,109,FontStyle.Normal,new Color32(255,221,162,255));
                text.raycastTarget = false;
            }
            h.sillRocker = cap;
            var hit = button.GetComponent<BoxCollider>();
            hit.center=V(0,0,.019f);
            hit.size=V(.185f,.127f,.056f);
            hit.isTrigger = true;
            hit.enabled = false;
            Record(hit);
            h.sillTouch = hit;
            h.paneTouch.enabled = false;
            Record(h.paneTouch);
            button.gateway=h; button.isSill=true; button.isWindowHandle=false;
            handle.gateway=h; handle.isSill=false; handle.isWindowHandle=true;
            void Bind(JejuAtticAccess part, string caption, float distance)
            {
                part.InteractionText=caption;
                Sync(part);
                var u=UdonSharpEditorUtility.GetBackingUdonBehaviour(part);
                u.InteractionText=caption;
                u.DisableInteractive=false;
                u.proximity=distance;
                Record(u);
            }
            Bind(button,"창문 열고 지붕으로",2.85f);
            Bind(handle,"창문 열고 방으로",2.6f);
        }
    }
}
