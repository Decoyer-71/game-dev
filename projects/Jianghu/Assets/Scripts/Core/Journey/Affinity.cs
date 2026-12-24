using Jianghu.Core.Martial;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 적성 — 몸에 밴 길과 무공의 길이 맞는가. 정파와 마교는 서로의 무공을 아예 배우지 못한다.
    /// 사파는 둘 다 배우고 둘 다 사파의 것을 배우지만, 더디고 어느 경지에서 막힌다. 강호 무공은 임자를 가리지 않는다.
    /// 절대비기는 길이 맞는 사람에게만 열린다.
    /// </summary>
    public enum AffinityGrade { Fit = 0, Strange = 1, Clash = 2 }

    public static class Affinity
    {
        /// <summary>이 몸으로 새로 배울 수 있는 무공인가.</summary>
        public static bool CanLearn(Alignment hero, MartialArt art)
        {
            AffinityGrade grade = Of(hero, art);
            return art.Secret != null ? grade == AffinityGrade.Fit : grade != AffinityGrade.Clash;
        }

        /// <summary>이질 · 상극의 심득 배율(%). 상극은 이제 배울 수 없고, 옛 저장에 남은 것에만 쓴다.</summary>
        public const int StrangeCost = 130, ClashCost = 180;

        /// <summary>이질 · 상극이 오를 수 있는 끝(성).</summary>
        public const int StrangeStage = 9, ClashStage = 7;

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
