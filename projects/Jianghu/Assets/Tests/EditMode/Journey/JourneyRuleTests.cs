using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Characters;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>시험에 쓰는 병기 한 벌. 읽는 길도 게임과 같다.</summary>
    internal static class TestWeapons
    {
        private const string Text = "=== 낡은 검\n종류: 검\n\n=== 좋은 검\n종류: 검\n공격: 2\n값: 30\n\n=== 창\n종류: 창\n값: 25\n\n=== 도\n종류: 도\n값: 25\n";

        public static readonly IReadOnlyDictionary<string, Weapon> All =
            StoryLibrary.Load(name => name == "items" ? Text : "", new string[0]).Weapons;
        public static Weapon Sword => All["낡은 검"];
    }

    /// <summary>여정의 살림 — 심득 · 은전 · 병기 · 휴식.</summary>
    public class JourneyRuleTests
    {
        private static JourneyState Wanderer() => new JourneyState("무명", "청하진", 7u);

        [Test]
        public void 수련은_심득을_쓰고_반드시_한_성_오른다()
        {
            JourneyState state = Wanderer();
            LearnedArt art = state.Learn(StoryLibrary.FindArt("절정검법"));
            Assert.IsFalse(state.CanTrain(art), "심득이 없으면 수련할 수 없다.");
            state.EarnLore(100);
            while (art.Stage < MartialStage.MaxStage)
            {
                int stage = art.Stage, lore = state.Lore, day = state.Day;
                state.Train(art);
                Assert.AreEqual(stage + 1, art.Stage);
                Assert.AreEqual(lore - stage, state.Lore, "높은 성일수록 비싸다.");
                Assert.AreEqual(day + JourneyState.TrainDays, state.Day);
            }
        }

        [Test]
        public void 병기가_없으면_장착할_수_없고_얻으면_저절로_찬다()
        {
            JourneyState state = Wanderer();
            LearnedArt spear = state.Learn(StoryLibrary.FindArt("자쾌창법"));
            Assert.IsNull(state.EquippedIn(ArtKind.Attack));
            Assert.Throws<System.InvalidOperationException>(() => state.Equip(spear));
            state.Take(TestWeapons.All["창"]);
            Assert.AreSame(spear, state.EquippedIn(ArtKind.Attack));

            LearnedArt fist = state.Learn(StoryLibrary.FindArt("타환권법"));
            state.Equip(fist);
            Assert.AreSame(fist, state.EquippedIn(ArtKind.Attack), "권법은 맨손이면 된다.");
        }

        [Test]
        public void 좋은_병기는_공격을_더한다()
        {
            JourneyState state = Wanderer();
            state.Take(TestWeapons.Sword);
            state.Learn(StoryLibrary.FindArt("절정검법"));
            int before = state.ToCombatant().Stats.Attack;
            state.EarnSilver(30);
            state.Buy(TestWeapons.All["좋은 검"]);
            Assert.AreEqual(0, state.Silver);
            Assert.AreEqual(before + 2, state.ToCombatant().Stats.Attack);
        }

        [Test]
        public void 객잔은_값을_받고_더_낫게_하며_기세를_채운다()
        {
            JourneyState camp = Wanderer(), inn = Wanderer();
            camp.Hurt(40);
            inn.Hurt(40);
            inn.EarnSilver(2);
            camp.Rest(1);
            inn.Lodge(2);
            Assert.Less(inn.Injury, camp.Injury);
            Assert.AreEqual(0, camp.SpendFreshness());
            Assert.AreEqual(JourneyState.FreshMomentum, inn.SpendFreshness());
            Assert.AreEqual(0, inn.SpendFreshness(), "한 번 쓰면 사라진다.");
        }

        [Test]
        public void 병기가_생기기_전의_저장도_읽는다()
        {
            JourneyState state = Wanderer();
            state.Take(TestWeapons.Sword);
            state.Learn(StoryLibrary.FindArt("절정검법"));
            state.Learn(StoryLibrary.FindArt("자쾌창법"));
            var old = new List<string>();
            foreach (string line in JourneySave.Write(state).Split('\n'))
                if (!line.StartsWith("주머니") && !line.StartsWith("병기")) old.Add(line);

            JourneyState back = JourneySave.Read(string.Join("\n", old), StoryLibrary.FindArt, TestWeapons.All);
            Assert.AreEqual("절정검법", back.EquippedIn(ArtKind.Attack).Art.Name);
            Assert.IsTrue(back.CanWield(StoryLibrary.FindArt("자쾌창법")), "이미 익힌 무공의 병기는 쥐여 준다.");
        }

        /// <summary>창안 화면이 흐리게 칠하지 않은 글자는 정말 이을 수 있어야 하고, 흐린 글자는 정말 이을 수 없어야 한다.</summary>
        [Test]
        public void 길잡이는_실제로_되는_글자만_밝힌다()
        {
            JourneyState state = Wanderer();
            state.Take(TestWeapons.Sword);
            foreach (string name in new[] { "절정검법", "양화신공", "피신보", "벌중도법", "환혈참" }) state.Learn(StoryLibrary.FindArt(name), 200);
            List<Morpheme> known = Invention.KnownLetters(state);
            int limit = Invention.LetterLimit(state.Realm);
            foreach (ArtKind kind in new[] { ArtKind.Attack, ArtKind.Internal, ArtKind.Movement })
                foreach (Morpheme a in known) foreach (Morpheme b in known)
                {
                    if (a == b) continue;
                    var pair = new List<Morpheme> { a, b };
                    bool possible = Invention.Compose(state, pair, kind, Discipline.Sword, out string problem) != null;
                    bool lit = Invention.WhyNot(new Morpheme[0], a, kind, limit) == null && Invention.WhyNot(new[] { a }, b, kind, limit) == null;
                    Assert.IsTrue(!possible || lit, kind + " " + a.Korean + b.Korean + " 은 되는데 막았다.");
                    if (limit == 2) Assert.IsTrue(possible || !lit || state.Find(Invention.NameOf(pair, kind)) != null, kind + " " + a.Korean + b.Korean + " 은 안 되는데 열었다: " + problem);
                }
        }
    }

    /// <summary>끼어들기의 새 규칙 — 파훼 · 잔영.</summary>
    public class CounterRuleTests
    {
        private static LearnedArt Art(string name) => new LearnedArt(MartialArtCatalog.ByName(name),
            AlignmentCurve.SessionsToReach(Alignment.Orthodox, MartialStage.ProficiencyForStage(3)), Alignment.Orthodox);

        private static CombatResolver.LiveBattle Start(string crisis, int foes = 1)
        {
            var enemies = new List<LiveFoe>();
            for (int i = 0; i < foes; i++)
                enemies.Add(new LiveFoe(new Combatant("적" + i, CharacterStats.Starting(), new Loadout(Art("벌중도법"))), BattleRow.Front, 2, new[] { Art(crisis) }));
            return new CombatResolver.LiveBattle(new Combatant("나", CharacterStats.Starting(), new Loadout(Art("절정검법"), Art("양화신공"), Art("피신보"))),
                enemies, new XorShiftRandom(3), CombatResolver.LiveBattle.MaxMomentum);
        }

        [Test]
        public void 제대로_읽은_반격은_맞지_않는다()
        {
            CombatResolver.LiveBattle battle = Start("환혈참");
            while (battle.Phase == LiveBattlePhase.Fighting) battle.Step();
            Assert.AreEqual(CrisisGrade.Good, battle.GradeOf(CrisisAnswer.Clash));
            int mine = battle.HeroHealth, foe = battle.FoeHealth(0);
            battle.Answer(CrisisAnswer.Clash);
            Assert.AreEqual(mine, battle.HeroHealth);
            Assert.Less(battle.FoeHealth(0), foe);
        }

        [Test]
        public void 경공_절초는_모두를_치고_다음_살초를_흘린다()
        {
            CombatResolver.LiveBattle battle = Start("환혈참", 3);
            battle.UseFinisher(ArtKind.Movement);
            for (int i = 0; i < 3; i++) Assert.Less(battle.FoeHealth(i), CharacterStats.Starting().MaxHealth);
            Assert.IsTrue(battle.HasAfterimage);
            int steps = 0;
            while (battle.HasAfterimage && !battle.IsOver && steps++ < 200)
            {
                Assert.AreEqual(LiveBattlePhase.Fighting, battle.Phase, "잔영이 있는 동안에는 살초가 묻지 않는다.");
                battle.Step();
            }
            Assert.Less(steps, 200);
        }
    }
}
