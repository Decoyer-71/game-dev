using System;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Core.Rng;

namespace Jianghu.Core.Journey
{
    public enum StoryBeat
    {
        /// <summary>말이나 서술. <c>Next</c> 로 넘긴다.</summary>
        Say = 0,

        /// <summary>선택. <c>Choose</c> 를 기다린다.</summary>
        Choice = 1,

        /// <summary>싸움. 화면이 <see cref="StoryRunner.Battle"/> 을 진행하고 <c>FinishBattle</c> 을 부른다.</summary>
        Battle = 2,

        /// <summary>장면이 끝났다. 지도로 돌아간다.</summary>
        Done = 3,

        /// <summary>한 장이 매듭지어졌다. 여정은 끝나지 않는다.</summary>
        Ending = 4,

        /// <summary>장이 바뀌는 막. <see cref="StoryRunner.Text"/> 가 큰 글, <see cref="StoryRunner.Speaker"/> 가 작은 글이다. <c>Next</c> 로 넘긴다.</summary>
        Curtain = 5,

        /// <summary>낚시. 화면이 <see cref="StoryRunner.Bite"/> 를 채고 당긴 뒤 <c>FinishFishing</c> 을 부른다.</summary>
        Fishing = 6,

        /// <summary>새 차림을 입는다. 화면이 <see cref="StoryRunner.Dress"/> 를 보이고 <c>Next</c> 로 넘긴다.</summary>
        Outfit = 7,

        /// <summary>주인공의 오프닝 영상. 다 보면 <c>Next</c> 로 넘긴다.</summary>
        Film = 8,

        /// <summary>새 사람이 동료가 되었다. 화면이 <see cref="StoryRunner.Newcomer"/> 를 맞이하고 <c>Next</c> 로 넘긴다.</summary>
        Joined = 9,
    }

    /// <summary>무대에 선 사람의 자세.</summary>
    public enum StoryPose { Stand = 0, Kneel = 1, Down = 2, Gone = 3 }

    /// <summary>
    /// 무대에서 하는 연기 하나. 말과 말 사이에 화면이 차례대로 보여 준다.
    /// <see cref="Act"/> 가 무엇을, <see cref="Detail"/> 이 어떻게(드나드는 쪽 · 의자 · 몸짓 · 다가갈 사람)를 말한다.
    /// </summary>
    public enum StoryAct { Pose = 0, Enter = 1, Leave = 2, Sit = 3, Gesture = 4, Approach = 5, Stroll = 6, Face = 7, Place = 8, Clear = 9 }

    /// <summary>누가 무엇을 하는가. 화면이 다음 말을 보이기 전에 그대로 옮긴다.</summary>
    public readonly struct StoryCue
    {
        public readonly string Who;
        public readonly StoryPose Pose;
        public readonly StoryAct Act;
        public readonly string Detail;

        internal StoryCue(string who, StoryPose pose)
        {
            Who = who;
            Pose = pose;
            Act = StoryAct.Pose;
            Detail = "";
        }

        internal StoryCue(string who, StoryAct act, string detail)
        {
            Who = who;
            Pose = StoryPose.Stand;
            Act = act;
            Detail = detail;
        }
    }

    public readonly struct StoryOption
    {
        public readonly string Text;
        internal readonly string Target;

        internal StoryOption(string text, string target)
        {
            Text = text;
            Target = target;
        }
    }

    /// <summary>장면을 한 박자씩 재생한다. 화면은 <see cref="Beat"/> 만 보고 그리면 된다.</summary>
    public sealed class StoryRunner
    {
        /// <summary>이긴 싸움이 주는 실전 수련.</summary>
        private const int SessionsPerVictory = 6;

        private readonly StoryLibrary library;
        private readonly List<StoryOption> options = new List<StoryOption>();
        private readonly List<string> notices = new List<string>();
        private readonly List<string> foeLooks = new List<string>();
        private readonly List<StoryCue> cues = new List<StoryCue>();
        private readonly List<FoeTemplate> foeTemplates = new List<FoeTemplate>();
        private StoryScene scene;
        private int line;
        private bool stop;
        private bool friendly;
        private bool together;

        /// <summary>동료를 데려온 만큼 적도 단단해지는 싸움. 처음부터 여럿을 맞게 짠 싸움은 그대로다.</summary>
        private bool swelling;
        private string winScene;
        private string loseScene;
        private Action<StoryRunner> challenge;
        private FoeTemplate echo;
        private int depth;
        private List<GearItem> loot;

