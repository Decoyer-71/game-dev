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

            /// <summary>다음 걸음으로 넘어가려고 모으는 것. 모으는 일이 아니면 null.</summary>
            internal StoryCondition Gathers;

            /// <summary>지금까지 모은 만큼을 붙인 말 — 「달아난 닭 세 마리 (1/3)」.</summary>
            public string TextFor(JourneyState state) => Gathers == null ? Text : Text + " (" + Math.Min(Gathers.Goal, Gathers.Counter(state)) + "/" + Gathers.Goal + ")";

            /// <summary>가야 할 곳. 정해지지 않았으면 비어 있다.</summary>
            public string PlaceName { get; internal set; }
        }

        public string Name { get; internal set; }
        public string Kind { get; internal set; }
        public string About { get; internal set; }
        internal StoryCondition Shown, Ended, Whose;
        internal IReadOnlyList<Step> Steps;

        /// <summary>이 주인공이 할 수 있는 일인가. 의뢰와 소문은 배경에 따라 갈린다.</summary>
        public bool IsFor(JourneyState state) => Whose.IsMet(state);

        public QuestStatus StatusOf(JourneyState state) =>
            !IsFor(state) ? QuestStatus.Hidden : Ended.IsMet(state) ? QuestStatus.Done : Shown.IsMet(state) ? QuestStatus.Open : QuestStatus.Hidden;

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
                (StoryCondition when, string rest) = StoryCondition.Split(line);
                string place = "";
                int at = rest.LastIndexOf('@');
                if (at >= 0) { place = rest.Substring(at + 1).Trim(); rest = rest.Substring(0, at).Trim(); }
                steps.Add(new Step { When = when, Text = rest, PlaceName = place });
            }
            for (int i = 0; i + 1 < steps.Count; i++) if (steps[i + 1].When.Counter != null) steps[i].Gathers = steps[i + 1].When;
            return new Quest
            {
                Name = b.Name, Kind = b.Get("갈래", "의뢰"), About = string.Join("\n", b.Body), Steps = steps,
                Whose = b.Get("배경").Length > 0 ? StoryCondition.Parse("배경=" + b.Get("배경")) : StoryCondition.Always,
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
