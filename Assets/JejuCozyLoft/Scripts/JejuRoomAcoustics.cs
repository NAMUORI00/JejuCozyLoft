using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuRoomAcoustics : UdonSharpBehaviour
    {
        public AudioLowPassFilter[] lowpass;
        public AudioReverbFilter[] gain;
        public JejuDoorController bathDoor, entryDoor, slidingDoor, terraceDoor;
        public Transform microphoneCapsule;
        public Vector3 chairCenter, microphoneAxis;
        private VRCPlayerApi[] speakers = new VRCPlayerApi[100];
        private VRCPlayerApi amplified;
        private float previousGain, voiceCheck;
        private void UpdateDeskVoice(){
            if(microphoneCapsule==null || Time.time<voiceCheck)return;
            voiceCheck=Time.time+.35f;
            int count=VRCPlayerApi.GetPlayerCount();
            if(count>speakers.Length)speakers=new VRCPlayerApi[count];
            VRCPlayerApi.GetPlayers(speakers);
            VRCPlayerApi nearest=null;float best=2f;
            for(int i=0;i<count;i++){
                var p=speakers[i];if(!Utilities.IsValid(p)||p.isLocal)continue;
                var head=p.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
                Vector3 offset=head-microphoneCapsule.position;
                Vector3 seat=head-chairCenter;
                if(seat.x*seat.x+seat.z*seat.z>.50f*.50f || seat.y<.12f || seat.y>1.38f ||
                    offset.sqrMagnitude>.92f*.92f || Vector3.Dot(offset.normalized,microphoneAxis)<.10f)continue;
                if(offset.sqrMagnitude<best){best=offset.sqrMagnitude;nearest=p;}
            }
            if(amplified==nearest)return;
            if(Utilities.IsValid(amplified))amplified.SetVoiceGain(previousGain);
            amplified=nearest;
            if(Utilities.IsValid(nearest)){
                previousGain=nearest.GetVoiceGain();nearest.SetVoiceGain(Mathf.Min(24f,previousGain+3f));
            }
        }
        private float[] blend;
        private float nextCheck,lastCheck;
        private void Start(){blend=new float[lowpass.Length];}
        // Positive clearance inside each room, with continuous transitions around openings.
        private float Box(Vector3 p,float x0,float x1,float z0,float z1,float y0,float y1){
            float edge=Mathf.Min(Mathf.Min(p.x-x0,x1-p.x),Mathf.Min(p.z-z0,z1-p.z));
            edge=Mathf.Min(edge,Mathf.Min(p.y-y0,y1-p.y));
            return Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.40f,.40f,edge));
        }
        private Vector4 Rooms(Vector3 p){
            return new Vector4(Box(p,4.80f,8.50f,-2.71f,1.55f,-.7f,3.56f),
              Box(p,-6.91f,-3.45f,.41f,3.16f,-.7f,2.63f),
              Box(p,2.16f,4.78f,1.41f,2.88f,-.7f,2.65f),
              Box(p,-3.44f,.76f,-2.86f,-.76f,2.25f,5f));
        }
        private float Inside(Vector3 p){return Mathf.Max(Box(p,-3.51f,4.81f,-2.87f,2.88f,-.7f,5.05f),Mathf.Max(Box(p,4.77f,8.50f,-2.71f,1.55f,-.7f,3.56f),Box(p,-6.91f,-3.42f,.41f,3.16f,-.7f,2.63f)));}
        private void Update(){
            if(Time.time<nextCheck || blend==null || !Utilities.IsValid(Networking.LocalPlayer))return;
            float dt=Time.time-lastCheck;lastCheck=Time.time;nextCheck=Time.time+.10f;
            Vector3 listener=Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
            UpdateDeskVoice();
            var a=Rooms(listener);float house=Inside(listener);
            for(int i=0;i<lowpass.Length;i++){
                var filter=lowpass[i];if(filter==null||gain[i]==null)continue;
                var source=filter.transform.position;var b=Rooms(source);
                float amount=Mathf.Max(Mathf.Abs(a.x-b.x)*.91f,Mathf.Abs(a.y-b.y)*(bathDoor!=null&&bathDoor.isOpen?.58f:1f));
                amount=Mathf.Max(amount,Mathf.Abs(a.z-b.z)*(slidingDoor!=null&&slidingDoor.isOpen?.48f:.88f));
                amount=Mathf.Max(amount,Mathf.Abs(a.w-b.w)*.54f);
                float windowDist=Vector2.Distance(new Vector2(listener.x,listener.z),new Vector2(-.7f,-2.84f));
                float doorDist=Vector2.Distance(new Vector2(listener.x,listener.z),new Vector2(3.91f,2.86f));
                float throughWindow=(terraceDoor!=null?terraceDoor.OpenFraction():0f)*Mathf.Lerp(.23f,.76f,Mathf.Clamp01(1f-windowDist/6f));
                float throughEntry=(entryDoor!=null?entryDoor.OpenFraction():0f)*Mathf.Lerp(.22f,.70f,Mathf.Clamp01(1f-doorDist/4.5f));
                float opening=1f-Mathf.Max(throughWindow,throughEntry);
                amount=Mathf.Max(amount,Mathf.Abs(house-Inside(source))*opening);
                blend[i]=Mathf.Lerp(blend[i],amount,1f-Mathf.Exp(-dt*2.5f));
                var t=blend[i];filter.cutoffFrequency=Mathf.Exp(Mathf.Lerp(9.95f,7.12f,t));gain[i].dryLevel=-1600f*t;
            }
        }
    }
}
