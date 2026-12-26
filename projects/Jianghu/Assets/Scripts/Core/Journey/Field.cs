using System;
using System.Collections.Generic;
using System.Globalization;

namespace Jianghu.Core.Journey
{
    /// <summary>마을 땅 위의 한 점(m). 왼쪽 아래(남서쪽)가 원점이고 X 는 동쪽, Z 는 북쪽이다.</summary>
    public readonly struct FieldPoint
    {
        public readonly double X, Z;

        public FieldPoint(double x, double z)
        {
            X = x;
            Z = z;
        }

        public double To(FieldPoint other) => Math.Sqrt((other.X - X) * (other.X - X) + (other.Z - Z) * (other.Z - Z));

        internal static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);

        internal static FieldPoint Parse(string text)
        {
            string[] w = text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (w.Length != 2) throw new FormatException("자리는 '가로 세로' 두 수다 — " + text);
            return new FieldPoint(Number(w[0]), Number(w[1]));
        }
    }

    /// <summary>땅 위에 세운 것 하나 — 건물 · 나무 · 소품. 아래 끝 가운데가 <see cref="At"/> 에 선다.</summary>
    public sealed class FieldPiece
    {
        public string Picture { get; internal set; }
        public FieldPoint At { get; internal set; }
        public double Height { get; internal set; }
        public bool Flip { get; internal set; }

        /// <summary>바닥에 눕힌 것(밭 · 단). 사람이 그 위로 지나간다.</summary>
        public bool Flat { get; internal set; }
    }

    /// <summary>마을을 나가는 길.</summary>
    public sealed class FieldGate
    {
        public string To { get; internal set; }
        public FieldPoint At { get; internal set; }
    }

    /// <summary>이름 없는 행인. 말을 걸 수 없고 거리를 채운다.</summary>
    public sealed class FieldFolk
    {
        /// <summary>마을 사람 시트의 이름. 상에 앉은 손님이면 null 이고 <see cref="Seat"/> 가 줄 번호다.</summary>
        public string Look { get; internal set; }
        public int Seat { get; internal set; }
        public FieldPoint At { get; internal set; }
        public bool Left { get; internal set; }

        /// <summary>제자리 둘레를 거니는 반지름(m).</summary>
        public double Roams { get; internal set; }

        /// <summary>오가는 길. 비었으면 그 자리에 머문다.</summary>
        public List<FieldPoint> Way { get; } = new List<FieldPoint>();

        /// <summary>걷는 빠르기(m/초).</summary>
        public double Pace { get; internal set; } = 0.95;
    }

    /// <summary>
    /// 걸어 다니는 마을 한 장. 글자 하나가 1m 인 지도(맨 윗줄이 북쪽)와 그 위에 세운 것들이다.
    /// <code>
    /// 글자 . 풀                     땅만
    /// 글자 T 풀 pine|oak 4.6 막힘    땅 위에 그림(여럿이면 번갈아)을 높이(m)로 세운다
    /// 글자 ~ 물 막힘
    /// 세움 inn 12 18 6.2 발판 7 2.4  그림 가로 세로 높이. 발판은 막는 너비와 깊이(앞 끝이 '세로')
    /// 세움 fortgate 28 28 6 발판 8 1.2 틈 2.6   문처럼 가운데가 뚫린 것. 틈만큼은 지나다닌다
    /// 길목 흑풍산 22 27
    /// 자리 폭포 아래 9 21              이름 붙인 자리. 이야기 파일이 '자리: 폭포 아래' 로 부른다
    /// 행인 행인_수다 22 16 왼쪽        말 없는 사람. 뒤에 거닐기 1.5 · 길 x z x z … · 걸음 2 를 붙인다
    /// 앉은이 3 25 8 왼쪽              상에 앉은 손님(Dots/Patrons/seated 의 줄)
    /// 지도                          이 뒤로는 전부 지도다
    /// </code>
    /// 공기 · 해 · 등불처럼 보이기만 하는 줄은 <see cref="Looks"/> 에 모아 화면에 넘긴다.
    /// </summary>
    public sealed class Field
    {
        /// <summary>막힌 곳을 재는 눈금(m).</summary>
        private const double Step = 0.25;

        /// <summary>사람의 반지름. 막힌 것을 이만큼 부풀려 두고 사람은 점으로 다룬다.</summary>
        private const double Body = 0.25;

        private sealed class Tile
        {
            public string Ground;
            public string[] Pictures = new string[0];
            public double Height;
            public bool Blocks;
        }

        private readonly Dictionary<char, Tile> tiles = new Dictionary<char, Tile>();
        private readonly List<FieldPiece> pieces = new List<FieldPiece>();
        private readonly List<FieldGate> gates = new List<FieldGate>();
        private readonly List<string[]> looks = new List<string[]>();
        private readonly List<FieldFolk> crowd = new List<FieldFolk>();
        private readonly Dictionary<string, FieldPoint> spots = new Dictionary<string, FieldPoint>();
        private readonly List<double[]> feet = new List<double[]>();        // 막는 네모 — 왼쪽 · 아래 · 오른쪽 · 위
        private string[] rows;
        private bool[,] shut;

        public int Width { get; private set; }
        public int Depth { get; private set; }
        public IReadOnlyList<FieldPiece> Pieces => pieces;
        public IReadOnlyList<FieldGate> Gates => gates;
        public IReadOnlyList<FieldFolk> Crowd => crowd;
        public IReadOnlyList<string[]> Looks => looks;

        /// <summary>이름을 붙여 둔 자리. 이야기 파일이 좌표 대신 '자리: 폭포 아래' 처럼 부른다.</summary>
        public IReadOnlyDictionary<string, FieldPoint> Spots => spots;

        /// <summary>그 칸의 땅 이름. 지도 밖은 가장 가까운 칸을 따른다.</summary>
        public string GroundAt(int x, int z) => TileAt(x, z).Ground;

        private Tile TileAt(int x, int z)
        {
            string row = rows[Depth - 1 - Math.Max(0, Math.Min(Depth - 1, z))];
            return tiles[row[Math.Max(0, Math.Min(Width - 1, x))]];
        }

        // ─────────────── 읽기 ───────────────

        public static Field Parse(string text)
        {
            var field = new Field();
            var map = new List<string>();
            bool drawing = false;
            int number = 0;
            foreach (string raw in text.Replace("\r\n", "\n").TrimStart('\uFEFF').Split('\n'))
            {
                number++;
                string line = raw.TrimEnd();
                if (drawing) { if (line.Length > 0) map.Add(line); continue; }
                line = line.Trim();
                if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal)) continue;
                if (line == "지도") { drawing = true; continue; }
                try { field.Read(line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)); }
                catch (Exception problem) { throw new FormatException(number + "번째 줄 '" + line + "' — " + problem.Message); }
            }
            field.Lay(map);
            return field;
        }

        private void Read(string[] w)
        {
            switch (w[0])
            {
                case "글자":
                    var tile = new Tile { Ground = w[2], Blocks = w[w.Length - 1] == "막힘" };
                    if (w.Length > 4) { tile.Pictures = w[3].Split('|'); tile.Height = FieldPoint.Number(w[4]); }
                    tiles.Add(w[1][0], tile);
                    break;
                case "세움":
                    var piece = new FieldPiece { Picture = w[1], At = new FieldPoint(FieldPoint.Number(w[2]), FieldPoint.Number(w[3])), Height = FieldPoint.Number(w[4]) };
                    for (int i = 5; i < w.Length; i++)
                    {
                        if (w[i] == "뒤집기") piece.Flip = true;
                        else if (w[i] == "눕힘") piece.Flat = true;
                        else if (w[i] == "발판")
                        {
                            double wide = FieldPoint.Number(w[++i]), deep = FieldPoint.Number(w[++i]);
                            feet.Add(new[] { piece.At.X - wide / 2, piece.At.Z, piece.At.X + wide / 2, piece.At.Z + deep });
                        }
                        else if (w[i] == "틈")
                        {
                            double half = FieldPoint.Number(w[++i]) / 2;
                            double[] left = feet[feet.Count - 1], right = (double[])left.Clone();
                            left[2] = piece.At.X - half;
                            right[0] = piece.At.X + half;
                            feet.Add(right);
                        }
                        else throw new FormatException("모르는 말 " + w[i]);
                    }
                    pieces.Add(piece);
                    break;
                case "길목":
                    gates.Add(new FieldGate { To = NameOf(w), At = PointOf(w) });
                    break;
                case "자리":
                    spots.Add(NameOf(w), PointOf(w));
                    break;
                case "행인":
                case "앉은이":
                    var folk = new FieldFolk { At = new FieldPoint(FieldPoint.Number(w[2]), FieldPoint.Number(w[3])) };
                    if (w[0] == "행인") folk.Look = w[1]; else folk.Seat = (int)FieldPoint.Number(w[1]);
                    for (int i = 4; i < w.Length; i++)
                    {
                        if (w[i] == "왼쪽") folk.Left = true;
                        else if (w[i] == "거닐기") folk.Roams = FieldPoint.Number(w[++i]);
                        else if (w[i] == "걸음") folk.Pace = FieldPoint.Number(w[++i]);
                        else if (w[i] == "길") while (i + 2 < w.Length && (char.IsDigit(w[i + 1][0]) || w[i + 1][0] == '-')) folk.Way.Add(new FieldPoint(FieldPoint.Number(w[++i]), FieldPoint.Number(w[++i])));
                        else throw new FormatException("모르는 말 " + w[i]);
                    }
                    crowd.Add(folk);
                    break;
                default:
                    looks.Add(w);
                    break;
            }
        }

        // '길목 낙양 남시 22 1.2' — 이름에 빈칸이 있어도 끝의 두 수가 자리다
        private static string NameOf(string[] w) => string.Join(" ", w, 1, w.Length - 3);
        private static FieldPoint PointOf(string[] w) => new FieldPoint(FieldPoint.Number(w[w.Length - 2]), FieldPoint.Number(w[w.Length - 1]));

        private void Lay(List<string> map)
        {
            if (map.Count == 0) throw new FormatException("지도가 비었다.");
            rows = map.ToArray();
            Depth = rows.Length;
            Width = rows[0].Length;
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i].Length != Width) throw new FormatException("지도 " + (i + 1) + "번째 줄의 길이가 다르다 — " + rows[i].Length + " 대 " + Width);
                foreach (char c in rows[i]) if (!tiles.ContainsKey(c)) throw new FormatException("뜻이 없는 글자다 — " + c);
            }

            for (int z = 0; z < Depth; z++)
            for (int x = 0; x < Width; x++)
            {
                Tile tile = TileAt(x, z);
                if (tile.Pictures.Length > 0)
                {
                    // 줄지어 심은 티가 나지 않게 칸마다 정해진 만큼 비켜 세운다
                    uint dice = (uint)(x * 73856093) ^ (uint)(z * 19349663);
                    double aside = (dice % 7 - 3.0) * 0.08, back = (dice / 7 % 7 - 3.0) * 0.08, tall = 0.9 + dice / 49 % 5 * 0.05;
                    pieces.Add(new FieldPiece
                    {
                        Picture = tile.Pictures[dice / 11 % (uint)tile.Pictures.Length], Height = tile.Height * tall, Flip = dice / 5 % 2 == 0,
                        At = new FieldPoint(x + 0.5 + aside, z + 0.5 + back),
                    });
                }
                if (tile.Blocks) feet.Add(new double[] { x, z, x + 1, z + 1 });
            }

            shut = new bool[(int)(Width / Step), (int)(Depth / Step)];
            foreach (double[] f in feet)
                for (int i = Math.Max(0, Cell(f[0] - Body)); i <= Math.Min(shut.GetLength(0) - 1, Cell(f[2] + Body - 0.001)); i++)
                    for (int k = Math.Max(0, Cell(f[1] - Body)); k <= Math.Min(shut.GetLength(1) - 1, Cell(f[3] + Body - 0.001)); k++)
                        shut[i, k] = true;
        }

        // ─────────────── 걷기 ───────────────

        private static int Cell(double at) => (int)Math.Floor(at / Step);

        private bool OpenCell(int i, int k) => i >= 1 && k >= 1 && i < shut.GetLength(0) - 1 && k < shut.GetLength(1) - 1 && !shut[i, k];

        /// <summary>사람이 설 수 있는 자리인가.</summary>
        public bool IsOpen(FieldPoint at) => OpenCell(Cell(at.X), Cell(at.Z));

        /// <summary>한 걸음. 막히면 벽을 따라 미끄러지고, 그것도 안 되면 그 자리다.</summary>
        public FieldPoint Move(FieldPoint from, double dx, double dz)
        {
            var full = new FieldPoint(from.X + dx, from.Z + dz);
            if (IsOpen(full)) return full;
            var along = new FieldPoint(from.X + dx, from.Z);
            if (dx != 0 && IsOpen(along)) return along;
            var across = new FieldPoint(from.X, from.Z + dz);
            return dz != 0 && IsOpen(across) ? across : from;
        }

        /// <summary>그 점에서 가장 가까운 설 수 있는 자리.</summary>
        public FieldPoint Nearest(FieldPoint at)
        {
            if (IsOpen(at)) return at;
            int ci = Cell(at.X), ck = Cell(at.Z);
            for (int ring = 1; ring < 40; ring++)
            {
                FieldPoint? best = null;
                for (int i = ci - ring; i <= ci + ring; i++)
                for (int k = ck - ring; k <= ck + ring; k++)
                {
                    if (Math.Max(Math.Abs(i - ci), Math.Abs(k - ck)) != ring || !OpenCell(i, k)) continue;
                    FieldPoint here = Middle(i, k);
                    if (best == null || here.To(at) < best.Value.To(at)) best = here;
                }
                if (best != null) return best.Value;
            }
            return at;
        }

        private static FieldPoint Middle(int i, int k) => new FieldPoint((i + 0.5) * Step, (k + 0.5) * Step);

        private static readonly int[,] Ways = { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 }, { 1, 1 }, { 1, -1 }, { -1, 1 }, { -1, -1 } };

        /// <summary>돌아가는 길. 꺾이는 자리만 담는다. 갈 수 없으면 null.</summary>
        public List<FieldPoint> Path(FieldPoint from, FieldPoint to)
        {
            from = Nearest(from);
            FieldPoint goal = Nearest(to);
            int wide = shut.GetLength(0), deep = shut.GetLength(1);
            int start = Cell(from.X) + Cell(from.Z) * wide, end = Cell(goal.X) + Cell(goal.Z) * wide;
            var cost = new Dictionary<int, double> { { start, 0 } };
            var came = new Dictionary<int, int>();
            var open = new SortedSet<(double guess, int cell)> { (0, start) };
            double Guess(int cell) => Middle(cell % wide, cell / wide).To(goal);

            while (open.Count > 0)
            {
                (double guess, int cell) now = open.Min;
                open.Remove(now);
                if (now.cell == end) return Straighten(from, goal, end, came, wide);
                int i = now.cell % wide, k = now.cell / wide;
                for (int w = 0; w < 8; w++)
                {
                    int ni = i + Ways[w, 0], nk = k + Ways[w, 1];
                    if (!OpenCell(ni, nk)) continue;
                    if (w >= 4 && !(OpenCell(ni, k) && OpenCell(i, nk))) continue;      // 모서리를 스치지 않는다
                    int next = ni + nk * wide;
                    double spent = cost[now.cell] + (w >= 4 ? Step * 1.4142 : Step);
                    if (cost.TryGetValue(next, out double known) && known <= spent) continue;
                    if (cost.ContainsKey(next)) open.Remove((known + Guess(next), next));
                    cost[next] = spent;
                    came[next] = now.cell;
                    open.Add((spent + Guess(next), next));
                }
            }
            return null;
        }

        /// <summary>칸을 하나하나 밟지 않고, 곧장 보이는 데까지 질러 간다.</summary>
        private List<FieldPoint> Straighten(FieldPoint from, FieldPoint goal, int end, Dictionary<int, int> came, int wide)
        {
            var steps = new List<FieldPoint> { goal };
            for (int cell = end; came.TryGetValue(cell, out int before); cell = before) steps.Add(Middle(before % wide, before / wide));
            steps.Reverse();
            var path = new List<FieldPoint>();
            FieldPoint at = from;
            for (int i = 0; i < steps.Count;)
            {
                int far = i;
                for (int j = steps.Count - 1; j > i; j--) if (Sees(at, steps[j])) { far = j; break; }
                path.Add(at = steps[far]);
                i = far + 1;
            }
            return path;
        }

        private bool Sees(FieldPoint a, FieldPoint b)
        {
            int count = Math.Max(1, (int)(a.To(b) / (Step * 0.5)));
            for (int i = 0; i <= count; i++)
                if (!IsOpen(new FieldPoint(a.X + (b.X - a.X) * i / count, a.Z + (b.Z - a.Z) * i / count))) return false;
            return true;
        }
    }
}
