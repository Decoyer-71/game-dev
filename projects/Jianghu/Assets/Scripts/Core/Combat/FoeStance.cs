using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Combat
{
    /// <summary>적의 자세. 제 차례를 마칠 때마다 다음 자세로 바뀐다.</summary>
    public enum FoeStance
    {
        None = 0,

        /// <summary>막기 — 버티고 서서 받아 낸다.</summary>
        Guard = 1,

        /// <summary>흘리기 — 힘을 비껴 보낸다.</summary>
        Flow = 2,

        /// <summary>몰아치기 — 막을 생각 없이 밀고 들어온다.</summary>
        Press = 3,
    }

    /// <summary>내 초식의 형과 적의 자세가 만나면.</summary>
    public enum StanceMatch { Even = 0, Strong = 1, Weak = 2 }

    /// <summary>
    /// 자세의 상성. 세 갈래가 꼬리를 문다 —
    /// 무거운 초식은 막기를 부수고, 막기는 빠르고 곧은 초식을 받아 내고, 빠르고 곧은 초식은 몰아치기를 앞지르고,
    /// 몰아치기는 속이고 휘는 초식을 짓뭉개고, 속이고 휘는 초식은 흘리기를 홀리고, 흘리기는 무거운 초식을 흘려보낸다.
    ///
    /// 살초(<see cref="CrisisRule"/>)와 같은 글자를 읽는다. 무공 이름을 읽는 눈 하나로 공격과 수비를 함께 판단한다.
    /// </summary>
    public static class StanceRule
    {
        /// <summary>허점을 찔렀을 때와 막혔을 때의 피해(%).</summary>
        public const int StrongPercent = 160, WeakPercent = 60;

        private static readonly Dictionary<string, (FoeStance strong, FoeStance weak)> Table = new Dictionary<string, (FoeStance, FoeStance)>
        {
            { "무거움", (FoeStance.Guard, FoeStance.Flow) },
            { "빠름", (FoeStance.Press, FoeStance.Guard) },
            { "정직", (FoeStance.Press, FoeStance.Guard) },
            { "기만", (FoeStance.Flow, FoeStance.Press) },
            { "변화", (FoeStance.Flow, FoeStance.Press) },
        };

        public static string NameOf(FoeStance stance) =>
            stance == FoeStance.Guard ? "막기" : stance == FoeStance.Flow ? "흘리기" : stance == FoeStance.Press ? "몰아치기" : "";

        /// <summary>이야기 파일에 적는 이름을 읽는다. 모르는 이름이면 None.</summary>
        public static FoeStance Parse(string name) =>
            name == "막기" ? FoeStance.Guard : name == "흘리기" ? FoeStance.Flow : name == "몰아치기" ? FoeStance.Press : FoeStance.None;

        public static StanceMatch Of(MartialArt art, FoeStance stance)
        {
            if (stance == FoeStance.None) return StanceMatch.Even;
            Morpheme form = CrisisRule.FormOf(art);
            if (form == null || !Table.TryGetValue(form.Meaning, out var read)) return StanceMatch.Even;
            return stance == read.strong ? StanceMatch.Strong : stance == read.weak ? StanceMatch.Weak : StanceMatch.Even;
        }

        public static int Percent(StanceMatch match) => match == StanceMatch.Strong ? StrongPercent : match == StanceMatch.Weak ? WeakPercent : 100;

        /// <summary>이 무공이 허점을 찌르는 자세. 형이 없으면 None.</summary>
        public static FoeStance StrongAgainst(MartialArt art)
        {
            Morpheme form = CrisisRule.FormOf(art);
            return form != null && Table.TryGetValue(form.Meaning, out var read) ? read.strong : FoeStance.None;
        }

        /// <summary>이 자세에 막히는 형들.</summary>
        public static IReadOnlyList<string> FormsStoppedBy(FoeStance stance)
        {
            var forms = new List<string>();
            foreach (var each in Table) if (each.Value.weak == stance) forms.Add(each.Key);
            return forms;
        }

        /// <summary>이 자세에 잘 듣는 형들.</summary>
        public static IReadOnlyList<string> FormsAgainst(FoeStance stance)
        {
            var forms = new List<string>();
            foreach (var each in Table) if (each.Value.strong == stance) forms.Add(each.Key);
            return forms;
        }
    }
}
