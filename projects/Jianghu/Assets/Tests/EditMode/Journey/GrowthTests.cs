using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>몸이 자라는 법 — 경험 · 레벨 · 삼단전 · 운기조식의 대성공 · 레벨이 없던 때의 저장.</summary>
    public class GrowthTests
    {
        private static JourneyState HeroOf(string background, uint seed = 7u) => Playthrough.Begin(StoryContentTests.Load(), background, seed);

        [Test]
        public void 경험이_차면_레벨이_오르고_남은_것은_이어진다()
        {
            var state = new JourneyState("무명", "청하진", 7u);
            int first = state.ExpNeeded;
            Assert.AreEqual(0, state.EarnExp(first - 1));
            Assert.AreEqual(1, state.EarnExp(4));
            Assert.AreEqual(3, state.Exp);
            Assert.Greater(state.ExpNeeded, first, "높이 오를수록 더 든다.");
            state.EarnExp(1000000);
            Assert.AreEqual(JourneyState.MaxLevel, state.Level);
            Assert.AreEqual(0, state.Exp);
        }

        [Test]
        public void 위지헌은_세_단전이_두_배로_자라고_일곱_할만_꺼내_쓴다()
        {
            JourneyState plain = new JourneyState("무명", "청하진", 7u), sealedOne = HeroOf("마교");
            foreach (JourneyState each in new[] { plain, sealedOne }) while (each.Level < 21) each.EarnExp(each.ExpNeeded);
            foreach (Dantian which in new[] { Dantian.Upper, Dantian.Middle, Dantian.Lower })
            {
                int gift = sealedOne.MarkOf(Growth.BonusMark(which));
                Assert.AreEqual(2 * plain.DantianOf(which), sealedOne.DantianOf(which) - gift);
                Assert.AreEqual(sealedOne.DantianOf(which) * 70 / 100, sealedOne.ReleasedOf(which));
            }
        }

        [Test]
        public void 세_주인공은_자라는_결이_서로_다르다()
        {
            var seen = new HashSet<string>();
            foreach (Protagonist hero in StoryContentTests.Load().Heroes)
            {
                Growth g = HeroOf(hero.Background).Growth;
                Assert.IsNotEmpty(g.Traits, hero.Name);
                TellsTruth(hero.Name, g);
                Assert.IsTrue(seen.Add(g.RateOf(Dantian.Upper) + "/" + g.RateOf(Dantian.Middle) + "/" + g.RateOf(Dantian.Lower)), hero.Name);
            }
        }

        [Test]
        public void 단전마다_자라는_능력이_다르다()
        {
            var state = new JourneyState("무명", "청하진", 7u);
            var before = state.WholeStats;
            state.Deepen(Dantian.Upper, 50);
            Assert.Greater(state.WholeStats.Agility, before.Agility);
            Assert.AreEqual(before.Attack, state.WholeStats.Attack);
            state.Deepen(Dantian.Middle, 50);
            Assert.Greater(state.WholeStats.Attack, before.Attack);
            Assert.AreEqual(before.MaxHealth, state.WholeStats.MaxHealth);
            Assert.AreEqual(25, state.WholeStats.Ardor, "기백은 중단전의 절반이다.");
            Assert.AreEqual(before.MaxQi, state.WholeStats.MaxQi);
            state.Deepen(Dantian.Lower, 50);
            Assert.Greater(state.WholeStats.MaxHealth, before.MaxHealth);
            Assert.Greater(state.WholeStats.Defense, before.Defense);
            Assert.AreEqual(before.MaxQi + 10, state.WholeStats.MaxQi);
        }

        [Test]
        public void 상단전이_깊으면_심득이_덜_들고_실전에서_더_는다()
        {
            JourneyState dull = new JourneyState("무명", "청하진", 7u), keen = new JourneyState("무명", "청하진", 7u);
            keen.Deepen(Dantian.Upper, 80);
            var arts = new List<LearnedArt>();
            foreach (JourneyState each in new[] { dull, keen })
            {
                LearnedArt art = each.Learn(StoryLibrary.FindArt("양화신공"));
                each.EarnLore(500);
                while (art.Stage < 6) each.Train(art);
                each.Equip(art);
                arts.Add(art);
            }
            Assert.AreEqual(0, dull.Comprehension);
            Assert.AreEqual(40, keen.Comprehension);
            Assert.AreEqual(6, dull.TrainCost(arts[0]));
            Assert.AreEqual(4, keen.TrainCost(arts[1]));
            Assert.Greater(keen.Lore, dull.Lore, "같은 성까지 오르는 데 심득이 덜 든다.");
            int before = arts[0].TrainingSessions, wise = arts[1].TrainingSessions;
            dull.LearnFromBattle(10);
            keen.LearnFromBattle(10);
            Assert.AreEqual(10, arts[0].TrainingSessions - before);
            Assert.AreEqual(14, arts[1].TrainingSessions - wise);
        }

        [Test]
        public void 대성공은_한_성을_더_올리고_단전을_깊게_한다()
        {
            var state = new JourneyState("무명", "청하진", 7u);
            LearnedArt art = state.Learn(StoryLibrary.FindArt("절정검법"));
            state.EarnLore(100);
            int stage = art.Stage, lore = state.Lore, cost = state.TrainCost(art), deep = state.DantianOf(Dantian.Middle);
            state.Train(art, true);
            Assert.AreEqual(stage + 2, art.Stage);
            Assert.AreEqual(lore - cost, state.Lore, "더 오른 한 성은 값을 받지 않는다.");
            Assert.AreEqual(deep + 1, state.DantianOf(Dantian.Middle));
        }

        [Test]
        public void 대성공은_저장을_되돌려도_바뀌지_않고_말한_확률만큼_나온다()
        {
            int great = 0;
            const int tries = 4000;
            int chance = 0;
            for (uint i = 1; i <= tries; i++)
            {
                var state = new JourneyState("무명", "청하진", i * 7919u);
                state.EarnLore((int)(i % 50));
                chance = state.GreatChance;
                bool once = state.WillBeGreat();
                Assert.AreEqual(once, state.WillBeGreat());
                if (once) great++;
            }
            Assert.AreEqual(chance, great * 100.0 / tries, 3.0);
        }

        [Test]
        public void 레벨과_단전은_저장했다_되살려도_같다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = HeroOf("마교");
            state.EarnExp(400);
            state.Deepen(Dantian.Upper, 3);
            JourneyState back = JourneySave.Read(JourneySave.Write(state), StoryLibrary.FindArt, library.Gears, a => library.HeroOf(a).Growth);
            Assert.AreEqual(state.Level, back.Level);
            Assert.AreEqual(state.Exp, back.Exp);
            Assert.AreEqual(state.ReleasedOf(Dantian.Upper), back.ReleasedOf(Dantian.Upper));
        }

        [Test]
        public void 레벨이_없던_때의_저장도_깨달은_만큼_자란_채로_읽는다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = HeroOf("정파");
            state.Awaken(2);
            var kept = new List<string>();
            foreach (string line in JourneySave.Write(state).Split('\n')) if (!line.StartsWith("레벨\t")) kept.Add(line);
            JourneyState back = JourneySave.Read(string.Join("\n", kept), StoryLibrary.FindArt, library.Gears, a => library.HeroOf(a).Growth);
            Assert.AreEqual(state.Realm, back.Realm);
            Assert.AreEqual(state.Level, back.Level);
        }

        [Test]
        public void 맞수는_나보다_약해지지_않으려고_벼르고_나온다()
        {
            int eager = 0;
            foreach (FoeTemplate foe in StoryContentTests.Load().Foes.Values)
            {
                int calm = foe.Create(foe.Name, 1).Fighter.Stats.MaxHealth, late = foe.Create(foe.Name, 40).Fighter.Stats.MaxHealth;
                Assert.GreaterOrEqual(late, calm, foe.Name);
                if (late > calm) eager++;
            }
            Assert.Greater(eager, 0, "아무도 벼르지 않는다 — 「맞수」 가 읽히지 않는다.");
        }

        [Test]
        public void 동료의_특성이_적힌_대로_자란다()
        {
            foreach (Companion who in StoryContentTests.Load().Companions) { Assert.IsNotEmpty(who.Growth.Traits, who.Name); TellsTruth(who.Name, who.Growth); }
        }

        /// <summary>카드에 적힌 숫자가 실제로 자라는 빠르기와 같은가.</summary>
        private static void TellsTruth(string who, Growth g)
        {
            foreach (Trait trait in g.Traits)
                foreach (Dantian each in new[] { Dantian.Upper, Dantian.Middle, Dantian.Lower })
                    if (trait.Effect.StartsWith(Growth.Names[(int)each] + " 성장"))
                        Assert.AreEqual(Growth.Names[(int)each] + " 성장 " + (g.RateOf(each) - 100).ToString("+0;-0") + "%", trait.Effect, who + " · " + trait.Name);
        }
    }
}
