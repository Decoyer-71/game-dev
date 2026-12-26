using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>
    /// 1~2장의 싸움과 발견할 거리(<c>foes.txt</c> · <c>wilds.txt</c> · <c>ch57.txt</c>). 눈에 보이는 상자는 열지만 곁가지 싸움은 피하는
    /// **보통 초보자의 손**(<see cref="Stride.Looking"/>)으로 끝까지 걷고, 만난 싸움마다 그때의 몸으로 다시 겨뤄 잰다.
    /// <para>기준 — 첫 싸움들은 순서를 손대지 않아도 90% 이기고 체력이 60% 남는다. 보스는 첫 초식 하나로는 40~70%, 약점에 맞춘 순서로는 75% 넘게 이긴다.
    /// 나머지는 약점에 맞추면 75% 넘게 이긴다. 난수로 재는 값이라 <see cref="Slack"/> 만큼은 봐준다.</para>
    /// </summary>
    public class EarlyRoadTests
    {
        private const int Roads = 40, Rounds = 400;
        private const double Slack = 3;
        private static readonly string[] Backgrounds = { "정파", "사파", "마교", "제천성" };

        /// <summary>시작 초식이 잘 듣는 자세만 나오는 첫 싸움들.</summary>
        private static readonly string[] Openers = { "막아서다", "말을 붙이다", "산길의 싸움", "붉은 밀랍의 술", "호미 든 채주", "두 번 말하지 않는다", "노인을 벤 사람", "못 본 것으로", "버선을 파러 온 사람" };

        /// <summary>자세를 읽고 순서를 바꿔야 하는 보스. 위지연은 세 갈래 가운데 어디서든 만난다.</summary>
        private static readonly string[] Bosses = { "곽대산", "월영", "여울", "위지강" };

        /// <summary>장의 끝을 막아선 메인 보스. 두 국면으로 싸운다. 준비 없이는 몇 번 져 보고 수를 읽어야 넘는다.</summary>
        private static readonly string[] Gates = { "선우현", "붉은 장쇠", "위지연", "구양척" };

        /// <summary>져도 이야기가 이어지는 겨루기. 1장 첫머리에 만날 수도 있어 반반이면 된다.</summary>
        private const string Spar = "유설";

        /// <summary>한 번 진 사람만 모인 판이라 잣대가 다르다. 쉬고 익혀서 돌아오라는 자리다.</summary>
        private static readonly string[] Rematches = { "다시 앞마당에서", "다시 매화 아래에서", "여울을 다시 만나다", "다시 부두로", "위지강과 다시 겨루다", "솔밭으로 다시 오르다", "누이에게 다시 묻다", "다시 뽑는 칼" };

        /// <summary>보통 초보자의 손으로 걸은 길들. 시험 넷이 나눠 본다.</summary>
        private static readonly Dictionary<string, EarlyRoad[]> Walked = new Dictionary<string, EarlyRoad[]>();
        private static StoryLibrary walkedIn;

        private static EarlyRoad[] Looked(string background)
        {
            StoryLibrary library = StoryContentTests.Load();
            if (walkedIn != library) { Walked.Clear(); walkedIn = library; }
            if (!Walked.TryGetValue(background, out EarlyRoad[] roads)) Walked.Add(background, roads = Walk(background, Stride.Looking, Roads));
            return roads;
        }

        [OneTimeTearDown]
        public void 걸은_길을_놓아_준다() { Walked.Clear(); walkedIn = null; }

        private static EarlyRoad[] Walk(string background, Stride stride, int count)
        {
            StoryLibrary library = StoryContentTests.Load();
            var roads = new EarlyRoad[count];
            Parallel.For(0, count, Playthrough.Hands, i => roads[i] = new EarlyRoad(library, background, i + 1, stride));
            return roads;
        }

        /// <summary>싸움마다 처음 만난 순간을 모아 세 가지 순서로 잰다. 재대결은 뺀다.</summary>
        private static List<(string key, Encounter first, EarlyRoad.Result[] by)> Measure(string background)
        {
            StoryLibrary library = StoryContentTests.Load();
            var fights = Looked(background).SelectMany(r => r.Met.GroupBy(m => m.Scene + "|" + m.Foes).Select(g => g.First()))
                .Where(m => !Rematches.Contains(m.Scene)).GroupBy(m => Bosses.Contains(m.Foes) || Gates.Contains(m.Foes) ? m.Foes : m.Scene + " — " + m.Foes).ToList();
            var found = new (string, Encounter, EarlyRoad.Result[])[fights.Count];
            Parallel.For(0, fights.Count, Playthrough.Hands, i =>
            {
                List<Encounter> met = fights[i].Take(40).ToList();
                var by = new[] { new EarlyRoad.Result(), new EarlyRoad.Result(), new EarlyRoad.Result() };
                foreach (Encounter each in met)
                    for (int order = 0; order < 3; order++) by[order].Add(EarlyRoad.Replay(library, each, (Order)order, Rounds / met.Count + 1));
                found[i] = (fights[i].Key, met[0], by);
            });
            return found.ToList();
        }

        [TestCase("정파")]
        [TestCase("사파")]
        [TestCase("마교")]
        [TestCase("제천성")]
        public void 초반의_모든_싸움이_정한_기준_안에_있다(string background)
        {
            Assert.IsEmpty(Looked(background).Where(r => r.Stuck != null).Select(r => r.Stuck), "2장 끝까지 걷지 못했다.");
            var wrong = new List<string>();
            int openers = 0, bosses = 0;
            foreach ((string key, Encounter first, EarlyRoad.Result[] by) in Measure(background))
            {
                EarlyRoad.Result plain = by[(int)Order.First], given = by[(int)Order.Given], read = by[(int)Order.Read];
                string line = $"{key}: 처음 {plain.Rate:F0}% · 그대로 {given.Rate:F0}%({given.Health:F0}) · 읽음 {read.Rate:F0}%";
                bool fine;
                if (Openers.Contains(first.Scene)) { openers++; fine = given.Rate >= 90 && given.Health >= 60 - Slack; }
                else if (Bosses.Contains(first.Foes)) { bosses++; fine = plain.Rate >= 40 - Slack && plain.Rate <= 70 + Slack && read.Rate >= 75 - Slack; }
                else if (Gates.Contains(first.Foes)) continue;          // 아래의 시험이 따로 잰다
                else if (first.Foes == Spar) fine = read.Rate >= 45;
                else fine = read.Rate >= 75 - Slack;
                if (!fine) wrong.Add(line);
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
            Assert.That(openers, Is.GreaterThanOrEqualTo(background == "제천성" ? 1 : 2), "첫 싸움의 이름이 바뀌었다.");
            Assert.That(bosses, Is.GreaterThanOrEqualTo(background == "제천성" ? 0 : 1), "보스의 이름이 바뀌었다.");
        }

        /// <summary>
        /// 메인 보스의 기준 — 초식 하나로 덤비면 열에 셋도 못 이기고, 약점에 맞춰 짜도 첫 판은 반반이다.
        /// 세 번 져서 수를 다 읽으면 같은 몸으로도 열에 일곱은 이기고, 몸을 키워 오면(단전 · 장비 · 심득) 첫 판에도 열에 여섯은 이긴다.
        /// </summary>
        [TestCase("정파")]
        [TestCase("사파")]
        [TestCase("마교")]
        [TestCase("제천성")]
        public void 메인_보스는_준비가_없으면_몇_번_부딪쳐야_넘는다(string background)
        {
            StoryLibrary library = StoryContentTests.Load();
            string gate = null, line = "";
            var by = new EarlyRoad.Result[5];
            foreach (var met in Looked(background).SelectMany(r => r.Met.Where(m => Gates.Contains(m.Foes) && !Rematches.Contains(m.Scene)).Take(1)).GroupBy(m => m.Foes))
            {
                gate = met.Key;
                List<Encounter> each = met.Take(40).ToList();
                Parallel.For(0, by.Length, Playthrough.Hands, i =>
                {
                    by[i] = new EarlyRoad.Result();
                    foreach (Encounter m in each) by[i].Add(EarlyRoad.Replay(library, m, i == 0 ? Order.First : Order.Read, Rounds / each.Count + 1, i == 4 ? 0 : Math.Max(0, i - 1), i == 4));
                });
                line += $"{gate}({each.Count}): 처음 {by[0].Rate:F0} · 읽음 {by[1].Rate:F0} · 한 번 진 뒤 {by[2].Rate:F0} · 두 번 {by[3].Rate:F0} · 키운 몸 {by[4].Rate:F0}\n";
                Assert.That(by[0].Rate, Is.LessThanOrEqualTo(30 + Slack), line);
                Assert.That(by[1].Rate, Is.InRange(25 - Slack, 55 + Slack), line);
                Assert.That(by[3].Rate, Is.GreaterThanOrEqualTo(60 - Slack), line);
                Assert.That(by[4].Rate, Is.GreaterThanOrEqualTo(56 - Slack), line);
            }
            Assert.IsNotNull(gate, "메인 보스를 만나지 못했다.");
            TestContext.WriteLine(line);
        }

        // ─────────────── 발견할 거리 ───────────────

        /// <summary>눈에 보이는 상자나 꾸러미. 조건이 없고 한 번뿐이며 싸우지 않아도 된다.</summary>
        private static bool IsFind(StoryScene s) => s.PlaceName.Length > 0 && s.Side && s.Prop.Length > 0 && !s.Hidden && !s.Repeatable && s.Again == 0 && s.Waiting.Count == 0 && s.Companion.Length == 0 && (s.Sort == StoryKind.Find || s.Sort == StoryKind.Tale);

        /// <summary>그 땅에서 눈에 보이는 것을 모두 열어 얻은 장비와, 무엇이라도 얻은 곳의 수.</summary>
        private static (List<GearItem> gear, int finds) Search(StoryLibrary library, string background, string land)
        {
            JourneyState state = library.Begin(library.HeroOf(background), 1u);
            state.Place = land;
            int had = state.Items.Count, finds = 0;
            foreach (StoryScene scene in library.OpenScenes(state).Where(IsFind).ToList())
            {
                string before = JourneySave.Write(state);
                var runner = new StoryRunner(library, state, scene);
                while (runner.Beat != StoryBeat.Done)
                    if (runner.Beat == StoryBeat.Choice) runner.Choose(0); else runner.Next();
                state.SetMark(StoryRunner.SeenMark(scene.Name), 0);
                if (JourneySave.Write(state) != before) finds++;
            }
            return (state.Items.Skip(had).ToList(), finds);
        }

        [Test]
        public void 초반에_드나드는_모든_땅에_발견할_거리가_있다()
        {
            StoryLibrary library = StoryContentTests.Load();
            var empty = new List<string>();
            foreach (string background in Backgrounds)
            {
                var lands = new HashSet<string>(Walk(background, Stride.Roaming, 12).Concat(Looked(background)).SelectMany(r => r.Visited));
                Assert.That(lands.Count, Is.GreaterThanOrEqualTo(15), background);
                foreach (string land in lands) if (Search(library, background, land).finds == 0) empty.Add(background + " " + land);
            }
            Assert.IsEmpty(empty, string.Join(", ", empty));
        }

        /// <summary>이미 지닌 이름이면 '&gt; 물건' 은 아무것도 주지 않는다. 그래서 궤짝의 장비는 떨어지지도 겹치지도 않는 것이어야 한다.</summary>
        [Test]
        public void 눈에_보이는_궤짝에는_겹치지_않는_일반과_고급만_있다()
        {
            StoryLibrary library = StoryContentTests.Load();
            foreach (string background in Backgrounds)
            {
                var from = new Dictionary<string, string>();
                foreach (string land in library.Places.Keys)
                    foreach (GearItem item in Search(library, background, land).gear)
                    {
                        Assert.LessOrEqual((int)item.Grade, (int)GearGrade.Fine, land + " " + item.Name);
                        Assert.IsFalse(item.Origin.Everywhere, item.Name + " 은 싸움에서도 떨어진다.");
                        Assert.IsFalse(from.TryGetValue(item.Name, out string other), item.Name + " — " + other + " · " + land);
                        from[item.Name] = land;
                    }
                Assert.That(from.Count, Is.GreaterThanOrEqualTo(35), background);
            }
        }

        /// <summary>어느 길로 걸었든, 지난 땅의 상자만으로 다섯 부위가 채워진다. 병기는 시작 무공이 쓰는 종류여야 한다.</summary>
        [TestCase("정파")]
        [TestCase("사파")]
        [TestCase("마교")]
        [TestCase("제천성")]
        public void 초반에_얻는_장비로_부위마다_하나씩_찰_수_있다(string background)
        {
            StoryLibrary library = StoryContentTests.Load();
            var by = new Dictionary<string, List<GearItem>>();
            var missing = new List<string>();
            foreach (EarlyRoad road in Looked(background))
            {
                Discipline own = road.State.Arts.First(a => a.Art.Kind == ArtKind.Attack).Art.Discipline;
                var got = new List<GearItem>();
                foreach (string land in road.Visited)
                {
                    if (!by.TryGetValue(land, out List<GearItem> gear)) by[land] = gear = Search(library, background, land).gear;
                    got.AddRange(gear);
                }
                foreach (GearSlot slot in Enum.GetValues(typeof(GearSlot)))
                    if (!got.Any(i => i.Origin.Slot == slot && (slot != GearSlot.Weapon || i.Origin.Kind == own))) missing.Add(Gear.SlotNames[(int)slot]);
            }
            Assert.IsEmpty(missing, string.Join(", ", missing.GroupBy(m => m).Select(g => g.Key + " " + g.Count() + "길")));
        }
    }

    /// <summary>초식 순서를 어떻게 짜고 싸우는가.</summary>
    public enum Order
    {
        /// <summary>처음 배운 초식 하나로만 친다.</summary>
        First = 0,

        /// <summary>손대지 않은 순서 — 무공을 얻을 때 게임이 넣어 준 그대로.</summary>
        Given = 1,

        /// <summary>지닌 초식을 적의 자세에 가장 잘 맞게 짠다.</summary>
        Read = 2,
    }

    /// <summary>얼마나 살피며 걷는가.</summary>
    public enum Stride
    {
        /// <summary>본줄기만 따라간다. 상자도 지나친다.</summary>
        Straight = 0,

        /// <summary>지나는 고을과 길에서 눈에 보이는 상자를 연다. 곁가지 싸움은 피한다 — 보통의 초보자다.</summary>
        Looking = 1,

        /// <summary>고을에 딸린 땅까지 다 밟고 곁가지 싸움도 한다.</summary>
        Roaming = 2,
    }

    /// <summary>싸움 하나를 앞에 둔 순간.</summary>
    public sealed class Encounter
    {
        public string Scene, Foes, Place, Save;
        public string[] FoeNames;
        public int Level, Index, Chapter;
        public bool Side;

        /// <summary>동료가 함께 나서는 싸움인가. 서리와 여울처럼 이야기가 들인 사람도 곁에서 싸운다.</summary>
        public bool Together;
    }

    /// <summary>
    /// 1장 시작부터 2장 끝까지 걸으며 만나는 싸움을 모두 적어 두고, 그때의 몸으로 다시 겨뤄 승률을 잰다.
    /// 쉴 때 쉬고, 들은 가르침을 배우고, 남는 심득은 초식에 쓰는 보통 손이다. 살초는 열에 여섯을 옳게 읽는다.
    /// </summary>
    public sealed class EarlyRoad
    {
        public const double Skill = 0.6;
        private const int MaxSteps = 30000;

        private readonly StoryLibrary library;
        private readonly XorShiftRandom rng;
        private readonly Stride stride;
        private readonly string last;
        public JourneyState State { get; }
        public List<Encounter> Met { get; } = new List<Encounter>();
        public HashSet<string> Visited { get; } = new HashSet<string>();
        public string Ending { get; private set; }
        public string Stuck { get; private set; }
        private int steps;

        private static readonly Dictionary<string, string> Lasts = new Dictionary<string, string> { { "정파", "매화_매듭" }, { "사파", "사파2_끝" }, { "마교", "마교2_끝" }, { "제천성", "제천1_끝" } };

        public EarlyRoad(StoryLibrary library, string background, int seed, Stride stride)
        {
            this.library = library;
            this.stride = stride;
            last = Lasts[background];
            rng = new XorShiftRandom((uint)seed * 7919u + 13u);
            State = library.Begin(library.HeroOf(background), (uint)seed);
            Walk();
        }

        private int Dice(int n) => (int)(rng.NextUInt() % (uint)n);

        private void Walk()
        {
            while (steps++ < MaxSteps)
            {
                Visited.Add(State.Place);
                if (Ending != null)
                {
                    if (last.Length == 0 || State.MarkOf(last) > 0) return;
                    Ending = null;
                }
                StoryScene next = library.AutomaticScene(State);
                if (next != null) { Tell(next); continue; }
                Tend();
                List<StoryScene> open = library.OpenScenes(State);
                StoryScene lesson = open.Find(s => s.Sort == StoryKind.Lesson && State.Lore >= 4);
                if (lesson != null) { Tell(lesson); continue; }
                if (stride == Stride.Looking && Open()) continue;
                if (stride == Stride.Roaming)
                {
                    StoryScene side = open.Find(s => s.Side && s.Sort != StoryKind.Lesson && !s.Repeatable && State.MarkOf(StoryRunner.SeenMark(s.Name)) == 0);
                    if (side != null) { Tell(side); continue; }
                }
                List<StoryScene> main = open.FindAll(s => !s.Side && (!s.Repeatable || s.Unsettled || State.MarkOf(StoryRunner.SeenMark(s.Name)) == 0 && Dice(2) == 0));
                if (main.Count > 0) { Tell(main[Dice(main.Count)]); continue; }
                if (!Move()) { Stuck = State.Place + " " + State.Day + "일"; return; }
            }
            Stuck = "걸음 다함 " + State.Place;
        }

        /// <summary>쉬고, 좋은 것을 차고, 남는 심득을 초식에 쓴다.</summary>
        private void Tend()
        {
            while (State.Injury >= 10 || State.Vigor < 80) State.Rest(1);
            State.OpenInTurn();
            foreach (GearItem item in State.Items.ToList())
            {
                GearItem now = State.WornBeside(item);
                if (now != null && now != item && Worth(item) > Worth(now)) State.Wear(item);
            }
            int kept = library.Unlearned(State).Count > 0 ? 4 : 0;
            while (true)
            {
                LearnedArt best = null;
                foreach (LearnedArt art in State.Arts)
                {
                    if (!State.IsWorn(art) || !State.CanTrain(art) || State.Lore - State.TrainCost(art) < kept) continue;
                    if (best == null || art.Stage < best.Stage || art.Stage == best.Stage && art == State.EquippedIn(ArtKind.Attack)) best = art;
                }
                if (best == null) return;
                State.Train(best);
            }
        }

        private static int Worth(GearItem i) => i.AmountOf(GearStat.Attack) * 20 + i.AmountOf(GearStat.Defense) * 20 + i.AmountOf(GearStat.Agility) * 10 + i.AmountOf(GearStat.Health);

        /// <summary>본줄기가 부르는 가장 가까운 곳으로 한 걸음. 들은 가르침이 있으면 그곳도 부르는 곳이다.</summary>
        private bool Move()
        {
            var lessons = new HashSet<string>(library.Unlearned(State).Where(s => State.Lore >= 4).Select(s => s.PlaceName));
            bool Calls(string p) => library.Scenes.Any(s => s.PlaceName == p && !s.Side && (!s.Repeatable || s.Unsettled) && library.IsReady(s, State)) || lessons.Contains(p);
            var from = new Dictionary<string, string> { { State.Place, null } };
            var line = new Queue<string>();
            line.Enqueue(State.Place);
            var goals = new List<string>();
            while (line.Count > 0)
            {
                string at = line.Dequeue();
                if (at != State.Place && Calls(at)) goals.Add(at);
                foreach (string to in library.Places[at].Roads.Keys.Concat(library.Places[at].IsDistrict ? library.TownOf(at).Roads.Keys : Enumerable.Empty<string>()))
                    if (!from.ContainsKey(to) && !library.IsSealed(State, to)) { from[to] = at; line.Enqueue(to); }
            }
            if (aim == null || !goals.Contains(aim)) aim = goals.Count == 0 ? null : goals[Dice(goals.Count)];
            string goal = aim;
            if (goal == null)
            {
                // 부르는 곳이 안 보이면 날을 보낸다 — 며칠 뒤 열리는 것이 있다
                if (waited++ > 40) return false;
                State.Rest(1);
                return true;
            }
            waited = 0;
            string step = goal;
            while (from[step] != State.Place) step = from[step];
            if (stride == Stride.Roaming) foreach (Place part in library.PartsOf(library.TownOf(State.Place).Name)) Explore(part.Name);
            Place road = stride != Stride.Straight ? library.RoadBetween(library.TownOf(State.Place).Name, step) : null;
            string back = State.Place;
            if (road != null && toured.Add(road.Name)) { State.Place = road.Name; Clear(); State.Place = back; }
            library.Travel(State, step);
            return true;
        }

        private int waited;
        private string aim;
        private readonly HashSet<string> toured = new HashSet<string>();

        private void Explore(string part)
        {
            if (part == State.Place || !toured.Add(part) || library.IsSealed(State, part)) return;
            string back = State.Place;
            State.Place = part;
            Clear();
            State.Place = back;
        }

        /// <summary>눈에 보이는 상자나 꾸러미 하나를 연다. 숨은 것은 못 본 채 지나간다.</summary>
        private bool Open()
        {
            StoryScene find = library.OpenScenes(State).Find(s => s.Side && s.Prop.Length > 0 && s.Waiting.Count == 0 && (s.Sort == StoryKind.Find || s.Sort == StoryKind.Tale) && !s.Hidden && !s.Repeatable && State.MarkOf(StoryRunner.SeenMark(s.Name)) == 0);
            if (find == null) return false;
            Tell(find);
            return true;
        }

        private void Clear()
        {
            Visited.Add(State.Place);
            if (stride == Stride.Looking) { while (Open()) Tend(); return; }
            while (true)
            {
                Tend();
                StoryScene side = library.OpenScenes(State).Find(s => s.Side && !s.Repeatable && State.MarkOf(StoryRunner.SeenMark(s.Name)) == 0 && s.Sort != StoryKind.Lesson);
                if (side == null || Ending != null) return;
                Tell(side);
            }
        }

        private void Tell(StoryScene scene)
        {
            var runner = new StoryRunner(library, State, scene);
            while (runner.Beat != StoryBeat.Done)
            {
                steps++;
                switch (runner.Beat)
                {
                    case StoryBeat.Choice: runner.Choose(Dice(runner.Options.Count)); break;
                    case StoryBeat.Fishing: runner.FinishFishing(true); break;
                    case StoryBeat.Ending: Ending = runner.EndingName; return;
                    case StoryBeat.Battle:
                        string[] names = runner.Foes.Select(f => Plain(f.Fighter.Name)).ToArray();
                        Met.Add(new Encounter
                        {
                            Scene = runner.SceneName, FoeNames = names, Foes = string.Join(" · ", names), Place = State.Place, Save = JourneySave.Write(State),
                            Level = State.Level, Index = Met.Count, Side = scene.Side, Together = runner.Together,
                        });
                        Fight(runner.Battle, rng, Skill);
                        runner.FinishBattle();
                        break;
                    default: runner.Next(); break;
                }
            }
        }

        private static string Plain(string name) => name.Length > 2 && name[name.Length - 2] == ' ' && "갑을병정무기".IndexOf(name[name.Length - 1]) >= 0 ? name.Substring(0, name.Length - 2) : name;

        // ─────────────── 다시 겨루기 ───────────────

        public sealed class Result
        {
            public int Won, All, Left, Beats;
            public double Rate => All == 0 ? 0 : 100.0 * Won / All;
            public double Health => Won == 0 ? 0 : (double)Left / Won;
            public void Add(Result other) { Won += other.Won; All += other.All; Left += other.Left; Beats += other.Beats; }
        }

        /// <param name="reads">이미 읽어 낸 수.</param>
        /// <param name="grown">채비를 하고 온 몸 — 세 레벨 위, 쥔 무공마다 두 성 위.</param>
        public static Result Replay(StoryLibrary library, Encounter met, Order order, int rounds, int reads = 0, bool grown = false)
        {
            if (reads > 0 || grown)
            {
                JourneyState better = library.Restore(met.Save);
                foreach (string n in met.FoeNames) better.SetMark("읽은수:" + n, reads);
                if (grown) Grow(better);
                met = new Encounter { Scene = met.Scene, FoeNames = met.FoeNames, Foes = met.Foes, Place = met.Place, Save = JourneySave.Write(better), Level = better.Level, Index = met.Index, Side = met.Side, Together = met.Together };
            }
            if (order != Order.Read) return Rounds(library, met, s => Arrange(s, order), rounds, 1u);
            // 어떤 순서가 가장 나은지 먼저 가려내고, 다른 난수로 다시 잰다. 같은 판으로 고르고 재면 운까지 실력이 된다.
            int arts = Attacks(library.Restore(met.Save)).Count;
            var plans = new List<Action<JourneyState>> { s => Arrange(s, Order.First), s => Arrange(s, Order.Given) };
            for (int b = 0; b < arts; b++) { int pick = b; plans.Add(s => Fit(library, s, met, pick)); }
            Action<JourneyState> best = null;
            double top = -1;
            foreach (Action<JourneyState> plan in plans)
            {
                Result r = Rounds(library, met, plan, 160, 900001u);
                double score = r.Rate * 100 + r.Health;
                if (score > top) { top = score; best = plan; }
            }
            return Rounds(library, met, best, rounds, 1u);
        }

        /// <summary>채비를 하고 온 몸. 만상비와 곁가지를 몇 판 돌면 닿는 만큼이다.</summary>
        private static void Grow(JourneyState s)
        {
            int goal = s.Level + 3;
            while (s.Level < goal) s.EarnExp(20);
            foreach (LearnedArt art in s.Arts.Where(s.IsWorn).ToList())
                for (int i = 0; i < 2 && !s.IsAtPeak(art); i++) { s.EarnLore(s.TrainCost(art)); if (s.CanTrain(art)) s.Train(art); }
        }

        private static List<LearnedArt> Attacks(JourneyState s) => s.Arts.Where(a => a.Art.Kind == ArtKind.Attack && s.CanWield(a.Art)).ToList();

        private static void Arrange(JourneyState s, Order order)
        {
            if (order != Order.First) return;
            while (s.Tactics.Count > 0) s.ClearTactic(0);
            List<LearnedArt> arts = Attacks(s);
            if (arts.Count > 0) s.Equip(arts[0]);
        }

        /// <summary>바탕 초식 하나를 정하고, 나머지는 적이 실제로 취하는 자세 가운데 바탕이 못 뚫는 것에 얹는다.</summary>
        private static void Fit(StoryLibrary library, JourneyState s, Encounter met, int basic)
        {
            while (s.Tactics.Count > 0) s.ClearTactic(0);
            List<LearnedArt> arts = Attacks(s);
            if (arts.Count == 0) return;
            s.Equip(arts[basic]);
            FoeStance own = StanceRule.StrongAgainst(arts[basic].Art);
            foreach (IGrouping<FoeStance, FoeStance> g in met.FoeNames.SelectMany(n => library.Foes[n].TurnAt > 0 ? library.Foes[n].Stances.Concat(library.Foes[n].TurnStances) : library.Foes[n].Stances).GroupBy(x => x).OrderByDescending(g => g.Count()))
            {
                if (g.Key == own || s.Tactics.Count >= JourneyState.MaxTactics) continue;
                LearnedArt fit = arts.Where(a => a != arts[basic] && StanceRule.StrongAgainst(a.Art) == g.Key && !s.IsWorn(a)).OrderByDescending(a => a.Stage).FirstOrDefault();
                if (fit != null) s.SetTactic(s.Tactics.Count, TacticRule.Against(g.Key).Value, fit);
            }
        }

        private static Result Rounds(StoryLibrary library, Encounter met, Action<JourneyState> arrange, int rounds, uint seed)
        {
            JourneyState state = library.Restore(met.Save);
            arrange(state);
            Combatant me = state.ToCombatant();
            IReadOnlyList<TacticMove> moves = state.ToMoves();
            List<Companion> party = met.Together ? library.Party(state) : new List<Companion>();
            List<LiveAlly> allies = party.Count > 0 ? party.ConvertAll(c => c.ToAlly(state)) : null;
            var used = new Dictionary<string, int>();
            var foes = new List<LiveFoe>();
            foreach (string n in met.FoeNames)
            {
                used[n] = used.TryGetValue(n, out int k) ? k + 1 : 1;
                foes.Add(library.Foes[n].Create(met.FoeNames.Count(x => x == n) > 1 ? n + " " + "갑을병정무기"[used[n] - 1] : n, state.Level, 0, party.Count, library.ReadsOf(state, library.Foes[n])));
            }
            var sum = new Result();
            for (int i = 0; i < rounds; i++)
            {
                uint s = unchecked(seed + (uint)i * 2654435761u + (uint)met.Index * 97u) | 1u;
                var battle = new CombatResolver.LiveBattle(me, foes, new XorShiftRandom(s), 0, moves, allies, state.Vigor);
                sum.Beats += Fight(battle, new XorShiftRandom(unchecked(s * 40503u) | 1u), Skill);
                sum.All++;
                if (battle.Phase != LiveBattlePhase.Won) continue;
                sum.Won++;
                sum.Left += battle.HeroHealth * 100 / battle.Hero.Stats.MaxHealth;
            }
            return sum;
        }

        /// <summary>StoryContentTests 의 손과 같다 — 다치면 내공, 아니면 공격 절초. 살초는 <paramref name="skill"/> 만큼 옳게 읽는다.</summary>
        public static int Fight(CombatResolver.LiveBattle battle, IRandomSource dice, double skill)
        {
            int beats = 0;
            while (!battle.IsOver)
            {
                beats++;
                if (battle.Phase == LiveBattlePhase.Crisis)
                {
                    var answer = (CrisisAnswer)(dice.NextUInt() % 3);
                    if (dice.NextUInt() % 1000 < skill * 1000)
                        for (int a = 0; a < 3; a++) if (battle.GradeOf((CrisisAnswer)a) < battle.GradeOf(answer)) answer = (CrisisAnswer)a;
                    battle.Answer(answer);
                    continue;
                }
                bool hurt = battle.HeroHealth * 2 < battle.Hero.Stats.MaxHealth;
                if (hurt && battle.CanUseFinisher(ArtKind.Internal)) { battle.UseFinisher(ArtKind.Internal); continue; }
                if (battle.CanUseFinisher(ArtKind.Attack)) { battle.UseFinisher(ArtKind.Attack); continue; }
                battle.Step();
            }
            return beats;
        }
    }
}
