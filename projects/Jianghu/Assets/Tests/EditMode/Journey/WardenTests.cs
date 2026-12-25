using System.Collections.Generic;
using System.Linq;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>잠긴 주인공 은휴 — 여는 조건 · 성향과 따로 적는 배경 · 어디서나 배우되 9성이 끝인 몸.</summary>
    public class WardenTests
    {
        private static StoryLibrary Library => StoryContentTests.Load();
        private static JourneyState Warden() => Playthrough.Begin(Library, "제천성", 7u);

        [Test]
        public void 주인공은_모두_지쳤을_때_할_말이_있다()
        {
            foreach (Protagonist hero in StoryContentTests.Load().Heroes) Assert.IsNotEmpty(hero.WearyWords, hero.Name);
        }

        [Test]
        public void 은휴만_잠겨_있고_다른_사람으로_엔딩을_봐야_열린다()
        {
            Protagonist warden = Library.HeroOf("제천성");
            Assert.AreEqual(new[] { "제천성" }, Library.Heroes.Where(h => h.Locked).Select(h => h.Background).ToArray());
            foreach ((string side, string end) in new[] { ("정파", "매화_매듭"), ("사파", "사파2_끝"), ("마교", "마교2_끝") })
            {
                JourneyState state = Playthrough.Begin(Library, side, 3u);
                state.SetMark(end, 1);
                state.SetMark("은휴_만남", 1);
                Assert.IsFalse(warden.OpenedBy(state), side + " — 장이 끝났을 뿐 엔딩이 아니다.");
                state.SetMark("엔딩", 1);
                Assert.IsTrue(warden.OpenedBy(state), side);
            }
        }

        /// <summary>만나는 장면이 곁가지에 있으면 고르는 화면의 그림자가 누구인지 모르는 채 엔딩에 닿는다.</summary>
        [TestCase("정파", "매화_매듭")]
        [TestCase("사파", "사파2_끝")]
        [TestCase("마교", "마교2_끝")]
        public void 둘째_장을_마친_사람은_누구나_은휴를_만났다(string side, string end)
        {
            Playthrough[] runs = Playthrough.Many(Library, 12, 0.6, side, end);
            for (int seed = 1; seed <= 12; seed++)
            {
                Playthrough run = runs[seed - 1];
                Assert.IsNotNull(run.Ending, side + " 시드 " + seed);
                Assert.Greater(run.State.MarkOf("은휴_만남"), 0, side + " 시드 " + seed);
            }
        }

        [Test]
        public void 배경은_저장에_남고_배경이_없던_저장은_성향으로_읽는다()
        {
            JourneyState state = Warden();
            Assert.AreEqual(Alignment.Orthodox, state.Alignment);
            string saved = JourneySave.Write(state);
            Assert.AreEqual("제천성", Library.Restore(saved).Background);
            Assert.IsTrue(Library.Restore(saved).Growth.Roams);

            string old = string.Join("\n", saved.Split('\n').Select(line => line.StartsWith("무인") ? line.TrimEnd('\r').Substring(0, line.TrimEnd('\r').Length - "제천성".Length - 1) : line));
            Assert.AreEqual("정파", Library.Restore(old).Background);
        }

        [Test]
        public void 은휴는_어느_문파의_무공이든_배우지만_절대비기는_못_배운다()
        {
            JourneyState warden = Warden(), other = Playthrough.Begin(Library, "정파", 7u);
            var barred = new List<string>();
            foreach (MartialArt art in MartialArtCatalog.All)
            {
                if (art.School == null || art.Secret != null) continue;
                if (!Affinity.CanLearn(warden, art)) barred.Add(art.Name);
            }
            Assert.IsEmpty(barred);
            MartialArt far = MartialArtCatalog.All.First(a => a.School == "화산파" && a.Secret == null);
            Assert.AreEqual(Affinity.StrangeStage, Affinity.MaxStage(Affinity.Of(warden, far)));
            Assert.IsTrue(MartialArtCatalog.All.Where(a => a.Secret != null && a.School != "제천성").All(a => !Affinity.CanLearn(warden, a)));
            Assert.IsFalse(Affinity.CanLearn(other, MartialArtCatalog.All.First(a => a.School == "천마신교")));
        }
    }
}
