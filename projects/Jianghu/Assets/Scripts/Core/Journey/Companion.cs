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
    /// 몸은 주인공의 깨달음을 따라 자란다. 따로 키우지 않아도 뒤처지지 않아야 누구를 데려갈지가 취향으로 남는다.
    /// </summary>
    public sealed class Companion
    {
        /// <summary>한 싸움에 함께 나서는 수.</summary>
        public const int MaxParty = 2;

        /// <summary>함께 걷는 사람의 수. <c>동료수>=2</c> 로 읽는다.</summary>
        public const string CountMark = "동료수";

        /// <summary>합공에 제 절초를 싣기 시작하는 사이 — 지기.</summary>
        private const int SignatureLevel = 3;

        public string Name { get; private set; }
        public string Look { get; private set; }
        public string About { get; private set; }

        /// <summary>싸우는 법 한마디. 채비 화면이 보여 준다.</summary>
        public string Style { get; private set; }

        /// <summary>살초를 맡겼을 때의 버릇.</summary>
        public CrisisAnswer Knack { get; private set; }
        public BattleRow Row { get; private set; }

        /// <summary>제 절초. 지기가 되면 합공에 싣는다.</summary>
        public MartialArt Signature { get; private set; }

        /// <summary>기본 초식.</summary>
        public MartialArt Basic { get; private set; }

        /// <summary>기본 초식 위에 얹은 순서.</summary>
        public IReadOnlyList<(TacticWhen when, MartialArt art)> Moves { get; private set; }

        private IReadOnlyList<MartialArt> supports;
        private int stage, health, weapon;

        /// <summary>하나라도 맞으면 떠난다. 앞은 까닭, 뒤는 떠나며 남기는 말이다.</summary>
        internal IReadOnlyList<(StoryCondition when, string word)> Partings { get; private set; }

        public static string JoinedMark(string who) => "동료:" + who;
        private static string BenchMark(string who) => "대기:" + who;

        public bool IsWith(JourneyState state) => state.MarkOf(JoinedMark(Name)) != 0;

        /// <summary>다음 단체 싸움에 나설 사람으로 골라 두었는가.</summary>
        public bool IsPicked(JourneyState state) => IsWith(state) && state.MarkOf(BenchMark(Name)) == 0;

        internal void Pick(JourneyState state, bool on) => state.SetMark(BenchMark(Name), on ? 0 : 1);

        public void SetWith(JourneyState state, bool on)
        {
            if (IsWith(state) == on) return;
            state.SetMark(JoinedMark(Name), on ? 1 : 0);
            state.AddMark(CountMark, on ? 1 : -1);
            state.SetMark(BenchMark(Name), 0);
        }

        public bool KnowsUnison(JourneyState state) => Bond.Level(state, Name) >= SignatureLevel;

        /// <summary>지금의 주인공 옆에 설 만한 몸으로.</summary>
        public LiveAlly ToAlly(JourneyState state)
        {
            CharacterStats body = state.WholeStats;
            body = new CharacterStats(Math.Max(1, body.MaxHealth * health / 100), body.MaxQi, body.Attack + weapon, body.Defense, body.Agility);
            int reached = StageFor(state);
            var moves = new List<TacticMove>();
            foreach ((TacticWhen when, MartialArt art) in Moves) moves.Add(new TacticMove(when, Holding(art, body, reached)));
            return new LiveAlly(Holding(Basic, body, reached), moves, Row, Knack, KnowsUnison(state) ? FoeTemplate.Learned((Signature, reached)) : null);
        }

        /// <summary>주인공의 가장 깊은 공격 무공보다 한 성 아래. 처음 경지보다 낮아지지는 않는다.</summary>
        public int StageFor(JourneyState state)
        {
            int reached = stage;
            foreach (LearnedArt art in state.Arts) if (art.Art.Kind == ArtKind.Attack) reached = Math.Max(reached, art.Stage - 1);
            return reached;
        }

        private Combatant Holding(MartialArt attack, CharacterStats body, int reached)
        {
            var worn = new LearnedArt[supports.Count + 1];
            worn[0] = FoeTemplate.Learned((attack, reached));
            for (int i = 0; i < supports.Count; i++) worn[i + 1] = FoeTemplate.Learned((supports[i], reached));
            return new Combatant(Name, body, new Loadout(worn), new[] { new DisciplineMastery(attack.Discipline, worn[0].TrainingSessions) });
        }

        internal static Companion Read(TextBlock b)
        {
            MartialArt Art(string name) => StoryLibrary.FindArt(name) ?? throw new FormatException(b.Name + ": 없는 무공이다 — " + name);
            var supports = new List<MartialArt>();
            foreach (string name in b.GetList("몸가짐")) supports.Add(Art(name));
            var moves = new List<(TacticWhen, MartialArt)>();
            foreach (string line in b.GetAll("순서"))
            {
                string[] parts = line.Split('/');
                TacticWhen? when = TacticRule.Parse(parts[0].Trim());
                if (when == null || parts.Length != 2) throw new FormatException(b.Name + ": 순서는 '때 / 초식' 이다 — " + line);
                moves.Add((when.Value, Art(parts[1].Trim())));
            }
            var partings = new List<(StoryCondition, string)>();
            foreach (string line in b.GetAll("떠남"))
            {
                (StoryCondition when, string word) = StoryCondition.Split(line);
                partings.Add((when, word));
            }
            string knack = b.Get("살초");
            return new Companion
            {
                Name = b.Name, Look = b.Get("모습", b.Name), About = string.Join("\n", b.Body), Style = b.Get("싸움법"),
                Knack = knack == "방어" ? CrisisAnswer.Block : knack == "회피" ? CrisisAnswer.Dodge : knack == "반격" ? CrisisAnswer.Clash
                    : throw new FormatException(b.Name + ": 살초는 방어 · 회피 · 반격 가운데 하나다 — " + knack),
                Row = b.Get("열", "앞") == "뒤" ? BattleRow.Rear : BattleRow.Front,
                Basic = Art(b.Get("초식")), Signature = Art(b.Get("절초")), Moves = moves, Partings = partings, supports = supports,
                stage = b.GetInt("경지", 3), health = b.GetInt("체력", 80), weapon = b.GetInt("병기", 0),
            };
        }
    }
}
