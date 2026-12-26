using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>조각의 쓰임새. 같은 붓이라도 어디에 놓이느냐에 따라 뜯긴 모양이 다르다.</summary>
    internal enum Cut { Slab, Paper, Blade, Name, Card, Meter, Tile, TileDark, TileLight }

    /// <summary>
    /// 칼로 벤 먹 조각. 네모 틀 대신 모든 판과 단추가 이것으로 그려진다.
    /// 뒤에 주인공의 빛깔 한 조각이 어긋나 깔리고, 고르면 그 빛깔이 앞으로 나와 손으로 오린 듯 흔들린다.
    /// 귀퉁이는 이름에서 뽑아 정하므로 같은 단추는 언제나 같은 모양이다.
    /// </summary>
    internal sealed class Shard : Image
    {
        private const float Feather = 1.1f, Unfold = 0.15f, Flicker = 0.11f;

        private Cut cut;
        private bool strong, lit, held, dead, dark;
        private int seed, shake;
        private float born = -1f, next;

        private static readonly List<Vector2> points = new List<Vector2>(), wider = new List<Vector2>();

        public static Shard Make(Transform parent, string name, Cut cut, float alpha, bool strong = false)
        {
            var go = new GameObject(name, typeof(Shard));
            go.transform.SetParent(parent, false);
            var shard = go.GetComponent<Shard>();
            shard.cut = cut;
            shard.strong = strong;
            shard.color = new Color(1f, 1f, 1f, alpha);
            foreach (char letter in name) shard.seed = shard.seed * 31 + letter;
            Shard under = parent.GetComponentInParent<Shard>();
            shard.dark = under != null && under.cut == Cut.Slab;
            shard.born = InkUi.Fresh ? Time.unscaledTime : -1f;
            return shard;
        }

        /// <summary>먹 판 위에 놓였다. 단추가 판에 묻히지 않게 한 단계 밝은 먹으로 벤다.</summary>
        public Shard OnDark() { dark = true; return this; }

        /// <summary>고른 상태를 받는다. 고른 조각은 빛깔이 바뀌고 흔들린다.</summary>
        public void Light(bool on, bool pressed, bool off)
        {
            if (lit == on && held == pressed && dead == off) return;
            lit = on; held = pressed; dead = off;
            SetVerticesDirty();
        }

        private void Update()
        {
            if (born >= 0f)
            {
                SetVerticesDirty();
                if (Time.unscaledTime - born > Unfold) born = -1f;
            }
            if (!lit || Time.unscaledTime < next) return;
            next = Time.unscaledTime + Flicker;
            shake = (shake + 1) % 4;
            SetVerticesDirty();
        }

        // ─────────────── 모양 ───────────────

        private float Rough(int index, float most)
        {
            uint n = (uint)(seed * 73856093 ^ (index + 1) * 19349663 ^ (lit ? shake * 83492791 : 0));
            n ^= n >> 13; n *= 1274126177u; n ^= n >> 16;
            return ((n & 0xffff) / 32767.5f - 1f) * most;
        }

        /// <summary>네 귀퉁이를 어긋나게 벤다. 긴 변은 가운데를 한 번 더 꺾어 뜯긴 자리를 만든다.</summary>
        private void Shape(Rect r, int turn, float slant, float rough, bool nicked)
        {
            points.Clear();
            float half = slant * 0.5f;
            points.Add(new Vector2(r.xMin - half + Rough(turn, rough), r.yMin + Rough(turn + 1, rough * 0.6f)));
            points.Add(new Vector2(r.xMin + half + Rough(turn + 2, rough), r.yMax + Rough(turn + 3, rough * 0.6f)));
            if (nicked)
            {
                float at = Mathf.Lerp(r.xMin, r.xMax, 0.62f + Rough(turn + 4, 0.2f));
                points.Add(new Vector2(at, r.yMax + rough * 0.55f));
                points.Add(new Vector2(at + rough * 1.1f, r.yMax - rough * 0.35f));
            }
            points.Add(new Vector2(r.xMax + half + Rough(turn + 5, rough), r.yMax + Rough(turn + 6, rough * 0.6f)));
            points.Add(new Vector2(r.xMax - half + Rough(turn + 7, rough), r.yMin + Rough(turn + 8, rough * 0.6f)));
            if (nicked)
            {
                float at = Mathf.Lerp(r.xMin, r.xMax, 0.3f + Rough(turn + 9, 0.18f));
                points.Add(new Vector2(at + rough * 1.3f, r.yMin - rough * 0.5f));
                points.Add(new Vector2(at, r.yMin + rough * 0.4f));
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = GetPixelAdjustedRect();
            if (r.width <= 1f || r.height <= 1f) return;
            if (born >= 0f) r.width *= Mathf.SmoothStep(0.25f, 1f, (Time.unscaledTime - born) / Unfold);
            float a = color.a * (dead ? 0.55f : 1f);
            Color accent = InkUi.Accent;
            switch (cut)
            {
                case Cut.Paper:
                    Shape(Grow(r, 5f), 20, 10f, 11f, true);
                    Move(9f, -9f);
                    Put(mesh, accent, a, 0f);
                    Shape(Grow(r, 2f), 0, 8f, 8f, true);
                    Put(mesh, new Color(0.03f, 0.03f, 0.035f), a, 3.5f);
                    Put(mesh, new Color(0.955f, 0.94f, 0.905f), a, 0f);
                    Stripes(mesh, r);
                    break;
                case Cut.Slab:
                    float rough = Mathf.Clamp(r.height * 0.07f, 3f, 11f);
                    Shape(r, 20, 12f, rough * 1.5f, true);
                    Move(-7f, -7f);
                    Put(mesh, accent, a * 0.95f, 0f);
                    Shape(r, 0, 9f, rough, true);
                    Put(mesh, new Color(0.035f, 0.032f, 0.036f), 1f, 0f);       // 비치면 뒤의 빛깔이 번져 판이 탁해진다
                    break;
                case Cut.Name:
                    Shape(Grow(r, 3f), 20, r.height * 0.5f, 6f, false);
                    Move(7f, -7f);
                    Put(mesh, accent, a, 0f);
                    Shape(r, 0, r.height * 0.4f, 4f, true);
                    Put(mesh, new Color(0.03f, 0.03f, 0.035f), a, 3.5f);
                    Put(mesh, new Color(0.97f, 0.955f, 0.92f), a, 0f);
                    break;
                case Cut.Card:
                    Shape(r, 20, 6f, 9f, false);
                    Move(5f, -6f);
                    Put(mesh, accent, a, 0f);
                    Shape(r, 0, 5f, 6f, false);
                    Put(mesh, new Color(0.05f, 0.046f, 0.05f), a > 0.9f ? 1f : a, 0f);
                    break;
                case Cut.Tile:
                case Cut.TileDark:
                case Cut.TileLight:
                    Shape(Grow(r, 4f), 20, 0f, r.height * 0.09f, false);
                    Move(3f, -4f);
                    Put(mesh, cut == Cut.TileLight ? new Color(0.03f, 0.03f, 0.035f) : new Color(0.97f, 0.955f, 0.92f), a, 0f);
                    Shape(r, 0, 0f, r.height * 0.08f, false);
                    Put(mesh, cut == Cut.Tile ? Color.Lerp(accent, Color.black, 0.12f) : cut == Cut.TileLight ? new Color(0.97f, 0.955f, 0.92f) : new Color(0.03f, 0.03f, 0.035f), a, 0f);
                    break;
                case Cut.Meter:
                    Shape(r, 0, r.height * 0.9f, 0f, false);
                    Put(mesh, new Color(0.04f, 0.037f, 0.04f), a * 0.94f, 1.5f);
                    break;
                default:
                    Blade(mesh, r, a, accent);
                    break;
            }
        }

        /// <summary>종이 오른쪽 아래에 엷은 사선을 넣는다. 빈 종이가 허전하지 않게.</summary>
        private static void Stripes(VertexHelper mesh, Rect r)
        {
            float tall = Mathf.Min(r.height * 0.5f, 330f);
            for (int i = 0; i < 9; i++)
            {
                float wide = 20f - i * 1.6f, right = r.xMax - 10f - i * 40f, y = r.yMin + 8f, h = Mathf.Min(tall, r.xMax - right) * (1f - i * 0.02f);
                if (right - wide < r.xMin + 20f) return;
                Color32 low = new Color(0.1f, 0.08f, 0.07f, 0.075f), top = new Color(0.1f, 0.08f, 0.07f, 0f);
                float lean = Mathf.Min(tall, r.height - 20f), end = Mathf.Min(1f, (r.xMax - 8f - right) / (lean * 0.55f));
                int at = mesh.currentVertCount;
                mesh.AddVert(new Vector3(right - wide, y), low, Vector2.zero);
                mesh.AddVert(new Vector3(right, y), low, Vector2.zero);
                mesh.AddVert(new Vector3(right + lean * 0.55f * end, y + lean * end), top, Vector2.zero);
                mesh.AddVert(new Vector3(right - wide + lean * 0.55f * end, y + lean * end), top, Vector2.zero);
                mesh.AddTriangle(at, at + 1, at + 2);
                mesh.AddTriangle(at, at + 2, at + 3);
            }
        }

        /// <summary>단추. 평소에는 먹, 고르면 주인공의 빛깔이다. 끝에서 마른 붓자국이 갈라져 나간다.</summary>
        private void Blade(VertexHelper mesh, Rect r, float a, Color accent)
        {
            float slant = Mathf.Min(r.height * 0.42f, 30f), rough = Mathf.Clamp(r.height * 0.07f, 2.5f, 7f);
            r = Grow(r, -slant * 0.18f, 0f);
            var black = new Color(0.035f, 0.032f, 0.036f);
            if (lit)
            {
                Shape(Grow(r, 9f, 5f), 20, slant * 1.3f, rough * 1.6f, true);
                Move(6f, -6f);
                Put(mesh, black, a, 0f);
                Shape(Grow(r, 5f, 2f), 0, slant, rough, true);
                Bristles(mesh, r, slant, held ? InkUi.Gold : accent, a);
                Put(mesh, new Color(0.98f, 0.97f, 0.94f), a, 3.5f);
                Put(mesh, held ? Color.Lerp(accent, black, 0.45f) : accent, a, 0f);
                return;
            }
            Shape(r, 20, slant * 1.15f, rough * 1.4f, false);
            Move(strong ? 6f : 4f, strong ? -6f : -4f);
            Put(mesh, strong && !dead ? accent : new Color(0.45f, 0.43f, 0.42f), a * (strong ? 1f : 0.75f), 0f);
            Shape(r, 0, slant, rough, true);
            Color body = dark ? new Color(0.165f, 0.155f, 0.165f) : black;
            if (strong && !dead) Bristles(mesh, r, slant, body, a);
            Put(mesh, body, a, 0f);
        }

        /// <summary>마른 붓자국은 한 줄짜리 단추의 것이다. 높이를 그대로 따르면 큰 카드에서 이백 점 넘게 뻗고, 고른 동안에는 떨릴 때마다 길이가 바뀌어 화면이 찢어진 것처럼 보인다(2026-12-26 사용자 지적).</summary>
        private const float BristleTall = 62f, BristleMost = 80f;

        private void Bristles(VertexHelper mesh, Rect r, float slant, Color ink, float a)
        {
            if (r.height > BristleMost) return;
            float tall = Mathf.Min(r.height, BristleTall);
            Color32 full = Tone(ink, a), none = Tone(ink, 0f);
            for (int i = 0; i < 4; i++)
            {
                float t = 0.14f + i * 0.23f + Rough(40 + i, 0.06f), y = Mathf.Lerp(r.yMin, r.yMax, t), x = r.xMax + slant * (t - 0.5f) - 4f;
                float thick = tall * (0.045f + 0.02f * (i % 2)), length = tall * (0.34f + Mathf.Abs(Rough(50 + i, 0.4f)));
                int at = mesh.currentVertCount;
                mesh.AddVert(new Vector3(x, y - thick), full, Vector2.zero);
                mesh.AddVert(new Vector3(x + slant * 0.06f, y + thick), full, Vector2.zero);
                mesh.AddVert(new Vector3(x + length, y + thick * 0.4f), none, Vector2.zero);
                mesh.AddTriangle(at, at + 1, at + 2);
            }
        }

        // ─────────────── 그리기 ───────────────

        private static Rect Grow(Rect r, float by) => Grow(r, by, by);
        private static Rect Grow(Rect r, float x, float y) => new Rect(r.x - x, r.y - y, r.width + x * 2f, r.height + y * 2f);
        private static void Move(float x, float y) { for (int i = 0; i < points.Count; i++) points[i] += new Vector2(x, y); }
        private static Color32 Tone(Color c, float a) => new Color(c.r, c.g, c.b, a);

        /// <summary>지금 벤 모양을 한 겹 칠한다. 가장자리는 한 치 흐려 톱니가 안 보인다.</summary>
        private static void Put(VertexHelper mesh, Color ink, float alpha, float outward)
        {
            Swell(outward);
            Color32 full = Tone(ink, alpha), none = Tone(ink, 0f);
            Vector2 middle = Vector2.zero;
            foreach (Vector2 p in wider) middle += p;
            middle /= wider.Count;
            int at = mesh.currentVertCount, n = wider.Count;
            mesh.AddVert(middle, full, Vector2.zero);
            foreach (Vector2 p in wider) mesh.AddVert(p, full, Vector2.zero);
            Swell(outward + Feather);
            foreach (Vector2 p in wider) mesh.AddVert(p, none, Vector2.zero);
            for (int i = 0; i < n; i++)
            {
                int a = at + 1 + i, b = at + 1 + (i + 1) % n;
                mesh.AddTriangle(at, a, b);
                mesh.AddTriangle(a, a + n, b + n);
                mesh.AddTriangle(a, b + n, b);
            }
        }

        private static void Swell(float by)
        {
            wider.Clear();
            int n = points.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 before = (points[i] - points[(i + n - 1) % n]).normalized, after = (points[(i + 1) % n] - points[i]).normalized;
                Vector2 outward = new Vector2(-(before.y + after.y), before.x + after.x).normalized;       // 시계 방향으로 돌므로 왼쪽이 바깥이다
                wider.Add(points[i] + outward * by);
            }
        }
    }

    /// <summary>반듯한 그림을 비스듬히 눕힌다. 막대와 패에 붙인다.</summary>
    internal sealed class Skew : BaseMeshEffect
    {
        private float lean = 0.45f;

        public static T On<T>(T graphic, float lean = 0.45f) where T : Graphic
        {
            graphic.gameObject.AddComponent<Skew>().lean = lean;
            return graphic;
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            float middle = ((RectTransform)transform).rect.center.y;
            UIVertex v = default;
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref v, i);
                v.position.x += (v.position.y - middle) * lean;
                mesh.SetUIVertex(v, i);
            }
        }
    }

    /// <summary>목록 화면의 뒤. 먹빛 산 위로 주인공의 빛깔이 비스듬히 가른다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class Backcloth : MaskableGraphic
    {
        public Backcloth() { useLegacyMeshGeneration = false; }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            Color accent = InkUi.Accent, deep = Color.Lerp(accent, Color.black, 0.55f);
            Vector2 P(float x, float y) => new Vector2(r.xMin + r.width * x, r.yMin + r.height * y);
            Quad(mesh, deep, P(-0.02f, -0.02f), P(-0.02f, 0.46f), P(0.22f, 1.02f), P(0.47f, 1.02f));
            Quad(mesh, accent, P(-0.02f, 0.20f), P(-0.02f, 1.02f), P(0.365f, 1.02f), P(0.10f, 0.40f));
            Quad(mesh, new Color(0.96f, 0.95f, 0.92f), P(0.385f, 1.02f), P(0.393f, 1.02f), P(0.03f, -0.02f), P(0.018f, -0.02f));
            Quad(mesh, accent, P(0.70f, -0.02f), P(1.02f, 0.40f), P(1.02f, 0.30f), P(0.78f, -0.02f));
            Quad(mesh, new Color(0.96f, 0.95f, 0.92f), P(0.83f, -0.02f), P(1.02f, 0.235f), P(1.02f, 0.225f), P(0.838f, -0.02f));
            // 먹 점이 비스듬히 잦아든다
            const float step = 26f;
            for (int row = 0; row < 16; row++)
                for (int col = 0; col < 26; col++)
                {
                    float size = 9.5f * (1f - row / 16f) * (1f - col / 34f);
                    if (size < 1.2f) continue;
                    var at = new Vector2(r.xMin + col * step + (row % 2) * step * 0.5f, r.yMax - row * step * 0.8f);
                    Quad(mesh, new Color(0f, 0f, 0f, 0.42f), at + Vector2.left * size, at + Vector2.up * size, at + Vector2.right * size, at + Vector2.down * size);
                }
        }

        private static void Quad(VertexHelper mesh, Color ink, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            int at = mesh.currentVertCount;
            mesh.AddVert(a, ink, Vector2.zero); mesh.AddVert(b, ink, Vector2.zero); mesh.AddVert(c, ink, Vector2.zero); mesh.AddVert(d, ink, Vector2.zero);
            mesh.AddTriangle(at, at + 1, at + 2);
            mesh.AddTriangle(at, at + 2, at + 3);
        }
    }
}
