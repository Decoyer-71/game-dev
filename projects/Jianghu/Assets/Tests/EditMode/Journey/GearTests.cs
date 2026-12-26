using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Rng;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>장비 — 등급과 덤, 떨어지는 것, 차고 벗고 팔기, 저장, 만상비.</summary>
    public class GearTests
    {
        private static StoryLibrary Library => StoryContentTests.Load();

        private static JourneyState Hero(uint seed = 7u) => Playthrough.Begin(Library, "정파", seed);

        /// <summary>둘째 장까지 걸어온 사람.</summary>
        private static JourneyState Veteran() => Playthrough.Random(Library, 3, 0.6, "정파", Playthrough.Seasoned("정파")).State;

        private static List<FoeTemplate> Bosses() => Library.Foes.Values.Where(f => f.Treasures.Count > 0).ToList();

        private static List<GearItem> Roll(JourneyState state, string foe, int depth, uint seed, bool spar = false) =>
            Loot.Roll(Library, state, new[] { Library.Foes[foe] }, spar, depth, new XorShiftRandom(seed));

        [Test]
        public void 높은_등급일수록_드물고_신화도_나온다()
        {
            var rng = new XorShiftRandom(11u);
            var seen = new int[5];
            for (int i = 0; i < 40000; i++) seen[(int)Loot.GradeBy(0, GearGrade.Common, rng)]++;
            for (int i = 1; i < 5; i++) Assert.Less(seen[i], seen[i - 1], Gear.GradeNames[i]);
            Assert.That(seen[4], Is.InRange(40, 130), "천에 둘쯤이다.");
        }

        [Test]
        public void 자리와_등급마다_떨어질_것이_있다()
        {
            foreach (GearSlot slot in Enum.GetValues(typeof(GearSlot)))
                foreach (GearGrade grade in Enum.GetValues(typeof(GearGrade)))
                    Assert.IsTrue(Library.Gears.Values.Any(g => g.Everywhere && g.Slot == slot && g.Low <= grade && grade <= g.High), slot + " " + grade);
            foreach (Discipline kind in new[] { Discipline.Sword, Discipline.Blade, Discipline.Spear, Discipline.Fist, Discipline.Dagger })
                foreach (GearGrade grade in Enum.GetValues(typeof(GearGrade)))
                    Assert.IsTrue(Library.Gears.Values.Any(g => g.Everywhere && g.Slot == GearSlot.Weapon && g.Kind == kind && g.Low <= grade && grade <= g.High), kind + " " + grade);
        }

        [Test]
        public void 덤은_등급만큼_붙고_겹치지_않는다()
        {
            var rng = new XorShiftRandom(5u);
            foreach (Gear gear in Library.Gears.Values)
                for (GearGrade grade = gear.Low; grade <= gear.High; grade++)
                {
                    GearItem item = Loot.Make(gear, grade, rng);
                    Assert.AreEqual((int)grade, item.Traits.Count, item.Name);
                    Assert.AreEqual(item.Traits.Count, item.Traits.Select(t => t.stat).Distinct().Count(), item.Name);
                    if (gear.Slot == GearSlot.Weapon) Assert.AreEqual(0, item.AmountOf(GearStat.Health), item.Name);
                }
        }

        [Test]
        public void 이름난_자의_보물은_그에게서만_나온다()
        {
            List<FoeTemplate> bosses = Bosses();
            Assert.That(bosses.Count, Is.GreaterThanOrEqualTo(15));
            var owners = new Dictionary<Gear, string>();
            foreach (FoeTemplate boss in bosses)
                foreach (Treasure treasure in boss.Treasures)
                {
                    Assert.IsFalse(owners.ContainsKey(treasure.Gear), treasure.Gear.Name);
                    owners[treasure.Gear] = boss.Name;
                    Assert.IsFalse(treasure.Gear.Everywhere, treasure.Gear.Name);
                    Assert.AreEqual(0, treasure.Gear.Price, treasure.Gear.Name);
                    Assert.That(treasure.Percent, Is.InRange(1, 12), "여러 번 겨뤄야 나온다 — " + treasure.Gear.Name);
                }
            var given = new HashSet<string>();      // 이야기와 궤짝이 건네는 것 — '> 물건 이름' 과 들판의 '얻음: 병기 이름'
            foreach (string file in Directory.GetFiles(Path.Combine(StoryContentTests.Resources(), "Story"), "*.txt", SearchOption.AllDirectories))
                foreach (Match m in Regex.Matches(File.ReadAllText(file), @"(?:^> 물건 |^얻음: (?:.*, )?병기 )([^,\r\n]+)", RegexOptions.Multiline)) given.Add(m.Groups[1].Value.Trim());
            foreach (Acquaintance kin in Library.Circle) foreach (BondGift gift in kin.Gifts) foreach (Boon boon in gift.Boons) if (boon.Gear != null) given.Add(boon.Gear.Name);       // 사이가 깊어져 받는 것
            foreach (Fame fame in Library.Fames) foreach (Fame.Tier tier in fame.Tiers) foreach (Boon boon in tier.Boons) if (boon.Gear != null) given.Add(boon.Gear.Name);           // 이름난 고을의 가게에 놓이는 것
            foreach (Gear gear in Library.Gears.Values)
                if (gear.Slot != GearSlot.Weapon) Assert.IsTrue(gear.Everywhere || owners.ContainsKey(gear) || given.Contains(gear.Name), "얻을 길이 없다 — " + gear.Name);
        }

        [Test]
        public void 이름난_자는_빈손으로_돌려보내지_않고_헛걸음할수록_보물이_가까워진다()
        {
            FoeTemplate boss = Library.Foes["월영"];
            Treasure treasure = boss.Treasures[0];
            JourneyState state = Hero();
            Assert.GreaterOrEqual(Roll(state, "월영", 0, 3u).Max(i => (int)i.Grade), (int)GearGrade.Fine, "처음 꺾은 날");
            int runs = 0, sum = 0, all = 200;
            for (uint seed = 1; seed <= all; seed++)
            {
                state = Hero();
                int before = Loot.TreasurePermille(state, treasure, 1);
                for (int n = 1; n <= 200; n++)
                {
                    List<GearItem> found = Roll(state, "월영", 1, seed * 7919u + (uint)n);
                    Assert.IsNotEmpty(found);
                    if (found.Any(i => i.Origin == treasure.Gear)) { sum += n; runs++; break; }
                    Assert.Greater(Loot.TreasurePermille(state, treasure, 1), before);
                    before = Loot.TreasurePermille(state, treasure, 1);
                }
                Assert.AreEqual(120, Loot.TreasurePermille(state, treasure, 1), "얻으면 처음으로 돌아간다.");
            }
            Assert.AreEqual(all, runs);
            Assert.That(sum / (double)all, Is.InRange(3.5, 9.0), "희귀한 보물은 대여섯 번에 하나");
        }

        [Test]
        public void 비무에서는_흔한_것이_떨어지지_않는다()
        {
            string plain = Library.Foes.Values.First(f => Library.BossOf(f) == null).Name;
            int real = 0, spar = 0;
            for (uint seed = 1; seed <= 300; seed++) { real += Roll(Hero(), plain, 0, seed).Count; spar += Roll(Hero(), plain, 0, seed, true).Count; }
            Assert.AreEqual(0, spar);
            Assert.That(real, Is.InRange(18, 60));
        }

        [Test]
        public void 장비는_찬_만큼_능력이_붙는다()
        {
            JourneyState state = Hero();
            int health = state.WholeStats.MaxHealth, defense = state.WholeStats.Defense;
            var robe = new GearItem(Library.Gears["흑풍 호피"], GearGrade.Rare);
            state.Gain(robe);
            Assert.IsTrue(state.IsWorn(robe), "빈 자리면 바로 찬다.");
            Assert.AreEqual(health + 48, state.WholeStats.MaxHealth);
            Assert.AreEqual(defense + 1, state.WholeStats.Defense);
            Assert.IsFalse(state.CanSell(robe), "찬 것은 팔지 못한다.");
            state.TakeOff(robe);
            Assert.AreEqual(health, state.WholeStats.MaxHealth);
            int silver = state.Silver;
            state.Sell(robe);
            Assert.AreEqual(silver + robe.SellPrice, state.Silver);
            foreach (GearItem item in state.Items) if (item.Origin.Keepsake) Assert.IsFalse(state.CanSell(item), item.Name);
        }

        [Test]
        public void 덤과_찬_자리는_저장했다_되살려도_같다()
        {
            JourneyState state = Veteran();
            var rng = new XorShiftRandom(21u);
            foreach (string name in new[] { "용천검", "천잠보의", "천잠보의", "봉황관", "답설화", "호심경" }) state.Gain(Loot.Make(Library.Gears[name], GearGrade.Mythic, rng));
            state.Wear(state.Items.First(i => i.Origin.Name == "용천검"));
            string text = JourneySave.Write(state);
            JourneyState back = JourneySave.Read(text, StoryLibrary.FindArt, Library.Gears, a => Library.HeroOf(a).Growth);
            Assert.AreEqual(text, JourneySave.Write(back));
            Assert.AreEqual(state.WholeStats.MaxHealth, back.WholeStats.MaxHealth);
            Assert.AreEqual("용천검", back.HeldWeapon.Origin.Name);
            Assert.AreEqual(state.BonusOf(GearStat.Fortune), back.BonusOf(GearStat.Fortune));
        }

        [Test]
        public void 만상비는_이긴_자만_비추고_한_층씩_깊어진다()
        {
            JourneyState state = Hero();
            Assert.IsEmpty(Library.BeatenBosses(state));
            state.SetMark(StoryLibrary.BeatenMark("월영"), 1);
            FoeTemplate boss = Library.BeatenBosses(state).Single();
            Assert.AreEqual(1, Library.OpenDepth(state, boss));
            Assert.Throws<ArgumentOutOfRangeException>(() => Library.FaceEcho(state, boss, 2));
            state = Veteran();
            boss = Library.Foes["월영"];
            state.Heal(100);
            state.SetMark("만상비:월영", 0);
            state.Gain(Library.EchoKey, 1);
            int items = state.Items.Count;
            StoryRunner runner = Library.FaceEcho(state, boss, 1);
            while (runner.Beat != StoryBeat.Battle) runner.Next();
            Assert.IsEmpty(runner.Loot, "이기기 전에는 없다.");
            Playthrough.Fight(runner.Battle, new XorShiftRandom(9u), 0.9);
            Assert.AreEqual(LiveBattlePhase.Won, runner.Battle.Phase);
            int dropped = runner.Loot.Count;
            Assert.Greater(dropped, 0);
            Assert.AreSame(runner.Loot, runner.Loot, "볼 때마다 다시 굴리지 않는다.");
            runner.FinishBattle();
            while (runner.Beat != StoryBeat.Done) runner.Next();
            Assert.AreEqual(items + dropped, state.Items.Count);
            Assert.AreEqual(2, Library.OpenDepth(state, boss));
            LiveFoe first = boss.Create("월영", state.Level, 1), second = boss.Create("월영", state.Level, 2);
            Assert.Greater(second.Fighter.Stats.MaxHealth, first.Fighter.Stats.MaxHealth);
        }
    }
}
