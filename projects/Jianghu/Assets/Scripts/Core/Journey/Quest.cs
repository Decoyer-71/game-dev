using System;
using System.Collections.Generic;

namespace Jianghu.Core.Journey
{
    public enum QuestStatus { Hidden = 0, Open = 1, Done = 2 }

    /// <summary>
    /// 일지의 한 줄기 — 본줄기 · 의뢰 · 소문. 진행은 따로 저장하지 않고 강호의 기억에서 읽어 낸다.
    /// </summary>
    public sealed class Quest
    {
        public sealed class Step
        {
            internal StoryCondition When;
            public string Text { get; internal set; }

            /// <summary>가야 할 곳. 정해지지 않았으면 비어 있다.</summary>
            public string PlaceName { get; internal set; }
        }

        public string Name { get; internal set; }
        public string Kind { get; internal set; }
        public string About { get; internal set; }
        internal StoryCondition Shown, Ended;
        internal IReadOnlyList<Step> Steps;

        public QuestStatus StatusOf(JourneyState state) =>
            Ended.IsMet(state) ? QuestStatus.Done : Shown.IsMet(state) ? QuestStatus.Open : QuestStatus.Hidden;

        /// <summary>지금 할 일 — 조건이 맞는 마지막 걸음.</summary>
        public Step Now(JourneyState state)
        {
            Step now = null;
            foreach (Step step in Steps) if (step.When.IsMet(state)) now = step;
            return now;
        }

        internal static Quest Read(TextBlock b)
        {
            var steps = new List<Step>();
            foreach (string line in b.GetAll("걸음"))
            {
                string rest = line, when = "", place = "";
                if (rest.StartsWith("[", StringComparison.Ordinal))
                {
                    int close = rest.IndexOf(']');
                    when = rest.Substring(1, close - 1);
                    rest = rest.Substring(close + 1).Trim();
                }
                int at = rest.LastIndexOf('@');
                if (at >= 0) { place = rest.Substring(at + 1).Trim(); rest = rest.Substring(0, at).Trim(); }
                steps.Add(new Step { When = StoryCondition.Parse(when), Text = rest, PlaceName = place });
            }
            return new Quest
            {
                Name = b.Name, Kind = b.Get("갈래", "의뢰"), About = string.Join("\n", b.Body), Steps = steps,
                Shown = StoryCondition.Parse(b.Get("조건")), Ended = StoryCondition.Parse(b.Get("끝")),
            };
        }
    }

    /// <summary>천하도에만 있는 이름난 곳. 아직 갈 수 없다.</summary>
    public sealed class Landmark
    {
        public string Name { get; internal set; }
        public string Kind { get; internal set; }
        public string About { get; internal set; }
        public double Longitude { get; internal set; }
        public double Latitude { get; internal set; }
    }
}
