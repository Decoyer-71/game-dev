using System;
using System.Collections.Generic;
using Jianghu.Core.Characters;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;
using NUnit.Framework;

namespace Jianghu.Tests.Journey
{
    /// <summary>함께 걷는 사람들 — 합류 · 이탈 · 함께 싸우기.</summary>
    public class CompanionTests
    {
        private static LearnedArt Art(string name, int stage = 3) =>
            new LearnedArt(MartialArtCatalog.ByName(name), AlignmentCurve.SessionsToReach(Alignment.Orthodox, MartialStage.ProficiencyForStage(stage)), Alignment.Orthodox);

        private static Combatant Man(string name, params string[] arts)
        {
            var worn = new List<LearnedArt>();
            foreach (string art in arts) worn.Add(Art(art));
            return new Combatant(name, CharacterStats.Starting(), new Loadout(worn.ToArray()));
        }

        private static CombatResolver.LiveBattle Start(uint seed, int crisisEvery, CrisisAnswer knack = CrisisAnswer.Block, LearnedArt signature = null)
        {
            var foes = new List<LiveFoe>();
            for (int i = 0; i < 3; i++) foes.Add(new LiveFoe(Man("적" + i, "벌중도법"), BattleRow.Front, crisisEvery, new[] { Art("벌중도법") }));
            var allies = new[] { new LiveAlly(Man("벗1", "절정검법"), null, BattleRow.Front, knack, signature), new LiveAlly(Man("벗2", "자쾌창법"), null, BattleRow.Front, knack, signature) };
            return new CombatResolver.LiveBattle(Man("나", "절정검법", "양화신공", "피신보"), foes, new XorShiftRandom(seed), 0, null, allies);
        }

        [Test]
        public void 동료도_제_차례에_움직이고_차례표에_보인다()
        {
            CombatResolver.LiveBattle battle = Start(3, 0);
            battle.Step();
            CollectionAssert.IsSubsetOf(new[] { -3, -2, -1 }, battle.Upcoming(12));
            var moved = new HashSet<string>();
            for (int i = 0; i < 12 && !battle.IsOver; i++) foreach (CombatLogEntry entry in battle.Step()) moved.Add(entry.ActorName);
            CollectionAssert.IsSubsetOf(new[] { "벗1", "벗2" }, moved);
        }

        /// <summary>이 살초는 비켜야 하는 무거운 초식이다.</summary>
        [Test]
        public void 동료를_노린_살초는_대신_받거나_맡긴다()
        {
            bool stood = false, trusted = false;
            for (uint seed = 1; seed < 40 && !(stood && trusted); seed++)
            {
                CombatResolver.LiveBattle battle = Start(seed, 2, CrisisAnswer.Dodge);
                while (battle.Phase == LiveBattlePhase.Fighting) battle.Step();
                if (battle.Phase != LiveBattlePhase.Crisis || battle.CrisisAllyIndex < 0) continue;
                int marked = battle.CrisisAllyIndex, before = battle.AllyHealth(marked), mine = battle.HeroHealth;
                if (!stood)
                {
                    stood = true;
                    battle.Answer(CrisisAnswer.Block);
                    Assert.AreEqual(before, battle.AllyHealth(marked), "내가 대신 받았는데 동료가 다쳤다");
                    Assert.Less(battle.HeroHealth, mine);
                    continue;
                }
                trusted = true;
                Assert.AreEqual(CrisisGrade.Good, battle.GradeOfAlly());
                battle.Entrust();
                Assert.AreEqual(before, battle.AllyHealth(marked));
                Assert.AreEqual(mine, battle.HeroHealth);
            }
            Assert.IsTrue(stood && trusted);
        }

        [Test]
        public void 나를_노린_살초는_맡길_수_없다()
        {
            for (uint seed = 1; seed < 40; seed++)
            {
                CombatResolver.LiveBattle battle = Start(seed, 2);
                while (battle.Phase == LiveBattlePhase.Fighting) battle.Step();
                if (battle.Phase != LiveBattlePhase.Crisis || battle.CrisisAllyIndex >= 0) continue;
                Assert.Throws<InvalidOperationException>(() => battle.Entrust());
                return;
            }
            Assert.Fail("나를 노린 살초가 한 번도 없었다");
        }

        [Test]
        public void 합공은_둘이_한_번씩_치고_기세를_비운다()
        {
            CombatResolver.LiveBattle battle = Start(5, 0, signature: Art("존풍쾌절"));
            while (!battle.IsOver && !battle.CanUseUnison(0)) battle.Step();
            Assert.IsTrue(battle.CanUseUnison(0));
            IReadOnlyList<CombatLogEntry> log = battle.UseUnison(0);
            Assert.AreEqual("나", log[0].ActorName);
            Assert.IsTrue(log[log.Count - 1].ActorName == "벗1" && log[log.Count - 1].ArtName == "존풍쾌절" || battle.Phase == LiveBattlePhase.Won);
            Assert.AreEqual(0, battle.Momentum);
            Assert.IsFalse(battle.CanUseUnison(0));
        }

