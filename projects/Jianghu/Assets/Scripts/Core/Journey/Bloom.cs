using System;
using System.Collections.Generic;
using Jianghu.Core.Combat;

namespace Jianghu.Core.Journey
{
    /// <summary>특성망의 마디가 올려 주는 것. 이름과 단위는 <see cref="Blossom.Words"/> 가 안다.</summary>
    public enum BloomStat
    {
        Insight = 0, Great, Agility, Accuracy, Crit, CritPower, Evasion, Resist,
        Ardor, Power, Attack, Pierce, Block, Counter, Health, Defense,
        Qi, QiRegen, QiSave, Momentum, Recovery, Learning,
    }

    /// <summary>마디의 크기. 점수가 저마다 든다.</summary>
    public enum BloomSize { Small = 0, Large = 1, Peak = 2, Deepen = 3, Trait = 4 }

    /// <summary>특성망의 마디 하나(<c>Story/bloom.txt</c>).</summary>
    public sealed class BloomNode
    {
        public string Name { get; private set; }
        public Dantian Gate { get; private set; }
        public BloomSize Size { get; private set; }

        /// <summary>드는 특성 점수.</summary>
        public int Cost { get; private set; }

        /// <summary>망의 한가운데에서 본 자리. 각도는 위가 0 이고 시계 방향, 거리는 0~1.</summary>
        public double Angle { get; private set; }
        public double Reach { get; private set; }

        public IReadOnlyList<(BloomStat stat, int amount)> Gives { get; private set; }

        /// <summary>깊게 하는 타고난 특성의 이름. <c>타고난 것</c> 이면 그 사람의 첫 특성이다. 없으면 빈 글.</summary>
        public string Deepens { get; private set; }
        public string About { get; private set; }

        /// <summary>이어진 마디들. 비어 있는 이름(<see cref="Blossom.Heart"/>)은 망의 한가운데다.</summary>
        internal IReadOnlyList<string> Links { get; private set; }

        /// <summary>누구의 마디인가. 비어 있으면 모두의 것이다.</summary>
        internal string Owner { get; private set; }

        /// <summary>맡겨 두면 찍는 차례. 작은 수가 먼저다.</summary>
        internal int Turn { get; private set; }

        /// <summary>찍었다는 기억의 이름.</summary>
        internal string Mark { get; private set; }

        /// <summary>하는 일을 한 줄로.</summary>
        public string Effect => Blossom.Words(Gives);

        internal static BloomNode Read(TextBlock b)
        {
            int gate = Array.IndexOf(Growth.Names, b.Get("단전")), size = Array.IndexOf(Sizes, b.Get("크기"));
            if (gate < 0) throw new FormatException(b.Name + ": 단전은 상단전 · 중단전 · 하단전 가운데 하나다 — " + b.Get("단전"));
            if (size < 0) throw new FormatException(b.Name + ": 크기는 " + string.Join(" · ", Sizes) + " 가운데 하나다 — " + b.Get("크기"));
            string[] at = b.Get("자리").Split('/');
            if (at.Length != 2) throw new FormatException(b.Name + ": 자리는 '각도 / 거리' 다 — " + b.Get("자리"));
            List<(BloomStat, int)> gives = Blossom.ReadGives(b.Name, b.GetList("효과"));
            if ((size == (int)BloomSize.Deepen) != (b.Get("강화").Length > 0)) throw new FormatException(b.Name + ": 강화 마디에는 어느 특성인지 적는다.");
            return new BloomNode
            {
                Name = b.Name, Gate = (Dantian)gate, Size = (BloomSize)size, Cost = b.GetInt("점수", Costs[size]),
                Angle = Number(at[0]), Reach = Number(at[1]), Gives = gives, Deepens = b.Get("강화"), About = string.Join("\n", b.Body),
                Links = b.GetList("길"), Owner = b.Get("사람"), Turn = b.GetInt("차례", 100), Mark = "마디:" + b.Name,
            };
        }

        private static double Number(string text) => double.Parse(text.Trim(), System.Globalization.CultureInfo.InvariantCulture);

