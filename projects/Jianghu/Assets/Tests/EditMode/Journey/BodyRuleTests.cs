using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Rng;
using NUnit.Framework;

namespace Jianghu.Tests.Journey
{
    /// <summary>체력과 시각 — 싸움과 싸움 사이에 남는 몸.</summary>
    public class BodyRuleTests
    {
        private static JourneyState Fresh() => new JourneyState("무명", "마당", 3u);

        [Test]
        public void 여정은_아침에_온전한_몸으로_시작한다()
        {
            JourneyState state = Fresh();
            Assert.AreEqual(100, state.Vigor);
            Assert.AreEqual("진시", state.HourName);
            Assert.AreEqual(DayPart.Dawn, state.Part);
        }

        [Test]
        public void 이겨도_체력이_덜_찬_채_남는다()
        {
            JourneyState state = Fresh();
            state.BearWounds(40, 100);
            Assert.AreEqual(70, state.Vigor, "잃은 60 가운데 절반만 돌아온다.");
            Assert.AreEqual(6, state.Injury);
        }

        [Test]
        public void 지친_몸은_이미_잃은_것을_두_번_내상으로_치지_않는다()
        {
            JourneyState state = Fresh();
            state.BearWounds(40, 100);
            int hurt = state.Injury;
            state.BearWounds(state.Vigor, 100);
            Assert.AreEqual(hurt, state.Injury, "한 대도 안 맞았다.");
            Assert.AreEqual(70, state.Vigor);
        }

        [Test]
        public void 지치거나_내상이_깊으면_쉬어야_하는_몸이다()
        {
            JourneyState worn = Fresh(), hurt = Fresh(), fallen = Fresh();
            Assert.IsFalse(worn.NeedsRest, "아침의 몸은 멀쩡하다.");
            worn.Refresh(-60);
            Assert.IsFalse(worn.NeedsRest, "체력 40%");
            worn.Refresh(-1);
            Assert.IsTrue(worn.NeedsRest, "체력 39%");
            worn.Refresh(60);
            Assert.IsFalse(worn.NeedsRest, "쉬고 나면 경고가 걷힌다.");

            hurt.Hurt(JourneyState.GraveInjury - 1);
            Assert.IsFalse(hurt.NeedsRest);
            hurt.Hurt(1);
            Assert.IsTrue(hurt.NeedsRest);

            Assert.LessOrEqual(JourneyState.GraveInjury, JourneyState.DefeatInjury, "한 번 쓰러진 몸은 언제나 쉬어야 한다.");
        }

        [Test]
        public void 쓰러지면_지친_몸으로_깬다()
        {
            JourneyState state = Fresh();
            state.SufferDefeat();
            Assert.AreEqual(JourneyState.VigorAfterDefeat, state.Vigor);
        }

        [Test]
        public void 시진이_흐르면_날이_바뀐다()
        {
            JourneyState state = Fresh();
            int day = state.Day;
            state.PassHours(6);
            Assert.AreEqual("술시", state.HourName);
            Assert.AreEqual(DayPart.Night, state.Part);
            Assert.AreEqual(day, state.Day);
            state.PassHours(3);
            Assert.AreEqual(day + 1, state.Day);
            Assert.AreEqual("축시", state.HourName);
        }

        [Test]
        public void 자고_나면_아침이고_몸이_찬다()
        {
            JourneyState state = Fresh();
            state.SufferDefeat();
            state.PassHours(6);
            state.Rest(1);
            Assert.AreEqual("진시", state.HourName);
            Assert.AreEqual(100, state.Vigor);
        }

        [Test]
        public void 체력과_시각은_저장된다()
        {
            JourneyState state = Fresh();
            state.BearWounds(40, 100);
            state.PassHours(5);
            JourneyState back = JourneySave.Read(JourneySave.Write(state), _ => null, new Dictionary<string, Gear>());
            Assert.AreEqual(state.Vigor, back.Vigor);
            Assert.AreEqual(state.Hour, back.Hour);
        }

        [Test]
        public void 지친_몸으로_싸움을_시작한다()
        {
            Combatant hero = Fresh().ToCombatant();
            var foes = new[] { new LiveFoe(Fresh().ToCombatant()) };
            var whole = new CombatResolver.LiveBattle(hero, foes, new XorShiftRandom(1u));
            var worn = new CombatResolver.LiveBattle(hero, foes, new XorShiftRandom(1u), vigor: 30);
            Assert.AreEqual(whole.HeroHealth * 30 / 100, worn.HeroHealth);
        }
    }
}
