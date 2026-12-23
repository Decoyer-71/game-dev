using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;

namespace Jianghu.Core.Combat
{
    /// <summary>개입 전투의 적 한 명.</summary>
    public sealed class LiveFoe
    {
        public Combatant Fighter { get; }
        public BattleRow Row { get; }

        /// <summary>몇 번째 차례마다 살초를 쓰는가. 0 이면 쓰지 않는다.</summary>
        public int CrisisEvery { get; }

        /// <summary>살초로 쓰는 무공들. 비어 있으면 평소 쓰는 공격 무공이 곧 살초다.</summary>
        public IReadOnlyList<LearnedArt> CrisisArts { get; }

        public LiveFoe(Combatant fighter, BattleRow row = BattleRow.Front, int crisisEvery = 0,
            IReadOnlyList<LearnedArt> crisisArts = null)
        {
            Fighter = fighter ?? throw new ArgumentNullException(nameof(fighter));
            if (crisisEvery < 0) throw new ArgumentOutOfRangeException(nameof(crisisEvery));
            Row = row;
            CrisisEvery = crisisEvery;
            CrisisArts = crisisArts ?? new LearnedArt[0];
        }
    }

    /// <summary>개입 전투가 지금 무엇을 기다리는가.</summary>
    public enum LiveBattlePhase
    {
        /// <summary>자동으로 흐른다. <c>Step</c> 을 부르면 다음 사람이 움직인다.</summary>
        Fighting = 0,

        /// <summary>적의 살초 앞에서 멈췄다. <c>Answer</c> 를 기다린다.</summary>
        Crisis = 1,

        Won = 2,
        Lost = 3,
    }

    public static partial class CombatResolver
    {
        /// <summary>
        /// **개입 전투** — 자동으로 흐르다가 플레이어가 두 자리에서 끼어든다.
        ///   ⓐ 기세가 차면 아무 때나 **절초**를 쓴다(<see cref="UseFinisher"/>)
        ///   ⓑ 적의 **살초** 앞에서 시간이 멈추고 답을 고른다(<see cref="Answer"/>)
        ///
        /// 한 사람의 차례는 <see cref="TakeTurn"/> 을 그대로 쓴다. 그래서 측정으로 맞춘 무공 균형이
        /// 여기서도 유지되고, 이 클래스에는 **끼어드는 규칙만** 있다.
        /// </summary>
        public sealed class LiveBattle
        {
            public const int MaxMomentum = 100;

            private const int MomentumPerHitLanded = 14;
            private const int MomentumPerHitTaken = 10;
            private const int MomentumOnGood = 20;
            private const int MomentumOnGoodDodge = 45;
            private const int MomentumOnFair = 8;

            /// <summary>살초의 위력(%) — 평소 한 방의 몇 배인가. 제대로 맞으면 판이 기운다.</summary>
            private const int CrisisPowerPercent = 260;

            /// <summary>절초(공격)의 위력(%).</summary>
            private const int FinisherPowerPercent = 320;

            /// <summary>절초(경공)의 위력(%) — 살아 있는 적 모두에게 한 번씩.</summary>
            private const int SweepPowerPercent = 130;

            /// <summary>절초(내공)가 되돌리는 체력(최대 체력의 %).</summary>
            private const int FinisherHealPercent = 30;

            /// <summary>적의 공격이 아무도 못 끝내는 판을 막는다.</summary>
            private const int MaxRounds = 80;

            private readonly Fighter hero;
            private readonly Fighter[] heroSide;
            private readonly Fighter[] foes;
            private readonly LiveFoe[] foeInfo;
            private readonly int[] turnsSinceCrisis;
            private readonly IRandomSource rng;

            private readonly List<QueueSlot> queue = new List<QueueSlot>();
            private readonly List<Fighter> targets = new List<Fighter>();
            private int next;

            private Fighter crisisFoe;
            private LearnedArt crisisArt;

