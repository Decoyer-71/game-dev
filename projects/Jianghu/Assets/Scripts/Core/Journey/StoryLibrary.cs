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

        /// <summary>실제 경도와 위도. 지도가 이 자리에 찍는다.</summary>
        public double Longitude { get; internal set; }
        public double Latitude { get; internal set; }

        /// <summary>길이 열리는 때. 주인공마다 제 땅이 있고, 남의 땅은 엔딩 뒤에 열린다(places.txt 의 '여는때').</summary>
        internal StoryCondition Opens = StoryCondition.Always;

        /// <summary>걸어 다니는 마을 땅. 시험용 이야기에는 없을 수 있다.</summary>
        public Field Field { get; internal set; }

        /// <summary>입체 배경의 이름. 어떻게 그리는지는 화면이 안다.</summary>
        public string Stage { get; internal set; }

        /// <summary>이웃과 걸리는 날수. 같은 고을 안의 구역끼리는 0 일이다.</summary>
        public IReadOnlyDictionary<string, int> Roads { get; internal set; }

        /// <summary>이 구역이 딸린 고을의 이름. 고을의 한가운데이거나 길이면 비어 있다.</summary>
        public string Town { get; internal set; }
        public bool IsDistrict => Town.Length > 0;

        /// <summary>고을과 고을 사이의 걸어가는 길이면 그 양 끝. 고을이면 비어 있다.</summary>
        public IReadOnlyList<string> Between { get; internal set; }
        public bool IsRoad => Between.Count > 0;

        /// <summary>길의 다른 끝.</summary>
        public string Beyond(string end) => Between[0] == end ? Between[1] : Between[0];

        /// <summary>객잔이 있으면 하룻밤 값, 없으면 0.</summary>
        public int InnPrice { get; internal set; }
        public FieldPoint InnAt { get; internal set; }

        /// <summary>가게에서 파는 병기와 물건. 가게가 없으면 둘 다 비어 있다.</summary>
        public IReadOnlyList<Gear> Wares { get; internal set; }
        public IReadOnlyList<Goods> Sundries { get; internal set; }
        public bool HasShop => Wares.Count + Sundries.Count > 0;
        public FieldPoint ShopAt { get; internal set; }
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
        public FieldPoint At { get; internal set; }

        /// <summary>제자리 둘레를 거니는 반지름(m). 0 이면 서 있는다.</summary>
        public double Roams { get; internal set; }
        public StoryCondition Shown { get; internal set; }

        /// <summary>말을 걸 때마다 다음 줄이 나온다.</summary>
        internal IReadOnlyList<Word> Words;

        /// <summary>처음 보는 사람에게 하는 말. 경계하는 동안에는 이 말만 한다. 주인공의 배경에 따라 다르다.</summary>
        internal IReadOnlyList<Word> FirstWords;

        /// <summary>배경마다 처음부터 얼마나 반기거나 꺼리는가.</summary>
        internal IReadOnlyList<(StoryCondition who, int points)> FirstBonds;

        internal static string MetMarkOf(string who) => "첫인사:" + who;
        private string MetMark => MetMarkOf(BondName);

        /// <summary>이 주인공을 처음부터 얼마나 반기거나 꺼리는가.</summary>
        internal int FirstBondIn(JourneyState state)
        {
            int points = 0;
            foreach ((StoryCondition who, int each) in FirstBonds) if (who.IsMet(state)) points = each;
            return points;
        }

        /// <param name="turn">이번에 몇 번째로 말을 거는가(0부터).</param>
        public string Say(JourneyState state, int turn)
        {
            if (HasBond && (state.MarkOf(MetMark) == 0 || Bond.IsWary(state, BondName)))
            {
                string first = Pick(FirstWords, state, turn);
                state.SetMark(MetMark, 1);
                if (first != null) return first;
            }
            return Pick(Words, state, turn) ?? "";
        }

        private static string Pick(IReadOnlyList<Word> words, JourneyState state, int turn)
        {
            var fit = new List<string>();
            foreach (Word word in words) if (word.When.IsMet(state)) fit.Add(word.Text);
            return fit.Count == 0 ? null : fit[turn % fit.Count];
        }

        /// <summary>사이를 쌓는 이름. 비어 있으면 지나가는 사람이다. 때에 따라 다른 덩어리로 나와도 이 이름이 같으면 같은 사람이다.</summary>
        public string BondName { get; internal set; }
        public bool HasBond => BondName.Length > 0;
        public IReadOnlyList<string> Likes { get; internal set; }
        public IReadOnlyList<Secret> Secrets { get; internal set; }

        /// <summary>하루 한 번의 비무. 겨루지 않는 사람은 null.</summary>
        public StoryScene Duel { get; internal set; }

        /// <summary>사람이 아니라 짐승이다. 말은 걸 수 있다.</summary>
        public double Height { get; internal set; }
    }

    internal readonly struct Word
    {
        public readonly StoryCondition When;
        public readonly string Text;

        private Word(StoryCondition when, string text)
        {
            When = when;
            Text = text;
        }

        public static List<Word> ReadAll(TextBlock b, string key)
        {
            var words = new List<Word>();
            foreach (string line in b.GetAll(key))
            {
                (StoryCondition when, string text) = StoryCondition.Split(line);
                words.Add(new Word(when, text));
            }
            return words;
        }
    }

    /// <summary>
    /// 장(章) 파일 맨 앞의 <c>=== (장)</c> 덩어리 — 그 파일의 본줄기 장면 모두에 걸리는 조건.
    /// <c>배경: 사파</c> 그 주인공의 이야기다 · <c>닿는때: 흑풍산 / 흑풍채_소문</c> 그 전에는 거기서 본줄기가 열리지 않는다.
    /// </summary>
    internal sealed class ChapterRule
    {
        public const string BlockName = "(장)";
        private StoryCondition whose = StoryCondition.Always;
        private readonly Dictionary<string, StoryCondition> reached = new Dictionary<string, StoryCondition>();

        public static ChapterRule Read(TextBlock b)
        {
            var rule = new ChapterRule { whose = b.Get("배경").Length > 0 ? StoryCondition.Parse("배경=" + b.Get("배경")) : StoryCondition.Always };
            foreach (string line in b.GetAll("닿는때"))
            {
                int cut = line.IndexOf('/');
                rule.reached.Add(line.Substring(0, cut).Trim(), StoryCondition.Parse(line.Substring(cut + 1)));
            }
            return rule;
        }

        public StoryCondition For(StoryScene scene)
        {
            if (scene.PlaceName.Length == 0) return scene.Condition;
            StoryCondition all = whose.And(scene.Condition);
            return !scene.Side && reached.TryGetValue(scene.PlaceName, out StoryCondition open) ? open.And(all) : all;
        }
    }

    /// <summary>이야기에 나오는 사람. 말하는 이는 모두 여기 있어야 한다 — 이름 오타를 검사가 잡는다.</summary>
    public sealed class Person
    {
        public string Name { get; internal set; }

        /// <summary>겉모습의 이름. 그림은 화면이 고른다.</summary>
        public string Look { get; internal set; }
        public string Title { get; internal set; }

        /// <summary>한 사람이 아니라 여럿을 부르는 이름(산적 · 교도). 여러 곳에 함께 서 있어도 된다.</summary>
        public bool IsCrowd { get; internal set; }
    }

    /// <summary>적의 본. 싸움마다 새 <see cref="LiveFoe"/> 를 찍어 낸다.</summary>
    public sealed class FoeTemplate
    {
        public string Name { get; internal set; }
        public string Look { get; internal set; }
        public BattleRow Row { get; internal set; }
        public CharacterStats Stats { get; internal set; }
        public int CrisisEvery { get; internal set; }

        /// <summary>옛 영웅의 일화에서 온 버릇(<c>일화: 첫 일합</c>).</summary>
        public FoeFeat Feat { get; internal set; }

        /// <summary>차례마다 돌아가는 자세.</summary>
        public IReadOnlyList<FoeStance> Stances { get; internal set; }

        /// <summary>이기면 얻는 것.</summary>
        public int Silver { get; internal set; }
        public int Lore { get; internal set; }
        public int Exp { get; internal set; }

        internal IReadOnlyList<(MartialArt art, int stage)> Arts;
        internal IReadOnlyList<(MartialArt art, int stage)> CrisisArts;

        /// <summary>둘째 국면의 문턱(체력 %)과 이름(<c>국면: 50 / 이름</c>). 0 이면 국면이 하나다. 장의 끝을 막아선 보스가 가진다.</summary>
        public int TurnAt { get; internal set; }
        public string TurnName { get; internal set; }
        public IReadOnlyList<FoeStance> TurnStances { get; internal set; }
        internal int TurnAttack, TurnCrisisEvery;
        internal IReadOnlyList<(MartialArt art, int stage)> TurnArts, TurnCrisisArts;

        /// <summary>
        /// 져 본 사람은 수를 읽는다. 질 때마다 다음 판의 이 사람이 그만큼 덜 버티고 덜 아프다. 세 번까지 쌓인다.
        /// 준비 없이 와도 몇 번 부딪치면 넘을 수 있고, 준비하고 오면 한 번에 넘는다.
        /// </summary>
        public const int MostReads = 3, ReadHealth = 6, ReadAttack = 1;

        private static CharacterStats Fathomed(CharacterStats body, int read) =>
            read == 0 ? body : new CharacterStats(body.MaxHealth * (100 - read * ReadHealth) / 100, body.MaxQi, Math.Max(0, body.Attack - read * ReadAttack), body.Defense, body.Agility);

        /// <summary>이 사람만 내놓는 장비. 있으면 만상비에서 다시 겨룰 수 있는 이름난 자다.</summary>
        public IReadOnlyList<Treasure> Treasures { get; internal set; }

        /// <summary>같은 사람이 다른 차림으로 나온 것이면 본래의 이름.</summary>
        internal string TrueName;

        /// <summary>겨루러 온 사람이 이 레벨보다 높으면 그만큼 벼르고 나온다. 0 이면 늘 그대로다.</summary>
        internal int Rival;

        /// <summary>동료 하나가 늘 때마다 더 단단해지는 몫(%). 혼자 싸울 때와 여럿이 싸울 때의 고비가 비슷해진다.</summary>
        internal const int CrowdHealth = 60;

        /// <summary>여럿을 홀로 맞서는 사람이 상대 하나가 늘 때마다 더 단단해지고(%) 더 세지는 만큼(<c>맞섬</c> · <c>맞섬공격</c>). 옛 영웅은 혼자 와도 셋이 와도 버거워야 한다.</summary>
        internal int Stands = CrowdHealth, Presses;

        private CharacterStats Crowded(CharacterStats body, int helpers) =>
            helpers == 0 ? body : new CharacterStats(body.MaxHealth * (100 + helpers * Stands) / 100, body.MaxQi, body.Attack + helpers * Presses, body.Defense, body.Agility);

        private CharacterStats Grown(int level)
        {
            int over = Rival > 0 ? Math.Max(0, level - Rival) : 0;
            return over == 0 ? Stats : new CharacterStats(Stats.MaxHealth * (100 + over * 4) / 100, Stats.MaxQi, Stats.Attack + over / 3, Stats.Defense + over / 6, Stats.Agility);
        }

        /// <summary>만상비의 층이 깊을수록 비치는 그림자가 본래보다 세다. 첫 층은 본래의 그 사람이다.</summary>
        private static CharacterStats Deeper(CharacterStats body, int depth)
        {
            int over = Math.Max(0, depth - 1);
            return over == 0 ? body : new CharacterStats(body.MaxHealth * (100 + over * 12) / 100, body.MaxQi, body.Attack + over * 2 / 3, body.Defense + over / 3, body.Agility + over / 4);
        }

        /// <param name="shownName">같은 적이 여럿일 때 구분하는 이름. 전투 기록이 이름으로 사람을 가른다.</param>
        /// <param name="helpers">맞은편에 나를 거들러 나온 동료의 수.</param>
        public LiveFoe Create(string shownName, int level = 0, int depth = 0, int helpers = 0, int read = 0)
        {
            if (TurnAt == 0) read = 0;
            CharacterStats body = Fathomed(Crowded(Deeper(Grown(level), depth), helpers), read);
            FoeTurn turn = TurnAt == 0 ? null : new FoeTurn(TurnAt, TurnName,
                Bodied(shownName, new CharacterStats(body.MaxHealth, body.MaxQi, body.Attack + TurnAttack, body.Defense, body.Agility), TurnArts), TurnCrisisEvery, All(TurnCrisisArts), TurnStances);
            return new LiveFoe(Bodied(shownName, body, Arts), Row, CrisisEvery, All(CrisisArts), Stances, Feat, turn, read);
        }

        private static LearnedArt[] All(IReadOnlyList<(MartialArt art, int stage)> arts)
        {
            var learned = new LearnedArt[arts.Count];
            for (int i = 0; i < learned.Length; i++) learned[i] = Learned(arts[i]);
            return learned;
        }

        private static Combatant Bodied(string name, CharacterStats body, IReadOnlyList<(MartialArt art, int stage)> arts)
        {
            var masteries = new List<DisciplineMastery>();
            LearnedArt[] worn = All(arts);
            for (int i = 0; i < worn.Length; i++)
            {
                Discipline d = worn[i].Art.Discipline;
                if (!d.IsSupport()) masteries.Add(new DisciplineMastery(d, worn[i].TrainingSessions));
            }
            return new Combatant(name, body, new Loadout(worn), masteries);
        }

        internal static LearnedArt Learned((MartialArt art, int stage) entry)
        {
            Alignment alignment = entry.art.Alignment ?? Alignment.Unorthodox;
            return new LearnedArt(entry.art,
                AlignmentCurve.SessionsToReach(alignment, MartialStage.ProficiencyForStage(entry.stage)), alignment);
        }
    }

    /// <summary>한 장면. 장소가 있으면 지도에서 고를 수 있고, 없으면 다른 장면에서만 이어진다.</summary>
    public sealed class StoryScene
    {
        public string Name { get => name; internal set { name = value; Seen = StoryRunner.SeenMark(value); } }
        private string name;

        /// <summary>이 장면을 본 날이 적히는 기억.</summary>
        internal string Seen { get; private set; }
        public string Title { get; internal set; }
        public string PlaceName { get; internal set; }
        public string Stage { get; internal set; }
        public StoryCondition Condition { get; internal set; }

        /// <summary>도착하자마자 시작하는가. 아니면 지도에서 골라야 시작한다.</summary>
        public bool Automatic { get; internal set; }
        public bool Repeatable { get; internal set; }

        /// <summary>끝을 볼 때까지 다시 여는 본줄기(<c>반복: 끝까지</c>) — 진 싸움의 재대결 같은 것. 지도가 새 이야기처럼 표시한다. 그냥 되풀이되는 일(<c>반복: 예</c>)은 표시하지 않는다.</summary>
        public bool Unsettled { get; internal set; }

        /// <summary>한 번 보고 나서 다시 열리기까지의 날수. 0 이면 다시 열리지 않는다.</summary>
        public int Again { get; internal set; }

        /// <summary>곁가지 — 의뢰 · 탐험. 큰 이야기가 닿지 않은 곳에서도 열린다.</summary>
        public bool Side { get; internal set; }

        /// <summary>무대를 바꾸지 않고 마을 땅 위에서 그대로 이야기한다.</summary>
        public bool InPlace { get; internal set; }

        /// <summary>이름표도 표시도 없다. 가까이 가야 반짝이는 것이 보인다.</summary>
        public bool Hidden { get; internal set; }

        /// <summary>땅에 놓인 그림(약초 · 궤짝). 없으면 빈 문자열.</summary>
        public string Prop { get; internal set; }
        public double PropHeight { get; internal set; }

        /// <summary>이 사람에게 말을 걸면 꺼내는 이야기. 거리의 사람 이름이다.</summary>
        public string Companion { get; internal set; }

        /// <summary>한 번 본 것이 아니라 이 기억이 남아야 끝난 일이다(이길 때까지 · 익힐 때까지). 비어 있으면 한 번 보면 끝이다.</summary>
        internal string Until { get; set; } = "";

        /// <summary>이 이야기가 올리는 사이 — 누구와의 몇째 단계인가(<see cref="Kinship"/>). 0 이면 그런 이야기가 아니다.</summary>
        internal string KinWho = "";
        public int KinStep { get; internal set; }

        /// <summary>이만큼(m) 다가가면 저절로 벌어진다 — 길을 막는 도적. 0 이면 말을 걸어야 한다.</summary>
        public double Ambush { get; internal set; }

        /// <summary>무엇인가. 화면이 표시를 고른다.</summary>
        public StoryKind Sort { get; internal set; }

        /// <summary>길을 가는 도중에 만나는 일.</summary>
        public bool OnRoad { get; internal set; }

        /// <summary>마을에서 이 이야기가 기다리는 자리와 거기 선 사람들. 자리를 적지 않았으면 null.</summary>
        public FieldPoint? At { get; internal set; }
        public IReadOnlyList<string> Waiting { get; internal set; }
        internal IReadOnlyList<StoryLine> Lines;
    }

    /// <summary>땅 위에 놓인 일의 종류.</summary>
    public enum StoryKind { Tale = 0, Fight = 1, Find = 2, Drill = 3, Lesson = 4 }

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
    public sealed partial class StoryLibrary
    {
        private readonly Dictionary<string, Place> places = new Dictionary<string, Place>();
        private readonly Dictionary<string, Person> people = new Dictionary<string, Person>();
        private readonly Dictionary<string, FoeTemplate> foes = new Dictionary<string, FoeTemplate>();
        private readonly Dictionary<string, Gear> gears = new Dictionary<string, Gear>();
        private readonly Dictionary<string, Goods> goods = new Dictionary<string, Goods>();
        private readonly List<Passerby> folk = new List<Passerby>();
        private readonly List<Quest> quests = new List<Quest>();
        private readonly List<Sect> sects = new List<Sect>();
        private readonly Dictionary<string, FishingWater> waters = new Dictionary<string, FishingWater>();
        private readonly List<Protagonist> heroes = new List<Protagonist>();
        private readonly List<Landmark> landmarks = new List<Landmark>();
        private readonly Dictionary<string, StoryScene> scenes = new Dictionary<string, StoryScene>();
        private readonly List<StoryScene> sceneOrder = new List<StoryScene>();
        private readonly List<Companion> companions = new List<Companion>();

        private static readonly Regex OptionLine = new Regex(@"^\*\s*(?:\[(?<if>[^\]]*)\])?\s*(?<text>.+?)\s*->\s*(?<to>.+)$");
        private static readonly Regex SayLine = new Regex(@"^(?<who>[^\s:""“][^:""“]{0,14}):\s+(?<text>.+)$");

        public IReadOnlyDictionary<string, Place> Places => places;
        public IReadOnlyDictionary<string, Person> People => people;
        public IReadOnlyDictionary<string, FoeTemplate> Foes => foes;
        public IReadOnlyDictionary<string, Gear> Gears => gears;
        public IReadOnlyDictionary<string, Goods> Goods => goods;
        public IReadOnlyList<Passerby> Folk => folk;
        public IReadOnlyList<Quest> Quests => quests;
        public IReadOnlyList<Companion> Companions => companions;

        private readonly List<FormationSet> sets = new List<FormationSet>();

        /// <summary>함께 서면 켜지는 세트들(sets.txt).</summary>
        public IReadOnlyList<FormationSet> Sets => sets;
        public IReadOnlyList<Protagonist> Heroes => heroes;
        public IReadOnlyList<Sect> Sects => sects;
        public IReadOnlyDictionary<string, FishingWater> Waters => waters;

        /// <summary>그곳의 문파. 없으면 null.</summary>
        public Sect SectAt(string placeName) => sects.Find(s => s.PlaceName == placeName);
        public Sect SectNamed(string name) => sects.Find(s => s.Name == name);

        public Protagonist HeroOf(string background) => heroes.Find(h => h.Background == background) ?? heroes[0];
        public Protagonist HeroOf(JourneyState state) => HeroOf(state.Background);

        /// <summary>저장을 되읽을 때 주인공의 자라는 결을 되찾는 법.</summary>
        public Growth GrowthOf(string background) => HeroOf(background).Growth;

        /// <summary>새 여정. 사람들은 주인공의 배경을 보고 처음부터 반기거나 꺼린다.</summary>
        public JourneyState Begin(Protagonist hero, uint seed)
        {
            var state = new JourneyState(hero.Name, hero.PlaceName, seed, hero.Alignment) { Growth = hero.Growth, Background = hero.Background };
            foreach (string school in hero.Schools) state.Join(school);
            foreach (Passerby each in folk)
                if (each.HasBond)
                    foreach ((StoryCondition who, int points) in each.FirstBonds)
                        if (who.IsMet(state)) state.SetMark(Bond.MarkOf(each.BondName), points);
            return state;
        }

        /// <summary>적어 둔 여정을 되살린다. 문파의 소속이나 동료의 몸이 없던 때의 저장은 지금의 규칙에 맞춰 준다.</summary>
        public JourneyState Restore(string text)
        {
            JourneyState state = JourneySave.Read(text, FindArt, gears, GrowthOf);
            foreach (string school in HeroOf(state).Schools) state.Join(school);
            foreach (Sect sect in sects)
            {
                if (sect.IsMember(state)) state.Join(sect.Name);
                int books = state.MarkOf("비급:" + sect.Name);           // 비급으로 남의 무공을 익히던 때의 것은 심득으로 바꿔 준다
                state.EarnLore(books * StoryCommand.StrangeBookLore);
                state.SetMark("비급:" + sect.Name, 0);
            }
            return state;
        }

        public IReadOnlyList<Landmark> Landmarks => landmarks;
        public IReadOnlyList<StoryScene> Scenes => sceneOrder;

        public bool HasBond(string who)
        {
            foreach (Passerby each in folk) if (each.BondName == who) return true;
            return false;
        }

        /// <summary>에필로그가 남기는 기억. 이것이 있으면 남의 땅과 떠도는 강자가 열린다. ⚠ 결말(8장)을 쓰기 전이라 아직 남기는 장면이 없다 — 쓰면 <see cref="Problems"/> 의 예외를 지운다.</summary>
        public const string EpilogueMark = "엔딩";

        public StoryScene SceneOf(string name)
        {
            return scenes.TryGetValue(name, out StoryScene scene)
                ? scene : throw new ArgumentException("없는 장면이다: " + name, nameof(name));
        }

        // ─────────────── 읽기 ───────────────

        /// <param name="read">heroes · companions · bloom · sets · sects · waters · places · people · foes · items · goods · folk · quests · atlas · field/장소 를 이름으로 읽는 법. 없는 것은 빈 글이다.</param>
        /// <param name="sceneTexts">장(章) 파일들. 앞 장이 먼저다.</param>
        public static StoryLibrary Load(Func<string, string> read, IEnumerable<string> sceneTexts)
        {
            var library = new StoryLibrary();
            foreach (TextBlock b in TextBlock.Parse(read("items"))) library.gears.Add(b.Name, Gear.Read(b));
            foreach (TextBlock b in TextBlock.Parse(read("keepsakes"))) library.gears.Add(b.Name, Gear.Read(b));       // 거리의 사람이 건네는 것과 단골에게만 파는 것
            foreach (TextBlock b in TextBlock.Parse(read("goods")))
                library.goods.Add(b.Name, new Goods { Name = b.Name, About = string.Join("\n", b.Body), Price = b.GetInt("값", 0), Heals = b.GetInt("내상", 0) });
            foreach (TextBlock b in TextBlock.Parse(read("waters"))) library.waters.Add(b.Name, FishingWater.Read(b, library.goods));
            foreach (TextBlock b in TextBlock.Parse(read("sects"))) library.sects.Add(Sect.Read(b));
            foreach (TextBlock b in TextBlock.Parse(read("heroes"))) library.heroes.Add(Protagonist.Read(b));
            foreach (TextBlock b in TextBlock.Parse(read("quests"))) library.quests.Add(Quest.Read(b));
            foreach (TextBlock b in TextBlock.Parse(read("atlas"))) library.landmarks.Add(ReadLandmark(b));
            foreach (TextBlock b in TextBlock.Parse(read("places"))) library.places.Add(b.Name, library.ReadPlace(b, read("field/" + b.Name)));
            foreach (TextBlock b in TextBlock.Parse(read("riddles"))) library.riddles.Add(library.ReadRiddle(b));
            foreach (TextBlock b in TextBlock.Parse(read("folk"))) {
                Passerby person = library.ReadPasserby(b);
                library.folk.Add(person);
                library.Introduce(person, b);
            }
            foreach (TextBlock b in TextBlock.Parse(read("fame"))) library.fames.Add(Fame.Read(b, library));
            foreach (TextBlock b in TextBlock.Parse(read("people")))
            {
                library.people.Add(b.Name, new Person { Name = b.Name, Look = b.Get("모습", b.Name), Title = b.Get("소개"), IsCrowd = b.Get("무리") == "예" });
            }
            foreach (TextBlock b in TextBlock.Parse(read("foes"))) library.foes.Add(b.Name, library.ReadFoe(b));
            foreach (TextBlock b in TextBlock.Parse(read("companions"))) library.companions.Add(Companion.Read(b, library.gears, library));
            Blossom.Weave(TextBlock.Parse(read("bloom")), library.Bodies());
            foreach (TextBlock b in TextBlock.Parse(read("ways"))) library.ways.AddRange(CompanionWay.Read(b, library.CompanionOf(b.Name), library.heroes));     // 특성망을 짠 뒤에 읽는다. 길의 결이 그 망을 함께 쓴다
            foreach (TextBlock b in TextBlock.Parse(read("sets"))) foreach (string line in b.GetAll("세트")) library.sets.Add(FormationSet.Read(line));
            library.SortGears();
            foreach (TextBlock b in TextBlock.Parse(read("wilds"))) library.AddWild(b);
            foreach (string text in sceneTexts)
            {
                var rule = new ChapterRule();
                foreach (TextBlock b in TextBlock.Parse(text))
                {
                    if (b.Name == ChapterRule.BlockName) { rule = ChapterRule.Read(b); continue; }
                    StoryScene scene = library.ReadScene(b);
                    scene.Condition = rule.For(scene);
                    library.Add(scene);
                }
            }
            library.SettleFolk();
            return library;
        }

        private void Add(StoryScene scene)
        {
            if (scenes.ContainsKey(scene.Name)) throw new FormatException("장면 이름이 겹친다: " + scene.Name);
            scenes.Add(scene.Name, scene);
            sceneOrder.Add(scene);
        }

        private static Landmark ReadLandmark(TextBlock b)
        {
            FieldPoint at = FieldPoint.Parse(b.Get("경위"));
            return new Landmark { Name = b.Name, Kind = b.Get("종류"), About = string.Join("\n", b.Body), Longitude = at.X, Latitude = at.Z };
        }

        /// <summary>자리는 '가로 세로' 두 수이거나, 그 땅에 이름 붙여 둔 자리다.</summary>
        private FieldPoint SpotOf(string placeName, string text) =>
            places.TryGetValue(placeName, out Place place) && place.Field != null && place.Field.Spots.TryGetValue(text, out FieldPoint named) ? named : FieldPoint.Parse(text);

        private Passerby ReadPasserby(TextBlock b)
        {
            var person = new Passerby
            {
                Name = b.Name, PlaceName = b.Get("장소"), Look = b.Get("모습", b.Name), Title = b.Get("이름표", b.Get("모습")), At = SpotOf(b.Get("장소"), b.Get("자리", "0 0")),
                Roams = FieldPoint.Number(b.Get("거닐기", "0")), Shown = StoryCondition.Parse(b.Get("조건")), Words = Word.ReadAll(b, "말"), FirstWords = Word.ReadAll(b, "첫말"), FirstBonds = ReadFirstBonds(b),
                BondName = b.Get("인연"), Likes = b.GetList("좋아함"), Secrets = Bond.ReadSecrets(b), Height = FieldPoint.Number(b.Get("키", "0")),
            };
            if (b.Get("비무").Length > 0) person.Duel = MakeDuel(b, person);
            return person;
        }

        /// <summary><c>첫인연: 정파 2, 마교 -3</c></summary>
        private static List<(StoryCondition, int)> ReadFirstBonds(TextBlock b)
        {
            var bonds = new List<(StoryCondition, int)>();
            foreach (string each in b.GetList("첫인연"))
            {
                int cut = each.LastIndexOf(' ');
                if (cut < 0) throw new FormatException(b.Name + ": 첫인연은 '배경 수' 다 — " + each);
                bonds.Add((StoryCondition.Parse("배경=" + each.Substring(0, cut)), int.Parse(each.Substring(cut + 1))));
            }
            return bonds;
        }

        /// <summary>비무는 어디서나 같은 꼴이라 장면을 손으로 쓰지 않고 여기서 짓는다. 이기면 사이가 깊어진다.</summary>
        private StoryScene MakeDuel(TextBlock b, Passerby person)
        {
            StoryLine Command(params string[] args) => new StoryLine { Kind = StoryLineKind.Command, Args = args };
            StoryLine Say(string text) => new StoryLine { Kind = StoryLineKind.Say, Speaker = "", Text = text };
            StoryScene Scene(string kind, params StoryLine[] lines)
            {
                var scene = new StoryScene
                {
                    Name = kind + ":" + b.Name, Title = "비무", PlaceName = "", Stage = "", Condition = StoryCondition.Always, Again = 1, Side = true, InPlace = true,
                    Prop = "", Companion = b.Name, Waiting = new string[0], Lines = lines,
                };
                Add(scene);
                return scene;
            }
            Scene("비무승", person.HasBond ? new[] { Command("인연", person.BondName, Bond.DuelGain.ToString()), Say(b.Get("비무승", "상대가 두 손을 모아 보였다.")) } : new[] { Say(b.Get("비무승", "상대가 두 손을 모아 보였다.")) });
            Scene("비무패", Say(b.Get("비무패", "상대가 손을 내밀어 일으켜 주었다.")));
            return Scene("비무", Command("비무", b.Get("비무"), "비무승:" + b.Name, "비무패:" + b.Name));
        }

        private Place ReadPlace(TextBlock b, string fieldText)
        {
            var wares = new List<Gear>();
            var sundries = new List<Goods>();
            foreach (string name in b.GetList("파는것"))
            {
                if (gears.TryGetValue(name, out Gear ware)) wares.Add(ware);
                else sundries.Add(goods.TryGetValue(name, out Goods thing) ? thing : throw new FormatException(b.Name + ": 없는 것을 판다 — " + name));
            }
            FieldPoint at = FieldPoint.Parse(b.Get("경위", "112 34"));
            Field field = null;
            try { if (fieldText.Length > 0) field = Field.Parse(fieldText); }
            catch (FormatException problem) { throw new FormatException("field/" + b.Name + ": " + problem.Message); }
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
                Longitude = at.X, Latitude = at.Z, Field = field,
                Stage = b.Get("배경", "들"),
                Roads = roads, Opens = StoryCondition.Parse(b.Get("여는때")),
                Town = b.Get("고을"),
                Between = b.GetList("사이"),
                InnPrice = b.GetInt("객잔", 0),
                InnAt = FieldPoint.Parse(b.Get("객잔자리", "0 0")),
                Wares = wares,
                Sundries = sundries,
                ShopAt = FieldPoint.Parse(b.Get("가게자리", "0 0")),
                ShopName = b.Get("간판", "병기점"),
            };
        }

        private static FoeFeat FeatOf(TextBlock b)
        {
            switch (b.Get("일화"))
            {
                case "": return FoeFeat.None;
                case "첫 일합": return FoeFeat.FirstClash;
                default: throw new FormatException(b.Name + ": 없는 일화 — " + b.Get("일화"));
            }
        }

        private FoeTemplate ReadFoe(TextBlock b)
        {
            string[] turn = b.Get("국면").Split('/');
            return new FoeTemplate
            {
                Name = b.Name,
                Look = b.Get("모습", b.Name),
                Row = b.Get("열", "앞") == "뒤" ? BattleRow.Rear : BattleRow.Front,
                Stats = new CharacterStats(
                    b.GetInt("체력", 260), b.GetInt("기력", 50), b.GetInt("공격", 3), b.GetInt("방어", 1), b.GetInt("민첩", 1)),
                Feat = FeatOf(b), Stands = b.GetInt("맞섬", FoeTemplate.CrowdHealth), Presses = b.GetInt("맞섬공격", 0), CrisisEvery = b.GetInt("살초간격", 0), Rival = b.GetInt("맞수", 0),
                Silver = b.GetInt("은전", 0),
                Lore = b.GetInt("심득", 1),
                Exp = b.GetInt("경험", b.GetInt("체력", 260) / 20 + b.GetInt("심득", 1) * 4),
                Arts = ReadArts(b, "무공"),
                CrisisArts = ReadArts(b, "살초"),
                Stances = ReadStances(b, "자세"),
                TurnAt = turn.Length > 1 ? int.Parse(turn[0].Trim()) : 0,
                TurnName = turn.Length > 1 ? turn[1].Trim() : "",
                TurnAttack = b.GetInt("국면공격", 0),
                TurnCrisisEvery = b.GetInt("국면간격", b.GetInt("살초간격", 0)),
                TurnArts = ReadArts(b, b.Get("국면무공").Length > 0 ? "국면무공" : "무공"),
                TurnCrisisArts = ReadArts(b, b.Get("국면살초").Length > 0 ? "국면살초" : "살초"),
                TurnStances = ReadStances(b, b.Get("국면자세").Length > 0 ? "국면자세" : "자세"),
                Treasures = ReadTreasures(b), TrueName = b.Get("본모습", b.Name),
            };
        }

        /// <summary>"막기, 막기, 몰아치기" — 차례마다 하나씩, 끝나면 처음부터.</summary>
        private static List<FoeStance> ReadStances(TextBlock b, string key)
        {
            var stances = new List<FoeStance>();
            foreach (string name in b.GetList(key))
            {
                FoeStance stance = StanceRule.Parse(name);
                if (stance == FoeStance.None) throw new FormatException(b.Name + ": 없는 자세다 — " + name);
                stances.Add(stance);
            }
            return stances;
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
            (string kin, int step) = KinOf(b);
            return new StoryScene
            {
                Name = b.Name, KinWho = kin, KinStep = step,
                Title = b.Get("제목", b.Name),
                PlaceName = b.Get("장소"),
                Stage = b.Get("배경"),
                Condition = StoryCondition.Parse(b.Get("조건")),
                Automatic = b.Get("시작") == "바로",
                Repeatable = b.Get("반복").Length > 0, Unsettled = b.Get("반복") == "끝까지",
                Again = b.GetInt("다시", 0),
                Side = b.Get("갈래") == "곁",
                InPlace = b.Get("무대") == "그대로",
                Hidden = b.Get("숨음") == "예",
                OnRoad = b.Get("길에서") == "예",
                Companion = b.Get("말동무"),
                Prop = PropOf(b, out double tall),
                PropHeight = tall,
                At = b.Get("자리").Length > 0 ? SpotOf(b.Get("장소"), b.Get("자리")) : (FieldPoint?)null,
                Waiting = b.GetList("사람"),
                Lines = lines,
            };
        }

        /// <summary><c>그림: herb 0.8</c> — 그림 이름과 높이(m).</summary>
        private static string PropOf(TextBlock b, out double height)
        {
            string[] w = b.Get("그림").Split(' ');
            height = w.Length > 1 ? FieldPoint.Number(w[1]) : 0.8;
            return w[0];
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

            // 말 앞에도 조건을 붙일 수 있다 — [동료:하연] 하연: …
            (StoryCondition when, string words) = StoryCondition.Split(line);
            Match say = SayLine.Match(words);
            return say.Success
                ? new StoryLine { Kind = StoryLineKind.Say, Speaker = say.Groups["who"].Value.Trim(), Text = say.Groups["text"].Value, Condition = when }
                : new StoryLine { Kind = StoryLineKind.Say, Speaker = "", Text = words, Condition = when };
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

        public static MartialArt FindArt(string name) => MartialArtCatalog.ByName(name);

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
                foreach (Goods thing in place.Sundries) written.Add(Journey.Goods.MarkOf(thing.Name));
                if (place.Field == null) found.Add(place.Name + ": 마을 지도(field)가 없다.");
                else CheckField(place, found);
                if (place.IsDistrict && (!places.TryGetValue(place.Town, out Place town) || town.IsDistrict || town.IsRoad)) found.Add(place.Name + ": 없는 고을의 구역 — " + place.Town);
                if (place.IsRoad)
                {
                    CheckRoad(place, found);
                    continue;
                }
                foreach (KeyValuePair<string, int> road in place.Roads)
                {
                    if (!places.TryGetValue(road.Key, out Place other)) found.Add(place.Name + ": 없는 곳으로 가는 길 — " + road.Key);
                    else if (!other.Roads.TryGetValue(place.Name, out int back) || back != road.Value)
                        found.Add(place.Name + " ↔ " + road.Key + ": 오가는 길이 서로 다르다.");
                }
            }

            CheckRiddles(found);
            foreach (Sect sect in sects)
            {
                if (!places.ContainsKey(sect.PlaceName)) found.Add(sect.Name + ": 없는 곳에 있다 — " + sect.PlaceName);
                foreach (string who in sect.Friends) if (!HasBond(who)) found.Add(sect.Name + ": 인연이 없는 벗 — " + who);
                if (sect.JoinMark.Length > 0) read.Add((sect.Name, sect.JoinMark));
                foreach (StoryCondition when in sect.Shown) foreach (string mark in when.MarksRead) read.Add((sect.Name, mark));
                foreach (string scene in new[] { sect.SparScene, sect.StormScene, sect.TrialScene })
                {
                    if (scene.Length == 0) continue;
                    reached.Add(scene);
                    if (!scenes.ContainsKey(scene)) found.Add(sect.Name + ": 없는 장면 — " + scene);
                }
            }

            foreach (Protagonist hero in heroes) foreach (string school in hero.Schools) if (!new List<string>(Affinity.Schools).Contains(school)) found.Add(hero.Name + ": 없는 문파다 — " + school);
            foreach (Protagonist hero in heroes) if (!places.ContainsKey(hero.PlaceName)) found.Add(hero.Name + ": 없는 곳에서 시작한다 — " + hero.PlaceName);

            foreach (string school in Affinity.Schools) written.Add("소속:" + school);
            foreach (Passerby each in folk)
            {
                foreach (Word word in each.Words) foreach (string mark in word.When.MarksRead) read.Add((each.Name, mark));
                foreach (Secret secret in each.Secrets) foreach (string mark in secret.When.MarksRead) read.Add((each.Name, mark));
                if (each.HasBond && !people.ContainsKey(each.BondName)) found.Add(each.Name + ": 인물에 없는 사람과 인연을 맺는다 — " + each.BondName);
                if (!places.ContainsKey(each.PlaceName)) found.Add(each.Name + ": 없는 장소에 산다 — " + each.PlaceName);
                if (each.Words.Count == 0) found.Add(each.Name + ": 할 말이 없다.");
                foreach (string mark in each.Shown.MarksRead) read.Add((each.Name, mark));
                foreach (string liked in each.Likes) if (!goods.ContainsKey(liked)) found.Add(each.Name + ": 없는 물건을 좋아한다 — " + liked);
                if (each.HasBond) written.Add(Bond.MarkOf(each.BondName));
                else if (each.Secrets.Count > 0) found.Add(each.Name + ": 인연이 없는데 속말이 있다.");
                foreach (Secret secret in each.Secrets) if (secret.Mark.Length > 0) written.Add(secret.Mark);
            }

            foreach (Acquaintance kin in circle) foreach (string mark in kin.MarksRead) read.Add((kin.Name, mark));
            foreach (Fame fame in fames)
            {
                if (!places.ContainsKey(fame.Town)) found.Add(fame.Town + ": 없는 고을의 명성이다.");
                foreach (string road in fame.Beside) if (!places.ContainsKey(road)) found.Add(fame.Town + ": 없는 길을 함께 친다 — " + road);
            }

            foreach (Companion each in companions)
            {
                if (!HasBond(each.Name)) found.Add(each.Name + ": 거리에 없는 사람이 동료다.");
                if (!people.ContainsKey(each.Name)) found.Add(each.Name + ": 인물에 없는 사람이 동료다.");
                foreach ((StoryCondition when, _) in each.Partings) foreach (string mark in when.MarksRead) read.Add((each.Name, mark));
            }
            foreach (FormationSet set in sets)
                foreach (FormationSet.Seat seat in set.Seats)
                    if (seat.Side == null && !companions.Exists(c => c.Name == seat.Who) && !heroes.Exists(h => h.Name == seat.Who)) found.Add(set.Name + ": 없는 사람의 세트다 — " + seat.Who);

            if (scenes.ContainsKey(EchoScene)) foreach (string echo in new[] { EchoScene, EchoWon, EchoLost }) reached.Add(echo);       // 화면이 직접 연다
            CheckTales(reached, found);
            CheckKin(reached, found);
            foreach (StoryScene scene in sceneOrder)
            {
                void Say(string message) => found.Add("[" + scene.Name + "] " + message);

                if (scene.OnRoad) reached.Add(scene.Name);
                if (scene.Companion.Length > 0)
                {
                    reached.Add(scene.Name);
                    if (!folk.Exists(f => f.Name == scene.Companion && (scene.PlaceName.Length == 0 || f.PlaceName == scene.PlaceName))) Say("그곳에 없는 말동무 — " + scene.Companion);
                }
                if (scene.PlaceName.Length > 0)
                {
                    reached.Add(scene.Name);
                    if (!places.ContainsKey(scene.PlaceName)) Say("없는 장소 — " + scene.PlaceName);
                    if (!scene.Automatic && scene.At == null && scene.Companion.Length == 0) Say("마을의 어디인지 '자리:' 가 없다.");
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

            foreach (Notice notice in notices)
            {
                written.Add(TakenMark(notice.Name));
                if (!places.ContainsKey(notice.Town)) found.Add(notice.Name + ": 없는 고을에 붙은 공고 — " + notice.Town);
            }
            foreach (StoryScene scene in sceneOrder)
            {
                written.Add(StoryRunner.SeenMark(scene.Name));
                if (!reached.Contains(scene.Name)) found.Add("[" + scene.Name + "] 어디서도 이어지지 않는 장면이다.");
            }
            foreach (Quest quest in quests)
            {
                foreach (string mark in quest.Shown.MarksRead) read.Add((quest.Name, mark));
                foreach (string mark in quest.Ended.MarksRead) read.Add((quest.Name, mark));
                foreach (Quest.Step step in quest.Steps)
                {
                    foreach (string mark in step.When.MarksRead) read.Add((quest.Name, mark));
                    if (step.PlaceName.Length > 0 && !places.ContainsKey(step.PlaceName)) found.Add(quest.Name + ": 없는 장소로 가라 한다 — " + step.PlaceName);
                }
            }
            written.Add(EpilogueMark);
            foreach ((string where, string mark) in read)
            {
                if (!written.Contains(mark)) found.Add("[" + where + "] 아무도 남기지 않는 기억을 읽는다 — " + mark);
            }
            return found;
        }

        /// <summary>길목마다 이웃이 있고, 그곳에 선 모든 것까지 걸어서 닿는가.</summary>
        private void CheckField(Place place, List<string> found)
        {
            Field field = place.Field;
            // 고을 밖으로 가는 길목은 한가운데가 아니라 딸린 구역에 나 있을 수도 있다
            Place town = TownOf(place.Name);
            foreach (FieldGate gate in field.Gates) if (!place.Roads.ContainsKey(gate.To) && !town.Roads.ContainsKey(gate.To)) found.Add(place.Name + ": 길이 없는 곳으로 난 길목 — " + gate.To);
            foreach (string to in place.Roads.Keys)
            {
                Place at = !place.IsDistrict && !place.IsRoad && places.TryGetValue(to, out Place other) && !other.IsDistrict ? Doorway(place, to) : place;
                if (at?.Field == null || GateTo(at, to) == null) found.Add(place.Name + ": " + to + " (으)로 나가는 길목이 없다.");
            }
            if (field.Gates.Count == 0) return;
            FieldPoint door = field.Gates[0].At;
            void Reach(string what, FieldPoint at)
            {
                FieldPoint near = field.Nearest(at);
                if (near.To(at) > 1.3) found.Add(place.Name + ": 막힌 자리에 있다 — " + what);
                else if (field.Path(door, at) == null) found.Add(place.Name + ": 걸어서 닿지 못한다 — " + what);
            }
            foreach (FieldGate gate in field.Gates) Reach("길목 " + gate.To, gate.At);
            if (place.InnPrice > 0) Reach("객잔", place.InnAt);
            if (place.HasShop) Reach(place.ShopName, place.ShopAt);
            foreach (Riddle riddle in riddles)
            {
                if (riddle.PlaceName != place.Name) continue;
                Reach(riddle.ClueName, riddle.ClueAt);
                foreach (Riddle.Stone stone in riddle.Stones) Reach(stone.Name, stone.At);
            }
            foreach (Sect sect in sects) if (sect.PlaceName == place.Name) Reach(sect.Name + " 연무장", sect.At);
            foreach (Passerby each in folk) if (each.PlaceName == place.Name) Reach(each.Name, each.At);
            foreach (StoryScene scene in sceneOrder) if (scene.PlaceName == place.Name && scene.At != null) Reach(scene.Name, scene.At.Value);
        }

        // ─────────────── 지도에서 보이는 것 ───────────────

        public static FieldGate GateTo(Place place, string to)
        {
            foreach (FieldGate gate in place.Field.Gates) if (gate.To == to) return gate;
            return null;
        }

        // ─────────────── 고을 · 구역 · 길 ───────────────

        /// <summary>그곳이 딸린 고을. 고을이나 길이면 그 자신이다.</summary>
        public Place TownOf(string placeName)
        {
            Place place = places[placeName];
            return place.IsDistrict && places.TryGetValue(place.Town, out Place town) ? town : place;
        }

        /// <summary>고을의 한가운데와 딸린 구역들.</summary>
        public List<Place> PartsOf(string town)
        {
            var parts = new List<Place>();
            foreach (Place place in places.Values) if (place.Name == town || place.Town == town) parts.Add(place);
            return parts;
        }

        /// <summary>그 이웃으로 나가는 길목이 있는 구역. 없으면 null.</summary>
        public Place Doorway(Place town, string to)
        {
            foreach (Place part in PartsOf(town.Name)) if (part.Field != null && GateTo(part, to) != null) return part;
            return null;
        }

        /// <summary>두 고을 사이의 걸어가는 길. 그려 두지 않았으면 null.</summary>
        public Place RoadBetween(string a, string b)
        {
            foreach (Place place in places.Values) if (place.IsRoad && a != b && Contains(place.Between, a) && Contains(place.Between, b)) return place;
            return null;
        }

        private static bool Contains(IReadOnlyList<string> list, string wanted)
        {
            foreach (string each in list) if (each == wanted) return true;
            return false;
        }

        /// <summary>
        /// 다른 곳에서 막 왔을 때 서는 길목. 길에서 왔으면 그 길 쪽, 옆 구역에서 왔으면 그 구역 쪽이다. 곧장 온 것이 아니면 null.
        /// </summary>
        public FieldGate GateFrom(Place here, string before)
        {
            FieldGate gate = GateTo(here, before);
            if (gate != null) return gate;
            if (!places.TryGetValue(before, out Place from)) return null;
            string town = from.IsRoad ? from.Beyond(TownOf(here.Name).Name) : TownOf(before).Name;
            gate = GateTo(here, town);
            if (gate != null || here.IsRoad) return gate;
            Place door = Doorway(TownOf(here.Name), town);
            return door == null ? null : GateTo(here, door.Name);
        }

        /// <summary>길의 양 끝이 고을이고, 양쪽 날수를 더하면 곧장 가는 날수와 같은가.</summary>
        private void CheckRoad(Place road, List<string> found)
        {
            if (road.Between.Count != 2) { found.Add(road.Name + ": 길의 끝은 둘이다."); return; }
            string a = road.Between[0], b = road.Between[1];
            if (!places.TryGetValue(a, out Place one) || !places.ContainsKey(b) || !one.Roads.TryGetValue(b, out int days)) { found.Add(road.Name + ": 이웃하지 않은 곳을 잇는다 — " + a + ", " + b); return; }
            if (!road.Roads.TryGetValue(a, out int first) || !road.Roads.TryGetValue(b, out int second)) found.Add(road.Name + ": 양 끝으로 가는 날수가 없다.");
            else if (first + second != days) found.Add(road.Name + ": 양쪽 날수의 합이 곧장 가는 " + days + "일과 다르다.");
        }

        public bool IsOpen(StoryScene scene, JourneyState state) => scene.PlaceName == state.Place && IsReady(scene, state);

        /// <summary>그곳에 가면 아직 보지 않은 이야기가 있는가. 지도가 표시한다.</summary>
        /// <param name="side">곁가지를 묻는가, 본줄기를 묻는가.</param>
        public bool HasStory(JourneyState state, string placeName, bool side)
        {
            foreach (StoryScene scene in sceneOrder)
                if (scene.Side == side && scene.Sort == StoryKind.Tale && scene.PlaceName.Length > 0 && (!scene.Repeatable || scene.Unsettled) && scene.Again == 0 && !scene.Hidden && (scene.PlaceName == placeName || places[scene.PlaceName].Town == placeName) && IsReady(scene, state)) return true;
            return false;
        }

        public bool IsReady(StoryScene scene, JourneyState state)
        {
            return IsDue(scene, state) && scene.Condition.IsMet(state);
        }

        /// <summary>아직 안 겪었거나, 다시 겪을 때가 되었는가.</summary>
        private static bool IsDue(StoryScene scene, JourneyState state)
        {
            if (scene.Repeatable) return true;
            int seen = state.MarkOf(scene.Until.Length > 0 ? scene.Until : scene.Seen);
            return seen == 0 || (scene.Again > 0 && state.Day - seen >= scene.Again);
        }

        /// <summary>이 사람이 지금 꺼낼 이야기들. 경계하는 사람은 아무 부탁도 하지 않는다.</summary>
        public List<StoryScene> TopicsOf(Passerby person, JourneyState state)
        {
            var topics = new List<StoryScene>();
            if (person.HasBond && Bond.IsWary(state, person.BondName)) return topics;
            bool walking = IsBeside(CompanionOf(person), state);          // 함께 걷는 사람은 그 일이 있는 고을에서만 꺼낸다
            foreach (StoryScene scene in sceneOrder)
                if (scene.Companion == person.Name && scene.PlaceName.Length > 0 && (scene.PlaceName == state.Place || !walking) && IsReady(scene, state)) topics.Add(scene);
            return topics;
        }

        public bool CanDuel(Passerby person, JourneyState state) => person.Duel != null && IsReady(person.Duel, state);

        /// <summary>길에서 무슨 일을 만나는가. 같은 날 같은 길이면 언제나 같다. 아무 일도 없으면 null.</summary>
        public StoryScene RoadScene(JourneyState state)
        {
            var ready = new List<StoryScene>();
            foreach (StoryScene scene in sceneOrder) if (scene.OnRoad && IsReady(scene, state)) ready.Add(scene);
            if (ready.Count == 0) return null;
            var dice = new Rng.XorShiftRandom(unchecked(state.Seed * 31u + (uint)state.Day * 2654435761u + 17u) | 1u);
            dice.NextUInt();
            return dice.NextUInt() % 100 < RoadChance ? ready[(int)(dice.NextUInt() % (uint)ready.Count)] : null;
        }

        /// <summary>길을 한 번 갈 때 무슨 일이 생길 확률(%).</summary>
        private const int RoadChance = 45;

        /// <summary>지금 있는 곳에서 바로 시작되는 장면. 없으면 null.</summary>
        public StoryScene AutomaticScene(JourneyState state)
        {
            foreach (StoryScene scene in sceneOrder) if (scene.Automatic && IsOpen(scene, state)) return scene;
            return KinVisit(state);
        }

        /// <summary>지금 있는 곳에서 고를 수 있는 장면들.</summary>
        public List<StoryScene> OpenScenes(JourneyState state)
        {
            var open = new List<StoryScene>();
            foreach (StoryScene scene in sceneOrder) if (!scene.Automatic && IsOpen(scene, state)) open.Add(scene);
            KeepOnePlaceEach(open, state);
            return open;
        }

        /// <summary>지금 이 거리에 나와 있는 사람들. 나설 차례인 동료는 어느 고을에서나 곁을 걷고, 쉬는 동료는 제 고을에 있다. 이야기에 불려 간 사람은 제자리에 없다.</summary>
        public List<Passerby> FolkAt(JourneyState state)
        {
            var shown = new List<Passerby>();
            List<Companion> party = Party(state);
            foreach (Passerby each in folk)
                if (Walks(party, each.BondName) ? each.Shown.IsMet(state) : each.PlaceName == state.Place && each.Shown.IsMet(state) && !IsCalledAway(each, state)) shown.Add(each);
            return shown;
        }

        /// <summary>곁을 걷는 사람들 가운데 이 이름이 있는가. 행인 백여 명을 걸음마다 묻는 자리라 명부를 뒤지지 않는다.</summary>
        private static bool Walks(List<Companion> party, string name)
        {
            foreach (Companion each in party) if (each.Name == name) return true;
            return false;
        }

        // ─────────────── 동료 ───────────────

        /// <summary>이 사람이 될 수 있는 동료. 동료가 되지 않는 사람이면 null.</summary>
        /// <summary>제 몸으로 자라는 사람들 — 주인공과 동료.</summary>
        private IEnumerable<(string name, Growth growth)> Bodies()
        {
            foreach (Protagonist hero in heroes) yield return (hero.Name, hero.Growth);
            foreach (Companion mate in companions) yield return (mate.Name, mate.Growth);
        }

        public Companion CompanionOf(Passerby person) => companions.Find(c => c.Name == person.BondName);
        public Companion CompanionOf(string name) => companions.Find(c => c.Name == name);

        private readonly List<CompanionWay> ways = new List<CompanionWay>();
        public IReadOnlyList<CompanionWay> Ways => ways;

        /// <summary>이 주인공이 그 사람을 동료로 들이는 길. 없으면 null 이고 벗으로만 지낸다.</summary>
        public CompanionWay WayOf(Companion who, JourneyState state) => ways.Find(w => w.Mate == who.Name && w.Background == state.Background);

        /// <summary>지금 곁을 걷는가 — 함께 다니는 사람 가운데 싸움에 나설 차례인 사람이다.</summary>
        public bool IsBeside(Companion who, JourneyState state) => who != null && Party(state).Contains(who);

        /// <summary>함께 걷는 사람들.</summary>
        public List<Companion> Following(JourneyState state) => companions.FindAll(c => c.IsWith(state));

        /// <summary>단체 싸움에 나설 사람들. 많아야 <see cref="Companion.MaxParty"/> 명.</summary>
        public List<Companion> Party(JourneyState state)
        {
            List<Companion> picked = companions.FindAll(c => c.IsPicked(state));
            if (picked.Count > Companion.MaxParty) picked.RemoveRange(Companion.MaxParty, picked.Count - Companion.MaxParty);
            return picked;
        }

        /// <summary>나서게 하거나 쉬게 한다. 자리가 찼으면 맨 앞사람이 비켜 준다.</summary>
        public void TogglePick(JourneyState state, Companion who)
        {
            List<Companion> party = Party(state);
            bool on = !party.Contains(who);
            foreach (Companion each in companions) if (each.IsWith(state)) each.Pick(state, party.Contains(each));      // 넘쳐서 밀려나 있던 사람을 뚜렷이 쉬게 한다
            if (on && party.Count >= Companion.MaxParty) party[0].Pick(state, false);
            who.Pick(state, on);
        }

        /// <summary>견디지 못하고 떠나는 사람들과 그 말. 떠난 것으로 고쳐 적는다.</summary>
        public List<(Companion who, string word)> PartWays(JourneyState state)
        {
            var left = new List<(Companion, string)>();
            foreach (Companion each in companions)
            {
                if (!each.IsWith(state)) continue;
                foreach ((StoryCondition when, string word) in each.Partings)
                {
                    if (!when.IsMet(state)) continue;
                    each.SetWith(state, false);
                    left.Add((each, word));
                    break;
                }
            }
            return left;
        }

        /// <summary>걸리는 날수. 구역에 서 있으면 그 고을에서 나가는 길로 셈한다. 갈 수 없으면 -1.</summary>
        public int DaysTo(string from, string to)
        {
            if (places[from].Roads.TryGetValue(to, out int days)) return days;
            return TownOf(from).Roads.TryGetValue(to, out days) ? days : -1;
        }

        /// <summary>
        /// 이웃으로 간다. 걸린 날수를 돌려준다. 걸어온 길에서 나서면 그쪽 길목이 난 구역에, 서둘러 왔으면 고을 한가운데에 닿는다.
        /// </summary>
        public int Travel(JourneyState state, string to)
        {
            int days = DaysTo(state.Place, to);
            if (days < 0) throw new InvalidOperationException(state.Place + " 에서 " + to + " (으)로 가는 길이 없다.");
            Place from = places[state.Place];
            Spend(state, days);
            state.Place = from.IsRoad ? (Doorway(places[to], from.Beyond(to)) ?? places[to]).Name : to;
            return days;
        }

        /// <summary>서두르지 않고 길로 나선다. 길의 이쪽 날수만 먼저 간다. 그 길을 돌려준다.</summary>
        public Place SetOut(JourneyState state, string to)
        {
            Place town = TownOf(state.Place), road = RoadBetween(town.Name, to) ?? throw new InvalidOperationException(town.Name + " 와 " + to + " 사이의 길이 그려져 있지 않다.");
            Spend(state, road.Roads[town.Name]);
            state.Place = road.Name;
            return road;
        }

        private static void Spend(JourneyState state, int days)
        {
            state.PassDays(days);
            state.Heal(days * JourneyState.InjuryHealedPerDay / 2);
        }
    }
}