        private static readonly string[] Sizes = { "작은", "큰", "끝", "강화", "특성" };
        private static readonly int[] Costs = { 1, 2, 3, 2, 3 };
    }

    /// <summary>한 사람의 한 단전에 펼쳐진 망. 모두의 마디에 그 사람만의 마디가 얹혀 있다.</summary>
    public sealed class BloomWeb
    {
        public Dantian Gate { get; }

        /// <summary>찍을 차례대로 놓인 마디들.</summary>
        public IReadOnlyList<BloomNode> Nodes { get; }

        /// <summary>이어진 두 마디. 한가운데는 null 이다.</summary>
        public IReadOnlyList<(BloomNode a, BloomNode b)> Threads { get; }

        internal BloomWeb(Dantian gate, List<BloomNode> nodes)
        {
            Gate = gate;
            nodes.Sort((a, b) => a.Turn != b.Turn ? a.Turn.CompareTo(b.Turn) : string.CompareOrdinal(a.Name, b.Name));
            Nodes = nodes;
            var threads = new List<(BloomNode, BloomNode)>();
            foreach (BloomNode node in nodes)
                foreach (string link in node.Links)
                {
                    BloomNode other = link == Blossom.Heart ? null : nodes.Find(n => n.Name == link) ?? throw new FormatException(node.Name + ": 이어질 마디가 없다 — " + link);
                    if (!threads.Exists(t => t.Item1 == node && t.Item2 == other || t.Item1 == other && t.Item2 == node)) threads.Add((node, other));
                }
            Threads = threads;
            if (Reached(_ => true).Count != nodes.Count) throw new FormatException(Growth.Names[(int)gate] + ": 한가운데에서 닿지 않는 마디가 있다.");
        }

        /// <summary>한가운데에서 <paramref name="open"/> 인 마디만 밟고 갈 수 있는 마디들.</summary>
        internal HashSet<BloomNode> Reached(Predicate<BloomNode> open)
        {
            var seen = new HashSet<BloomNode>();
            bool more = true;
            while (more)
            {
                more = false;
                foreach ((BloomNode a, BloomNode b) in Threads)
                {
                    if (open(a) && !seen.Contains(a) && (b == null || seen.Contains(b))) { seen.Add(a); more = true; }
                    if (b != null && open(b) && seen.Contains(a) && seen.Add(b)) more = true;
                }
            }
            return seen;
        }
    }

    /// <summary>찍은 마디들을 다 더한 것.</summary>
    public sealed class BloomSum
    {
        internal static readonly BloomSum Empty = new BloomSum();
        private readonly int[] sums = new int[Blossom.StatNames.Length];

        public int this[BloomStat stat] => sums[(int)stat];
        internal void Add(IEnumerable<(BloomStat stat, int amount)> gives) { foreach ((BloomStat stat, int amount) in gives) sums[(int)stat] += amount; }

        /// <summary>능력치에 없는 몫을 싸움에 넘기는 꼴로.</summary>
        internal InnateGift ToGift(int artLift) => this == Empty && artLift == 0 ? InnateGift.None : new InnateGift(
            accuracy: this[BloomStat.Accuracy], crit: this[BloomStat.Crit], critPower: this[BloomStat.CritPower], evasion: this[BloomStat.Evasion], resist: this[BloomStat.Resist],
            power: this[BloomStat.Power], pierce: this[BloomStat.Pierce], block: this[BloomStat.Block], counter: this[BloomStat.Counter],
            qiRegen: this[BloomStat.QiRegen], qiSave: this[BloomStat.QiSave], artLift: artLift);
    }