            /// <param name="momentum">싸움을 시작하는 기세.</param>
            public LiveBattle(Combatant hero, IReadOnlyList<LiveFoe> foes, IRandomSource rng, int momentum = 0)
            {
                Momentum = Clamp(momentum, 0, MaxMomentum);
                if (hero == null) throw new ArgumentNullException(nameof(hero));
                if (foes == null || foes.Count == 0) throw new ArgumentException("적이 한 명은 있어야 한다.", nameof(foes));

                this.rng = rng ?? throw new ArgumentNullException(nameof(rng));
                this.hero = NewFighter(hero);
                this.hero.Team = TeamSideA;
                heroSide = new[] { this.hero };

                foeInfo = new LiveFoe[foes.Count];
                this.foes = new Fighter[foes.Count];
                turnsSinceCrisis = new int[foes.Count];
                for (int i = 0; i < foes.Count; i++)
                {
                    foeInfo[i] = foes[i];
                    this.foes[i] = NewFighter(foes[i].Fighter);
                    this.foes[i].Team = TeamSideB;
                    this.foes[i].Row = foes[i].Row;
                }
            }

            public LiveBattlePhase Phase { get; private set; } = LiveBattlePhase.Fighting;
            public int Round { get; private set; }

            /// <summary>기세. 다 차면 절초를 쓸 수 있다.</summary>
            public int Momentum { get; private set; }

            /// <summary>잔영 — 다음 살초 하나를 저절로 흘린다. 경공 절초가 남긴다.</summary>
            public bool HasAfterimage { get; private set; }

            public int HeroHealth => hero.Health;
            public int HeroQi => hero.Qi;
            public Combatant Hero => hero.Def;
            public int FoeCount => foes.Length;
            public Combatant FoeAt(int index) => foes[index].Def;
            public int FoeHealth(int index) => foes[index].Health;

            /// <summary>살초를 준비한 적의 번호. 멈춰 있지 않으면 -1.</summary>
            public int CrisisFoeIndex => crisisFoe == null ? -1 : Array.IndexOf(foes, crisisFoe);

            /// <summary>지금 날아오는 살초. 멈춰 있지 않으면 null.</summary>
            public MartialArt CrisisArt => crisisArt?.Art;

            public bool IsOver => Phase == LiveBattlePhase.Won || Phase == LiveBattlePhase.Lost;

            // ─────────────── 흐름 ───────────────

            /// <summary>
            /// 다음 한 사람이 움직인다. 그 사이에 생긴 기록을 돌려준다.
            /// 살초 차례면 움직이지 않고 <see cref="LiveBattlePhase.Crisis"/> 로 멈춘다.
            /// </summary>
            public IReadOnlyList<CombatLogEntry> Step()
            {
                if (Phase != LiveBattlePhase.Fighting) throw new InvalidOperationException("지금은 자동으로 흐를 수 없다: " + Phase);

                var log = new List<CombatLogEntry>();
                Fighter actor = NextActor();
                if (actor == null)
                {
                    Phase = LiveBattlePhase.Lost;   // 끝내 결판이 안 났다 — 물러난 것으로 본다
                    return log;
                }

                if (actor == hero)
                {
                    TakeTurn(Round, hero, foes, rng, targets, log);
                }
                else if (IsCrisisDue(actor))
                {
                    // 지속 피해는 살초보다 먼저 돈다. 여기서 쓰러지면 살초도 없다.
                    TickStatuses(Round, actor, log);
                    if (!actor.IsDown && HasAfterimage)
                    {
                        HasAfterimage = false;
                        turnsSinceCrisis[Array.IndexOf(foes, actor)] = 0;
                        log.Add(Missed(actor, PickCrisisArt(actor), "[살초] 잔영"));
                    }
                    else if (!actor.IsDown)
                    {
                        crisisFoe = actor;
                        crisisArt = PickCrisisArt(actor);
                        Phase = LiveBattlePhase.Crisis;
                    }
                }
                else
                {
                    turnsSinceCrisis[Array.IndexOf(foes, actor)]++;
                    TakeTurn(Round, actor, heroSide, rng, targets, log);
                }

                GainMomentum(log);
                Settle();
                return log;
            }

            private Fighter NextActor()
            {
                while (true)
                {
                    while (next < queue.Count)
                    {
                        Fighter actor = queue[next++].Actor;
                        if (!actor.IsDown) return actor;
                    }

                    if (Round >= MaxRounds) return null;
                    Round++;
                    Regenerate(hero);
                    for (int i = 0; i < foes.Length; i++) Regenerate(foes[i]);
                    BuildQueue(queue, heroSide, foes, rng);
                    next = 0;
                }
            }

            // ─────────────── 살초 ───────────────

            /// <summary>⚠ 마비된 적은 살초를 쓰지 못한다 — 마비를 거는 무공의 값어치가 여기서 난다.</summary>
            private bool IsCrisisDue(Fighter foe)
            {
                int i = Array.IndexOf(foes, foe);
                int every = foeInfo[i].CrisisEvery;
                return every > 0 && foe.ParalyzeTurns <= 0 && turnsSinceCrisis[i] >= every - 1;
            }

