using System.Collections.Generic;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 유리처럼 굳은 몸(2026-12-26 사용자 지시 — 단목비가 찌르면 적이 유리에 금 가듯 굳고, 마무리 베기에 펑 터진다).
    /// 맞은 사람의 지금 그림을 세모난 조각으로 나눠 덮고 제 몸은 감춘다. 둘레의 허공도 얇은 유리판처럼 갈라져, 작은 몸이라도 굳은 것이 멀리서 보인다. <see cref="Crack"/> 마다 금이 번지고, <see cref="Burst"/> 에 조각이 날아가며 몸이 풀린다.
    /// </summary>
    public sealed class Glass : MonoBehaviour
    {
        private const int Across = 4, Up = 5;

        /// <summary>허공의 유리판 — 금의 가지 수와 마디.</summary>
        private const int Rays = 7;
        private static readonly float[] Rings = { 0f, 0.55f, 1.1f, 1.7f };

        /// <summary>금이 끝까지 번지는 데 걸리는 시간과 조각이 사라지기까지.</summary>
        private const float Spread = 0.09f, Life = 0.95f;

        private sealed class Piece
        {
            public readonly Vector2[] Corners = new Vector2[3], Shares = new Vector2[3];
            public Vector2 Middle, Way;
            public float Far, Light, Spin, Split;
        }

        /// <summary>조각 한 벌과 그 그물. 몸 하나, 허공 하나다.</summary>
        private sealed class Pane
        {
            public readonly List<Piece> Pieces = new List<Piece>();
            public bool Air;
            public Mesh Mesh;
            public Vector3[] Places;
            public Color[] Colors;
            public Vector4[] Edges;
        }

        private readonly List<Pane> panes = new List<Pane>();
        private DotActor who;
        private float reach, from, clock, gone = -1f;

        /// <summary>그 사람을 굳힌다.</summary>
        /// <param name="at">금이 시작되는 자리. 세계 좌표다.</param>
        /// <param name="web">둘레의 허공까지 갈라지는가. 여럿이 붙어 서면 한 사람만 — 금이 겹치면 얽힌 실로 보인다.</param>
        public static Glass Over(DotActor who, Vector3 at, bool web)
        {
            MeshRenderer body = who.Freeze();
            var go = new GameObject("Glass");
            go.transform.SetParent(body.transform, false);
            var made = go.AddComponent<Glass>();
            made.who = who;
            Vector2 heart = body.transform.InverseTransformPoint(at);

            var worn = new MaterialPropertyBlock();
            body.GetPropertyBlock(worn);
            Material skin = made.Lay(new Pane(), -0.03f, pane => Slice(pane, body.GetComponent<MeshFilter>().sharedMesh, heart));
            Vector4 part = worn.GetVector("_BaseMap_ST");
            skin.SetTexture("_BaseMap", worn.GetTexture("_BaseMap"));
            skin.SetTextureScale("_BaseMap", new Vector2(part.x, part.y));
            skin.SetTextureOffset("_BaseMap", new Vector2(part.z, part.w));
            if (web) made.Lay(new Pane { Air = true }, -0.06f, pane => Web(pane, heart)).SetFloat("_Air", 1f);
            made.Draw();
            return made;
        }

        /// <summary>금이 더 번진다. 1 이면 온몸이다.</summary>
        public void Crack(float share)
        {
            from = Mathf.Lerp(from, reach, Mathf.Clamp01(clock / Spread));
            reach = share * 2.4f;
            clock = 0f;
        }

        /// <summary>터진다. 조각은 저마다 날아가고 몸은 풀린다.</summary>
        public void Burst()
        {
            if (gone >= 0f) return;
            gone = 0f;
            transform.SetParent(who.transform.parent, true);
            who.Thaw();
        }

        private void OnDestroy()
        {
            if (gone < 0f && who != null) who.Thaw();
            foreach (Pane pane in panes) Destroy(pane.Mesh);
        }

        // ─────────────── 나누기 ───────────────

        private Material Lay(Pane pane, float near, System.Action<Pane> fill)
        {
            fill(pane);
            var go = new GameObject(pane.Air ? "Air" : "Body", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, near);
            int count = pane.Pieces.Count * 3;
            pane.Places = new Vector3[count];
            pane.Colors = new Color[count];
            pane.Edges = new Vector4[count];
            var order = new int[count];
            var uvs = new List<Vector2>();
            for (int i = 0; i < count; i++) { order[i] = i; uvs.Add(pane.Pieces[i / 3].Shares[i % 3]); }
            pane.Mesh = new Mesh { name = "Glass", vertices = pane.Places, triangles = order };
            pane.Mesh.SetUVs(0, uvs);
            pane.Mesh.bounds = new Bounds(new Vector3(0f, 1.5f, 0f), Vector3.one * 16f);
            go.GetComponent<MeshFilter>().sharedMesh = pane.Mesh;
            var view = go.GetComponent<MeshRenderer>();
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows = false;
            view.sortingOrder = pane.Air ? 4 : 3;
            view.material = new Material(Resources.Load<Shader>("Stage/Glass"));
            panes.Add(pane);
            return view.material;
        }

        private static void Add(Pane pane, Vector2 heart, Vector2 a, Vector2 b, Vector2 c, Vector2 low, Vector2 size)
        {
            var piece = new Piece();
            Vector2[] shares = { a, b, c };
            for (int i = 0; i < 3; i++) { piece.Shares[i] = shares[i]; piece.Corners[i] = low + Vector2.Scale(shares[i], size); }
            piece.Middle = (piece.Corners[0] + piece.Corners[1] + piece.Corners[2]) / 3f;
            Vector2 away = piece.Middle - heart;
            piece.Far = away.magnitude;
            piece.Way = (away.normalized + Random.insideUnitCircle * 0.45f + Vector2.right * 0.35f) * Random.Range(2.4f, 7f);
            piece.Light = Random.value < 0.2f ? Random.Range(1.5f, 1.9f) : Random.Range(0.6f, 1.15f);          // 몇 조각만 번쩍인다
            piece.Spin = Random.Range(-540f, 540f);
            piece.Split = Random.Range(0.01f, 0.03f);
            pane.Pieces.Add(piece);
        }

        /// <summary>몸을 비뚤비뚤한 칸으로 나눈다.</summary>
        private static void Slice(Pane pane, Mesh whole, Vector2 heart)
        {
            Vector3[] spots = whole.vertices;
            Vector2 low = spots[0], high = spots[0];
            foreach (Vector3 spot in spots) { low = Vector2.Min(low, spot); high = Vector2.Max(high, spot); }
            var grid = new Vector2[Across + 1, Up + 1];          // 칸 안에서의 자리 0~1
            for (int x = 0; x <= Across; x++)
                for (int y = 0; y <= Up; y++)
                    grid[x, y] = new Vector2(Mathf.Lerp(0.16f, 0.84f, (x + Random.Range(-0.36f, 0.36f)) / Across), Mathf.Lerp(0.03f, 0.82f, (y + Random.Range(-0.36f, 0.36f)) / Up));
            for (int x = 0; x < Across; x++)
                for (int y = 0; y < Up; y++)
                {
                    Vector2 a = grid[x, y], b = grid[x + 1, y], c = grid[x + 1, y + 1], d = grid[x, y + 1];
                    bool down = Random.value < 0.5f;
                    Add(pane, heart, a, b, down ? c : d, low, high - low);
                    Add(pane, heart, down ? a : b, c, d, low, high - low);
                }
        }

        /// <summary>찔린 자리에서 거미줄처럼 퍼지는 허공의 금.</summary>
        private static void Web(Pane pane, Vector2 heart)
        {
            var spots = new Vector2[Rays, Rings.Length];
            for (int ray = 0; ray < Rays; ray++)
            {
                float turn = (ray + Random.Range(-0.3f, 0.3f)) * 360f / Rays, long_ = Random.Range(0.72f, 1.12f);
                for (int ring = 0; ring < Rings.Length; ring++)
                    spots[ray, ring] = heart + (Vector2)(Quaternion.Euler(0f, 0f, turn + Random.Range(-7f, 7f)) * Vector2.right) * (Rings[ring] * long_ * Random.Range(0.86f, 1.14f));
            }
            for (int ray = 0; ray < Rays; ray++)
            {
                int next = (ray + 1) % Rays;
                Add(pane, heart, spots[ray, 0], spots[ray, 1], spots[next, 1], Vector2.zero, Vector2.one);
                for (int ring = 1; ring + 1 < Rings.Length; ring++)
                {
                    if (Random.value < ring * 0.2f) continue;          // 가장자리로 갈수록 이가 빠진다
                    Add(pane, heart, spots[ray, ring], spots[ray, ring + 1], spots[next, ring + 1], Vector2.zero, Vector2.one);
                    Add(pane, heart, spots[ray, ring], spots[next, ring + 1], spots[next, ring], Vector2.zero, Vector2.one);
                }
            }
        }

        // ─────────────── 매 프레임 ───────────────

        private void Update()
        {
            clock += Time.deltaTime;
            if (gone >= 0f && (gone += Time.deltaTime) > Life) { Destroy(gameObject); return; }
            Draw();
        }

        private void Draw()
        {
            float now = Mathf.Lerp(from, reach, Mathf.Clamp01(clock / Spread)), t = Mathf.Max(0f, gone);
            float slow = (1f - Mathf.Exp(-3.2f * t)) / 3.2f, left = Mathf.Clamp01((Life - t) * 2.4f);          // 확 튀었다가 느려진다
            foreach (Pane pane in panes)
            {
                for (int i = 0; i < pane.Pieces.Count; i++)
                {
                    Piece one = pane.Pieces[i];
                    float cracked = Mathf.Clamp01((now - one.Far) * 6f);
                    Vector2 moved = one.Middle + one.Way.normalized * (pane.Air ? 0f : one.Split * cracked);
                    if (gone >= 0f) moved += one.Way * slow + Vector2.down * (2.6f * t * t);
                    float size = gone >= 0f ? Mathf.Lerp(1.05f, 0.4f, t) : pane.Air ? 1f : 1f - 0.03f * cracked;
                    Quaternion spun = Quaternion.Euler(0f, 0f, one.Spin * slow);
                    Color lit;
                    if (pane.Air)
                    {
                        lit = new Color(0.72f, 0.88f, 1.1f, cracked * (gone >= 0f ? 0.5f * left : one.Light > 1.3f ? 0.46f : 0.06f + 0.34f * Mathf.Max(0f, one.Light - 0.6f)));
                        if (gone >= 0f) lit *= new Color(1.2f, 1.2f, 1.2f, 1f);
                    }
                    else
                    {
                        lit = Color.white * (Mathf.Lerp(1f, one.Light, cracked) * (gone >= 0f ? 1.35f : 1f));
                        lit.a = gone >= 0f ? left : 1f;
                    }
                    float edge = cracked * (gone >= 0f ? left : 1f);
                    for (int k = 0; k < 3; k++)
                    {
                        pane.Places[i * 3 + k] = (Vector3)moved + spun * ((one.Corners[k] - one.Middle) * size);
                        pane.Colors[i * 3 + k] = lit;
                        pane.Edges[i * 3 + k] = new Vector4(k == 0 ? 1f : 0f, k == 1 ? 1f : 0f, k == 2 ? 1f : 0f, edge);
                    }
                }
                pane.Mesh.vertices = pane.Places;
                pane.Mesh.colors = pane.Colors;
                pane.Mesh.SetUVs(1, pane.Edges);
            }
        }
    }
}
