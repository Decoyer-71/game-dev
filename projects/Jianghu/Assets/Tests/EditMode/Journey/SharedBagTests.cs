using System;
using System.Collections.Generic;
using System.Linq;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>동료와 함께 쓰는 짐과, 물건마다 거는 잠금.</summary>
    public class SharedBagTests
    {
        private static StoryLibrary Library => StoryContentTests.Load();

        private static JourneyState Read(string text) => JourneySave.Read(text, StoryLibrary.FindArt, Library.Gears, a => Library.HeroOf(a).Growth);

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

        private static GearItem Found(JourneyState state, Func<Gear, bool> wanted, GearGrade grade = GearGrade.Fine)
        {
            var item = new GearItem(Library.Gears.Values.First(g => g.Everywhere && wanted(g)), grade);
            state.Gain(item);
            return item;
        }

        private static GearItem Hat(JourneyState state, GearGrade grade = GearGrade.Fine) => Found(state, g => g.Slot == GearSlot.Hat, grade);

        [Test]
        public void 동료가_내_짐에서_꺼내_차고_벗으면_짐으로_돌아온다()
        {
            JourneyState state = With("하연");
            Companion who = Library.CompanionOf("하연");
            Hat(state);
            GearItem spare = Hat(state, GearGrade.Rare);
            var bag = new SharedBag(Library, state);
            int all = state.Items.Count;

            bag.Wear(spare, who);
            Assert.AreEqual(spare, who.BodyIn(state).WornIn(GearSlot.Hat));
            Assert.AreEqual(who, bag.HolderOf(spare));
            Assert.AreEqual(all - 1, state.Items.Count);
            CollectionAssert.Contains(bag.For(null), spare, "남이 빌려 찬 것도 내 눈에 보인다.");

            GearItem better = Hat(state, GearGrade.Legendary);
            bag.Wear(better, who);
            CollectionAssert.Contains(state.Items, spare, "바꿔 찬 것은 짐으로 돌아온다.");
            Assert.IsFalse(state.IsWorn(spare), "돌아온 것을 내가 저절로 차지 않는다.");
            bag.TakeOff(better);
            Assert.IsNull(who.BodyIn(state).WornIn(GearSlot.Hat));
            Assert.IsNull(bag.HolderOf(better));
        }

        [Test]
        public void 남이_찬_것을_옮겨_찬다()
        {
            JourneyState state = With("하연", "원정");
            Companion one = Library.CompanionOf("하연"), two = Library.CompanionOf("원정");
            GearItem hat = Hat(state);
            var bag = new SharedBag(Library, state);
            Assert.IsTrue(state.IsWorn(hat));
            bag.Wear(hat, one);
            Assert.IsNull(state.WornIn(GearSlot.Hat));
            bag.Wear(hat, two);
            Assert.IsNull(one.BodyIn(state).WornIn(GearSlot.Hat));
            Assert.AreEqual(two, bag.HolderOf(hat));
            bag.Wear(hat, null);
            Assert.IsTrue(state.IsWorn(hat));
            Assert.AreEqual(1, state.Items.Count(i => i == hat));
        }

        [Test]
        public void 동료의_제_것과_이야기의_물건은_바꿔_차지_않는다()
        {
            JourneyState state = With("하연");
            Companion who = Library.CompanionOf("하연");
            var bag = new SharedBag(Library, state);
            GearItem own = who.BodyIn(state).Items[0];
            Assert.IsNotNull(bag.WhyNotWear(own, null));
            CollectionAssert.DoesNotContain(bag.For(null), own);
            CollectionAssert.Contains(bag.For(who), own);
            var keepsake = new GearItem(Library.Gears.Values.First(g => g.Keepsake && g.Slot == GearSlot.Weapon), GearGrade.Common);
            state.Gain(keepsake);
            Assert.IsNotNull(bag.WhyNotWear(keepsake, who));
            Assert.Throws<InvalidOperationException>(() => bag.Wear(own, null));
        }

        [Test]
        public void 빌린_병기를_벗으면_제_병기를_다시_쥐고_이름이_같은_것도_가려낸다()
        {
            JourneyState state = With("원정");
            Companion who = Library.CompanionOf("원정");
            JourneyState body = who.BodyIn(state);
            GearItem own = body.HeldWeapon;
            Assert.IsFalse(own.Origin.Keepsake, "빌릴 수 있는 것과 같은 이름이라야 한다.");
            var twin = new GearItem(own.Origin, GearGrade.Legendary);
            state.Gain(twin);
            var bag = new SharedBag(Library, state);
            bag.Wear(twin, who);
            Assert.AreEqual(twin, body.HeldWeapon);
            Assert.IsFalse(SharedBag.IsOwn(who, body, twin));
            Assert.IsTrue(SharedBag.IsOwn(who, body, own));
            Assert.IsTrue(bag.CanTakeOff(twin));
            bag.TakeOff(twin);
            Assert.AreEqual(own, body.HeldWeapon);
            CollectionAssert.Contains(state.Items, twin);
        }

        [Test]
        public void 쓰는_초식의_병기는_남이_가져가지_못하고_안_쓰는_병기는_가져간다()
        {
            JourneyState state = With("하연");
            Companion who = Library.CompanionOf("하연");
            var bag = new SharedBag(Library, state);
            GearItem idle = Found(state, g => g.Slot == GearSlot.Weapon && g.Kind == Discipline.Spear);
            Assert.IsTrue(state.IsWorn(idle));
            Assert.IsNull(bag.WhyNotWear(idle, who));
            bag.Wear(idle, who);
            Assert.IsNull(state.WeaponOf(Discipline.Spear));

            bag.Wear(idle, null);
            LearnedArt art = state.Learn(MartialArtCatalog.All.First(x => x.Kind == ArtKind.Attack && x.Discipline == Discipline.Spear));
            state.Equip(art ?? state.Arts.First(x => x.Art.Discipline == Discipline.Spear));
            Assert.IsNotNull(bag.WhyNotWear(idle, who), "하나뿐인 병기다.");
        }

        [Test]
        public void 떠나는_사람은_빌린_것을_모두_돌려준다()
        {
            JourneyState state = With("하연");
            Companion who = Library.CompanionOf("하연");
            Hat(state);
            GearItem hat = Hat(state), spear = Found(state, g => g.Slot == GearSlot.Weapon && g.Kind == Discipline.Spear);
            var bag = new SharedBag(Library, state);
            var before = new HashSet<GearItem>(state.Items);
            bag.Wear(hat, who);
            bag.Wear(spear, who);
            who.SetWith(state, false);
            CollectionAssert.AreEquivalent(before, state.Items);
            Assert.AreEqual(1, who.BodyIn(state).Items.Count);
        }

        [Test]
        public void 잠근_장비는_팔지도_녹이지도_못하고_저장에_남는다()
        {
            JourneyState state = With("하연");
            Hat(state);
            var feed = new List<GearItem> { Hat(state), Hat(state), Hat(state) };
            Assert.IsNull(Forge.WhyNotFuse(state, feed));
            feed[1].Locked = true;
            Assert.IsFalse(state.CanSell(feed[1]));
            Assert.IsNotNull(Forge.WhyNotFuse(state, feed));
            Assert.IsNotNull(Forge.WhyNotTemper(state, feed[0], new[] { feed[1] }));
            Assert.IsNull(Forge.WhyNotTemper(state, feed[1], new[] { feed[0] }), "잠근 것도 벼릴 수는 있다.");
            Assert.Throws<InvalidOperationException>(() => state.Sell(feed[1]));

            var bag = new SharedBag(Library, state);
            bag.Wear(feed[1], Library.CompanionOf("하연"));
            JourneyState again = Read(JourneySave.Write(state));
            Assert.AreEqual(1, Library.CompanionOf("하연").BodyIn(again).Items.Count(i => i.Locked));
            Assert.AreEqual(0, again.Items.Count(i => i.Locked));
        }

        [Test]
        public void 잠금이_없던_때의_저장도_열린다()
        {
            JourneyState state = With();
            Hat(state);
            string old = string.Join("\n", JourneySave.Write(state).Split('\n').Select(l => l.StartsWith("장비\t") ? l.Substring(0, l.LastIndexOf('\t')) : l));
            JourneyState again = Read(old);
            Assert.AreEqual(state.Items.Count, again.Items.Count);
            Assert.IsFalse(again.Items.Any(i => i.Locked));
        }

        [Test]
        public void 잠근_물건은_팔지_못해도_약으로는_쓴다()
        {
            JourneyState state = With();
            Goods herb = Library.Goods.Values.First(g => g.Heals > 0 && g.SellPrice > 0);
            state.Gain(herb, 2);
            state.Hurt(30);
            Assert.IsTrue(state.CanSell(herb));
            state.Lock(herb, true);
            Assert.IsFalse(state.CanSell(herb));
            Assert.Throws<InvalidOperationException>(() => state.Sell(herb));
            Assert.IsTrue(state.CanUse(herb));
            state.Lock(herb, false);
            state.Sell(herb);
            Assert.AreEqual(1, state.CountOf(herb));
        }
    }
}