            private LearnedArt PickCrisisArt(Fighter foe)
            {
                IReadOnlyList<LearnedArt> arts = foeInfo[Array.IndexOf(foes, foe)].CrisisArts;
                if (arts.Count > 0) return arts[rng.Range(0, arts.Count)];
                return foe.Def.Loadout.Attack ?? BasicStrike;
            }

            /// <summary>
            /// 이 답을 골랐을 때의 결과. **받쳐 주는 무공이 없으면 최선이 나오지 않는다** —
            /// 막기는 내공, 피하기는 경공, 맞받아치기는 공격 무공이 있어야 한다.
            /// </summary>
            public CrisisGrade GradeOf(CrisisAnswer answer)
            {
                if (Phase != LiveBattlePhase.Crisis) throw new InvalidOperationException("살초 앞이 아니다.");
                CrisisGrade grade = CrisisRule.Grade(crisisArt.Art, answer);
                return grade == CrisisGrade.Good && !HasArtFor(answer) ? CrisisGrade.Fair : grade;
            }

            public bool HasArtFor(CrisisAnswer answer)
            {
                switch (answer)
                {
                    case CrisisAnswer.Block: return hero.Def.Loadout.Internal != null;
                    case CrisisAnswer.Dodge: return hero.Def.Loadout.Movement != null;
                    default: return hero.Def.Loadout.Attack != null;
                }
            }

            /// <summary>살초에 답한다. 답의 결과를 기록으로 돌려주고 전투가 다시 흐른다.</summary>
            public IReadOnlyList<CombatLogEntry> Answer(CrisisAnswer answer)
            {
                CrisisGrade grade = GradeOf(answer);
                Fighter foe = crisisFoe;
                LearnedArt art = crisisArt;
                var log = new List<CombatLogEntry>();

                crisisFoe = null;
                crisisArt = null;
                turnsSinceCrisis[Array.IndexOf(foes, foe)] = 0;
                Phase = LiveBattlePhase.Fighting;

                LearnedArt mine = hero.Def.Loadout.Attack ?? BasicStrike;
                bool broke = answer == CrisisAnswer.Clash && grade == CrisisGrade.Good;
                if (broke) Strike(hero, foe, mine, 260, "[파훼]", log);        // 제대로 읽은 반격은 먼저 닿는다. 살초는 나오지 못한다
                else if (TakenPercent(answer, grade) == 0) log.Add(Missed(foe, art, "[살초] 회피"));
                else Strike(foe, hero, art, CrisisPowerPercent * TakenPercent(answer, grade) / 100, "[살초]", log);

                if (!hero.IsDown)
                {
                    if (answer == CrisisAnswer.Clash)
                    {
                        if (!broke) Strike(hero, foe, mine, grade == CrisisGrade.Fair ? 110 : 30, "[반격]", log);
                    }
                    else if (answer == CrisisAnswer.Block && grade == CrisisGrade.Good && !foe.IsDown)
                    {
                        // 튕겨 낸 상대는 다음 차례를 잃는다.
                        foe.ParalyzeTurns = Math.Max(foe.ParalyzeTurns, 1);
                        log.Add(CombatLogEntry.Incapacitated(Round, foe.Def.Name, "자세가 무너졌다"));
                    }

                    if (grade == CrisisGrade.Good) AddMomentum(answer == CrisisAnswer.Dodge ? MomentumOnGoodDodge : MomentumOnGood);
                    else if (grade == CrisisGrade.Fair) AddMomentum(MomentumOnFair);
                }

                Settle();
                return log;
            }

            /// <summary>답이 살초 피해를 몇 %로 만드는가.</summary>
            private static int TakenPercent(CrisisAnswer answer, CrisisGrade grade)
            {
                if (grade == CrisisGrade.Bad) return 120;
                if (grade == CrisisGrade.Fair) return answer == CrisisAnswer.Clash ? 75 : 60;
                switch (answer)
                {
                    case CrisisAnswer.Block: return 15;
                    default: return 0;
                }
            }

            // ─────────────── 절초 ───────────────

            /// <summary>절초를 쓸 수 있는가. 절초는 장착한 세 무공에서 하나씩 나온다.</summary>
            public bool CanUseFinisher(ArtKind kind)
            {
                return Phase == LiveBattlePhase.Fighting && Momentum >= MaxMomentum && hero.Def.Loadout.SlotOf(kind) != null;
            }

