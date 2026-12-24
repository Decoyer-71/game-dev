using System.Collections.Generic;
using Jianghu.Core.Journey;
using NUnit.Framework;

namespace Jianghu.Tests.Journey
{
    public sealed class RiddleTests
    {
        private static JourneyState Begin(StoryLibrary library) => Playthrough.Begin(library, "정파", 3u);

        [Test]
        public void 차례대로_밝히면_석실이_열리고_틀리면_모두_꺼진다()
        {
            StoryLibrary library = StoryContentTests.Load();
            foreach (Riddle riddle in library.Riddles)
            {
                if (riddle.Neighbours) continue;
                JourneyState state = Begin(library);
                var lit = new HashSet<int>();
                Assert.IsTrue(library.IsSealed(state, riddle.Opens), riddle.Name);
                riddle.Touch(state, lit, riddle.Order[0]);
                Assert.AreEqual(RiddleTurn.Wrong, riddle.Touch(state, lit, riddle.Order[2]), riddle.Name);
                Assert.IsEmpty(lit);
                RiddleTurn last = RiddleTurn.Lit;
                foreach (int stone in riddle.Order) last = riddle.Touch(state, lit, stone);
                Assert.AreEqual(RiddleTurn.Solved, last, riddle.Name);
                Assert.IsFalse(library.IsSealed(state, riddle.Opens), riddle.Name);
            }
        }

        [Test]
        public void 실마리는_읽은_뒤에만_읽은_것으로_남는다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Begin(library);
            foreach (Riddle riddle in library.Riddles)
            {
                Assert.IsFalse(riddle.IsRead(state), riddle.Name);
                Assert.IsNotEmpty(riddle.Clue, riddle.Name);
                riddle.Study(state);
                Assert.IsTrue(riddle.IsRead(state), riddle.Name);
            }
        }

        [Test]
        public void 이웃이_함께_바뀌는_돌등은_반드시_풀_수_있다()
        {
            StoryLibrary library = StoryContentTests.Load();
            int seen = 0;
            foreach (Riddle riddle in library.Riddles)
            {
                if (!riddle.Neighbours) continue;
                seen++;
                bool solved = false;
                for (int pick = 1; pick < 1 << riddle.Stones.Count && !solved; pick++)
                {
                    JourneyState state = Begin(library);
                    var lit = new HashSet<int>();
                    for (int i = 0; i < riddle.Stones.Count; i++) if ((pick >> i & 1) == 1) solved |= riddle.Touch(state, lit, i) == RiddleTurn.Solved;
                }
                Assert.IsTrue(solved, riddle.Name);
            }
            Assert.Greater(seen, 0);
        }

        [Test]
        public void 닫힌_석실은_길_안내에_나오지_않는다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Begin(library);
            foreach (Riddle riddle in library.Riddles)
            {
                Assert.IsNull(library.WayTo(library.TownOf(riddle.PlaceName).Name, riddle.Opens, state), riddle.Name);
                state.SetMark(riddle.Mark, 1);
                Assert.IsNotNull(library.WayTo(library.TownOf(riddle.PlaceName).Name, riddle.Opens, state), riddle.Name);
            }
        }
    }
}
