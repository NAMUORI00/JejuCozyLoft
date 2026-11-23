using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class JejuWashTowerController : UdonSharpBehaviour
    {
        public Transform washDrumPivot;
        public AudioSource loopAudio;
        public AudioClip chimeClip;
        public MeshRenderer uiQuadRenderer;

        [UdonSynced] public bool isRunning;

        private float _spinSpeed;
        private float _cycleTimer;

        private void Start()
        {
            isRunning = false;
            _spinSpeed = 0f;
            _cycleTimer = 0f;
            InteractionText = "세탁 · 건조 시작";
            if (loopAudio != null) loopAudio.volume = 0f;
        }

        public override void Interact()
        {
            if (Networking.LocalPlayer != null && !Networking.IsOwner(gameObject))
            {
                Networking.SetOwner(Networking.LocalPlayer, gameObject);
            }
            isRunning = !isRunning;
            _cycleTimer = 0f;
            InteractionText = isRunning ? "세탁 · 건조 정지" : "세탁 · 건조 시작";
            if (loopAudio != null && chimeClip != null)
            {
                loopAudio.PlayOneShot(chimeClip, 0.75f);
            }
            RequestSerialization();
        }

        public override void OnDeserialization()
        {
            InteractionText = isRunning ? "세탁 · 건조 정지" : "세탁 · 건조 시작";
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float targetSpeed = isRunning ? 210f : 0f;
            _spinSpeed = Mathf.MoveTowards(_spinSpeed, targetSpeed, dt * 160f);

            if (washDrumPivot != null && _spinSpeed > 0.1f)
            {
                _cycleTimer += dt;
                float dir = Mathf.Sin(_cycleTimer * 0.6f) >= -0.2f ? 1f : -0.75f;
                washDrumPivot.Rotate(Vector3.forward, _spinSpeed * dir * dt, Space.Self);
            }

            if (loopAudio != null)
            {
                float targetVol = isRunning ? 0.36f : 0f;
                loopAudio.volume = Mathf.MoveTowards(loopAudio.volume, targetVol, dt * 1.1f);
                if (loopAudio.volume > 0.005f && !loopAudio.isPlaying) loopAudio.Play();
                else if (loopAudio.volume <= 0.005f && loopAudio.isPlaying) loopAudio.Pause();
            }
        }
    }
}
