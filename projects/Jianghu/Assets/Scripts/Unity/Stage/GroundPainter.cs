using System.Collections.Generic;
using System.Threading.Tasks;
using Jianghu.Core.Journey;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 마을 지도의 땅을 그림 한 장으로 칠한다. 바닥 타일(<c>Resources/Stage/Tiles</c>)을 칸마다 깔고, 경계를 흐트러뜨리고,
    /// 물가와 풀 끝에 그늘을 넣는다. 지도를 고치면 바로 바뀌도록 미리 굽지 않고 그 자리에서 그린다.
    /// 물은 여기서 바닥만 칠하고 그 자리를 투명도 0 으로 남긴다. 물낯은 <see cref="WaterSheet"/> 가 그 위에 편다.
    /// </summary>
    internal static class GroundPainter
    {
        public const int PixelsPerMeter = 32;

        /// <summary>지도 밖으로 더 그리는 너비(m). 카메라가 끝에 닿아도 땅이 끊기지 않는다.</summary>
        public const int Side = 16, North = 18, South = 7;

        /// <summary>땅 이름 → 타일 파일. 뒤에 적은 것이 앞의 것 위로 번진다.</summary>
        private static readonly string[,] Tiles =
        {
            { "물", "water" }, { "구름", "cloud" }, { "모래", "sand" }, { "흙", "dirt" }, { "밭", "field" }, { "포석", "paving" }, { "절돌", "temple" }, { "흰돌", "white" },
            { "검은돌", "blackstone" }, { "자갈", "gravel" }, { "눈", "snow" },
            { "이끼", "moss" }, { "마른풀", "drygrass" }, { "풀", "grass" }, { "숲", "forest" }, { "널", "deck" }, { "돌길", "street" }, { "대로", "avenue" }, { "선창돌", "wharf" }, { "모래돌길", "caravan" },
        };

        private const int Water = 0, Cloud = 1, Sand = 2, Deck = 15;
        private static readonly HashSet<int> Leafy = new HashSet<int> { 10, 11, 12, 13, 14 };

        /// <param name="fine">물 자리를 1m 에 몇 칸으로 적어 줄 것인가. <see cref="PixelsPerMeter"/> 를 나누는 수여야 한다.</param>
        /// <param name="water">칸마다 0 뭍 · 1 물낯 · 2 물 위에 놓인 널.</param>
        public static Texture2D Paint(Field field, int fine, out byte[] water)
        {
            int cellsX = field.Width + Side * 2, cellsZ = field.Depth + North + South;
            int wide = cellsX * PixelsPerMeter, deep = cellsZ * PixelsPerMeter;
            var names = new Dictionary<string, int>();
            for (int i = 0; i < Tiles.GetLength(0); i++) names[Tiles[i, 0]] = i;

            var kind = new byte[cellsX * cellsZ];
            var need = new HashSet<int>();
            for (int z = 0; z < cellsZ; z++)
                for (int x = 0; x < cellsX; x++) need.Add(kind[z * cellsX + x] = (byte)names[field.GroundAt(x - Side, z - South)]);

            var tiles = new Color32[Tiles.GetLength(0)][];
            var sizes = new int[Tiles.GetLength(0)];
            foreach (int i in need)
            {
                Texture2D tile = Resources.Load<Texture2D>("Stage/Tiles/" + Tiles[i, 1]);
                if (tile == null) { Debug.LogWarning("[Stage] 바닥 타일이 없다: " + Tiles[i, 1]); tiles[i] = new[] { new Color32(200, 205, 210, 255) }; sizes[i] = 1; continue; }
                tiles[i] = tile.GetPixels32();
                sizes[i] = tile.width;
            }
            if (need.Contains(Water))
            {
                // 물 밑에는 모래가 깔려 있다. 얕은 데서 비친다
                Texture2D bed = Resources.Load<Texture2D>("Stage/Tiles/" + Tiles[Sand, 1]);
                if (bed != null) { tiles[Water] = bed.GetPixels32(); sizes[Water] = bed.width; }
            }

            float[] noise = Noise();
            var what = new byte[wide * deep];
            Parallel.For(0, deep, y =>
            {
                for (int x = 0; x < wide; x++)
                {
                    // 두 겹의 물결로 칸의 모서리를 허문다. 널(다리 · 선창)은 사람이 놓은 것이라 곧다
                    float bendX = At(noise, x, y, 40) * 0.95f + At(noise, x + 77, y + 31, 11) * 0.36f, bendZ = At(noise, x + 131, y + 57, 40) * 0.95f + At(noise, x + 19, y + 93, 11) * 0.36f;
                    int straight = kind[y / PixelsPerMeter * cellsX + x / PixelsPerMeter];
                    int cx = Mathf.Clamp((int)(x / (float)PixelsPerMeter + bendX), 0, cellsX - 1), cz = Mathf.Clamp((int)(y / (float)PixelsPerMeter + bendZ), 0, cellsZ - 1);
                    int bent = kind[cz * cellsX + cx];
                    what[y * wide + x] = (byte)(straight == Deck || bent == Deck ? straight : bent);
                }
            });

            var paint = new Color32[wide * deep];
            Parallel.For(0, deep, y =>
            {
                for (int x = 0; x < wide; x++)
                {
                    int here = what[y * wide + x], size = sizes[here];
                    Color32 c = tiles[here][y % size * size + x % size];
                    if (here == Water || here == Cloud)
                    {
                        // 북쪽 기슭 아래로 흙벽이 보이고, 그 밑에 물결이 희게 부서진다
                        int bank = Reach(what, wide, deep, x, y, 1, here == Cloud ? CliffFall : 15, here);
                        if (here == Cloud) c = Abyss(c, bank, noise, x, y, Reach(what, wide, deep, x, y, -1, 3, here) > 0);
                        else if (bank > 0 && bank <= 9) c = what[(y + bank) * wide + x] == Deck ? Shade(c, 0.45f) : new Color32((byte)(96 - bank * 4), (byte)(74 - bank * 3), (byte)(56 - bank * 2), 255);
                        else { Color32 bed = Shade(c, 0.62f + At(noise, x + 9, y + 71, 26) * 0.3f); paint[y * wide + x] = new Color32(bed.r, bed.g, bed.b, 0); continue; }
                    }
                    else if (Leafy.Contains(here))
                    {
                        int lip = Reach(what, wide, deep, x, y, -1, 3, here);        // 풀이 길로 늘어진 끝
                        if (lip == 1) c = Shade(c, 0.58f);
                        else if (lip > 0) c = Shade(c, 0.82f);
                    }
                    else if (here == Deck)
                    {
                        if (Reach(what, wide, deep, x, y, -1, 2, here) > 0) c = Shade(c, 0.55f);
                    }
                    else if (Reach(what, wide, deep, x, y, 1, 3, here) > 0) c = Shade(c, 0.84f);   // 풀 그늘이 길에 진다

                    float broad = At(noise, x + 211, y + 173, 150);                    // 넓은 얼룩 — 타일이 되풀이되는 티를 지운다
                    paint[y * wide + x] = Shade(c, 1f + broad * 0.22f);
                }
            });

            int skip = PixelsPerMeter / fine, across = cellsX * fine;
            water = new byte[across * cellsZ * fine];
            for (int i = 0; i < water.Length; i++)
            {
                int x = i % across * skip + skip / 2, y = i / across * skip + skip / 2, at = y * wide + x;
                int above = what[at] == Water ? Reach(what, wide, deep, x, y, 1, 9, Water) : 0;
                water[i] = paint[at].a == 0 ? (byte)1 : what[at] == Deck || (above > 0 && what[(y + above) * wide + x] == Deck) ? (byte)2 : (byte)0;
            }

            var made = new Texture2D(wide, deep, TextureFormat.RGBA32, true) { name = "ground", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            made.SetPixels32(paint);
            made.Apply(true, true);
            return made;
        }

        /// <summary>벼랑이 내려다보이는 길이(점).</summary>
        private const int CliffFall = 70;

        /// <summary>
        /// 낭떠러지 아래. 발밑 땅의 북쪽 끝에서 바위벽이 떨어져 어둠에 잠기고, 그 너머는 깊은 골짜기에 구름이 드문드문 떠 있다.
        /// 온통 희면 물이나 눈으로 보인다.
        /// </summary>
        private static Color32 Abyss(Color32 cloud, int bank, float[] noise, int x, int y, bool edge)
        {
            float patch = At(noise, x + 31, y * 2 + 401, 190) * 0.9f + At(noise, x + 87, y * 2 + 77, 60) * 0.45f + At(noise, x, y * 2, 18) * 0.12f;
            float mist = Mathf.Round(Mathf.Clamp01((patch - 0.02f) * 3.4f) * 5f) / 5f;
            float r = Mathf.Lerp(30f, cloud.r * 0.86f, mist), g = Mathf.Lerp(44f, cloud.g * 0.88f, mist), b = Mathf.Lerp(66f, cloud.b * 0.92f, mist);
            if (bank > 0)
            {
                // 세로로 갈라진 바위. 아래로 갈수록 골짜기의 빛에 잠긴다
                float crack = At(noise, x * 3 + 11, y / 3 + 9, 22) + At(noise, x * 5 + 57, y / 2, 13) * 0.6f, rock = 96f + Mathf.Round(crack * 6f) / 6f * 74f;
                if (bank <= 3) rock *= 1.35f;
                float sink = Mathf.Clamp01((bank - 12f) / (CliffFall - 12f));
                r = Mathf.Lerp(rock, r, sink); g = Mathf.Lerp(rock * 0.97f, g, sink); b = Mathf.Lerp(rock * 1.02f, b, sink);
            }
            else if (edge) { r *= 0.6f; g *= 0.6f; b *= 0.65f; }
            return new Color32((byte)Mathf.Clamp(r, 0f, 255f), (byte)Mathf.Clamp(g, 0f, 255f), (byte)Mathf.Clamp(b, 0f, 255f), 255);
        }

        /// <summary>위(+1)나 아래(-1)로 몇 점 안에 다른 땅이 있는가. 없으면 0.</summary>
        private static int Reach(byte[] what, int wide, int deep, int x, int y, int way, int most, int here)
        {
            for (int i = 1; i <= most; i++)
            {
                int to = y + i * way;
                if (to < 0 || to >= deep) return 0;
                if (what[to * wide + x] != here) return i;
            }
            return 0;
        }

        private static Color32 Shade(Color32 c, float by) => new Color32((byte)Mathf.Min(255f, c.r * by), (byte)Mathf.Min(255f, c.g * by), (byte)Mathf.Min(255f, c.b * by), 255);

        private const int NoiseSize = 128;

        private static float[] Noise()
        {
            var dice = new System.Random(20);
            var made = new float[NoiseSize * NoiseSize];
            for (int i = 0; i < made.Length; i++) made[i] = (float)dice.NextDouble() - 0.5f;
            return made;
        }

        /// <summary>부드럽게 이은 잡음(-0.5~0.5). size 는 한 결의 크기(점).</summary>
        private static float At(float[] noise, int x, int y, int size)
        {
            float fx = x / (float)size, fy = y / (float)size;
            int ix = (int)fx, iy = (int)fy;
            float tx = fx - ix, ty = fy - iy;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            float a = noise[iy % NoiseSize * NoiseSize + ix % NoiseSize], b = noise[iy % NoiseSize * NoiseSize + (ix + 1) % NoiseSize];
            float c = noise[(iy + 1) % NoiseSize * NoiseSize + ix % NoiseSize], d = noise[(iy + 1) % NoiseSize * NoiseSize + (ix + 1) % NoiseSize];
            return (a + (b - a) * tx) * (1f - ty) + (c + (d - c) * tx) * ty;
        }
    }
}
