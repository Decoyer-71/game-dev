using System.Collections.Generic;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>땅에 닿는 자리의 옅은 그늘. 이것이 없으면 선 것들이 땅 위에 떠 보인다.</summary>
    internal static class ContactShade
    {
        private const int Size = 32;
        private static Material material;
        private static Mesh round;

        /// <summary>움직이는 것 하나의 발밑. 부모를 따라다닌다.</summary>
        public static Transform Under(Transform parent, float wide, float deep)
        {
            if (round == null) round = Quads(new[] { new Rect(-0.5f, -0.5f, 1f, 1f) }, 0f);
            GameObject made = PaintedSet.Piece(parent, "Shade", round, Ink());
            made.transform.localScale = new Vector3(wide, 1f, deep);
            Quiet(made);
            return made.transform;
        }

        /// <summary>서 있는 것들의 발밑을 한꺼번에.</summary>
        public static void Spread(Transform root, IReadOnlyList<Rect> soles)
        {
            if (soles.Count > 0) Quiet(PaintedSet.Piece(root, "Shades", Quads(soles, 0.012f), Ink()));
        }

        private static void Quiet(GameObject made)
        {
            var renderer = made.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static Mesh Quads(IReadOnlyList<Rect> places, float up)
        {
            int n = places.Count;
            var at = new Vector3[n * 4];
            var uv = new Vector2[n * 4];
            var triangles = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                Rect r = places[i];
                int v = i * 4, t = i * 6;
                at[v] = new Vector3(r.xMin, up, r.yMin); at[v + 1] = new Vector3(r.xMin, up, r.yMax); at[v + 2] = new Vector3(r.xMax, up, r.yMax); at[v + 3] = new Vector3(r.xMax, up, r.yMin);
                uv[v] = new Vector2(0, 0); uv[v + 1] = new Vector2(0, 1); uv[v + 2] = new Vector2(1, 1); uv[v + 3] = new Vector2(1, 0);
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2; triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = "shade", vertices = at, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material Ink()
        {
            if (material != null) return material;
            var soft = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "shade" };
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) / Size * 2f - 1f), dy = Mathf.Abs((y + 0.5f) / Size * 2f - 1f);
                    float edge = Mathf.Clamp01(1f - Mathf.Pow(Mathf.Pow(dx, 2.6f) + Mathf.Pow(dy, 2.6f), 1f / 2.6f));
                    soft.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, edge * 2.2f)));
                }
            soft.Apply();
            material = new Material(Resources.Load<Material>("Stage/Mote"));
            material.SetTexture("_BaseMap", soft);
            material.SetColor("_BaseColor", new Color(0.03f, 0.03f, 0.08f, 0.50f));
            return material;
        }
    }
}
