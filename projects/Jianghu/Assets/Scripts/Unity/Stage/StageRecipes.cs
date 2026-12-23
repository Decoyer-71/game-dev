using System;
using System.Collections.Generic;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    public enum StageWeather { Clear, Rain, Petals, Embers, Fireflies }

    /// <summary>빛과 공기. 같은 무대도 이것으로 낮이 되고 밤이 된다.</summary>
    public sealed class StageMood
    {
        public Color Sun = new Color(1f, 0.96f, 0.88f);
        public float SunPower = 1.5f;
        public Vector3 SunAngle = new Vector3(46f, 28f, 0f);
        public Color Fill = new Color(0.62f, 0.74f, 1f);
        public float FillPower = 0.7f;
        public Color Sky = new Color(0.52f, 0.60f, 0.74f);
        public Color Ground = new Color(0.26f, 0.25f, 0.24f);
        public Color Haze = new Color(0.66f, 0.75f, 0.86f);
        public float HazeStart = 11f, HazeEnd = 34f;
        public float Exposure = 0.35f;
        public StageWeather Weather = StageWeather.Clear;

        public static StageMood Day() => new StageMood();

        public static StageMood Dusk() => new StageMood
        {
            Sun = new Color(1f, 0.66f, 0.42f), SunPower = 1.35f, SunAngle = new Vector3(22f, 42f, 0f),
            Fill = new Color(0.46f, 0.52f, 0.86f), FillPower = 0.7f,
            Sky = new Color(0.44f, 0.40f, 0.56f), Ground = new Color(0.22f, 0.18f, 0.20f),
            Haze = new Color(0.82f, 0.50f, 0.40f), Exposure = 0.4f,
        };

        public static StageMood Night() => new StageMood
        {
            Sun = new Color(0.70f, 0.78f, 1f), SunPower = 0.95f, SunAngle = new Vector3(48f, -30f, 0f),
            Fill = new Color(0.52f, 0.56f, 0.80f), FillPower = 0.5f,
            Sky = new Color(0.33f, 0.36f, 0.48f), Ground = new Color(0.17f, 0.16f, 0.20f),
            Haze = new Color(0.13f, 0.16f, 0.26f), Exposure = 0.65f,
        };
    }

    /// <summary>무대 하나 — 쌓은 칸과 공기.</summary>
    public sealed class StageSet
    {
        public VoxelCanvas Canvas;
        public StageMood Mood;
    }

    /// <summary>
    /// 이름으로 무대를 짓는다. 이야기 파일의 <c>배경:</c> 이 이 이름을 부른다.
    /// 새 무대는 <see cref="All"/> 에 한 항목을 더한다.
    /// </summary>
    public static class StageRecipes
    {
        private const int W = 190, H = 72, D = 128;

        private static readonly Dictionary<string, Func<StageSet>> All = new Dictionary<string, Func<StageSet>>
        {
            { "마을", Village }, { "객잔", Inn }, { "사당", Shrine }, { "암자", Hermitage },
            { "산길", MountainPath }, { "산채", BanditFort }, { "나루", Ferry },
        };

        public static IEnumerable<string> Names => All.Keys;

        public static StageSet Build(string name)
        {
            if (All.TryGetValue(name, out Func<StageSet> recipe)) return recipe();
            Debug.LogWarning("[Stage] '" + name + "' 무대가 없다. 산길로 대신한다.");
            return MountainPath();
        }

        private static VoxelCanvas NewCanvas(int seed) => new VoxelCanvas(W, H, D, seed);

        private static byte LampGlow(VoxelCanvas c) => c.Glow(new Color(1f, 0.46f, 0.15f), 2.6f);
        private static byte WindowGlow(VoxelCanvas c) => c.Glow(new Color(1f, 0.58f, 0.27f), 1.5f);

        private static StageSet Village()
        {
            VoxelCanvas c = NewCanvas(11);
            byte stone = c.Ink(0x9C9486), stone2 = c.Ink(0x7F7A70), soil = c.Ink(0x8A7355), grass = c.Ink(0x5E7D45);
            byte wall = c.Ink(0xD9CDB4), post = c.Ink(0x5A3825), roof = c.Ink(0x3D4656), roof2 = c.Ink(0x56617A);
            byte trunk = c.Ink(0x5C4230), leaf = c.Ink(0xE79AB0), leaf2 = c.Ink(0xF6C6D2), red = c.Ink(0xA8322A), cloth = c.Ink(0x3F6E8C);
            byte window = WindowGlow(c), lamp = LampGlow(c);

            c.Tiles(0, 50, 9, stone, stone2);
            c.Earth(50, D, soil, stone2, grass);
            c.House(8, 1, 60, 48, 20, 26, wall, post, roof, roof2, window);
            c.House(72, 1, 70, 56, 24, 28, wall, post, roof, roof2, window);
            c.House(142, 1, 58, 40, 18, 24, wall, post, roof, roof2, window);
            c.Ridge(108, D, 10, 34, 0.03f, 4f, c.Ink(0x6E8F7C), c.Ink(0x5D7F70));

            // 장터 좌판
            c.Box(16, 1, 44, 44, 6, 50, post); c.Box(14, 18, 42, 46, 19, 52, red);
            c.Box(15, 7, 43, 15, 18, 43, post); c.Box(45, 7, 43, 45, 18, 43, post);
            for (int i = 0; i < 6; i++) c.Blob(19 + i * 4, 8, 46, 1.9f, i % 2 == 0 ? c.Ink(0xD8722E) : c.Ink(0x8FAF3C), leaf2);
            c.Box(150, 1, 42, 172, 6, 48, post); c.Box(148, 17, 40, 174, 18, 50, cloth);
            c.Box(149, 7, 41, 149, 17, 41, post); c.Box(173, 7, 41, 173, 17, 41, post);

            c.Tree(60, 1, 56, 18, 11f, trunk, leaf, leaf2);
            c.Tree(178, 1, 20, 22, 12f, trunk, leaf, leaf2);
            c.PaperLantern(78, 24, 58, post, red, lamp); c.PaperLantern(122, 24, 58, post, red, lamp);
            c.StoneLantern(6, 1, 16, stone2, lamp);
            StageMood mood = StageMood.Day(); mood.Weather = StageWeather.Petals;
            return new StageSet { Canvas = c, Mood = mood };
        }

        private static StageSet Inn()
        {
            VoxelCanvas c = NewCanvas(12);
            byte plank = c.Ink(0x7A5233), plank2 = c.Ink(0x674327), wall = c.Ink(0xB89C74), post = c.Ink(0x43291B), red = c.Ink(0x9A2C24);
            byte window = c.Glow(new Color(0.56f, 0.68f, 1f), 1.0f), lamp = LampGlow(c), jar = c.Ink(0x4A3A34), jar2 = c.Ink(0x7C5238);
            for (int x = 0; x < W; x++) for (int z = 0; z < 84; z++) c.Set(x, 0, z, z % 6 == 0 ? post : (x / 26 + z / 6) % 2 == 0 ? plank : plank2);
            c.Box(0, 1, 84, W - 1, 58, 88, wall);
            c.Box(0, 1, 83, W - 1, 9, 83, plank2);
            c.Box(0, 50, 80, W - 1, 53, 86, post);
            for (int x = 4; x < W; x += 36) c.Box(x, 1, 80, x + 3, 58, 83, post);
            for (int x = 14; x < W - 20; x += 36)
            {
                c.Box(x, 20, 83, x + 20, 40, 83, window);
                for (int k = 0; k <= 20; k += 5) c.Box(x + k, 20, 82, x + k, 40, 82, post);
                for (int k = 20; k <= 40; k += 5) c.Box(x, k, 82, x + 20, k, 82, post);
            }
            // 술독 선반
            c.Box(66, 1, 74, 122, 12, 80, post); c.Box(64, 13, 72, 124, 14, 81, plank);
            for (int i = 0; i < 8; i++) c.Blob(70 + i * 7, 18, 77, 3.1f, i % 3 == 0 ? jar2 : jar, red, 0.9f);
            // 탁자
            foreach (int x in new[] { 14, 146 })
            {
                c.Box(x, 7, 44, x + 28, 8, 60, plank); c.Box(x + 12, 1, 50, x + 15, 6, 53, post);
                c.Box(x - 7, 1, 48, x - 3, 4, 55, plank2); c.Box(x + 32, 1, 48, x + 36, 4, 55, plank2);
                c.Blob(x + 8, 11, 52, 2.2f, jar, jar2); c.Box(x + 18, 9, 50, x + 21, 9, 53, wall);
            }
            foreach (int x in new[] { 32, 94, 156 }) c.PaperLantern(x, 50, 62, post, red, lamp, 6f);
            StageMood mood = StageMood.Night();
            mood.Sun = new Color(1f, 0.84f, 0.66f); mood.SunPower = 0.7f; mood.Fill = new Color(1f, 0.76f, 0.54f); mood.FillPower = 0.7f;
            mood.Sky = new Color(0.62f, 0.52f, 0.44f); mood.Ground = new Color(0.34f, 0.27f, 0.22f); mood.Exposure = 1.0f;
            mood.Haze = new Color(0.20f, 0.12f, 0.09f);
            return new StageSet { Canvas = c, Mood = mood };
        }

        private static StageSet Shrine()
        {
            VoxelCanvas c = NewCanvas(13);
            byte stone = c.Ink(0x6D7480), stone2 = c.Ink(0x596069), moss = c.Ink(0x4C6350), post = c.Ink(0x4A332B), red = c.Ink(0x74332E);
            byte roof = c.Ink(0x323B4A), roof2 = c.Ink(0x465266), wall = c.Ink(0x857F78), gold = c.Ink(0x9C8344), lamp = LampGlow(c);
            c.Tiles(0, 60, 8, stone, stone2);
            c.Earth(60, D, stone2, moss, moss);
            for (int i = 0; i < 260; i++) c.Set(c.Next(W), 1, c.Range(40, 60), moss);
            c.Box(34, 1, 60, 156, 4, 108, stone2); c.Box(38, 1, 56, 152, 2, 60, stone);
            c.Box(42, 5, 100, 148, 34, 104, wall);
            foreach (int x in new[] { 44, 74, 112, 142 }) { c.Box(x, 5, 64, x + 4, 34, 68, red); c.Box(x - 1, 32, 63, x + 5, 34, 69, gold); }
            c.Box(40, 35, 62, 152, 38, 70, post);
            // 부서진 불상
            c.Box(84, 5, 88, 106, 11, 98, stone); c.Blob(95, 18, 93, 8f, gold, moss, 1f); c.Blob(95, 28, 92, 4.4f, gold, stone, 1f);
            c.Roof(26, 39, 54, 164, 116, roof, roof2);
            // 뚫린 지붕 — 비가 새는 자리
            for (int x = 108; x < 134; x++) for (int z = 54; z < 84; z++) for (int y = 39; y < 62; y++)
                if (VoxelCanvas.Hash(x / 3, y, z / 3) % 7 > 1) c.Set(x, y, z, 0);
            c.Rock(20, 2, 48, 6f, stone, moss); c.Rock(170, 2, 40, 8f, stone2, moss); c.Rock(120, 2, 52, 3.4f, stone2, stone);
            c.Pine(10, 1, 70, 50, post, c.Ink(0x24403A), c.Ink(0x305248)); c.Pine(180, 1, 78, 56, post, c.Ink(0x24403A), c.Ink(0x305248));
            c.StoneLantern(58, 1, 50, stone, lamp, 6f);
            StageMood mood = StageMood.Night(); mood.Weather = StageWeather.Rain;
            return new StageSet { Canvas = c, Mood = mood };
        }

        private static StageSet Hermitage()
        {
            VoxelCanvas c = NewCanvas(14);
            byte soil = c.Ink(0xA28C68), dark = c.Ink(0x8B7655), grass = c.Ink(0x7B9A55), stone = c.Ink(0x8E9194), wall = c.Ink(0xCDBE9E), post = c.Ink(0x6A4530);
            byte roof = c.Ink(0x8C7A4C), roof2 = c.Ink(0xA5925E), trunk = c.Ink(0x5C4230), leaf = c.Ink(0xD8843A), leaf2 = c.Ink(0xE9AF4A), lamp = LampGlow(c), cloud = c.Ink(0xF0F2F4);
            c.Earth(0, 86, soil, dark, grass);
            for (int z = 0; z < 60; z += 7) c.Box(88 + VoxelCanvas.Hash(z, 0, 0) % 5, 1, z, 98 + VoxelCanvas.Hash(z, 1, 0) % 5, 1, z + 4, stone);
            c.House(64, 1, 64, 62, 20, 22, wall, post, roof, roof2, WindowGlow(c));
            for (int x = 0; x < W; x++) for (int z = 88; z < D; z++) if (Mathf.PerlinNoise(x * 0.06f, z * 0.08f) > 0.36f) c.Box(x, 0, z, x, 1 + (int)(Mathf.PerlinNoise(x * 0.09f + 5, z * 0.09f) * 9f), z, cloud);
            c.Tree(30, 1, 58, 22, 14f, trunk, leaf, leaf2); c.Tree(164, 1, 52, 20, 12f, trunk, leaf, leaf2);
            // 장작더미와 종
            for (int row = 0; row < 4; row++) for (int i = 0; i < 6 - row; i++) c.Box(136 + i * 4 + row * 2, 1 + row * 3, 50, 138 + i * 4 + row * 2, 3 + row * 3, 58, VoxelCanvas.Hash(i, row, 0) % 2 == 0 ? trunk : post);
            c.Box(46, 1, 46, 47, 18, 47, post); c.Box(58, 1, 46, 59, 18, 47, post); c.Box(44, 18, 45, 61, 20, 48, post); c.Blob(52, 12, 46, 4f, c.Ink(0x6F7F5A), c.Ink(0x8A9A6A), 0.7f);
            c.StoneLantern(118, 1, 44, stone, lamp, 2.5f);
            c.Ridge(112, D, 6, 48, 0.04f, 9f, c.Ink(0x86A2AE), c.Ink(0x7893A2));
            StageMood mood = StageMood.Day(); mood.SunAngle = new Vector3(36f, -34f, 0f); mood.Haze = new Color(0.86f, 0.88f, 0.90f); mood.HazeStart = 10f; mood.HazeEnd = 27f;
            mood.Weather = StageWeather.Petals;
            return new StageSet { Canvas = c, Mood = mood };
        }

        private static StageSet MountainPath()
        {
            VoxelCanvas c = NewCanvas(15);
            byte soil = c.Ink(0x6E5F4B), dark = c.Ink(0x5A4E3F), grass = c.Ink(0x47603F), stone = c.Ink(0x6F7378), stone2 = c.Ink(0x575C62);
            byte trunk = c.Ink(0x3E2E26), leaf = c.Ink(0x23423A), leaf2 = c.Ink(0x2F564A), lamp = LampGlow(c), wood = c.Ink(0x5C4029);
            c.Earth(0, 64, soil, dark, grass);
            c.Ridge(58, D, 1, 40, 0.035f, 2f, grass, c.Ink(0x3C5237));
            foreach (int[] p in new[] { new[] { 12, 56, 44 }, new[] { 34, 74, 52 }, new[] { 58, 62, 40 }, new[] { 84, 84, 50 }, new[] { 112, 70, 46 }, new[] { 138, 60, 42 }, new[] { 160, 78, 54 }, new[] { 180, 58, 48 }, new[] { 4, 24, 46 }, new[] { 186, 22, 50 } })
                c.Pine(p[0], 1 + Mathf.Max(0, p[1] - 58) / 3, p[1], p[2], trunk, leaf, leaf2);
            c.Rock(46, 3, 50, 8f, stone, stone2); c.Rock(56, 2, 46, 4.5f, stone2, stone); c.Rock(150, 3, 46, 7f, stone, grass); c.Rock(18, 1, 10, 5f, stone2, grass);
            c.Box(104, 1, 48, 106, 20, 50, wood); c.Box(92, 13, 47, 118, 18, 47, wood);   // 이정표
            c.Box(124, 1, 52, 125, 13, 53, wood); c.Box(123, 14, 51, 126, 17, 54, lamp); c.Light(125, 16, 47, VoxelProps.Lamp, 5f, 7f);
            StageMood mood = StageMood.Dusk(); mood.Haze = new Color(0.52f, 0.40f, 0.44f); mood.Weather = StageWeather.Fireflies;
            return new StageSet { Canvas = c, Mood = mood };
        }

        private static StageSet BanditFort()
        {
            VoxelCanvas c = NewCanvas(16);
            byte soil = c.Ink(0x6B5644), dark = c.Ink(0x574536), grass = c.Ink(0x4B5538), wood = c.Ink(0x6B452B), wood2 = c.Ink(0x51331F), red = c.Ink(0x8E2C24), hide = c.Ink(0x9A7B55);
            byte core = c.Glow(new Color(1f, 0.62f, 0.22f), 3f), flame = c.Glow(new Color(1f, 0.26f, 0.06f), 2.6f), lamp = LampGlow(c);
            c.Earth(0, 80, soil, dark, grass);
            c.Palisade(0, W - 1, 1, 78, 24, wood, wood2);
            // 정문과 망루
            c.Box(78, 1, 74, 82, 36, 78, wood2); c.Box(108, 1, 74, 112, 36, 78, wood2); c.Box(74, 33, 73, 116, 38, 79, wood); c.Box(84, 24, 73, 106, 32, 73, red);
            c.Blob(95, 28, 72, 3.6f, hide, c.Ink(0xD8D0C0), 1f);
            foreach (int x in new[] { 20, 150 })
            {
                foreach (int k in new[] { 0, 18 }) { c.Box(x + k, 1, 66, x + k + 2, 40, 68, wood2); c.Box(x + k, 1, 82, x + k + 2, 40, 84, wood2); }
                c.Box(x - 3, 38, 62, x + 23, 40, 87, wood); c.Box(x - 3, 41, 62, x + 23, 45, 62, wood2); c.Roof(x - 6, 56, 58, x + 26, 91, hide, wood);
                foreach (int k in new[] { 0, 18 }) c.Box(x + k, 41, 64, x + k + 1, 56, 65, wood2);
                c.PaperLantern(x + 10, 55, 60, wood2, red, lamp, 4f);
            }
            c.Campfire(95, 1, 52, wood2, core, flame, 11f);
            foreach (int x in new[] { 52, 136 }) { c.Box(x, 1, 54, x + 1, 18, 55, wood2); c.Blob(x, 21, 54, 2.6f, core, flame); c.Light(x, 22, 49, new Color(1f, 0.5f, 0.2f), 6f, 7f); }
            // 통과 무기 거치대
            for (int i = 0; i < 4; i++) c.Box(164 + i * 6, 1, 44 + i % 2 * 4, 168 + i * 6, 7, 48 + i % 2 * 4, i % 2 == 0 ? wood : hide);
            c.Box(8, 9, 48, 34, 10, 49, wood); for (int i = 0; i < 6; i++) c.Box(10 + i * 4, 1, 50, 10 + i * 4, 20, 50, i % 2 == 0 ? wood2 : c.Ink(0x9AA4AE));
            c.Ridge(100, D, 18, 50, 0.04f, 6f, c.Ink(0x2D3C3A), c.Ink(0x25322F));
            StageMood mood = StageMood.Night(); mood.Haze = new Color(0.20f, 0.13f, 0.18f); mood.Weather = StageWeather.Embers;
            return new StageSet { Canvas = c, Mood = mood };
        }

        private static StageSet Ferry()
        {
            VoxelCanvas c = NewCanvas(17);
            byte water = c.Ink(0x3A5C74), water2 = c.Ink(0x4C728A), plank = c.Ink(0x7C6248), plank2 = c.Ink(0x675039), post = c.Ink(0x463528), reed = c.Ink(0x8A8A55), reed2 = c.Ink(0x6F7446);
            byte stone = c.Ink(0x707880), lamp = LampGlow(c), hull = c.Ink(0x4E3524), sail = c.Ink(0xB9A88A);
            for (int x = 0; x < W; x++) for (int z = 0; z < D; z++) c.Set(x, 0, z, Mathf.PerlinNoise(x * 0.12f, z * 0.45f) > 0.60f ? water2 : water);
            // 나루 마루
            for (int x = 10; x < 180; x++) for (int z = 12; z < 46; z++) { c.Set(x, 0, z, plank); c.Set(x, 1, z, x % 7 == 0 ? post : (x / 7 + z / 17) % 2 == 0 ? plank : plank2); }
            for (int x = 82; x < 108; x++) for (int z = 46; z < 78; z++) c.Set(x, 1, z, z % 5 == 0 ? post : plank);
            foreach (int x in new[] { 12, 52, 134, 176 }) { c.Box(x, 0, 45, x + 2, 12, 47, post); c.Set(x + 1, 13, 46, stone); }
            foreach (int x in new[] { 82, 106 }) foreach (int z in new[] { 58, 76 }) c.Box(x, 0, z, x + 1, 10, z + 1, post);
            // 배
            for (int i = 0; i < 5; i++) c.Box(122 - i, 1 + i, 64 - i, 162 + i, 1 + i, 76 + i, hull);
            c.Box(120, 6, 62, 164, 6, 78, 0); c.Box(141, 5, 70, 143, 44, 72, post); c.Box(126, 20, 71, 158, 40, 71, sail); for (int y = 20; y <= 40; y += 5) c.Box(126, y, 70, 158, y, 70, post);
            for (int i = 0; i < 150; i++) { int x = c.Next(2) == 0 ? c.Range(0, 44) : c.Range(150, W), z = c.Range(50, 90), h = c.Range(5, 15); c.Box(x, 0, z, x, h, z, i % 2 == 0 ? reed : reed2); }
            c.StoneLantern(24, 2, 40, stone, lamp, 6f); c.StoneLantern(168, 2, 38, stone, lamp, 6f);
            c.Box(107, 2, 70, 108, 22, 71, post); c.PaperLantern(104, 24, 70, post, post, lamp, 5f);
            c.Ridge(112, D, 2, 34, 0.03f, 12f, c.Ink(0x51697A), c.Ink(0x465D6E));
            StageMood mood = StageMood.Night(); mood.Haze = new Color(0.36f, 0.45f, 0.56f); mood.HazeStart = 9f; mood.HazeEnd = 23f; mood.SunPower = 1.0f; mood.Weather = StageWeather.Fireflies;
            return new StageSet { Canvas = c, Mood = mood };
        }
    }
}
