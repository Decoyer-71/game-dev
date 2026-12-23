using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Jianghu.Core.Characters;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Journey
{
    /// <summary>지도 위의 한 곳.</summary>
    public sealed class Place
    {
        public string Name { get; internal set; }
        public string Kind { get; internal set; }
        public string Description { get; internal set; }

        /// <summary>지도 위의 자리(0~1). 왼쪽 아래가 원점이다.</summary>
        public double X { get; internal set; }
        public double Y { get; internal set; }

        /// <summary>입체 배경의 이름. 어떻게 그리는지는 화면이 안다.</summary>
        public string Stage { get; internal set; }

        /// <summary>이웃과 걸리는 날수.</summary>
        public IReadOnlyDictionary<string, int> Roads { get; internal set; }

        /// <summary>이 조건이 맞아야 지도에 나타난다.</summary>
        public StoryCondition Shown { get; internal set; }

        /// <summary>객잔이 있으면 하룻밤 값, 없으면 0.</summary>
        public int InnPrice { get; internal set; }
        public double InnAt { get; internal set; }

        /// <summary>병기점에서 파는 것. 병기점이 없으면 비어 있다.</summary>
        public IReadOnlyList<Weapon> Wares { get; internal set; }
        public double ShopAt { get; internal set; }
        public string ShopName { get; internal set; }
    }

    /// <summary>거리에서 말을 걸 수 있는 이름 없는 사람.</summary>
    public sealed class Passerby
    {
        public string Name { get; internal set; }
        /// <summary>머리 위에 뜨는 이름. 적지 않으면 모습이 곧 이름이다(대장장이 · 아낙).</summary>
        public string Title { get; internal set; }
        public string PlaceName { get; internal set; }
        public string Look { get; internal set; }
        public double At { get; internal set; }
        public StoryCondition Shown { get; internal set; }

        /// <summary>말을 걸 때마다 다음 줄이 나온다.</summary>
        public IReadOnlyList<string> Words { get; internal set; }
    }

    /// <summary>이야기에 나오는 사람. 말하는 이는 모두 여기 있어야 한다 — 이름 오타를 검사가 잡는다.</summary>
    public sealed class Person
    {
        public string Name { get; internal set; }

        /// <summary>겉모습의 이름. 그림은 화면이 고른다.</summary>
        public string Look { get; internal set; }
        public string Title { get; internal set; }
    }

    /// <summary>적의 본. 싸움마다 새 <see cref="LiveFoe"/> 를 찍어 낸다.</summary>
    public sealed class FoeTemplate
    {
        public string Name { get; internal set; }
        public string Look { get; internal set; }
        public BattleRow Row { get; internal set; }
        public CharacterStats Stats { get; internal set; }
        public int CrisisEvery { get; internal set; }

        /// <summary>이기면 얻는 것.</summary>
        public int Silver { get; internal set; }
        public int Lore { get; internal set; }

        internal IReadOnlyList<(MartialArt art, int stage)> Arts;
        internal IReadOnlyList<(MartialArt art, int stage)> CrisisArts;

        /// <param name="shownName">같은 적이 여럿일 때 구분하는 이름. 전투 기록이 이름으로 사람을 가른다.</param>
        public LiveFoe Create(string shownName)
        {
            var masteries = new List<DisciplineMastery>();
            var worn = new LearnedArt[Arts.Count];
            for (int i = 0; i < worn.Length; i++)
            {
                worn[i] = Learned(Arts[i]);
                Discipline d = worn[i].Art.Discipline;
                if (!d.IsSupport()) masteries.Add(new DisciplineMastery(d, worn[i].TrainingSessions));
            }
            var crisis = new LearnedArt[CrisisArts.Count];
            for (int i = 0; i < crisis.Length; i++) crisis[i] = Learned(CrisisArts[i]);
            return new LiveFoe(new Combatant(shownName, Stats, new Loadout(worn), masteries), Row, CrisisEvery, crisis);
        }

        private static LearnedArt Learned((MartialArt art, int stage) entry)
        {
            Alignment alignment = entry.art.Alignment ?? Alignment.Unorthodox;
            return new LearnedArt(entry.art,
                AlignmentCurve.SessionsToReach(alignment, MartialStage.ProficiencyForStage(entry.stage)), alignment);
        }
    }

    /// <summary>한 장면. 장소가 있으면 지도에서 고를 수 있고, 없으면 다른 장면에서만 이어진다.</summary>
    public sealed class StoryScene
    {
        public string Name { get; internal set; }
        public string Title { get; internal set; }
        public string PlaceName { get; internal set; }
        public string Stage { get; internal set; }
        public StoryCondition Condition { get; internal set; }

        /// <summary>도착하자마자 시작하는가. 아니면 지도에서 골라야 시작한다.</summary>
        public bool Automatic { get; internal set; }
        public bool Repeatable { get; internal set; }

        /// <summary>거리에서 이 이야기가 기다리는 자리(m)와 거기 선 사람들. 자리를 적지 않았으면 null.</summary>
        public double? At { get; internal set; }
        public IReadOnlyList<string> Waiting { get; internal set; }
        internal IReadOnlyList<StoryLine> Lines;
    }

    internal enum StoryLineKind { Say, Command, Option }

    internal sealed class StoryLine
    {
        public StoryLineKind Kind;
        public string Speaker;          // Say: 비어 있으면 서술
        public string Text;             // Say·Option
        public string[] Args;           // Command: [0] 이 명령 이름 · Option: [0] 이 갈 장면
        public StoryCondition Condition = StoryCondition.Always;
    }

    /// <summary>
    /// 이야기 파일 묶음 — 장소·인물·적·장면. **새 콘텐츠는 파일에 덩어리를 더하는 것으로 끝난다.**
    /// 읽을 때 앞뒤를 전부 맞춰 보고(<see cref="Problems"/>), 테스트가 그것을 비어 있게 지킨다.
    /// </summary>
    public sealed class StoryLibrary
    {
        private readonly Dictionary<string, Place> places = new Dictionary<string, Place>();
        private readonly Dictionary<string, Person> people = new Dictionary<string, Person>();
        private readonly Dictionary<string, FoeTemplate> foes = new Dictionary<string, FoeTemplate>();
        private readonly Dictionary<string, Weapon> weapons = new Dictionary<string, Weapon>();
        private readonly List<Passerby> folk = new List<Passerby>();
        private readonly Dictionary<string, StoryScene> scenes = new Dictionary<string, StoryScene>();
        private readonly List<StoryScene> sceneOrder = new List<StoryScene>();

        private static readonly Regex OptionLine = new Regex(@"^\*\s*(?:\[(?<if>[^\]]*)\])?\s*(?<text>.+?)\s*->\s*(?<to>.+)$");
        private static readonly Regex SayLine = new Regex(@"^(?<who>[^\s:""“][^:""“]{0,14}):\s+(?<text>.+)$");

        public IReadOnlyDictionary<string, Place> Places => places;
        public IReadOnlyDictionary<string, Person> People => people;
        public IReadOnlyDictionary<string, FoeTemplate> Foes => foes;
        public IReadOnlyDictionary<string, Weapon> Weapons => weapons;
        public IReadOnlyList<StoryScene> Scenes => sceneOrder;

        public StoryScene SceneOf(string name)
        {
            return scenes.TryGetValue(name, out StoryScene scene)
                ? scene : throw new ArgumentException("없는 장면이다: " + name, nameof(name));
        }

        // ─────────────── 읽기 ───────────────

        /// <param name="read">places · people · foes · items · folk 를 이름으로 읽는 법.</param>
        /// <param name="sceneTexts">장(章) 파일들. 앞 장이 먼저다.</param>
        public static StoryLibrary Load(Func<string, string> read, IEnumerable<string> sceneTexts)
        {
            var library = new StoryLibrary();
            foreach (TextBlock b in TextBlock.Parse(read("items"))) library.weapons.Add(b.Name, ReadWeapon(b));
            foreach (TextBlock b in TextBlock.Parse(read("places"))) library.places.Add(b.Name, library.ReadPlace(b));
            foreach (TextBlock b in TextBlock.Parse(read("folk"))) library.folk.Add(ReadPasserby(b));
            foreach (TextBlock b in TextBlock.Parse(read("people")))
            {
                library.people.Add(b.Name, new Person { Name = b.Name, Look = b.Get("모습", b.Name), Title = b.Get("소개") });
            }
            foreach (TextBlock b in TextBlock.Parse(read("foes"))) library.foes.Add(b.Name, ReadFoe(b));
            foreach (string text in sceneTexts)
            {
                foreach (TextBlock b in TextBlock.Parse(text))
                {
                    StoryScene scene = library.ReadScene(b);
                    if (library.scenes.ContainsKey(scene.Name)) throw new FormatException("장면 이름이 겹친다: " + scene.Name);
                    library.scenes.Add(scene.Name, scene);
                    library.sceneOrder.Add(scene);
                }
            }
            return library;
        }

        private static Weapon ReadWeapon(TextBlock b)
        {
            if (!Weapon.TryKind(b.Get("종류"), out Discipline kind)) throw new FormatException(b.Name + ": 모르는 병기 종류다 — " + b.Get("종류"));
            return new Weapon { Name = b.Name, Kind = kind, Attack = b.GetInt("공격", 0), Price = b.GetInt("값", 0), About = string.Join("\n", b.Body) };
        }

        private static Passerby ReadPasserby(TextBlock b) => new Passerby
        {
            Name = b.Name, PlaceName = b.Get("장소"), Look = b.Get("모습", b.Name), Title = b.Get("이름표", b.Get("모습")), At = Number(b.Get("자리", "0")),
            Shown = StoryCondition.Parse(b.Get("조건")), Words = b.GetAll("말"),
        };

        private static double Number(string text) => double.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

        private Place ReadPlace(TextBlock b)
        {
            var wares = new List<Weapon>();
            foreach (string name in b.GetList("파는것"))
                wares.Add(weapons.TryGetValue(name, out Weapon ware) ? ware : throw new FormatException(b.Name + ": 없는 병기를 판다 — " + name));
            string[] at = b.Get("자리", "0.5 0.5").Split(' ');
            var roads = new Dictionary<string, int>();
            foreach (string road in b.GetList("길"))
            {
                int cut = road.LastIndexOf(' ');
                if (cut < 0) throw new FormatException(b.Name + ": 길은 '장소 날수' 다 — " + road);
                roads[road.Substring(0, cut).Trim()] = int.Parse(road.Substring(cut + 1));
            }
            return new Place
            {
                Name = b.Name,
                Kind = b.Get("종류"),
                Description = string.Join("\n", b.Body),
                X = double.Parse(at[0], System.Globalization.CultureInfo.InvariantCulture),
                Y = double.Parse(at[1], System.Globalization.CultureInfo.InvariantCulture),
                Stage = b.Get("배경", "들"),
                Roads = roads,
                Shown = StoryCondition.Parse(b.Get("조건")),
                InnPrice = b.GetInt("객잔", 0),
                InnAt = Number(b.Get("객잔자리", "0")),
                Wares = wares,
                ShopAt = Number(b.Get("병기자리", "0")),
                ShopName = b.Get("병기간판", "병기점"),
            };
        }

        private static FoeTemplate ReadFoe(TextBlock b)
        {
            return new FoeTemplate
            {
                Name = b.Name,
                Look = b.Get("모습", b.Name),
                Row = b.Get("열", "앞") == "뒤" ? BattleRow.Rear : BattleRow.Front,
                Stats = new CharacterStats(
                    b.GetInt("체력", 260), b.GetInt("기력", 50), b.GetInt("공격", 3), b.GetInt("방어", 1), b.GetInt("민첩", 1)),
                CrisisEvery = b.GetInt("살초간격", 0),
                Silver = b.GetInt("은전", 0),
                Lore = b.GetInt("심득", 1),
                Arts = ReadArts(b, "무공"),
                CrisisArts = ReadArts(b, "살초"),
            };
        }

        /// <summary>"벌중도법 3, 양화신공 2" — 이름과 경지(성).</summary>
        private static List<(MartialArt, int)> ReadArts(TextBlock b, string key)
        {
            var arts = new List<(MartialArt, int)>();
            foreach (string item in b.GetList(key))
            {
                string[] parts = item.Split(' ');
                MartialArt art = FindArt(parts[0]) ?? throw new FormatException(b.Name + ": 없는 무공이다 — " + parts[0]);
                arts.Add((art, parts.Length > 1 ? int.Parse(parts[1]) : 1));
            }
            return arts;
        }

        private StoryScene ReadScene(TextBlock b)
        {
            var lines = new List<StoryLine>();
            foreach (string line in b.Body) lines.Add(ReadLine(b, line));
            return new StoryScene
            {
                Name = b.Name,
                Title = b.Get("제목", b.Name),
                PlaceName = b.Get("장소"),
                Stage = b.Get("배경"),
                Condition = StoryCondition.Parse(b.Get("조건")),
                Automatic = b.Get("시작") == "바로",
                Repeatable = b.Get("반복") == "예",
                At = b.Get("자리").Length > 0 ? Number(b.Get("자리")) : (double?)null,
                Waiting = b.GetList("사람"),
                Lines = lines,
            };
        }

        private static StoryLine ReadLine(TextBlock b, string line)
        {
            if (line[0] == '>') return ReadCommand(b, line);
            if (line[0] == '*')
            {
                Match option = OptionLine.Match(line);
                if (!option.Success) throw new FormatException(b.Name + ": 선택지는 '* [조건] 글 -> 장면' 이다 — " + line);
                return new StoryLine
                {
                    Kind = StoryLineKind.Option,
                    Text = option.Groups["text"].Value,
                    Args = new[] { option.Groups["to"].Value.Trim() },
                    Condition = StoryCondition.Parse(option.Groups["if"].Value),
                };
            }

            Match say = SayLine.Match(line);
            return say.Success
                ? new StoryLine { Kind = StoryLineKind.Say, Speaker = say.Groups["who"].Value.Trim(), Text = say.Groups["text"].Value }
                : new StoryLine { Kind = StoryLineKind.Say, Speaker = "", Text = line };
        }

        /// <summary><c>> 이름 값 / 값 / 값</c>. 앞에 <c>[조건]</c> 을 붙이면 맞을 때만 한다.</summary>
        private static StoryLine ReadCommand(TextBlock b, string line)
        {
            string rest = line.Substring(1).Trim();
            var condition = StoryCondition.Always;
            if (rest.StartsWith("[", StringComparison.Ordinal))
            {
                int close = rest.IndexOf(']');
                if (close < 0) throw new FormatException(b.Name + ": 조건이 닫히지 않았다 — " + line);
                condition = StoryCondition.Parse(rest.Substring(1, close - 1));
                rest = rest.Substring(close + 1).Trim();
            }

            int space = rest.IndexOf(' ');
            var args = new List<string> { space < 0 ? rest : rest.Substring(0, space) };
            if (space >= 0) foreach (string part in rest.Substring(space + 1).Split('/')) args.Add(part.Trim());
            return new StoryLine { Kind = StoryLineKind.Command, Args = args.ToArray(), Condition = condition };
        }

        public static MartialArt FindArt(string name)
        {
            IReadOnlyList<MartialArt> all = MartialArtCatalog.All;
            for (int i = 0; i < all.Count; i++) if (all[i].Name == name) return all[i];
            return null;
        }

        // ─────────────── 앞뒤 맞추기 ───────────────

        /// <summary>끊긴 곳을 모두 찾는다. 비어 있어야 정상이다.</summary>
        public List<string> Problems()
        {
            var found = new List<string>();
            var written = new HashSet<string>();
            var read = new List<(string where, string mark)>();
            var reached = new HashSet<string>();

            foreach (Place place in places.Values)
            {
                foreach (string mark in place.Shown.MarksRead) read.Add((place.Name, mark));
                foreach (KeyValuePair<string, int> road in place.Roads)
                {
                    if (!places.TryGetValue(road.Key, out Place other)) found.Add(place.Name + ": 없는 곳으로 가는 길 — " + road.Key);
                    else if (!other.Roads.TryGetValue(place.Name, out int back) || back != road.Value)
                        found.Add(place.Name + " ↔ " + road.Key + ": 오가는 길이 서로 다르다.");
                }
            }

            foreach (Passerby each in folk)
            {
                if (!places.ContainsKey(each.PlaceName)) found.Add(each.Name + ": 없는 장소에 산다 — " + each.PlaceName);
                if (each.Words.Count == 0) found.Add(each.Name + ": 할 말이 없다.");
                foreach (string mark in each.Shown.MarksRead) read.Add((each.Name, mark));
            }

            foreach (StoryScene scene in sceneOrder)
            {
                void Say(string message) => found.Add("[" + scene.Name + "] " + message);

                if (scene.PlaceName.Length > 0)
                {
                    reached.Add(scene.Name);
                    if (!places.ContainsKey(scene.PlaceName)) Say("없는 장소 — " + scene.PlaceName);
                    if (!scene.Automatic && scene.At == null) Say("거리의 어디인지 '자리:' 가 없다.");
                }
                foreach (string who in scene.Waiting) if (!people.ContainsKey(who)) Say("인물에 없는 사람이 기다린다 — " + who);
                foreach (string mark in scene.Condition.MarksRead) read.Add((scene.Name, mark));

                bool optionsStarted = false;
                foreach (StoryLine line in scene.Lines)
                {
                    foreach (string mark in line.Condition.MarksRead) read.Add((scene.Name, mark));
                    if (line.Kind == StoryLineKind.Option)
                    {
                        optionsStarted = true;
                        reached.Add(line.Args[0]);
                        if (!scenes.ContainsKey(line.Args[0])) Say("없는 장면으로 간다 — " + line.Args[0]);
                        continue;
                    }
                    if (optionsStarted) Say("선택지 뒤에 글이 있다. 읽히지 않는다.");
                    if (line.Kind == StoryLineKind.Say)
                    {
                        if (line.Speaker.Length > 0 && !people.ContainsKey(line.Speaker)) Say("인물에 없는 사람이 말한다 — " + line.Speaker);
                        continue;
                    }

                    StoryCommand command = StoryCommand.Find(line.Args[0]);
                    if (command == null) { Say("모르는 명령 — " + line.Args[0]); continue; }
                    command.Check(this, line.Args, Say, written, reached);
                }
            }

            foreach (StoryScene scene in sceneOrder)
            {
                written.Add(StoryRunner.SeenMark(scene.Name));
                if (!reached.Contains(scene.Name)) found.Add("[" + scene.Name + "] 어디서도 이어지지 않는 장면이다.");
            }
            foreach ((string where, string mark) in read)
            {
                if (!written.Contains(mark)) found.Add("[" + where + "] 아무도 남기지 않는 기억을 읽는다 — " + mark);
            }
            return found;
        }

        // ─────────────── 지도에서 보이는 것 ───────────────

        public bool IsOpen(StoryScene scene, JourneyState state) => scene.PlaceName == state.Place && IsReady(scene, state);

        /// <summary>그곳에 가면 아직 보지 않은 이야기가 있는가. 지도가 표시한다.</summary>
        public bool HasStory(JourneyState state, string placeName)
        {
            foreach (StoryScene scene in sceneOrder) if (scene.PlaceName == placeName && !scene.Repeatable && IsReady(scene, state)) return true;
            return false;
        }

        private static bool IsReady(StoryScene scene, JourneyState state)
        {
            return (scene.Repeatable || state.MarkOf(StoryRunner.SeenMark(scene.Name)) == 0)
                && scene.Condition.IsMet(state);
        }

        /// <summary>지금 있는 곳에서 바로 시작되는 장면. 없으면 null.</summary>
        public StoryScene AutomaticScene(JourneyState state)
        {
            foreach (StoryScene scene in sceneOrder) if (scene.Automatic && IsOpen(scene, state)) return scene;
            return null;
        }

        /// <summary>지금 있는 곳에서 고를 수 있는 장면들.</summary>
        public List<StoryScene> OpenScenes(JourneyState state)
        {
            var open = new List<StoryScene>();
            foreach (StoryScene scene in sceneOrder) if (!scene.Automatic && IsOpen(scene, state)) open.Add(scene);
            return open;
        }

        /// <summary>지금 이 거리에 나와 있는 사람들.</summary>
        public List<Passerby> FolkAt(JourneyState state)
        {
            var shown = new List<Passerby>();
            foreach (Passerby each in folk) if (each.PlaceName == state.Place && each.Shown.IsMet(state)) shown.Add(each);
            return shown;
        }

        public List<Place> VisiblePlaces(JourneyState state)
        {
            var shown = new List<Place>();
            foreach (Place place in places.Values) if (place.Shown.IsMet(state)) shown.Add(place);
            return shown;
        }

        /// <summary>한 걸음 거리의 이웃으로 간다. 걸린 날수를 돌려준다.</summary>
        public int Travel(JourneyState state, string to)
        {
            if (!places[state.Place].Roads.TryGetValue(to, out int days) || !places[to].Shown.IsMet(state))
                throw new InvalidOperationException(state.Place + " 에서 " + to + " (으)로 가는 길이 없다.");
            state.PassDays(days);
            state.Heal(days * JourneyState.InjuryHealedPerDay / 2);
            state.Place = to;
            return days;
        }
    }
}