    /// <summary>
    /// 단전의 개화. 꺼내 쓰는 단전이 <see cref="Depth"/> 에 닿으면 그 단전이 꽃핀다. 그 뒤로는 저절로 자라던 능력이 <see cref="Slowed"/>% 로 줄고,
    /// 대신 <see cref="Step"/> 깊어질 때마다 특성 점수가 하나씩 생겨 그 단전의 망(<see cref="BloomWeb"/>)에 찍는다.
    /// 셋이 다 피면 삼화취정(三花聚頂)이 열린다.
    ///
    /// 점수는 따로 적어 두지 않고 단전의 깊이와 찍은 마디에서 언제나 다시 센다. 그래서 개화가 없던 때의 저장도 열자마자 깊이만큼 받는다.
    /// </summary>
    public static class Blossom
    {
        /// <summary>
        /// 개화하는 깊이. 능력치가 저절로 다 자라는 깊이(100)와 같다. 다 자란 몸이 꽃핀다.
        /// 40 이던 때에는 1장의 가운데에서 벌써 피었다(2026-12-26 사용자 지시로 올림). 1장의 끝은 상단전의 가운데 값이 강운 57 · 도경 47 · 위지헌 70 · 은휴 81 이고,
        /// 위지헌은 2장의 끝에 125 안팎이다(길 60갈래).
        /// </summary>
        public const int Depth = 100;

        /// <summary>
        /// 점수 하나에 드는 깊이와, 개화하는 순간 받는 점수. 레벨의 끝(<see cref="JourneyState.MaxLevel"/>)에서 가장 깊은 단전이 제 망을 거의 다 채우게 맞춘 값이다.
        /// 망 하나는 38점이고, 끝까지 자란 단전의 점수는 은휴의 상단전 32 · 봉인을 푼 위지헌 35 · 봉인된 위지헌 16 · 도경의 상단전 14 · 강운의 하단전 12 다(2026-12-26, 길 60갈래의 가운데 값).
        /// </summary>
        public const int Step = 3, First = 2;

        /// <summary>개화한 뒤 저절로 자라는 몫(%).</summary>
        public const int Slowed = 20;

        /// <summary>
        /// 삼화취정이 찬 무공의 이득에 얹는 몫(%). 같은 사람끼리 붙여 보면 10 은 이길 확률을 4~7%p, 20 은 8~13%p, 40 은 15~24%p 올린다(2026-12-26, 네 주인공 · 깊이 44~110).
        /// 끝 마디 하나가 6~13%p 라, 세 단전을 다 피운 값이 그보다 못하지 않게 20 으로 둔다.
        /// </summary>
        public const int TriuneLift = 20;

        public const string Triune = "삼화취정";

        /// <summary>망의 한가운데를 가리키는 이름.</summary>
        internal const string Heart = "꽃술";

        /// <summary>강화 마디가 그 사람의 첫 특성을 가리키는 이름. 동료들이 함께 쓴다.</summary>
        internal const string Innate = "타고난 것";

        /// <summary>제 이름으로 적힌 마디가 없는 사람들의 것.</summary>
        internal const string Everyone = "동료";

        internal static readonly string[] StatNames =
        {
            "오성", "대성공", "민첩", "명중", "치명", "치명 위력", "회피", "저항", "기백", "위력", "공격", "방어 무시", "막기", "반격", "체력", "방어",
            "기력", "기력 회복", "기력 절약", "기세", "숨 고르기", "경험",
        };

        private static readonly bool[] Plain = Array.ConvertAll(StatNames, n => n == "민첩" || n == "공격" || n == "체력" || n == "방어" || n == "기력" || n == "기력 회복" || n == "기세");

        /// <summary>주인공에게만 뜻이 있는 것. 동료의 기세 · 상처 · 경험은 다른 규칙이 셈하므로 동료의 마디에는 쓰지 않는다.</summary>
        public static bool HeroOnly(BloomStat stat) => stat == BloomStat.Momentum || stat == BloomStat.Recovery || stat == BloomStat.Learning;

        /// <summary>'치명 +5%' 꼴.</summary>
        public static string Word(BloomStat stat, int amount) => NameOf(stat) + " " + AmountOf(stat, amount);

        public static string NameOf(BloomStat stat) => StatNames[(int)stat];
        public static string AmountOf(BloomStat stat, int amount) => "+" + amount + (Plain[(int)stat] ? "" : "%");

        /// <summary>'치명 2', '막기 3' 꼴의 목록을 읽는다.</summary>
        internal static List<(BloomStat, int)> ReadGives(string whose, IEnumerable<string> words)
        {
            var gives = new List<(BloomStat, int)>();
            foreach (string each in words)
            {
                int cut = each.LastIndexOf(' ');
                int stat = cut < 0 ? -1 : Array.IndexOf(StatNames, each.Substring(0, cut).Trim());
                if (stat < 0) throw new FormatException(whose + ": 없는 능력이다 — " + each);
                gives.Add(((BloomStat)stat, int.Parse(each.Substring(cut + 1))));
            }
            if (gives.Count == 0) throw new FormatException(whose + ": 효과가 없다.");
            return gives;
        }

