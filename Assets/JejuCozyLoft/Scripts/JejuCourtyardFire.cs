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
        public Renderer flames;
        public Renderer embers;
        public Renderer splitLogs;
        public Material spunSteel;
        private Material logMaterial;
        private float nextPulse;
        public Light glow;
        public ParticleSystem smoke;
        public JejuTimeWeatherController weather;

        [UdonSynced] private bool lit;
        [UdonSynced] private long changedAt;
        [UdonSynced] private float startFlame;
        [UdonSynced] private float startEmber;
        [UdonSynced] private float startSmoke;
        private float flameLevel, emberLevel, smokeLevel;
        private Material flameMaterial, emberMaterial;
        private Color emberColor, emberEmission;
        private float glowPower, crackleVolume, nextRainCheck;
        private bool settled, ready;

        // Korean when the player's VRChat display language is Korean, English otherwise.
        private bool ko;
        private bool IsKorean(string language) { return language != null && language.StartsWith("ko"); }

        public override void OnLanguageChanged(string language)
        {
            ko = IsKorean(language);
            if (ready) DrawLabel(!lit && weather.IsHeavyCourtyardRain());
        }

        private void DrawLabel(bool downpour)
        {
            if (lit) InteractionText = ko ? "장작불 끄기" : "Put out the fire";
            else InteractionText = downpour ? (ko ? "폭우로 점화 불가" : "Too wet to light") : (ko ? "장작불 켜기" : "Light the fire");
        }

        private void Start()
        {
            ko = IsKorean(VRCPlayerApi.GetCurrentLanguage());
            flameMaterial = flames.material;
            emberMaterial = embers.material;
            if(splitLogs!=null)logMaterial=splitLogs.material;
            emberColor = emberMaterial.color;
            emberEmission = emberMaterial.GetColor("_EmissionColor");
            glowPower = glow.intensity;
            crackleVolume = crackle.volume;
            ready = true;
            Refresh();
        }

        public override void Interact()
        {
            if (Networking.IsOwner(gameObject)) ToggleOwned();
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(ToggleOwned));
        }

        public void ToggleOwned()
        {
            if (!ready || !Networking.IsOwner(gameObject)) return;
            if (!lit && weather.IsHeavyCourtyardRain()) return;
            ChangeTarget(!lit);
        }

        private void ChangeTarget(bool ignite)
        {
            long now = Networking.GetNetworkDateTime().Ticks;
            Sample(Age(now));
            startFlame = flameLevel;
            startEmber = emberLevel;
            startSmoke = smokeLevel;
            changedAt = now;
            lit = ignite;
            Refresh();
            RequestSerialization();
        }

        private float Age(long now)
        {
            return changedAt == 0 ? 60f : Mathf.Clamp((float)((now - changedAt) / 10000000.0), 0f, 60f);
        }

        private void Sample(float age)
        {
            flameLevel = Mathf.SmoothStep(startFlame, lit ? 1f : 0f, age / (lit ? 7f : 5f));
            emberLevel = Mathf.SmoothStep(startEmber, lit ? 1f : 0f, age / (lit ? 4f : 14f));
            float smokeTail = Mathf.SmoothStep(1f, 0f, age / 13f);
            float residualHeat = Mathf.Max(startFlame, startEmber);
            smokeLevel = lit ? Mathf.SmoothStep(startSmoke, 0f, age / 4f)
                : smokeTail * Mathf.SmoothStep(startSmoke, residualHeat, age / 3f);
        }

        public override void OnDeserialization() { if (ready) Refresh(); }

        private void Refresh()
        {
            float age = Age(Networking.GetNetworkDateTime().Ticks);
            Sample(age);
            bool visible = emberLevel > .0005f || flameLevel > .0005f;
            if (burning.activeSelf != visible) burning.SetActive(visible);
            flameMaterial.SetFloat("_Burn", flameLevel);
            emberMaterial.color = Color.Lerp(new Color(.065f,.048f,.035f), emberColor, emberLevel);
            emberMaterial.SetColor("_EmissionColor", emberEmission * emberLevel);
            if(logMaterial!=null)logMaterial.SetFloat("_Heat",emberLevel);
            if(spunSteel!=null)spunSteel.SetFloat("_Heat",emberLevel);
            glow.intensity = glowPower * (.88f * flameLevel + .12f * emberLevel);
            crackle.volume = crackleVolume * (.86f * flameLevel + .14f * emberLevel);
            if (visible && !crackle.isPlaying) crackle.Play();
            if (!visible && crackle.isPlaying) crackle.Stop();
            var emission = smoke.emission;
            emission.rateOverTime = 8f * smokeLevel;
            if (smokeLevel > .008f && !smoke.isPlaying) smoke.Play();
            if (smokeLevel <= .008f && smoke.isEmitting) smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            settled = age >= (lit ? 7f : 14f);
            DrawLabel(!lit && weather.IsHeavyCourtyardRain());
        }

        private void Update()
        {
            if (!ready) return;
            if (Time.time >= nextRainCheck)
            {
                nextRainCheck = Time.time + 1f;
                bool downpour = weather.IsHeavyCourtyardRain();
                if (lit && downpour && Networking.IsOwner(gameObject)) ChangeTarget(false);
                if (!lit) DrawLabel(downpour);
            }
            if (!settled) Refresh();
            else if (lit && Time.time>=nextPulse)
            {
                // Most of the movement belongs to the flame itself. Keep the
                // reflected light on faces soft and slow, even at full burn.
                float t = Time.time;
                nextPulse=t+.084f;
                glow.intensity=glowPower*(.976f+.028f*Mathf.Sin(t*2.84f)+.016f*Mathf.Sin(t*4.9f+.41f));
            }
        }
    }
}
