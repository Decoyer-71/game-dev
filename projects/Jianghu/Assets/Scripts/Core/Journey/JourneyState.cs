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
    public sealed partial class JourneyState
    {
        /// <summary>
        /// 레벨의 끝. 보통 사람(<see cref="Growth.Plain"/>)은 여기서 단전이 저마다 100 이 되어 최대 능력치에 닿는다.
        /// 깨달음 하나가 두 레벨이다 — 레벨이 없던 때의 깨달음 20 단계와 같은 몸이 나온다.
        /// </summary>
        public const int MaxLevel = 41;
        private const int LevelsPerRealm = 2;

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
            Background = Protagonist.BackgroundOf(alignment);
        }

        public string HeroName { get; }
        public Alignment Alignment { get; set; }

        /// <summary>누구의 여정인가(정파 · 사파 · 마교 · 제천성). 성향은 무공이 자라는 결일 뿐이다.</summary>
        public string Background { get; internal set; }
        public string Place { get; set; }
        public uint Seed { get; }

        /// <summary>강호에 나온 지 며칠째인가. 첫날이 1이다.</summary>
        public int Day { get; private set; } = 1;

        /// <summary>1~<see cref="MaxLevel"/>. 오를 때마다 세 단전이 사람의 결(<see cref="Growth"/>)대로 자란다.</summary>
        public int Level { get; private set; } = 1;

        /// <summary>다음 레벨까지 모은 경험.</summary>
        public int Exp { get; private set; }

        /// <summary>깨달음의 깊이. 창안할 수 있는 글자 수와 이야기의 조건이 이것을 본다.</summary>
        public int Realm => (Level - 1) / LevelsPerRealm;

        /// <summary>자라는 결. 주인공마다 다르다.</summary>
        public Growth Growth { get; internal set; } = Growth.Plain;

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

        public void Buy(Goods goods, int? price = null)
        {
            if (Silver < (price ?? goods.Price)) throw new InvalidOperationException("은전이 모자란다.");
            Silver -= price ?? goods.Price;
            Gain(goods, 1);
        }

        public void Sell(Goods goods)
        {
            if (IsLocked(goods)) throw new InvalidOperationException("잠근 물건이다: " + goods.Name);
            Spend(goods, 1);
            Silver += goods.SellPrice;
        }

        public bool CanUse(Goods goods) => goods.Heals > 0 && (Injury > 0 || Vigor < 100) && CountOf(goods) > 0;

        public void Use(Goods goods)
        {
            if (!CanUse(goods)) throw new InvalidOperationException("지금은 쓸 수 없다: " + goods.Name);
            Spend(goods, 1);
            Heal(goods.Heals);
            Refresh(goods.Heals * VigorPerHeal);
        }

        // ─────────────── 시간과 몸 ───────────────

        public void PassDays(int days)
        {
            if (days < 0) throw new ArgumentOutOfRangeException(nameof(days));
            Day += days;
            Refresh(days * VigorPerDay);
        }

        /// <summary>한뎃잠. 돈이 들지 않지만 더디게 낫는다.</summary>
        public void Rest(int days)
        {
            PassDays(days);
            Heal(days * InjuryHealedPerDay);
            Refresh(days * (VigorAtCamp - VigorPerDay));
            Wake();
        }

        /// <summary>객잔에서 하루 묵는다. 빨리 낫고, 다음 싸움을 기세를 품고 시작한다.</summary>
        public void Lodge(int price)
        {
            if (Silver < price) throw new InvalidOperationException("은전이 모자란다.");
            Silver -= price;
            PassDays(1);
            Heal(InjuryHealedAtInn);
            Refresh(100);
            Wake();
            Fresh = true;
        }

        public void EarnSilver(int amount) => Silver = Math.Max(0, Silver + amount);
        public void EarnLore(int amount) => Lore = Math.Max(0, Lore + amount);

        public void Heal(int amount) => Injury = Clamp(Injury - amount, 0, MaxInjury);
        public void Hurt(int amount) => Injury = Clamp(Injury + amount, 0, MaxInjury);

        /// <summary>깨달음은 싸움 여럿 몫의 레벨을 한꺼번에 준다.</summary>
        public void Awaken(int steps) => Level = Clamp(Level + steps * LevelsPerRealm, 1, MaxLevel);

        // ─────────────── 레벨과 단전 ───────────────

        /// <summary>다음 레벨까지 드는 경험. 높이 오를수록 많이 든다.</summary>
        public int ExpNeeded => 20 + 10 * Level;

        /// <summary>경험을 쌓는다. 몇 레벨이 올랐는지 돌려준다.</summary>
        public int EarnExp(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            int before = Level;
            Exp += amount;
            while (Level < MaxLevel && Exp >= ExpNeeded) { Exp -= ExpNeeded; Level++; }
            if (Level >= MaxLevel) Exp = 0;
            return Level - before;
        }

        /// <summary>쌓은 단전. 레벨로 자란 것에 영약과 기연으로 얻은 것을 더한다. 보통 사람의 끝이 100 이다.</summary>
        public int DantianOf(Dantian which) => Growth.RateOf(which) * (Level - 1) / 40 + MarkOf(Growth.BonusMark(which));

        /// <summary>몸이 실제로 꺼내 쓰는 단전. 봉인된 사람은 쌓은 것보다 적다.</summary>
        public int ReleasedOf(Dantian which) => DantianOf(which) * Growth.ReleaseIn(this) / 100;

        public void Deepen(Dantian which, int amount) => AddMark(Growth.BonusMark(which), amount);

        /// <summary>벗과 겨룬 비무에서 졌다. 날은 가지 않고 멍만 든다.</summary>
        public void SufferSpar()
        {
            Hurt(SparInjury);
            SetVigor(Math.Min(Vigor, VigorAfterSpar));
        }

        public void SufferDefeat()
        {
            PassDays(DefeatDays);
            Hurt(DefeatInjury);
            SetVigor(VigorAfterDefeat);
        }

        /// <summary>지금의 몸. 내상만큼 체력이 깎여 있다.</summary>
        public CharacterStats Stats => BodyWith(Injury);

        /// <summary>다치지 않은 몸. 병기까지 쥔 채다.</summary>
        public CharacterStats WholeStats => Armed(BodyWith(0), HeldWeapon);

        private CharacterStats BodyWith(int injury)
        {
            CharacterStats from = CharacterStats.Starting(), to = CharacterStats.MaxLevel();
            BloomSum bloom = Blooms;
            int Between(int low, int high, Dantian which) => low + (high - low) * RipeOf(which) / 100;
            return new CharacterStats(
                maxHealth: Math.Max(1, (Between(from.MaxHealth, to.MaxHealth, Dantian.Lower) + ArmorOf(GearStat.Health) + bloom[BloomStat.Health]) * (100 - injury) / 100),
                maxQi: from.MaxQi + RipeOf(Dantian.Lower) / DantianQi + bloom[BloomStat.Qi],
                attack: Between(from.Attack, to.Attack, Dantian.Middle) + ArmorOf(GearStat.Attack) + bloom[BloomStat.Attack],
                defense: Between(from.Defense, to.Defense, Dantian.Lower) + ArmorOf(GearStat.Defense) + bloom[BloomStat.Defense],
                agility: Between(from.Agility, to.Agility, Dantian.Upper) + ArmorOf(GearStat.Agility) + bloom[BloomStat.Agility],
                ardor: Math.Min(70, RipeOf(Dantian.Middle) / 2 + bloom[BloomStat.Ardor]));
        }

        /// <summary>
        /// 하단전이 이만큼 깊어질 때마다 최대 기력이 1 는다 — 내공을 담는 그릇이다. 보통 사람의 끝에서 50 → 70.
        /// 싸움은 최대 기력의 넷에 하나로 시작하므로 처음 몇 합이 넉넉해질 뿐이고, 기력을 채우는 빠르기는 여전히 내공 무공의 몫이다.
        /// </summary>
        private const int DantianQi = 5;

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
            if (at >= 0) tactics[at] = new Tactic(tactics[at].Whens, equipped[art.Art.Kind]);
            equipped[art.Art.Kind] = art;
        }

        /// <summary>빈 자리가 있으면 넣는다. 공격 무공은 기본 초식이 먼저고, 다음부터는 제 형이 잘 듣는 자세를 노리는 순서로 들어간다.</summary>
        private void Settle(LearnedArt art)
        {
            if (!CanWield(art.Art) || IsWorn(art)) return;
            if (!equipped.ContainsKey(art.Art.Kind)) { equipped[art.Art.Kind] = art; return; }
            if (art.Art.Kind != ArtKind.Attack || tactics.Count >= MaxTactics) return;
            TacticWhen? when = TacticRule.Against(StanceRule.StrongAgainst(art.Art));
            if (when.HasValue && !tactics.Exists(t => t.Aims(when.Value))) tactics.Add(new Tactic(when.Value, art));
        }

        // ─────────────── 초식 순서 ───────────────

        /// <summary>기본 초식 위에 얹는 줄의 수.</summary>
        public const int MaxTactics = 2;

        /// <summary>위에서부터 본다. 어느 것도 때가 아니면 기본 초식(<see cref="EquippedIn"/>)이 나간다.</summary>
        public IReadOnlyList<Tactic> Tactics => tactics;

        /// <summary>순서의 한 줄을 정한다. 기본 초식이나 다른 줄에 있던 것이면 서로 자리를 바꾼다. 줄 수와 같은 번호면 새로 더한다.</summary>
        public void SetTactic(int index, TacticWhen when, LearnedArt art) => SetTactic(index, new[] { when }, art);

        public void SetTactic(int index, IReadOnlyList<TacticWhen> whens, LearnedArt art)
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
                tactics[at] = new Tactic(tactics[at].Whens, old);
            }
            var line = new Tactic(whens, art);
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

        // ─────────────── 수련 ───────────────

        /// <summary>한 성 올리는 데 드는 심득. 높이 오를수록 비싸고, 몸에 맞지 않는 무공은 더 비싸다(<see cref="Affinity"/>).</summary>
        public int TrainCost(LearnedArt art) => LoreFor(art.Art, art.Stage);

        /// <summary>
        /// 오성(悟性) — 무공을 이해하는 힘(%). 상단전이 깊을수록 높다. 수련과 전수에 드는 심득이 이만큼 덜 들고, 실전에서 무공이 이만큼 더 는다.
        /// 둘에 하나꼴이라 보통 사람의 끝(상단전 100)에서 50% — 심득이 셋에 둘로 준다. 70 을 넘으면 심득이 남아돌아 막아 둔다.
        /// </summary>
        public int Comprehension => Math.Min(70, RipeOf(Dantian.Upper) / 2 + Blooms[BloomStat.Insight]);

        /// <summary>본디 심득 <paramref name="basic"/> 이 드는 배움이 이 몸에는 얼마인가. 맞지 않는 무공은 더 들고, 오성이 높으면 덜 든다. 거저는 없다.</summary>
        public int LoreFor(MartialArt art, int basic)
        {
            int whole = 100 + Comprehension;
            return Math.Max(1, (Affinity.Cost(Affinity.Of(this, art), basic) * 100 + whole / 2) / whole);
        }

        /// <summary>더 오를 데가 없는가. 상극인 무공은 완숙하기 전에 막힌다.</summary>
        public bool IsAtPeak(LearnedArt art) => art.IsMastered || art.Stage >= Affinity.MaxStage(Affinity.Of(this, art.Art));

        public bool CanTrain(LearnedArt art) => arts.Contains(art) && !IsAtPeak(art) && Lore >= TrainCost(art);

        /// <summary>운기조식이 대성공할 확률(%). 상단전이 깊을수록 잘 깨친다.</summary>
        public int GreatChance => Clamp(15 + RipeOf(Dantian.Upper) / 5 + Growth.Fortune + Blooms[BloomStat.Great], 5, 60);

        /// <summary>이번 운기가 대성공인가. 같은 날 같은 주머니면 언제나 같다 — 저장을 되돌려도 바뀌지 않는다.</summary>
        public bool WillBeGreat()
        {
            var dice = new Rng.XorShiftRandom(unchecked(Seed * 69069u + (uint)Day * 2654435761u + (uint)Lore * 40503u + 11u) | 1u);
            dice.NextUInt();
            return dice.NextUInt() % 100 < GreatChance;
        }

        /// <summary>
        /// 심득을 써서 무공을 **한 성 올린다**. 쓴 만큼 반드시 는다.
        /// 대성공이면 한 성을 더 오르고 그 무공이 쓰는 단전이 깊어진다. 더 오를 데가 없으면 심득 절반을 돌려받는다.
        /// </summary>
        public void Train(LearnedArt art, bool great = false)
        {
            if (!CanTrain(art)) throw new InvalidOperationException("지금은 수련할 수 없다.");
            int cost = TrainCost(art);
            Lore -= cost;
            NotePaid(art, cost);
            PassDays(TrainDays);
            Climb(art);
            if (!great) return;
            if (IsAtPeak(art)) { Lore += cost / 2; NotePaid(art, -(cost / 2)); } else Climb(art);
            Deepen(DantianUsedBy(art.Art.Kind), 1);
        }

        /// <summary>수련을 마치면 몇 성인가. 대성공은 두 성이다.</summary>
        public int StageAfterTraining(LearnedArt art, bool great)
        {
            int peak = Math.Min(MartialStage.MaxStage, Affinity.MaxStage(Affinity.Of(this, art.Art)));
            return Math.Max(art.Stage, Math.Min(peak, art.Stage + (great ? 2 : 1)));
        }

        /// <summary>내공은 하단전, 초식은 중단전, 경공은 상단전으로 한다.</summary>
        public static Dantian DantianUsedBy(ArtKind kind) => kind == ArtKind.Internal ? Dantian.Lower : kind == ArtKind.Movement ? Dantian.Upper : Dantian.Middle;

        private void Climb(LearnedArt art)
        {
            int goal = Math.Min(MartialStage.ProficiencyForStage(Math.Min(MartialStage.MaxStage, art.Stage + 1)), AlignmentCurve.MaxProficiency(art.EffectiveAlignment));
            Practice(art, Math.Max(1, AlignmentCurve.SessionsToReach(art.EffectiveAlignment, goal) - art.TrainingSessions));
        }

        /// <summary>실전도 수련이다 — 찬 무공이 모두 조금씩 는다. 오성이 높으면 같은 싸움에서 더 배운다.</summary>
        public void LearnFromBattle(int sessions)
        {
            sessions = (sessions * (100 + Comprehension) + 50) / 100;
            foreach (LearnedArt art in equipped.Values) Practice(art, sessions);
            foreach (Tactic line in tactics) Practice(line.Art, sessions);
        }

        private static readonly int[] LetterSteps = { Invention.InsightStage }, OwnSteps = { Invention.InsightStage, Invention.MasteryStage };

        private void Practice(LearnedArt art, int sessions)
        {
            int before = art.Stage;
            if (!IsAtPeak(art)) art.Train(sessions);
            bool own = Invention.IsOwn(art.Art);
            foreach (int step in own ? OwnSteps : LetterSteps)
            {
                if (before >= step || art.Stage < step || own && MarkOf(SunkPrefix + art.Art.Name) >= step) continue;
                insights.Add(art);
                if (own) Deepen(DantianUsedBy(art.Art.Kind), Invention.OwnInsight);
            }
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
            foreach (Tactic line in tactics) moves.Add(new TacticMove(line.Whens, Holding(line.Art)));
            return moves;
        }

        /// <summary>그 초식을 쥔 나. 내공과 경공은 같고 병기와 공격 무공만 다르다.</summary>
        private Combatant Holding(LearnedArt attack)
        {
            var worn = new List<LearnedArt>();
            foreach (KeyValuePair<ArtKind, LearnedArt> slot in equipped) worn.Add(slot.Key == ArtKind.Attack ? attack : slot.Value);
            CharacterStats body = Armed(Stats, attack == null ? null : WeaponOf(attack.Art.Discipline));
            return new Combatant(HeroName, body, new Loadout(worn.ToArray()), new List<DisciplineMastery>(masteries.Values), gift: Gift);
        }

        /// <summary>이번 싸움을 시작하는 기세. 푹 잔 덕은 한 번 쓰면 사라진다.</summary>
        public int SpendFreshness()
        {
            bool fresh = Fresh;
            Fresh = false;
            return (fresh ? FreshMomentum : 0) + Blooms[BloomStat.Momentum];
        }

        /// <summary>이긴 싸움도 몸에 남는다 — 잃은 체력의 십분의 일이 내상이 되고, 한숨 돌려 되찾은 만큼을 뺀 나머지가 빈 채로 남는다.</summary>
        public void BearWounds(int healthLeft, int maxHealth)
        {
            int start = Vigor, left = Clamp(healthLeft * 100 / maxHealth, 1, 100);
            Hurt(Math.Max(0, start - left) / 10);
            SetVigor(left + Math.Max(0, start - left) * Math.Min(100, BreathBack + Blooms[BloomStat.Recovery]) / 100);
        }

        // ─────────────── 저장에서 되살리기 ───────────────

        internal void Restore(int day, int realm, int injury, int battles)
        {
            Day = day;
            Level = Clamp(realm * LevelsPerRealm + 1, 1, MaxLevel);        // 레벨이 없던 때의 저장은 깨달음으로 셈한다
            Injury = Clamp(injury, 0, MaxInjury);
            Battles = battles;
        }

        internal void RestoreLevel(int level, int exp)
        {
            Level = Clamp(level, 1, MaxLevel);
            Exp = Math.Max(0, exp);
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
