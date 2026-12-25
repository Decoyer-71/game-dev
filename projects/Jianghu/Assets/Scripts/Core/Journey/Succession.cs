using System.Collections.Generic;
using Jianghu.Core.Martial;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 사승(師承) — 서열(<see cref="ArtLadder"/>)의 아래 무공을 끝까지 닦았는가. 연무장의 전수 · 되살리기 · 서책 · 옛 이름을 짓는 창안이 모두 여기에 묻는다.
    /// 이야기의 본줄기가 쥐여 주는 무공은 기연이라 차례를 타지 않고, 이미 익힌 무공은 그대로 남는다.
    /// </summary>
    public static class Succession
    {
        /// <summary>몇 성을 채워야 다음이 열리는가. 이질 무공이 9성에서 막히는 몸은 그 끝이 완숙이다.</summary>
        public static int GoalOf(JourneyState who, MartialArt art) => System.Math.Min(MartialStage.MaxStage, Affinity.MaxStage(Affinity.Of(who, art)));

        public static bool IsDone(JourneyState who, string artName) => who.Find(artName) is LearnedArt art && art.Stage >= GoalOf(who, art.Art);

        /// <summary>아직 다 닦지 못한 바로 아래의 무공들.</summary>
        public static List<string> Missing(JourneyState who, MartialArt art)
        {
            var left = new List<string>();
            foreach (string each in ArtLadder.NeedsOf(art)) if (!IsDone(who, each)) left.Add(each);
            return left;
        }

        public static bool IsOpen(JourneyState who, MartialArt art) => Missing(who, art).Count == 0;

        /// <summary>남은 조건 한 줄. 다 채웠으면 null.</summary>
        public static string WhyNot(JourneyState who, MartialArt art)
        {
            List<string> left = Missing(who, art);
            if (left.Count == 0) return null;
            return string.Join(" · ", left.ConvertAll(each => each + " " + GoalOf(who, StoryLibrary.FindArt(each)) + "성")) + " 필요";
        }
    }
}
