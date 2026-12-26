using System;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Rng;
using NUnit.Framework;

namespace Jianghu.Tests.Journey
{
    /// <summary>동료의 절대비기는 처음부터 있지 않고, 나와 같은 서열을 지나야 열린다.</summary>
    public class MateUltimateTests
    {
        private static void Master(JourneyState body, string name)
        {
            LearnedArt art = body.Find(name) ?? body.Learn(StoryLibrary.FindArt(name));
            while (!Succession.IsDone(body, name)) { body.EarnLore(99); body.Train(art); }
        }

        [Test]
        public void 누구도_비기와_절초를_처음부터_갖지_않는다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Playthrough.Begin(library, "정파", 5u);
            Assert.AreEqual(22, library.Companions.Count);
            foreach (Companion who in library.Companions)
            {
                JourneyState body = who.BodyIn(state);
                foreach (LearnedArt art in body.Arts) Assert.IsNull(art.Art.Secret, who.Name + " · " + art.Art.Name);
                Assert.IsFalse(MateUltimate.IsOpen(who, body), who.Name);
                Assert.IsTrue(who.ToAlly(state).Secret.IsNone, who.Name + " 이 배우지 않은 절초를 쓴다");
                Assert.IsTrue(MateUltimate.Steps(library, state, who).Exists(step => !step.Done), who.Name + " 의 비기가 만나자마자 열려 있다");
            }
        }

        [Test]
        public void 서열을_다_닦으면_누구나_제_길로_비기를_익히고_절초가_열린다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Playthrough.Begin(library, "정파", 5u);
            int halls = 0;
            foreach (Companion who in library.Companions)
            {
                JourneyState body = who.BodyIn(state);
                Sect hall = MateUltimate.HallOf(library, who);
                foreach (string below in ArtLadder.NeedsOf(MateUltimate.Of(who))) Master(body, below);
                body.EarnLore(MateUltimate.LoreOf(library, body, who) - body.Lore);
                if (hall != null)
                {
                    halls++;
                    Assert.IsFalse(MateUltimate.CanAwaken(library, state, who), who.Name + " 은 연무장에서 배운다");
                    state.SetMark(Sect.MeritMark(hall.Name), 999);
                    SectArt lesson = null;
                    foreach (SectArt each in hall.Arts) if (each.Ultimate) lesson = each;
                    Assert.IsTrue(MateUltimate.Steps(library, state, who).TrueForAll(step => step.Done), who.Name);
                    Assert.AreEqual(LessonBlock.None, hall.BlockOf(state, body, lesson), who.Name + " 의 남은 길이 연무장의 조건과 다르다");
                    hall.Teach(state, body, lesson);
                }
                else
                {
                    state.SetMark(Bond.MarkOf(who.Name), 7);
                    Assert.IsFalse(MateUltimate.CanAwaken(library, state, who), who.Name + " 이 벗일 때 깨친다");
                    state.SetMark(Bond.MarkOf(who.Name), 12);
                    Assert.IsTrue(MateUltimate.CanAwaken(library, state, who), who.Name);
                    MateUltimate.Awaken(library, state, who);
                    Assert.Throws<InvalidOperationException>(() => MateUltimate.Awaken(library, state, who));
                }
                Assert.AreEqual(0, body.Lore, who.Name);
                Assert.IsTrue(MateUltimate.Knows(who, body), who.Name);
                Assert.AreSame(who.Secret, who.ToAlly(state).Secret, who.Name);
            }
            Assert.AreEqual(8, halls);
        }

        [Test]
        public void 비기까지의_아래_무공은_제_몸으로_모두_배울_수_있다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Playthrough.Begin(library, "정파", 5u);
            var stuck = new List<string>();
            foreach (Companion who in library.Companions)
            {
                JourneyState body = who.BodyIn(state);
                state.SetMark(Bond.MarkOf(who.Name), 12);
                Sect hall = MateUltimate.HallOf(library, who);
                if (hall != null) state.SetMark(Sect.MeritMark(hall.Name), 9999);
                for (int turn = 0; turn < 12; turn++)
                {
                    foreach (LearnedArt art in new List<LearnedArt>(body.Arts)) if (!body.IsAtPeak(art)) Master(body, art.Art.Name);
                    body.EarnLore(999);
                    if (hall != null) { foreach (SectArt each in hall.Arts) if (hall.BlockOf(state, body, each) == LessonBlock.None) hall.Teach(state, body, each); }
                    else foreach (MartialArt art in Heritage.Of(library, who, body)) if (Heritage.CanRecover(body, art)) Heritage.Recover(body, art);
                }
                if (hall == null && MateUltimate.CanAwaken(library, state, who)) MateUltimate.Awaken(library, state, who);
                if (!MateUltimate.Knows(who, body)) stuck.Add(who.Name + " — " + string.Join(", ", MateUltimate.Steps(library, state, who).FindAll(step => !step.Done).ConvertAll(step => step.Name + " (" + step.State + ")")));
            }
            Assert.IsEmpty(stuck, string.Join("\n", stuck));
        }

        [Test]
        public void 못_익힌_동료는_싸움_내내_기세가_쌓이지_않고_절초도_없다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Playthrough.Begin(library, "정파", 5u);
            Companion who = library.CompanionOf("하연");
            foreach (bool learned in new[] { false, true })
            {
                who.BodyIn(state).SetMark("비기수련", learned ? 0 : 1);
                int most = 0, used = 0;
                for (uint seed = 1; seed <= 20; seed++)
                {
                    var battle = new CombatResolver.LiveBattle(state.ToCombatant(), new[] { library.Foes["웅일"].Create("웅일") }, new XorShiftRandom(seed), allies: new[] { who.ToAlly(state) });
                    while (!battle.IsOver)
                    {
                        if (battle.Phase == LiveBattlePhase.Crisis) battle.Answer(CrisisAnswer.Block);
                        else if (battle.EagerAlly() >= 0) { battle.UseAllyFinisher(0); used++; }
                        else battle.Step();
                        most = Math.Max(most, battle.AllySpirit(0));
                    }
                }
                Assert.AreEqual(learned, most > 0);
                Assert.AreEqual(learned, used > 0);
            }
        }

        [Test]
        public void 비기를_쥐고_온_옛_저장에서는_아무것도_거두지_않는다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Playthrough.Begin(library, "정파", 5u);
            foreach (string name in new[] { "당유화", "하연" }) library.CompanionOf(name).BodyIn(state);
            library.CompanionOf("당유화").BodyIn(state).Learn(SecretArts.OfSchool("사천당가"), 40);
            string now = JourneySave.Write(state), old = string.Join("\n", Array.FindAll(now.Split('\n'), line => !line.Contains("비기수련")));
            Assert.AreNotEqual(now, old);

            JourneyState back = library.Restore(old), young = library.Restore(now);
            Companion heir = library.CompanionOf("당유화"), swords = library.CompanionOf("하연");
            Assert.AreEqual(40, heir.BodyIn(back).Find("만천화우").TrainingSessions);
            Assert.AreSame(heir.Secret, heir.ToAlly(back).Secret);
            Assert.AreSame(swords.Secret, swords.ToAlly(back).Secret, "처음부터 쓰던 절초를 빼앗았다");
            Assert.IsTrue(swords.ToAlly(young).Secret.IsNone, "저장했다 여니 배우지 않은 절초가 열렸다");
        }
    }
}
