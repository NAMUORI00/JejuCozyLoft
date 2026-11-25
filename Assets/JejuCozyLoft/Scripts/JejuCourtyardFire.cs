using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class JejuCourtyardFire : UdonSharpBehaviour
    {
        public GameObject burning;
        public AudioSource crackle;
        [UdonSynced] private bool lit = true;
        private void Start() { ApplyFire(); }

        public override void Interact()
        {
            if (Networking.IsOwner(gameObject)) ToggleOwned();
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(ToggleOwned));
        }

        public void ToggleOwned()
        {
            if (!Networking.IsOwner(gameObject)) return;
            lit = !lit;
            ApplyFire();
            RequestSerialization();
        }

        public override void OnDeserialization() { ApplyFire(); }

        private void ApplyFire()
        {
            burning.SetActive(lit);
            if (lit && !crackle.isPlaying) crackle.Play();
            if (!lit) crackle.Stop();
            InteractionText = lit ? "장작불 끄기" : "장작불 켜기";
        }
    }
}
