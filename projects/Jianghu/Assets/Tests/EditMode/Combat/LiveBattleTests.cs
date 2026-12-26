using System.Collections.Generic;
using Jianghu.Core.Characters;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;
using NUnit.Framework;

namespace Jianghu.Tests.Combat
{
    /// <summary>개입 전투 — 끼어드는 두 자리(절초·살초)가 약속대로 움직이는가.</summary>
    public class LiveBattleTests
    {
        private static LearnedArt Art(string name, int stage = 3)
        {
            return new LearnedArt(MartialArtCatalog.ByName(name),
                AlignmentCurve.SessionsToReach(Alignment.Orthodox, MartialStage.ProficiencyForStage(stage)), Alignment.Orthodox);
        }

        private static CombatResolver.LiveBattle Start(uint seed, string crisisArt, int crisisEvery = 1, int foes = 1, params string[] heroArts)
        {
            var worn = new List<LearnedArt>();
            foreach (string name in heroArts) worn.Add(Art(name));
            var enemies = new List<LiveFoe>();
            for (int i = 0; i < foes; i++)
            {
                enemies.Add(new LiveFoe(
                    new Combatant("적" + i, CharacterStats.Starting(), new Loadout(Art("벌중도법"))),
                    BattleRow.Front, crisisEvery, new[] { Art(crisisArt) }));
            }
            return new CombatResolver.LiveBattle(
                new Combatant("나", CharacterStats.Starting(), new Loadout(worn.ToArray())), enemies, new XorShiftRandom(seed));
        }

        private static void RunToCrisis(CombatResolver.LiveBattle battle)
        {
            while (battle.Phase == LiveBattlePhase.Fighting) battle.Step();
            Assert.AreEqual(LiveBattlePhase.Crisis, battle.Phase);
        }

        [TestCase(Surprise.Ours, "나")]
        [TestCase(Surprise.Theirs, "적")]
        public void 기습당한_쪽은_첫_바퀴에_움직이지_못한다(Surprise how, string first)
        {
            for (uint seed = 1; seed < 12; seed++)
            {
                CombatResolver.LiveBattle battle = Start(seed, "벌중도법", 99, 2, FullSet);
                int whole = battle.FoeHealth(0);
                battle.Catch(how);
                Assert.AreEqual(how == Surprise.Ours, battle.FoeHealth(0) < whole, "먼저 맞은 적만 상처를 입고 시작한다.");
                while (battle.Round <= 1 && !battle.IsOver)
                    foreach (CombatLogEntry entry in battle.Step())
                        if (battle.Round <= 1 && entry.Kind == CombatLogKind.Action) StringAssert.StartsWith(first, entry.ActorName);
                Assert.Throws<System.InvalidOperationException>(() => battle.Catch(how));
            }
        }

        /// <summary>큰 한 방으로도 둘째 국면을 건너뛰지 못한다. 넘어가면 자세가 바뀌고 곧바로 살초가 온다.</summary>
        [Test]
        public void 보스는_문턱에서_멈추고_둘째_국면으로_한_번_넘어간다()
        {
            for (uint seed = 1; seed < 20; seed++)
            {
                var body = new Combatant("적", CharacterStats.Starting(), new Loadout(Art("벌중도법")));
                var turn = new FoeTurn(50, "둘째", body, 2, new[] { Art("벌중도법") }, new[] { FoeStance.Guard });
                var foe = new LiveFoe(body, BattleRow.Front, 99, new[] { Art("벌중도법") }, turn: turn);
                var battle = new CombatResolver.LiveBattle(new Combatant("나", CharacterStats.MaxLevel(), new Loadout(Art("절정검법"), Art("양화신공"), Art("피신보"))), new[] { foe }, new XorShiftRandom(seed));
                int half = body.Stats.MaxHealth / 2, turned = 0;
                while (!battle.IsOver)
                {
                    if (battle.Phase != LiveBattlePhase.Fighting) { battle.Answer(CrisisAnswer.Block); continue; }
                    foreach (CombatLogEntry entry in battle.Step())
                    {
                        if (entry.Kind != CombatLogKind.StatusTick || entry.ArtName != "둘째") continue;
                        turned++;
                        Assert.AreEqual(half, battle.FoeHealth(0), 1, "문턱에서 멈추지 않았다.");
                        Assert.AreEqual(FoeStance.Guard, battle.FoeStanceAt(0));
                        Assert.IsTrue(battle.Turned(0));
                    }
                    if (battle.FoeHealth(0) < half - 1) Assert.AreEqual(1, turned, "국면을 건너뛰고 체력이 내려갔다.");
                }
                if (battle.Phase == LiveBattlePhase.Won) Assert.AreEqual(1, turned);
            }
        }

