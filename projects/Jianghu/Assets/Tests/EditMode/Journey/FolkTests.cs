using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Jianghu.Core.Journey;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>거리의 사람들 — 사이가 깊어지며 알게 되고 받는 것, 고을의 명성, 그리고 한 사람이 두 곳에 서지 않는 것.</summary>
    public class FolkTests
    {
        private static readonly string[] Backgrounds = { "정파", "사파", "마교", "제천성" };

        private static StoryLibrary Library => StoryContentTests.Load();

        private static JourneyState Begin(string background = "정파") => Playthrough.Begin(Library, background, 5u);

        private static JourneyState Reopen(JourneyState state) => JourneySave.Read(JourneySave.Write(state), StoryLibrary.FindArt, Library.Gears);

        private static void Befriend(JourneyState state, string who, int score)
        {
            while (Bond.Points(state, who) < score) state.AddMark(Bond.MarkOf(who), 1);
        }

        private static void Meet(JourneyState state, string who) => state.SetMark("첫인사:" + who, 1);

        // ─────────────── 사람 ───────────────

        [Test]
        public void 인연이_있는_사람은_모두_단계마다_소개와_보상이_있다()
        {
            foreach (Acquaintance kin in Library.Circle)
            {
                for (int level = 0; level < Bond.Names.Length; level++)
                {
                    int facts = 0, gifts = 0;
                    foreach (Fact fact in kin.Facts) if (fact.Level == level) facts++;
                    foreach (BondGift gift in kin.Gifts) if (gift.Level == level) gifts++;
                    Assert.GreaterOrEqual(facts, 1, kin.Name + " 의 " + Bond.Names[level] + " 소개가 없다.");
                    Assert.AreEqual(level == 0 ? 0 : 1, gifts, kin.Name + " 의 " + Bond.Names[level] + " 보상");
                }
                Assert.IsNotEmpty(kin.About, kin.Name + " 이 하는 일이 없다.");
                Assert.IsNotNull(Library.FameOf(kin.Town), kin.Name + " 이 딸린 고을에 명성이 없다 — " + kin.Town);
            }
        }

        [Test]
        public void 호감도는_백을_넘지_않고_지기에서_꼭_찬다()
        {
            JourneyState state = Begin();
            Assert.AreEqual(100, Bond.ScoreAt(3));
            Befriend(state, "철우", 40);
            Assert.AreEqual(100, Bond.Score(state, "철우"));
            state.SetMark(Bond.MarkOf("철우"), -5);
            Assert.AreEqual(0, Bond.Score(state, "철우"));
        }

        [Test]
        public void 만나기_전에는_아무것도_모르고_사이가_깊어질수록_더_안다()
        {
            JourneyState state = Begin();
            Acquaintance smith = Library.KnownAs("철우");
            Assert.IsFalse(smith.IsMet(state));
            Assert.IsEmpty(smith.Known(state));
            Meet(state, "철우");
            Assert.IsTrue(smith.IsMet(state));
            int[] needs = { 0, 3, 7, 12 };
            for (int level = 0; level < needs.Length; level++)
            {
                state.SetMark(Bond.MarkOf("철우"), needs[level]);
                Assert.AreEqual(level + 1, smith.Known(state).Count);
            }
        }

        [Test]
        public void 처음부터_꺼리거나_반기는_사람도_만나기_전에는_모른다([Values("정파", "사파", "마교", "제천성")] string background)
        {
            JourneyState state = Begin(background);
            foreach (Acquaintance kin in Library.Circle) Assert.IsFalse(kin.IsMet(state), kin.Name);
        }

        [Test]
        public void 단계의_보상은_한_번만_받고_이미_넘긴_옛_저장도_받는다()
        {
            JourneyState state = Begin();
            Acquaintance smith = Library.KnownAs("철우");
            Befriend(state, "철우", 12);          // 보상이 생기기 전에 이미 지기였던 저장
            state = Reopen(state);
            int taken = 0;
            for (BondGift gift = smith.NextGift(state); gift != null; gift = smith.NextGift(state))
            {
                Assert.IsNotEmpty(smith.Take(state, gift));
                Assert.Throws<InvalidOperationException>(() => smith.Take(state, gift));
                taken++;
            }
            Assert.AreEqual(3, taken);
            Assert.IsTrue(state.Has(Library.Gears["숯 묻은 가죽 앞치마"]));
            state = Reopen(state);
            Assert.IsNull(smith.NextGift(state), "저장했다 열면 또 받는다.");
        }

        [Test]
        public void 모든_보상을_실제로_건넬_수_있다([Values("정파", "사파", "마교", "제천성")] string background)
        {
            JourneyState state = Begin(background);
            foreach (Acquaintance kin in Library.Circle)
            {
                Befriend(state, kin.Name, 12);
                for (BondGift gift = kin.NextGift(state); gift != null; gift = kin.NextGift(state))
                    Assert.DoesNotThrow(() => kin.Take(state, gift), kin.Name);
            }
            foreach (Fame fame in Library.Fames) while (Library.NextTownGift(fame.Town, state) != null) Library.TakeTownGift(fame.Town, state);
            Assert.DoesNotThrow(() => Reopen(state));
        }

        [Test]
        public void 심득은_보상으로_적을_수_없다()
        {
            Assert.Throws<FormatException>(() => Boon.ReadAll("시험", "심득 1", Library));
            Assert.Throws<FormatException>(() => Boon.ReadAll("시험", "없는 물건 1", Library));
        }

        [Test]
        public void 다른_주인공만_만날_수_있는_사람은_목록에_없다()
        {
            Assert.IsFalse(Library.KnownAs("서리").IsFor(Begin("정파")));
            Assert.IsTrue(Library.KnownAs("서리").IsFor(Begin("마교")));
            Assert.IsFalse(Library.KnownAs("여울").IsFor(Begin("제천성")));
            Assert.IsTrue(Library.KnownAs("여울").IsFor(Begin("사파")));
        }

        // ─────────────── 명성 ───────────────

        [Test]
        public void 고을_사람과_모두_지기가_되면_명성이_꼭_찬다([Values("정파", "사파", "마교", "제천성")] string background)
        {
            JourneyState state = Begin(background);
            foreach (Fame fame in Library.Fames)
            {
                Assert.AreEqual(0, Library.FameLevel(fame.Town, state), fame.Town);
                Assert.IsNotEmpty(Library.CircleIn(fame.Town, state), fame.Town);
                foreach (Acquaintance kin in Library.CircleIn(fame.Town, state)) Befriend(state, kin.Name, 12);
                Assert.AreEqual(100, Library.FameIn(fame.Town, state), fame.Town);
                Assert.AreEqual(fame.Tiers.Count, Library.FameLevel(fame.Town, state), fame.Town);
            }
        }

        [Test]
        public void 명성이_오르면_값이_깎이고_단골_물건이_놓이고_보수가_는다()
        {
            JourneyState state = Begin();
            state.Place = "청하진";
            int inn = Library.InnPriceNow(state), wares = Library.WaresNow(state).Count, price = Library.PriceNow(state, 100);
            Assert.AreEqual(Library.Places["청하진"].InnPrice, inn);
            Assert.AreEqual(100, price);
            foreach (Acquaintance kin in Library.CircleIn("청하진", state)) Befriend(state, kin.Name, 12);
            Assert.Less(Library.PriceNow(state, 100), price);
            Assert.LessOrEqual(Library.InnPriceNow(state), inn);
            Assert.AreEqual(wares + 1, Library.WaresNow(state).Count);
            StoryLibrary.Notice paid = null;
            foreach (StoryLibrary.Notice notice in Library.Notices) if (notice.Town == "청하진" && notice.Reward.Contains("은전")) paid = notice;
            Assert.Greater(Library.ExtraFor(state, paid), 0);
            int silver = state.Silver, extra = Library.ExtraFor(state, paid);
            Assert.AreEqual(extra, Library.Settle(state, paid.Name));
            Assert.AreEqual(silver + extra, state.Silver);
            state.Place = "낙양";
            Assert.AreEqual(100, Library.PriceNow(state, 100), "청하진의 이름값이 낙양에서 통한다.");
        }

        [Test]
        public void 아무리_깎여도_사서_되팔아_돈을_벌_수_없다([Values("정파", "사파", "마교", "제천성")] string background)
        {
            JourneyState state = Begin(background);
            foreach (Acquaintance kin in Library.Circle)
            {
                Befriend(state, kin.Name, 12);
                for (BondGift gift = kin.NextGift(state); gift != null; gift = kin.NextGift(state)) kin.Take(state, gift);
            }
            foreach (Place place in Library.Places.Values)
            {
                if (!place.HasShop) continue;
                state.Place = place.Name;
                Assert.LessOrEqual(Library.ShopCut(state), StoryLibrary.MaxShopCut);
                foreach (Goods goods in Library.SundriesNow(state)) Assert.GreaterOrEqual(Library.PriceNow(state, goods.Price), goods.SellPrice, place.Name + " " + goods.Name);
                foreach (Gear gear in Library.WaresNow(state)) Assert.GreaterOrEqual(Library.PriceNow(state, gear.Price), new GearItem(gear, gear.Low).SellPrice, place.Name + " " + gear.Name);
            }
        }

        // ─────────────── 한 사람은 한 곳에만 ───────────────

        /// <summary>거리의 사람이 이야기에서도 기다려 둘이 되는 일이 있었다(2026-12-25). 네 주인공의 여정을 걸으며 걸음마다 센다.</summary>
        [Test]
        public void 어느_땅에서도_같은_사람이_두_번_서지_않는다([Values("정파", "사파", "마교", "제천성")] string background)
        {
            StoryLibrary library = Library;
            var found = new ConcurrentDictionary<string, int>();
            Parallel.For(0, 12, Playthrough.Hands, seed => Playthrough.Random(library, seed + 1, 0.75, background, "끝없는 길",
                state => { foreach (string twice in library.Doubles(state)) found.AddOrUpdate(twice, 1, (_, n) => n + 1); }));
            Assert.IsEmpty(found.Keys, string.Join("\n", found.Keys));
        }

        /// <summary>걸어서 닿지 못한 짝까지 전부 본다 — 이름난 사람이 기다리는 이야기마다, 그 이야기가 열린 때를 꾸며 놓고 센다.</summary>
        [Test]
        public void 이야기에_불려_간_사람은_같은_고을의_거리에_없다()
        {
            StoryLibrary library = Library;
            int pairs = 0;
            foreach (string background in Backgrounds)
                foreach (StoryScene scene in library.Scenes)
                {
                    if (scene.Automatic || scene.At == null || scene.PlaceName.Length == 0) continue;
                    foreach (string who in scene.Waiting)
                    {
                        if (!library.IsSomeone(who)) continue;
                        foreach (Passerby person in library.Folk)
                        {
                            if (!StoryLibrary.IsSame(person, who) || library.TownOf(person.PlaceName) != library.TownOf(scene.PlaceName)) continue;
                            JourneyState state = Begin(background);
                            if (!Prepare(library, scene, state)) continue;
                            state.Place = person.PlaceName;
                            if (library.IsBeside(library.CompanionOf(person), state)) continue;
                            pairs++;
                            Assert.IsFalse(library.FolkAt(state).Contains(person), background + ": " + person.Name + " 이 " + scene.Name + " 에도 서 있다.");
                        }
                    }
                }
            Assert.Greater(pairs, 0, "겹칠 뻔한 짝을 하나도 꾸미지 못했다. 시험이 아무것도 보지 않는다.");
        }

        /// <summary>기억을 이리저리 켜 보아 이야기가 열리는 때를 찾는다.</summary>
        private static bool Prepare(StoryLibrary library, StoryScene scene, JourneyState state)
        {
            var marks = new List<string>(new HashSet<string>(scene.Condition.MarksRead));
            for (int pick = 0; pick < 1 << Math.Min(marks.Count, 12); pick++)
            {
                for (int i = 0; i < marks.Count; i++) state.SetMark(marks[i], (pick >> i & 1) * 12);
                if (library.IsReady(scene, state)) return true;
            }
            return false;
        }

        [Test]
        public void 때에_따라_달라지는_사람도_한_번에_한_모습만_나온다([Values("정파", "사파", "마교", "제천성")] string background)
        {
            JourneyState state = Begin(background);
            foreach (Place place in Library.Places.Values)
            {
                state.Place = place.Name;
                var names = new HashSet<string>();
                foreach (Passerby person in Library.FolkAt(state)) if (person.HasBond) Assert.IsTrue(names.Add(person.BondName), place.Name + ": " + person.BondName);
            }
        }
    }
}
