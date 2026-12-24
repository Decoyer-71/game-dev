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
    }

    /// <summary>초식 순서의 한 줄 — 이런 때에 이 초식을 낸다.</summary>
    public sealed class Tactic
    {
        public TacticWhen When { get; }
        public LearnedArt Art { get; }

        public Tactic(TacticWhen when, LearnedArt art)
        {
            When = when;
            Art = art ?? throw new ArgumentNullException(nameof(art));
        }
    }

    /// <summary>싸움에 들고 나가는 한 줄. <see cref="Fighter"/> 는 그 초식을 쥔 나다 — 초식마다 병기와 능력이 다르다.</summary>
    public sealed class TacticMove
    {
        public TacticWhen When { get; }
        public Combatant Fighter { get; }

        public TacticMove(TacticWhen when, Combatant fighter)
        {
            When = when;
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
        };

        public static IEnumerable<TacticWhen> All => Names.Keys;
        public static string NameOf(TacticWhen when) => Names[when];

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
