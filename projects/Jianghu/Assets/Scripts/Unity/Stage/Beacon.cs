using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>중요한 것 위에 서는 빛기둥. 위로 갈수록, 가장자리로 갈수록 스러지고, 빛 알갱이가 천천히 오른다.</summary>
    public sealed class Beacon : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private Material body;
        private readonly System.Collections.Generic.List<Transform> tongues = new System.Collections.Generic.List<Transform>();
        private Color hue;

        public static Beacon Raise(Transform parent, Vector3 at, Color hue, float tall = 4.6f, float wide = 0.62f)
        {
            var go = new GameObject("Beacon", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.position = at + new Vector3(0f, 0.03f, 0.18f);
            var made = go.AddComponent<Beacon>();
            made.hue = hue;

            const int rows = 5;
            var points = new Vector3[rows * 3];
            var shades = new Color[rows * 3];
            var faces = new int[(rows - 1) * 2 * 6];
            for (int row = 0, f = 0; row < rows; row++)
            for (int col = 0; col < 3; col++)
            {
                float up = row / (rows - 1f), across = col - 1f;
                int i = row * 3 + col;
                points[i] = new Vector3(across * wide * (1f - 0.25f * up), up * tall, 0f);
                shades[i] = new Color(1f, 1f, 1f, across == 0f ? (1f - up) * (1f - up) : 0f);
                if (row == rows - 1 || col == 2) continue;
                foreach (int corner in new[] { i, i + 3, i + 4, i, i + 4, i + 1 }) faces[f++] = corner;
            }
            go.GetComponent<MeshFilter>().sharedMesh = new Mesh { name = "Beacon", vertices = points, colors = shades, uv = new Vector2[points.Length], triangles = faces };
            var view = go.GetComponent<MeshRenderer>();
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows = false;
            view.material = made.body = new Material(Resources.Load<Material>("Stage/Mote"));
            made.body.SetFloat("_Cull", 0f);

            var lamp = new GameObject("Glow").AddComponent<Light>();
            lamp.transform.SetParent(go.transform, false);
            lamp.transform.localPosition = new Vector3(0f, 0.9f, -0.5f);
            lamp.type = LightType.Point;
            lamp.color = hue;
            lamp.range = 3.4f;
            lamp.intensity = 2.2f;

            made.Motes(tall, wide);
            return made;
        }

        /// <summary>돌등에 붙은 불 한 송이. 겉은 제 빛깔, 속은 희다.</summary>
        public Beacon Flame()
        {
            for (int i = 0; i < 3; i++)
            {
                float size = 1f - i * 0.28f;
                var go = new GameObject("Flame", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, -0.06f, -0.03f * i - 0.05f);
                go.GetComponent<MeshFilter>().sharedMesh = new Mesh
                {
                    name = "Flame",
                    vertices = new[] { new Vector3(0f, 0f), new Vector3(-0.17f * size, 0.16f * size), new Vector3(-0.10f * size, 0.38f * size), new Vector3(0.03f * size, 0.74f * size), new Vector3(0.13f * size, 0.34f * size), new Vector3(0.17f * size, 0.15f * size) },
                    uv = new Vector2[6],
                    triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5 },
                    colors = System.Array.ConvertAll(new int[6], _ => { Color c = Color.Lerp(hue, Color.white, i * 0.42f); c.a = 1f; return c; }),
                };
                var view = go.GetComponent<MeshRenderer>();
                view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                view.sharedMaterial = flame = flame != null ? flame : new Material(body);
                tongues.Add(go.transform);
            }
            flame.SetVector(BaseColor, new Color(1.6f, 1.6f, 1.6f, 0.95f));
            return this;
        }

        private Material flame;

        private void Motes(float tall, float wide)
        {
            var go = new GameObject("Motes");
            go.transform.SetParent(transform, false);
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.startLifetime = 2.6f * Mathf.Sqrt(tall / 4.6f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.startColor = new Color(hue.r, hue.g, hue.b, 0.9f);
            main.prewarm = true;
            main.loop = true;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 6f;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(wide * 1.45f, 0.1f, 0.3f);
            ParticleSystem.VelocityOverLifetimeModule drift = particles.velocityOverLifetime;
            drift.enabled = true;
            drift.x = drift.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            drift.y = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("Stage/Mote");
            particles.Play();
        }

        private void Update()
        {
            Color now = hue;
            now.a = 0.42f + 0.12f * Mathf.Sin(Time.time * 1.9f + transform.position.x);
            body.SetVector(BaseColor, now);
            for (int i = 0; i < tongues.Count; i++)
            {
                float beat = Mathf.Floor(Time.time * 9f) * 1.7f + i * 2.3f + transform.position.x;       // 도트답게 뚝뚝 끊겨 흔들린다
                tongues[i].localScale = new Vector3((Mathf.Sin(beat * 2.1f) > 0f ? 1f : -1f) * (0.92f + 0.12f * Mathf.Sin(beat)), 1f + 0.18f * Mathf.Sin(beat * 1.3f), 1f);
            }
        }

        private void OnDestroy()
        {
            Destroy(body);
            if (flame != null) Destroy(flame);
            foreach (Transform tongue in tongues) if (tongue != null) Destroy(tongue.GetComponent<MeshFilter>().sharedMesh);
            Destroy(GetComponent<MeshFilter>().sharedMesh);
        }
    }
}
