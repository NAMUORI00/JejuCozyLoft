using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using VRC.SDKBase;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        [MenuItem("Jeju/Loft/Fit mirrors and coastal gardens")]
        public static void RefreshCozyViews()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != A+"Scenes/JejuCozyLoft.unity") return;
            original = scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
            root = original.First(t=>t.name=="GuestHouseFixtures");
            if (FinishCozyViews()) EditorSceneManager.MarkSceneDirty(scene);
        }

        // Blender landmarks have arbitrary pivots. Resize in world axes, preserving
        // the reflection plane, its horizontal centre, UVs and any linked objects.
        static void SizeLandmark(Transform t, float width, float low, float high, float? centreX=null)
        {
            var mesh = t.GetComponent<MeshFilter>().sharedMesh;
            Bounds Box()
            {
                var b = mesh.bounds;
                var ext = Vector3.zero;
                for (int k=0;k<3;k++) {
                    var v = Vector3.zero;
                    v[k] = b.extents[k];
                    v = t.TransformVector(v);
                    ext += V(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z));
                }
                return new Bounds(t.TransformPoint(b.center),ext*2);
            }
            var before = Box();
            var scale = t.localScale;
            for (int k=0;k<3;k++) {
                Vector3 axis = Vector3.zero;
                axis[k] = 1;
                var dir = t.TransformDirection(axis);
                if (Mathf.Abs(dir.y)>.999f) scale[k] *= (high-low)/before.size.y;
                if (width>0 && Mathf.Abs(dir.x)>.999f) scale[k] *= width/before.size.x;
            }
            t.localScale = scale;
            t.position += V(centreX??before.center.x,(low+high)*.5f,before.center.z)-Box().center;
            Record(t);
        }

        static bool FinishCozyViews()
        {
            if (root.Find("FullLengthMenuRail")) return false;
            var mirrors = root.gameObject.scene.GetRootGameObjects()
                .SelectMany(o=>o.GetComponentsInChildren<VRC_MirrorReflection>(true)).ToArray();
            foreach (var mirror in mirrors)
            {
                string id=mirror.name;
                if (id.StartsWith("VRCMirror_")) SizeLandmark(mirror.transform,.94f,0,2.40f);
                if (id.StartsWith("VanityMirror") || id=="BathroomSilverMirror") SizeLandmark(mirror.transform,.72f,.89f,2.22f);
                if (id.StartsWith("TVFrontAvatar")) SizeLandmark(mirror.transform,0,.005f,2.36f);
                if (id.StartsWith("GlazingMirror") || id.StartsWith("VRCTerraceMirror_"))
                    SizeLandmark(mirror.transform,0,.005f,2.26f);
                if (id.StartsWith("Camp")) SizeLandmark(mirror.transform,0,-.10f,2.15f);
            }
            SizeLandmark(T("Mirror_Surface_Placeholder"),.94f,0,2.40f);
            SizeLandmark(T("Mirror_Backing_Standoff"),.88f,.02f,2.38f);
            foreach (string side in new[]{"L","R"}) {
                float sign=side=="L"?1:-1;
                SizeLandmark(T("Mirror_Trim_"+side),0,0,2.40f,.99f+.480f*sign);
                SizeLandmark(T("Mirror_HaloLED_"+side),0,.01f,2.39f,.99f+.463f*sign);
            }
            SizeLandmark(T("Mirror_Trim_Top"),.98f,2.40f,2.42f);
            SizeLandmark(T("Mirror_Trim_Bottom"),.98f,0,.006f);
            SizeLandmark(T("Mirror_HaloLED_Top"),.94f,2.382f,2.395f);
            SizeLandmark(T("Mirror_HaloLED_Bottom"),.94f,.008f,.016f);
            SizeLandmark(T("Bath_Mirror_Frame"),.79f,.855f,2.255f);
            SizeLandmark(T("Bath_Mirror_Glass"),.72f,.89f,2.22f);

            var rail=New("FullLengthMenuRail",V(1.76f,1.22f,2.76f));
            void Place(string name, Vector3 pos, Transform parent, float scale=0)
            {
                var t=T(name);
                if(parent) t.SetParent(parent,true);
                t.position=pos;
                if(scale>0) t.localScale=Vector3.one*scale;
                if(t is RectTransform panel) FitTouchSurface(panel);
                Record(t);
            }
            Place("TVMirrorWallControlBacking",V(1.76f,1.319f,2.769f),rail);
            Place("Mirror_SidePanel_Canvas",V(1.76f,1.319f,2.756f),rail);
            Place("HallMirrorPanel",V(1.76f,.898f,2.750f),rail,.00126f);
            Place("VanityMirrorPanel",V(-5.19f,1.24f,.543f),null,.00126f);
            foreach(bool bath in new[]{false,true})
            {
                var controller=T(bath?"VanityMirrorOptions":"HallMirrorOptions").GetComponent<JejuMirrorController>();
                controller.controlCaption=bath?"욕실 거울":"전신 거울";
                var label=controller.mirrorStatusLabels[0];
                label.text=controller.controlCaption+" · HQ";
                label.fontSize=18;
                Record(label);
                controller.heightControls=bath?T("VanityMirrorPanel"):rail;
                controller.controlHeightLimits=bath?new Vector2(.67f,1.78f):new Vector2(.69f,1.76f);
                Sync(controller);
            }

            // Keep the deck centre and the sea horizon free. Use a narrow stand
            // next to the stone wall with the control surface angled into the deck.
            var tab=T("DeckTablet");
            var turn=Quaternion.Euler(21,224,0);
            var point=V(-3.056f,.935f,-4.155f);
            tab.SetPositionAndRotation(point,turn);Record(tab);
            var touch=(RectTransform)T("VerandaOutside_MirrorUI_Canvas");
            touch.SetPositionAndRotation(point-turn*Vector3.forward*.014f,turn);
            touch.localScale=Vector3.one*.000925f;
            FitTouchSurface(touch);Record(touch);
            var foot=T("TabletFolioBase");foot.position=V(-3.11f,.054f,-4.21f);Record(foot);
            var arm=T("TabletFolioSupport");arm.localScale=V(.060f,.912f,.045f);
            arm.position=V(-3.11f,.48f,-4.21f);Record(arm);
            // Fit the pointer surfaces to their existing graphics, including the
            // smaller bedside and upper-room menus. Leave the two panoramas clear.
            foreach(var name in new[]{"VerandaWindow_MirrorUI_Canvas","CampMirrorControls","RidgeCurtainMirrorSettings",
                     "HideoutMirrorMenu","BedsideMirrorControl"}) FitTouchSurface((RectTransform)T(name));
            FitVistaGlass();
            PlantCozyBorders();
            return true;
        }
    }
}
