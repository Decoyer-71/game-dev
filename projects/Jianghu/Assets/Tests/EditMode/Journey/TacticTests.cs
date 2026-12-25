using System.Collections.Generic;
using Jianghu.Core.Characters;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>적의 자세와 초식 순서.</summary>
    public sealed class TacticTests
    {
        private static LearnedArt Art(string name) => new LearnedArt(StoryLibrary.FindArt(name),
            AlignmentCurve.SessionsToReach(Alignment.Orthodox, MartialStage.ProficiencyForStage(3)), Alignment.Orthodox);

        private static Combatant Me(string attack, int qi = 60) =>
            new Combatant("나", new CharacterStats(600, qi, 10, 5, 10), new Loadout(Art(attack), Art("음유심법"), Art("피신보")));

        private static CombatResolver.LiveBattle Start(FoeStance[] stances, string basic, params (TacticWhen when, string art)[] order)
        {
            var moves = new List<TacticMove>();
            foreach (var line in order) moves.Add(new TacticMove(line.when, Me(line.art)));
            var foe = new LiveFoe(new Combatant("적", new CharacterStats(2000, 40, 3, 5, 10), new Loadout(Art("벌중도법"))), stances: stances);
            return new CombatResolver.LiveBattle(Me(basic), new[] { foe }, new XorShiftRandom(5), 0, moves);
        }

        private static List<string> Used(CombatResolver.LiveBattle battle, int steps)
        {
            var used = new List<string>();
            for (int i = 0; i < steps && !battle.IsOver; i++)
                foreach (CombatLogEntry entry in battle.Step())
                    if (entry.Kind == CombatLogKind.Action && entry.ActorName == "나") used.Add(entry.ArtName);
            return used;
        }

        [Test]
        public void 자세의_상성은_꼬리를_문다()
        {
            foreach ((string art, FoeStance strong, FoeStance weak) in new[]
            {
                ("벌중도법", FoeStance.Guard, FoeStance.Flow), ("쾌풍절탈", FoeStance.Press, FoeStance.Guard), ("절정검법", FoeStance.Press, FoeStance.Guard),
                ("환혈참", FoeStance.Flow, FoeStance.Press), ("유독척", FoeStance.Flow, FoeStance.Press),
            })
            {
                MartialArt real = StoryLibrary.FindArt(art);
                Assert.AreEqual(StanceMatch.Strong, StanceRule.Of(real, strong), art);
                Assert.AreEqual(StanceMatch.Weak, StanceRule.Of(real, weak), art);
                Assert.AreEqual(StanceMatch.Even, StanceRule.Of(real, FoeStance.None), art);
                Assert.AreEqual(strong, StanceRule.StrongAgainst(real), art);
            }
        }

        [Test]
        public void 때가_맞는_초식이_나가고_아니면_기본_초식이다()
        {
            CollectionAssert.DoesNotContain(Used(Start(new[] { FoeStance.Press }, "절정검법", (TacticWhen.FoeGuards, "벌중도법")), 12), "벌중도법");
            CollectionAssert.Contains(Used(Start(new[] { FoeStance.Guard }, "절정검법", (TacticWhen.FoeGuards, "벌중도법")), 12), "벌중도법");
        }

        [Test]
        public void 위에_있는_줄이_먼저다()
        {
            List<string> used = Used(Start(new[] { FoeStance.Guard }, "절정검법", (TacticWhen.FoeGuards, "벌중도법"), (TacticWhen.FoeUntouched, "환혈참")), 2);
            Assert.AreEqual("벌중도법", used[0]);
        }

        [Test]
        public void 자세는_적의_차례마다_넘어간다()
        {
            CombatResolver.LiveBattle battle = Start(new[] { FoeStance.Guard, FoeStance.Flow }, "절정검법");
            FoeStance now = FoeStance.Guard;
            for (int i = 0; i < 12; i++)
            {
                Assert.AreEqual(now, battle.FoeStanceAt(0));
                bool foe = false;
                foreach (CombatLogEntry entry in battle.Step()) foe |= entry.Kind == CombatLogKind.Action && entry.ActorName == "적";
                if (foe) now = now == FoeStance.Guard ? FoeStance.Flow : FoeStance.Guard;
            }
        }

        [Test]
        public void 순서로_무엇을_내든_싸우는_사람은_기본_초식을_쥔_나다()
        {
            CombatResolver.LiveBattle battle = Start(new[] { FoeStance.Guard }, "절정검법", (TacticWhen.FoeGuards, "벌중도법"));
            Used(battle, 6);
            Assert.AreEqual("절정검법", battle.Hero.Loadout.Attack.Art.Name);
        }

        [Test]
        public void 허점을_찌르면_더_아프고_셈에_남는다()
        {
            CombatResolver.LiveBattle strong = Start(new[] { FoeStance.Guard }, "벌중도법"), weak = Start(new[] { FoeStance.Flow }, "벌중도법");
            Used(strong, 14);
            Used(weak, 14);
            Assert.Less(strong.FoeHealth(0), weak.FoeHealth(0));
            MoveTally tally = Find(strong), dull = Find(weak);
            Assert.Greater(tally.Strong, 0);
            Assert.AreEqual(0, tally.Weak);
            Assert.Greater(dull.Weak, 0);
            Assert.Greater(tally.Damage, 0);
        }

        [Test]
        public void 절초로_준_피해도_셈에_남는다()
        {
            var foe = new LiveFoe(new Combatant("적", new CharacterStats(2000, 40, 3, 5, 10), new Loadout(Art("벌중도법"))));
            var battle = new CombatResolver.LiveBattle(Me("벌중도법"), new[] { foe }, new XorShiftRandom(5), CombatResolver.LiveBattle.MaxMomentum);
            int dealt = 0;
            foreach (CombatLogEntry entry in battle.UseFinisher(ArtKind.Attack)) if (entry.Kind == CombatLogKind.Action) dealt += entry.Damage;
            MoveTally tally = Find(battle);
            Assert.Greater(dealt, 0);
            Assert.AreEqual(dealt, tally.Damage);
            Assert.AreEqual(1, tally.Uses);
        }

        private static MoveTally Find(CombatResolver.LiveBattle battle)
        {
            foreach (MoveTally tally in battle.Tallies) if (tally.ArtName == "벌중도법") return tally;
            return null;
        }

        [Test]
        public void 때를_여럿_걸면_모두_맞아야_나간다()
        {
            CollectionAssert.Contains(Used(With(TacticWhen.FoeGuards, TacticWhen.LoneFoe, TacticWhen.FrontRow), 12), "벌중도법");
            CollectionAssert.DoesNotContain(Used(With(TacticWhen.FoeGuards, TacticWhen.ManyFoes), 12), "벌중도법");
            CollectionAssert.DoesNotContain(Used(With(TacticWhen.FoeGuards, TacticWhen.RearRow), 12), "벌중도법");
            CollectionAssert.DoesNotContain(Used(With(), 12), "절정검법", "때를 하나도 걸지 않으면 언제나 나간다.");
        }

        private static CombatResolver.LiveBattle With(params TacticWhen[] whens)
        {
            var foe = new LiveFoe(new Combatant("적", new CharacterStats(2000, 40, 3, 5, 10), new Loadout(Art("벌중도법"))), stances: new[] { FoeStance.Guard });
            return new CombatResolver.LiveBattle(Me("절정검법", 4000), new[] { foe }, new XorShiftRandom(5), 0, new[] { new TacticMove(whens, Me("벌중도법", 4000)) });
        }

        [Test]
        public void 한_갈래에서는_때를_하나만_고른다()
        {
            IReadOnlyList<TacticWhen> whens = TacticRule.Toggle(new[] { TacticWhen.FoeGuards }, TacticWhen.FrontRow);
            whens = TacticRule.Toggle(whens, TacticWhen.FoeFlows);
            CollectionAssert.AreEquivalent(new[] { TacticWhen.FoeFlows, TacticWhen.FrontRow }, whens);
            CollectionAssert.AreEquivalent(new[] { TacticWhen.FrontRow }, TacticRule.Toggle(whens, TacticWhen.FoeFlows));
            CollectionAssert.AreEqual(whens, TacticRule.Read(TacticRule.Write(whens)));
            var grouped = new List<TacticWhen>();
            foreach (var group in TacticRule.Groups) grouped.AddRange(group.whens);
            CollectionAssert.AreEquivalent(TacticRule.All, grouped, "고를 수 없는 때가 있다.");
        }

        // ─────────────── 여정 ───────────────

        private static JourneyState Swordsman()
        {
            var state = new JourneyState("나", "청하진", 7);
            foreach (Gear weapon in TestWeapons.All.Values) state.Take(weapon);
            state.Learn(StoryLibrary.FindArt("절정검법"));
            state.Learn(StoryLibrary.FindArt("벌중도법"));
            return state;
        }

        [Test]
        public void 새로_배운_초식은_잘_듣는_자세를_노리는_줄로_들어간다()
        {
            JourneyState state = Swordsman();
            Assert.AreEqual("절정검법", state.EquippedIn(ArtKind.Attack).Art.Name);
            Assert.AreEqual(1, state.Tactics.Count);
            Assert.AreEqual(TacticWhen.FoeGuards, state.Tactics[0].Whens[0]);
        }

        [Test]
        public void 기본과_줄은_같은_초식을_두_번_쥐지_않는다()
        {
            JourneyState state = Swordsman();
            state.Equip(state.Find("벌중도법"));
            Assert.AreEqual("절정검법", state.Tactics[0].Art.Art.Name);
            state.SetTactic(0, TacticWhen.FoePresses, state.Find("벌중도법"));
            Assert.AreEqual("절정검법", state.EquippedIn(ArtKind.Attack).Art.Name);
            Assert.AreEqual("벌중도법", state.Tactics[0].Art.Art.Name);
        }

        [Test]
        public void 순서는_저장하고_되살린다()
        {
            JourneyState state = Swordsman();
            state.Learn(StoryLibrary.FindArt("환혈참"));
            state.SwapTactics();
            state.SetTactic(1, TacticWhen.FoeWorn, state.Tactics[1].Art);
            JourneyState back = JourneySave.Read(JourneySave.Write(state), StoryLibrary.FindArt, TestWeapons.All);
            Assert.AreEqual(2, back.Tactics.Count);
            for (int i = 0; i < 2; i++)
            {
                CollectionAssert.AreEqual(state.Tactics[i].Whens, back.Tactics[i].Whens);
                Assert.AreEqual(state.Tactics[i].Art.Art.Name, back.Tactics[i].Art.Art.Name);
            }
            back.ClearTactic(0);
            back.ClearTactic(0);
            Assert.AreEqual(0, JourneySave.Read(JourneySave.Write(back), StoryLibrary.FindArt, TestWeapons.All).Tactics.Count, "비운 순서는 비운 채로 남는다.");
        }

        [Test]
        public void 순서가_없던_때의_저장도_읽는다()
        {
            var old = new List<string>();
            foreach (string line in JourneySave.Write(Swordsman()).Split('\n')) if (!line.StartsWith("순서")) old.Add(line);
            JourneyState back = JourneySave.Read(string.Join("\n", old), StoryLibrary.FindArt, TestWeapons.All);
            Assert.AreEqual("절정검법", back.EquippedIn(ArtKind.Attack).Art.Name);
            Assert.AreEqual(1, back.Tactics.Count);
        }
    }
}
