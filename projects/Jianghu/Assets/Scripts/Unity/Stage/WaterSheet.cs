using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Jianghu.Unity.Stage
{
    /// <summary>그림 속의 물은 뒷그림과 같은 밝기를 따라간다. 싸움이 붙어 뒤가 가라앉으면 물도 함께 가라앉는다.</summary>
    internal sealed class FarWater : MonoBehaviour
    {
        private static readonly int Base = Shader.PropertyToID("_BaseColor"), Lit = Shader.PropertyToID("_EmissionColor"), Tint = Shader.PropertyToID("_Tint");
        private Material from, to;

        public void Follow(Material picture, Material water) { from = picture; to = water; LateUpdate(); }

        private void LateUpdate() { if (from != null) to.SetColor(Tint, from.GetColor(Base) * 0.8f + from.GetColor(Lit)); }
    }

    /// <summary>
    /// 물낯. 땅 그림에서 물로 남겨 둔 자리 위에 한 장을 펴고 <c>JianghuWater.shader</c> 로 흐르게 한다.
    /// 물가까지의 거리 · 물에 잠긴 것(배 · 바위 · 갈대)까지의 거리 · 흐르는 쪽을 한 장에 구워 셰이더에 넘긴다.
    /// 강과 개울 말고도 연못과 우물(<see cref="Basin"/>), 벼랑 사이의 폭포(<see cref="Fall"/>), 그림 속의 먼 물(<see cref="Behind"/>)을 같은 셰이더가 그린다.
    /// </summary>
    internal static class WaterSheet
    {
        private const string Wet = "물";

        /// <summary>1m 를 몇 칸으로 재는가. 둘레가 부드럽게 이어지는 만큼만 촘촘하다.</summary>
        public const int Fine = 16;

        private const float ShoreReach = 4f, ThingReach = 2f, Up = 0.015f;

        private static readonly int GroundMap = Shader.PropertyToID("_Ground"), LayMap = Shader.PropertyToID("_Lay"), Area = Shader.PropertyToID("_Area");
        private static readonly int Radius = Shader.PropertyToID("_Radius"), RainId = Shader.PropertyToID("_Rain");
        private static readonly int Picture = Shader.PropertyToID("_Picture"), Horizon = Shader.PropertyToID("_Horizon"), Moon = Shader.PropertyToID("_Moon");

        /// <summary>마을 땅의 물을 모두 편다. 물이 없는 땅이면 아무것도 하지 않는다.</summary>
        public static void Spread(Transform root, Field field, Texture2D ground, byte[] open, bool rain)
        {
            Basins(root, field, rain);
            int left = -GroundPainter.Side, near = -GroundPainter.South, wide = field.Width + GroundPainter.Side * 2, deep = field.Depth + GroundPainter.North + GroundPainter.South;
            var wet = new bool[wide * deep];
            bool any = false;
            for (int z = 0; z < deep; z++)
                for (int x = 0; x < wide; x++) any |= wet[z * wide + x] = field.GroundAt(x + left, z + near) == Wet;
            if (!any) return;

            See(root);
            Falls(root, field);
            Material water = Make(rain);
            water.SetTexture(GroundMap, ground);
            water.SetTexture(LayMap, Survey(field, open, wet, left, near, wide, deep));
            water.SetVector(Area, new Vector4(left, near, wide, deep));
            Quiet(PaintedSet.Piece(root, "Water", Flat(left, near, left + wide, near + deep, Up), water));
        }

        /// <summary>물은 이미 그려진 화면을 되비춘다. 눈이 그 화면을 남겨 두게 한다.</summary>
        private static void See(Transform root)
        {
            var stage = root.GetComponentInParent<WorldStage>();
            if (stage != null) stage.Eye.GetUniversalAdditionalCameraData().requiresColorOption = CameraOverrideOption.On;
        }

        private static Material Make(bool rain)
        {
            var made = new Material(Resources.Load<Material>("Stage/Water"));
            made.SetFloat(RainId, rain ? 1f : 0f);
            return made;
        }

        private static GameObject Quiet(GameObject made)
        {
            var view = made.GetComponent<MeshRenderer>();
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.lightProbeUsage = LightProbeUsage.Off;
            return made;
        }

        // ─────────────── 물길 재기 ───────────────

        private static Texture2D Survey(Field field, byte[] open, bool[] wet, int left, int near, int wide, int deep)
        {
            int w = wide * Fine, d = deep * Fine;
            float[] shore = new float[w * d], thing = new float[w * d];
            for (int i = 0; i < shore.Length; i++) { shore[i] = open[i] != 0 ? 1e6f : 0f; thing[i] = open[i] == 2 ? 0f : 1e6f; }
            foreach (FieldPiece piece in field.Pieces) Dip(piece, wet, thing, left, near, wide, deep, w, d);
            Spill(shore, w, d);
            Spill(thing, w, d);
            Vector2[] flow = Flow(wet, wide, deep);

            var lay = new Color32[w * d];
            for (int z = 0; z < d; z++)
                for (int x = 0; x < w; x++)
                {
                    int i = z * w + x;
                    if (shore[i] <= 0f) { lay[i] = new Color32(0, 0, 128, 128); continue; }
                    Vector2 run = Between(flow, wide, deep, (x + 0.5f) / Fine - 0.5f, (z + 0.5f) / Fine - 0.5f);
                    lay[i] = new Color32(Pack(shore[i] / Fine / ShoreReach), Pack(thing[i] / Fine / ThingReach), Pack(run.x * 0.5f + 0.5f), Pack(run.y * 0.5f + 0.5f));
                }
            var made = new Texture2D(w, d, TextureFormat.RGBA32, false, true) { name = "water lay", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            made.SetPixels32(lay);
            made.Apply(false, true);
            return made;
        }

        private static byte Pack(float share) => (byte)Mathf.RoundToInt(Mathf.Clamp01(share) * 255f);

        /// <summary>둘레의 자리에서 가장 가까운 거리. 앞뒤로 두 번 훑는다.</summary>
        private static void Spill(float[] far, int w, int d)
        {
            const float slant = 1.4142f;
            for (int z = 0; z < d; z++)
                for (int x = 0; x < w; x++)
                {
                    int i = z * w + x;
                    float best = far[i];
                    if (best <= 0f) continue;
                    if (x > 0) best = Mathf.Min(best, far[i - 1] + 1f);
                    if (z > 0)
                    {
                        best = Mathf.Min(best, far[i - w] + 1f);
                        if (x > 0) best = Mathf.Min(best, far[i - w - 1] + slant);
                        if (x < w - 1) best = Mathf.Min(best, far[i - w + 1] + slant);
                    }
                    far[i] = best;
                }
            for (int z = d - 1; z >= 0; z--)
                for (int x = w - 1; x >= 0; x--)
                {
                    int i = z * w + x;
                    float best = far[i];
                    if (best <= 0f) continue;
                    if (x < w - 1) best = Mathf.Min(best, far[i + 1] + 1f);
                    if (z < d - 1)
                    {
                        best = Mathf.Min(best, far[i + w] + 1f);
                        if (x > 0) best = Mathf.Min(best, far[i + w - 1] + slant);
                        if (x < w - 1) best = Mathf.Min(best, far[i + w + 1] + slant);
                    }
                    far[i] = best;
                }
        }

        /// <summary>물에 선 것이 물낯과 만나는 금을 찍는다. 모양을 물 높이에서 자른 자리다.</summary>
        private static void Dip(FieldPiece piece, bool[] wet, float[] thing, int left, int near, int wide, int deep, int w, int d)
        {
            const float line = 0.12f;
            int cx = Mathf.FloorToInt((float)piece.At.X) - left, cz = Mathf.FloorToInt((float)piece.At.Z) - near, around = Mathf.CeilToInt((float)piece.Height);
            bool beside = false;
            for (int z = Mathf.Max(0, cz - 1); z <= Mathf.Min(deep - 1, cz + around) && !beside; z++)
                for (int x = Mathf.Max(0, cx - around); x <= Mathf.Min(wide - 1, cx + around) && !beside; x++) beside = wet[z * wide + x];
            Mesh shape = beside ? FieldShape.Load(piece.Picture) : null;
            if (shape == null) return;
            Vector3[] at = shape.vertices;
            int[] corners = shape.triangles;
            Vector3 scale = FieldShape.Scale((float)piece.Height, piece.Flip), from = new Vector3((float)piece.At.X - left, 0f, (float)piece.At.Z - near);
            for (int i = 0; i < at.Length; i++) at[i] = Vector3.Scale(at[i], scale) + from;
            for (int i = 0; i < corners.Length; i += 3)
            {
                Vector3 a = at[corners[i]], b = at[corners[i + 1]], c = at[corners[i + 2]];
                Vector3? first = null;
                Cross(a, b, ref first); Cross(b, c, ref first); Cross(c, a, ref first);
            }

            void Cross(Vector3 from1, Vector3 to, ref Vector3? first)
            {
                if (from1.y > line == to.y > line) return;
                Vector3 cut = Vector3.Lerp(from1, to, (line - from1.y) / (to.y - from1.y));
                if (first == null) { first = cut; return; }
                Vector3 start = first.Value;
                int count = Mathf.CeilToInt(Vector3.Distance(start, cut) * Fine) + 1;
                for (int k = 0; k <= count; k++)
                {
                    Vector3 dot = Vector3.Lerp(start, cut, k / (float)count) * Fine;
                    int x = (int)dot.x, z = (int)dot.z;
                    if (x >= 0 && z >= 0 && x < w && z < d) thing[z * w + x] = 0f;
                }
            }
        }

        /// <summary>칸마다 흐르는 쪽과 빠르기(m/초). 이어진 물마다 위쪽 끝(남북으로 길면 북쪽, 동서로 길면 서쪽)에서 멀어지는 쪽으로 흐른다.</summary>
        private static Vector2[] Flow(bool[] wet, int wide, int deep)
        {
            int size = wide * deep;
            var far = new int[size];
            var flow = new Vector2[size];
            var seen = new bool[size];
            for (int i = 0; i < size; i++) far[i] = -1;
            for (int start = 0; start < size; start++)
            {
                if (!wet[start] || seen[start]) continue;
                var pool = new List<int> { start };
                seen[start] = true;
                int west = wide, east = 0, south = deep, north = 0;
                for (int i = 0; i < pool.Count; i++)
                {
                    int x = pool[i] % wide, z = pool[i] / wide;
                    west = Mathf.Min(west, x); east = Mathf.Max(east, x); south = Mathf.Min(south, z); north = Mathf.Max(north, z);
                    foreach (int next in Beside(x, z, wide, deep)) if (wet[next] && !seen[next]) { seen[next] = true; pool.Add(next); }
                }
                bool falls = north - south > east - west;
                var line = new Queue<int>();
                foreach (int i in pool) if (falls ? i / wide == north : i % wide == west) { far[i] = 0; line.Enqueue(i); }
                while (line.Count > 0)
                {
                    int i = line.Dequeue();
                    foreach (int next in Beside(i % wide, i / wide, wide, deep)) if (wet[next] && far[next] < 0) { far[next] = far[i] + 1; line.Enqueue(next); }
                }
                float speed = Mathf.Lerp(0.62f, 0.26f, Mathf.InverseLerp(3f, 9f, pool.Count / (float)Mathf.Max(1, Mathf.Max(east - west, north - south) + 1)));
                foreach (int i in pool)
                {
                    int x = i % wide, z = i / wide;
                    var way = new Vector2(Step(far, wet, i, x > 0 ? i - 1 : i, x < wide - 1 ? i + 1 : i), Step(far, wet, i, z > 0 ? i - wide : i, z < deep - 1 ? i + wide : i));
                    flow[i] = (way.sqrMagnitude > 0f ? way.normalized : falls ? Vector2.down : Vector2.right) * speed;
                }
            }
            // 뭍 칸에도 이웃의 흐름을 번지게 해 물가에서 갑자기 멎지 않게 한다
            for (int turn = 0; turn < 4; turn++)
            {
                var soft = new Vector2[size];
                for (int i = 0; i < size; i++)
                {
                    Vector2 sum = flow[i];
                    int count = flow[i] == Vector2.zero ? 0 : 1;
                    foreach (int next in Beside(i % wide, i / wide, wide, deep)) if (flow[next] != Vector2.zero) { sum += flow[next]; count++; }
                    soft[i] = count == 0 ? Vector2.zero : sum / count;
                }
                flow = soft;
            }
            return flow;
        }

        private static float Step(int[] far, bool[] wet, int here, int back, int ahead) => (wet[ahead] ? far[ahead] : far[here]) - (wet[back] ? far[back] : far[here]);

        private static IEnumerable<int> Beside(int x, int z, int wide, int deep)
        {
            if (x > 0) yield return z * wide + x - 1;
            if (x < wide - 1) yield return z * wide + x + 1;
            if (z > 0) yield return (z - 1) * wide + x;
            if (z < deep - 1) yield return (z + 1) * wide + x;
        }

        private static Vector2 Between(Vector2[] flow, int wide, int deep, float x, float z)
        {
            int ix = Mathf.Clamp(Mathf.FloorToInt(x), 0, wide - 2), iz = Mathf.Clamp(Mathf.FloorToInt(z), 0, deep - 2);
            float tx = Mathf.Clamp01(x - ix), tz = Mathf.Clamp01(z - iz);
            return Vector2.Lerp(Vector2.Lerp(flow[iz * wide + ix], flow[iz * wide + ix + 1], tx), Vector2.Lerp(flow[(iz + 1) * wide + ix], flow[(iz + 1) * wide + ix + 1], tx), tz);
        }

        private static Mesh Flat(float left, float near, float right, float far, float up) => Quad(new Vector3(left, up, near), new Vector3(left, up, far), new Vector3(right, up, far), new Vector3(right, up, near));

        private static Mesh Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var mesh = new Mesh { name = "water", vertices = new[] { a, b, c, d }, uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
            mesh.RecalculateBounds();
            return mesh;
        }

        // ─────────────── 연못과 우물 ───────────────

        /// <summary>그림 이름 → 물낯의 높이 · 가운데의 깊이 · 반지름(키 1 에 대한 비). 모양 파일에서 잰 값이다.</summary>
        private static readonly Dictionary<string, Vector3> Bowls = new Dictionary<string, Vector3>
        {
            { "pond", new Vector3(0.169f, 0.793f, 0.632f) }, { "well", new Vector3(0.212f, 0.400f, 0.400f) },
        };

        private static void Basins(Transform root, Field field, bool rain)
        {
            foreach (FieldPiece piece in field.Pieces)
            {
                if (!Bowls.TryGetValue(piece.Picture, out Vector3 bowl) || FieldShape.Load(piece.Picture) == null) continue;
                See(root);
                float tall = (float)piece.Height, half = bowl.z * tall;
                Material water = Make(rain);
                water.SetFloat(Radius, half);
                float x = (float)piece.At.X, z = (float)piece.At.Z + bowl.y * tall;
                Quiet(PaintedSet.Piece(root, "Water " + piece.Picture, Flat(x - half, z - half, x + half, z + half, bowl.x * tall), water));
            }
        }

        // ─────────────── 폭포 ───────────────

        /// <summary>물 바로 위에 벼랑 둘이 나란히 서 있으면 그 사이로 물이 떨어진다.</summary>
        private static void Falls(Transform root, Field field)
        {
            foreach (FieldPiece a in field.Pieces)
                foreach (FieldPiece b in field.Pieces)
                {
                    if (!a.Picture.StartsWith("cliff") || !b.Picture.StartsWith("cliff")) continue;
                    double gap = b.At.X - a.At.X;
                    if (gap < 4.0 || gap > 14.0 || System.Math.Abs(a.At.Z - b.At.Z) > 1.0) continue;
                    float x = (float)(a.At.X + b.At.X) * 0.5f, z = (float)System.Math.Min(a.At.Z, b.At.Z);
                    if (field.GroundAt((int)x, (int)z - 1) != Wet) continue;
                    Fall(root, new Vector3(x, 0f, z - 0.12f), 3.4f, (float)System.Math.Min(a.Height, b.Height) * 0.93f);
                }
        }

        private static void Fall(Transform root, Vector3 foot, float wide, float tall)
        {
            var water = new Material(Resources.Load<Material>("Stage/Water"));
            water.EnableKeyword("_FALL_ON");
            water.SetVector(Area, new Vector4(0f, 0f, wide, tall));
            float half = wide * 0.5f;
            Quiet(PaintedSet.Piece(root, "Fall", Quad(foot + new Vector3(-half, 0f), foot + new Vector3(-half * 0.8f, tall, 0.5f), foot + new Vector3(half * 0.8f, tall, 0.5f), foot + new Vector3(half, 0f)), water));
        }

        // ─────────────── 그림 속의 먼 물 ───────────────

        /// <summary>뒷그림에 물이 그려진 무대. 물이 끝나는 높이(0~1) · 빛이 부서지는 가로 자리 · 빛의 세기 · 물 위에 배가 그려져 있는가.</summary>
        private static readonly Dictionary<string, (float horizon, float light, float power, bool boats)> Painted = new Dictionary<string, (float, float, float, bool)>
        {
            { "나루", (0.254f, 0.38f, 1.0f, false) }, { "배", (0.449f, 0.50f, 0.6f, false) }, { "부두", (0.424f, 0.50f, 0.35f, true) },
            { "수채", (0.232f, 0.50f, 0.4f, true) }, { "찻방", (0.310f, 0.50f, 0.6f, false) },
        };

        /// <summary>무대 뒤 그림에 그려진 강을 살아 있는 물로 덮는다. 산과 달이 그 위에 비치고 그 아래로 빛의 길이 난다. 물이 없는 그림이면 아무것도 하지 않는다.</summary>
        /// <param name="place">무대 이름. '부두_밤' 처럼 갈래가 붙었으면 앞의 것으로 본다.</param>
        public static void Behind(Transform root, string place)
        {
            if (!Painted.TryGetValue(place.Split('_')[0], out var look)) return;
            Transform backdrop = root.Find("far");
            if (backdrop == null) return;
            Material own = backdrop.GetComponent<MeshRenderer>().sharedMaterial;
            var water = new Material(Resources.Load<Material>("Stage/Water"));
            water.EnableKeyword("_PAINTED_ON");
            water.SetTexture(Picture, own.GetTexture("_BaseMap"));
            water.SetFloat(Horizon, look.horizon);
            water.SetVector(Moon, new Vector4(look.light, look.power, look.boats ? 1f : 0f, 0f));
            GameObject sheet = Quiet(PaintedSet.Piece(backdrop, "Water", backdrop.GetComponent<MeshFilter>().sharedMesh, water));
            sheet.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            sheet.AddComponent<FarWater>().Follow(own, water);
        }
    }
}