        public StoryRunner(StoryLibrary library, JourneyState state, StoryScene start) : this(library, state, start, null) { }

        /// <param name="challenge">장면의 글이 끝난 자리에서 벌어지는 싸움. 만상비처럼 상대를 그때 고르는 것에 쓴다.</param>
        internal StoryRunner(StoryLibrary library, JourneyState state, StoryScene start, Action<StoryRunner> challenge)
        {
            this.challenge = challenge;
            this.library = library ?? throw new ArgumentNullException(nameof(library));
            State = state ?? throw new ArgumentNullException(nameof(state));
            sought = challenge != null || IsSought(library, start ?? throw new ArgumentNullException(nameof(start)));
            Enter(start);
            Advance();
        }

        public static string SeenMark(string sceneName) => "본장면:" + sceneName;
        public static string EndingMark(string ending) => "매듭:" + ending;

        public JourneyState State { get; }
        internal StoryLibrary Library => library;
        public StoryBeat Beat { get; private set; }
        public string SceneTitle => scene.Title;

        /// <summary>이 장면의 입체 배경. 장면이 정하지 않았으면 있는 곳의 배경이다.</summary>
        public string Stage { get; private set; }

        /// <summary>장면 한가운데에서 자리를 옮긴 횟수. 늘었으면 화면이 막을 내리고 무대를 새로 차린다.</summary>
        public int Cuts { get; private set; }

        public string Speaker { get; private set; }
        public string Text { get; private set; }
        public IReadOnlyList<StoryOption> Options => options;

        /// <summary>
        /// 벌어진 싸움. 처음 들여다볼 때 지금의 장착과 순서로 시작된다 — 그전까지는 <see cref="Foes"/> 를 보고 채비를 고칠 수 있다.
        /// </summary>
        public CombatResolver.LiveBattle Battle
        {
            get
            {
                if (battle != null || Beat != StoryBeat.Battle) return battle;
                List<Companion> party = Fellows;
                if (swelling && party.Count > 0)
                    for (int i = 0; i < foes.Count; i++) foes[i] = foeTemplates[i].Create(foes[i].Fighter.Name, State.Level, depth, party.Count, foes[i].Read);
                battle = new CombatResolver.LiveBattle(State.ToCombatant(), foes, new XorShiftRandom(State.NextBattleSeed()), State.SpendFreshness(), State.ToMoves(),
                    party.Count > 0 ? party.ConvertAll(c => c.ToAlly(State)) : null, State.Vigor, State.HeldWeapon?.Origin.IsLong == true);
                if (Surprise != Surprise.None) battle.Catch(Surprise);
                return battle;
            }
        }
        private CombatResolver.LiveBattle battle;

        /// <summary>이 싸움을 누가 먼저 걸었는가.</summary>
        public Surprise Surprise { get; private set; }

        /// <summary>
        /// 말없이 맞붙는다. 땅에서 누가 먼저 쳤으니 인사와 물음은 건너뛰고 곧장 싸움으로 간다. 싸움이 없는 장면이면 false.
        /// </summary>
        public bool Clash(Surprise how)
        {
            for (int guard = 0; guard < 40 && Beat != StoryBeat.Battle; guard++)
            {
                if (Beat == StoryBeat.Say) Next();
                else if (Beat == StoryBeat.Choice) Choose(0);
                else return false;
            }
            if (Beat != StoryBeat.Battle) return false;
            Surprise = how;
            return true;
        }
        private readonly List<LiveFoe> foes = new List<LiveFoe>();

        /// <summary>맞붙을 적들.</summary>
        public IReadOnlyList<LiveFoe> Foes => foes;

        /// <summary>동료를 데리고 나설 수 있는 싸움인가. 곁에 아무도 없거나 일대일 비무면 혼자다.</summary>
        public bool Together => together && library.Following(State).Count > 0;

        private List<Companion> Fellows => together ? library.Party(State) : new List<Companion>();

        /// <summary>함께 나서는 동료들의 겉모습. 싸움의 동료 차례와 같다.</summary>
        public IReadOnlyList<string> AllyLooks => Fellows.ConvertAll(c => c.Look);

