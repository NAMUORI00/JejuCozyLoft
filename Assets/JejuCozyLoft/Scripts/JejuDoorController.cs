using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class JejuDoorController : UdonSharpBehaviour
    {
        [Header("Mode")]
        public bool isSlidingDoor = false;
        public bool startOpen = false;

        [Header("Swinging Door")]
        public Transform pivotTransform;
        public float closedAngle = 0f;
        public float openAngle = -80f;

        [Header("Sliding Leaves / Curtains")]
        public Transform slideLeafMid;
        public Transform slideLeafLead;
        public Vector3 midClosedLocalPos;
        public Vector3 midOpenLocalPos;
        public Vector3 leadClosedLocalPos;
        public Vector3 leadOpenLocalPos;
        public bool alsoScaleLeaves = false;
        public Vector3 midClosedLocalScale = Vector3.one;
        public Vector3 midOpenLocalScale = Vector3.one;
        public Vector3 leadClosedLocalScale = Vector3.one;
        public Vector3 leadOpenLocalScale = Vector3.one;

        [Header("Colliders & Audio")]
        public Collider[] doorBlockingColliders;
        public AudioSource sfxSource;
        public AudioClip openClip;
        public AudioClip closeClip, pullClip, stayClip;
        private float lastPullSound;
        private float pullAmount;

        [Header("Prompt Strings")]
        public string closedInteractionText = "문 열기";
        public string openInteractionText = "문 닫기";

        [UdonSynced] public bool isOpen;

        [UdonSynced] private bool analog;
        [UdonSynced] private float fraction;
        public Transform[] additionalPanels;
        public Vector3[] additionalClosedPosition, additionalOpenPosition, additionalClosedScale, additionalOpenScale;
        private float nextSend;
        public float OpenFraction() { return _blend; }
        public void DragTo(float value)
        {
            if (!Networking.IsOwner(gameObject)) return;
            if (sfxSource!=null && pullClip!=null) {
                pullAmount+=Mathf.Abs(value-_blend);
                if (pullAmount>.052f && Time.time>lastPullSound){
                    sfxSource.PlayOneShot(pullClip,Mathf.Lerp(.18f,.365f,Mathf.Clamp01(pullAmount*4f)));
                    lastPullSound=Time.time+.211f;
                    pullAmount=0;
                }
            }
            analog = true; fraction = value; isOpen = value >= .5f;
            _targetBlend = _blend = value;
            ApplyDoorTransform(value);
            if(Time.time >= nextSend) { nextSend=Time.time+.17f; RequestSerialization(); }
        }
        public void FinishDrag() { RequestSerialization(); }
        private float _blend;
        private float _targetBlend;
        private bool _hasInitialized;
        private bool _receivedState;

        // Korean when the player's VRChat display language is Korean, English otherwise.
        private bool ko;
        private bool IsKorean(string language) { return language != null && language.StartsWith("ko"); }

        public override void OnLanguageChanged(string language)
        {
            ko = IsKorean(language);
            if (_hasInitialized) InteractionText = Prompt(isOpen);
        }

        // The prompt fields hold the Korean hint set per door in the scene.
        private string Prompt(bool open)
        {
            string label = open ? openInteractionText : closedInteractionText;
            if (ko) return label;
            if (label == "문 열기") return "Open door";
            if (label == "문 닫기") return "Close door";
            if (label == "현관문 열기") return "Open front door";
            if (label == "현관문 닫기") return "Close front door";
            if (label == "현관 방화문 열기") return "Open front door";
            if (label == "현관 방화문 닫기") return "Close front door";
            if (label == "화장실 문 열기") return "Open bathroom door";
            if (label == "화장실 문 닫기") return "Close bathroom door";
            if (label == "3연동 중문 열기") return "Open sliding door";
            if (label == "3연동 중문 닫기") return "Close sliding door";
            if (label == "카페 통유리 창문 열기") return "Open café window";
            if (label == "카페 통유리 창문 닫기") return "Close café window";
            if (label == "커튼 열기") return "Open curtain";
            if (label == "커튼 치기") return "Close curtain";
            if (label == "암막 커튼 열기") return "Open blackout curtain";
            if (label == "암막 커튼 치기") return "Close blackout curtain";
            if (label == "다락 커튼 열기") return "Open loft curtain";
            if (label == "다락 커튼 치기") return "Close loft curtain";
            if (label == "문 고정대 펴기 / 접기") return "Lower / raise door stop";
            return open ? "Close" : "Open";
        }

        private void Start()
        {
            ko = IsKorean(VRCPlayerApi.GetCurrentLanguage());
            if (!_receivedState) isOpen = startOpen;
            _targetBlend = analog ? fraction : (isOpen ? 1f : 0f);
            _blend = _targetBlend;
            _hasInitialized = true;
            ApplyDoorTransform(_blend);
            InteractionText = Prompt(isOpen);
        }

        public override void Interact()
        {
            if (stayOwner != null) { stayOwner.ToggleStay(); return; }
            if (stayPivot != null && stayAngle!=0) return;
            if (Networking.LocalPlayer != null && !Networking.IsOwner(gameObject))
            {
                Networking.SetOwner(Networking.LocalPlayer, gameObject);
            }
            analog = false;
            isOpen = !isOpen;
            ApplyStateChange(true);
            RequestSerialization();
        }

        public override void OnDeserialization()
        {
            _receivedState = true;
            ApplyStateChange(false);
        }

        private void ApplyStateChange(bool playSfx)
        {
            _targetBlend = analog ? fraction : (isOpen ? 1f : 0f);
            InteractionText = Prompt(isOpen);

            if (playSfx && sfxSource != null)
            {
                AudioClip clip = isOpen ? openClip : (closeClip != null ? closeClip : openClip);
                if (clip != null) {
                    if(sfxSource.isPlaying)sfxSource.Stop();
                    sfxSource.PlayOneShot(clip, .69f);
                }
            }
        }

        private void Update()
        {
            if (!_hasInitialized) return;
            if (stayPivot != null) stayPivot.localRotation=Quaternion.RotateTowards(stayPivot.localRotation,Quaternion.Euler(stayAngle,0,0),Time.deltaTime*440f);
            if (Mathf.Abs(_blend - _targetBlend) < 0.001f)
            {
                if (_blend != _targetBlend)
                {
                    _blend = _targetBlend;
                    ApplyDoorTransform(_blend);
                }
                return;
            }
            float step = Time.deltaTime * 3.4f;
            _blend = _targetBlend > _blend
                ? Mathf.Min(_targetBlend, _blend + step)
                : Mathf.Max(_targetBlend, _blend - step);
            ApplyDoorTransform(_blend);
        }

        public Transform stayPivot;
        public float stayLength;
        public JejuDoorController stayOwner;
        [UdonSynced] private float stayAngle;

        public void ToggleStay()
        {
            if (stayPivot == null || Mathf.Abs(_targetBlend-_blend)>.002f) return;
            float next=0;
            if (stayAngle == 0)
            {
                Vector3 origin=stayPivot.position;
                Vector3 outward=-stayPivot.parent.forward;
                float reach=stayLength*.5f;
                for(int i=0;i<3;i++)
                {
                    RaycastHit floor;
                    if(!Physics.Raycast(origin+outward*reach+Vector3.up*.05f,Vector3.down,out floor,stayLength+.08f,~0,QueryTriggerInteraction.Ignore))return;
                    float dy=(floor.point.y+.0135f-origin.y)/stayLength;
                    if(dy < -1 || dy > 0)return;
                    next=-Mathf.Acos(dy)*Mathf.Rad2Deg;
                    reach=stayLength*Mathf.Sqrt(1-dy*dy);
                }
            }
            if (!Networking.IsOwner(gameObject)) Networking.SetOwner(Networking.LocalPlayer,gameObject);
            if(sfxSource!=null && stayClip!=null)sfxSource.PlayOneShot(stayClip,.35f);
            stayAngle=next; RequestSerialization();
        }

        public Transform closerSpindle, closerFrameShoe, closerDrive, closerForearm, closerHinge;
        public float closerDriveLength=.264f, closerRodLength=.285f, closerHandedness=1f;
        private void PoseLink(Transform link,Vector3 a,Vector3 b){
            Vector3 axis=b-a;
            link.position=(a+b)*.5f;link.rotation=Quaternion.LookRotation(axis,Vector3.up);
        }
        public void PoseCloser(){
            if(closerSpindle==null||closerFrameShoe==null||closerDrive==null||closerForearm==null||closerHinge==null)return;
            Vector3 a=closerSpindle.position,b=closerFrameShoe.position;
            Vector3 ab=b-a;ab.y=0f;float dist=Mathf.Max(ab.magnitude,.0001f);Vector3 axis=ab/dist;
            float run=(closerDriveLength*closerDriveLength-closerRodLength*closerRodLength+dist*dist)/(2f*dist);
            float rise=Mathf.Sqrt(Mathf.Max(0f,closerDriveLength*closerDriveLength-run*run));
            Vector3 joint=a+axis*run+Vector3.Cross(Vector3.up,axis)*rise*closerHandedness;
            closerHinge.position=joint;PoseLink(closerDrive,a,joint);PoseLink(closerForearm,joint,b);
        }
        private void ApplyDoorTransform(float t)
        {
            float smooth = analog ? t : t * t * (3f - 2f * t);
            if (additionalPanels != null)
                for (int i=0;i<additionalPanels.Length;i++)
                {
                    additionalPanels[i].localPosition=Vector3.Lerp(additionalClosedPosition[i],additionalOpenPosition[i],smooth);
                    additionalPanels[i].localScale=Vector3.Lerp(additionalClosedScale[i],additionalOpenScale[i],smooth);
                }
            if (!isSlidingDoor && pivotTransform != null)
            {
                float ang = Mathf.Lerp(closedAngle, openAngle, smooth);
                pivotTransform.localRotation = Quaternion.Euler(0f, ang, 0f);
                PoseCloser();
            }
            else if (isSlidingDoor)
            {
                if (slideLeafMid != null)
                {
                    slideLeafMid.localPosition = Vector3.Lerp(midClosedLocalPos, midOpenLocalPos, smooth);
                    if (alsoScaleLeaves)
                        slideLeafMid.localScale = Vector3.Lerp(midClosedLocalScale, midOpenLocalScale, smooth);
                }
                if (slideLeafLead != null)
                {
                    slideLeafLead.localPosition = Vector3.Lerp(leadClosedLocalPos, leadOpenLocalPos, smooth);
                    if (alsoScaleLeaves)
                        slideLeafLead.localScale = Vector3.Lerp(leadClosedLocalScale, leadOpenLocalScale, smooth);
                }
            }

            if (doorBlockingColliders != null)
            {
                bool block = smooth < 0.40f;
                for (int i = 0; i < doorBlockingColliders.Length; i++)
                {
                    if (doorBlockingColliders[i] != null && doorBlockingColliders[i].enabled != block)
                    {
                        doorBlockingColliders[i].enabled = block;
                    }
                }
            }
        }
    }
}