        [Test]
        public void 동료가_쓰러져도_싸움은_이어지고_내가_쓰러지면_진다()
        {
            bool fallen = false, lost = false;
            for (uint seed = 1; seed < 200 && !(fallen && lost); seed++)
            {
                CombatResolver.LiveBattle battle = Start(seed, 0);
                while (!battle.IsOver)
                {
                    battle.Step();
                    if (battle.Phase == LiveBattlePhase.Fighting && battle.AllyHealth(0) <= 0) { fallen = true; Assert.IsFalse(battle.CanUseUnison(0)); }
                    if (battle.HeroHealth <= 0) Assert.AreEqual(LiveBattlePhase.Lost, battle.Phase);
                }
                lost |= battle.HeroHealth <= 0 && battle.AllyHealth(0) + battle.AllyHealth(1) > 0;
            }
            Assert.IsTrue(fallen && lost);
        }

        // ─────────────── 합류와 이탈 ───────────────

        private static JourneyState Friends(StoryLibrary library, params string[] names)
        {
            JourneyState state = Playthrough.Begin(library, "정파", 5u);
            foreach (string name in names)
            {
                state.SetMark(Bond.MarkOf(name), 12);
                library.CompanionOf(name).SetWith(state, true);
            }
            return state;
        }

        [Test]
        public void 한_싸움에는_둘까지_나서고_쉬던_사람을_부르면_한_사람이_비켜_준다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Friends(library, "하연", "한 사공", "원정");
            Assert.AreEqual(3, state.MarkOf(Companion.CountMark));
            Assert.AreEqual(2, library.Party(state).Count);
            Companion third = library.CompanionOf("원정");
            Assert.IsFalse(library.Party(state).Contains(third));
            library.TogglePick(state, third);
            Assert.AreEqual(2, library.Party(state).Count);
            Assert.IsTrue(library.Party(state).Contains(third));
            library.TogglePick(state, third);
            Assert.AreEqual(1, library.Party(state).Count);
        }

        [Test]
        public void 함께_걷는_사람은_어느_고을에나_있고_떠나면_제자리로_돌아간다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Friends(library, "하연");
            state.Place = "낙양";
            Assert.IsTrue(library.FolkAt(state).Exists(p => p.BondName == "하연"));
            state.SetMark("원한:화산파", 1);
            List<(Companion who, string word)> left = library.PartWays(state);
            Assert.AreEqual(1, left.Count);
            Assert.IsNotEmpty(left[0].word);
            Assert.AreEqual(0, state.MarkOf(Companion.CountMark));
            Assert.IsFalse(library.FolkAt(state).Exists(p => p.BondName == "하연"));
        }

        [Test]
        public void 동료는_주인공을_따라_자라고_지기가_되어야_절초를_싣는다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Friends(library, "하연");
            Companion who = library.CompanionOf("하연");
            LiveAlly early = who.ToAlly(state);
            Assert.IsNotNull(early.Signature);
            state.SetMark(Bond.MarkOf("하연"), 7);
            Assert.IsNull(who.ToAlly(state).Signature);
            state.Learn(MartialArtCatalog.ByName("절정검법"));
            state.EarnLore(4000);
            foreach (LearnedArt art in new List<LearnedArt>(state.Arts)) while (state.CanTrain(art)) state.Train(art);
            LiveAlly late = who.ToAlly(state);
            Assert.Greater(late.Fighter.Loadout.Attack.Stage, early.Fighter.Loadout.Attack.Stage);
        }

        /// <summary>셋이 나서는 싸움은 누구와 가도 해볼 만하고, 누구와 가도 질 수 있다.</summary>
        [Test]
        public void 황하삼웅은_누구와_가도_해볼_만하다([Values("정파", "사파", "마교")] string background)
        {
            StoryLibrary library = StoryContentTests.Load();
            var names = new[] { "하연", "한 사공", "원정" };
            for (int skip = 0; skip < names.Length; skip++)
            {
                int won = 0, all = 0, levels = 0;
                for (int seed = 1; seed <= 60; seed++)
                {
                    JourneyState state = Playthrough.Random(library, seed, 0.6, background).State;
                    state.Heal(100); levels += state.Level;
                    for (int i = 0; i < names.Length; i++)
                    {
                        state.SetMark(Bond.MarkOf(names[i]), 8);
                        library.CompanionOf(names[i]).SetWith(state, i != skip);
                    }
                    state.SetMark("삼웅_만남", 1);
                    foreach (string grudge in new[] { "악명", "원한:화산파", "원한:소림사", "원한:장강수로채" }) state.SetMark(grudge, 0);
                    Assert.AreEqual(2, library.Party(state).Count);
                    var runner = new StoryRunner(library, state, library.SceneOf("삼웅과 다시 겨루다"));
                    while (runner.Beat != StoryBeat.Battle) runner.Next();
                    Assert.AreEqual(2, runner.Battle.AllyCount);
                    Playthrough.Fight(runner.Battle, new XorShiftRandom((uint)seed * 31u + 7u), 0.6);
                    all++;
                    if (runner.Battle.Phase == LiveBattlePhase.Won) won++;
                }
                TestContext.WriteLine(background + " · 쉬는 사람 " + names[skip] + " — " + won * 100 / all + "% · 레벨 " + levels / all);
                Assert.That(won * 100 / all, Is.InRange(50, 98), names[skip] + " 빼고");
            }
        }
    }
}
