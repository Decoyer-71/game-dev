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

        /// <summary>수련 한 번에 드는 날. 심득은 <see cref="TrainCost"/> 만큼 따로 든다.</summary>
        public const int TrainDays = 1;

        /// <summary>내상의 상한(최대 체력의 %). 다쳐도 싸울 수는 있어야 한다.</summary>
        public const int MaxInjury = 50;

        /// <summary>하루 쉬면 낫는 내상 — 한뎃잠과 객잔.</summary>
        public const int InjuryHealedPerDay = 10;
        public const int InjuryHealedAtInn = 25;

        /// <summary>객잔에서 푹 잔 뒤 첫 싸움을 시작하는 기세.</summary>
        public const int FreshMomentum = 40;

        /// <summary>패배의 대가.</summary>
        public const int DefeatInjury = 20;
        public const int DefeatDays = 2;
        public const int SparInjury = 8;

        private readonly Dictionary<string, int> marks = new Dictionary<string, int>();
        private readonly List<LearnedArt> arts = new List<LearnedArt>();
        private readonly List<LearnedArt> insights = new List<LearnedArt>();
        private readonly List<Weapon> weapons = new List<Weapon>();
        private readonly Dictionary<ArtKind, LearnedArt> equipped = new Dictionary<ArtKind, LearnedArt>();
        private readonly List<Tactic> tactics = new List<Tactic>();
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

        /// <summary>은전 — 싸움과 사례로 벌고, 병기와 잠자리에 쓴다.</summary>
        public int Silver { get; private set; }

        /// <summary>심득(心得) — 싸워서 몸으로 깨친 것. 무공을 올리는 데 쓴다.</summary>
        public int Lore { get; private set; }

        /// <summary>푹 잤는가. 다음 싸움 한 번에 쓰인다.</summary>
        public bool Fresh { get; private set; }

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

        // ─────────────── 물건 ───────────────

        public int CountOf(Goods goods) => MarkOf(Goods.MarkOf(goods.Name));

        public void Gain(Goods goods, int count) => AddMark(Goods.MarkOf(goods.Name), count);

        public void Spend(Goods goods, int count)
        {
            if (CountOf(goods) < count) throw new InvalidOperationException("물건이 모자란다: " + goods.Name);
            AddMark(Goods.MarkOf(goods.Name), -count);
        }

        public void Buy(Goods goods)
        {
            if (Silver < goods.Price) throw new InvalidOperationException("은전이 모자란다.");
            Silver -= goods.Price;
            Gain(goods, 1);
        }

        public void Sell(Goods goods)
        {
            Spend(goods, 1);
            Silver += goods.SellPrice;
        }

        public bool CanUse(Goods goods) => goods.Heals > 0 && Injury > 0 && CountOf(goods) > 0;

        public void Use(Goods goods)
        {
            if (!CanUse(goods)) throw new InvalidOperationException("지금은 쓸 수 없다: " + goods.Name);
            Spend(goods, 1);
            Heal(goods.Heals);
        }

        // ─────────────── 시간과 몸 ───────────────

        public void PassDays(int days)
        {
            if (days < 0) throw new ArgumentOutOfRangeException(nameof(days));
            Day += days;
        }

        /// <summary>한뎃잠. 돈이 들지 않지만 더디게 낫는다.</summary>
        public void Rest(int days)
        {
            PassDays(days);
            Heal(days * InjuryHealedPerDay);
        }

        /// <summary>객잔에서 하루 묵는다. 빨리 낫고, 다음 싸움을 기세를 품고 시작한다.</summary>
        public void Lodge(int price)
        {
            if (Silver < price) throw new InvalidOperationException("은전이 모자란다.");
            Silver -= price;
            PassDays(1);
            Heal(InjuryHealedAtInn);
            Fresh = true;
        }

        public void EarnSilver(int amount) => Silver = Math.Max(0, Silver + amount);
        public void EarnLore(int amount) => Lore = Math.Max(0, Lore + amount);

        public void Heal(int amount) => Injury = Clamp(Injury - amount, 0, MaxInjury);
        public void Hurt(int amount) => Injury = Clamp(Injury + amount, 0, MaxInjury);
        public void Awaken(int steps) => Realm = Clamp(Realm + steps, 0, MaxRealm);

        /// <summary>벗과 겨룬 비무에서 졌다. 날은 가지 않고 멍만 든다.</summary>
        public void SufferSpar() => Hurt(SparInjury);

        public void SufferDefeat()
        {
            PassDays(DefeatDays);
            Hurt(DefeatInjury);
        }

        /// <summary>지금의 몸. 내상만큼 체력이 깎여 있다.</summary>
        public CharacterStats Stats => BodyWith(Injury);

        /// <summary>다치지 않은 몸.</summary>
        public CharacterStats WholeStats => BodyWith(0);

        private CharacterStats BodyWith(int injury)
        {
            CharacterStats from = CharacterStats.Starting(), to = CharacterStats.MaxLevel();
            int health = Between(from.MaxHealth, to.MaxHealth);
            return new CharacterStats(
                maxHealth: Math.Max(1, health * (100 - injury) / 100),
                maxQi: Between(from.MaxQi, to.MaxQi),
                attack: Between(from.Attack, to.Attack),
                defense: Between(from.Defense, to.Defense),
                agility: Between(from.Agility, to.Agility));
        }

        private int Between(int from, int to) => from + (to - from) * Realm / MaxRealm;

        // ─────────────── 무공 ───────────────

        public LearnedArt Find(string artName)
        {
            for (int i = 0; i < arts.Count; i++) if (arts[i].Art.Name == artName) return arts[i];
            return null;
        }

        /// <summary>무공을 얻는다. 빈 자리가 있고 병기가 맞으면 바로 찬다. 이미 아는 무공이면 null.</summary>
        public LearnedArt Learn(MartialArt art, int trainingSessions = 0)
        {
            if (art == null) throw new ArgumentNullException(nameof(art));
            if (Find(art.Name) != null) return null;

            var learned = new LearnedArt(art, trainingSessions, Alignment);
            arts.Add(learned);
            Settle(learned);
            return learned;
        }

        public void Equip(LearnedArt art)
        {
            if (!arts.Contains(art)) throw new ArgumentException("익히지 않은 무공은 찰 수 없다.", nameof(art));
            if (!CanWield(art.Art)) throw new InvalidOperationException("맞는 병기가 없다: " + art.Art.Name);
            if (EquippedIn(art.Art.Kind) == art) return;

            // 순서에 있던 초식을 기본으로 올리면 둘이 자리를 바꾼다.
            int at = tactics.FindIndex(t => t.Art == art);
            if (at >= 0) tactics[at] = new Tactic(tactics[at].When, equipped[art.Art.Kind]);
            equipped[art.Art.Kind] = art;
        }

        /// <summary>빈 자리가 있으면 넣는다. 공격 무공은 기본 초식이 먼저고, 다음부터는 제 형이 잘 듣는 자세를 노리는 순서로 들어간다.</summary>
        private void Settle(LearnedArt art)
        {
            if (!CanWield(art.Art) || IsWorn(art)) return;
            if (!equipped.ContainsKey(art.Art.Kind)) { equipped[art.Art.Kind] = art; return; }
            if (art.Art.Kind != ArtKind.Attack || tactics.Count >= MaxTactics) return;
            TacticWhen? when = TacticRule.Against(StanceRule.StrongAgainst(art.Art));
            if (when.HasValue && !tactics.Exists(t => t.When == when.Value)) tactics.Add(new Tactic(when.Value, art));
        }

        // ─────────────── 초식 순서 ───────────────

        /// <summary>기본 초식 위에 얹는 줄의 수.</summary>
        public const int MaxTactics = 2;

        /// <summary>위에서부터 본다. 어느 것도 때가 아니면 기본 초식(<see cref="EquippedIn"/>)이 나간다.</summary>
        public IReadOnlyList<Tactic> Tactics => tactics;

        /// <summary>순서의 한 줄을 정한다. 기본 초식이나 다른 줄에 있던 것이면 서로 자리를 바꾼다. 줄 수와 같은 번호면 새로 더한다.</summary>
        public void SetTactic(int index, TacticWhen when, LearnedArt art)
        {
            if (index < 0 || index > tactics.Count || index >= MaxTactics) throw new ArgumentOutOfRangeException(nameof(index));
            if (!arts.Contains(art) || art.Art.Kind != ArtKind.Attack) throw new ArgumentException("순서에 넣을 수 없는 무공이다.", nameof(art));
            if (!CanWield(art.Art)) throw new InvalidOperationException("맞는 병기가 없다: " + art.Art.Name);
            LearnedArt old = index < tactics.Count ? tactics[index].Art : null;
            if (EquippedIn(ArtKind.Attack) == art)
            {
                if (old == null) throw new InvalidOperationException("기본 초식을 비울 수 없다.");
                equipped[ArtKind.Attack] = old;
            }
            int at = tactics.FindIndex(t => t.Art == art);
            if (at >= 0 && at != index)
            {
                if (old == null) throw new InvalidOperationException("이미 순서에 있는 무공이다.");
                tactics[at] = new Tactic(tactics[at].When, old);
            }
            var line = new Tactic(when, art);
            if (index < tactics.Count) tactics[index] = line; else tactics.Add(line);
        }

        public void ClearTactic(int index) => tactics.RemoveAt(index);

        /// <summary>위아래를 바꾼다.</summary>
        public void SwapTactics()
        {
            if (tactics.Count == 2) tactics.Reverse();
        }

        /// <summary>기본이든 순서든 싸움에 들고 나가는가.</summary>
        public bool IsWorn(LearnedArt art) => EquippedIn(art.Art.Kind) == art || tactics.Exists(t => t.Art == art);

        internal void RestoreTactics(IEnumerable<Tactic> saved)
        {
            tactics.Clear();
            foreach (Tactic line in saved) if (tactics.Count < MaxTactics && CanWield(line.Art.Art) && !IsWorn(line.Art)) tactics.Add(line);
        }

        public LearnedArt EquippedIn(ArtKind kind) => equipped.TryGetValue(kind, out LearnedArt art) ? art : null;

        // ─────────────── 병기 ───────────────

        public IReadOnlyList<Weapon> Weapons => weapons;

        /// <summary>병기를 얻는다. 이미 있으면 false.</summary>
        public bool Take(Weapon weapon)
        {
            if (weapon == null) throw new ArgumentNullException(nameof(weapon));
            if (weapons.Contains(weapon)) return false;
            weapons.Add(weapon);
            foreach (LearnedArt art in arts)            // 병기가 없어 못 차던 무공이 빈 자리에 들어간다
                Settle(art);
            return true;
        }

        public void Buy(Weapon weapon)
        {
            if (Silver < weapon.Price) throw new InvalidOperationException("은전이 모자란다.");
            if (Take(weapon)) Silver -= weapon.Price;
        }

        /// <summary>그 종류의 병기 가운데 가장 좋은 것. 없으면 null.</summary>
        public Weapon WeaponOf(Discipline kind)
        {
            Weapon best = null;
            foreach (Weapon weapon in weapons) if (weapon.Kind == kind && (best == null || weapon.Attack > best.Attack)) best = weapon;
            return best;
        }

        public bool CanWield(MartialArt art) => !Weapon.Needed(art) || WeaponOf(art.Discipline) != null;

        // ─────────────── 수련 ───────────────

        /// <summary>한 성 올리는 데 드는 심득. 높이 오를수록 비싸고, 몸에 맞지 않는 무공은 더 비싸다(<see cref="Affinity"/>).</summary>
        public int TrainCost(LearnedArt art) => Affinity.Cost(Affinity.Of(Alignment, art.Art), art.Stage);

        /// <summary>더 오를 데가 없는가. 상극인 무공은 완숙하기 전에 막힌다.</summary>
        public bool IsAtPeak(LearnedArt art) => art.IsMastered || art.Stage >= Affinity.MaxStage(Affinity.Of(Alignment, art.Art));

        public bool CanTrain(LearnedArt art) => arts.Contains(art) && !IsAtPeak(art) && Lore >= TrainCost(art);

        /// <summary>심득을 써서 무공을 **한 성 올린다**. 쓴 만큼 반드시 는다.</summary>
        public void Train(LearnedArt art)
        {
            if (!CanTrain(art)) throw new InvalidOperationException("지금은 수련할 수 없다.");
            Lore -= TrainCost(art);
            PassDays(TrainDays);
            int goal = Math.Min(MartialStage.ProficiencyForStage(Math.Min(MartialStage.MaxStage, art.Stage + 1)), AlignmentCurve.MaxProficiency(art.EffectiveAlignment));
            Practice(art, Math.Max(1, AlignmentCurve.SessionsToReach(art.EffectiveAlignment, goal) - art.TrainingSessions));
        }

        /// <summary>실전도 수련이다 — 찬 무공이 모두 조금씩 는다.</summary>
        public void LearnFromBattle(int sessions)
        {
            foreach (LearnedArt art in equipped.Values) Practice(art, sessions);
            foreach (Tactic line in tactics) Practice(line.Art, sessions);
        }

        private void Practice(LearnedArt art, int sessions)
        {
            bool before = art.Stage >= Invention.InsightStage;
            if (!IsAtPeak(art)) art.Train(sessions);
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

        public Combatant ToCombatant() => Holding(EquippedIn(ArtKind.Attack));

        /// <summary>초식 순서를 싸움에 넘기는 꼴로.</summary>
        public IReadOnlyList<TacticMove> ToMoves()
        {
            var moves = new List<TacticMove>();
            foreach (Tactic line in tactics) moves.Add(new TacticMove(line.When, Holding(line.Art)));
            return moves;
        }

        /// <summary>그 초식을 쥔 나. 내공과 경공은 같고 병기와 공격 무공만 다르다.</summary>
        private Combatant Holding(LearnedArt attack)
        {
            var worn = new List<LearnedArt>();
            foreach (KeyValuePair<ArtKind, LearnedArt> slot in equipped) worn.Add(slot.Key == ArtKind.Attack ? attack : slot.Value);
            CharacterStats body = Stats;
            Weapon held = attack == null ? null : WeaponOf(attack.Art.Discipline);
            if (held != null) body = new CharacterStats(body.MaxHealth, body.MaxQi, body.Attack + held.Attack, body.Defense, body.Agility);
            return new Combatant(HeroName, body, new Loadout(worn.ToArray()), new List<DisciplineMastery>(masteries.Values));
        }

        /// <summary>이번 싸움을 시작하는 기세. 푹 잔 덕은 한 번 쓰면 사라진다.</summary>
        public int SpendFreshness()
        {
            bool fresh = Fresh;
            Fresh = false;
            return fresh ? FreshMomentum : 0;
        }

        /// <summary>이긴 싸움도 몸에 남는다 — 잃은 체력의 십분의 일이 내상이 된다.</summary>
        public void BearWounds(int healthLeft, int maxHealth) => Hurt((maxHealth - healthLeft) * 10 / maxHealth);

        // ─────────────── 저장에서 되살리기 ───────────────

        internal void Restore(int day, int realm, int injury, int battles)
        {
            Day = day;
            Realm = Clamp(realm, 0, MaxRealm);
            Injury = Clamp(injury, 0, MaxInjury);
            Battles = battles;
        }

        internal void RestorePurse(int silver, int lore, bool fresh)
        {
            Silver = silver;
            Lore = lore;
            Fresh = fresh;
        }

        internal void RestoreMastery(Discipline discipline, int sessions) => MasteryIn(discipline).Train(sessions);

        private static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
    }
}