        [Test]
        public void 장검은_첫_차례에_바로_뽑고_한_차례씩_걸러_벤다()
        {
            var foe = new LiveFoe(new Combatant("적", CharacterStats.MaxLevel(), new Loadout(Art("벌중도법"))));
            var battle = new CombatResolver.LiveBattle(new Combatant("나", CharacterStats.Starting(), new Loadout(Art("절정검법"))), new[] { foe }, new XorShiftRandom(11u), longSword: true);
            var beats = new List<bool>();
            while (beats.Count < 6 && !battle.IsOver)
                foreach (CombatLogEntry entry in battle.Step())
                {
                    if (entry.ActorName != "나") continue;
                    if (entry.ArtName == CombatResolver.LiveBattle.BreathName) beats.Add(false);
                    else if (entry.Kind == CombatLogKind.Action && entry.AttemptedHits == 1 && entry.QiSpent > 0) beats.Add(true);
                }
            Assert.IsTrue(beats[0], "첫 차례에는 기다리지 않는다.");
            for (int i = 1; i < beats.Count; i++) Assert.AreNotEqual(beats[i - 1], beats[i], i + "번째 박자");
        }

        [Test]
        public void 기력이_모자라다고_알린_차례에는_평타가_나간다()
        {
            int dry = 0, wet = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                CombatResolver.LiveBattle battle = Start(seed, "벌중도법", 99, 1, "존풍쾌절");
                while (!battle.IsOver)
                {
                    bool warned = battle.HeroOutOfQi;
                    foreach (CombatLogEntry entry in battle.Step())
                    {
                        if (entry.ActorName != "나" || entry.Kind != CombatLogKind.Action) continue;
                        if (warned) { Assert.AreEqual(0, entry.QiSpent, "기력이 모자란데 초식을 냈다."); dry++; }
                        else if (entry.QiSpent > 0) wet++;
                    }
                }
            }
            Assert.Greater(dry, 0, "기력이 마르는 순간이 있어야 잰 것이다.");
            Assert.Greater(wet, 0);
        }

        private static readonly string[] FullSet = { "절정검법", "양화신공", "피신보" };

        [Test]
        public void 걸린_상태이상은_화면이_물어볼_수_있고_쓰러지면_사라진다()
        {
            bool poisoned = false;
            for (uint seed = 1; seed < 30 && !poisoned; seed++)
            {
                CombatResolver.LiveBattle battle = Start(seed, "벌중도법", 99, 1, "환독타", "양화신공", "피신보");
                Assert.IsEmpty(battle.FoeAilments(0));
                Assert.IsEmpty(battle.OurAilments(0));
                while (!battle.IsOver)
                {
                    battle.Step();
                    foreach (StatusEffectKind kind in battle.FoeAilments(0)) poisoned |= kind == StatusEffectKind.Poison;
                    if (battle.FoeHealth(0) <= 0) Assert.IsEmpty(battle.FoeAilments(0));
                }
            }
            Assert.IsTrue(poisoned, "독 무공을 서른 판 썼는데 중독이 한 번도 보이지 않았다");
        }

        [Test]
        public void 다음_차례를_미리_보아도_싸움은_달라지지_않는다()
        {
            CombatResolver.LiveBattle watched = Start(11, "벌중도법", 99, 2, FullSet), plain = Start(11, "벌중도법", 99, 2, FullSet);
            while (!watched.IsOver && !plain.IsOver)
            {
                IReadOnlyList<int> order = watched.Upcoming(6);
                Assert.AreEqual(6, order.Count);
                foreach (int who in order) Assert.IsTrue(who < 0 ? watched.HeroHealth > 0 : watched.FoeHealth(who) > 0, "쓰러진 사람이 차례에 있다");
                watched.Step();
                plain.Step();
                Assert.AreEqual(plain.HeroHealth, watched.HeroHealth);
                Assert.AreEqual(plain.FoeHealth(0), watched.FoeHealth(0));
            }
        }

        [Test]
        public void 바퀴_안에서는_보인_차례대로_움직인다()
        {
            CombatResolver.LiveBattle battle = Start(4, "벌중도법", 99, 2, FullSet);
            battle.Step();                                   // 첫 바퀴가 짜인다. 남은 둘은 정해져 있다
            for (int left = 2; left > 0; left--)
            {
                int who = battle.Upcoming(1)[0];
                IReadOnlyList<CombatLogEntry> log = battle.Step();
                if (log.Count > 0) Assert.AreEqual(who < 0 ? battle.Hero.Name : battle.FoeAt(who).Name, log[0].ActorName);
            }
        }

        [Test]
        public void 형마다_좋은_답과_나쁜_답이_하나씩_있다()
        {
            foreach (string name in new[] { "벌중도법", "자쾌창법", "타환권법", "절정검법", "투유표법" })
            {
                var counts = new int[3];
                foreach (CrisisAnswer answer in new[] { CrisisAnswer.Block, CrisisAnswer.Dodge, CrisisAnswer.Clash })
                    counts[(int)CrisisRule.Grade(MartialArtCatalog.ByName(name), answer)]++;
                Assert.AreEqual(new[] { 1, 1, 1 }, counts, name);
            }
        }

