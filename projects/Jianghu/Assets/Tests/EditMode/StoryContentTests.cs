using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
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

        /// <summary>그림이 든 Resources 폴더. 부르는 파일의 자리에 기대지 않는다.</summary>
        internal static string Resources() => Path.Combine(Folder(), "..");

        /// <summary>이야기 파일 하나의 글.</summary>
        internal static string TextOf(string file) => File.ReadAllText(Path.Combine(Folder(), file));

        private static readonly object Gate = new object();
        private static StoryLibrary shared;
        private static string sharedStamp;

        /// <summary>
        /// 이야기 장부. **한 권을 모든 시험이 나눠 읽는다** — 읽은 뒤에는 아무도 고치지 않으니 여러 스레드가 함께 봐도 된다.
        /// 에디터의 Mono 에서는 한 권을 읽는 데 0.15초 · 5MB 가 든다. 병렬로 걷는 시험 하나가 142권을 읽어 833MB 를 붙들고 있었다(2026-12-25).
        /// 이야기 파일이 바뀌면 다시 읽는다. 에디터는 글만 고쳤을 때 정적 필드를 비우지 않는다.
        /// </summary>
        internal static StoryLibrary Load()
        {
            var stamp = new System.Text.StringBuilder();
            foreach (FileInfo file in new DirectoryInfo(Folder()).GetFiles("*.txt", SearchOption.AllDirectories)) stamp.Append(file.FullName).Append(file.LastWriteTimeUtc.Ticks).Append(' ').Append(file.Length);
            lock (Gate)
            {
                if (shared == null || sharedStamp != stamp.ToString()) { shared = Read(); sharedStamp = stamp.ToString(); }
                return shared;
            }
        }

        /// <param name="more">아직 쓰지 않은 장의 규칙을 시험할 때 덧붙이는 장면.</param>
        internal static StoryLibrary Read(params string[] more)
        {
            string folder = Folder();
            var scenes = new List<string>();
            string[] files = Directory.GetFiles(folder, "ch*.txt");
            Array.Sort(files, StringComparer.Ordinal);
            foreach (string file in files) scenes.Add(File.ReadAllText(file));
            scenes.AddRange(more);
            return StoryLibrary.Load(name => File.Exists(Path.Combine(folder, name + ".txt")) ? File.ReadAllText(Path.Combine(folder, name + ".txt")) : "", scenes);
        }

        [Test]
        public void 이야기에_끊긴_곳이_없다()
        {
            List<string> problems = Load().Problems();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>적의 무공 줄에 공격 무공을 둘 적으면 싸움이 열리는 순간에야 터진다(2026-12-24 밟음). 전부 한 번 세워 본다.</summary>
        [Test]
        public void 모든_적이_싸움에_설_수_있다()
        {
            foreach (FoeTemplate foe in Load().Foes.Values) Assert.DoesNotThrow(() => foe.Create(foe.Name), foe.Name);
        }

        /// <summary>
        /// 의뢰와 소문은 첫 장면 말고 큰 이야기를 하나도 진행하지 않아도 받아서 끝낼 수 있어야 한다 — 이 게임은 외길이 아니다.
        /// 배경마다 꺼리는 사람이 다르므로, 경계를 풀고 전부 끝낼 수 있는지도 함께 본다.
        /// </summary>
        [Test]
        public void 본줄기를_덮어_두어도_의뢰를_전부_끝낼_수_있다([Values("정파", "사파", "마교", "제천성")] string background)
        {
            StoryLibrary library = Load();
            var rng = new Jianghu.Core.Rng.XorShiftRandom(77u);
            JourneyState state = Playthrough.Begin(library, background, 77u);
            state.EarnSilver(500);
            var run = Playthrough.For(state);
            run.Tell(library, library.AutomaticScene(state), rng);

            for (int day = 0; day < 1200; day++)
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
                List<string> ways = new List<string>(library.Places[state.Place].Roads.Keys).FindAll(to => !library.IsSealed(state, to));
                library.Travel(state, ways[(int)(rng.NextUInt() % (uint)ways.Count)]);
            }

            var left = new List<string>();
            foreach (Quest quest in library.Quests)
                if (quest.Kind != "본줄기" && quest.IsFor(state) && quest.StatusOf(state) != QuestStatus.Done) left.Add(quest.Name + " — " + quest.StatusOf(state) + " " + quest.Now(state)?.Text);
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
                bool town = !place.IsDistrict && !place.IsRoad;
                Assert.GreaterOrEqual(people, town ? 3 : 1, place.Name + " 이 비었다.");
                Assert.GreaterOrEqual(things, town ? 5 : 3, place.Name + " 에 할 일이 적다.");
            }
        }

        [Test]
        public void 네_주인공은_저마다_다른_곳에서_다른_이야기로_시작한다()
        {
            StoryLibrary library = Load();
            var openings = new HashSet<string>();
            foreach (string background in new[] { "정파", "사파", "마교", "제천성" })
            {
                JourneyState state = Playthrough.Begin(library, background, 1u);
                Assert.AreEqual(library.HeroOf(state).PlaceName, state.Place);
                openings.Add(library.AutomaticScene(state).Name);
            }
            Assert.AreEqual(4, openings.Count);
        }

        [Test]
        public void 배경에_따라_첫_인연이_다르고_꺼리는_사람은_부탁하지_않는다()
        {
            StoryLibrary library = Load();
            Passerby guard = null;
            foreach (Passerby p in library.Folk) if (p.BondName == "조렴") guard = p;
            JourneyState ally = Playthrough.Begin(library, "정파", 1u), foe = Playthrough.Begin(library, "마교", 1u);
            Assert.AreEqual("경계", Bond.NameOf(foe, "조렴"));
            Assert.IsEmpty(library.TopicsOf(guard, foe));
            Assert.IsNotEmpty(library.TopicsOf(guard, ally));
            Assert.AreNotEqual(guard.Say(ally, 0), guard.Say(foe, 0));
        }

        /// <summary>진 싸움을 다시 겨룰 자리가 지도에 없어 천 일을 헤맨 여정이 있었다(2026-12-24). 재대결은 끝을 볼 때까지 표시한다.</summary>
        [Test]
        public void 진_싸움을_다시_겨룰_자리는_지도에_보인다()
        {
            StoryLibrary library = Load();
            int count = 0;
            foreach (StoryScene scene in library.Scenes)
            {
                if (!scene.Repeatable || scene.Side) continue;
                bool again = false;
                foreach (string mark in scene.Condition.MarksRead) again |= mark.EndsWith("_재전");
                if (!again) continue;
                count++;
                Assert.IsTrue(scene.Unsettled, scene.Name);
            }
            Assert.GreaterOrEqual(count, 8);
        }

        /// <summary>어떻게 고르든 막다른 길이 없어야 한다. 여러 난수로 끝까지 걸어 본다.</summary>
        [Test]
        public void 아무렇게나_골라도_장의_매듭에_닿는다([Values("정파", "사파", "마교", "제천성")] string background)
        {
            StoryLibrary library = Load();
            var endings = new HashSet<string>();
            Playthrough[] runs = Playthrough.Many(library, 150, 0.6, background);
            for (int seed = 1; seed <= 150; seed++)
            {
                Playthrough run = runs[seed - 1];
                Assert.IsNotNull(run.Ending, "시드 " + seed + " 은 " + run.Steps + "걸음 안에 끝나지 않았다. 마지막: " + run.LastScene);
                endings.Add(run.Ending);
            }
            Assert.GreaterOrEqual(endings.Count, 3, "나온 매듭: " + string.Join(", ", endings));
        }

        /// <summary>앞 장을 어떻게 맺었든 다음 장이 이어지고, 지금 쓰인 마지막 장의 매듭이 고루 나온다. 강운의 여섯째 「북망의 새 주인」은 삼백 번에 네 번뿐이라 다섯이면 된다.</summary>
        [TestCase("정파", "매화_매듭", 5)]
        [TestCase("사파", "사파2_끝", 3)]
        [TestCase("마교", "마교2_끝", 3)]
        [TestCase("마교", "5장_끝", 3)]
        [TestCase("제천성", "제천1_끝", 3)]
        public void 앞_장을_어떻게_맺었든_쓰인_데까지_닿는다(string background, string last, int kinds)
        {
            StoryLibrary library = Load();
            var endings = new HashSet<string>();
            var fights = new SortedDictionary<string, (int won, int all, int left)>(StringComparer.Ordinal);
            Playthrough[] runs = Playthrough.Many(library, 150, 0.6, background, last);
            for (int seed = 1; seed <= 150; seed++)
            {
                Playthrough run = runs[seed - 1];
                Assert.IsNotNull(run.Ending, "시드 " + seed + " 은 " + run.Steps + "걸음 안에 끝나지 않았다. 마지막: " + run.LastScene);
                endings.Add(run.Ending);
                foreach ((string foe, bool won, int left) in run.Fights)
                {
                    fights.TryGetValue(foe, out var sum);
                    fights[foe] = (sum.won + (won ? 1 : 0), sum.all + 1, sum.left + (won ? left : 0));
                }
            }
            foreach (var each in fights) TestContext.WriteLine(each.Key + " — " + each.Value.won + "/" + each.Value.all + " 이김, 이겼을 때 남은 체력 " + each.Value.left / Math.Max(1, each.Value.won) + "%");
            Assert.GreaterOrEqual(endings.Count, kinds, "나온 매듭: " + string.Join(", ", endings));
        }
    }

    /// <summary>사람 대신 여정을 걷는 손. 선택은 무작위, 싸움은 <see cref="Skill"/> 만큼 잘 읽는다.</summary>
    public sealed class Playthrough
    {
        /// <summary>대사 한 줄도 한 걸음이다. 곁가지가 늘어 4000 으로는 헤매기만 하다 끝난 난수가 나왔다(2026-12-24).</summary>
        private const int MaxSteps = 8000;

        public string Ending { get; private set; }
        public int Steps { get; private set; }
        public string LastScene { get; private set; }
        public JourneyState State { get; private set; }

        /// <summary>싸움마다 (적 이름, 이겼는가, 남은 체력 %).</summary>
        public List<(string foe, bool won, int left)> Fights { get; } = new List<(string, bool, int)>();

        /// <summary>
        /// 시험이 나눠 쓰는 손의 수. 에디터의 Mono 는 메모리를 나눠 주는 곳이 하나라 여덟을 넘기면 서로 기다리기만 한다(2026-12-25 에디터에서 잼).
        /// </summary>
        internal static readonly ParallelOptions Hands = new ParallelOptions { MaxDegreeOfParallelism = Type.GetType("Mono.Runtime") != null ? 8 : -1 };

        /// <summary>난수 1번부터 <paramref name="count"/>번까지 나란히 걷는다. 길마다 난수와 여정이 따로라 하나씩 걸은 것과 같다.</summary>
        public static Playthrough[] Many(StoryLibrary library, int count, double skill, string background, string last = "")
        {
            var runs = new Playthrough[count];
            Parallel.For(0, count, Hands, i => runs[i] = Random(library, i + 1, skill, background, last));
            return runs;
        }

        /// <summary>
        /// 웬만큼 걸은 사람이 필요한 시험이 멈추는 곳. 한 사람의 이야기를 여덟 장으로 나눈 뒤로 처음 만나는 매듭은 너무 이르다(2026-12-27).
        /// 나누기 전의 첫 매듭과 레벨이 비슷한 자리다(레벨 16~30).
        /// </summary>
        public static string Seasoned(string background) => background == "정파" ? "3장_끝" : background == "사파" ? "사파1_끝" : background == "마교" ? "마교1_끝" : "제천1_끝";

        public static Playthrough For(JourneyState state) => new Playthrough { State = state };

        /// <summary>장면 하나를 끝까지 겪는다.</summary>
        public void Tell(StoryLibrary library, StoryScene scene, Jianghu.Core.Rng.IRandomSource rng) => Play(library, scene, rng, 0.9);

        public static JourneyState Begin(StoryLibrary library, string background, uint seed)
        {
            Protagonist hero = library.HeroOf(background);
            return library.Begin(hero, seed);
        }

        /// <param name="last">이 기억이 남은 뒤의 매듭에서 멈춘다. 비어 있으면 처음 만나는 매듭에서 멈춘다.</param>
        public static Playthrough Random(StoryLibrary library, int seed, double skill = 0.6, string background = "정파", string last = "", Action<JourneyState> look = null)
        {
            var rng = new Jianghu.Core.Rng.XorShiftRandom((uint)seed * 7919u + 13u);
            var run = new Playthrough { State = Begin(library, background, (uint)seed) };
            JourneyState state = run.State;

            int limit = last.Length > 0 ? MaxSteps * 2 : MaxSteps;
            while (run.Steps < limit)
            {
                if (run.Ending != null)
                {
                    if (last.Length == 0 || state.MarkOf(last) > 0) break;
                    run.Ending = null;
                }
                run.Steps++;
                state.OpenInTurn();
                StoryScene next = library.AutomaticScene(state);
                if (next == null)
                {
                    look?.Invoke(state);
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
            List<string> ways = new List<string>(library.Places[State.Place].Roads.Keys).FindAll(to => !library.IsSealed(State, to));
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
                    case StoryBeat.Say: case StoryBeat.Curtain: case StoryBeat.Outfit: case StoryBeat.Film: case StoryBeat.Joined: runner.Next(); break;
                    case StoryBeat.Choice: runner.Choose((int)(rng.NextUInt() % (uint)runner.Options.Count)); break;
                    case StoryBeat.Battle:
                        string foe = runner.Battle.FoeAt(0).Name + (runner.Battle.FoeCount > 1 ? " 외 " + (runner.Battle.FoeCount - 1) : "");
                        Fight(runner.Battle, rng, skill);
                        Fights.Add((foe, runner.Battle.Phase == LiveBattlePhase.Won,
                            runner.Battle.HeroHealth * 100 / runner.Battle.Hero.Stats.MaxHealth));
                        runner.FinishBattle();
                        break;
                    case StoryBeat.Fishing: runner.FinishFishing(rng.NextUInt() % 3 != 0); break;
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
                    // 동료를 노린 살초는 그 버릇에 맞으면 맡기고, 아니면 나선다.
                    if (battle.CrisisAllyIndex >= 0 && (battle.GradeOfAlly() == CrisisGrade.Good || rng.NextUInt() % 2 == 0)) battle.Entrust();
                    else battle.Answer(answer);
                    continue;
                }

                if (battle.EagerAlly() >= 0) { battle.UseAllyFinisher(battle.EagerAlly()); continue; }          // 전투 화면처럼 동료의 절초는 저절로 나간다
                if (skill > 0)
                {
                    bool hurt = battle.HeroHealth * 2 < battle.Hero.Stats.MaxHealth;
                    if (hurt && battle.CanUseFinisher(ArtKind.Internal)) { battle.UseFinisher(ArtKind.Internal); continue; }
                    int mate = battle.AllyCount == 0 ? -1 : (int)(rng.NextUInt() % (uint)battle.AllyCount);
                    if (battle.CanUseUnison(mate)) { battle.UseUnison(mate); continue; }
                    if (battle.CanUseFinisher(ArtKind.Attack)) { battle.UseFinisher(ArtKind.Attack); continue; }
                }
                battle.Step();
            }
        }
    }
}