            /// <summary>
            /// 절초를 쓴다. 차례를 쓰지 않고 그 자리에서 터진다.
            ///   공격 — 반드시 맞는 큰 한 방 · 내공 — 체력·기력 회복과 상태이상 해소 ·
            ///   경공 — 적 모두를 스치며 베고 잔영을 남긴다(<see cref="HasAfterimage"/>).
            ///   셋의 쓸 때가 다르다: 끝낼 때 · 버틸 때 · 여럿이거나 살초를 모를 때
            /// </summary>
            public IReadOnlyList<CombatLogEntry> UseFinisher(ArtKind kind)
            {
                if (!CanUseFinisher(kind)) throw new InvalidOperationException("지금 쓸 수 없는 절초다: " + kind);

                Momentum = 0;
                var log = new List<CombatLogEntry>();
                LearnedArt art = hero.Def.Loadout.SlotOf(kind);

                if (kind == ArtKind.Attack)
                {
                    var struck = new List<Fighter>();
                    PickTargets(foes, art.Art, TargetCount(art.Art.Scope), rng, struck);
                    for (int i = 0; i < struck.Count; i++) Strike(hero, struck[i], art, FinisherPowerPercent, "[절초]", log);
                }
                else if (kind == ArtKind.Internal)
                {
                    int max = hero.Def.Stats.MaxHealth;
                    hero.Health = Math.Min(max, hero.Health + max * FinisherHealPercent / 100);
                    hero.Qi = hero.Def.EffectiveMaxQi;
                    hero.Statuses.Clear();
                    hero.ParalyzeTurns = 0;
                    log.Add(CombatLogEntry.StatusTick(Round, hero.Def.Name, "운기조식", 0, 0, hero.Health));
                }
                else
                {
                    LearnedArt mine = hero.Def.Loadout.Attack ?? BasicStrike;
                    for (int i = 0; i < foes.Length; i++)
                        if (!foes[i].IsDown) Strike(hero, foes[i], mine, SweepPowerPercent, "[절초]", log);
                    HasAfterimage = true;
                }

                Settle();
                return log;
            }

            // ─────────────── 공용 ───────────────

            private CombatLogEntry Missed(Fighter from, LearnedArt art, string note) =>
                CombatLogEntry.Action(Round, from.Def.Name, hero.Def.Name, art.Art.Name, 1, 0, 0, 0, hero.Health, note);

            /// <summary>빗나가지 않는 큰 한 방. 살초·맞받아치기·절초가 함께 쓴다.</summary>
            private void Strike(Fighter from, Fighter to, LearnedArt art, int powerPercent, string note, List<CombatLogEntry> log)
            {
                int mastery = from.Def.MasteryOf(art.Art.Discipline);
                int full = DamagePerHit(from.Def, to.Def, art, 1, mastery);
                int damage = (int)Math.Round(full * powerPercent / 100.0, MidpointRounding.AwayFromZero);

                to.Health = Math.Max(0, to.Health - damage);
                string applied = damage > 0 && !to.IsDown
                    ? ApplyEffects(Round, from, to, art.Art, mastery, art.Proficiency, rng, log)
                    : null;

                log.Add(CombatLogEntry.Action(
                    Round, from.Def.Name, to.Def.Name, art.Art.Name, 1, damage > 0 ? 1 : 0, damage, 0, to.Health,
                    string.IsNullOrEmpty(applied) ? note : note + " " + applied));
            }

            private void GainMomentum(List<CombatLogEntry> log)
            {
                for (int i = 0; i < log.Count; i++)
                {
                    CombatLogEntry e = log[i];
                    if (e.Kind != CombatLogKind.Action || e.LandedHits <= 0) continue;
                    AddMomentum(e.ActorName == hero.Def.Name ? MomentumPerHitLanded : MomentumPerHitTaken);
                }
            }

            private void AddMomentum(int amount)
            {
                Momentum = Clamp(Momentum + amount, 0, MaxMomentum);
            }

            private void Settle()
            {
                if (hero.IsDown) Phase = LiveBattlePhase.Lost;
                else if (!AnyAlive(foes)) Phase = LiveBattlePhase.Won;
                if (!IsOver) return;
                crisisFoe = null;
                crisisArt = null;
            }
        }
    }
}
