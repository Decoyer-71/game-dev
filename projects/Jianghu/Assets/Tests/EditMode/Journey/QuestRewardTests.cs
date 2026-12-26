using System.Collections.Generic;
using Jianghu.Core.Journey;
using NUnit.Framework;

namespace Jianghu.Tests.Journey
{
    /// <summary>끝낸 의뢰에 무엇을 받았는지 적히는가. 솔씨 의뢰의 서책이 어디 갔는지 모르겠다는 점검에서 나왔다(2026-12-25).</summary>
    public sealed class QuestRewardTests
    {
        [Test]
        public void 끝낸_곁가지_의뢰는_받은_것을_말한다()
        {
            StoryLibrary library = StoryContentTests.Load();
            var silent = new List<string>();
            var told = new HashSet<string>();
            foreach (string background in new[] { "정파", "사파", "마교", "제천성" })
            {
                JourneyState state = Playthrough.Random(library, 7, 1.0, background, Playthrough.Seasoned(background)).State;
                foreach (Quest quest in library.Quests)
                {
                    if (quest.Kind == "본줄기" || !quest.IsFor(state) || quest.StatusOf(state) != QuestStatus.Done) continue;
                    told.Add(quest.Name);
                    if (library.RewardsOf(state, quest).Count == 0) silent.Add(background + " " + quest.Name);
                }
            }
            Assert.Greater(told.Count, 5);
            Assert.IsEmpty(silent, string.Join("\n", silent));
        }

        [Test]
        public void 끝내지_않은_의뢰는_받은_것이_없다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Playthrough.Begin(library, "정파", 3u);
            foreach (Quest quest in library.Quests)
                if (quest.StatusOf(state) != QuestStatus.Done) Assert.IsEmpty(library.RewardsOf(state, quest), quest.Name);
        }
    }
}
