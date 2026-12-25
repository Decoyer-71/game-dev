using System.Collections.Generic;
using Jianghu.Core.Journey;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>고을과 고을 사이의 길, 고을 게시판의 일감.</summary>
    public class RoadTests
    {
        [Test]
        public void 걸어서_가나_서둘러_가나_걸리는_날은_같다()
        {
            StoryLibrary library = StoryContentTests.Load();
            int walked = 0;
            foreach (Place road in library.Places.Values)
            {
                if (!road.IsRoad) continue;
                foreach (string from in road.Between)
                {
                    string to = road.Beyond(from);
                    JourneyState walk = At(library, from), ride = At(library, from);
                    library.Travel(ride, to);
                    Assert.AreSame(road, library.SetOut(walk, to));
                    Assert.IsNotNull(library.GateFrom(road, from), road.Name + ": 들어선 길목이 없다 — " + from);
                    library.Travel(walk, to);
                    Assert.AreEqual(ride.Day, walk.Day, road.Name);
                    Assert.AreEqual(library.TownOf(ride.Place).Name, library.TownOf(walk.Place).Name, road.Name);
                    Assert.IsNotNull(library.GateFrom(library.Places[walk.Place], road.Name), to + ": " + road.Name + " 에서 들어서는 길목이 없다.");
                    walked++;
                }
            }
            Assert.Greater(walked, 0);
        }

        [Test]
        public void 게시판의_일감은_맡으면_내려가고_일지에_남는다([Values("정파", "사파", "마교", "제천성")] string background)
        {
            StoryLibrary library = StoryContentTests.Load();
            int seen = 0;
            foreach (Place town in library.Places.Values)
            {
                JourneyState state = At(library, town.Name, background);
                List<StoryLibrary.Notice> board = library.NoticesAt(state);
                if (board.Count == 0) continue;
                seen++;
                StoryLibrary.Notice first = board[0];
                library.Take(state, first);
                Assert.IsTrue(library.HasTaken(state, first));
                Assert.IsFalse(library.NoticesAt(state).Contains(first), first.Name);
                Assert.IsTrue(library.Taken(state).Contains(first), first.Name);
                Assert.IsTrue(library.Places.ContainsKey(first.PlaceName), first.Name);
            }
            Assert.Greater(seen, 0);
        }

        private static JourneyState At(StoryLibrary library, string place, string background = "정파")
        {
            JourneyState state = Playthrough.Begin(library, background, 11u);
            state.Place = place;
            return state;
        }
    }
}
