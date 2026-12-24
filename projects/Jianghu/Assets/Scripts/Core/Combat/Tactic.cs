using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;

namespace Jianghu.Core.Combat
{
    /// <summary>초식을 내는 때. 저장에 번호로 적히므로 순서를 바꾸지 않는다.</summary>
    public enum TacticWhen
    {
        FoeGuards = 0,
        FoeFlows = 1,
        FoePresses = 2,
        ManyFoes = 3,
        FoeWorn = 4,
        FoeUntouched = 5,
        KillingBlowNear = 6,
        SelfWorn = 7,
        QiAmple = 8,
        FewFoes = 9,
        LoneFoe = 10,
        FrontRow = 11,
        RearRow = 12,
        FoeAiling = 13,
    }

    /// <summary>초식 순서의 한 줄 — 이런 때에 이 초식을 낸다. 때가 여럿이면 **모두** 맞아야 하고, 하나도 없으면 언제나 낸다.</summary>
    public sealed class Tactic
    {
        public IReadOnlyList<TacticWhen> Whens { get; }
        public LearnedArt Art { get; }

        public Tactic(TacticWhen when, LearnedArt art) : this(new[] { when }, art) { }

        public Tactic(IReadOnlyList<TacticWhen> whens, LearnedArt art)
        {
            Whens = whens ?? throw new ArgumentNullException(nameof(whens));
            Art = art ?? throw new ArgumentNullException(nameof(art));
        }

        /// <summary>그 때를 노리는 줄인가.</summary>
        public bool Aims(TacticWhen when)
        {
            foreach (TacticWhen each in Whens) if (each == when) return true;
            return false;
        }
    }

    /// <summary>싸움에 들고 나가는 한 줄. <see cref="Fighter"/> 는 그 초식을 쥔 나다 — 초식마다 병기와 능력이 다르다.</summary>
    public sealed class TacticMove
    {
        public IReadOnlyList<TacticWhen> Whens { get; }
        public Combatant Fighter { get; }

        public TacticMove(TacticWhen when, Combatant fighter) : this(new[] { when }, fighter) { }

        public TacticMove(IReadOnlyList<TacticWhen> whens, Combatant fighter)
        {
            Whens = whens ?? throw new ArgumentNullException(nameof(whens));
            Fighter = fighter ?? throw new ArgumentNullException(nameof(fighter));
            if (fighter.Loadout.Attack == null) throw new ArgumentException("공격 무공이 없는 줄이다.", nameof(fighter));
        }
    }

    public static class TacticRule
    {
        /// <summary>이만큼(%) 아래면 지친 것이다.</summary>
        public const int WornPercent = 35;

        /// <summary>이만큼(%) 위면 기력이 넉넉한 것이다.</summary>
        public const int AmpleQiPercent = 60;

        private static readonly Dictionary<TacticWhen, string> Names = new Dictionary<TacticWhen, string>
        {
            { TacticWhen.FoeGuards, "적이 막을 때" },
            { TacticWhen.FoeFlows, "적이 흘릴 때" },
            { TacticWhen.FoePresses, "적이 몰아칠 때" },
            { TacticWhen.ManyFoes, "적이 여럿일 때" },
            { TacticWhen.FoeWorn, "적이 지쳤을 때" },
            { TacticWhen.FoeUntouched, "적이 멀쩡할 때" },
            { TacticWhen.KillingBlowNear, "살초가 다가올 때" },
            { TacticWhen.SelfWorn, "내가 위태로울 때" },
            { TacticWhen.QiAmple, "기력이 넉넉할 때" },
            { TacticWhen.FewFoes, "적이 둘 이하일 때" },
            { TacticWhen.LoneFoe, "적이 하나일 때" },
            { TacticWhen.FrontRow, "앞줄의 적에게" },
            { TacticWhen.RearRow, "뒷줄의 적에게" },
            { TacticWhen.FoeAiling, "적이 상태이상일 때" },
        };

