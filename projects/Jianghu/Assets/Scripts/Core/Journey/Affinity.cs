using System.Collections.Generic;
using Jianghu.Core.Martial;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 적성 — 몸에 밴 길과 무공의 길이 맞는가. 길이 다르면 더디고 어느 경지에서 막힌다.
    /// 무엇을 배울 수 있는지는 길이 아니라 **소속**이 정한다 — 제 문파의 무공과, 임자 없는 강호 무공뿐이다.
    /// </summary>
    public enum AffinityGrade { Fit = 0, Strange = 1, Clash = 2 }

    public static class Affinity
    {
        /// <summary>제 무공을 가진 문파와 세력의 이름. 무림맹 · 사도련 · 제천성까지 든다.</summary>
        public static readonly IReadOnlyList<string> Schools = Gather();

        private static List<string> Gather()
        {
            var names = new List<string>();
            foreach (MartialArt art in MartialArtCatalog.All) if (!art.IsWandererArt && art.School != null && !names.Contains(art.School)) names.Add(art.School);
            return names;
        }

        /// <summary>그 문파의 길. 제천성은 정 · 사 · 마를 가리지 않으므로 null 이다.</summary>
        public static Alignment? SideOf(string school)
        {
            foreach (MartialArt art in MartialArtCatalog.All) if (art.School == school) return art.Alignment;
            return null;
        }

        /// <summary>이 사람이 새로 배울 수 있는 무공인가. 다른 문파의 무공은 그 문파의 동료가 익힌다.</summary>
        public static bool CanLearn(JourneyState who, MartialArt art) => art.IsWandererArt || who.BelongsTo(art.School) || (who.Growth.Roams && art.School != null && art.Secret == null);

        /// <summary>이질 · 상극의 심득 배율(%). 상극은 옛 저장에 남은 것에만 쓴다.</summary>
        public const int StrangeCost = 130, ClashCost = 180;

        /// <summary>이질 · 상극이 오를 수 있는 끝(성).</summary>
        public const int StrangeStage = 9, ClashStage = 7;

        /// <summary>어디서나 배우는 사람은 제 곳의 무공이 아니면 모두 이질이다. 상극도 없고 끝도 없다.</summary>
        public static AffinityGrade Of(JourneyState who, MartialArt art) =>
            !who.Growth.Roams ? Of(who.Alignment, art) : art.IsWandererArt || art.Alignment == null || who.BelongsTo(art.School) ? AffinityGrade.Fit : AffinityGrade.Strange;

        public static AffinityGrade Of(Alignment hero, MartialArt art)
        {
            if (art.Alignment == null || art.Alignment == hero) return AffinityGrade.Fit;
            bool clash = hero != Alignment.Unorthodox && art.Alignment != Alignment.Unorthodox;       // 정과 마만 서로 물어뜯는다
            return clash ? AffinityGrade.Clash : AffinityGrade.Strange;
        }

        public static string NameOf(AffinityGrade grade) => grade == AffinityGrade.Fit ? "순행" : grade == AffinityGrade.Strange ? "이질" : "상극";

        /// <summary>심득 <paramref name="cost"/> 이 이 몸에는 얼마인가. 올림한다.</summary>
        public static int Cost(AffinityGrade grade, int cost) =>
            grade == AffinityGrade.Fit ? cost : (cost * (grade == AffinityGrade.Strange ? StrangeCost : ClashCost) + 99) / 100;

        public static int MaxStage(AffinityGrade grade) =>
            grade == AffinityGrade.Fit ? MartialStage.MaxStage : grade == AffinityGrade.Strange ? StrangeStage : ClashStage;
    }
}
