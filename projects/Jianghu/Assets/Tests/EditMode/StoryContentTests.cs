using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>
    /// 이야기 파일이 **끊긴 곳 없이 이어지는지**, 그리고 **실제로 끝까지 갈 수 있는지** 본다.
    /// 콘텐츠를 더할 때 이 테스트를 고칠 일은 없다 — 폴더의 파일을 전부 읽는다.
    /// </summary>
    public class StoryContentTests
    {
        private static string Folder([CallerFilePath] string here = "")
        {
            return Path.Combine(Path.GetDirectoryName(here), "..", "..", "Resources", "Story");
        }

        private static StoryLibrary Load()
        {
            string folder = Folder();
            var scenes = new List<string>();
            string[] files = Directory.GetFiles(folder, "ch*.txt");
            Array.Sort(files, StringComparer.Ordinal);
            foreach (string file in files) scenes.Add(File.ReadAllText(file));
            return StoryLibrary.Load(name => File.Exists(Path.Combine(folder, name + ".txt")) ? File.ReadAllText(Path.Combine(folder, name + ".txt")) : "", scenes);
        }

        [Test]
        public void 이야기에_끊긴_곳이_없다()
        {
            List<string> problems = Load().Problems();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>의뢰와 소문은 큰 이야기를 하나도 진행하지 않아도 받아서 끝낼 수 있어야 한다 — 이 게임은 외길이 아니다.</summary>
        [Test]
        public void 본줄기를_덮어_두어도_의뢰를_전부_끝낼_수_있다()
        {
            StoryLibrary library = Load();
            var rng = new Jianghu.Core.Rng.XorShiftRandom(77u);
            var state = new JourneyState("무명", "청하진", 77u);
            state.EarnSilver(500);
            var run = Playthrough.For(state);

            for (int day = 0; day < 260; day++)
            {
                foreach (Goods goods in library.Places[state.Place].Sundries) if (state.CountOf(goods) == 0 && state.Silver >= goods.Price) state.Buy(goods);
                foreach (Passerby person in library.FolkAt(state))
                {
                    if (!person.HasBond) continue;
                    Bond.Greet(state, person.BondName);
                    while (Bond.Confide(state, person) != null) { }
                    foreach (StoryScene topic in library.TopicsOf(person, state)) run.Tell(library, topic, rng);
                }
                foreach (StoryScene scene in library.OpenScenes(state)) if (scene.Side && library.IsOpen(scene, state)) run.Tell(library, scene, rng);
                var ways = new List<string>(library.Places[state.Place].Roads.Keys);
                library.Travel(state, ways[(int)(rng.NextUInt() % (uint)ways.Count)]);
            }

            var left = new List<string>();
            foreach (Quest quest in library.Quests)
                if (quest.Kind != "본줄기" && quest.StatusOf(state) != QuestStatus.Done) left.Add(quest.Name + " — " + quest.StatusOf(state) + " " + quest.Now(state)?.Text);
            Assert.IsEmpty(left, string.Join("\n", left));
        }

        [Test]
        public void 걸을_수_있는_마을마다_사람과_할_일이_있다()
        {
            StoryLibrary library = Load();
            foreach (Place place in library.Places.Values)
            {
                Assert.IsNotNull(place.Field, place.Name + " 에 땅이 없다.");
                int people = 0, things = 0;
                foreach (Passerby p in library.Folk) if (p.PlaceName == place.Name) people++;
                foreach (StoryScene s in library.Scenes) if (s.PlaceName == place.Name && s.Side) things++;
                Assert.GreaterOrEqual(people, 3, place.Name + " 이 비었다.");
                Assert.GreaterOrEqual(things, 5, place.Name + " 에 할 일이 적다.");
            }
        }

        /// <summary>어떻게 고르든 막다른 길이 없어야 한다. 여러 난수로 끝까지 걸어 본다.</summary>
        [Test]
        public void 아무렇게나_골라도_결말에_닿는다()
        {
            StoryLibrary library = Load();
            var endings = new HashSet<string>();
            for (int seed = 1; seed <= 150; seed++)
            {
                Playthrough run = Playthrough.Random(library, seed);
                Assert.IsNotNull(run.Ending, "시드 " + seed + " 은 " + run.Steps + "걸음 안에 끝나지 않았다. 마지막: " + run.LastScene);
                endings.Add(run.Ending);
            }
            Assert.GreaterOrEqual(endings.Count, 3, "나온 결말: " + string.Join(", ", endings));
        }
    }

    /// <summary>사람 대신 여정을 걷는 손. 선택은 무작위, 싸움은 <see cref="Skill"/> 만큼 잘 읽는다.</summary>
    public sealed class Playthrough
    {
        private const int MaxSteps = 4000;

        public string Ending { get; private set; }
        public int Steps { get; private set; }
        public string LastScene { get; private set; }
        public JourneyState State { get; private set; }

        /// <summary>싸움마다 (적 이름, 이겼는가, 남은 체력 %).</summary>
        public List<(string foe, bool won, int left)> Fights { get; } = new List<(string, bool, int)>();

        public static Playthrough For(JourneyState state) => new Playthrough { State = state };

        /// <summary>장면 하나를 끝까지 겪는다.</summary>
        public void Tell(StoryLibrary library, StoryScene scene, Jianghu.Core.Rng.IRandomSource rng) => Play(library, scene, rng, 0.9);

        public static Playthrough Random(StoryLibrary library, int seed, double skill = 0.6)
        {
            var rng = new Jianghu.Core.Rng.XorShiftRandom((uint)seed * 7919u + 13u);
            var run = new Playthrough { State = new JourneyState("무명", "청하진", (uint)seed) };
            JourneyState state = run.State;

            while (run.Steps < MaxSteps && run.Ending == null)
            {
                run.Steps++;
                StoryScene next = library.AutomaticScene(state);
                if (next == null)
                {
                    List<StoryScene> open = library.OpenScenes(state);
                    // 다쳤으면 쉬고, 가끔 수련하고, 고를 장면이 있으면 고르고, 아니면 길을 떠난다.
                    int inn = library.Places[state.Place].InnPrice;
                    if (state.Injury >= 20) { if (inn > 0 && state.Silver >= inn) state.Lodge(inn); else state.Rest(2); continue; }
                    uint roll = rng.NextUInt() % 10;
                    LearnedArt art = state.Arts.Count == 0 ? null : state.Arts[(int)(rng.NextUInt() % (uint)state.Arts.Count)];
                    if (roll < 5 && art != null && state.CanTrain(art)) { state.Train(art); continue; }
                    List<Passerby> rivals = library.FolkAt(state).FindAll(p => library.CanDuel(p, state));
                    if (roll == 5 && rivals.Count > 0) { run.Play(library, rivals[(int)(rng.NextUInt() % (uint)rivals.Count)].Duel, rng, skill); continue; }
                    if (open.Count > 0 && roll < 8) next = open[(int)(rng.NextUInt() % (uint)open.Count)];
                    else { run.Wander(library, rng); continue; }
                }
                run.Play(library, next, rng, skill);
            }
            return run;
        }

        private void Wander(StoryLibrary library, Jianghu.Core.Rng.IRandomSource rng)
        {
            // 본줄기 사건이 있는 이웃이 보이면 대개 그리 간다. 사람도 지도의 표시를 보고 고른다.
            var ways = new List<string>(library.Places[State.Place].Roads.Keys);
            List<string> called = ways.FindAll(to => library.HasStory(State, to, false));
            if (called.Count > 0 && rng.NextUInt() % 10 < 7) ways = called;
            library.Travel(State, ways[(int)(rng.NextUInt() % (uint)ways.Count)]);
            StoryScene met = library.RoadScene(State);
            if (met != null) Play(library, met, rng, 0.6);
        }

        private void Play(StoryLibrary library, StoryScene scene, Jianghu.Core.Rng.IRandomSource rng, double skill)
        {
            var runner = new StoryRunner(library, State, scene);
            while (runner.Beat != StoryBeat.Done)
            {
                LastScene = runner.SceneTitle;
                Steps++;
                switch (runner.Beat)
                {
                    case StoryBeat.Say: case StoryBeat.Curtain: runner.Next(); break;
                    case StoryBeat.Choice: runner.Choose((int)(rng.NextUInt() % (uint)runner.Options.Count)); break;
                    case StoryBeat.Battle:
                        string foe = runner.Battle.FoeAt(0).Name + (runner.Battle.FoeCount > 1 ? " 외 " + (runner.Battle.FoeCount - 1) : "");
                        Fight(runner.Battle, rng, skill);
                        Fights.Add((foe, runner.Battle.Phase == LiveBattlePhase.Won,
                            runner.Battle.HeroHealth * 100 / runner.Battle.Hero.Stats.MaxHealth));
                        runner.FinishBattle();
                        break;
                    case StoryBeat.Ending: Ending = runner.EndingName; return;
                }
            }
        }

        /// <summary><paramref name="skill"/> 의 확률로 살초를 제대로 읽고, 아니면 아무 답이나 한다.</summary>
        public static void Fight(CombatResolver.LiveBattle battle, Jianghu.Core.Rng.IRandomSource rng, double skill)
        {
            while (!battle.IsOver)
            {
                if (battle.Phase == LiveBattlePhase.Crisis)
                {
                    var answer = (CrisisAnswer)(rng.NextUInt() % 3);
                    if (rng.NextUInt() % 1000 < skill * 1000)
                    {
                        for (int a = 0; a < 3; a++)
                            if (battle.GradeOf((CrisisAnswer)a) < battle.GradeOf(answer)) answer = (CrisisAnswer)a;
                    }
                    battle.Answer(answer);
                    continue;
                }

                if (skill > 0)
                {
                    bool hurt = battle.HeroHealth * 2 < battle.Hero.Stats.MaxHealth;
                    if (hurt && battle.CanUseFinisher(ArtKind.Internal)) { battle.UseFinisher(ArtKind.Internal); continue; }
                    if (battle.CanUseFinisher(ArtKind.Attack)) { battle.UseFinisher(ArtKind.Attack); continue; }
                }
                battle.Step();
            }
        }
    }
}