        /// <summary>싸움에 나온 적들의 겉모습. <see cref="Battle"/> 의 적 순서와 같다.</summary>
        public IReadOnlyList<string> FoeLooks => foeLooks;
        public string EndingName { get; private set; }

        /// <summary>찌를 문 것.</summary>
        public Bite Bite { get; private set; }

        /// <summary>이 싸움에 걸린 은전과 심득. 이긴 화면이 보여 준다.</summary>
        public (int silver, int lore) Spoils
        {
            get
            {
                int silver = 0, lore = 0;
                foreach (FoeTemplate foe in foeTemplates) { silver += foe.Silver; lore += foe.Lore; }
                return echo == null ? (silver, lore) : (silver / 2, lore / 2);
            }
        }

        /// <summary>이긴 싸움에서 떨어진 장비. 이기기 전에는 비어 있다.</summary>
        public IReadOnlyList<GearItem> Loot
        {
            get
            {
                if (loot == null && battle != null && battle.Phase == LiveBattlePhase.Won)
                    loot = Journey.Loot.Roll(library, State, foeTemplates, friendly && echo == null, depth, new XorShiftRandom(unchecked(State.Seed * 1664525u + (uint)State.Battles * 2654435761u) | 1u));
                return loot ?? (IReadOnlyList<GearItem>)Array.Empty<GearItem>();
            }
        }

        /// <summary>이 싸움에 걸린 경험. 타고난 것에 따라 더 얻는 사람이 있다.</summary>
        public int ExpSpoils
        {
            get
            {
                int sum = 0;
                foreach (FoeTemplate foe in foeTemplates) sum += foe.Exp;
                return (echo == null ? sum : sum / 2) * (100 + State.Growth.Learning + State.Blooms[BloomStat.Learning] + State.BonusOf(GearStat.Insight)) / 100;
            }
        }

        // ─────────────── 물리기 ───────────────

        /// <summary>내가 스스로 청한 겨루기인가. 첫 싸움에 나서고 나면 더는 물릴 수 없다.</summary>
        private bool sought;

        /// <summary>청한 뒤로 적은 기억과 그전의 값. 물리면 이대로 되돌린다.</summary>
        private readonly List<(string mark, int before)> written = new List<(string, int)>();

        /// <summary>거리의 비무, 만상비, 문파의 대련 · 도장깨기 · 시험은 내가 청한다. 이야기가 거는 싸움과 길에서 만난 적은 아니다.</summary>
        private static bool IsSought(StoryLibrary library, StoryScene start)
        {
            foreach (Passerby person in library.Folk) if (person.Duel == start) return true;
            foreach (Sect sect in library.Sects) if (start.Name == sect.SparScene || start.Name == sect.StormScene || start.Name == sect.TrialScene) return true;
            return false;
        }

        /// <summary>지금 물릴 수 있는가. 스스로 청한 겨루기의 첫 싸움을 앞두었고 아직 칼을 뽑지 않았을 때뿐이다.</summary>
        public bool CanWithdraw => sought && Beat == StoryBeat.Battle && battle == null && Surprise == Surprise.None;

        /// <summary>청한 겨루기를 물렸다. 장면은 그대로 끝나고, 날 · 기력 · 횟수 · 만상령 · 호감도는 청하기 전과 같다.</summary>
        public bool Withdrawn { get; private set; }

        /// <summary>싸움에 나서지 않고 돌아선다. 청한 뒤로 적은 기억을 모두 되돌린다.</summary>
        public void Withdraw()
        {
            if (!CanWithdraw) throw new InvalidOperationException("물릴 수 있는 싸움이 아니다.");
            for (int i = written.Count - 1; i >= 0; i--) State.SetMark(written[i].mark, written[i].before);
            written.Clear();
            notices.Clear();
            cues.Clear();
            Withdrawn = true;
            Beat = StoryBeat.Done;
        }

        /// <summary>곧 고칠 기억의 지금 값을 적어 둔다. 물리면 되돌린다.</summary>
        private void Remember(string mark)
        {
            if (sought) written.Add((mark, State.MarkOf(mark)));
        }

        /// <summary>쌓인 알림(무공 획득 등)을 꺼내고 비운다.</summary>
        public List<string> TakeNotices()
        {
            var taken = new List<string>(notices);
            notices.Clear();
            return taken;
        }

        /// <summary>쌓인 자세 변화를 꺼내고 비운다.</summary>
        public List<StoryCue> TakeCues()
        {
            var taken = new List<StoryCue>(cues);
            cues.Clear();
            return taken;
        }