        [Test]
        public void 살초_앞에서_멈추고_답하면_다시_흐른다()
        {
            CombatResolver.LiveBattle battle = Start(3, "벌중도법", heroArts: FullSet);
            RunToCrisis(battle);
            Assert.AreEqual(0, battle.CrisisFoeIndex);
            Assert.AreEqual("벌중도법", battle.CrisisArt.Name);
            Assert.Throws<System.InvalidOperationException>(() => battle.Step());

            int before = battle.HeroHealth;
            battle.Answer(CrisisAnswer.Dodge);
            Assert.AreEqual(before, battle.HeroHealth, "무거운 살초는 피하면 닿지 않는다.");
            Assert.AreEqual(LiveBattlePhase.Fighting, battle.Phase);
        }

        [Test]
        public void 틀린_답은_맞는_답보다_훨씬_아프다()
        {
            int Lost(CrisisAnswer answer)
            {
                CombatResolver.LiveBattle battle = Start(3, "벌중도법", heroArts: FullSet);
                RunToCrisis(battle);
                int before = battle.HeroHealth;
                battle.Answer(answer);
                return before - battle.HeroHealth;
            }
            Assert.Greater(Lost(CrisisAnswer.Block), Lost(CrisisAnswer.Clash));
            Assert.Greater(Lost(CrisisAnswer.Clash), Lost(CrisisAnswer.Dodge));
        }

        [Test]
        public void 받쳐_줄_무공이_없으면_최선이_나오지_않는다()
        {
            CombatResolver.LiveBattle battle = Start(3, "벌중도법", heroArts: new[] { "절정검법" });
            RunToCrisis(battle);
            Assert.AreEqual(CrisisGrade.Fair, battle.GradeOf(CrisisAnswer.Dodge));
        }

        [Test]
        public void 기세가_차야_절초를_쓰고_쓰면_비워진다()
        {
            CombatResolver.LiveBattle battle = Start(5, "벌중도법", crisisEvery: 0, foes: 3, heroArts: FullSet);
            Assert.IsFalse(battle.CanUseFinisher(ArtKind.Attack));
            while (!battle.IsOver && battle.Momentum < CombatResolver.LiveBattle.MaxMomentum) battle.Step();
            Assert.IsTrue(battle.CanUseFinisher(ArtKind.Attack));

            battle.UseFinisher(ArtKind.Internal);
            Assert.AreEqual(0, battle.Momentum);
            Assert.IsFalse(battle.CanUseFinisher(ArtKind.Attack));
        }

        /// <summary>관우의 일화. 첫 칼은 아무도 움직이기 전에 오고, 한 번뿐이고, 여느 살초보다 아프다.</summary>
        [Test]
        public void 첫_일합은_아무도_움직이기_전에_한_번_온다()
        {
            int Hurt(FoeFeat feat, uint seed, out bool first)
            {
                var foe = new LiveFoe(new Combatant("관우", new CharacterStats(9000, 100, 5, 0, 5), new Loadout(Art("벌중도법"))), BattleRow.Front, 3, new[] { Art("벌중도법") }, null, feat);
                var battle = new CombatResolver.LiveBattle(new Combatant("나", new CharacterStats(9000, 100, 5, 0, 9), new Loadout(Art("절정검법"))), new[] { foe }, new XorShiftRandom(seed));
                int whole = battle.FoeHealth(0);
                RunToCrisis(battle);
                first = battle.IsFirstClash;
                if (first)
                {
                    Assert.AreEqual(1, battle.Round);
                    Assert.AreEqual(whole, battle.FoeHealth(0), "나보다 먼저 온다.");
                }
                int before = battle.HeroHealth;
                battle.Miss();
                int hurt = before - battle.HeroHealth;
                if (!battle.IsOver) { while (battle.Phase == LiveBattlePhase.Fighting) battle.Step(); Assert.IsFalse(battle.IsFirstClash, "두 번째부터는 여느 살초다."); }
                return hurt;
            }

            int famous = 0, plain = 0;
            for (uint seed = 1; seed <= 40; seed++)
            {
                famous += Hurt(FoeFeat.FirstClash, seed, out bool first);
                Assert.IsTrue(first);
                plain += Hurt(FoeFeat.None, seed, out first);
                Assert.IsFalse(first);
            }
            Assert.That(famous / (double)plain, Is.InRange(1.25, 1.75));
        }

        [Test]
        public void 같은_시드에_같은_손이면_같은_싸움이다()
        {
            string Play()
            {
                CombatResolver.LiveBattle battle = Start(11, "환혈참", crisisEvery: 2, heroArts: FullSet);
                var log = new System.Text.StringBuilder();
                while (!battle.IsOver)
                {
                    foreach (CombatLogEntry e in battle.Phase == LiveBattlePhase.Crisis ? battle.Answer(CrisisAnswer.Clash) : battle.Step())
                        log.AppendLine(e.ToString());
                }
                return log.ToString();
            }
            Assert.AreEqual(Play(), Play());
        }
    }
}
