using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Rng;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>동료가 된 뒤의 사이 — 찾아오는 이야기(Story/ch60.txt)와 단계마다 열리는 합공의 특전.</summary>
    public class KinshipTests
    {
        private static readonly string[] Backgrounds = { "정파", "사파", "마교", "제천성" };

        private static JourneyState Begin(string background) => Playthrough.Begin(StoryContentTests.Load(), background, 7u);

        /// <summary>그 사람만 곁에 세우고 단계를 맞춘다. 고을은 낙양이다.</summary>
        private static JourneyState With(string background, Companion mate, int step, int points)
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Begin(background);
            foreach (Companion each in library.Companions) if (each.IsWith(state)) each.SetWith(state, false);
            mate.SetWith(state, true);
            state.Place = "낙양";
            state.SetMark(Bond.MarkOf(mate.Name), points);
            state.SetMark(Kinship.StepMark(mate.Name), step);
            return state;
        }

        /// <summary>이야기를 처음부터 끝까지 넘긴다. 갈림길마다 모든 답을 따로 걷는다.</summary>
        private static List<(List<int> path, JourneyState state)> WalkAll(string background, Companion mate, int step, KinKind kind)
        {
            StoryLibrary library = StoryContentTests.Load();
            var done = new List<(List<int>, JourneyState)>();
            var open = new Queue<List<int>>();
            open.Enqueue(new List<int>());
            while (open.Count > 0)
            {
                List<int> path = open.Dequeue();
                JourneyState state = With(background, mate, step - 1, 60);
                if (step > 1) state.SetMark(Kinship.KindMark(mate.Name, kind), 1);
                StoryScene scene = library.KinScene(state, mate);
                Assert.IsNotNull(scene, background + " " + mate.Name + " " + step + ": 이야기가 없다.");
                Assert.AreEqual(step, scene.KinStep == 0 ? step : scene.KinStep);
                var runner = new StoryRunner(library, state, scene);
                int at = 0;
                bool forked = false;
                while (runner.Beat != StoryBeat.Done)
                {
                    StringAssert.DoesNotContain("{말}", runner.Text ?? "");
                    foreach (StoryCue cue in runner.TakeCues()) if (mate.Name != "하연") Assert.AreNotEqual("하연", cue.Who, mate.Name + " " + step);
                    if (runner.Beat != StoryBeat.Choice) { runner.Next(); continue; }
                    if (at < path.Count) { runner.Choose(path[at++]); continue; }
                    for (int i = 0; i < runner.Options.Count; i++) open.Enqueue(new List<int>(path) { i });
                    forked = true;
                    break;
                }
                if (!forked) done.Add((path, state));
            }
            return done;
        }

        private static bool CanWalk(string background, Companion mate) => StoryContentTests.Load().WayOf(mate, Begin(background)) != null;

        [Test]
        public void 누구와의_이야기든_모든_답이_사이를_한_단계_올린다([Values("정파", "사파", "마교", "제천성")] string background)
        {
            int walked = 0;
            foreach (Companion mate in StoryContentTests.Load().Companions)
            {
                if (!CanWalk(background, mate)) continue;
                var kinds = new HashSet<KinKind>();
                foreach ((List<int> path, JourneyState state) in WalkAll(background, mate, 1, KinKind.Friend))
                {
                    walked++;
                    Assert.AreEqual(1, Kinship.StepOf(state, mate.Name), mate.Name + " 1 · " + string.Join(",", path));
                    kinds.Add(Kinship.KindOf(state, mate.Name));
                }
                Assert.IsTrue(kinds.Contains(KinKind.Friend) && kinds.Contains(KinKind.Sworn), mate.Name + ": 벗으로 남는 답이나 의형제의 답이 없다.");
                Assert.AreEqual(mate.CanLove(Begin(background)), kinds.Contains(KinKind.Beloved), mate.Name);
                foreach (KinKind kind in kinds)
                    for (int step = 2; step <= 3; step++)
                        foreach ((List<int> path, JourneyState state) in WalkAll(background, mate, step, kind))
                        {
                            walked++;
                            Assert.AreEqual(step, Kinship.StepOf(state, mate.Name), mate.Name + " " + step + " · " + string.Join(",", path));
                            Assert.AreEqual(kind, Kinship.KindOf(state, mate.Name));
                        }
            }
            TestContext.WriteLine(background + " — 걸은 길 " + walked);
            Assert.Greater(walked, 50);
        }

        [Test]
        public void 이야기는_곁을_걷는_사람이_문턱을_넘었을_때_고을에서_찾아온다()
        {
            StoryLibrary library = StoryContentTests.Load();
            Companion mate = library.CompanionOf("한 사공");
            JourneyState state = With("정파", mate, 0, 19);
            Assert.IsFalse(Kinship.IsDue(state, mate.Name));
            state.AddMark(Bond.MarkOf(mate.Name), 1);
            Assert.IsTrue(Kinship.IsDue(state, mate.Name));
            Assert.AreEqual("한 사공 · 밥 두 몫", library.AutomaticScene(state)?.Name);
            state.Place = "강 따라가는 길";
            Assert.IsNull(library.AutomaticScene(state), "길에서는 찾아오지 않는다.");
            state.Place = "낙양";
            mate.SetWith(state, false);
            Assert.IsNull(library.AutomaticScene(state), "곁에 없는 사람이 찾아왔다.");
        }

        [Test]
        public void 다음_이야기는_이틀이_지나야_온다()
        {
            Companion mate = StoryContentTests.Load().CompanionOf("원정");
            JourneyState state = With("정파", mate, 0, 60);
            Kinship.Tie(state, mate, KinKind.Friend);
            Assert.IsFalse(Kinship.IsDue(state, mate.Name));
            state.PassDays(1);
            Assert.IsFalse(Kinship.IsDue(state, mate.Name));
            state.PassDays(1);
            Assert.IsTrue(Kinship.IsDue(state, mate.Name));
        }

        [Test]
        public void 정인은_한_사람뿐이고_그_길이_있는_사람과만이다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Begin("제천성");
            Companion first = library.CompanionOf("호연표"), same = library.CompanionOf("마운희"), closed = library.CompanionOf("원정");
            Assert.AreEqual(KinKind.Friend, Kinship.Tie(state, closed, KinKind.Beloved), "정인의 길이 없는 사람이다.");
            Assert.AreEqual(KinKind.Beloved, Kinship.Tie(state, first, KinKind.Beloved));
            JourneyState taken = Begin("정파");
            taken.SetMark(Kinship.BelovedMark, 1);
            Assert.AreEqual(KinKind.Friend, Kinship.Tie(taken, same, KinKind.Beloved), "정인이 둘이 됐다.");
            Assert.AreEqual(1, Kinship.StepOf(taken, same.Name), "벗으로 남아도 단계는 오른다.");
            Assert.AreEqual("정인 · 맺음", Kinship.NameOf(state, first.Name));
            JourneyState back = JourneySave.Read(JourneySave.Write(state), _ => null, new Dictionary<string, Gear>());
            Assert.AreEqual(KinKind.Beloved, Kinship.KindOf(back, first.Name));
        }

        [Test]
        public void 정인은_성별이_서로_다른_사람끼리다()
        {
            StoryLibrary library = StoryContentTests.Load();
            int pairs = 0;
            foreach (string background in new[] { "정파", "사파", "마교", "제천성" })
            {
                JourneyState state = Begin(background);
                foreach (Companion mate in library.Companions)
                {
                    bool loves = Kinship.Tie(Begin(background), mate, KinKind.Beloved) == KinKind.Beloved;
                    if (loves) pairs++;
                    Assert.IsFalse(loves && mate.Woman == library.HeroOf(state).Woman, background + " · " + mate.Name);
                }
            }
            Assert.Greater(pairs, 0);
        }

        [Test]
        public void 함께_겪은_일은_하루에_한_번만_사이를_키운다()
        {
            Companion mate = StoryContentTests.Load().CompanionOf("원정");
            JourneyState state = With("정파", mate, 0, 5);
            Assert.IsTrue(Kinship.Share(state, mate.Name, Kinship.Fought));
            Assert.IsFalse(Kinship.Share(state, mate.Name, Kinship.Fought));
            Assert.IsTrue(Kinship.Share(state, mate.Name, Kinship.Slept));
            Assert.AreEqual(7, Bond.Points(state, mate.Name));
            state.PassDays(1);
            Assert.IsTrue(Kinship.Share(state, mate.Name, Kinship.Fought));
        }

        [Test]
        public void 함께_이긴_싸움은_곁에_선_사람하고만_사이를_키운다()
        {
            StoryLibrary library = StoryContentTests.Load();
            Companion mate = library.CompanionOf("원정"), away = library.CompanionOf("하연");
            JourneyState state = Playthrough.Random(library, 3, 0.6, "정파", Playthrough.Seasoned("정파")).State;          // 끝까지 걸어 이길 만큼 자란 사람
            foreach (Companion each in library.Companions) if (each.IsWith(state)) each.SetWith(state, false);
            mate.SetWith(state, true);
            state.SetMark(Bond.MarkOf(mate.Name), 5);
            state.SetMark(Bond.MarkOf(away.Name), 5);
            state.PassDays(1);
            state.Heal(100);
            Passerby rival = null;
            foreach (Passerby each in library.Folk) if (rival == null && library.CanDuel(each, state)) rival = each;
            Assert.IsNotNull(rival);
            void Win(StoryRunner runner)
            {
                while (runner.Beat != StoryBeat.Battle) if (runner.Beat == StoryBeat.Choice) runner.Choose(0); else runner.Next();
                Playthrough.Fight(runner.Battle, new XorShiftRandom(9u), 0.9);
                Assert.AreEqual(LiveBattlePhase.Won, runner.Battle.Phase);
                runner.FinishBattle();
                state.Heal(100);
            }

            Win(new StoryRunner(library, state, rival.Duel));
            Assert.AreEqual(5, Bond.Points(state, mate.Name), "혼자 나선 비무다.");

            FoeTemplate boss = library.Foes["월영"];
            state.SetMark("만상비:월영", 0);
            state.SetMark(StoryLibrary.BeatenMark(boss.Name), 1);
            state.Gain(library.EchoKey, 3);
            foreach (int expected in new[] { 6, 6, 7 })          // 같은 날 두 번 이겨도 한 번, 날이 바뀌면 또 한 번
            {
                if (expected == 7) state.PassDays(1);
                Win(library.FaceEcho(state, boss, 1));
                Assert.AreEqual(expected, Bond.Points(state, mate.Name));
            }
            Assert.AreEqual(5, Bond.Points(state, away.Name), "쉬고 있던 사람이다.");
        }

        [Test]
        public void 단계마다_합공이_좋아진다()
        {
            foreach (string background in Backgrounds)
                foreach (Companion mate in StoryContentTests.Load().Companions)
                {
                    if (!CanWalk(background, mate)) continue;
                    LiveAlly friend = mate.ToAlly(With(background, mate, 0, 12)), tied = mate.ToAlly(With(background, mate, 1, 20)), duo = mate.ToAlly(With(background, mate, 2, 30)), one = mate.ToAlly(With(background, mate, 3, 42));
                    Assert.IsTrue(friend.UnisonBonus == 0 && tied.UnisonBonus > 0 && duo.UnisonBonus == tied.UnisonBonus, mate.Name);
                    Assert.IsTrue(tied.Duo == null && duo.Duo == mate.Duo && one.Duo == mate.Duo && !mate.Duo.IsNone, mate.Name + ": 합격기");
                    Assert.IsTrue(duo.UnisonAt == CombatResolver.LiveBattle.MaxMomentum && one.UnisonAt < duo.UnisonAt, mate.Name);
                    Assert.AreNotEqual(mate.Secret.Name, mate.Duo.Name);
                }
        }

        /// <summary>합격기의 위력이 그냥 합공에서 멀리 벗어나지 않는다. 곁다리가 붙은 것은 조금 약하고, 붙지 않은 것은 조금 세다.</summary>
        [Test]
        public void 합격기는_합공보다_크게_세지_않고_모두_실제로_먹힌다()
        {
            StoryLibrary library = StoryContentTests.Load();
            var told = new List<string>();
            foreach (Companion mate in library.Companions)
            {
                string background = System.Array.Find(Backgrounds, b => CanWalk(b, mate));
                double plain = 0, duo = 0;
                for (uint seed = 1; seed <= 40; seed++) { plain += Harm(background, mate, 1, seed); duo += Harm(background, mate, 2, seed); }
                double ratio = duo / plain;
                told.Add(mate.Name + " " + mate.Duo.Name + " " + ratio.ToString("0.00"));
                Assert.That(ratio, Is.InRange(0.85, 1.25), mate.Name + " " + mate.Duo.Name);
            }
            TestContext.WriteLine(string.Join("\n", told));
        }

        /// <summary>적 둘 앞에서 합공 한 번이 준 피해.</summary>
        private static int Harm(string background, Companion mate, int step, uint seed)
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = With(background, mate, step, 30);
            FoeTemplate foe = library.Foes["웅일"];
            var battle = new CombatResolver.LiveBattle(state.ToCombatant(), new[] { foe.Create("하나"), foe.Create("둘") }, new XorShiftRandom(seed), CombatResolver.LiveBattle.MaxMomentum, null, new[] { mate.ToAlly(state) });
            int before = battle.FoeHealth(0) + battle.FoeHealth(1);
            battle.UseUnison(0);
            return before - battle.FoeHealth(0) - battle.FoeHealth(1);
        }

        /// <summary>끝까지 맺은 둘과 가면 황하삼웅이 조금 쉬워질 뿐이다. 특전이 싸움을 대신 이겨 주면 안 된다.</summary>
        [Test]
        public void 끝까지_맺어도_싸움이_저절로_이기지는_않는다([Values("정파", "제천성")] string background)
        {
            StoryLibrary library = StoryContentTests.Load();
            Playthrough[] runs = Playthrough.Many(library, 60, 0.6, background, Playthrough.Seasoned(background));
            var won = new int[4];          // 지기 · 한마음의 벗 · 한마음의 의형제 둘 · 한마음의 정인과 벗
            string[] mates = { "한 사공", "원정" };
            for (int deep = 0; deep < won.Length; deep++)
                for (int seed = 1; seed <= 60; seed++)
                {
                    JourneyState state = JourneySave.Read(JourneySave.Write(runs[seed - 1].State), StoryLibrary.FindArt, library.Gears, _ => runs[seed - 1].State.Growth);
                    state.Heal(100); state.Refresh(100);
                    foreach (Companion each in library.Companions) if (each.IsWith(state)) each.SetWith(state, false);
                    foreach (string name in mates)
                    {
                        state.SetMark(Bond.MarkOf(name), 42);
                        state.SetMark(Kinship.StepMark(name), deep > 0 ? 3 : 0);
                        if (deep == 2) state.SetMark(Kinship.KindMark(name, KinKind.Sworn), 1);
                        if (deep == 3 && name == mates[0]) state.SetMark(Kinship.KindMark(name, KinKind.Beloved), 1);
                        library.CompanionOf(name).SetWith(state, true);
                    }
                    state.SetMark("삼웅_만남", 1);
                    var runner = new StoryRunner(library, state, library.SceneOf("삼웅과 다시 겨루다"));
                    while (runner.Beat != StoryBeat.Battle) runner.Next();
                    Playthrough.Fight(runner.Battle, new XorShiftRandom((uint)seed * 31u + 7u), 0.6);
                    if (runner.Battle.Phase == LiveBattlePhase.Won) won[deep]++;
                }
            TestContext.WriteLine(background + " — 지기 " + won[0] * 100 / 60 + "% · 한마음 " + won[1] * 100 / 60 + "% · 의형제 둘 " + won[2] * 100 / 60 + "% · 정인 " + won[3] * 100 / 60 + "%");
            for (int deep = 1; deep < won.Length; deep++) Assert.LessOrEqual(won[deep] - won[0], 15, "특전이 너무 세다 — " + deep);
        }

        [Test]
        public void 사이의_이름마다_싸움의_규칙이_다르다()
        {
            StoryLibrary library = StoryContentTests.Load();
            Companion mate = library.CompanionOf("호연표");
            foreach (KinKind kind in new[] { KinKind.Friend, KinKind.Sworn, KinKind.Beloved })
            {
                JourneyState state = With("제천성", mate, 0, 20);
                Assert.AreEqual(kind, Kinship.Tie(state, mate, kind));
                Assert.AreEqual(Kinship.TieOf(kind), mate.ToAlly(state).Tie);
            }
            Assert.AreNotEqual(Kinship.TieOf(KinKind.Sworn), Kinship.TieOf(KinKind.Beloved));
        }

        [Test]
        public void 한마음이면_기세가_덜_차도_합공한다()
        {
            StoryLibrary library = StoryContentTests.Load();
            Companion mate = library.CompanionOf("원정");
            foreach (int step in new[] { 2, 3 })
            {
                JourneyState state = With("정파", mate, step, 42);
                var battle = new CombatResolver.LiveBattle(state.ToCombatant(), new[] { library.Foes["웅일"].Create("하나") }, new XorShiftRandom(3), 92, null, new[] { mate.ToAlly(state) });
                Assert.AreEqual(step == 3, battle.CanUseUnison(0));
            }
        }
    }
}
