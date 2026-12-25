using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>글 대신 놓는 작은 표시 — 글쇠의 몸, 글쇠 위의 그림, 빨리 넘기기 같은 움직임.</summary>
    internal enum Mark { Cap, Space, Shift, Pad, Rush, Skip, Open, Folded }

    /// <summary>
    /// 표시 하나를 그림 파일 없이 그린다. 어떤 크기에서도 가장자리가 매끈하다.
    /// 글쇠는 먹으로 빚은 단추에 얇은 테를 두르고 아랫단을 두껍게 해 누르는 물건으로 보이게 한다.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class InkMark : MaskableGraphic
    {
        private static readonly Color Rim = new Color(0.90f, 0.86f, 0.76f), Face = new Color(0.115f, 0.105f, 0.11f), Lip = new Color(0.52f, 0.47f, 0.38f);

        private Mark mark;
        private static readonly List<Vector2> points = new List<Vector2>();

        public static InkMark Make(Transform parent, Mark mark, Color color)
        {
            var go = new GameObject(mark.ToString(), typeof(InkMark));
            go.transform.SetParent(parent, false);
            var made = go.GetComponent<InkMark>();
            made.mark = mark;
            made.color = color;
            made.raycastTarget = false;
            return made;
        }

        public Mark Shown
        {
            set { if (mark == value) return; mark = value; SetVerticesDirty(); }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = GetPixelAdjustedRect();
            float h = r.height, a = color.a;
            Vector2 c = r.center;
            switch (mark)
            {
                case Mark.Cap:
                    float cut = h * 0.24f, thick = Mathf.Max(2f, h * 0.13f), line = Mathf.Max(1.2f, h * 0.055f);
                    Chip(new Rect(r.x, r.y - thick, r.width, r.height), cut); Put(mesh, Fade(Lip, a));
                    Chip(r, cut); Put(mesh, Fade(Rim, a));
                    Chip(new Rect(r.x + line, r.y + line, r.width - line * 2f, r.height - line * 2f), cut - line * 0.6f); Put(mesh, Fade(Face, a));
                    break;
                case Mark.Space:          // 긴 막대의 두 끝이 올라선 모양
                    float w = r.width * 0.5f, t = Mathf.Max(1.6f, h * 0.10f), low = c.y - h * 0.16f;
                    Box(mesh, new Rect(c.x - w * 0.5f, low, w, t));
                    Box(mesh, new Rect(c.x - w * 0.5f, low, t, h * 0.28f));
                    Box(mesh, new Rect(c.x + w * 0.5f - t, low, t, h * 0.28f));
                    break;
                case Mark.Shift:
                    Tri(mesh, c + new Vector2(0f, h * 0.29f), h * 0.27f, -h * 0.27f);
                    Box(mesh, new Rect(c.x - h * 0.11f, c.y - h * 0.24f, h * 0.22f, h * 0.27f));
                    break;
                case Mark.Pad:            // 네 방향
                    float s = h * 0.125f, far = h * 0.36f;
                    Tri(mesh, c + Vector2.up * far, s, -s * 1.25f); Tri(mesh, c + Vector2.down * far, s, s * 1.25f);
                    Side(mesh, c + Vector2.right * far, s, -s * 1.25f); Side(mesh, c + Vector2.left * far, s, s * 1.25f);
                    break;
                case Mark.Rush:
                    Side(mesh, new Vector2(c.x + h * 0.02f, c.y), h * 0.30f, -h * 0.44f);
                    Side(mesh, new Vector2(c.x + h * 0.46f, c.y), h * 0.30f, -h * 0.44f);
                    break;
                case Mark.Skip:
                    Side(mesh, new Vector2(c.x + h * 0.24f, c.y), h * 0.30f, -h * 0.52f);
                    Box(mesh, new Rect(c.x + h * 0.28f, c.y - h * 0.30f, h * 0.12f, h * 0.60f));
                    break;
                case Mark.Open: Tri(mesh, c + Vector2.down * h * 0.22f, h * 0.34f, h * 0.44f); break;
                case Mark.Folded: Side(mesh, c + Vector2.right * h * 0.22f, h * 0.34f, -h * 0.44f); break;
            }
        }

        private static Color Fade(Color tint, float alpha) => new Color(tint.r, tint.g, tint.b, tint.a * alpha);

        /// <summary>귀를 친 네모.</summary>
        private static void Chip(Rect r, float cut)
        {
            points.Clear();
            points.Add(new Vector2(r.xMin + cut, r.yMin)); points.Add(new Vector2(r.xMin, r.yMin + cut));
            points.Add(new Vector2(r.xMin, r.yMax - cut)); points.Add(new Vector2(r.xMin + cut, r.yMax));
            points.Add(new Vector2(r.xMax - cut, r.yMax)); points.Add(new Vector2(r.xMax, r.yMax - cut));
            points.Add(new Vector2(r.xMax, r.yMin + cut)); points.Add(new Vector2(r.xMax - cut, r.yMin));
        }

        private void Box(VertexHelper mesh, Rect r)
        {
            points.Clear();
            points.Add(r.min); points.Add(new Vector2(r.xMin, r.yMax)); points.Add(r.max); points.Add(new Vector2(r.xMax, r.yMin));
            Put(mesh, color);
        }

        /// <summary>위아래로 뾰족한 세모. tip 이 끝이고 밑변은 back 만큼 떨어져 있다.</summary>
        private void Tri(VertexHelper mesh, Vector2 tip, float half, float back)
        {
            points.Clear();
            points.Add(tip);
            points.Add(tip + new Vector2(back < 0f ? half : -half, back)); points.Add(tip + new Vector2(back < 0f ? -half : half, back));
            Put(mesh, color);
        }

        /// <summary>옆으로 뾰족한 세모.</summary>
        private void Side(VertexHelper mesh, Vector2 tip, float half, float back)
        {
            points.Clear();
            points.Add(tip);
            points.Add(tip + new Vector2(back, back < 0f ? -half : half)); points.Add(tip + new Vector2(back, back < 0f ? half : -half));
            Put(mesh, color);
        }

        /// <summary>볼록한 조각 하나를 칠하고 가장자리를 한 점만큼 흐린다. 점은 시계 방향이다.</summary>
        private static void Put(VertexHelper mesh, Color tint)
        {
            int first = mesh.currentVertCount, n = points.Count;
            Color clear = new Color(tint.r, tint.g, tint.b, 0f);
            for (int i = 0; i < n; i++)
            {
                Vector2 before = (points[i] - points[(i + n - 1) % n]).normalized, after = (points[(i + 1) % n] - points[i]).normalized;
                Vector2 outward = (new Vector2(-before.y, before.x) + new Vector2(-after.y, after.x)).normalized * 0.9f;
                mesh.AddVert(points[i], tint, Vector2.zero);
                mesh.AddVert(points[i] + outward, clear, Vector2.zero);
            }
            for (int i = 1; i + 1 < n; i++) mesh.AddTriangle(first, first + i * 2, first + (i + 1) * 2);
            for (int i = 0; i < n; i++)
            {
                int a = first + i * 2, b = first + (i + 1) % n * 2;
                mesh.AddTriangle(a, a + 1, b + 1);
                mesh.AddTriangle(a, b + 1, b);
            }
        }
    }
}
