using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>무대에 놓는 물건들 — 나무·집·등·바위. 여러 무대가 함께 쓴다.</summary>
    internal static class VoxelProps
    {
        public static readonly Color Lamp = new Color(1f, 0.70f, 0.36f);

        /// <summary>판석 바닥. 군데군데 닳은 칸을 섞는다.</summary>
        public static void Tiles(this VoxelCanvas c, int z0, int z1, int size, byte a, byte b)
        {
            for (int x = 0; x < c.Width; x++) for (int z = z0; z < z1; z++)
            {
                bool even = (x / size + z / size) % 2 == 0;
                if (VoxelCanvas.Hash(x, 7, z) % 47 == 0) even = !even;
                c.Set(x, 0, z, even ? a : b);
            }
        }

        /// <summary>흙과 풀. 매끈하지 않은 얼룩으로 칠한다.</summary>
        public static void Earth(this VoxelCanvas c, int z0, int z1, byte soil, byte dark, byte grass)
        {
            for (int x = 0; x < c.Width; x++) for (int z = z0; z < z1; z++)
            {
                float n = Mathf.PerlinNoise(x * 0.045f + 3.1f, z * 0.06f + 8.7f);
                byte ink = n > 0.55f ? grass : VoxelCanvas.Hash(x, 3, z) % 9 == 0 ? dark : soil;
                c.Set(x, 0, z, ink);
                if (ink == grass && VoxelCanvas.Hash(x, 5, z) % 11 == 0 && (z < 14 || z > 44)) c.Set(x, 1, z, grass);
            }
        }

        public static void Pine(this VoxelCanvas c, int x, int y, int z, int height, byte trunk, byte a, byte b)
        {
            c.Box(x - 1, y, z - 1, x + 1, y + height * 2 / 3, z + 1, trunk);
            for (int layer = 0; layer < 4; layer++)
            {
                int ly = y + height * (2 + layer) / 6;
                float r = height * (0.34f - layer * 0.065f);
                int bend = VoxelCanvas.Hash(x, layer, z) % 5 - 2;
                c.Blob(x + bend, ly, z, r, a, b, 5.5f);
            }
        }

        public static void Tree(this VoxelCanvas c, int x, int y, int z, int height, float crown, byte trunk, byte a, byte b)
        {
            c.Box(x - 1, y, z - 1, x + 1, y + height, z + 1, trunk);
            c.Blob(x, y + height + (int)(crown * 0.5f), z, crown, a, b);
            c.Blob(x - (int)(crown * 0.8f), y + height, z - 2, crown * 0.66f, a, b);
            c.Blob(x + (int)(crown * 0.8f), y + height + 1, z + 3, crown * 0.7f, a, b);
        }

        public static void Rock(this VoxelCanvas c, int x, int y, int z, float r, byte a, byte b) => c.Blob(x, y, z, r, a, b, 1.7f);

        public static void StoneLantern(this VoxelCanvas c, int x, int y, int z, byte stone, byte glow, float light = 4.5f)
        {
            c.Box(x - 3, y, z - 3, x + 3, y + 2, z + 3, stone);
            c.Box(x - 1, y + 3, z - 1, x + 1, y + 8, z + 1, stone);
            c.Box(x - 3, y + 9, z - 3, x + 3, y + 10, z + 3, stone);
            c.Box(x - 2, y + 11, z - 2, x + 2, y + 13, z + 2, glow);
            c.Box(x - 4, y + 14, z - 4, x + 4, y + 15, z + 4, stone);
            c.Box(x - 1, y + 16, z - 1, x + 1, y + 17, z + 1, stone);
            c.Light(x, y + 12, z - 5, Lamp, light, 6.5f);
        }

        public static void PaperLantern(this VoxelCanvas c, int x, int top, int z, byte rope, byte cap, byte glow, float light = 4f)
        {
            c.Box(x, top - 4, z, x, top, z, rope);
            c.Box(x - 2, top - 5, z - 2, x + 2, top - 5, z + 2, cap);
            c.Box(x - 3, top - 10, z - 2, x + 3, top - 6, z + 2, glow);
            c.Box(x - 2, top - 10, z - 3, x + 2, top - 6, z + 3, glow);
            c.Box(x - 2, top - 11, z - 2, x + 2, top - 11, z + 2, cap);
            if (light > 0f) c.Light(x, top - 9, z - 6, Lamp, light, 7f);
        }

        /// <summary>기와집. 앞면(-z)에 문과 창이 있다.</summary>
        public static void House(this VoxelCanvas c, int x, int y, int z, int w, int h, int d,
            byte wall, byte post, byte roofA, byte roofB, byte window, bool lit = true)
        {
            c.Box(x, y, z, x + w, y + h, z + d, wall);
            for (int px = x; px <= x + w; px += Mathf.Max(8, w / 4)) c.Box(px, y, z - 1, px + 1, y + h, z - 1, post);
            c.Box(x, y + h - 1, z - 1, x + w, y + h, z - 1, post);
            c.Box(x, y, z - 1, x + w, y + 1, z - 1, post);

            int door = x + w / 2;
            c.Box(door - 4, y + 2, z - 1, door + 4, y + h - 4, z - 1, post);
            for (int side = -1; side <= 1; side += 2)
            {
                int cx = door + side * w / 3;
                c.Box(cx - 4, y + h / 2 - 2, z - 1, cx + 4, y + h - 5, z - 1, window);
                c.Box(cx, y + h / 2 - 2, z - 1, cx, y + h - 5, z - 1, post);
                c.Box(cx - 4, y + h * 2 / 3, z - 1, cx + 4, y + h * 2 / 3, z - 1, post);
                if (lit) c.Light(cx, y + h / 2 + 1, z - 7, Lamp, 2.6f, 5f);
            }
            c.Roof(x - 6, y + h + 1, z - 8, x + w + 6, z + d + 6, roofA, roofB);
        }

        /// <summary>처마 끝이 살짝 들린 기와지붕.</summary>
        public static void Roof(this VoxelCanvas c, int x0, int y, int z0, int x1, int z1, byte a, byte b)
        {
            int rows = Mathf.Min(x1 - x0, z1 - z0) / 3;
            for (int i = 0; i < rows; i++)
            {
                int inX = i * 3 / 2, inZ = i * 3 / 2;
                for (int x = x0 + inX; x <= x1 - inX; x++) for (int z = z0 + inZ; z <= z1 - inZ; z++)
                    c.Set(x, y + i, z, x % 4 == 0 ? b : a);
            }
            for (int k = 0; k < 4; k++)
            {
                c.Box(x0 + k, y + 1 + (3 - k), z0, x0 + k, y + 1 + (3 - k), z0 + 3, b);
                c.Box(x1 - k, y + 1 + (3 - k), z0, x1 - k, y + 1 + (3 - k), z0 + 3, b);
            }
        }

        public static void Palisade(this VoxelCanvas c, int x0, int x1, int y, int z, int height, byte wood, byte dark)
        {
            for (int x = x0; x <= x1; x += 4)
            {
                int h = height + VoxelCanvas.Hash(x, 1, z) % 5;
                c.Box(x, y, z, x + 2, y + h, z + 2, VoxelCanvas.Hash(x, 2, z) % 3 == 0 ? dark : wood);
                c.Set(x + 1, y + h + 1, z + 1, wood);
            }
            c.Box(x0, y + height / 2, z - 1, x1, y + height / 2 + 1, z - 1, dark);
        }

        public static void Campfire(this VoxelCanvas c, int x, int y, int z, byte wood, byte core, byte flame, float light = 9f)
        {
            c.Box(x - 5, y, z - 1, x + 5, y + 1, z + 1, wood);
            c.Box(x - 1, y, z - 5, x + 1, y + 1, z + 5, wood);
            c.Blob(x, y + 4, z, 3.4f, core, flame, 0.8f);
            c.Box(x, y + 7, z, x, y + 9, z, flame);
            c.Light(x, y + 8, z - 5, new Color(1f, 0.52f, 0.22f), light, 9f);
        }

        /// <summary>멀어질수록 높아지는 산줄기.</summary>
        public static void Ridge(this VoxelCanvas c, int z0, int z1, int baseHeight, int rise, float roughness, float offset, byte a, byte b)
        {
            for (int x = 0; x < c.Width; x++) for (int z = z0; z < z1; z++)
            {
                float n = Mathf.PerlinNoise(x * roughness + offset, z * roughness * 1.3f + offset * 2f);
                int h = baseHeight + (int)(rise * (z - z0) / (float)(z1 - z0) * (0.45f + n));
                for (int y = Mathf.Max(0, h - 6); y <= h && y < c.Height; y++) c.Set(x, y, z, VoxelCanvas.Hash(x, y, z) % 5 == 0 ? b : a);
            }
        }
    }
}