        /// <summary>고르는 화면의 갈래. 한 갈래에서는 하나만 고른다 — 막으면서 몰아치는 적은 없다.</summary>
        public static readonly IReadOnlyList<(string name, TacticWhen[] whens)> Groups = new[]
        {
            ("적의 자세", new[] { TacticWhen.FoeGuards, TacticWhen.FoeFlows, TacticWhen.FoePresses }),
            ("적의 수", new[] { TacticWhen.LoneFoe, TacticWhen.FewFoes, TacticWhen.ManyFoes }),
            ("적의 자리", new[] { TacticWhen.FrontRow, TacticWhen.RearRow }),
            ("적의 몸", new[] { TacticWhen.FoeUntouched, TacticWhen.FoeAiling, TacticWhen.FoeWorn }),
            ("살초", new[] { TacticWhen.KillingBlowNear }),
            ("나의 몸", new[] { TacticWhen.SelfWorn, TacticWhen.QiAmple }),
        };

        /// <summary>그 때를 더하거나 뺀 새 묶음. 같은 갈래에 있던 것은 자리를 내준다. 나의 몸은 둘 다 맞을 수 있어 함께 고른다.</summary>
        public static IReadOnlyList<TacticWhen> Toggle(IReadOnlyList<TacticWhen> whens, TacticWhen when)
        {
            var next = new List<TacticWhen>(whens);
            if (next.Remove(when)) return next;
            foreach ((string _, TacticWhen[] group) in Groups)
                if (Array.IndexOf(group, when) >= 0 && when != TacticWhen.SelfWorn && when != TacticWhen.QiAmple) next.RemoveAll(w => Array.IndexOf(group, w) >= 0);
            next.Add(when);
            return next;
        }

        public static IEnumerable<TacticWhen> All => Names.Keys;
        public static string NameOf(TacticWhen when) => Names[when];

        /// <summary>묶음의 이름 — 줄마다 하나씩. 비었으면 '언제나'.</summary>
        public static string NameOf(IReadOnlyList<TacticWhen> whens)
        {
            if (whens.Count == 0) return "언제나";
            var names = new List<string>();
            foreach (TacticWhen when in whens) names.Add(Names[when]);
            return string.Join("\n", names);
        }

        /// <summary>저장에 적는 꼴 — 번호를 + 로 잇는다. 하나뿐이면 옛 저장과 같은 숫자 하나다.</summary>
        public static string Write(IReadOnlyList<TacticWhen> whens)
        {
            var numbers = new List<string>();
            foreach (TacticWhen when in whens) numbers.Add(((int)when).ToString());
            return numbers.Count == 0 ? "-" : string.Join("+", numbers);
        }

        /// <summary>모르는 번호가 섞였으면 null.</summary>
        public static IReadOnlyList<TacticWhen> Read(string text)
        {
            var whens = new List<TacticWhen>();
            if (text == "-") return whens;
            foreach (string part in text.Split('+'))
            {
                if (!int.TryParse(part, out int number) || !Enum.IsDefined(typeof(TacticWhen), number)) return null;
                whens.Add((TacticWhen)number);
            }
            return whens;
        }

        /// <summary>이야기 파일에 적는 이름을 읽는다. 모르는 이름이면 null.</summary>
        public static TacticWhen? Parse(string name)
        {
            foreach (KeyValuePair<TacticWhen, string> each in Names) if (each.Value == name) return each.Key;
            return null;
        }

        /// <summary>그 자세를 노리는 때. 자세가 없으면 null.</summary>
        public static TacticWhen? Against(FoeStance stance)
        {
            switch (stance)
            {
                case FoeStance.Guard: return TacticWhen.FoeGuards;
                case FoeStance.Flow: return TacticWhen.FoeFlows;
                case FoeStance.Press: return TacticWhen.FoePresses;
                default: return null;
            }
        }
    }

    /// <summary>한 싸움에서 초식 하나가 한 일. 동료는 초식을 가리지 않고 한 사람이 한 줄이다.</summary>
    public sealed class MoveTally
    {
        /// <summary>초식의 이름. 동료의 줄이면 그 사람의 이름이다.</summary>
        public string ArtName { get; internal set; }
        public bool IsAlly { get; internal set; }
        public int Uses { get; internal set; }
        public int Damage { get; internal set; }

        /// <summary>허점을 찌른 횟수와 막힌 횟수.</summary>
        public int Strong { get; internal set; }
        public int Weak { get; internal set; }
    }
}
