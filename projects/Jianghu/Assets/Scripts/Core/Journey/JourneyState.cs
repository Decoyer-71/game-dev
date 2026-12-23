using System;
using System.Collections.Generic;
using Jianghu.Core.Characters;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 강호를 떠도는 무인의 **지금** — 어디에 있고, 무엇을 익혔고, 무엇을 했는가.
    /// 저장되는 것은 전부 여기에 있다.
    /// </summary>
    public sealed class JourneyState
    {
        /// <summary>깨달음의 끝. 시작 능력치에서 최대 능력치까지 이만큼 나눠 오른다.</summary>
        public const int MaxRealm = 20;

        /// <summary>하루 수련이 주는 수련 횟수.</summary>
        public const int SessionsPerDay = 5;

        /// <summary>내상의 상한(최대 체력의 %). 다쳐도 싸울 수는 있어야 한다.</summary>
        public const int MaxInjury = 50;

        /// <summary>하루 쉬면 낫는 내상.</summary>
        public const int InjuryHealedPerDay = 10;

        /// <summary>패배의 대가.</summary>
        public const int DefeatInjury = 20;
        public const int DefeatDays = 2;

        private readonly Dictionary<string, int> marks = new Dictionary<string, int>();
        private readonly List<LearnedArt> arts = new List<LearnedArt>();
        private readonly List<LearnedArt> insights = new List<LearnedArt>();
        private readonly Dictionary<ArtKind, LearnedArt> equipped = new Dictionary<ArtKind, LearnedArt>();
        private readonly Dictionary<Discipline, DisciplineMastery> masteries = new Dictionary<Discipline, DisciplineMastery>();

        public JourneyState(string heroName, string startPlace, uint seed, Alignment alignment = Alignment.Orthodox)
        {
            if (string.IsNullOrEmpty(heroName)) throw new ArgumentException("이름이 비었다.", nameof(heroName));
            HeroName = heroName;
            Place = startPlace;
            Seed = seed;
            Alignment = alignment;
        }

        public string HeroName { get; }
        public Alignment Alignment { get; set; }
        public string Place { get; set; }
        public uint Seed { get; }

        /// <summary>강호에 나온 지 며칠째인가. 첫날이 1이다.</summary>
        public int Day { get; private set; } = 1;

        /// <summary>깨달음 0~<see cref="MaxRealm"/>. 몸이 얼마나 자랐는가.</summary>
        public int Realm { get; private set; }

        /// <summary>내상(최대 체력에서 깎이는 %).</summary>
        public int Injury { get; private set; }

        /// <summary>치른 싸움 수. 싸움마다 다른 난수를 쓰기 위한 번호이기도 하다.</summary>
        public int Battles { get; private set; }

        public IReadOnlyList<LearnedArt> Arts => arts;

        /// <summary>강호가 기억하는 것 — 한 일(깃발)과 쌓인 평판(수). 없는 이름은 0이다.</summary>
        public IReadOnlyDictionary<string, int> Marks => marks;

        public int MarkOf(string name) => marks.TryGetValue(name, out int value) ? value : 0;

        public void AddMark(string name, int amount) => SetMark(name, MarkOf(name) + amount);

        public void SetMark(string name, int value)
        {
            if (value == 0) marks.Remove(name);
            else marks[name] = value;
        }

        // ─────────────── 시간과 몸 ───────────────

        public void PassDays(int days)
        {
            if (days < 0) throw new ArgumentOutOfRangeException(nameof(days));
            Day += days;
        }

        public void Rest(int days)
        {
            PassDays(days);
            Heal(days * InjuryHealedPerDay);
        }

        public void Heal(int amount) => Injury = Clamp(Injury - amount, 0, MaxInjury);
        public void Hurt(int amount) => Injury = Clamp(Injury + amount, 0, MaxInjury);
        public void Awaken(int steps) => Realm = Clamp(Realm + steps, 0, MaxRealm);

        public void SufferDefeat()
        {
            PassDays(DefeatDays);
            Hurt(DefeatInjury);
        }

        public CharacterStats Stats
        {
            get
            {
                CharacterStats from = CharacterStats.Starting(), to = CharacterStats.MaxLevel();
                int health = Between(from.MaxHealth, to.MaxHealth);
                return new CharacterStats(
                    maxHealth: Math.Max(1, health * (100 - Injury) / 100),
                    maxQi: Between(from.MaxQi, to.MaxQi),
                    attack: Between(from.Attack, to.Attack),
                    defense: Between(from.Defense, to.Defense),
                    agility: Between(from.Agility, to.Agility));
            }
        }

        private int Between(int from, int to) => from + (to - from) * Realm / MaxRealm;

        // ─────────────── 무공 ───────────────

        public LearnedArt Find(string artName)
        {
            for (int i = 0; i < arts.Count; i++) if (arts[i].Art.Name == artName) return arts[i];
            return null;
        }

        /// <summary>무공을 얻는다. 빈 자리가 있으면 바로 찬다. 이미 아는 무공이면 null.</summary>
        public LearnedArt Learn(MartialArt art, int trainingSessions = 0)
        {
            if (art == null) throw new ArgumentNullException(nameof(art));
            if (Find(art.Name) != null) return null;

            var learned = new LearnedArt(art, trainingSessions, Alignment);
            arts.Add(learned);
            if (!equipped.ContainsKey(art.Kind)) equipped[art.Kind] = learned;
            return learned;
        }

        public void Equip(LearnedArt art)
        {
            if (!arts.Contains(art)) throw new ArgumentException("익히지 않은 무공은 찰 수 없다.", nameof(art));
            equipped[art.Art.Kind] = art;
        }

        public LearnedArt EquippedIn(ArtKind kind) => equipped.TryGetValue(kind, out LearnedArt art) ? art : null;

        /// <summary>한 무공을 며칠 동안 갈고닦는다. 무기 무공이면 그 병기의 숙달도 함께 오른다.</summary>
        public void Train(LearnedArt art, int days)
        {
            if (!arts.Contains(art)) throw new ArgumentException("익히지 않은 무공이다.", nameof(art));
            PassDays(days);
            Practice(art, days * SessionsPerDay);
        }

        /// <summary>실전도 수련이다 — 찬 무공이 모두 조금씩 는다.</summary>
        public void LearnFromBattle(int sessions)
        {
            foreach (LearnedArt art in equipped.Values) Practice(art, sessions);
        }

        private void Practice(LearnedArt art, int sessions)
        {
            bool before = art.Stage >= Invention.InsightStage;
            art.Train(sessions);
            if (!before && art.Stage >= Invention.InsightStage) insights.Add(art);
            if (!art.Art.Discipline.IsSupport()) MasteryIn(art.Art.Discipline).Train(sessions);
        }

        /// <summary>방금 글자를 깨친 무공들. 한 번 가져가면 비워진다.</summary>
        public List<LearnedArt> TakeInsights()
        {
            var taken = new List<LearnedArt>(insights);
            insights.Clear();
            return taken;
        }

        private DisciplineMastery MasteryIn(Discipline discipline)
        {
            if (!masteries.TryGetValue(discipline, out DisciplineMastery mastery))
            {
                mastery = new DisciplineMastery(discipline);
                masteries[discipline] = mastery;
            }
            return mastery;
        }

        public IEnumerable<DisciplineMastery> Masteries => masteries.Values;

        // ─────────────── 싸움 ───────────────

        /// <summary>싸움 하나를 시작한다. 같은 시드·같은 순번이면 언제나 같은 난수다.</summary>
        public uint NextBattleSeed()
        {
            Battles++;
            unchecked { return Seed * 2654435761u + (uint)Battles * 40503u + 1u; }
        }

        public Combatant ToCombatant()
        {
            var worn = new LearnedArt[equipped.Count];
            equipped.Values.CopyTo(worn, 0);
            return new Combatant(HeroName, Stats, new Loadout(worn), new List<DisciplineMastery>(masteries.Values));
        }

        // ─────────────── 저장에서 되살리기 ───────────────

        internal void Restore(int day, int realm, int injury, int battles)
        {
            Day = day;
            Realm = Clamp(realm, 0, MaxRealm);
            Injury = Clamp(injury, 0, MaxInjury);
            Battles = battles;
        }

        internal void RestoreMastery(Discipline discipline, int sessions) => MasteryIn(discipline).Train(sessions);

        private static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
    }
}
