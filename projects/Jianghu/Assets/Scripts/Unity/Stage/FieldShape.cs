using System;
using System.Collections.Generic;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 마을에 세우는 그림의 입체 모양. <c>AgentScripts/fields/give_depth.py</c> 가 그림을 접고 부풀려 만든다.
    /// 그림 높이가 1 이고 발밑 한가운데가 원점이다. 정면에서 보면 그림과 똑같고, 비켜 보면 옆면과 지붕의 깊이가 드러난다.
    /// </summary>
    internal static class FieldShape
    {
        private const int Floats = 8;
        private static readonly Dictionary<string, Mesh> Made = new Dictionary<string, Mesh>();

        /// <summary>모양이 없는 그림이면 null — 그때는 판으로 세운다.</summary>
        public static Mesh Load(string picture)
        {
            if (Made.TryGetValue(picture, out Mesh mesh) && (mesh != null || ReferenceEquals(mesh, null))) return mesh;
            var file = Resources.Load<TextAsset>("Stage/Shapes/" + picture);
            return Made[picture] = file == null ? null : Read(picture, file.bytes);
        }

        private static Mesh Read(string name, byte[] raw)
        {
            int points = BitConverter.ToInt32(raw, 0), corners = BitConverter.ToInt32(raw, 4) * 3;
            var numbers = new float[points * Floats];
            var triangles = new int[corners];
            Buffer.BlockCopy(raw, 8, numbers, 0, numbers.Length * 4);
            Buffer.BlockCopy(raw, 8 + numbers.Length * 4, triangles, 0, corners * 4);
            Vector3[] at = new Vector3[points], normals = new Vector3[points];
            var uv = new Vector2[points];
            for (int i = 0, n = 0; i < points; i++, n += Floats)
            {
                at[i] = new Vector3(numbers[n], numbers[n + 1], numbers[n + 2]);
                uv[i] = new Vector2(numbers[n + 3], numbers[n + 4]);
                normals[i] = new Vector3(numbers[n + 5], numbers[n + 6], numbers[n + 7]);
            }
            var mesh = new Mesh { name = name, vertices = at, uv = uv, normals = normals, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>같은 그림을 여러 자리에 세운 것을 한 덩어리로 묶는다.</summary>
        public static Mesh Many(Mesh shape, IReadOnlyList<Vector3> feet, IReadOnlyList<bool> flips, float height)
        {
            var parts = new CombineInstance[feet.Count];
            for (int i = 0; i < parts.Length; i++)
                parts[i] = new CombineInstance { mesh = shape, transform = Matrix4x4.TRS(feet[i], Quaternion.identity, Scale(height, flips[i])) };
            var mesh = new Mesh { name = shape.name + " x" + parts.Length, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(parts);
            return mesh;
        }

        public static Vector3 Scale(float height, bool flip) => new Vector3(flip ? -height : height, height, height);
    }
}
