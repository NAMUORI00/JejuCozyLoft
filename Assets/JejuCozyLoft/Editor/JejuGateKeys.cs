using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UdonSharpEditor;
using Trim=JejuWaterfront.Trim;
using O=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        [MenuItem("Jeju/Loft/Fit the two sides of the gate post")]
        public static void FitGateKeys()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != A+"Scenes/JejuCozyLoft.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the loft in edit mode");
            var gate = O.FindObjectsOfType<JejuOlleGate>().Single();
            if (!gate.reader || !gate.keypadTouch || !gate.railsTouch || !gate.latch.enabled ||
                gate.poles.Length != 3 || (gate.transform.position - V(2.785f,.347f,6.62f)).magnitude > .001f)
                throw new InvalidOperationException("Check existing gate and reader");

            FitInteractivePost(gate);
            var rt = gate.reader;
            // Replace the old bank of slots with one length-independent pulse.
            foreach (var q in rt.Cast<Transform>().Where(t => t.name=="Indicator").ToArray())
                O.DestroyImmediate(q.gameObject);
            var feedback = rt.Find("Input feedback");
            if (!feedback)
            {
                feedback = new GameObject("Input feedback",typeof(RectTransform),typeof(Image)).transform;
                feedback.SetParent(rt,false);
            }
            var pulse = (RectTransform)feedback;
            pulse.sizeDelta = new Vector2(448,6);
            pulse.anchoredPosition = new Vector2(0,235);
            gate.inputFeedback = pulse.GetComponent<Image>();
            gate.inputFeedback.raycastTarget = false;
            gate.inputFeedback.color = gate.unlit;
            Record(pulse); Record(gate.inputFeedback);
            gate.status.text = "비밀번호 입력";
            Record(gate.status);
            rt.gameObject.SetActive(false);
            FitTouchSurface(rt);
            Record(rt.gameObject);
            gate.InteractionText="번호판 크게 보기";
            Sync(gate);
            var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(gate);
            backing.SyncMethod=VRC.SDKBase.Networking.SyncType.Manual;
            backing.proximity=3.08f;
            backing.DisableInteractive=false;
            backing.InteractionText=gate.InteractionText;
            Record(backing);
            ValidateGateKeys(gate);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void FitInteractivePost(JejuOlleGate gate)
        {
            const float x=3.53f;
            var post = gate.transform;
            foreach(string id in new[]{"Enamel lock face","Street release","Street switch base"})
            {
                var old = post.Find(id);
                if (old) O.DestroyImmediate(old.gameObject);
            }
            void Seat(BoxCollider hit, Vector3 p, Vector3 size, bool active)
            {
                hit.center=post.InverseTransformPoint(p);
                hit.size=size;
                hit.isTrigger=true;
                hit.enabled=active;
                Record(hit);
            }
            // Leave the physical reach target behind the key plane. The centre
            // of the post also opens the larger reader when aimed off an edge.
            Seat(gate.keypadTouch,V(x,1.026f,6.465f),V(.287f,.365f,.124f),true);
            Seat(gate.railsTouch,V(2.785f,.350f,6.572f),V(1.240f,.883f,.235f),true);
            if (!gate.returnTouch) gate.returnTouch=gate.gameObject.AddComponent<BoxCollider>();
            Seat(gate.returnTouch,V(3.398f,1.027f,6.697f),V(.237f,.244f,.172f),false);

            var font=AssetDatabase.LoadAssetAtPath<Font>(A+"Fonts/NanumGothic-Bold.ttf");
            var sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Color32 amber=new Color32(255,212,139,255), ivory=new Color32(239,242,222,255);
            Color32 ink=new Color32(15,33,34,252);
            RectTransform Panel(string name,Vector3 pos,Quaternion rotation,Vector2 wh)
            {
                var obj=new GameObject(name,typeof(RectTransform),typeof(Canvas));
                var t=(RectTransform)obj.transform;
                t.SetParent(post,false);
                t.SetPositionAndRotation(pos,rotation);
                t.sizeDelta=wh;
                t.localScale=Vector3.one*.0005f;
                obj.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
                return t;
            }
            Text Label(Transform parent,string id,string words,float y,int size,Color32 colour,float width,float height)
            {
                var result=JejuWorldBuilder.MakeLabel(parent,font,id,words,new Vector2(0,y),new Vector2(width,height),size,FontStyle.Normal,colour);
                result.raycastTarget=false;
                return result;
            }
            Text Push(Transform parent,string words,int px,int py,int w,int h,int size,Color32 paper,Color32 colour,string method)
            {
                var lab=JejuWorldBuilder.MakeUdonButton(parent,font,words,new Vector2(px,py),new Vector2(w,h),paper,gate,method,sprite);
                lab.fontSize=size;
                lab.fontStyle=FontStyle.Normal;
                lab.color=colour;
                lab.raycastTarget=false;
                var button=lab.transform.parent.GetComponent<Button>();
                var img=button.GetComponent<Image>();
                if(sprite) img.type=Image.Type.Sliced;
                img.raycastTarget=true;
                button.targetGraphic=img;
                button.navigation=new Navigation{mode=Navigation.Mode.None};
                var colors=button.colors;
                colors.normalColor=Color.white;
                colors.highlightedColor=new Color(1.36f,1.42f,1.27f,1f);
                colors.pressedColor=new Color(.72f,.84f,.69f,1f);
                colors.selectedColor=Color.white;
                colors.fadeDuration=.05f;
                button.colors=colors;
                return lab;
            }

            var face=Panel("Enamel lock face",V(x,1.025f,6.391f),Quaternion.identity,new Vector2(420,560));
            gate.keypadLegend=Push(face,"크게 보기",0,198,372,106,51,new Color32(34,52,51,238),amber,"_Enlarge");
            var group=(RectTransform)new GameObject("Post keys",typeof(RectTransform)).transform;
            group.SetParent(face,false);
            group.sizeDelta=face.sizeDelta;
            gate.numberKeys=group.gameObject;
            string[] marks={"1","2","3","4","5","6","7","8","9","*","0","#"};
            for(int i=0;i<marks.Length;i++)
            {
                bool action=i==9||i==11;
                string method=i==9?"_Erase":(i==11?"_Confirm":"_Key"+marks[i]);
                var col=i==9?new Color32(93,71,51,237):(i==11?new Color32(34,103,86,249):new Color32(47,65,63,226));
                Push(group,marks[i],(i%3-1)*116,86-i/3*87,110,80,49,col,action?amber:ivory,method);
            }
            Label(group,"How to use","* 지움     # 확인",-241,28,amber,344,44);
            gate.actionText=Push(face,"닫기",0,-67,374,383,84,ink,ivory,"_ToggleGate");
            gate.manualKey=gate.actionText.transform.parent.gameObject;
            Label(gate.manualKey.transform,"Caption","정 낭",110,35,amber,288,60);
            var detail=(RectTransform)new GameObject("Index",typeof(RectTransform),typeof(Image)).transform;
            detail.SetParent(gate.manualKey.transform,false);
            detail.sizeDelta=new Vector2(150,4);
            detail.anchoredPosition=new Vector2(0,-105);
            var line=detail.GetComponent<Image>(); line.raycastTarget=false; line.color=amber;
            gate.manualKey.SetActive(false);
            FitTouchSurface(face);

            // A small return push on the inner edge of the street jamb. Its
            // brass cheek and fasteners are fitted to the existing cedar post.
            var housing=new Trim();
            var brass=new Color32(171,133,79,40);
            var dark=new Color32(35,47,45,130);
            var wood=new Color32(94,63,43,10);
            Vector3 centre=V(3.405f,1.023f,6.671f);
            Quaternion turn=Quaternion.Euler(0,-35f,0);
            Vector3 At(float u,float y,float z)=>centre+turn*V(u,y,z);
            void Layer(float wide,float tall,float z,float depth,Color32 col)
            {
                housing.Beam(At(-wide*.5f,0,z),At(wide*.5f,0,z),Vector3.up,depth,tall,col,.004f);
            }
            housing.Beam(At(0,-.081f,-.049f),At(0,.081f,-.049f),turn*Vector3.forward,.112f,.117f,wood,.004f);
            housing.Beam(V(3.416f,1.023f,6.613f),V(3.50f,1.023f,6.613f),Vector3.up,.06f,.15f,wood,.005f);
            Layer(.155f,.198f,.017f,.048f,dark);
            Layer(.146f,.188f,.042f,.008f,brass);
            Layer(.132f,.174f,.047f,.009f,dark);
            Layer(.107f,.109f,.055f,.009f,new Color32(51,77,72,130));
            foreach(float y in new[]{-.071f,.071f})
                housing.Stud(At(0,y,.051f),At(0,y,.054f),.005f,.004f,brass,10);
            var shoe=IslandDrive.Model("Street switch base",post,housing.Bake("Street side gate switch"),GameObject.Find("Walkway fittings").GetComponent<MeshRenderer>().sharedMaterial);
            shoe.position=Vector3.zero;
            var back=Panel("Street release",At(0,0,.061f),turn*Quaternion.Euler(0,180,0),new Vector2(213,155));
            gate.returnText=Label(back,"Return","잠김",0,60,amber,210,140);
        }

        static void ValidateGateKeys(JejuOlleGate gate)
        {
            var face=gate.transform.Find("Enamel lock face");
            var world=UdonSharpEditorUtility.GetBackingUdonBehaviour(gate);
            if (!gate.inputFeedback || !gate.numberKeys || !gate.manualKey || !gate.returnText || !gate.returnTouch ||
                !gate.latch.enabled || gate.reader.gameObject.activeSelf || gate.manualKey.activeSelf ||
                !gate.numberKeys.activeSelf || !face.GetComponent<VRC.SDK3.Components.VRCUiShape>() ||
                gate.reader.Find("Indicator") || gate.returnTouch.enabled)
                throw new InvalidOperationException("Gate elements or initial state");
            foreach(var panel in new Transform[]{face,gate.reader})
            {
                var controls=panel.GetComponentsInChildren<Button>(true);
                if (controls.Length!=14 || controls.Any(b=>b.onClick.GetPersistentEventCount()!=1 ||
                    b.onClick.GetPersistentTarget(0)!=world || b.onClick.GetPersistentMethodName(0)!="SendCustomEvent"))
                    throw new InvalidOperationException("Missing key event on "+panel.name);
            }
        }
    }
}
