using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitHearthEffects()
        {
            var fire = T("CourtyardFireBowl").GetComponent<JejuCourtyardFire>();
            if (fire.smoke) return false;
            fire.flames = fire.burning.transform.Find("Moving flames").GetComponent<Renderer>();
            fire.embers = fire.burning.GetComponent<Renderer>();
            fire.glow = fire.burning.GetComponentInChildren<Light>(true);
            fire.weather = original.Select(t=>t.GetComponent<JejuTimeWeatherController>()).First(w=>w);
            var emitter = New("Smoke above the logs", fire.transform.position+Vector3.up*.45f, fire.transform);
            var smoke = emitter.gameObject.AddComponent<ParticleSystem>();
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = smoke.main;
            main.playOnAwake=false;main.maxParticles=32;
            main.startLifetime=new ParticleSystem.MinMaxCurve(1.6f,2.8f);
            main.startSize=new ParticleSystem.MinMaxCurve(.10f,.16f);
            main.startSpeed=0;main.startColor=new Color(.56f,.56f,.55f,.30f);
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            var shape=smoke.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.085f;
            var velocity=smoke.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
            velocity.x=.055f;velocity.y=.29f;velocity.z=-.027f;
            var noise=smoke.noise;noise.enabled=true;noise.strength=.065f;noise.frequency=.75f;noise.scrollSpeed=.14f;
            var size=smoke.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.Linear(0,.55f,1,2.3f));
            var fade=new Gradient();fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.17f),new GradientAlphaKey(.5f,.54f),new GradientAlphaKey(0,1)});
            var color=smoke.colorOverLifetime;color.enabled=true;color.color=fade;
            var emission=smoke.emission;emission.rateOverTime=0;
            var renderer=smoke.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=M("SpringSmoke");
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            fire.smoke=smoke;Sync(fire);
            return true;
        }
    }
}