        // ─────────────── 진행 ───────────────

        public void Next()
        {
            if (Beat != StoryBeat.Curtain && Beat != StoryBeat.Outfit && Beat != StoryBeat.Film && Beat != StoryBeat.Joined) Require(StoryBeat.Say);
            Advance();
        }

        public void Choose(int index)
        {
            Require(StoryBeat.Choice);
            Enter(library.SceneOf(options[index].Target));
            Advance();
        }

        /// <summary>끝난 싸움의 결과를 이야기로 돌려준다. 지면 대가를 치르고 이야기가 이어진다.</summary>
        public void FinishBattle()
        {
            Require(StoryBeat.Battle);
            if (!Battle.IsOver) throw new InvalidOperationException("싸움이 아직 끝나지 않았다.");

            bool won = Battle.Phase == LiveBattlePhase.Won;
            int left = Battle.HeroHealth, max = Battle.Hero.Stats.MaxHealth;
            List<FoeTemplate> known = library.BeatenBosses(State);
            IReadOnlyList<GearItem> found = Loot;
            List<Companion> fellows = Fellows;
            battle = null;
            sought = false;
            if (won)
            {
                State.BearWounds(left, max);
                State.EarnSilver(Spoils.silver);
                State.EarnLore(Spoils.lore);
                EarnExp(ExpSpoils);
                ShareSpoils(ExpSpoils, Spoils.lore, fellows);
                foreach (GearItem item in found) State.Gain(item);
                foreach (FoeTemplate boss in library.BeatenBosses(State)) if (!known.Contains(boss)) Notify("만상비의 새 그림자   " + boss.Name);
                if (echo != null) library.ClearDepth(State, echo, depth);
                State.LearnFromBattle(SessionsPerVictory);
                foreach (LearnedArt art in State.TakeInsights()) Notify(Invention.InsightLine(art));
                foreach ((string who, LearnedArt art) in library.OpenBooks(State)) Notify(who + " — 서책 개봉. " + art.Art.Name + " 습득");
            }
            else if (friendly)
            {
                State.SufferSpar();
                Notify("비무에서 졌다. 내상 " + JourneyState.SparInjury + "%");
                Fathom();
            }
            else
            {
                State.SufferDefeat();
                Notify("쓰러졌다. " + JourneyState.DefeatDays + "일이 지나고, 내상이 남았다.");
                Fathom();
            }
            Enter(library.SceneOf(won ? winScene : loseScene));
            Advance();
        }

        /// <summary>두 국면을 가진 보스에게 졌으면 그 수를 하나 읽는다.</summary>
        private void Fathom()
        {
            if (echo != null) return;
            foreach (FoeTemplate foe in foeTemplates)
            {
                int read = library.Fathom(State, foe);
                if (read > 0) Notify("읽은 수 " + read + "/" + FoeTemplate.MostReads + "   " + foe.Name + " 체력 -" + read * FoeTemplate.ReadHealth + "% · 공격 -" + read * FoeTemplate.ReadAttack);
            }
        }

        /// <summary>낚싯대를 거뒀다. 낚았으면 물건이 손에 들어온다.</summary>
        public void FinishFishing(bool landed)
        {
            Require(StoryBeat.Fishing);
            if (landed)
            {
                State.Gain(Bite.Goods, 1);
                Notify(Bite.Goods.Name + " +1");
            }
            Enter(library.SceneOf(landed ? winScene : loseScene));
            Advance();
        }

        private void Advance()
        {
            stop = false;
            while (line < scene.Lines.Count)
            {
                StoryLine now = scene.Lines[line];
                if (now.Kind == StoryLineKind.Option) { OfferOptions(); return; }

                line++;
                if (!now.Condition.IsMet(State)) continue;
                if (now.Kind == StoryLineKind.Say)
                {
                    Beat = StoryBeat.Say;
                    Speaker = now.Speaker;
                    Text = now.Text.Replace("{이름}", State.HeroName).Replace("{낚은것}", Bite == null ? "" : Bite.Goods.Name);
                    return;
                }

                StoryCommand.Find(now.Args[0]).Run(this, now.Args);
                if (stop) return;
            }
            if (challenge != null)
            {
                Action<StoryRunner> open = challenge;
                challenge = null;
                open(this);
                return;
            }
            foreach ((Companion who, string word) in library.PartWays(State)) Notify(who.Name + " — 결별. " + word);
            Beat = StoryBeat.Done;
        }