        public static string Words(IEnumerable<(BloomStat stat, int amount)> gives)
        {
            var words = new List<string>();
            foreach ((BloomStat stat, int amount) in gives) words.Add(Word(stat, amount));
            return string.Join("  ", words);
        }

        /// <summary>마디를 읽어 사람마다의 망을 짠다.</summary>
        internal static void Weave(IEnumerable<TextBlock> blocks, IEnumerable<(string name, Growth growth)> people)
        {
            var nodes = new List<BloomNode>();
            foreach (TextBlock b in blocks) nodes.Add(BloomNode.Read(b));
            if (nodes.Count == 0) return;
            foreach ((string name, Growth growth) in people)
            {
                string owner = nodes.Exists(n => n.Owner == name) ? name : Everyone;
                var webs = new BloomWeb[3];
                for (int i = 0; i < 3; i++) webs[i] = new BloomWeb((Dantian)i, nodes.FindAll(n => n.Gate == (Dantian)i && (n.Owner.Length == 0 || n.Owner == owner)));
                growth.Webs = webs;
            }
        }
    }

    /// <summary>개화한 단전과 찍은 마디. 찍은 것은 강호의 기억에 적힌다(<c>마디:맑은 물</c>).</summary>
    public sealed partial class JourneyState
    {
        /// <summary>0 이면 아직, 1 이면 알림 한 줄까지, 2 면 개화 화면(삼화취정이면 그 장면)까지 보았다.</summary>
        private static string BloomMark(Dantian which) => "개화:" + Growth.Names[(int)which];
        private const string TriuneMark = "개화:" + Blossom.Triune;

        /// <summary>그 단전의 망. 개화가 없는 사람(시험용 몸)은 null 이다.</summary>
        public BloomWeb WebOf(Dantian which) => Growth.Webs?[(int)which];

        public bool HasBloomed(Dantian which) => Growth.Webs != null && ReleasedOf(which) >= Blossom.Depth;

        /// <summary>셋이 다 피었는가.</summary>
        public bool IsTriune => HasBloomed(Dantian.Upper) && HasBloomed(Dantian.Middle) && HasBloomed(Dantian.Lower);

        /// <summary>능력치가 읽는 단전. 개화한 뒤의 깊이는 <see cref="Blossom.Slowed"/>% 만 쳐 준다. 나머지가 특성 점수가 된다.</summary>
        internal int RipeOf(Dantian which)
        {
            int released = ReleasedOf(which);
            return HasBloomed(which) ? Blossom.Depth + (released - Blossom.Depth) * Blossom.Slowed / 100 : released;
        }

        /// <summary>저절로 자라는 빠르기(%). 개화한 단전은 줄어든 값이다.</summary>
        public int PaceOf(Dantian which) => Growth.RateOf(which) * (HasBloomed(which) ? Blossom.Slowed : 100) / 100;

        /// <summary>지금까지 받은 점수.</summary>
        public int PointsOf(Dantian which) => HasBloomed(which) ? Blossom.First + (ReleasedOf(which) - Blossom.Depth) / Blossom.Step : 0;

        /// <summary>아직 찍지 않은 점수.</summary>
        public int FreePoints(Dantian which)
        {
            if (!HasBloomed(which)) return 0;
            int left = PointsOf(which);
            foreach (BloomNode node in WebOf(which).Nodes) if (IsOpen(node)) left -= node.Cost;
            return Math.Max(0, left);
        }

        /// <summary>세 단전에 남은 점수를 다 더한 것. 단추에 붙는 표시가 읽는다.</summary>
        public int FreePoints() => FreePoints(Dantian.Upper) + FreePoints(Dantian.Middle) + FreePoints(Dantian.Lower);

