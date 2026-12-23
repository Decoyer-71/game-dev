using Jianghu.Core.Martial;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 적성 — 몸에 밴 길과 무공의 길이 맞는가. 정파의 몸으로 마공을 익히면 더디고, 어느 경지에서 막힌다.
    /// 강호 무공은 임자를 가리지 않는다.
    /// </summary>
    public enum AffinityGrade { Fit = 0, Strange = 1, Clash = 2 }

    public static class Affinity
    {
        /// <summary>이질 · 상극의 심득 배율(%). 상극은 한 성에 거의 두 배가 든다.</summary>
        public const int StrangeCost = 130, ClashCost = 180;

        /// <summary>이질 · 상극이 오를 수 있는 끝(성). 글자를 깨치는 7성까지는 누구에게나 열려 있다.</summary>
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
