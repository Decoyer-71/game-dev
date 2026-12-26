using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>꼬아 만든 실 한 가닥. 점을 이어 가며 긋고 모서리는 둥글게 휜다. 사람과 사람, 책과 책을 묶는 데 쓴다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class Cord : MaskableGraphic
    {
        private const float Step = 4f;
        private readonly List<Vector2> path = new List<Vector2>();
        private float thick;
        private bool broken;

        public Cord() { useLegacyMeshGeneration = false; }

        /// <summary>점은 부모의 왼쪽 위에서 잰다(아래가 음수).</summary>
        /// <param name="bend">모서리를 둥글리는 반지름.</param>
        /// <param name="broken">아직 이어지지 않은 사이. 끊어진 실로 긋는다.</param>
        public static Cord Draw(Transform parent, string name, Color color, float thick, float bend, bool broken, params Vector2[] points)
        {
            var go = new GameObject(name, typeof(Cord));
            go.transform.SetParent(parent, false);
            var cord = go.GetComponent<Cord>();
            cord.color = color;
            cord.thick = thick;
            cord.broken = broken;
            cord.raycastTarget = false;
            cord.Walk(points, bend);
            Vector2 low = cord.path[0], high = low;
            foreach (Vector2 p in cord.path) { low = Vector2.Min(low, p); high = Vector2.Max(high, p); }
            low -= Vector2.one * thick * 2f;
            high += Vector2.one * thick * 2f;
            var corner = new Vector2(low.x, high.y);
            for (int i = 0; i < cord.path.Count; i++) cord.path[i] -= corner;
            InkUi.Pin(go, 0f, 1f, corner.x, corner.y, high.x - low.x, high.y - low.y, 0f, 1f);
            return cord;
        }

        /// <summary>모서리를 휘며 촘촘한 점으로 편다.</summary>
        private void Walk(Vector2[] points, float bend)
        {
            var line = new List<Vector2> { points[0] };
            for (int i = 1; i < points.Length - 1; i++)
            {
                Vector2 at = points[i], back = points[i - 1] - at, on = points[i + 1] - at;
                float near = Mathf.Min(bend, back.magnitude * 0.5f, on.magnitude * 0.5f);
                Vector2 a = at + back.normalized * near, b = at + on.normalized * near;
                for (int k = 0; k <= 8; k++)
                {
                    float t = k / 8f;
                    line.Add(Vector2.Lerp(Vector2.Lerp(a, at, t), Vector2.Lerp(at, b, t), t));
                }
            }
            line.Add(points[points.Length - 1]);
            float left = 0f;
            path.Add(line[0]);
            for (int i = 1; i < line.Count; i++)
            {
                Vector2 from = line[i - 1], to = line[i];
                float length = Vector2.Distance(from, to), at = Step - left;
                for (; at <= length; at += Step) path.Add(Vector2.Lerp(from, to, at / length));
                left = length - (at - Step);
            }
            if (path.Count < 2) path.Add(line[line.Count - 1]);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var edge = new Color(color.r * 0.16f, color.g * 0.12f, color.b * 0.12f, color.a);
            for (int i = 1; i < path.Count; i++) if (Shown(i)) Piece(mesh, i, thick * 0.5f + 1.8f, edge, 0f);
            for (int i = 1; i < path.Count; i++) if (Shown(i)) Piece(mesh, i, thick * 0.5f, i % 2 == 0 ? color : Color.Lerp(color, new Color(0f, 0f, 0f, color.a), 0.24f), thick * 0.35f);
        }

        private bool Shown(int i) => !broken || i % 4 < 2;

        /// <param name="twist">두 가닥이 비스듬히 꼬인 만큼 앞뒤를 어긋낸다.</param>
        private void Piece(VertexHelper mesh, int i, float half, Color ink, float twist)
        {
            Vector2 a = path[i - 1], b = path[i], along = (b - a).normalized, side = new Vector2(-along.y, along.x) * half;
            along *= twist;
            int at = mesh.currentVertCount;
            mesh.AddVert(a + side + along, ink, Vector2.zero);
            mesh.AddVert(b + side + along, ink, Vector2.zero);
            mesh.AddVert(b - side - along, ink, Vector2.zero);
            mesh.AddVert(a - side - along, ink, Vector2.zero);
            mesh.AddTriangle(at, at + 1, at + 2);
            mesh.AddTriangle(at, at + 2, at + 3);
        }
    }
}