        /// <summary>점수 하나가 더 생기는 깊이까지 남은 몫.</summary>
        public int DepthToNextPoint(Dantian which) => HasBloomed(which) ? Blossom.Step - (ReleasedOf(which) - Blossom.Depth) % Blossom.Step : Blossom.Depth - ReleasedOf(which);

        public bool IsOpen(BloomNode node) => HasBloomed(node.Gate) && MarkOf(node.Mark) != 0;

        /// <summary>점수와 상관없이, 이미 찍은 길에 이어져 있는가.</summary>
        public bool IsWithinReach(BloomNode node)
        {
            BloomWeb web = WebOf(node.Gate);
            if (web == null || !HasBloomed(node.Gate) || IsOpen(node)) return false;
            foreach ((BloomNode a, BloomNode b) in web.Threads)
                if (a == node && (b == null || IsOpen(b)) || b == node && IsOpen(a)) return true;
            return false;
        }

        public bool CanOpen(BloomNode node) => IsWithinReach(node) && FreePoints(node.Gate) >= node.Cost;

        public void Open(BloomNode node)
        {
            if (!CanOpen(node)) throw new InvalidOperationException("지금은 찍을 수 없는 마디다: " + node.Name);
            SetMark(node.Mark, 1);
        }

        /// <summary>되돌려도 다른 마디가 끊기지 않는가.</summary>
        public bool CanClose(BloomNode node)
        {
            if (!IsOpen(node) || WebOf(node.Gate) == null) return false;
            HashSet<BloomNode> left = WebOf(node.Gate).Reached(n => n != node && IsOpen(n));
            foreach (BloomNode each in WebOf(node.Gate).Nodes) if (each != node && IsOpen(each) && !left.Contains(each)) return false;
            return true;
        }

        /// <summary>마디 하나를 되돌린다. 점수는 그대로 돌아온다.</summary>
        public void Close(BloomNode node)
        {
            if (!CanClose(node)) throw new InvalidOperationException("되돌리면 길이 끊기는 마디다: " + node.Name);
            if (node.Size == BloomSize.Trait) Meet(node.Name);          // 다시 열어도 장면은 되풀이되지 않는다
            SetMark(node.Mark, 0);
        }

        /// <summary>그 단전의 점수를 모두 되돌려 받는다.</summary>
        public void CloseAll(Dantian which)
        {
            if (WebOf(which) == null) return;
            foreach (BloomNode node in WebOf(which).Nodes)
            {
                if (node.Size == BloomSize.Trait && IsOpen(node)) Meet(node.Name);
                SetMark(node.Mark, 0);
            }
        }

        /// <summary>남은 점수를 정해 둔 차례대로 찍는다. 다음 마디가 비싸면 모아 두고 멈춘다. 몇 마디를 찍었는지 돌려준다.</summary>
        public int OpenInTurn(Dantian which)
        {
            int opened = 0;
            while (HasBloomed(which))
            {
                BloomNode next = null;
                foreach (BloomNode node in WebOf(which).Nodes) if (IsWithinReach(node)) { next = node; break; }
                if (next == null || !CanOpen(next)) break;
                Open(next);
                opened++;
            }
            return opened;
        }

        public int OpenInTurn() => OpenInTurn(Dantian.Upper) + OpenInTurn(Dantian.Middle) + OpenInTurn(Dantian.Lower);

        /// <summary>찍은 마디가 주는 것을 다 더한다.</summary>
        public BloomSum Blooms
        {
            get
            {
                BloomSum sum = null;
                if (Growth.Way != null) (sum = new BloomSum()).Add(Growth.Way.Gives);       // 동료가 따라나선 길의 특성. 개화와 상관없이 처음부터 듣는다
                foreach (BloomWeb web in Growth.Webs ?? Array.Empty<BloomWeb>())
                {
                    if (!HasBloomed(web.Gate)) continue;
                    foreach (BloomNode node in web.Nodes) if (IsOpen(node)) (sum ??= new BloomSum()).Add(node.Gives);
                }
                return sum ?? BloomSum.Empty;
            }
        }

        private InnateGift Gift => Blooms.ToGift(IsTriune ? Blossom.TriuneLift : 0);

