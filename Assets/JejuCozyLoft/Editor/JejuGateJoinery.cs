using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UdonSharpEditor;
using O=UnityEngine.Object;
using Trim=JejuWaterfront.Trim;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    [MenuItem("Jeju/Loft/Fit the courtyard keypad and near ferry")]
    public static void FitCourtyardAccess()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=A+"Scenes/JejuCozyLoft.unity")throw new Exception("Expected the loft");
        original=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        root=original.Single(t=>t.name=="GuestHouseFixtures");
        var gate=O.FindObjectsOfType<JejuOlleGate>().Single();
        FitLockBody(gate);
        gate.InteractionText="번호판 크게 보기";
        Sync(gate);
        var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(gate);
        backing.proximity=3.08f;
        backing.InteractionText=gate.InteractionText;
        Record(backing);
        ValidateGateKeys(gate);
        MooringSteps.FitApproach();
        MooringSteps.Validate();
        if(gate.reader.gameObject.activeSelf || !gate.latch.enabled || gate.latch.isTrigger ||
            gate.latch.gameObject.layer!=27 || gate.reader.GetComponentsInChildren<Button>(true).Length!=14 ||
            !gate.railsTouch.isTrigger || !gate.keypadTouch.isTrigger ||
            !gate.keypadLegend || gate.railsTouch==gate.keypadTouch)
            throw new Exception("Check courtyard pointing targets");
        EditorSceneManager.MarkSceneDirty(scene);
    }

    static void FitLockBody(JejuOlleGate gate)
    {
        const float x=3.53f;
        if((gate.transform.position-V(2.785f,.347f,6.62f)).sqrMagnitude>.00001f ||
           gate.closed.Length!=3)throw new Exception("The surveyed gate has changed");
        Transform At(string name)=>original.FirstOrDefault(t=>t && t.name==name);
        // Keep the controls on the same local gate program.
        gate.railsTouch=gate.railsTouch ? gate.railsTouch : gate.GetComponent<BoxCollider>();
        if(!gate.keypadTouch)gate.keypadTouch=gate.gameObject.AddComponent<BoxCollider>();
        // The previous doorbell faced the inner masonry. Keep the imported
        // components intact and move the letter slot to the street face.
        foreach(string name in new[]{"Court_BellSwitch","Court_Doorbell"}){
            var bell=At(name);
            if(bell){bell.gameObject.SetActive(false);Record(bell.gameObject);}
        }
        void Seat(string name,Vector3 position){
            var part=At(name);
            if(!part)throw new Exception("Lost "+name);
            part.position=position;Record(part);
        }
        Seat("Court_Mailbox",V(4.32f,.531f,7.385f));
        Seat("Court_MailSlot",V(4.32f,.611f,7.52f));

        var kit=new Trim();
        Color32 Paint(int n,byte a=40)=>new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,a);
        var brass=Paint(0xB99C6C);
        var bronze=Paint(0x72563F);
        var dark=Paint(0x253331);
        var oak=Paint(0x765039,10);
        var underside=Paint(0x3F2A21,10);
        var enamel=Paint(0x213132,130);
        var alabaster=Paint(0xFADFB2,100);
        void Bar(Vector3 at,float w,float h,float d,Color32 col,float round=.005f,float seed=0f){
            kit.Beam(at-Vector3.right*w*.5f,at+Vector3.right*w*.5f,Vector3.up,d,h,col,round,seed);
        }
        void Bolt(float xx,float yy,float zz,float radius=.006f){
            kit.Stud(V(xx,yy,zz),V(xx,yy,zz-.0055f),radius,radius*.78f,brass,10);
        }
        // Mounting plate, drip mould and a shadow reveal on the public side.
        Bar(V(4.32f,.486f,7.254f),.38f,.274f,.048f,dark);
        Bar(V(4.32f,.711f,7.391f),.444f,.021f,.278f,bronze);
        Bar(V(4.32f,.594f,7.508f),.344f,.036f,.016f,enamel);
        kit.Stud(V(4.32f,.493f,7.501f),V(4.32f,.493f,7.519f),.017f,.014f,brass,12);

        // The closing poles extend as far as x=5.274. Keep their full
        // swept diameter clear, including the hand-wrapped ends.
        Bar(V(4.494f,.292f,6.755f),1.622f,.743f,.077f,underside);
        Bar(V(4.487f,.297f,6.521f),1.618f,.742f,.038f,underside);
        Bar(V(5.323f,.291f,6.639f),.045f,.745f,.307f,oak);
        for(int k=0;k<7;k++){
            var tint=Paint(new[]{0x90684A,0x865C40,0x93674B,0x845F46,0x8F6244,0x976D50,0x886044}[k],10);
            Bar(V(4.489f,-.016f+k*.101f,6.493f),1.607f,.097f,.028f,tint,.004f,.72f*k);
        }
        foreach(float post in new[]{3.755f,5.228f}){
            Bar(V(post,.282f,6.466f),.069f,.753f,.042f,oak);
            Bar(V(post,.281f,6.853f),.077f,.75f,.171f,dark);
            Bar(V(post,-.1f,6.655f),.097f,.094f,.421f,dark);
            foreach(var p in gate.closed){
                Bar(V(post,p.y-.074f,6.623f),.052f,.028f,.221f,bronze);
                Bar(V(post,p.y-.074f,6.441f),.069f,.051f,.017f,dark,.003f);
                Bolt(post,p.y-.074f,6.434f,.008f);
            }
        }
        Bar(V(4.522f,.664f,6.681f),1.683f,.036f,.476f,oak,.005f);
        Bar(V(4.527f,.686f,6.683f),1.708f,.017f,.506f,bronze,.003f);
        Bar(V(4.53f,.671f,6.434f),1.704f,.023f,.014f,dark,.002f);
        // Basalt piers finish flush with bronze coping. The controller
        // bolts through the right coping into a compact timber pedestal.
        foreach(float pillar in new[]{2.04f,x}){
            Bar(V(pillar,.841f,6.62f),.311f,.035f,.393f,dark);
            Bar(V(pillar,.861f,6.62f),.329f,.019f,.416f,bronze,.004f);
        }
        Bar(V(x,.88f,6.569f),.254f,.029f,.279f,dark);
        Bar(V(x,1.031f,6.568f),.22f,.295f,.201f,oak);
        Bar(V(x,1.029f,6.461f),.236f,.306f,.045f,bronze,.009f);
        Bar(V(x,1.027f,6.432f),.226f,.296f,.028f,dark,.01f);
        Bar(V(x,1.026f,6.414f),.214f,.282f,.014f,enamel,.004f);
        Bar(V(x,1.185f,6.535f),.273f,.018f,.314f,dark);
        Bar(V(x,1.197f,6.533f),.28f,.012f,.327f,bronze,.003f);
        Bar(V(x,1.172f,6.398f),.175f,.009f,.019f,alabaster,.003f);
        foreach(int sign in new[]{-1,1}){
            Bolt(x+sign*.098f,1.155f,6.409f,.004f);
            Bolt(x+sign*.098f,.898f,6.409f,.004f);
        }
        Bar(V(x,1.095f,6.405f),.17f,.0035f,.006f,brass,.001f);
        for(int row=0;row<4;row++)for(int col=0;col<3;col++){
            var colour=Paint((row==3 && col!=1)?0x4D5A55:0x455556,130);
            Bar(V(x+(col-1)*.058f,1.065f-row*.045f,6.403f),.051f,.038f,.012f,colour,.004f);
        }
        // Inlaid studs mark the foot crossing without assigning a public-road zebra.
        for(int i=0;i<2;i++){
            float a=i==0?2.236f:3.324f,z=i==0?1.91f:3.543f;
            for(int j=0;j<6;j++){
                float n=j/5f;
                var at=V(Mathf.Lerp(a,z,n),WalkStudHeight(i,n),7.72f+n*2.183f);
                kit.Stud(at-Vector3.up*.011f,at+Vector3.up*.005f,.038f,.032f,brass,10);
                Bar(at+Vector3.up*.006f,.033f,.004f,.01f,Paint(0xfcd5a2,130),0);
            }
        }
        var mesh=kit.Bake("Jeongnang ironwork");
        var body=At("Jeongnang bronze and cedar");
        if(!body)IslandDrive.Model("Jeongnang bronze and cedar",root,mesh,T("Walkway fittings").GetComponent<MeshRenderer>().sharedMaterial);
        else{
            var mf=body.GetComponent<MeshFilter>();mf.sharedMesh=mesh;Record(mf);
        }

        FitInteractivePost(gate);
    }
 }
}
