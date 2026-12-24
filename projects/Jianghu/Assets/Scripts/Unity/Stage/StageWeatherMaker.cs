using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>무대에 떠다니는 것 — 비·눈·꽃잎·불티·반딧불.</summary>
    internal static class StageWeatherMaker
    {
        public static GameObject Make(StageWeather kind, Transform parent)
        {
            if (kind == StageWeather.Clear) return null;

            var go = new GameObject("Weather " + kind);
            go.transform.SetParent(parent, false);
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            ParticleSystem.EmissionModule emission = particles.emission;
            ParticleSystem.ShapeModule shape = particles.shape;
            ParticleSystem.VelocityOverLifetimeModule drift = particles.velocityOverLifetime;
            ParticleSystem.NoiseModule noise = particles.noise;
            var view = go.GetComponent<ParticleSystemRenderer>();
            view.sharedMaterial = Resources.Load<Material>("Stage/Mote");

            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1500;
            main.startSpeed = 0f;
            main.prewarm = true;
            main.loop = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;

            switch (kind)
            {
                case StageWeather.Rain:
                    go.transform.position = new Vector3(0f, 8f, 2f);
                    shape.scale = new Vector3(20f, 0.5f, 12f);
                    main.startLifetime = 0.8f; main.startSize = 0.022f; main.startColor = new Color(0.75f, 0.84f, 1f, 0.42f);
                    emission.rateOverTime = 900f;
                    Drift(drift, new Vector3(-1.2f, -12f, 0f), 0.2f);
                    view.renderMode = ParticleSystemRenderMode.Stretch; view.velocityScale = 0.055f; view.lengthScale = 1f;
                    break;

                case StageWeather.Petals:
                    go.transform.position = new Vector3(3f, 5.5f, 2f);
                    shape.scale = new Vector3(20f, 1f, 9f);
                    main.startLifetime = 9f; main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.74f, 0.80f, 0.95f), new Color(1f, 0.90f, 0.86f, 0.95f));
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6f);
                    emission.rateOverTime = 7f;
                    Drift(drift, new Vector3(-0.7f, -0.62f, 0f), 0.25f);
                    noise.enabled = true; noise.strength = 0.4f; noise.frequency = 0.35f;
                    break;

                case StageWeather.Snow:
                    go.transform.position = new Vector3(3f, 6f, 2f);
                    shape.scale = new Vector3(24f, 1f, 11f);
                    main.startLifetime = 8f; main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.07f); main.startColor = new Color(0.94f, 0.97f, 1f, 0.9f);
                    emission.rateOverTime = 70f;
                    Drift(drift, new Vector3(-1.1f, -0.95f, 0f), 0.3f);
                    noise.enabled = true; noise.strength = 0.35f; noise.frequency = 0.4f;
                    break;

                case StageWeather.Embers:
                    go.transform.position = new Vector3(0f, 0.6f, 3f);
                    shape.scale = new Vector3(14f, 0.4f, 5f);
                    main.startLifetime = 4f; main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.06f); main.startColor = new Color(3.4f, 0.75f, 0.18f, 1f);
                    emission.rateOverTime = 16f;
                    Drift(drift, new Vector3(0.2f, 1.1f, 0f), 0.35f);
                    noise.enabled = true; noise.strength = 0.5f; noise.frequency = 0.5f;
                    break;

                default:
                    go.transform.position = new Vector3(0f, 1.4f, 3f);
                    shape.scale = new Vector3(16f, 2.4f, 6f);
                    main.startLifetime = 6f; main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.055f); main.startColor = new Color(1.6f, 2.2f, 0.7f, 1f);
                    emission.rateOverTime = 6f;
                    Drift(drift, Vector3.zero, 0.15f);
                    noise.enabled = true; noise.strength = 0.45f; noise.frequency = 0.3f;
                    ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
                    fade.enabled = true;
                    var blink = new Gradient();
                    blink.SetKeys(new[] { new GradientColorKey(Color.white, 0f) },
                        new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0.2f, 0.6f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
                    fade.color = blink;
                    break;
            }
            particles.Play();
            return go;
        }

        /// <summary>세 축은 같은 방식(두 값 사이)이어야 한다 — 섞으면 Unity 가 거부한다.</summary>
        private static void Drift(ParticleSystem.VelocityOverLifetimeModule drift, Vector3 at, float spread)
        {
            drift.x = new ParticleSystem.MinMaxCurve(at.x - spread, at.x + spread);
            drift.y = new ParticleSystem.MinMaxCurve(at.y - spread, at.y + spread);
            drift.z = new ParticleSystem.MinMaxCurve(at.z - spread, at.z + spread);
        }
    }
}
