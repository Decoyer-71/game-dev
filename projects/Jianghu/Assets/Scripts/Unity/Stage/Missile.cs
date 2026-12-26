using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 던진 병기 하나. 작고 얇은 날이 실 같은 섬광 한 줄을 그으며 곧게 날아가, 몸에 박히거나 · 비켜선 자리를 지나치거나 · 병기에 튕겨 돌며 떨어진다.
    /// ⚠ 화면이 느려져도 이것은 제 빠르기로 난다. 느린 화면에 날이 떠 있으면 멎은 미사일이 된다(2026-12-26 사용자).
    /// 그림은 <c>Resources/Stage/Thrown.png</c>(<c>AgentScripts/fx/draw_thrown.py</c>) — 새 모양은 거기에 한 줄, <see cref="Kind"/> 에 한 이름이다.
    /// </summary>
    public sealed class Missile : MonoBehaviour
    {
        /// <summary>그림판의 줄. 위에서부터다.</summary>
        public enum Kind { Knife, Dart, Needle }

        /// <summary>닿은 뒤에 어떻게 되는가.</summary>
        public enum Fate { Stick, Pass, Glance }

        private const int Rows = 3;

        /// <summary>칸 하나의 너비(m). 칼은 칸의 반쯤이다. 크게 그리고 굵은 꼬리를 달면 미사일이 된다(2026-12-25) — 눈에 띄게 하는 일은 섬광이 한다.</summary>
        private const float Width = 1.4f;

        /// <summary>박힌 채로, 지나쳐서, 튕겨서 머무는 시간(초).</summary>
        private const float Stuck = 0.6f, Gone = 0.24f, Tumble = 0.6f;

        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static Mesh quad;

        private readonly Vector3[] ribbon = new Vector3[6];
        private Mesh tail;
        private MeshRenderer body, streak;
        private MaterialPropertyBlock block;
        private Kind kind;
        private Fate fate;
        private Transform host;
        private Vector3 from, to, spot, way, hand;
        private Color tint;
        private float seconds, clock, stay, stays, arc, near, angle;
        private bool landed;

        /// <param name="to">박히는 자리(맞는 몸 위의 한 점).</param>
        /// <param name="seconds">날아가는 시간. <paramref name="delay"/> 만큼 늦게 떠난다.</param>
        /// <param name="arc">가운데에서 솟는 높이(m).</param>
        /// <param name="host">박히면 이 몸을 따라다닌다. 없으면 땅에 박힌다.</param>
        /// <param name="stays">박힌 채 머무는 시간(초).</param>
        public static void Throw(Kind kind, Vector3 from, Vector3 to, float seconds, Fate fate, Color tint, Transform host, float delay = 0f, float arc = 0f, float stays = Stuck)
        {
            var made = new GameObject("Missile").AddComponent<Missile>();
            made.kind = kind; made.fate = fate; made.host = host; made.tint = tint; made.arc = arc;
            made.from = made.spot = from; made.to = to; made.seconds = seconds; made.clock = -delay; made.hand = from; made.stays = stays;
            made.Build();
        }

        private void Build()
        {
            block = new MaterialPropertyBlock();
            if (quad == null)
                quad = new Mesh
                {
                    name = "MissileQuad",
                    vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) },
                    uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
                    triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 },
                };
            Texture2D sheet = Resources.Load<Texture2D>("Stage/Thrown");
            body = Part("Blade", quad, new Material(Resources.Load<Material>("Stage/Spell")));
            body.material.SetTexture("_BaseMap", sheet);
            body.transform.localScale = new Vector3(Width, Width * (sheet.height / (float)Rows) / sheet.width, 1f);

            // 섬광 — 손에서 날끝까지 이어진 가는 선. 바깥의 기운과 흰 심지 두 겹이다.
            tail = new Mesh { name = "MissileTail", vertices = ribbon, uv = new Vector2[6] };
            tail.MarkDynamic();
            var clear = new Color(1f, 1f, 1f, 0f);
            tail.colors = new[] { clear, Color.white, Color.white, clear, Color.white, Color.white };
            tail.triangles = new[] { 0, 1, 2, 0, 2, 1, 3, 4, 5, 3, 5, 4 };
            tail.bounds = new Bounds(Vector3.zero, Vector3.one * 40f);
            streak = Part("Tail", tail, Resources.Load<Material>("Stage/Mote"));
            streak.sortingOrder = 5;
            body.enabled = streak.enabled = false;
        }

        private MeshRenderer Part(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var made = go.GetComponent<MeshRenderer>();
            made.sharedMaterial = material;
            made.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            made.receiveShadows = false;
            return made;
        }

        private void LateUpdate()
        {
            float step = Tick.Step * Mathf.Max(1f, Time.timeScale);
            clock += step;
            if (clock < 0f) return;
            float after = clock - seconds;
            if (after < 0f)
            {
                float p = clock / seconds;
                Vector3 next = Along(p + 0.02f);
                spot = Along(p);
                way = (next - spot).normalized;
                Show(1f, Mathf.Clamp01(p * 3f), 1f);
                return;
            }
            if (!landed)
            {
                landed = true;
                spot = to;
                if (fate == Fate.Stick && host != null) from = to - host.position;      // 몸에서 떨어진 만큼을 기억한다
            }
            switch (fate)
            {
                case Fate.Pass:
                    spot = to + way * (after * (to - from).magnitude / seconds);
                    Show(1f, 1f, 1f - after / Gone);
                    if (after >= Gone) Destroy(gameObject);
                    return;
                case Fate.Glance:
                {
                    float side = way.x < 0f ? 1f : -1f;
                    spot = to + new Vector3(side * 2.4f * after, 5.2f * after - 9f * after * after, 0f);
                    angle += side * -1500f * step;
                    Show(Mathf.Clamp01((Tumble - after) * 6f), 0f, 0f, true);
                    if (after >= Tumble) Destroy(gameObject);
                    return;
                }
                default:
                    // 박힌 채 몇 번 떨다가 멎는다.
                    if (host != null) spot = host.position + from;
                    stay += Time.deltaTime;          // 박혀 있는 동안은 맞은 몸의 시간을 따른다. 떨림과 섬광은 제 걸음으로 먼저 스러진다
                    float shiver = Mathf.Sin(after * 90f) * 7f * Mathf.Clamp01(1f - after * 6f);
                    Show(Mathf.Clamp01((stays - stay) * 8f), 1f, 1f - after * 5f, false, shiver);
                    if (stay >= stays || (host != null && !host.gameObject.activeInHierarchy)) Destroy(gameObject);
                    return;
            }
        }

        private Vector3 Along(float p) => Vector3.LerpUnclamped(from, to, p) + Vector3.up * (Mathf.Sin(p * Mathf.PI) * arc);

        private void Show(float size, float reach, float light, bool spinning = false, float shiver = 0f)
        {
            near = fate == Fate.Stick && landed ? 0.35f : 0.8f;
            Vector3 flat = Quaternion.Inverse(WorldStage.Around) * way;
            if (!spinning) angle = Mathf.Atan2(flat.y, flat.x) * Mathf.Rad2Deg;
            transform.SetPositionAndRotation(WorldStage.Before(spot, near), WorldStage.Around * Quaternion.Euler(0f, 0f, angle + shiver));
            transform.localScale = Vector3.one * Mathf.Max(0.001f, size);

            // 왼쪽으로 날면 위아래를 뒤집어 밝은 쪽이 위에 남는다.
            bool flip = flat.x < 0f;
            float h = 1f / Rows, y = 1f - ((int)kind + 1) * h;
            block.Clear();
            block.SetVector(BaseMapSt, flip ? new Vector4(1f, -h, 0f, y + h) : new Vector4(1f, h, 0f, y));
            block.SetVector(BaseColor, new Color(1.5f, 1.5f, 1.55f, 1f));
            body.SetPropertyBlock(block);
            body.transform.localPosition = Vector3.left * (Width * (landed && fate == Fate.Stick ? 0.2f : 0.1f));       // 박히면 끝만 묻힌다
            body.enabled = true;

            streak.enabled = light > 0f && reach > 0f;
            if (!streak.enabled) return;
            float length = (spot - hand).magnitude * reach, wide = (kind == Kind.Needle ? 0.015f : 0.032f) * Mathf.Clamp01(light);
            ribbon[0] = new Vector3(-length, 0f, 0.03f);
            ribbon[1] = new Vector3(-Width * 0.2f, wide, 0.03f);
            ribbon[2] = new Vector3(-Width * 0.2f, -wide, 0.03f);
            ribbon[3] = new Vector3(-length * 0.7f, 0f, 0.02f);
            ribbon[4] = new Vector3(0f, wide * 0.35f, 0.02f);
            ribbon[5] = new Vector3(0f, -wide * 0.35f, 0.02f);
            tail.vertices = ribbon;
            Color glow = Color.Lerp(tint, Color.white, 0.35f) * 1.8f;
            glow.a = Mathf.Clamp01(light) * 0.9f;
            block.Clear();
            block.SetVector(BaseColor, glow);
            streak.SetPropertyBlock(block);
        }

        private void OnDestroy()
        {
            if (tail != null) Destroy(tail);
            if (body != null) Destroy(body.sharedMaterial);
        }
    }
}
