using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 맞는 순간 무대에 번지는 것 — 온 무대를 물들이는 빛, 세로로 서는 흰 바늘, 천천히 벌어지는 끊긴 고리, 옆으로 튀어 느려지는 불티, 남아 떠도는 빛 알갱이.
    /// 그림 불꽃(<see cref="DotSpell"/>)과 칼자국(<see cref="Slash"/>)은 그 위에 얹힌다.
    /// </summary>
    public sealed class Impact : MonoBehaviour
    {
        private static readonly int Tint = Shader.PropertyToID("_Tint"), Age = Shader.PropertyToID("_Age"), Seed = Shader.PropertyToID("_Seed"), Rise = Shader.PropertyToID("_Rise");

        private Light glow;
        private float power, seconds, clock, delay;
        private Material cloud;
        private Transform follows;

        // ─────────────── 묶음 ───────────────

        /// <summary>칼이 닿았다. 셀수록 넓게 물들고 고리가 커진다.</summary>
        /// <param name="heft">0 은 가벼운 칼질, 1 은 큰 초식, 2 는 절초의 마지막 한 칼.</param>
        /// <param name="glow">둘레를 밝히는 빛의 세기. 땅에서 칠 때는 싸움터보다 카메라가 멀고 땅이 밝아서 낮춘다.</param>
        public static void Strike(Vector3 at, Color tint, float heft, float glow = 1f)
        {
            Vector3 front = at + WorldStage.Around * Vector3.back * 0.9f;
            Flood(front, tint, (14f + 30f * heft) * glow, 6f + 4f * heft, 0.16f + 0.10f * heft);
            Embers(front, tint, Mathf.RoundToInt(10 + 22 * heft), 6f + 4f * heft);
            if (heft < 0.5f) return;
            Slash.Line(at, 90f, 3.6f + 2.6f * heft, 0.035f + 0.02f * heft, Color.Lerp(tint, Color.white, 0.7f), 0.2f);
            Slash.Halo(at, 0.9f + 0.75f * heft, 0.03f + 0.012f * heft, tint, 0.75f + 0.3f * heft);
            Motes(at, tint, Mathf.RoundToInt(10 + 16 * heft), 0.7f + 0.5f * heft);
        }

        /// <summary>자세가 깨졌다. 푸른 조각과 찬 빛.</summary>
        public static void Shatter(Vector3 at)
        {
            var cold = new Color(0.32f, 0.72f, 1.3f);
            Vector3 front = at + WorldStage.Around * Vector3.back * 0.9f;
            DotSpell.Cast("shatter", at, 4.4f, true, new Color(1.5f, 1.5f, 1.5f), 0.95f);
            Flood(front, cold, 46f, 10f, 0.34f);
            Slash.Line(at, 90f, 6f, 0.05f, Color.Lerp(cold, Color.white, 0.7f), 0.24f);
            Slash.Halo(at, 1.9f, 0.045f, cold, 1.05f);
            Embers(front, cold, 34, 9f);
            Motes(at, cold, 30, 1.2f);
        }

        /// <summary>몸을 감싸고 도는 기운. 발밑이 함께 밝아진다.</summary>
        public static void Embrace(Vector3 feet, Color tint, float seconds)
        {
            for (int i = 0; i < 4; i++)
                Slash.Whirl(feet + new Vector3(0f, 0.25f + i * 0.5f, 0f), new Vector2(1.05f + 0.12f * i, 0.26f), 40f + i * 95f, i % 2 == 0 ? 420f : -420f, i % 2 == 0 ? 5f : -5f, 0.055f, tint, seconds * 0.8f, i * seconds * 0.09f);
            // 발밑에서 빛기둥이 솟고, 허리를 빛 고리 둘이 돈다
            Color light = Color.Lerp(Otherworld.Pure(tint), Color.white, 0.12f) * 1.35f;
            DotSpell.Shine("pillar", feet + Vector3.up * 1.25f, 3.4f, true, light, seconds * 0.9f, false, -0.3f);
            DotSpell.Shine("ring", feet + Vector3.up * 0.95f, 3.2f, true, light, seconds, false, 0.5f);
            DotSpell.Shine("ring", feet + Vector3.up * 0.55f, 2.5f, false, light * 0.8f, seconds * 0.8f, false, 0.6f);
            Flood(feet + new Vector3(0f, 0.8f, -0.9f), tint, 34f, 8f, seconds);
            Slash.Ring(feet + Vector3.up * 0.06f, 1.9f, 0.05f, tint, seconds * 0.7f);
            Motes(feet + Vector3.up * 0.8f, tint, 26, 0.9f);
        }

        // ─────────────── 낱개 ───────────────

        /// <summary>둘레의 사람 · 땅 · 배경을 한순간 물들이고 꺼지는 빛.</summary>
        public static GameObject Flood(Vector3 at, Color tint, float power, float range, float seconds, float delay = 0f)
        {
            var go = new GameObject("Flood");
            go.transform.position = at;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            float most = Mathf.Max(0.01f, tint.maxColorComponent);
            light.color = Color.Lerp(new Color(tint.r / most, tint.g / most, tint.b / most), Color.white, 0.12f);
            light.range = range;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            var made = go.AddComponent<Impact>();
            made.glow = light;
            made.power = power;
            made.seconds = seconds;
            made.delay = delay;
            return go;
        }

        /// <summary>따라다니는 은은한 빛. 부른 쪽이 치운다.</summary>
        public static GameObject Aura(Transform who, Color tint, float power, float range)
        {
            GameObject made = Flood(who.position + new Vector3(0f, 1f, -0.8f), tint, power, range, float.MaxValue);
            made.GetComponent<Impact>().follows = who;
            return made;
        }

        /// <summary>기운의 구름이 터진다.</summary>
        /// <param name="size">다 벌어졌을 때의 너비(m).</param>
        /// <param name="rise">0 은 사방으로, 1 은 위로 솟는다.</param>
        public static void Cloud(Vector3 at, Color tint, float size, float seconds, float rise = 0f, float delay = 0f)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Cloud";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetPositionAndRotation(at, WorldStage.Around);
            quad.transform.localScale = new Vector3(size, size * (1f + 0.4f * rise), 1f);
            var body = quad.GetComponent<MeshRenderer>();
            body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            body.receiveShadows = false;
            body.sortingOrder = 4;
            body.material = new Material(Resources.Load<Material>("Stage/Energy"));
            body.enabled = delay <= 0f;
            var made = quad.AddComponent<Impact>();
            made.cloud = body.material;
            made.cloud.SetVector(Tint, tint);
            made.cloud.SetFloat(Seed, Random.Range(0f, 60f));
            made.cloud.SetFloat(Rise, rise);
            made.cloud.SetFloat("_Cells", Mathf.Round(size * 18f));      // 인물의 도트와 비슷한 굵기
            made.seconds = seconds;
            made.delay = delay;
        }

        /// <summary>옆으로 길게 튀어 나가다 느려지는 불티.</summary>
        public static void Embers(Vector3 at, Color tint, int count, float speed)
        {
            ParticleSystem particles = Sparks("Embers", at, tint, 0.045f, 0.11f, 0.35f, 0.95f);
            ParticleSystem.MainModule main = particles.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
            main.gravityModifier = 0.28f;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;
            shape.scale = new Vector3(1f, 0.42f, 0.3f);
            var view = particles.GetComponent<ParticleSystemRenderer>();
            view.renderMode = ParticleSystemRenderMode.Stretch;
            view.velocityScale = 0.075f;
            view.lengthScale = 1.8f;
            ParticleSystem.LimitVelocityOverLifetimeModule drag = particles.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.dampen = 0.16f;
            drag.limit = 0.7f;
            Go(particles, count, 1.4f);
        }

        /// <summary>구름이 삭은 자리에 남아 천천히 떠오르는 빛 알갱이.</summary>
        public static void Motes(Vector3 at, Color tint, int count, float spread)
        {
            ParticleSystem particles = Sparks("Motes", at, tint, 0.05f, 0.12f, 0.8f, 1.9f);
            ParticleSystem.MainModule main = particles.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.9f);
            main.gravityModifier = -0.05f;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = spread;
            ParticleSystem.NoiseModule noise = particles.noise;
            noise.enabled = true;
            noise.strength = 0.5f;
            noise.frequency = 0.6f;
            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            var blink = new Gradient();
            blink.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.18f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0.95f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = blink;
            Go(particles, count, 2.2f);
        }

        private static ParticleSystem Sparks(string name, Vector3 at, Color tint, float small, float big, float brief, float late)
        {
            var go = new GameObject(name);
            go.transform.SetPositionAndRotation(at, WorldStage.Around);
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            Color deep = Otherworld.Pure(tint), hot = Color.Lerp(deep, Color.white, 0.25f);
            main.startColor = new ParticleSystem.MinMaxGradient(deep, hot);
            main.startSize = new ParticleSystem.MinMaxCurve(small, big);
            main.startLifetime = new ParticleSystem.MinMaxCurve(brief, late);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            main.loop = false;
            main.useUnscaledTime = true;            // 맞는 순간 시간이 멎어도 불티는 난다
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            var view = go.GetComponent<ParticleSystemRenderer>();
            view.sharedMaterial = Otherworld.Spark();
            view.sortingOrder = 6;
            return particles;
        }

        private static void Go(ParticleSystem particles, int count, float seconds)
        {
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            particles.Play();
            Destroy(particles.gameObject, seconds);
        }

        // ─────────────── 매 프레임 ───────────────

        private void LateUpdate()
        {
            clock += Mathf.Max(Time.deltaTime, Tick.Step * 0.5f);
            float p = (clock - delay) / seconds;
            if (p < 0f) return;
            if (p >= 1f) { Destroy(gameObject); return; }
            if (glow != null)
            {
                if (follows != null) { glow.transform.position = follows.position + new Vector3(0f, 1f, -0.8f); glow.intensity = power * (0.85f + 0.15f * Mathf.Sin(clock * 9f)); return; }
                // 단숨에 켜져 두 번 깜박이고 꺼진다. 계단처럼 끊어야 도트와 어울린다.
                float left = 1f - p;
                glow.intensity = power * Mathf.Ceil(left * left * 5f) / 5f;
            }
            if (cloud == null) return;
            GetComponent<MeshRenderer>().enabled = true;
            cloud.SetFloat(Age, Mathf.Floor(p * 26f) / 26f);
            transform.rotation = WorldStage.Around;
        }

        private void OnDestroy()
        {
            if (cloud != null) Destroy(cloud);
        }
    }
}
