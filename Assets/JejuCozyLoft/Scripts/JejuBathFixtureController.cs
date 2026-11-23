using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class JejuBathFixtureController : UdonSharpBehaviour
    {
        [Header("0 = Sunflower Rain Shower, 1 = Hot Soaking Bathtub")]
        public int fixtureMode = 0;

        [Header("Shower Spray / Bathtub Faucet Stream + Steam")]
        public ParticleSystem primaryWaterParticles;
        public ParticleSystem secondaryMistOrSteamParticles;

        [Header("Bathtub Rising Water Plane")]
        public Transform waterSurfaceTransform;
        public MeshRenderer waterSurfaceRenderer;
        public float waterEmptyLocalY = 0.08f;
        public float waterFullLocalY = 0.36f;

        [Header("Audio Loop")]
        public AudioSource waterAudio;

        [Header("Labels")]
        public string offPrompt = "켜기";
        public string onPrompt = "끄기";

        [UdonSynced] public bool isRunning;

        private float _fillRatio;
        private float _audioGain;

        private void Start()
        {
            isRunning = false;
            _fillRatio = 0f;
            _audioGain = 0f;
            ApplyFixtureImmediate();
        }

        public override void Interact()
        {
            if (Networking.LocalPlayer != null && !Networking.IsOwner(gameObject))
            {
                Networking.SetOwner(Networking.LocalPlayer, gameObject);
            }
            isRunning = !isRunning;
            UpdateVisualPrompt();
            RequestSerialization();
        }

        public override void OnDeserialization()
        {
            UpdateVisualPrompt();
        }

        private void ApplyFixtureImmediate()
        {
            UpdateVisualPrompt();
            if (primaryWaterParticles != null) primaryWaterParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (secondaryMistOrSteamParticles != null) secondaryMistOrSteamParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (waterSurfaceTransform != null)
            {
                Vector3 lp = waterSurfaceTransform.localPosition;
                lp.y = waterEmptyLocalY;
                waterSurfaceTransform.localPosition = lp;
            }
            if (waterSurfaceRenderer != null) waterSurfaceRenderer.enabled = false;
            if (waterAudio != null) waterAudio.volume = 0f;
        }

        private void UpdateVisualPrompt()
        {
            InteractionText = isRunning ? onPrompt : offPrompt;
            if (primaryWaterParticles != null)
            {
                if (isRunning && !primaryWaterParticles.isPlaying) primaryWaterParticles.Play();
                else if (!isRunning && primaryWaterParticles.isPlaying) primaryWaterParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (fixtureMode == 0 && secondaryMistOrSteamParticles != null)
            {
                if (isRunning && !secondaryMistOrSteamParticles.isPlaying) secondaryMistOrSteamParticles.Play();
                else if (!isRunning && secondaryMistOrSteamParticles.isPlaying) secondaryMistOrSteamParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float targetAud = isRunning ? 0.58f : 0f;
            _audioGain = Mathf.MoveTowards(_audioGain, targetAud, dt * 1.4f);
            if (waterAudio != null)
            {
                waterAudio.volume = _audioGain;
                if (_audioGain > 0.005f && !waterAudio.isPlaying) waterAudio.Play();
                else if (_audioGain <= 0.005f && waterAudio.isPlaying) waterAudio.Pause();
            }

            if (fixtureMode == 1)
            {
                float targetFill = isRunning ? 1f : 0f;
                _fillRatio = Mathf.MoveTowards(_fillRatio, targetFill, dt * (isRunning ? 0.22f : 0.14f));

                if (waterSurfaceRenderer != null)
                    waterSurfaceRenderer.enabled = _fillRatio > 0.02f;

                if (waterSurfaceTransform != null)
                {
                    Vector3 lp = waterSurfaceTransform.localPosition;
                    lp.y = Mathf.Lerp(waterEmptyLocalY, waterFullLocalY, _fillRatio);
                    waterSurfaceTransform.localPosition = lp;
                }

                if (secondaryMistOrSteamParticles != null)
                {
                    bool wantSteam = _fillRatio > 0.22f && isRunning;
                    if (wantSteam && !secondaryMistOrSteamParticles.isPlaying) secondaryMistOrSteamParticles.Play();
                    else if (!wantSteam && secondaryMistOrSteamParticles.isPlaying) secondaryMistOrSteamParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }
    }
}
