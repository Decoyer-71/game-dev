using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 빛의 참격 — 가늘고 긴 선(<see cref="Line"/>)과 크게 휘는 호(<see cref="Arc"/>). 흰 심지를 기운의 빛깔이 감싼다.
    /// 자리는 맞는 사람의 몸 위 한 점을 그대로 넘긴다 — 몸 앞으로 당겨 그리는 일(<see cref="near"/>)은 여기서 매 순간 한다.
    /// 그림 없이 그때그때 만든다. 시간이 멎어도 조금씩 흘러, 멈춘 순간에도 살아 있다.
    /// </summary>
    public sealed class Slash : MonoBehaviour
    {
        /// <summary>
        /// 칼이 달리는 모양. Snap 은 단숨에 긋고, Swell 은 느리게 떠나 닿는 순간 가장 빠르고, Drift 는 고른 물살로 흐르고,
        /// Reach 는 끝까지 뻗었다가 조각나 없어지고, Ring 은 바닥을 따라 퍼지는 고리, Halo 는 맞은 사람 둘레에 서서 천천히 벌어지는 고리의 한 토막이다.
        /// </summary>
        private enum Run { Snap, Swell, Drift, Reach, Ring, Halo }

        private const int Steps = 28;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int[] Triangles = Strip();

        private Mesh mesh;
        private MeshRenderer body;
        private MaterialPropertyBlock block;
        private Color tint;
        private Vector2 radius;
        private float start, sweep, length, width, seconds, clock, delay, turn;
        private bool curved, spiral;
        private Run run;
        private float contact, met = 1f, wave, bends, phase;
        private Vector3 center;
        /// <summary>길 위의 이 점이 <see cref="center"/> 에 놓인다. 카메라가 도는 동안에도 그 자리를 벗어나지 않는다.</summary>
        private Vector2 pass;
        /// <summary>몸보다 이만큼 눈 쪽에 그린다(m). 음수면 몸 뒤다.</summary>
        private float near = 0.7f;
        private readonly Vector3[] points = new Vector3[Steps * 4];

        /// <param name="angle">선이 기운 정도(도).</param>
        public static void Line(Vector3 center, float angle, float length, float width, Color tint, float seconds, float delay = 0f)
        {
            Slash made = Make(center, angle, width, tint, seconds, delay);
            made.length = length;
        }

        /// <param name="radius">호의 가로 · 세로 반지름. 납작할수록 누워서 도는 것처럼 보인다.</param>
        /// <param name="start">시작하는 각도, <paramref name="sweep"/> 은 도는 각도(도).</param>
        public static void Arc(Vector3 center, Vector2 radius, float start, float sweep, float tilt, float width, Color tint, float seconds, float delay = 0f, Vector2 pass = default)
        {
            Slash made = Make(center, tilt, width, tint, seconds, delay);
            made.curved = true;
            made.pass = pass;
            made.radius = radius;
            made.start = start * Mathf.Deg2Rad;
            made.sweep = sweep * Mathf.Deg2Rad;
        }

        /// <summary>무거운 호. 느리게 떠나 <paramref name="meet"/> 초에 가장 빠르게 닿고, 닿은 뒤에야 마저 지나가며 흩어진다.</summary>
        /// <param name="met">닿는 자리가 길의 어디쯤인가(0~1).</param>
        public static void Heavy(Vector3 center, Vector2 radius, float start, float sweep, float tilt, float width, Color tint, float meet, float linger = 0.45f, float met = 1f, Vector2 pass = default)
        {
            Slash made = Make(center, tilt, width, tint, meet + linger, 0f);
            made.curved = true;
            made.radius = radius;
            made.start = start * Mathf.Deg2Rad;
            made.sweep = sweep * Mathf.Deg2Rad;
            made.run = Run.Swell;
            made.contact = meet / (meet + linger);
            made.met = met;
            made.pass = pass;
        }

        /// <summary>물길. 여러 가닥이 엇갈려 굽이치며 흐른다.</summary>
        /// <param name="height">굽이의 높이, <paramref name="bends"/> 는 굽이의 수.</param>
        public static void Stream(Vector3 center, float angle, float length, float height, float bends, int strands, float width, Color tint, float seconds, bool behind = false)
        {
            float phase = Random.Range(0f, 6.28f);
            for (int i = 0; i < strands; i++)
            {
                Slash made = Make(center + new Vector3(0f, (i - (strands - 1) * 0.5f) * width * 0.9f, 0f), angle, width * (i % 2 == 0 ? 1f : 0.45f), i % 2 == 0 ? tint : Color.Lerp(tint, Color.white, 0.5f), seconds * (1f + 0.12f * i), i * 0.035f);
                made.length = length;
                if (behind) made.near = -0.3f;
                made.wave = height * (1f - 0.12f * i);
                made.bends = bends;
                made.phase = phase + i * 0.55f;
                made.run = Run.Drift;
            }
        }

        /// <summary>소용돌이. 가운데에서 풀려 나가며 크게 감긴다.</summary>
        public static void Whirl(Vector3 center, Vector2 radius, float start, float sweep, float tilt, float width, Color tint, float seconds, float delay = 0f)
        {
            Slash made = Make(center, tilt, width, tint, seconds, delay);
            made.curved = made.spiral = true;
            made.radius = radius;
            made.start = start * Mathf.Deg2Rad;
            made.sweep = sweep * Mathf.Deg2Rad;
            made.run = Run.Drift;
        }

        /// <summary>길게 뻗었다가 닿기 전에 조각나 없어지는 거짓 칼.</summary>
        public static void Reach(Vector3 from, Vector3 to, float width, Color tint, float seconds, float delay = 0f)
        {
            Vector3 way = to - from;
            Slash made = Make((from + to) * 0.5f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, width, tint, seconds, delay);
            made.length = way.magnitude;
            made.run = Run.Reach;
        }

        /// <summary>땅을 따라 납작하게 퍼지는 충격.</summary>
        public static void Ring(Vector3 center, float radius, float width, Color tint, float seconds, float delay = 0f)
        {
            Slash made = Make(center, 0f, width, tint, seconds, delay);
            made.curved = true;
            made.radius = new Vector2(radius, radius * 0.2f);
            made.sweep = Mathf.PI * 2f;
            made.run = Run.Ring;
        }

        /// <summary>맞은 자리를 두른 끊긴 고리. 화면을 마주 보고 천천히 벌어지며 오래 남는다.</summary>
        public static void Halo(Vector3 center, float radius, float width, Color tint, float seconds)
        {
            float from = Random.Range(0f, 360f);
            for (int i = 0; i < 3; i++)
            {
                Slash made = Make(center, 0f, width * (1f - 0.22f * i), tint, seconds * (1f - 0.1f * i), 0f);
                made.curved = true;
                made.radius = Vector2.one * radius * (1f + 0.05f * i);
                made.start = (from + i * 120f) * Mathf.Deg2Rad;
                made.sweep = Random.Range(62f, 96f) * Mathf.Deg2Rad;
                made.run = Run.Halo;
            }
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
            slash.center = center;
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
            clock += Mathf.Max(Time.deltaTime, Tick.Step * 0.35f);
            float p = (clock - delay) / seconds;
            if (p < 0f) return;
            if (p >= 1f) { Destroy(gameObject); return; }

            Quaternion facing = WorldStage.Around * Quaternion.Euler(0f, 0f, turn);
            transform.SetPositionAndRotation(WorldStage.Before(center, near) - facing * (Vector3)pass, facing);
            float head, tail, thin;
            Course(p, out head, out tail, out thin);
            for (int i = 0; i < Steps; i++)
            {
                float along = i / (Steps - 1f), u = Mathf.Lerp(tail, head, along);
                Vector2 spot, side;
                if (curved)
                {
                    float a = start + sweep * u, wide = run == Run.Ring ? 1f - Mathf.Pow(1f - p, 3f) : run == Run.Halo ? 0.45f + 0.55f * (1f - Mathf.Pow(1f - p, 4f)) : spiral ? Mathf.Lerp(0.2f, 1f, u) : 1f;
                    spot = new Vector2(Mathf.Cos(a) * radius.x, Mathf.Sin(a) * radius.y) * wide;
                    side = run == Run.Ring ? Vector2.up : spot.normalized;
                }
                else if (wave > 0f)
                {
                    // 굽이는 앞으로 흘러가고, 양 끝에서 잦아든다.
                    float turns = bends * Mathf.PI * 2f, a = u * turns + phase - p * 4.5f, hem = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 0.86f + 0.07f));
                    spot = new Vector2((u - 0.5f) * length, Mathf.Sin(a) * wave * hem);
                    side = new Vector2(-Mathf.Cos(a) * wave * hem * turns, length).normalized;
                }
                else { spot = new Vector2((u - 0.5f) * length, 0f); side = Vector2.up; }
                float outer = width * Girth(along, i, p) * thin, inner = outer * (run == Run.Swell ? 0.2f : 0.28f);       // 심지는 가늘게. 굵으면 누구의 칼이든 하얗게만 보인다
                points[i * 2] = spot + side * outer;
                points[i * 2 + 1] = spot - side * (curved && run != Run.Ring ? outer * 0.55f : outer);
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
            // 거짓 칼은 끝에 닿자마자 깜박이다 꺼진다.
            float lit = run == Run.Reach ? Mathf.Clamp01((0.86f - p) * 7f) * (p > 0.6f && (int)(clock * 40f) % 2 == 0 ? 0.35f : 1f) : 1f;
            Tint(0, tint * 1.3f, Mathf.Clamp01((1f - p) * 2.2f) * (run == Run.Drift ? 0.7f : 0.85f) * lit);
            Tint(1, Color.Lerp(tint, Color.white, run == Run.Drift ? 0.5f : 0.68f) * 2f, Mathf.Clamp01((1f - p) * 3f) * lit);
            body.enabled = true;
        }

        /// <summary>앞머리와 꼬리가 길의 어디쯤 있는가, 몸이 얼마나 굵은가.</summary>
        private void Course(float p, out float head, out float tail, out float thin)
        {
            switch (run)
            {
                case Run.Swell:
                    // 무거운 것은 떠나기가 느리다. 닿을 때 가장 굵고 가장 빠르다.
                    float near = Mathf.Clamp01(p / contact), left = Mathf.Clamp01((p - contact) / (1f - contact));
                    head = left > 0f ? Mathf.Lerp(met, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(left * 2.5f), 2f)) : met * Mathf.Pow(near, 3.4f);
                    tail = left * left;
                    thin = Mathf.Lerp(0.45f, 1f, near) * (1f - 0.55f * left);
                    return;
                case Run.Drift:
                    head = Mathf.SmoothStep(0f, 1f, p / 0.55f);
                    tail = Mathf.SmoothStep(0f, 1f, (p - 0.38f) / 0.62f);
                    thin = 1f - 0.4f * p;
                    return;
                case Run.Reach:
                    head = 1f - Mathf.Pow(1f - Mathf.Clamp01(p / 0.5f), 2f);
                    tail = 0f;
                    thin = p < 0.6f ? 1f : 1f - (p - 0.6f) * 1.8f;
                    return;
                case Run.Ring:
                case Run.Halo:
                    head = 1f; tail = 0f; thin = 1f - p;
                    return;
                default:
                    // 앞머리는 단숨에 끝까지 달리고, 꼬리는 늦게 따라와 사라진다.
                    head = 1f - Mathf.Pow(1f - Mathf.Clamp01(p / 0.28f), 3f);
                    tail = Mathf.Pow(Mathf.Clamp01((p - 0.35f) / 0.65f), 2f);
                    thin = 1f - 0.65f * p * p;
                    return;
            }
        }

        /// <summary>길을 따라간 굵기. 호는 앞머리가 두툼하고, 선은 가운데가, 물길은 고르게 두툼하다.</summary>
        private float Girth(float along, int step, float p)
        {
            float bell = Mathf.Max(0f, Mathf.Sin(Mathf.PI * along));      // 끝에서 아주 작은 음수가 나온다
            switch (run)
            {
                case Run.Ring: return 1f;
                case Run.Halo: return Mathf.Pow(bell, 0.5f);
                case Run.Drift: return Mathf.Pow(bell, 0.6f);
                case Run.Reach: return p > 0.55f && step % 5 > 2 ? 0f : Mathf.Pow(along, 0.7f) * Mathf.Clamp01((1f - along) * 7f);      // 칼끝이 두툼한 바늘. 꺼질 때는 토막 난다
                default: return curved ? Mathf.Sin(Mathf.PI * Mathf.Pow(along, 1.9f)) : Mathf.Pow(bell, 1.4f);
            }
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
