using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 칸(12.5cm)을 쌓아 입체 배경을 만드는 판. 그림 파일 없이 코드로만 무대를 짓는다.
    /// x 는 왼→오른쪽, y 는 위, z 는 카메라에서 멀어지는 쪽이다. 인물은 z 20~36 칸에 선다.
    /// </summary>
    public sealed class VoxelCanvas
    {
        public const float Voxel = 0.125f;

        /// <summary>z 0 이 놓이는 세계 좌표. 카메라 바로 앞이다.</summary>
        public const float FrontZ = -4.2f;

        public readonly int Width, Height, Depth;

        private readonly byte[] cells;
        private readonly List<Color> palette = new List<Color> { default };
        private readonly HashSet<byte> glowing = new HashSet<byte>();
        private readonly Dictionary<Color, byte> inks = new Dictionary<Color, byte>();
        private readonly System.Random dice;

        public readonly List<(Vector3 at, Color color, float intensity, float range)> Lights =
            new List<(Vector3, Color, float, float)>();

        public VoxelCanvas(int width, int height, int depth, int seed)
        {
            Width = width; Height = height; Depth = depth;
            cells = new byte[width * height * depth];
            dice = new System.Random(seed);     // 배경 모양일 뿐 게임 규칙이 아니다
        }

        // ─────────────── 색 ───────────────

        public byte Ink(int rgb)
        {
            return Ink(new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f), false);
        }

        /// <summary>스스로 빛나는 색. 세기 1 을 넘기면 번진다.</summary>
        public byte Glow(Color color, float strength) => Ink(color * strength, true);

        private byte Ink(Color color, bool glow)
        {
            if (inks.TryGetValue(color, out byte ink)) return ink;
            ink = (byte)palette.Count;
            palette.Add(color);
            inks[color] = ink;
            if (glow) glowing.Add(ink);
            return ink;
        }

        // ─────────────── 칸 ───────────────

        private int Index(int x, int y, int z) => (x * Height + y) * Depth + z;
        public bool Inside(int x, int y, int z) => x >= 0 && y >= 0 && z >= 0 && x < Width && y < Height && z < Depth;
        public byte Get(int x, int y, int z) => Inside(x, y, z) ? cells[Index(x, y, z)] : (byte)0;
        public void Set(int x, int y, int z, byte ink) { if (Inside(x, y, z)) cells[Index(x, y, z)] = ink; }
        public int Next(int max) => dice.Next(max);
        public int Range(int min, int max) => dice.Next(min, max);

        public Vector3 World(float x, float y, float z) => new Vector3((x - Width * 0.5f) * Voxel, y * Voxel, z * Voxel + FrontZ);

        public static int Hash(int x, int y, int z)
        {
            unchecked { int h = (x * 73856093) ^ (y * 19349663) ^ (z * 83492791); h ^= h >> 13; return h & 0x7fffffff; }
        }

        public void Box(int x0, int y0, int z0, int x1, int y1, int z1, byte ink)
        {
            for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++) Set(x, y, z, ink);
        }

        /// <summary>찌그러진 공. 잎·바위·연기에 쓴다. <paramref name="squash"/> 가 크면 납작하다.</summary>
        public void Blob(int cx, int cy, int cz, float r, byte a, byte b, float squash = 1.3f)
        {
            int ri = Mathf.CeilToInt(r);
            for (int x = cx - ri; x <= cx + ri; x++) for (int y = cy - ri; y <= cy + ri; y++) for (int z = cz - ri; z <= cz + ri; z++)
            {
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy) * squash + (z - cz) * (z - cz));
                if (d > r || (d > r - 1.4f && Hash(x, y, z) % 5 < 2) || Get(x, y, z) != 0) continue;
                Set(x, y, z, Hash(x, y, z) % 7 < 3 ? b : a);
            }
        }

        public void Light(float x, float y, float z, Color color, float intensity, float range)
        {
            Lights.Add((World(x, y, z), color, intensity, range));
        }

        // ─────────────── 메시 ───────────────

        private static readonly Vector3Int[] Faces = { Vector3Int.up, Vector3Int.right, Vector3Int.left, new Vector3Int(0, 0, -1) };

        /// <summary>
        /// 보이는 면만 메시로 만든다. 카메라가 늘 -z 쪽에 있으므로 뒷면과 밑면은 만들지 않는다.
        /// 면마다 색을 한 점씩 찍은 텍스처를 쓴다 — 칸 사이의 그늘이 살아야 쌓은 것으로 읽힌다.
        /// </summary>
        public Mesh BuildMesh(out Texture2D colors, out Color[] glowColors)
        {
            var vertices = new List<Vector3>(200000);
            var normals = new List<Vector3>(200000);
            var uvs = new List<Vector2>(200000);
            var shades = new List<Color32>(60000);
            var solid = new List<int>(300000);
            var glowTriangles = new Dictionary<byte, List<int>>();
            var faceOf = new List<int>(60000);

            for (int x = 0; x < Width; x++) for (int y = 0; y < Height; y++) for (int z = 0; z < Depth; z++)
            {
                byte ink = cells[Index(x, y, z)];
                if (ink == 0) continue;
                bool glow = glowing.Contains(ink);

                for (int f = 0; f < Faces.Length; f++)
                {
                    Vector3Int d = Faces[f];
                    if (Get(x + d.x, y + d.y, z + d.z) != 0) continue;

                    // u × v = d 가 되도록 잡으면 앞면이 바깥을 본다.
                    Vector3Int u = f == 0 ? new Vector3Int(0, 0, 1) : f == 1 ? Vector3Int.up : f == 2 ? new Vector3Int(0, 0, 1) : Vector3Int.up;
                    Vector3Int v = f == 0 ? Vector3Int.right : f == 1 ? new Vector3Int(0, 0, 1) : f == 2 ? Vector3Int.up : Vector3Int.right;
                    Vector3 corner = new Vector3(x + (d.x > 0 ? 1 : 0), y + (d.y > 0 ? 1 : 0), z);
                    int first = vertices.Count;
                    vertices.Add(corner * Voxel);
                    vertices.Add((corner + (Vector3)u) * Voxel);
                    vertices.Add((corner + (Vector3)u + (Vector3)v) * Voxel);
                    vertices.Add((corner + (Vector3)v) * Voxel);
                    for (int k = 0; k < 4; k++) normals.Add(d);

                    List<int> into = solid;
                    if (glow)
                    {
                        if (!glowTriangles.TryGetValue(ink, out into)) glowTriangles[ink] = into = new List<int>();
                        faceOf.Add(-1);
                    }
                    else
                    {
                        faceOf.Add(shades.Count);
                        shades.Add(Shade(ink, x, y, z, d));
                    }
                    into.Add(first); into.Add(first + 1); into.Add(first + 2);
                    into.Add(first); into.Add(first + 2); into.Add(first + 3);
                }
            }

            int side = 64;
            while (side * side < shades.Count) side *= 2;
            colors = new Texture2D(side, side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[side * side];
            shades.CopyTo(pixels);
            colors.SetPixels32(pixels);
            colors.Apply(false, true);
            for (int i = 0; i < faceOf.Count; i++)
            {
                Vector2 uv = faceOf[i] < 0 ? Vector2.zero : new Vector2((faceOf[i] % side + 0.5f) / side, (faceOf[i] / side + 0.5f) / side);
                for (int k = 0; k < 4; k++) uvs.Add(uv);
            }

            var mesh = new Mesh { name = "VoxelStage", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 1 + glowTriangles.Count;
            mesh.SetTriangles(solid, 0);
            glowColors = new Color[glowTriangles.Count];
            int sub = 1;
            foreach (KeyValuePair<byte, List<int>> pair in glowTriangles)
            {
                glowColors[sub - 1] = palette[pair.Key];
                mesh.SetTriangles(pair.Value, sub++);
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        private Color32 Shade(byte ink, int x, int y, int z, Vector3Int d)
        {
            float side = d.y > 0 ? 1f : d.x != 0 ? 0.86f : 0.76f;
            Vector3Int a = d.x != 0 ? Vector3Int.up : Vector3Int.right;
            Vector3Int b = d.z != 0 ? Vector3Int.up : new Vector3Int(0, 0, 1);
            int px = x + d.x, py = y + d.y, pz = z + d.z, near = 0;
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
            {
                if (i == 0 && j == 0) continue;
                if (Get(px + a.x * i + b.x * j, py + a.y * i + b.y * j, pz + a.z * i + b.z * j) != 0) near++;
            }
            float jitter = 1f + (Hash(x, y, z) % 11 - 5) * 0.011f;
            Color c = palette[ink] * (side * (1f - 0.06f * near) * jitter);
            c.a = 1f;
            return c;
        }
    }
}