        private void OfferOptions()
        {
            options.Clear();
            for (; line < scene.Lines.Count; line++)
            {
                StoryLine option = scene.Lines[line];
                if (option.Condition.IsMet(State)) options.Add(new StoryOption(option.Text.Replace("{이름}", State.HeroName), option.Args[0]));
            }
            Beat = options.Count > 0 ? StoryBeat.Choice : StoryBeat.Done;
        }

        private void Enter(StoryScene next)
        {
            foreach ((Companion who, string word) in library.PartWays(State)) Notify(who.Name + " — 결별. " + word);
            scene = next;
            line = 0;
            Remember(SeenMark(next.Name));
            State.SetMark(SeenMark(next.Name), State.Day);     // 며칠 뒤 다시 열리는 것이 있어 본 날을 적는다
            if (next.Stage.Length > 0) Stage = next.Stage;
            else if (Stage == null || next.PlaceName.Length > 0) Stage = library.Places[State.Place].Stage;
        }

        private void Require(StoryBeat wanted)
        {
            if (Beat != wanted) throw new InvalidOperationException("지금은 " + wanted + " 이(가) 아니라 " + Beat + " 이다.");
        }

        // ─────────────── 명령이 부르는 것 ───────────────

        internal void Notify(string text) => notices.Add(text);

        internal void GoTo(string sceneName) => Enter(library.SceneOf(sceneName));

        /// <summary>지금 장면의 이름.</summary>
        public string SceneName => scene.Name;

        /// <summary>주인공의 오프닝을 여기서 튼다.</summary>
        internal void ShowFilm()
        {
            Beat = StoryBeat.Film;
            stop = true;
        }

        internal void DropCurtain(string title, string line)
        {
            Beat = StoryBeat.Curtain;
            Text = title;
            Speaker = line;
            stop = true;
        }

        /// <summary>방금 입은 차림.</summary>
        public Outfit Dress { get; private set; }

        internal void PutOn(Outfit outfit)
        {
            library.HeroOf(State).Bestow(State, outfit);
            Dress = outfit;
            Beat = StoryBeat.Outfit;
            stop = true;
        }

        /// <summary>방금 동료가 된 사람.</summary>
        public Companion Newcomer { get; private set; }

        internal void Welcome(Companion mate)
        {
            Newcomer = mate;
            Beat = StoryBeat.Joined;
            stop = true;
        }

        /// <summary>이야기가 다른 곳으로 옮겨 간다. 앞자리에서 하려던 몸짓은 버린다.</summary>
        internal void MoveTo(string stage)
        {
            Stage = stage;
            Cuts++;
            cues.Clear();
        }

        /// <summary>
        /// 막이 오를 때 이미 그 자리에 있을 사람. 곧 말할 사람이고, 걸어 들어오기로 적힌 사람은 뺀다.
        /// <paramref name="before"/> 에 있던 사람은 이 장면 안에서 말하기만 하면 남아 있다.
        /// </summary>
        public List<string> Soon(ICollection<string> before)
        {
            const int near = 4;                 // 이보다 늦게 입을 여는 사람은 나중에 온 사람이다
            var there = new List<string>();
            var late = new HashSet<string>();
            int words = 0;
            void Hear(string who)
            {
                words++;
                if (string.IsNullOrEmpty(who) || late.Contains(who) || there.Contains(who) || !library.People.ContainsKey(who)) return;
                if (who != "나" && (words <= near || (before != null && before.Contains(who)))) there.Add(who);
            }
            if (Beat == StoryBeat.Say) Hear(Speaker);
            for (int i = line; i < scene.Lines.Count && scene.Lines[i].Kind != StoryLineKind.Option; i++)
            {
                StoryLine next = scene.Lines[i];
                if (!next.Condition.IsMet(State)) continue;
                if (next.Kind == StoryLineKind.Say) { Hear(next.Speaker); continue; }
                if (next.Args[0] == "등장" || next.Args[0] == "합류") late.Add(next.Args[1]);
                if (next.Args[0] == "배경" || next.Args[0] == "장막" || next.Args[0] == "장면") break;
            }
            return there;
        }

        internal void Pose(string who, StoryPose pose) => cues.Add(new StoryCue(who, pose));

