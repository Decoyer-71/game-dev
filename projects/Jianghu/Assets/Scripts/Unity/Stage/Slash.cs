using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 빛의 참격 — 가늘고 긴 선(<see cref="Line"/>)과 크게 휘는 호(<see cref="Arc"/>). 흰 심지를 기운의 빛깔이 감싼다.
    /// 그림 없이 그때그때 만든다. 시간이 멎어도 조금씩 흘러, 멈춘 순간에도 살아 있다.
    /// </summary>
    public sealed class Slash : MonoBehaviour
    {
        private const int Steps = 28;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int[] Triangles = Strip();

        private Mesh mesh;
        private MeshRenderer body;
        private MaterialPropertyBlock block;
        private Color tint;
        private Vector2 radius;
        private float start, sweep, length, width, seconds, clock, delay, turn;
        private bool curved;
        private readonly Vector3[] points = new Vector3[Steps * 4];

        /// <param name="angle">선이 기운 정도(도).</param>
        public static void Line(Vector3 center, float angle, float length, float width, Color tint, float seconds, float delay = 0f)
        {
            Slash made = Make(center, angle, width, tint, seconds, delay);
            made.length = length;
        }

        /// <param name="radius">호의 가로 · 세로 반지름. 납작할수록 누워서 도는 것처럼 보인다.</param>
        /// <param name="start">시작하는 각도, <paramref name="sweep"/> 은 도는 각도(도).</param>
        public static void Arc(Vector3 center, Vector2 radius, float start, float sweep, float tilt, float width, Color tint, float seconds, float delay = 0f)
        {
            Slash made = Make(center, tilt, width, tint, seconds, delay);
            made.curved = true;
            made.radius = radius;
            made.start = start * Mathf.Deg2Rad;
            made.sweep = sweep * Mathf.Deg2Rad;
        }

        /// <summary>한 점을 지나는 여러 갈래.</summary>
        public static void Spray(Vector3 at, int count, float length, float width, Color tint, float seconds, float lag = 0.02f)
        {
            float turn = Random.Range(0f, 180f);
            for (int i = 0; i < count; i++)
                Line(at + (Vector3)(Random.insideUnitCircle * length * 0.12f), turn + 180f / count * i + Random.Range(-14f, 14f), length * Random.Range(0.6f, 1.15f),
                    width * Random.Range(0.6f, 1.2f), i % 3 == 2 ? Color.Lerp(tint, Color.white, 0.6f) : tint, seconds * Random.Range(0.8f, 1.2f), i * lag);
        }

        private static Slash Make(Vector3 center, float tilt, float width, Color tint, float seconds, float delay)
        {
            var go = new GameObject("Slash", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, 0f, tilt));
            var slash = go.AddComponent<Slash>();
            slash.mesh = new Mesh { name = "Slash", subMeshCount = 2 };
            slash.mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = slash.mesh;
            slash.body = go.GetComponent<MeshRenderer>();
            slash.body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            slash.body.receiveShadows = false;
            var material = Resources.Load<Material>("Stage/Mote");
            slash.body.sharedMaterials = new[] { material, material };
            slash.body.sortingOrder = 5;
            slash.block = new MaterialPropertyBlock();
            slash.turn = tilt;
            slash.width = width;
            slash.tint = tint;
            slash.seconds = seconds;
            slash.delay = delay;
            slash.body.enabled = false;
            return slash;
        }

        private static int[] Strip()
        {
            var made = new int[(Steps - 1) * 12];               // 도는 방향에 따라 뒤집히므로 앞뒤로 다 붙인다
            for (int i = 0; i < Steps - 1; i++)
            {
                int at = i * 12, v = i * 2;
                int[] six = { v, v + 1, v + 3, v, v + 3, v + 2 };
                for (int k = 0; k < 6; k++) { made[at + k] = six[k]; made[at + 6 + k] = six[5 - k]; }
            }
            return made;
        }

        private void LateUpdate()
        {
            clock += Mathf.Max(Time.deltaTime, Time.unscaledDeltaTime * 0.35f);
            float p = (clock - delay) / seconds;
            if (p < 0f) return;
            if (p >= 1f) { Destroy(gameObject); return; }

            transform.rotation = WorldStage.Around * Quaternion.Euler(0f, 0f, turn);
            // 앞머리는 단숨에 끝까지 달리고, 꼬리는 늦게 따라와 사라진다.
            float head = 1f - Mathf.Pow(1f - Mathf.Clamp01(p / 0.28f), 3f), tail = Mathf.Pow(Mathf.Clamp01((p - 0.35f) / 0.65f), 2f), thin = 1f - 0.65f * p * p;
            for (int i = 0; i < Steps; i++)
            {
                float u = Mathf.Lerp(tail, head, i / (Steps - 1f)), along = i / (Steps - 1f);
                Vector2 spot, side;
                if (curved)
                {
                    float a = start + sweep * u;
                    spot = new Vector2(Mathf.Cos(a) * radius.x, Mathf.Sin(a) * radius.y);
                    side = spot.normalized;
                }
                else { spot = new Vector2((u - 0.5f) * length, 0f); side = Vector2.up; }
                // 호는 앞머리가 두툼하고, 선은 가운데가 두툼하다.
                float fat = curved ? Mathf.Sin(Mathf.PI * Mathf.Pow(along, 1.9f)) : Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * along)), 1.4f);      // 끝에서 아주 작은 음수가 나온다
                float outer = width * fat * thin, inner = outer * 0.46f;
                points[i * 2] = spot + side * outer;
                points[i * 2 + 1] = spot - side * (curved ? outer * 0.55f : outer);
                points[Steps * 2 + i * 2] = (Vector3)(spot + side * inner) + Vector3.back * 0.02f;
                points[Steps * 2 + i * 2 + 1] = (Vector3)(spot - side * inner) + Vector3.back * 0.02f;
            }
            mesh.vertices = points;
            if (mesh.GetIndexCount(0) == 0)
            {
                var white = new Color[points.Length];
                for (int i = 0; i < white.Length; i++) white[i] = Color.white;
                mesh.colors = white;
                mesh.uv = new Vector2[points.Length];
                mesh.SetTriangles(Triangles, 0, false);
                mesh.SetTriangles(Triangles, 1, false, Steps * 2);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 40f);
            }
            Tint(0, tint * 2f, Mathf.Clamp01((1f - p) * 2.2f) * 0.85f);
            Tint(1, Color.Lerp(tint, Color.white, 0.88f) * 2.6f, Mathf.Clamp01((1f - p) * 3f));
            body.enabled = true;
        }

        private void Tint(int part, Color color, float alpha)
        {
            color.a = alpha;
            block.SetVector(BaseColor, color);      // SetColor 는 1 을 넘는 색을 거듭제곱한다
            body.SetPropertyBlock(block, part);
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}
