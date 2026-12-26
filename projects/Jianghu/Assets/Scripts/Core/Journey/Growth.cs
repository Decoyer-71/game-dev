using System;
using System.Collections.Generic;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 삼단전(三丹田). 상단전은 신(神) — 무공을 이해하는 힘(오성)과 신법, 중단전은 기(氣) — 힘과 기백, 하단전은 정(精) — 몸과 기력.
    /// </summary>
    public enum Dantian { Upper = 0, Middle = 1, Lower = 2 }

    /// <summary>타고난 특성 하나. 이름, 하는 일, 풀이.</summary>
    public sealed class Trait
    {
        public string Name { get; internal set; }
        public string Effect { get; internal set; }
        public string About { get; internal set; }

        /// <summary>짐이 되는 특성(제약).</summary>
        public bool Burden { get; internal set; }

        /// <summary>특성망의 강화 마디가 얹은 몫. 없으면 빈 글이다.</summary>
        public string Deeper { get; internal set; } = "";
    }

    /// <summary>
    /// 사람마다 다른 자라는 결(<c>Story/heroes.txt</c>). 레벨이 오를 때 세 단전이 저절로 자라고, 얼마나 빨리 자라는지가 여기 적힌다.
    /// </summary>
    public sealed class Growth
    {
        public static readonly string[] Names = { "상단전", "중단전", "하단전" };

        /// <summary>특성이 없는 사람. 옛 규칙(깨달음 하나로 고르게 자람)과 똑같이 자란다.</summary>
        public static readonly Growth Plain = new Growth();

        private readonly int[] rates = { 100, 100, 100 };
        private List<Trait> traits = new List<Trait>();

        /// <summary>단전이 자라는 빠르기(%). 100 이 보통이다.</summary>
        public int RateOf(Dantian which) => rates[(int)which];

        /// <summary>쌓은 단전 가운데 몸이 꺼내 쓰는 몫(%). 봉인이 풀리기 전의 값이다.</summary>
        public int Release { get; private set; } = 100;

        /// <summary>이 기억이 남으면 봉인이 풀린다. 봉인이 없는 사람은 비어 있다.</summary>
        public string FreeMark { get; private set; } = "";

        /// <summary>봉인이 풀린 뒤에 짐이던 특성 대신 서는 특성.</summary>
        private Trait freed;

        /// <summary>몸이 실제로 꺼내 쓰는 몫(%).</summary>
        public int ReleaseIn(JourneyState state) => IsFree(state) ? 100 : Release;

        private bool IsFree(JourneyState state) => FreeMark.Length > 0 && state.MarkOf(FreeMark) != 0;

        /// <summary>봉인이 풀려 얻은 특성. 봉인이 없거나 아직이면 null 이다.</summary>
        internal Trait FreedIn(JourneyState state) => IsFree(state) ? freed : null;

        public IReadOnlyList<Trait> TraitsIn(JourneyState state)
        {
            if (!IsFree(state)) return traits;
            var now = new List<Trait>();
            foreach (Trait each in traits) if (!each.Burden) now.Add(each);
            now.Add(freed);
            return now;
        }

        /// <summary>단전마다의 특성망. 이야기 장부가 짜 준다(<see cref="Blossom.Weave"/>). 없으면 이 사람은 개화하지 않는다.</summary>
        internal BloomWeb[] Webs;
        public bool HasWebs => Webs != null;

        /// <summary>강화 마디가 가리키는 특성. 봉인이 풀려 사라진 제약이면 그 자리에 선 특성이다.</summary>
        internal Trait Deepened(string name, JourneyState state)
        {
            IReadOnlyList<Trait> now = TraitsIn(state);
            foreach (Trait each in now) if (each.Name == name || name == Blossom.Innate) return each;
            foreach (Trait each in traits) if (each.Name == name) return freed;
            return null;
        }

        /// <summary>운기조식 대성공에 더하는 확률(%p).</summary>
        public int Fortune { get; private set; }

        /// <summary>싸움에서 얻는 경험에 더하는 몫(%).</summary>
        public int Learning { get; private set; }

        /// <summary>몸담은 곳 없이 어느 문파의 무공이든 배우는가. 대신 끝까지 오르지는 못한다(<see cref="Affinity.Of"/>).</summary>
        public bool Roams { get; private set; }

        public IReadOnlyList<Trait> Traits => traits;

        /// <summary>봉인이 풀린 뒤의 것까지, 이 사람이 언젠가 가질 수 있는 특성 전부.</summary>
        public IReadOnlyList<Trait> EveryTrait => freed == null ? traits : new List<Trait>(traits) { freed };

        /// <summary>동료가 나를 따라나선 길. 그 길의 특성이 타고난 특성 뒤에 붙는다. 주인공과 옛 저장의 동료에게는 없다.</summary>
        internal CompanionWay Way { get; private set; }

        internal Growth With(CompanionWay way)
        {
            var growth = (Growth)MemberwiseClone();
            growth.Way = way;
            growth.traits = new List<Trait>(traits) { way.Trait };
            return growth;
        }

        /// <summary><c>성장: 상 200, 중 200, 하 200</c> · <c>발휘: 70</c> · <c>특성: 이름 / 하는 일 / 풀이</c> · <c>제약:</c> 도 같다 · <c>해제: 기억 / 이름 / 하는 일 / 풀이</c></summary>
        internal static Growth Read(TextBlock b)
        {
            var growth = new Growth { Release = b.GetInt("발휘", 100), Fortune = b.GetInt("운기", 0), Learning = b.GetInt("경험", 0), Roams = b.Get("배움") == "모든 문파" };
            foreach (string each in b.GetList("성장"))
            {
                int which = "상중하".IndexOf(each[0]);
                if (which < 0) throw new FormatException(b.Name + ": 성장은 '상 100, 중 100, 하 100' 이다 — " + each);
                growth.rates[which] = int.Parse(each.Substring(1).Trim());
            }
            foreach (string key in new[] { "특성", "제약" })
                foreach (string line in b.GetAll(key))
                {
                    string[] part = line.Split('/');
                    if (part.Length != 3) throw new FormatException(b.Name + ": " + key + "은 '이름 / 하는 일 / 풀이' 다 — " + line);
                    growth.traits.Add(new Trait { Name = part[0].Trim(), Effect = part[1].Trim(), About = part[2].Trim(), Burden = key == "제약" });
                }
            string free = b.Get("해제");
            if (free.Length > 0)
            {
                string[] part = free.Split('/');
                if (part.Length != 4) throw new FormatException(b.Name + ": 해제는 '기억 / 이름 / 하는 일 / 풀이' 다 — " + free);
                growth.FreeMark = part[0].Trim();
                growth.freed = new Trait { Name = part[1].Trim(), Effect = part[2].Trim(), About = part[3].Trim() };
            }
            return growth;
        }

        /// <summary>따로 얻은 단전(영약 · 기연)이 쌓이는 기억.</summary>
        public static string BonusMark(Dantian which) => "단전:" + Names[(int)which];
    }
}
