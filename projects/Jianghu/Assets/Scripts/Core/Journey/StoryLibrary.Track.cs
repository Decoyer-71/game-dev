using System;
using System.Collections.Generic;

namespace Jianghu.Core.Journey
{
    /// <summary>마을 화면에 띄우는 일 하나 — 본줄기이거나, 맡아서 하고 있는 의뢰 · 공고 · 배움이다.</summary>
    public sealed class Track
    {
        public string Name { get; internal set; }
        public string Kind { get; internal set; }
        public bool IsMain => Kind == StoryLibrary.MainKind;

        /// <summary>지금 할 일. 없으면 비어 있다.</summary>
        public string Text { get; internal set; } = "";

        /// <summary>가야 할 곳. 정해지지 않았으면 비어 있다.</summary>
        public string PlaceName { get; internal set; } = "";

        /// <summary>모으는 일이면 지금까지 모은 수와 모을 수. 아니면 모을 수가 0 이다.</summary>
        public int Count { get; internal set; }
        public int Goal { get; internal set; }
    }

    // 지금 좇는 일들. 일지에서 고른 것이 앞서고, 고르지 않은 자리는 맡은 차례로 채운다.
    public sealed partial class StoryLibrary
    {
        public const string MainKind = "본줄기";

        /// <summary>본줄기 하나 밑에 함께 띄우는 일의 수(2026-12-26 사용자 지시).</summary>
        public const int MostSides = 3;

        private static string FollowMark(string name) => "좇는일:" + name;

        /// <summary>언제 고른 일인가. 클수록 나중이고, 고르지 않았으면 0 이다.</summary>
        private static int FollowedAt(JourneyState state, string name) => state.MarkOf(FollowMark(name));

        /// <summary>이 일을 앞에 띄운다. 먼저 고른 것들은 한 칸씩 물러난다. 끝난 일의 표시는 거둔다.</summary>
        public void Follow(JourneyState state, string name)
        {
            int last = 0;
            foreach (Quest quest in quests) if (quest.StatusOf(state) != QuestStatus.Open && FollowedAt(state, quest.Name) != 0) state.SetMark(FollowMark(quest.Name), 0);
            foreach (Track each in Going(state)) last = Math.Max(last, FollowedAt(state, each.Name));
            state.SetMark(FollowMark(name), last + 1);
        }

        /// <summary>가장 나중에 고른 일. 고른 것이 없으면 열린 본줄기, 그것도 없으면 맨 앞의 열린 일이다. 표지판이 이 길을 가리킨다.</summary>
        public Quest Tracked(JourneyState state)
        {
            Quest best = null;
            foreach (Quest quest in quests)
            {
                if (quest.StatusOf(state) != QuestStatus.Open) continue;
                int mine = FollowedAt(state, quest.Name), other = best == null ? 0 : FollowedAt(state, best.Name);
                if (best == null || mine > other || mine == other && best.Kind != MainKind && quest.Kind == MainKind) best = quest;
            }
            return best;
        }

        /// <summary>마을 화면에 띄울 일들 — 본줄기 하나와, 맡아서 하고 있는 일 셋까지.</summary>
        public List<Track> Tracks(JourneyState state)
        {
            List<Track> all = Going(state), shown = new List<Track>();
            // 정렬은 같은 것끼리의 차례를 지키지 않으므로 원래 자리까지 견준다
            var order = new List<Track>(all);
            order.Sort((a, b) =>
            {
                int by = FollowedAt(state, b.Name).CompareTo(FollowedAt(state, a.Name));
                if (by == 0) by = (a.Kind == "소문").CompareTo(b.Kind == "소문");           // 소문은 맡은 일이 아니라 들은 말이다. 자리가 남을 때만 띄운다
                return by != 0 ? by : all.IndexOf(a).CompareTo(all.IndexOf(b));
            });
            Track main = order.Find(t => t.IsMain);
            if (main != null) shown.Add(main);
            foreach (Track each in order) if (!each.IsMain && shown.FindAll(t => !t.IsMain).Count < MostSides) shown.Add(each);
            return shown;
        }

        /// <summary>벌여 놓은 일 모두.</summary>
        private List<Track> Going(JourneyState state)
        {
            var all = new List<Track>();
            foreach (Quest quest in quests)
            {
                if (quest.StatusOf(state) != QuestStatus.Open) continue;
                var track = new Track { Name = quest.Name, Kind = quest.Kind };
                Quest.Step step = quest.Now(state);
                if (step != null)
                {
                    track.Text = step.Text;
                    track.PlaceName = step.PlaceName;
                    if (step.Gathers != null) { track.Goal = step.Gathers.Goal; track.Count = Math.Max(0, Math.Min(track.Goal, step.Gathers.Counter(state))); }
                }
                all.Add(track);
            }
            foreach (Notice job in Taken(state)) all.Add(new Track { Name = job.Name, Kind = "공고", PlaceName = job.PlaceName });
            foreach (StoryScene lesson in Unlearned(state)) all.Add(new Track { Name = lesson.Title, Kind = "배움", PlaceName = lesson.PlaceName });
            return all;
        }
    }
}
