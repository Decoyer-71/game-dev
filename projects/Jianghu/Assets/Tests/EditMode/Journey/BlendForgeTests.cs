using System;
using System.Collections.Generic;
using System.Linq;
using Jianghu.Core.Characters;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>남는 것을 쓰는 길 — 구결 혼합과 장비의 합성 · 강화. 그리고 치지 않는 절초 둘.</summary>
    public class BlendForgeTests
    {
        private static StoryLibrary Library => StoryContentTests.Load();
        private static JourneyState Veteran(string background = "정파") => Playthrough.Random(Library, 3, 0.6, background, Playthrough.Seasoned(background)).State;

        // ─────────────── 구결 혼합 ───────────────

        [Test]
        public void 처음에는_섞을_수_없고_이야기를_걷다_보면_열린다()
        {
            foreach (string background in new[] { "정파", "사파", "마교", "제천성" })
            {
                JourneyState fresh = Playthrough.Begin(Library, background, 3u);
                JourneyState old = Veteran(background);
                TestContext.WriteLine(background + "  처음 " + fresh.ReleasedOf(Dantian.Upper) + "  레벨 " + old.Level + "  끝 " + old.ReleasedOf(Dantian.Upper) + "  글자 " + string.Join(" ", Invention.KnownLetters(old).Select(l => l.Korean + "" + Blending.CountOf(old, l))));
                Assert.IsFalse(Blending.IsOpen(fresh), background);
                Assert.IsTrue(Blending.IsOpen(old), background);
            }
        }

        private static (JourneyState state, Morpheme a, Morpheme b) Ready()
        {
            JourneyState state = Veteran();
            List<Morpheme> known = Invention.KnownLetters(state).FindAll(l => Blending.KindOf(l) != null);
            Assert.GreaterOrEqual(known.Count, 2);
            return (state, known[0], known[1]);
        }

        [Test]
        public void 둘을_넣으면_하나씩_줄고_새_글자_하나가_는다()
        {
            (JourneyState state, Morpheme a, Morpheme b) = Ready();
            int hadA = Blending.CountOf(state, a), hadB = Blending.CountOf(state, b), day = state.Day;
            Morpheme made = Blending.Blend(state, a, b);
            Assert.AreEqual(hadA - 1, Blending.CountOf(state, a));
            Assert.AreEqual(hadB - 1, Blending.CountOf(state, b));
            Assert.AreEqual(1, Blending.CountOf(state, made), "모르던 글자가 먼저 나온다.");
            Assert.AreNotEqual(a, made);
            Assert.AreNotEqual(b, made);
            Assert.AreEqual(day + Blending.Days, state.Day);
            Assert.Contains(made, Invention.KnownLetters(state));
            Assert.AreEqual(hadA > 1, Invention.KnownLetters(state).Contains(a), "다 쓴 글자는 창안에도 못 쓴다.");
        }

        [Test]
        public void 저장했다_다시_섞어도_같은_글자가_나온다()
        {
            (JourneyState state, Morpheme a, Morpheme b) = Ready();
            JourneyState again = Library.Restore(JourneySave.Write(state));
            Assert.AreEqual(Blending.Blend(state, a, b), Blending.Blend(again, a, b));
            JourneyState loaded = Library.Restore(JourneySave.Write(state));
            foreach (Morpheme letter in Invention.KnownLetters(state)) Assert.AreEqual(Blending.CountOf(state, letter), Blending.CountOf(loaded, letter));
        }

        [Test]
        public void 섞은_글자는_세_갈래에서_고루_나오고_귀한_글자는_나오지_않는다()
        {
            var seen = new int[3];
            for (uint seed = 1; seed <= 300; seed++)
            {
                JourneyState state = Playthrough.Begin(Library, "마교", seed);
                Morpheme a = MorphemeDictionary.Get('벌'), b = MorphemeDictionary.Get('쾌');
                state.SetMark("구결:벌", 1);
                state.SetMark("구결:쾌", 1);
                state.SetMark(Growth.BonusMark(Dantian.Upper), 200);
                Morpheme made = Blending.Blend(state, a, b);
                Assert.IsNotNull(Blending.KindOf(made));
                seen[(int)Blending.KindOf(made).Value]++;
            }
            foreach (int count in seen) Assert.That(count, Is.InRange(65, 135), string.Join(" ", seen));
        }

        // ─────────────── 합성 · 강화 ───────────────

        private static GearItem Give(JourneyState state, GearSlot slot, GearGrade grade, uint seed)
        {
            Gear gear = Library.Gears.Values.First(g => g.Everywhere && g.Slot == slot && g.Low <= grade && grade <= g.High);
            GearItem item = Loot.Make(gear, grade, new XorShiftRandom(seed));
            state.Gain(item);
            if (state.IsWorn(item)) return Give(state, slot, grade, seed + 1);
            return item;
        }

        [Test]
        public void 같은_등급_셋을_녹이면_한_등급_위가_나온다()
        {
            foreach (GearSlot slot in Enum.GetValues(typeof(GearSlot)))
                for (GearGrade grade = GearGrade.Common; grade < GearGrade.Mythic; grade++)
                {
                    JourneyState state = Playthrough.Begin(Library, "정파", 9u + (uint)grade);
                    var feed = new List<GearItem> { Give(state, slot, grade, 1), Give(state, slot, grade, 2), Give(state, slot, grade, 3) };
                    int had = state.Items.Count;
                    GearItem made = Forge.Fuse(Library, state, feed);
                    Assert.AreEqual(grade + 1, made.Grade);
                    Assert.AreEqual(slot, made.Origin.Slot, "셋이 같은 자리면 그 자리다.");
                    Assert.AreEqual(had - 2, state.Items.Count);
                    foreach (GearItem each in feed) Assert.IsFalse(state.Items.Contains(each));
                }
        }

        [Test]
        public void 등급이_섞였거나_찬_것이면_녹이지_않는다()
        {
            JourneyState state = Playthrough.Begin(Library, "정파", 9u);
            GearItem a = Give(state, GearSlot.Charm, GearGrade.Common, 1), b = Give(state, GearSlot.Charm, GearGrade.Common, 2), c = Give(state, GearSlot.Charm, GearGrade.Fine, 3);
            Assert.IsNotNull(Forge.WhyNotFuse(state, new[] { a, b, c }));
            Assert.IsNotNull(Forge.WhyNotFuse(state, new[] { a, b, b }));
            GearItem worn = state.WornIn(GearSlot.Charm);
            Assert.IsNotNull(worn);
            Assert.IsNotNull(Forge.WhyNotFuse(state, new[] { a, b, worn }));
            Assert.IsNull(Forge.WhyNotTemper(state, worn, new[] { a }), "찬 것을 벼릴 수는 있다.");
            Assert.IsNotNull(Forge.WhyNotTemper(state, a, new[] { worn }));
        }

        [Test]
        public void 재료를_녹여_넣으면_단계가_오르고_저장해도_남는다()
        {
            JourneyState state = Playthrough.Begin(Library, "정파", 9u);
            GearItem target = Give(state, GearSlot.Weapon, GearGrade.Common, 1);
            int attack = target.Attack;
            Forge.Temper(state, target, new[] { Give(state, GearSlot.Charm, GearGrade.Common, 5) });
            Assert.AreEqual(1, target.Level);
            Assert.AreEqual(attack + 1, target.Attack);
            Assert.AreEqual(target.Name + " +1", target.Title);
            Forge.Temper(state, target, new[] { Give(state, GearSlot.Charm, GearGrade.Common, 6) });
            Assert.AreEqual(1, target.Level, "둘째 단계는 둘이 든다.");
            Forge.Temper(state, target, new[] { Give(state, GearSlot.Charm, GearGrade.Rare, 7), Give(state, GearSlot.Charm, GearGrade.Rare, 8) });
            Assert.AreEqual(GearItem.MaxLevel, target.Level);
            Assert.IsNotNull(Forge.WhyNotTemper(state, target, new[] { Give(state, GearSlot.Charm, GearGrade.Common, 9) }));

            JourneyState loaded = Library.Restore(JourneySave.Write(state));
            Assert.AreEqual(state.Items.Select(i => i.Title), loaded.Items.Select(i => i.Title));
            Assert.AreEqual(state.Items.Select(i => i.Heat), loaded.Items.Select(i => i.Heat));
        }

        [Test]
        public void 벼리기가_없던_때의_저장도_읽는다()
        {
            JourneyState state = Veteran();
            var lines = JourneySave.Write(state).Split('\n').Select(line => line.StartsWith("장비") ? line.Substring(0, line.LastIndexOf('\t')) : line);
            JourneyState loaded = Library.Restore(string.Join("\n", lines));
            Assert.AreEqual(state.Items.Select(i => i.Title), loaded.Items.Select(i => i.Title));
        }

        // ─────────────── 치지 않는 절초 ───────────────

        private static LearnedArt Art(string name) => new LearnedArt(MartialArtCatalog.ByName(name),
            AlignmentCurve.SessionsToReach(Alignment.Orthodox, MartialStage.ProficiencyForStage(3)), Alignment.Orthodox);

        private static CombatResolver.LiveBattle Fight()
        {
            var foes = new List<LiveFoe>();
            for (int i = 0; i < 3; i++) foes.Add(new LiveFoe(new Combatant("적" + i, CharacterStats.Starting(), new Loadout(Art("벌중도법"))), BattleRow.Front, 0, new LearnedArt[0]));
            return new CombatResolver.LiveBattle(new Combatant("나", CharacterStats.Starting(), new Loadout(Art("절정검법"), Art("양화신공"), Art("피신보"))), foes, new XorShiftRandom(3), CombatResolver.LiveBattle.MaxMomentum);
        }

        [Test]
        public void 내공_절초의_호신강기는_체력보다_먼저_깎인다()
        {
            CombatResolver.LiveBattle battle = Fight();
            Assert.AreEqual(0, battle.WardOf(0));
            battle.UseFinisher(ArtKind.Internal);
            int ward = battle.WardOf(0), health = battle.HeroHealth;
            Assert.AreEqual(CharacterStats.Starting().MaxHealth / 10, ward);
            for (int i = 0; i < 60 && battle.WardOf(0) == ward && !battle.IsOver; i++) battle.Step();
            Assert.Less(battle.WardOf(0), ward);
            if (battle.WardOf(0) > 0) Assert.GreaterOrEqual(battle.HeroHealth, health, "강기가 남아 있으면 몸은 다치지 않는다.");
        }

        [Test]
        public void 경공_절초를_쓰면_다음_차례는_나다()
        {
            CombatResolver.LiveBattle battle = Fight();
            battle.Step();
            battle.UseFinisher(ArtKind.Movement);
            Assert.AreEqual(-1, battle.Upcoming(1)[0]);
            IReadOnlyList<CombatLogEntry> log = battle.Step();
            Assert.IsTrue(log.Any(e => e.ActorName == "나"));
        }
    }
}