        internal void Perform(string who, StoryAct act, string detail) => cues.Add(new StoryCue(who, act, detail));

        /// <summary>경험을 얻고, 레벨이 오르면 무엇이 자랐는지 알린다.</summary>
        internal void EarnExp(int amount)
        {
            int[] before = { State.DantianOf(Dantian.Upper), State.DantianOf(Dantian.Middle), State.DantianOf(Dantian.Lower) };
            if (State.EarnExp(amount) == 0) return;
            string grown = "";
            for (int i = 0; i < 3; i++)
            {
                int gain = State.DantianOf((Dantian)i) - before[i];
                if (gain > 0) grown += "  " + Growth.Names[i] + " +" + gain;
            }
            Notify("레벨 " + State.Level + " 도달" + grown);
            foreach (string bloom in State.TakeBlooms()) Notify(bloom);
        }

        /// <summary>함께 싸운 사람은 나만큼, 쉬던 사람은 절반을 배운다. 심득은 저마다의 것이다.</summary>
        private void ShareSpoils(int exp, int lore, List<Companion> fought)
        {
            var risen = new List<string>();
            foreach (Companion who in library.Following(State))
            {
                JourneyState body = who.BodyIn(State);
                bool there = fought.Contains(who);
                if (body.EarnExp(there ? exp : exp / 2) > 0) risen.Add(who.Name + " " + body.Level);
                body.EarnLore(there ? lore : (lore + 1) / 2);
                if (there) body.LearnFromBattle(SessionsPerVictory);
                if (there) Kinship.Share(State, who.Name, Kinship.Fought);          // 함께 이긴 싸움은 하루 한 번 인연을 키운다
                body.TakeInsights();
                foreach (string bloom in body.TakeBlooms()) Notify(who.Name + "  " + bloom);
            }
            if (risen.Count > 0) Notify("동료 레벨 상승 — " + string.Join(", ", risen));
        }

        internal void Give(string weapon)
        {
            Gear gear = library.Gears[weapon];
            if (State.Take(gear)) Notify((gear.Slot == GearSlot.Weapon ? "병기" : "장비") + "를 얻었다 — " + weapon);
        }

        internal void Finish(string ending)
        {
            State.SetMark(EndingMark(ending), 1);
            EndingName = ending;
            Beat = StoryBeat.Ending;
            stop = true;
        }

        internal void StartFishing(string water, string caught, string missed)
        {
            winScene = caught;
            loseScene = missed;
            Bite = library.Waters[water].Cast(State);
            Beat = StoryBeat.Fishing;
            stop = true;
        }

        /// <summary>만상령 하나를 끼우고 만상비의 그림자와 겨룬다. 져도 비무처럼 멍만 든다.</summary>
        internal void StartEcho(FoeTemplate boss, int level, string win, string lose)
        {
            Remember(Goods.MarkOf(library.EchoKey.Name));
            State.Spend(library.EchoKey, 1);
            echo = boss;
            depth = level;
            StartBattle(new[] { boss.Name }, win, lose, true);
        }

        /// <param name="spar">벗과의 비무. 져도 멍만 든다.</param>
        /// <param name="party">동료가 함께 나선다.</param>
        internal void StartBattle(string[] foeNames, string win, string lose, bool spar = false, bool party = false)
        {
            loot = null;
            Surprise = Surprise.None;
            together = party || !spar || echo != null;          // 일대일 비무만 혼자 나선다
            swelling = !party;
            friendly = spar;
            winScene = win;
            loseScene = lose;
            foeLooks.Clear();
            foeTemplates.Clear();

            var total = new Dictionary<string, int>();
            foreach (string name in foeNames) total[name] = total.TryGetValue(name, out int n) ? n + 1 : 1;
            var used = new Dictionary<string, int>();
            foes.Clear();
            battle = null;
            foreach (string name in foeNames)
            {
                FoeTemplate template = library.Foes[name];
                used[name] = used.TryGetValue(name, out int n) ? n + 1 : 1;
                foes.Add(template.Create(total[name] > 1 ? name + " " + "갑을병정무기"[used[name] - 1] : name, State.Level, depth, 0, echo != null ? 0 : library.ReadsOf(State, template)));
                foeLooks.Add(template.Look);
                foeTemplates.Add(template);
            }

            Beat = StoryBeat.Battle;
            stop = true;
        }
    }
}
