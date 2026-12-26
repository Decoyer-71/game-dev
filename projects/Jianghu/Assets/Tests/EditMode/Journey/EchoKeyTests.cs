using System;
using Jianghu.Core.Journey;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>만상령 — 만상비에서 한 번 겨루는 값. 어디서 몇 개가 나오고, 옛 저장도 제 몫을 받는가.</summary>
    public class EchoKeyTests
    {
        private static StoryLibrary Library => StoryContentTests.Load();

        private static JourneyState Begin(string background = "정파", uint seed = 5u) => Playthrough.Begin(Library, background, seed);

        private static JourneyState Reopen(JourneyState state) => JourneySave.Read(JourneySave.Write(state), StoryLibrary.FindArt, Library.Gears);

        private static int Keys(JourneyState state) => state.CountOf(Library.EchoKey);

        /// <summary>비석에 만상령을 끼우고 싸움이 벌어지는 자리까지 간다.</summary>
        private static void Face(JourneyState state, FoeTemplate boss)
        {
            StoryRunner runner = Library.FaceEcho(state, boss, 1);
            while (runner.Beat != StoryBeat.Battle) runner.Next();
        }

        private static void TakeAll(JourneyState state, Acquaintance kin)
        {
            state.SetMark(Bond.MarkOf(kin.Name), 12);
            for (BondGift gift = kin.NextGift(state); gift != null; gift = kin.NextGift(state)) Library.TakeGift(state, kin, gift);
        }

        [Test]
        public void 누구와_사귀어도_단계마다_만상령이_있고_깊을수록_많다()
        {
            foreach (Acquaintance kin in Library.Circle)
            {
                int before = 0;
                foreach (BondGift gift in kin.Gifts)
                {
                    int keys = StoryLibrary.KeysIn(gift);
                    Assert.GreaterOrEqual(keys, 1, kin.Name + " " + Bond.Names[gift.Level]);
                    Assert.IsTrue(gift.Level == 3 || keys >= before, kin.Name + " 의 만상령이 도로 준다.");
                    Assert.Greater(gift.Boons.Count, gift.Level == 1 && kin.Name == "철우" || kin.Name == "조렴" ? 0 : 1, kin.Name + " " + Bond.Names[gift.Level] + " 에 그 사람다운 것이 없다.");
                    before = keys;
                }
            }
        }

        [Test]
        public void 한_바퀴의_만상령은_삼백_개가_넘는다([Values("정파", "사파", "마교", "제천성")] string background)
        {
            JourneyState state = Begin(background);
            int people = 0, notices = 0;
            foreach (Acquaintance kin in Library.Circle) if (kin.IsFor(state)) { TakeAll(state, kin); people++; }
            int gifts = Keys(state);
            foreach (StoryLibrary.Notice notice in Library.Notices) if (Library.HidesKey(state, notice)) notices++;
            TestContext.Progress.WriteLine(background + ": 사람 " + people + "명 " + gifts + "개, 공고 " + notices + " / " + Library.Notices.Count);
            Assert.That(gifts, Is.InRange(300, 450));
        }

        [Test]
        public void 처음_찾은_비석에서_하나를_줍고_두_번은_못_줍는다()
        {
            JourneyState state = Begin();
            Assert.IsFalse(Library.FindFirstKey(state), "겨룰 사람이 없으면 아직 줍지 않는다.");
            state.SetMark(StoryLibrary.BeatenMark("월영"), 1);
            Assert.IsTrue(Library.FindFirstKey(state));
            state = Reopen(state);
            Assert.IsFalse(Library.FindFirstKey(state));
            Assert.AreEqual(1, Keys(state));
        }

        [Test]
        public void 만상령이_없던_때에_보상을_받아_간_저장도_제_몫을_받는다()
        {
            JourneyState state = Begin();
            Acquaintance smith = Library.KnownAs("철우");
            state.SetMark(Bond.MarkOf("철우"), 7);
            state.SetMark("받음:철우:1", 1);
            state.SetMark("받음:철우:2", 1);
            state = Reopen(state);
            Assert.IsNull(smith.NextGift(state), "이미 받은 보상을 통째로 다시 주지 않는다.");
            int owed = StoryLibrary.KeysIn(smith.Gifts[0]) + StoryLibrary.KeysIn(smith.Gifts[1]);
            Assert.AreEqual(owed, Library.KeysDue(state, smith));
            Assert.AreEqual(owed, Library.TakeKeys(state, smith));
            Assert.AreEqual(owed, Keys(state));
            state = Reopen(state);
            Assert.AreEqual(0, Library.TakeKeys(state, smith));
            TakeAll(state, smith);
            Assert.AreEqual(owed + StoryLibrary.KeysIn(smith.Gifts[2]), Keys(state));
        }

        [Test]
        public void 지기는_열흘마다_하나씩_챙겨_준다()
        {
            JourneyState state = Begin();
            Acquaintance smith = Library.KnownAs("철우");
            state.SetMark(Bond.MarkOf("철우"), 12);
            Assert.AreEqual(-1, Library.DaysToKey(state, smith), "지기의 보상부터 받는다.");
            TakeAll(state, smith);
            int keys = Keys(state);
            Assert.AreEqual(0, Library.KeysDue(state, smith));
            state.PassDays(StoryLibrary.KeyDays - 1);
            Assert.AreEqual(1, Library.DaysToKey(state, smith));
            Assert.AreEqual(0, Library.TakeKeys(state, smith));
            state.PassDays(1);
            Assert.AreEqual(1, Library.TakeKeys(state, smith));
            Assert.AreEqual(0, Library.TakeKeys(state, smith));
            state.PassDays(StoryLibrary.KeyDays * 3);
            Assert.AreEqual(1, Library.TakeKeys(state, smith), "오래 비웠다고 쌓이지는 않는다.");
            Assert.AreEqual(keys + 2, Keys(state));
            state.SetMark(Bond.MarkOf("철우"), -3);
            state.PassDays(StoryLibrary.KeyDays);
            Assert.AreEqual(0, Library.TakeKeys(state, smith), "경계하는 사람은 챙겨 주지 않는다.");
        }

        [Test]
        public void 공고에는_이따금만_끼어_있고_마치면_들어온다()
        {
            int with = 0, all = 0;
            for (uint seed = 1; seed <= 200; seed++)
            {
                JourneyState state = Begin("정파", seed);
                foreach (StoryLibrary.Notice notice in Library.Notices)
                {
                    bool hides = Library.HidesKey(state, notice);
                    int before = Keys(state);
                    Library.Settle(state, notice.Name);
                    Assert.AreEqual(before + (hides ? 1 : 0), Keys(state), notice.Name);
                    all++;
                    if (hides) with++;
                }
            }
            Assert.That(with * 100 / all, Is.InRange(StoryLibrary.NoticeKeyChance - 4, StoryLibrary.NoticeKeyChance + 4));
        }

        [Test]
        public void 겨루기마다_만상령을_하나_쓴다()
        {
            JourneyState state = Begin();
            state.SetMark(StoryLibrary.BeatenMark("월영"), 1);
            FoeTemplate boss = Library.Foes["월영"];
            Assert.Throws<InvalidOperationException>(() => Face(state, boss), "만상령 없이 겨룬다.");
            state.Gain(Library.EchoKey, 2);
            Face(state, boss);
            Assert.AreEqual(1, Keys(state));
            Face(state, boss);
            Assert.AreEqual(0, Keys(state));
        }

        [Test]
        public void 겨루어도_날은_가지_않는다()
        {
            JourneyState state = Begin();
            state.SetMark(StoryLibrary.BeatenMark("월영"), 1);
            state.Gain(Library.EchoKey, 1);
            int day = state.Day;
            Face(state, Library.Foes["월영"]);
            Assert.AreEqual(day, state.Day);
        }
    }
}
