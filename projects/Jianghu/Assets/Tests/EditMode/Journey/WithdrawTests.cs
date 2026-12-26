using System;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using NUnit.Framework;

namespace Jianghu.Tests.Journey
{
    /// <summary>스스로 청한 겨루기는 전투 준비에서 물릴 수 있고, 물리면 청하기 전과 똑같다. 이야기가 거는 싸움은 물릴 수 없다.</summary>
    public sealed class WithdrawTests
    {
        private static StoryLibrary Library => StoryContentTests.Load();

        private static JourneyState Begin(string background = "정파") => Playthrough.Begin(Library, background, 5u);

        /// <summary>첫 싸움을 앞둘 때까지 넘긴다. 물을 것이 있으면 첫 답을 고른다.</summary>
        private static StoryRunner ToBattle(StoryRunner runner)
        {
            for (int i = 0; i < 200 && runner.Beat != StoryBeat.Battle; i++)
            {
                if (runner.Beat == StoryBeat.Choice) runner.Choose(0); else runner.Next();
            }
            return runner;
        }

        private static void Win(StoryRunner runner)
        {
            CombatResolver.LiveBattle battle = runner.Battle;
            for (int i = 0; i < 4000 && !battle.IsOver; i++)
            {
                if (battle.Phase == LiveBattlePhase.Fighting) battle.Step();
                else if (battle.CrisisAllyIndex >= 0) battle.Entrust();
                else battle.Answer(CrisisAnswer.Block);
            }
        }

        /// <summary>청한 겨루기의 장면 — 거리의 비무 모두와 문파의 대련 · 도장깨기 · 시험.</summary>
        private static List<StoryScene> Sought()
        {
            var scenes = new List<StoryScene>();
            foreach (Passerby person in Library.Folk) if (person.Duel != null) scenes.Add(person.Duel);
            foreach (Sect sect in Library.Sects)
                foreach (string name in new[] { sect.SparScene, sect.StormScene, sect.TrialScene })
                    if (name.Length > 0) scenes.Add(Library.SceneOf(name));
            return scenes;
        }

        [Test]
        public void 청한_겨루기를_물리면_청하기_전과_똑같다([Values("정파", "사파", "마교", "제천성")] string background)
        {
            List<StoryScene> all = Sought();
            Assert.Greater(all.Count, 30);
            foreach (StoryScene scene in all)
            {
                JourneyState state = Begin(background);
                string before = JourneySave.Write(state);
                StoryRunner runner = ToBattle(new StoryRunner(Library, state, scene));
                Assert.IsTrue(runner.CanWithdraw, scene.Name);
                Assert.Greater(runner.Foes.Count, 0, scene.Name);
                runner.Withdraw();
                Assert.AreEqual(StoryBeat.Done, runner.Beat, scene.Name);
                Assert.IsTrue(runner.Withdrawn, scene.Name);
                Assert.IsEmpty(runner.TakeNotices(), scene.Name);
                Assert.AreEqual(before, JourneySave.Write(state), scene.Name);
            }
        }

        [Test]
        public void 물린_비무는_그날_다시_청할_수_있다()
        {
            JourneyState state = Begin();
            Passerby person = null;
            foreach (Passerby each in Library.Folk) if (person == null && Library.CanDuel(each, state)) person = each;
            Assert.IsNotNull(person);
            ToBattle(new StoryRunner(Library, state, person.Duel)).Withdraw();
            Assert.IsTrue(Library.CanDuel(person, state));
        }

        [Test]
        public void 만상비를_물리면_만상령이_돌아온다()
        {
            JourneyState state = Begin();
            FoeTemplate boss = null;
            foreach (FoeTemplate foe in Library.Foes.Values) if (boss == null && foe.Treasures.Count > 0) boss = foe;
            state.Gain(Library.EchoKey, 1);
            string before = JourneySave.Write(state);
            StoryRunner runner = ToBattle(Library.FaceEcho(state, boss, 1));
            Assert.AreEqual(0, state.CountOf(Library.EchoKey));
            Assert.IsTrue(runner.CanWithdraw);
            runner.Withdraw();
            Assert.AreEqual(1, state.CountOf(Library.EchoKey));
            Assert.AreEqual(before, JourneySave.Write(state));
        }

        [Test]
        public void 이야기가_거는_싸움과_기습은_물릴_수_없다()
        {
            List<StoryScene> sought = Sought();
            int fights = 0;
            foreach (string background in new[] { "정파", "마교" })
                foreach (StoryScene scene in Library.Scenes)
                {
                    if (sought.Contains(scene)) continue;
                    JourneyState state = Begin(background);
                    StoryRunner runner;
                    try
                    {
                        runner = new StoryRunner(Library, state, scene);
                        for (int i = 0; i < 60 && runner.Beat == StoryBeat.Say; i++) runner.Next();
                    }
                    catch (NullReferenceException) { continue; }          // 다른 주인공의 차림을 입히는 장면은 이 사람으로 열 수 없다
                    if (runner.Beat != StoryBeat.Battle) continue;
                    fights++;
                    Assert.IsFalse(runner.CanWithdraw, scene.Name);
                }
            Assert.Greater(fights, 20);

            var ambushed = new StoryRunner(Library, Begin(), sought[0]);
            Assert.IsTrue(ambushed.Clash(Surprise.Theirs));
            Assert.IsFalse(ambushed.CanWithdraw);
            Assert.Throws<InvalidOperationException>(() => ambushed.Withdraw());
        }

        [Test]
        public void 칼을_뽑거나_한_번_겨룬_뒤에는_물릴_수_없다()
        {
            JourneyState state = Begin();
            StoryRunner runner = ToBattle(new StoryRunner(Library, state, Sought()[0]));
            Win(runner);
            Assert.IsFalse(runner.CanWithdraw);
            runner.FinishBattle();
            Assert.IsFalse(runner.CanWithdraw);

            foreach (Sect sect in Library.Sects)
            {
                if (sect.StormScene.Length == 0) continue;
                runner = ToBattle(new StoryRunner(Library, Begin(), Library.SceneOf(sect.StormScene)));
                Win(runner);
                runner.FinishBattle();
                for (int i = 0; i < 60 && runner.Beat == StoryBeat.Say; i++) runner.Next();
                if (runner.Beat == StoryBeat.Battle) Assert.IsFalse(runner.CanWithdraw, sect.Name + " 둘째 관문");
            }
        }
    }
}
