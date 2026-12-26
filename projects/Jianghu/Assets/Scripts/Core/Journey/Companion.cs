using System;
using System.Collections.Generic;
using Jianghu.Core.Characters;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 함께 걷는 사람(<c>Story/companions.txt</c>). 이름은 그 사람의 <b>인연</b> 이름과 같다.
    /// 합류와 이탈은 이야기의 명령(<c>> 합류 하연</c>)이 하고, 상태는 강호의 기억에 적힌다 — <c>동료:하연</c> 으로 조건을 걸 수 있다.
    ///
    /// 몸은 저마다의 <see cref="JourneyState"/> 다 — 나와 같은 규칙으로 레벨이 오르고, 제 심득으로 제 문파의 무공을 닦는다.
    /// 처음 합류할 때는 나와 같은 레벨로 온다. 늦게 만난 사람도 바로 데려갈 수 있어야 누구를 키울지가 취향으로 남는다.
    /// </summary>
    public sealed class Companion
    {
        /// <summary>한 싸움에 함께 나서는 수.</summary>
        public const int MaxParty = 2;

        /// <summary>함께 걷는 사람의 수. <c>동료수>=2</c> 로 읽는다.</summary>
        public const string CountMark = "동료수";

        /// <summary>합공에 제 절초를 싣기 시작하는 사이 — 지기.</summary>
        private const int SignatureLevel = 3;

        private const int Grown = 20;

        public string Name { get => name; private set { name = value; joined = JoinedMark(value); benched = BenchMark(value); } }
        private string name, joined, benched;      // 표의 이름은 걸음마다 묻는다. 물을 때마다 잇지 않는다
        public string Look { get; private set; }
        public string About { get; private set; }

        /// <summary>싸우는 법 한마디. 채비 화면이 보여 준다.</summary>
        public string Style { get; private set; }

        /// <summary>살초를 맡겼을 때의 버릇.</summary>
        public CrisisAnswer Knack { get; private set; }

        /// <summary>함께 설 때 저절로 끼어드는 일.</summary>
        public FormationRole Role { get; private set; }

        public bool Woman { get; private set; }

        /// <summary>처음 서는 줄. 고른 줄은 <see cref="Formations.RowOf"/> 가 안다.</summary>
        public BattleRow Row { get; private set; }

        private StoryLibrary library;

        /// <summary>몸담은 문파. 이 문파의 무공만 새로 배운다.</summary>
        public string School { get; private set; }

        /// <summary>자라는 결과 타고난 특성.</summary>
        public Growth Growth { get; private set; }

        /// <summary>올 때 쥐고 온 병기.</summary>
        internal IReadOnlyList<Gear> Arsenal { get; private set; }

        /// <summary>처음 익히고 있는 무공. 맨 앞이 기본 초식이다.</summary>
        internal IReadOnlyList<MartialArt> Arts { get; private set; }
        private IReadOnlyList<(IReadOnlyList<TacticWhen> whens, MartialArt art)> moves;
        private int stage;

        // ─────────────── 영입 ───────────────

        /// <summary>함께 걷자고 할 수 있는 사이(<see cref="Bond.Names"/> 의 순번)와 그때 내가 이르러야 하는 레벨.</summary>
        public int RecruitLevel { get; private set; }
        public int RecruitHero { get; private set; }

        /// <summary>청해서가 아니라 이야기가 제 대목에서 들이는 사람인가.</summary>
        public bool ByStory { get; private set; }

        /// <summary>영입의 조건이 찼는가. 부탁과 비무는 이야기가 따로 묻는다.</summary>
        public bool IsRipe(JourneyState state) => !ByStory && library.WayOf(this, state)?.IsOpen(state) == true && Bond.Level(state, Name) >= RecruitLevel && state.Level >= RecruitHero;

        /// <summary>화면에 적는 조건 한 줄.</summary>
        public string RecruitText(JourneyState state)
        {
            if (ByStory) return "이야기에서 동행";
            CompanionWay way = library.WayOf(this, state);
            return way == null ? "가는 길이 달라 벗으로 남음" : (way.IsOpen(state) ? "" : "둘의 사연 · ") + Bond.Names[RecruitLevel] + " 사이 · 레벨 " + RecruitHero;
        }

        /// <summary>동료가 되는 순간의 한마디.</summary>
        public string Word { get; private set; }

        /// <summary>한 싸움에 한 번 쓰는 제 절초. 문파의 절대비기를 익힌 뒤에야 쓴다(<see cref="MateUltimate"/>).</summary>
        public MateSecret Secret { get; private set; }

        /// <summary>둘만의 합격기. 사이가 그만큼 깊어져야 합공에 실린다(<see cref="Kinship"/>).</summary>
        public MateSecret Duo { get; private set; }

        /// <summary>정인이 될 수 있는 주인공의 배경들. 나이가 어른으로 적힌 사람에게만 있고, 주인공과 성별이 다르다(2026-12-26 사용자 지시).</summary>
        private IReadOnlyList<string> loves;

        public bool CanLove(JourneyState state) => Loves(state.Background);
        internal bool Loves(string background) => Contains(loves, background);
        internal bool HasLove => loves.Count > 0;

        /// <summary>하나라도 맞으면 떠난다. 앞은 까닭, 뒤는 떠나며 남기는 말이다.</summary>
        internal IReadOnlyList<(StoryCondition when, string word)> Partings { get; private set; }

        public static string JoinedMark(string who) => "동료:" + who;
        internal static string BenchMark(string who) => "대기:" + who;

        public bool IsWith(JourneyState state) => state.MarkOf(joined) != 0;

        /// <summary>다음 단체 싸움에 나설 사람으로 골라 두었는가.</summary>
        public bool IsPicked(JourneyState state) => IsWith(state) && state.MarkOf(benched) == 0;

        internal void Pick(JourneyState state, bool on) => state.SetMark(benched, on ? 0 : 1);

        public void SetWith(JourneyState state, bool on)
        {
            if (IsWith(state) == on) return;
            state.SetMark(joined, on ? 1 : 0);
            if (!on) GiveBack(state);
            state.AddMark(CountMark, on ? 1 : -1);
            state.SetMark(benched, 0);
        }

        /// <summary>맺은 사이의 합공에 더 실리는 위력(%)과, 한마음이 되면 합공에 드는 기세. 작게 잡는다 — 합공 한 번의 절반은 내 몫이라 이만해도 눈에 보인다.</summary>
        private const int KinPower = 30, KinMomentum = 90;

        public bool KnowsUnison(JourneyState state) => Bond.Level(state, Name) >= SignatureLevel;

        /// <summary>이 사람의 몸. 처음 부를 때 지금의 나를 보고 지어진다 — 그 뒤로는 저 혼자 자란다.</summary>
        public JourneyState BodyIn(JourneyState state)
        {
            if (!state.Crew.TryGetValue(Name, out JourneyState body)) state.Admit(Name, body = Born(state));
            body.Growth = library.WayOf(this, state)?.Growth ?? Growth;       // 따라나선 길의 특성이 함께 실린다
            return body;
        }

        private JourneyState Born(JourneyState state)
        {
            uint seed = state.Seed;
            unchecked { foreach (char c in Name) seed = seed * 31u + c; }
            var body = new JourneyState(Name, state.Place, seed, Affinity.SideOf(School) ?? state.Alignment) { Growth = Growth };
            body.Join(School);
            body.RestoreLevel(state.Level, 0);
            foreach (Gear gear in Arsenal) body.Take(gear);

            // 나의 가장 깊은 초식보다 한 성 아래에서 시작한다. 제 처음 경지보다 낮지는 않다.
            int reached = stage;
            foreach (LearnedArt art in state.Arts) if (art.Art.Kind == ArtKind.Attack) reached = Math.Max(reached, art.Stage - 1);
            foreach (MartialArt art in Arts)
            {
                LearnedArt learned = body.LearnAt(art, reached);
                if (learned != null && !art.Discipline.IsSupport()) body.RestoreMastery(art.Discipline, learned.TrainingSessions);
            }
            MateUltimate.Begin(body);
            var order = new List<Tactic>();
            foreach ((IReadOnlyList<TacticWhen> whens, MartialArt art) in moves) order.Add(new Tactic(whens, body.Find(art.Name)));
            body.RestoreTactics(order);
            body.OpenInTurn();          // 새로 온 사람은 제 특성망을 이미 찍어 온다
            body.TakeBlooms();
            return body;
        }

        /// <summary>떠나는 사람은 내가 건넨 장비를 돌려주고 간다.</summary>
        private void GiveBack(JourneyState state)
        {
            JourneyState body = BodyIn(state);
            foreach (GearItem item in new List<GearItem>(body.Items))
                if (!SharedBag.IsOwn(this, body, item)) { body.Surrender(item); state.Gain(item); }
        }

        /// <summary>올 때부터 제 것이던 장비. 내가 가져갈 수 없다.</summary>
        public bool Owns(GearItem item)
        {
            foreach (Gear gear in Arsenal) if (gear == item.Origin) return true;
            return false;
        }

        /// <summary>싸움에 나서는 꼴로. 지기가 되면 합공에 제 가장 센 초식을 싣는다.</summary>
        public LiveAlly ToAlly(JourneyState state)
        {
            JourneyState body = BodyIn(state);
            int step = Kinship.StepOf(state, Name);
            return new LiveAlly(body.ToCombatant(), body.ToMoves(), Formations.RowOf(state, this), Knack, KnowsUnison(state) ? body.BestAttack : null, Role, Formations.Of(library, state), MateUltimate.IsOpen(this, body) ? Secret : MateSecret.None, body.BestAttack,
                step >= Kinship.DuoStep ? Duo : null, step > 0 ? KinPower : 0, step >= Kinship.EarlyStep ? KinMomentum : CombatResolver.LiveBattle.MaxMomentum, Kinship.TieOf(Kinship.KindOf(state, Name)));
        }

        private static bool Contains(IReadOnlyList<string> names, string name)
        {
            foreach (string each in names) if (each == name) return true;
            return false;
        }

        internal static Companion Read(TextBlock b, IReadOnlyDictionary<string, Gear> gears, StoryLibrary library)
        {
            FormationRole role = FormationRule.ParseRole(b.Get("구실"));
            if (role == FormationRole.None) throw new FormatException(b.Name + ": 없는 구실이다 — " + b.Get("구실"));
            MartialArt Art(string name) => StoryLibrary.FindArt(name) ?? throw new FormatException(b.Name + ": 없는 무공이다 — " + name);
            var arts = new List<MartialArt> { Art(b.Get("초식")) };
            foreach (string name in b.GetList("몸가짐")) arts.Add(Art(name));
            var moves = new List<(IReadOnlyList<TacticWhen>, MartialArt)>();
            foreach (string line in b.GetAll("순서"))
            {
                string[] parts = line.Split('/');
                if (parts.Length != 2) throw new FormatException(b.Name + ": 순서는 '때, 때 / 초식' 이다 — " + line);
                var whens = new List<TacticWhen>();
                foreach (string name in parts[0].Split(',')) whens.Add(TacticRule.Parse(name.Trim()) ?? throw new FormatException(b.Name + ": 없는 때다 — " + name));
                moves.Add((whens, Art(parts[1].Trim())));
                arts.Add(moves[moves.Count - 1].Item2);
            }
            var arsenal = new List<Gear>();
            foreach (string name in b.GetList("병기")) arsenal.Add(gears.TryGetValue(name, out Gear gear) ? gear : throw new FormatException(b.Name + ": 없는 병기다 — " + name));
            string school = b.Get("소속");
            if (!Contains(Affinity.Schools, school)) throw new FormatException(b.Name + ": 없는 문파다 — " + school);
            if (SecretArts.OfSchool(school) == null) throw new FormatException(b.Name + ": 절대비기가 없는 문파다 — " + school);          // 곰치처럼 비기의 병기를 쥐지 않는 사람도 익히기는 한다. 절초는 병기를 가리지 않는다
            foreach (MartialArt art in arts)
            {
                if (!art.IsWandererArt && art.School != school) throw new FormatException(b.Name + ": 제 문파의 무공이 아니다 — " + art.Name);
                if (Gear.Needed(art) && !arsenal.Exists(g => g.Kind == art.Discipline)) throw new FormatException(b.Name + ": 맞는 병기가 없다 — " + art.Name);
            }
            var partings = new List<(StoryCondition, string)>();
            foreach (string line in b.GetAll("떠남"))
            {
                (StoryCondition when, string word) = StoryCondition.Split(line);
                partings.Add((when, word));
            }
            string knack = b.Get("살초");
            string[] loves = b.GetList("정인");
            if (loves.Length > 0 && b.GetInt("나이", 0) < Grown) throw new FormatException(b.Name + ": 정인의 길은 나이가 스물 이상으로 적힌 사람에게만 있다");
            string[] recruit = b.Get("영입").Split('/');
            bool byStory = recruit[0].Trim() == "이야기";
            int bond = Array.IndexOf(Bond.Names, recruit[0].Trim()), least = 0;
            if (!byStory && (bond < 1 || recruit.Length != 2 || !int.TryParse(recruit[1], out least))) throw new FormatException(b.Name + ": 영입은 '지기 / 12' 나 '이야기' 다 — " + b.Get("영입"));
            if (b.Get("한마디").Length == 0) throw new FormatException(b.Name + ": 동료가 될 때의 한마디가 없다");
            return new Companion
            {
                Name = b.Name, Look = b.Get("모습", b.Name), Woman = b.Get("성별") == "여", About = string.Join("\n", b.Body), Style = b.Get("싸움법"),
                Knack = knack == "방어" ? CrisisAnswer.Block : knack == "회피" ? CrisisAnswer.Dodge : knack == "반격" ? CrisisAnswer.Clash
                    : throw new FormatException(b.Name + ": 살초는 방어 · 회피 · 반격 가운데 하나다 — " + knack),
                Role = role, library = library, Row = b.Get("열").Length == 0 ? FormationRule.RowOf(role) : b.Get("열") == "뒤" ? BattleRow.Rear : BattleRow.Front,
                School = school, Growth = Growth.Read(b), Arsenal = arsenal, Arts = arts, moves = moves, Partings = partings, stage = b.GetInt("경지", 3),
                ByStory = byStory, RecruitLevel = byStory ? 0 : bond, RecruitHero = least, Word = b.Get("한마디"), Secret = MateSecret.Read(b.Name, b.Get("절초"), b.Get("절초의 때")),
                Duo = MateSecret.Read(b.Name, b.Get("합격기"), ""), loves = loves,
            };
        }
    }
}
