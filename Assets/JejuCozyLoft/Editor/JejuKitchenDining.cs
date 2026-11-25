using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitLaundryAndBedside(Transform[] all)
        {
            bool drumAdded = !all.Any(t=>t.name=="WasherSpinningBasket");
            if(drumAdded)
            {
                var washerDrum=SpringPrefab("WasherSpinningBasket","WasherSpinningBasket",Vector3.zero);
                washerDrum.SetParent(Find("WashTower_DrumPivot"),false);
                washerDrum.localPosition=Vector3.zero;washerDrum.localRotation=Quaternion.identity;
                var dryer=SpringPrefab("DryerBasket","DryerBasket",Find("WashTower_DryDrum").GetComponent<Renderer>().bounds.center);
                dryer.rotation=Quaternion.LookRotation(Vector3.right,Vector3.up);Record(dryer);Record(washerDrum);
                foreach(var name in new[] {"WashTower_DryDrum","WashTower_WashDrum","WashTower_LaundryA","WashTower_LaundryB"})
                {var r=Find(name).GetComponent<Renderer>();r.enabled=false;Record(r);}
            }
            if (root.Find("WashTowerFront") && root.Find("BedsideOpalShade")) return drumAdded;
            Transform Find(string name) => all.Single(t => t.name == name);
            if (!root.Find("BedsideOpalShade"))
            {
                var old = Find("Loft_Bedside_Lamp").GetComponent<Renderer>();
                var bounds = old.bounds;
                // This FBX renderer was moved away from its old baked occlusion cells.
                // Keep the globe and its mount together as ordinary dynamic renderers.
                old.enabled = false; Record(old);
                var shade = Shape("BedsideOpalShade",bounds.center,bounds.size,M("Mat_HanjiGlow"),false,PrimitiveType.Sphere);
                var glass = shade.GetComponent<MeshRenderer>();
                glass.allowOcclusionWhenDynamic=false;
                foreach(var name in new[] {"Loft_MoodLamp_Base","Loft_MoodLamp_Ring"})
                {
                    var originalPart=Find(name).GetComponent<MeshRenderer>();
                    var size=originalPart.bounds.size;
                    var replacement=Shape(name+"Fitting",originalPart.bounds.center,V(size.x,size.y*.5f,size.z),originalPart.sharedMaterial,false,PrimitiveType.Cylinder);
                    replacement.GetComponent<MeshRenderer>().allowOcclusionWhenDynamic=false;
                    originalPart.enabled=false;Record(originalPart);
                }
                var light=Find("Lamp_LoftBedside").GetComponent<Light>();
                light.transform.position=bounds.center+Vector3.up*.105f;Record(light.transform);
            }
            if (!root.Find("WashTowerFront"))
            {
                var housing=SpringPrefab("WashTowerFront","WashTowerFront",Vector3.zero);
                foreach(var name in new[] {"LowerBody","UpperBody","CenterConsole","UI_Quad","WashBezel","WashDoor","DryBezel","DryDoor"})
                {
                    var r=Find("WashTower_"+name).GetComponent<MeshRenderer>();r.enabled=false;Record(r);
                }
                var canvas=new GameObject("LaundryStatusDisplay",typeof(RectTransform),typeof(Canvas));
                var panel=(RectTransform)canvas.transform;panel.SetParent(housing,false);
                panel.SetPositionAndRotation(V(7.715f,.971f,-1.62f),Quaternion.LookRotation(Vector3.right,Vector3.up));
                panel.sizeDelta=new Vector2(462,72);panel.localScale=Vector3.one*.001f;
                canvas.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
                var font=Find("Spawn_ControlPanel_Canvas").GetComponentInChildren<UnityEngine.UI.Text>(true).font;
                var label=JejuWorldBuilder.MakeLabel(panel,font,"Mode","세탁 · 건조",new Vector2(-111,0),new Vector2(206,46),22,FontStyle.Normal,new Color(.84f,.84f,.79f));
                var cycle=JejuWorldBuilder.MakeLabel(panel,font,"Cycle","대기",new Vector2(91,0),new Vector2(221,46),23,FontStyle.Bold,new Color(1f,.85f,.60f));
                label.raycastTarget=false;cycle.raycastTarget=false;
                var washer=Find("WashTower_Interact").GetComponent<JejuWashTowerController>();
                washer.cycleDisplay=cycle;Sync(washer);
            }
            return true;
        }
        internal static bool FitKitchenDining(Scene scene)
        {
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            root = all.Single(t => t.name == "GuestHouseFixtures");
            bool appliancesChanged = FitLaundryAndBedside(all);
            if (root.Find("WindowKitchenJoinery")) return FitKitchenPicture() || appliancesChanged;
            Transform Find(string name) => all.Single(t => t.name == name);
            foreach (var t in all.Where(t => t.name.StartsWith("Kitchen_Island_Slat_") ||
                new[] { "Kitchen_Sink_Basin", "Kitchen_Counter_Base", "Kitchen_Counter_Top", "Kitchen_ToeKick",
                        "Kitchen_Island_Base", "Kitchen_Island_Top" }.Contains(t.name)))
                Hide(t);
            var worktop = SpringPrefab("WindowKitchenJoinery", "WindowKitchenJoinery", Vector3.zero);
            var island = SpringPrefab("DiningIsland", "DiningIsland", Vector3.zero);
            SpringPrefab("IslandCounterStools", "IslandCounterStools", Vector3.zero);
            void Solid(Transform parent, Vector3 center, Vector3 size)
            {
                var c = New("CabinetCollision", center, parent).gameObject.AddComponent<BoxCollider>();
                c.size = size;
            }
            Solid(worktop, V(8.031f,.4465f,.089f), V(.642f,.893f,1.398f));
            Solid(worktop, V(7.216f,.4465f,1.096f), V(2.272f,.893f,.622f));
            Solid(island, V(6.077f,.431f,-1.07f), V(.624f,.862f,1.56f));
            Solid(island, V(5.986f,.881f,-1.07f), V(.87f,.04f,1.644f));

            void Place(Transform t, float x, float y, float z)
            {
                var b = t.GetComponentInChildren<Renderer>().bounds;
                t.position += V(x-b.center.x, y-b.min.y, z-b.center.z);
                Record(t);
            }
            var tap = Find("Kitchen_Gooseneck_Faucet");
            tap.rotation = Quaternion.Euler(0,-90,0) * tap.rotation;
            Place(tap,7.17f,.893f,1.223f);
            var board = Find("PrepBoard");
            board.localScale *= 1.55f;
            Place(board,8.013f,.893f,.407f);
            var boardFinish = board.GetComponentInChildren<Renderer>();
            boardFinish.sharedMaterial = M("SpringTimber"); Record(boardFinish);
            Place(Find("CookingSpatula"),7.99f,.893f,.746f);
            Place(Find("CC0_Kitchen_Kettle"),8.086f,.893f,1.128f);
            var backsplash = Find("Kitchen_Backsplash");
            var extent = backsplash.GetComponent<Renderer>().bounds;
            var localZ = backsplash.InverseTransformDirection(Vector3.forward);
            var axis = Mathf.Abs(localZ.x) > .9f ? 0 : Mathf.Abs(localZ.y) > .9f ? 1 : 2;
            var scale = backsplash.localScale; scale[axis] *= 2.013f/extent.size.z;
            backsplash.localScale = scale;
            Place(backsplash,extent.center.x,extent.min.y,.3965f);
            FitKitchenPicture();
            return true;
        }
    }
}

