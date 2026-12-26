using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>자동 착용 — 그 사람에게 가장 좋은 것을 자리마다 고른다. 잠근 것과 남이 찬 것은 두고 본다.</summary>
    public class GearFitTests
    {
        private static StoryLibrary Library => StoryContentTests.Load();

        private static JourneyState With(params string[] names)
        {
            JourneyState state = Playthrough.Begin(Library, "정파", 5u);
            foreach (string name in names)
            {
                state.SetMark(Bond.MarkOf(name), 12);
                Library.CompanionOf(name).SetWith(state, true);
            }
            return state;
        }

        private static GearItem Item(JourneyState state, GearSlot slot, params (GearStat, int)[] traits)
        {
            var item = new GearItem(Library.Gears.Values.First(g => g.Everywhere && g.Slot == slot && g.Low == GearGrade.Common), GearGrade.Common, traits);
            state.Gain(item);
            if (state.IsWorn(item)) state.TakeOff(item);          // 빈 자리면 저절로 찬다
            return item;
        }

        [Test]
        public void 자리마다_가장_좋은_것을_차고_두_번째에는_바꿀_것이_없다()
        {
            JourneyState state = With();
            GearItem weak = Item(state, GearSlot.Robe, (GearStat.Health, 10)), strong = Item(state, GearSlot.Robe, (GearStat.Health, 60)), shoes = Item(state, GearSlot.Shoes, (GearStat.Agility, 2));
            var bag = new SharedBag(Library, state);
            bag.Wear(weak, null);
            int before = state.WholeStats.MaxHealth;
            var fit = new GearFit(bag, null);
            Assert.AreEqual(weak, fit.Swaps.First(s => s.On == strong).Off);
            Assert.AreEqual(50, fit.Swaps.First(s => s.On == strong).GapOf(GearStat.Health));
            fit.Wear();
            Assert.IsTrue(state.IsWorn(strong) && state.IsWorn(shoes));
            Assert.AreEqual(before + fit.Swaps.Sum(s => s.GapOf(GearStat.Health)), state.WholeStats.MaxHealth);
            Assert.IsEmpty(new GearFit(bag, null).Swaps, "가장 좋은 것을 차고도 또 바꾼다.");
        }

        [Test]
        public void 잠근_것과_남이_찬_것은_빼앗지_않는다()
        {
            JourneyState state = With("하연");
            Companion mate = Library.CompanionOf("하연");
            GearItem hers = Item(state, GearSlot.Hat, (GearStat.Health, 90)), kept = Item(state, GearSlot.Hat, (GearStat.Health, 70)), free = Item(state, GearSlot.Hat, (GearStat.Health, 20));
            kept.Locked = true;
            var bag = new SharedBag(Library, state);
            bag.Wear(hers, mate);
            var fit = new GearFit(bag, null);
            Assert.AreEqual(free, fit.Swaps.Single(s => s.On.Origin.Slot == GearSlot.Hat).On);
            Assert.AreEqual(1, fit.Held, "더 좋은데 잠겨 있던 것을 세지 않았다.");
            fit.Wear();
            Assert.AreEqual(mate, bag.HolderOf(hers));
            Assert.IsFalse(state.IsWorn(kept));

            bag.Wear(free, null);
            free.Locked = true;
            Item(state, GearSlot.Hat, (GearStat.Health, 80));
            Assert.IsFalse(new GearFit(bag, null).Swaps.Any(s => s.On.Origin.Slot == GearSlot.Hat), "잠근 채로 찬 것을 벗겼다.");
        }

        [Test]
        public void 병기는_익힌_무공에_맞는_것만_쥔다()
        {
            JourneyState state = With("하연", "원정");
            foreach (Gear gear in Library.Gears.Values.Where(g => g.Everywhere && g.Slot == GearSlot.Weapon)) state.Gain(new GearItem(gear, gear.High));
            LearnedArt blade = state.Learn(MartialArtCatalog.All.First(a => a.Kind == ArtKind.Attack && a.Discipline == Discipline.Blade));
            state.Equip(blade);
            foreach (Companion who in new[] { null, Library.CompanionOf("하연"), Library.CompanionOf("원정") })
            {
                var bag = new SharedBag(Library, state);
                JourneyState body = who == null ? state : who.BodyIn(state);
                bool longer = body.HeldWeapon?.Origin.IsLong == true;
                var fit = new GearFit(bag, who);
                foreach (GearSwap swap in fit.Swaps.Where(s => s.On.Origin.Slot == GearSlot.Weapon))
                {
                    Assert.IsTrue(body.Arts.Any(a => a.Art.Kind == ArtKind.Attack && a.Art.Discipline == swap.On.Origin.Kind), swap.On.Name);
                    if (swap.Off != null) Assert.AreEqual(swap.Off.Origin.IsLong, swap.On.Origin.IsLong, "싸우는 박자가 바뀌었다.");
                }
                Assert.IsTrue(fit.Swaps.Any(s => s.On.Origin.Slot == GearSlot.Weapon), (who?.Name ?? "나") + " 이 더 좋은 병기를 두고 고르지 않았다.");
                fit.Wear();
                Assert.AreEqual(longer, body.HeldWeapon?.Origin.IsLong == true);
            }
        }

        [Test]
        public void 같은_장비라도_몸에_따라_값이_다르고_동료에게는_운을_치지_않는다()
        {
            JourneyState state = With("하연");
            Companion mate = Library.CompanionOf("하연");
            var bag = new SharedBag(Library, state);
            double young = new GearFit(bag, null).WeightOf(GearStat.Health);
            state.Deepen(Dantian.Lower, 80);
            Assert.Less(new GearFit(bag, null).WeightOf(GearStat.Health), young, "단단해진 몸에도 체력이 똑같이 귀하다.");
            Assert.Greater(new GearFit(bag, null).WeightOf(GearStat.Fortune), 0);
            Assert.AreEqual(0, new GearFit(bag, mate).WeightOf(GearStat.Fortune));

            GearItem luck = Item(state, GearSlot.Charm, (GearStat.Fortune, 15));
            if (Gear.StatNames.Select((n, i) => (GearStat)i).All(s => s == GearStat.Fortune || s == GearStat.Insight || luck.AmountOf(s) == 0))
                Assert.IsFalse(new GearFit(bag, mate).Swaps.Any(s => s.On == luck), "쓰이지 않는 장신구를 동료에게 채웠다.");
        }

        [Test]
        public void 차림마다_얻는_길이_적혀_있다()
        {
            string list = File.ReadAllText(Path.Combine(StoryContentTests.Resources(), "Ui", "차림.txt"));
            var told = new List<string>();
            foreach (string line in list.Split('\n')) if (!line.StartsWith("//", StringComparison.Ordinal) && line.Contains(":")) told.Add(line.Substring(0, line.IndexOf(':')).Trim());
            CollectionAssert.AreEquivalent(Library.Heroes.SelectMany(h => h.Outfits).Select(o => o.Name), told);
            JourneyState state = With();
            state.SetMark("의협", 4);
            Assert.AreEqual((4, 10), Library.HeroOf("정파").OutfitOf("강호의 대협").ProgressIn(state));
        }
    }
}