        /// <summary>새로 핀 단전을 알림 한 줄씩으로. 한 번 알린 것은 다시 나오지 않는다.</summary>
        public List<string> TakeBlooms()
        {
            Prune();
            var fresh = new List<string>();
            for (int i = 0; i < 3; i++)
            {
                if (!HasBloomed((Dantian)i) || MarkOf(BloomMark((Dantian)i)) != 0) continue;
                SetMark(BloomMark((Dantian)i), 1);
                fresh.Add(Growth.Names[i] + " 개화  특성 점수 " + PointsOf((Dantian)i));
            }
            if (IsTriune && MarkOf(TriuneMark) == 0)
            {
                SetMark(TriuneMark, TriuneTold);
                fresh.Add(Blossom.Triune + "  찬 무공의 모든 이득 +" + Blossom.TriuneLift + "%");
            }
            return fresh;
        }

        /// <summary>피었으나 아직 개화 화면으로 맞이하지 않은 단전들. 수련으로 피면 알림 없이 여기에 먼저 온다.</summary>
        public List<Dantian> WaitingBlooms()
        {
            Prune();
            var waiting = new List<Dantian>();
            for (int i = 0; i < 3; i++) if (HasBloomed((Dantian)i) && MarkOf(BloomMark((Dantian)i)) < 2) waiting.Add((Dantian)i);
            return waiting;
        }

        /// <summary>개화 화면으로 맞이했다.</summary>
        public void GreetBloom(Dantian which)
        {
            if (!HasBloomed(which)) throw new InvalidOperationException("아직 피지 않은 단전이다: " + Growth.Names[(int)which]);
            SetMark(BloomMark(which), 2);
        }

        /// <summary>개화가 40 이던 때의 저장에는 아직 피지 않은 단전에 찍은 마디가 남아 있다. 거두고, 필 때 다시 알린다.</summary>
        private void Prune()
        {
            for (int i = 0; i < 3; i++)
                if (!HasBloomed((Dantian)i) && MarkOf(BloomMark((Dantian)i)) != 0) { CloseAll((Dantian)i); SetMark(BloomMark((Dantian)i), 0); }
        }

        /// <summary>강화 마디가 깊게 하는 특성. 강화 마디가 아니면 null 이다.</summary>
        public Trait RootOf(BloomNode node) => node.Size == BloomSize.Deepen ? Growth.Deepened(node.Deepens, this) : null;

        private static Trait Traited(BloomNode node) => new Trait { Name = node.Name, Effect = node.Effect, About = node.About };
        private static Trait Crowned => new Trait { Name = Blossom.Triune, Effect = "찬 무공의 모든 이득 +" + Blossom.TriuneLift + "%", About = "세 단전의 꽃이 정수리에 모임" };

        /// <summary>지금 지닌 특성들 — 타고난 것(깊어진 몫까지), 마디로 새로 연 것, 삼화취정.</summary>
        public IReadOnlyList<Trait> Traits
        {
            get
            {
                IReadOnlyList<Trait> born = Growth.TraitsIn(this);
                if (Growth.Webs == null) return born;
                var now = new List<Trait>();
                var deeper = new Dictionary<Trait, List<(BloomStat, int)>>();
                var gained = new List<Trait>();
                foreach (BloomWeb web in Growth.Webs)
                {
                    if (!HasBloomed(web.Gate)) continue;
                    foreach (BloomNode node in web.Nodes)
                    {
                        if (!IsOpen(node)) continue;
                        if (node.Size == BloomSize.Trait) gained.Add(Traited(node));
                        if (!(RootOf(node) is Trait root)) continue;
                        if (!deeper.TryGetValue(root, out List<(BloomStat, int)> list)) deeper[root] = list = new List<(BloomStat, int)>();
                        list.AddRange(node.Gives);
                    }
                }
                foreach (Trait each in born)
                    now.Add(!deeper.TryGetValue(each, out List<(BloomStat, int)> more) ? each
                        : new Trait { Name = each.Name, Effect = each.Effect, About = each.About, Burden = each.Burden, Deeper = Blossom.Words(more) });
                now.AddRange(gained);
                if (IsTriune) now.Add(Crowned);
                return now;
            }
        }
    }
}
