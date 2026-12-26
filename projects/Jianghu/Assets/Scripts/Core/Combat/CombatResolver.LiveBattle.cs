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

        /// <summary>차례마다 돌아가는 자세. 비어 있으면 자세가 없다.</summary>
        public IReadOnlyList<FoeStance> Stances { get; }

        /// <summary>옛 영웅의 일화에서 온 버릇. 보통 적은 없다.</summary>
        public FoeFeat Feat { get; }

        /// <summary>체력이 어느 만큼 줄면 넘어가는 둘째 국면. 장의 끝을 막아선 보스만 가진다. 없으면 null.</summary>
        public FoeTurn Turn { get; }

        /// <summary>이 사람에게 져 보고 읽어 낸 수의 개수. 한 번이라도 졌으면 둘째 국면을 미리 안다.</summary>
        public int Read { get; }

        public LiveFoe(Combatant fighter, BattleRow row = BattleRow.Front, int crisisEvery = 0,
            IReadOnlyList<LearnedArt> crisisArts = null, IReadOnlyList<FoeStance> stances = null, FoeFeat feat = FoeFeat.None,
            FoeTurn turn = null, int read = 0)
        {
            Fighter = fighter ?? throw new ArgumentNullException(nameof(fighter));
            if (crisisEvery < 0) throw new ArgumentOutOfRangeException(nameof(crisisEvery));
            Row = row;
            CrisisEvery = crisisEvery;
            CrisisArts = crisisArts ?? new LearnedArt[0];
            Stances = stances ?? new FoeStance[0];
            Feat = feat;
            Turn = turn;
            Read = read;
        }
    }

    /// <summary>
    /// 보스의 둘째 국면. 체력이 <see cref="At"/>% 로 줄면 걸린 것을 떨치고 다른 사람처럼 싸운다.
    /// 한 방이 아무리 커도 이 문턱을 건너뛰지 못한다 — 누구나 두 국면을 다 겪고 이긴다.
    /// </summary>
    public sealed class FoeTurn
    {
        /// <summary>남은 체력(%).</summary>
        public int At { get; }

        /// <summary>국면의 이름. 넘어가는 순간 큰 글씨로 뜬다.</summary>
        public string Name { get; }

        /// <summary>그때부터의 몸. 이름과 체력은 앞 국면과 같다.</summary>
        public Combatant Fighter { get; }
        public int CrisisEvery { get; }
        public IReadOnlyList<LearnedArt> CrisisArts { get; }
        public IReadOnlyList<FoeStance> Stances { get; }

        public FoeTurn(int at, string name, Combatant fighter, int crisisEvery, IReadOnlyList<LearnedArt> crisisArts, IReadOnlyList<FoeStance> stances)
        {
            if (at < 1 || at > 99) throw new ArgumentOutOfRangeException(nameof(at));
            At = at;
            Name = name;
            Fighter = fighter ?? throw new ArgumentNullException(nameof(fighter));
            CrisisEvery = crisisEvery;
            CrisisArts = crisisArts;
            Stances = stances;
        }
    }

    /// <summary>옛 영웅마다 하나씩 가진 버릇. 일화가 곧 싸움의 규칙이다(docs/story/뼈대.md 「엔딩 뒤의 강호」).</summary>
    public enum FoeFeat
    {
        None = 0,

        /// <summary>첫 일합 — 아무도 움직이기 전에 큰 살초가 온다. 술이 식기 전에 돌아온 사람의 칼이다.</summary>
        FirstClash = 1,
    }

    /// <summary>개입 전투에 함께 나선 동료 한 명. 제 순서대로 저절로 싸운다.</summary>
    public sealed class LiveAlly
    {
        public Combatant Fighter { get; }

        /// <summary>기본 초식 위에 얹은 초식 순서. 나와 같은 규칙으로 읽는다.</summary>
        public IReadOnlyList<TacticMove> Moves { get; }
        public BattleRow Row { get; }

        /// <summary>맡겼을 때 살초를 받아 내는 버릇.</summary>
        public CrisisAnswer Knack { get; }

        /// <summary>한 싸움에 한 번 쓰는 제 비기와, 그것을 싣는 무공(없으면 기본 초식).</summary>
        public MateSecret Secret { get; }
        public LearnedArt Finisher { get; }

        /// <summary>합공에 싣는 제 절초. 아직 마음을 다 터놓지 않았으면 null 이고, 그때는 기본 초식으로 친다.</summary>
        public LearnedArt Signature { get; }

        /// <summary>편성에서 맡은 구실.</summary>
        public FormationRole Role { get; }

        /// <summary>이 사람이 낀 편성. 함께 나선 동료들이 같은 것을 든다. null 이면 자리와 세트의 규칙이 없는 싸움이다.</summary>
        public Formation Formation { get; }

        /// <summary>둘만의 합격기. 아직 열리지 않았으면 null 이고, 합공은 저마다 한 번씩 친다.</summary>
        public MateSecret Duo { get; }

        /// <summary>지기를 넘어선 만큼 합공에 더 실리는 위력(%)과, 합공에 드는 기세.</summary>
        public int UnisonBonus { get; }
        public int UnisonAt { get; }

        /// <summary>나와 맺은 사이가 이 싸움에서 듣는 규칙.</summary>
        public TieRule Tie { get; }

        public LiveAlly(Combatant fighter, IReadOnlyList<TacticMove> moves = null, BattleRow row = BattleRow.Front, CrisisAnswer knack = CrisisAnswer.Block, LearnedArt signature = null,
            FormationRole role = FormationRole.None, Formation formation = null, MateSecret secret = null, LearnedArt finisher = null,
            MateSecret duo = null, int unisonBonus = 0, int unisonAt = CombatResolver.LiveBattle.MaxMomentum, TieRule tie = TieRule.None)
        {
            Tie = tie;
            Duo = duo;
            UnisonBonus = unisonBonus;
            UnisonAt = unisonAt;
            Role = role;
            Formation = formation;
            Fighter = fighter ?? throw new ArgumentNullException(nameof(fighter));
            Moves = moves ?? new TacticMove[0];
            Row = row;
            Knack = knack;
            Signature = signature;
            Secret = secret ?? MateSecret.Plain(role);
            Finisher = finisher ?? signature;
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
        /// 동료(<see cref="LiveAlly"/>)가 있으면 살초가 동료에게도 날아온다. 내가 나서서 대신 답하거나 그 사람에게 답을 일러 준다(<c>Entrust</c>). 동료의 절초는 CombatResolver.Allies.cs 에 있다.
        /// 싸움은 내가 쓰러지면 진다. 쓰러진 동료는 그 싸움에서만 빠진다.
        ///
        /// 한 사람의 차례는 <see cref="TakeTurn"/> 을 그대로 쓴다. 그래서 측정으로 맞춘 무공 균형이
        /// 여기서도 유지되고, 이 클래스에는 **끼어드는 규칙만** 있다.
        /// </summary>
        public sealed partial class LiveBattle
        {
            public const int MaxMomentum = 100;

            private const int MomentumPerHitLanded = 14;
            private const int MomentumPerHitTaken = 10;
            private const int MomentumOnGood = 20;
            private const int MomentumOnGoodDodge = 45;
            private const int MomentumOnFair = 8;

            /// <summary>동료가 맞히거나 맞을 때의 기세. 내 것보다 적어야 절초가 셋이 싸운다고 세 배로 차지 않는다.</summary>
            private const int MomentumPerAllyHit = 5;

            /// <summary>자세의 허점을 찌를 때마다 더 오르는 기세. 순서를 잘 짜면 절초가 빨리 찬다.</summary>
            private const int MomentumOnStrong = 6;

            /// <summary>살초의 위력(%) — 평소 한 방의 몇 배인가. 제대로 맞으면 판이 기운다.</summary>
            private const int CrisisPowerPercent = 260;

            /// <summary>첫 일합(<see cref="FoeFeat.FirstClash"/>)이 여느 살초보다 센 만큼(%). 제대로 답하면 남과 같고, 틀리면 한 번에 판이 기운다.</summary>
            private const int FirstClashPercent = 150;

            /// <summary>절초(공격)의 위력(%).</summary>
            private const int FinisherPowerPercent = 320;

            /// <summary>절초(내공)가 두르는 호신강기의 두께(최대 체력의 %). 나와 동료가 똑같이 두른다.</summary>
            private const int WardPercent = 10;

            /// <summary>호신강기가 받아 낸 한 방에 붙는 말.</summary>
            public const string WardNote = "[호신]";

            /// <summary>합공의 위력(%) — 나와 동료가 한 번씩. 동료가 제 절초를 실으면 더 세다. 둘이 함께 치면 막기 · 흘리기 · 몰아치기로도 받아 내지 못한다.</summary>
            private const int UnisonPowerPercent = 200, SignaturePowerPercent = 300;

            /// <summary>절초(내공)가 되돌리는 체력(최대 체력의 %). 동료에게는 그 절반이 간다.</summary>
            private const int FinisherHealPercent = 20;

            /// <summary>적의 공격이 아무도 못 끝내는 판을 막는다.</summary>
            private const int MaxRounds = 80;

            private readonly Fighter hero;
            private readonly Fighter[] heroSide;          // 맨 앞이 나, 그 뒤가 동료다
            private readonly LiveAlly[] allyInfo;
            private readonly Fighter[] foes;
            private readonly LiveFoe[] foeInfo;
            private readonly int[] turnsSinceCrisis;
            private readonly int[] stanceStep;
            private readonly IReadOnlyList<TacticMove> moves;
            private readonly List<MoveTally> tallies = new List<MoveTally>();
            private readonly IRandomSource rng;

            private readonly List<QueueSlot> queue = new List<QueueSlot>();
            private readonly List<Fighter> targets = new List<Fighter>();
            private int next;

            private Fighter crisisFoe;
            private LearnedArt crisisArt;
            private Fighter crisisMark;

            /// <param name="momentum">싸움을 시작하는 기세.</param>
            /// <param name="vigor">싸움을 시작하는 주인공의 체력(최대의 %).</param>
            /// <param name="longSword">장검을 쥐었는가. 한 차례 걸러 한 번 벤다(CombatResolver.LongSword.cs).</param>
            /// <param name="moves">초식 순서. 위에서부터 보고 때가 맞는 첫 초식을 낸다. 맞는 것이 없으면 <paramref name="hero"/> 가 쥔 기본 초식이다.</param>
            public LiveBattle(Combatant hero, IReadOnlyList<LiveFoe> foes, IRandomSource rng, int momentum = 0, IReadOnlyList<TacticMove> moves = null,
                IReadOnlyList<LiveAlly> allies = null, int vigor = 100, bool longSword = false)
            {
                Momentum = Clamp(momentum, 0, MaxMomentum);
                if (hero == null) throw new ArgumentNullException(nameof(hero));
                if (foes == null || foes.Count == 0) throw new ArgumentException("적이 한 명은 있어야 한다.", nameof(foes));

                this.rng = rng ?? throw new ArgumentNullException(nameof(rng));
                this.hero = NewFighter(hero);
                this.hero.Team = TeamSideA;
                if (vigor < 100) this.hero.Health = Math.Max(1, this.hero.Health * Math.Max(1, vigor) / 100);
                allyInfo = new LiveAlly[allies?.Count ?? 0];
                spirits = new int[allyInfo.Length];
                heroSide = new Fighter[allyInfo.Length + 1];
                heroSide[0] = this.hero;
                for (int i = 0; i < allyInfo.Length; i++)
                {
                    allyInfo[i] = allies[i];
                    Fighter ally = NewFighter(allies[i].Fighter);
                    ally.Team = TeamSideA;
                    ally.Row = allies[i].Row;
                    heroSide[i + 1] = ally;
                }
                Hero = hero;
                ready = this.longSword = longSword;
                if (Worn(ArtKind.Attack)?.OpensFull == true) Momentum = MaxMomentum;
                this.moves = moves ?? new TacticMove[0];

                foeInfo = new LiveFoe[foes.Count];
                this.foes = new Fighter[foes.Count];
                turnsSinceCrisis = new int[foes.Count];
                stanceStep = new int[foes.Count];
                for (int i = 0; i < foes.Count; i++)
                {
                    foeInfo[i] = foes[i];
                    this.foes[i] = NewFighter(foes[i].Fighter);
                    this.foes[i].Team = TeamSideB;
                    this.foes[i].Row = foes[i].Row;
                    if (foes[i].Stances.Count > 0) this.foes[i].Stance = foes[i].Stances[0];
                    if (foes[i].Turn != null) this.foes[i].Floor = Math.Max(1, foes[i].Fighter.Stats.MaxHealth * foes[i].Turn.At / 100);
                    if (foes[i].Feat == FoeFeat.FirstClash) turnsSinceCrisis[i] = foes[i].CrisisEvery;          // 첫 차례가 곧 살초다
                }
                TakeFormation(foes);
            }

            public LiveBattlePhase Phase { get; private set; } = LiveBattlePhase.Fighting;
            public int Round { get; private set; }

            /// <summary>기세. 다 차면 절초를 쓸 수 있다.</summary>
            public int Momentum { get; private set; }

            /// <summary>잔영 — 다음 살초 하나를 저절로 흘린다. 경공 절초가 남긴다.</summary>
            public bool HasAfterimage { get; private set; }

            public int HeroHealth => hero.Health;
            public int HeroQi => hero.Qi;

            /// <summary>기력이 모자라 쥔 초식을 하나도 못 내는가. 차례가 올 때 돌아올 기력까지 셈해도 모자라면 다음은 평타다.</summary>
            public bool HeroOutOfQi
            {
                get
                {
                    int coming = hero.Qi + Hero.QiRegenPerTurn;
                    if (!Beyond(Hero)) return false;
                    foreach (TacticMove move in moves) if (!Beyond(move.Fighter)) return false;
                    return true;

                    bool Beyond(Combatant holder)
                    {
                        LearnedArt art = holder.Loadout.Attack;
                        return art != null && EffectiveQiCost(art.Art, holder.MasteryOf(art.Art.Discipline), holder) > coming;
                    }
                }
            }
            /// <summary>기본 초식을 쥔 나. 싸움 내내 같은 사람이다.</summary>
            public Combatant Hero { get; }
            public int FoeCount => foes.Length;
            public Combatant FoeAt(int index) => foes[index].Def;
            public int FoeHealth(int index) => foes[index].Health;
            public FoeStance FoeStanceAt(int index) => foes[index].Stance;

            public int AllyCount => allyInfo.Length;
            public LiveAlly AllyAt(int index) => allyInfo[index];
            public int AllyHealth(int index) => heroSide[index + 1].Health;

            /// <summary>적에게 지금 걸려 있는 것들. 몸을 묶는 마비가 맨 앞이다.</summary>
            public IReadOnlyList<StatusEffectKind> FoeAilments(int index) => AilmentsOf(foes[index]);

            /// <summary>내 편에게 걸려 있는 것들. 0 이 나, 그 뒤가 동료다.</summary>
            public IReadOnlyList<StatusEffectKind> OurAilments(int index) => AilmentsOf(heroSide[index]);

            private static List<StatusEffectKind> AilmentsOf(Fighter who)
            {
                var found = new List<StatusEffectKind>();
                if (who.Health <= 0) return found;
                if (who.ParalyzeTurns > 0) found.Add(StatusEffectKind.Paralysis);
                foreach (ActiveStatus status in who.Statuses) if (!found.Contains(status.Kind)) found.Add(status.Kind);
                return found;
            }

            /// <summary>초식마다 한 일. 처음 낸 순서다. 동료는 사람마다 한 줄이다.</summary>
            public IReadOnlyList<MoveTally> Tallies => tallies;

            /// <summary>살초를 준비한 적의 번호. 멈춰 있지 않으면 -1.</summary>
            public int CrisisFoeIndex => crisisFoe == null ? -1 : Array.IndexOf(foes, crisisFoe);

            /// <summary>지금 날아오는 살초. 멈춰 있지 않으면 null.</summary>
            public MartialArt CrisisArt => crisisArt?.Art;

            /// <summary>살초가 노리는 사람. 나면 -1, 동료면 그 번호다.</summary>
            public int CrisisAllyIndex => crisisMark == null ? -1 : Array.IndexOf(heroSide, crisisMark) - 1;

            public bool IsOver => Phase == LiveBattlePhase.Won || Phase == LiveBattlePhase.Lost;

            /// <summary>
            /// 앞으로 움직일 사람들. 나는 -1, 동료는 -2 부터 거꾸로, 적은 제 번호다. 난수를 건드리지 않고 보기만 한다.
            /// 이번 바퀴에 남은 사람은 정해진 순서 그대로이고, 다음 바퀴는 빠른 순서로 어림한다(같은 빠르기의 앞뒤는 그때 가서 정해진다).
            /// </summary>
            public IReadOnlyList<int> Upcoming(int count)
            {
                var seen = new List<int>();
                foreach (Fighter rusher in rushing) if (!rusher.IsDown && seen.Count < count) seen.Add(NumberOf(rusher));
                foreach (Fighter opener in openers) if (!opener.IsDown && seen.Count < count) seen.Add(NumberOf(opener));
                for (int i = next; i < queue.Count && seen.Count < count; i++)
                    if (!queue[i].Actor.IsDown && !IsCaught(queue[i].Actor)) seen.Add(NumberOf(queue[i].Actor));
                var standing = new List<Fighter>();
                foreach (Fighter mine in heroSide) if (!mine.IsDown) standing.Add(mine);
                foreach (Fighter foe in foes) if (!foe.IsDown) standing.Add(foe);
                if (standing.Count == 0) return seen;
                // 정렬은 같은 빠르기의 앞뒤를 지켜야 볼 때마다 뒤바뀌지 않는다.
                for (int i = 1; i < standing.Count; i++)
                    for (int k = i; k > 0 && standing[k].Def.Initiative > standing[k - 1].Def.Initiative; k--)
                        (standing[k], standing[k - 1]) = (standing[k - 1], standing[k]);
                if (Round == 0 && Surprise != Surprise.None) foreach (Fighter first in standing) if (!IsCaught(first) && seen.Count < count) seen.Add(NumberOf(first));
                for (int i = 0; seen.Count < count; i++) seen.Add(NumberOf(standing[i % standing.Count]));
                return seen;
            }

            /// <summary>남은 호신강기. 0 이 나, 그 뒤가 동료다.</summary>
            public int WardOf(int index) => heroSide[index].Ward;

            /// <summary>경공 절초를 쓴 뒤 제 차례 앞에 한 번 더 움직일 사람들.</summary>
            private readonly List<Fighter> rushing = new List<Fighter>();

            private int NumberOf(Fighter who) => who.Team == TeamSideB ? Array.IndexOf(foes, who) : -1 - Array.IndexOf(heroSide, who);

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

                if (actor.Team == TeamSideA)
                {
                    if (!Open(actor, log)) TakeOwnTurn(actor, log);
                    Support(actor, log);
                }
                else if (IsCrisisDue(actor))
                {
                    // 지속 피해는 살초보다 먼저 돈다. 여기서 쓰러지면 살초도 없다.
                    TickStatuses(Round, actor, log);
                    if (!actor.IsDown && HasAfterimage)
                    {
                        HasAfterimage = false;
                        turnsSinceCrisis[Array.IndexOf(foes, actor)] = 0;
                        ShiftStance(actor);
                        log.Add(Missed(actor, PickCrisisArt(actor), "[살초] 잔영"));
                    }
                    else if (!actor.IsDown)
                    {
                        crisisFoe = actor;
                        crisisArt = PickCrisisArt(actor);
                        crisisMark = PickMark();
                        Phase = LiveBattlePhase.Crisis;
                    }
                }
                else
                {
                    turnsSinceCrisis[Array.IndexOf(foes, actor)]++;
                    TakeTurn(Round, actor, heroSide, rng, targets, log);
                    ShiftStance(actor);
                    Avenge(actor, log);
                }

                GainMomentum(log);
                Settle(log);
                return log;
            }

            // ─────────────── 초식 순서 ───────────────

            /// <summary>나나 동료의 차례. 고른 초식을 쥐고 움직인 뒤 기본 초식으로 돌아온다. 몸가짐(방어 · 속도)은 언제나 기본 초식의 것이다.</summary>
            private void TakeOwnTurn(Fighter me, List<CombatLogEntry> log)
            {
                if (me == hero && longSword && !Draw(log)) return;
                Fighter[] against = foes;
                Combatant basic = me.Def;
                foreach (TacticMove move in me == hero ? moves : allyInfo[Array.IndexOf(heroSide, me) - 1].Moves)
                {
                    LearnedArt art = move.Fighter.Loadout.Attack;
                    if (EffectiveQiCost(art.Art, move.Fighter.MasteryOf(art.Art.Discipline), move.Fighter) > me.Qi) continue;
                    Fighter[] fitting = Fitting(move.Whens, me);
                    if (fitting.Length == 0) continue;
                    me.Def = move.Fighter;
                    // 여럿을 치는 초식은 때가 맞은 적만으로 모자라면 나머지도 함께 친다.
                    against = fitting.Length >= Math.Min(TargetCount(art.Art.Scope), LivingFoes()) ? fitting : foes;
                    break;
                }

                TakeTurn(Round, me, against, rng, targets, log);
                me.Def = basic;
                me.Stroke = 0;
                Count(me, log, true);
            }

            /// <summary>그 때에 들어맞는 살아 있는 적들. 나를 보는 조건이면 모두이거나 아무도 아니다.</summary>
            private Fighter[] Fitting(IReadOnlyList<TacticWhen> whens, Fighter me) => Array.FindAll(foes, foe =>
            {
                if (foe.IsDown) return false;
                foreach (TacticWhen when in whens) if (!Fits(when, foe, me)) return false;
                return true;
            });

            private bool Fits(TacticWhen when, Fighter foe, Fighter me)
            {
                switch (when)
                {
                    case TacticWhen.FoeGuards: return foe.Stance == FoeStance.Guard;
                    case TacticWhen.FoeFlows: return foe.Stance == FoeStance.Flow;
                    case TacticWhen.FoePresses: return foe.Stance == FoeStance.Press;
                    case TacticWhen.ManyFoes: return LivingFoes() >= 2;
                    case TacticWhen.FoeWorn: return foe.Health * 100 <= foe.Def.Stats.MaxHealth * TacticRule.WornPercent;
                    case TacticWhen.FoeUntouched: return foe.Statuses.Count == 0 && foe.ParalyzeTurns <= 0;
                    case TacticWhen.FewFoes: return LivingFoes() <= 2;
                    case TacticWhen.LoneFoe: return LivingFoes() == 1;
                    case TacticWhen.FrontRow: return foe.Row == BattleRow.Front;
                    case TacticWhen.RearRow: return foe.Row == BattleRow.Rear;
                    case TacticWhen.FoeAiling: return foe.Statuses.Count > 0 || foe.ParalyzeTurns > 0;
                    case TacticWhen.KillingBlowNear: return IsCrisisDue(foe);
                    case TacticWhen.SelfWorn: return me.Health * 100 <= me.Def.Stats.MaxHealth * TacticRule.WornPercent;
                    case TacticWhen.QiAmple: return me.Qi * 100 >= me.Def.EffectiveMaxQi * TacticRule.AmpleQiPercent;
                    default: return false;
                }
            }

            private int LivingFoes()
            {
                int alive = 0;
                foreach (Fighter foe in foes) if (!foe.IsDown) alive++;
                return alive;
            }

            private void ShiftStance(Fighter foe)
            {
                int i = Array.IndexOf(foes, foe);
                IReadOnlyList<FoeStance> stances = StancesOf(i);
                if (stances.Count > 0) foe.Stance = stances[++stanceStep[i] % stances.Count];
            }

            /// <summary>
            /// 내 기록을 초식별로 센다. 한 번에 여럿을 쳐도 쓴 횟수는 하나다.
            /// 절초와 반격은 세기만 하고 기세를 벌지 않는다(<paramref name="earns"/>).
            /// </summary>
            private void Count(Fighter me, List<CombatLogEntry> log, bool earns)
            {
                string last = null;
                bool mine = me == hero;
                foreach (CombatLogEntry entry in log)
                {
                    if (entry.Kind != CombatLogKind.Action || entry.ActorName != me.Def.Name) continue;
                    string row = mine ? entry.ArtName : me.Def.Name;
                    MoveTally tally = tallies.Find(t => t.ArtName == row && t.IsAlly != mine);
                    if (tally == null) tallies.Add(tally = new MoveTally { ArtName = row, IsAlly = !mine });
                    bool extra = entry.Note != null && entry.Note.Contains("[속공]");
                    if (last != entry.ArtName || extra) tally.Uses++;
                    last = entry.ArtName;
                    tally.Damage += entry.Damage;
                    if (entry.Note == null) continue;
                    if (entry.Note.Contains("[허점]")) { tally.Strong++; if (mine && earns) AddMomentum(MomentumOnStrong); }
                    else if (entry.Note.Contains("[막힘]")) tally.Weak++;
                }
            }

            private Fighter NextActor()
            {
                while (true)
                {
                    while (Round > 0 && rushing.Count > 0)
                    {
                        Fighter rusher = rushing[0];
                        rushing.RemoveAt(0);
                        if (!rusher.IsDown) return rusher;
                    }
                    if (Round > 0 && NextOpener() is Fighter opener) return opener;
                    while (next < queue.Count)
                    {
                        Fighter actor = queue[next++].Actor;
                        if (!actor.IsDown && !IsCaught(actor)) return actor;
                    }

                    if (Round >= MaxRounds) return null;
                    Round++;
                    foreach (Fighter mine in heroSide) Regenerate(mine);
                    for (int i = 0; i < foes.Length; i++) Regenerate(foes[i]);
                    BuildQueue(queue, heroSide, foes, rng);
                    next = 0;
                    OpenRound();
                }
            }

            // ─────────────── 살초 ───────────────

            /// <summary>⚠ 마비된 적은 살초를 쓰지 못한다 — 마비를 거는 무공의 값어치가 여기서 난다.</summary>
            private bool IsCrisisDue(Fighter foe)
            {
                int i = Array.IndexOf(foes, foe);
                int every = Turned(i) ? foeInfo[i].Turn.CrisisEvery : foeInfo[i].CrisisEvery;
                return every > 0 && foe.ParalyzeTurns <= 0 && turnsSinceCrisis[i] >= every - 1;
            }

            private bool clashed;

            /// <summary>지금 날아오는 살초가 옛 영웅의 첫 일합인가.</summary>
            public bool IsFirstClash => crisisFoe != null && !clashed && foeInfo[Array.IndexOf(foes, crisisFoe)].Feat == FoeFeat.FirstClash;

            /// <summary>누구를 노리는가. 혼자면 고를 것이 없으므로 난수를 쓰지 않는다.</summary>
            private Fighter PickMark()
            {
                Fighter[] standing = Array.FindAll(heroSide, f => !f.IsDown);
                if (StandIn() is Fighter instead) return instead;
                return standing.Length == 1 ? standing[0] : standing[rng.Range(0, standing.Length)];
            }

            private LearnedArt PickCrisisArt(Fighter foe)
            {
                int i = Array.IndexOf(foes, foe);
                IReadOnlyList<LearnedArt> arts = Turned(i) ? foeInfo[i].Turn.CrisisArts : foeInfo[i].CrisisArts;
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

            public bool HasArtFor(CrisisAnswer answer) => HasArtFor(hero.Def, answer);

            /// <summary>살초에 답한다. 답의 결과를 기록으로 돌려주고 전투가 다시 흐른다. 동료를 노린 살초면 내가 나서서 대신 받는다.</summary>
            public IReadOnlyList<CombatLogEntry> Answer(CrisisAnswer answer) => Meet(hero, answer, GradeOf(answer));

            /// <summary>때를 놓쳤다. 아무 대비 없이 살초를 그대로 맞고, 기세도 오르지 않는다. 동료를 노린 살초면 그 동료가 제 버릇대로 받는다.</summary>
            public IReadOnlyList<CombatLogEntry> Miss()
            {
                if (Phase != LiveBattlePhase.Crisis) throw new InvalidOperationException("살초 앞이 아니다.");
                return CrisisAllyIndex >= 0 ? Entrust() : Meet(hero, null, CrisisGrade.Bad);
            }

            /// <summary>알아서 받게 두었을 때의 결과. 제 버릇대로 받는다 — 버릇이 맞으면 더할 나위 없고, 아니어도 제 몸은 지킨다.</summary>
            public CrisisGrade GradeOfAlly() => GradeOfAlly(CrisisAllyIndex < 0 ? CrisisAnswer.Block : allyInfo[CrisisAllyIndex].Knack);

            /// <summary>나서지 않고 그 동료에게 맡긴다. 제 버릇대로 받는다.</summary>
            public IReadOnlyList<CombatLogEntry> Entrust() => Entrust(CrisisAllyIndex < 0 ? CrisisAnswer.Block : allyInfo[CrisisAllyIndex].Knack);

            /// <param name="who">살초를 받는 사람.</param>
            /// <param name="answer">아무것도 고르지 못했으면 null.</param>
            private IReadOnlyList<CombatLogEntry> Meet(Fighter who, CrisisAnswer? answer, CrisisGrade grade)
            {
                Fighter foe = crisisFoe;
                LearnedArt art = crisisArt;
                int power = CrisisPowerPercent * (IsFirstClash ? FirstClashPercent : 100) / 100;
                clashed = true;
                var log = new List<CombatLogEntry>();

                crisisFoe = null;
                crisisArt = null;
                crisisMark = null;
                turnsSinceCrisis[Array.IndexOf(foes, foe)] = 0;
                Phase = LiveBattlePhase.Fighting;

                LearnedArt mine = who.Def.Loadout.Attack ?? BasicStrike;
                bool broke = answer == CrisisAnswer.Clash && grade == CrisisGrade.Good;
                if (broke) Strike(who, foe, mine, 260, "[파훼]", log);        // 제대로 읽은 반격은 먼저 닿는다. 살초는 나오지 못한다
                else if (TakenPercent(answer, grade) == 0) log.Add(Missed(foe, art, "[살초] 회피", who));
                else Strike(foe, who, art, power * TakenPercent(answer, grade) / 100 * BracedPercent(who) / 100, "[살초]", log);

                if (!who.IsDown)
                {
                    if (BracedPercent(who) < 100) AddMomentum(FormationRule.StandInMomentum);
                    if (answer == CrisisAnswer.Clash)
                    {
                        if (!broke) Strike(who, foe, mine, grade == CrisisGrade.Fair ? 110 : 30, "[반격]", log);
                    }
                    else if (answer == CrisisAnswer.Block && grade == CrisisGrade.Good && !foe.IsDown)
                    {
                        // 튕겨 낸 상대는 다음 차례를 잃는다.
                        foe.ParalyzeTurns = Math.Max(foe.ParalyzeTurns, 1);
                        log.Add(CombatLogEntry.Incapacitated(Round, foe.Def.Name, "자세가 무너졌다"));
                    }

                    if (grade == CrisisGrade.Good) AddMomentum(answer == CrisisAnswer.Dodge ? MomentumOnGoodDodge : MomentumOnGood);
                    else if (grade == CrisisGrade.Fair) AddMomentum(MomentumOnFair);
                    if (grade == CrisisGrade.Good) Rebound(foe, log);
                }

                Count(who, log, false);
                ShiftStance(foe);
                Settle(log);
                return log;
            }

            /// <summary>답이 살초 피해를 몇 %로 만드는가.</summary>
            private static int TakenPercent(CrisisAnswer? answer, CrisisGrade grade)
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
            ///   공격 — 반드시 맞는 큰 한 방 · 내공 — 체력·기력 회복과 상태이상 해소, 그리고 모두의 몸에 두르는 호신강기(<see cref="WardOf"/>) ·
            ///   경공 — 치지 않는다. 나와 동료가 적보다 먼저 한 번씩 더 움직이고 잔영을 남긴다(<see cref="HasAfterimage"/>).
            ///   셋의 쓸 때가 다르다: 끝낼 때 · 버틸 때 · 사람이 많거나 곧 살초가 올 때
            /// </summary>
            public IReadOnlyList<CombatLogEntry> UseFinisher(ArtKind kind)
            {
                if (!CanUseFinisher(kind)) throw new InvalidOperationException("지금 쓸 수 없는 절초다: " + kind);

                var log = new List<CombatLogEntry>();
                LearnedArt art = hero.Def.Loadout.SlotOf(kind);
                SecretRule secret = art.Art.Secret;
                Momentum = secret?.MomentumKept ?? 0;

                if (kind == ArtKind.Attack)
                {
                    var struck = new List<Fighter>();
                    PickTargets(foes, art.Art, secret != null && secret.AllFoes ? foes.Length : TargetCount(art.Art.Scope), rng, struck);
                    for (int i = 0; i < struck.Count; i++)
                    {
                        int before = struck[i].Health;
                        Strike(hero, struck[i], art, FinisherPowerPercent * SecretPower(secret, struck[i], hero) / 100, "[절초]", log, secret != null && secret.Through, secret != null && secret.Exposes);
                        if (secret != null) Aftermath(secret, struck[i], before - struck[i].Health, log);
                    }
                    if (secret != null && secret.Afterimage) HasAfterimage = true;
                    if (secret != null && secret.RefillsQi) hero.Qi = hero.Def.EffectiveMaxQi;
                }
                else if (kind == ArtKind.Internal)
                {
                    int max = hero.Def.Stats.MaxHealth;
                    hero.Health = Math.Min(max, hero.Health + max * Math.Max(FinisherHealPercent, secret?.HealPercent ?? 0) / 100);
                    hero.Qi = hero.Def.EffectiveMaxQi;
                    hero.Statuses.Clear();
                    hero.ParalyzeTurns = 0;
                    log.Add(CombatLogEntry.StatusTick(Round, hero.Def.Name, "운기조식", 0, 0, hero.Health));
                    for (int i = 1; i < heroSide.Length; i++)
                    {
                        Fighter ally = heroSide[i];
                        if (ally.IsDown) continue;
                        ally.Health = Math.Min(ally.Def.Stats.MaxHealth, ally.Health + ally.Def.Stats.MaxHealth * FinisherHealPercent / 200);
                        log.Add(CombatLogEntry.StatusTick(Round, ally.Def.Name, "회복", 0, 0, ally.Health));
                    }
                    foreach (Fighter mine in heroSide) if (!mine.IsDown) mine.Ward = Math.Max(mine.Ward, mine.Def.Stats.MaxHealth * WardPercent / 100);
                    if (secret != null && secret.Stuns) foreach (Fighter foe in foes) if (!foe.IsDown) Daze(foe, log);
                }
                else
                {
                    rushing.Clear();
                    foreach (Fighter mine in heroSide) if (!mine.IsDown) rushing.Add(mine);
                    HasAfterimage = true;
                }

                Count(hero, log, false);
                Settle(log);
                return log;
            }

            // ─────────────── 절대비기 ───────────────

            /// <summary>한 싸움에 한 번 일어서는 비기를 이미 썼는가.</summary>
            private bool risen;

            /// <summary>그 자리에 찬 절대비기의 규칙. 없으면 null.</summary>
            private SecretRule Worn(ArtKind kind) => hero.Def.Loadout.SlotOf(kind)?.Art.Secret;

            /// <summary>이 적에게 이 비기의 절초가 갖는 위력(%).</summary>
            private int SecretPower(SecretRule secret, Fighter to, Fighter from)
            {
                if (secret == null) return 100;
                int power = secret.PowerPercent;
                if (to.Health * 2 < to.Def.Stats.MaxHealth) power += secret.WornPower;
                return power + secret.DesperatePower * (from.Def.Stats.MaxHealth - from.Health) / from.Def.Stats.MaxHealth;
            }

            /// <summary>비기에 맞은 뒤. 걸고, 끊고, 빼앗고, 거둔다.</summary>
            private void Aftermath(SecretRule secret, Fighter to, int damage, List<CombatLogEntry> log)
            {
                if (secret.DrainPercent > 0 && damage > 0)
                {
                    hero.Health = Math.Min(hero.Def.Stats.MaxHealth, hero.Health + damage * secret.DrainPercent / 100);
                    log.Add(CombatLogEntry.StatusTick(Round, hero.Def.Name, "흡혈", 0, 0, hero.Health));
                }
                if (to.IsDown)
                {
                    if (secret.MomentumOnKill > 0) Momentum = Clamp(Momentum + secret.MomentumOnKill, 0, MaxMomentum);
                    return;
                }
                if (secret.Interrupts) turnsSinceCrisis[Array.IndexOf(foes, to)] = 0;
                if (secret.Stuns) Daze(to, log);
                if (to.Def.IsStatusImmune) return;
                foreach (StatusEffectKind kind in secret.Afflicts)
                {
                    if (kind == StatusEffectKind.Paralysis) Daze(to, log);
                    else if (kind == StatusEffectKind.Poison) for (int i = 0; i < MaxPoisonStacks; i++) Apply(Round, to, kind, PoisonPotencyPerStack, 1, 1, log);       // 한 번에 한 겹씩만 쌓인다
                    else if (kind == StatusEffectKind.Bleed) Apply(Round, to, kind, BleedPotency * 2, BleedTurns, 1, log);
                    log.Add(CombatLogEntry.StatusTick(Round, to.Def.Name, StatusApplication.NameOf(kind), 0, 0, to.Health));
                }
            }

            private void Daze(Fighter foe, List<CombatLogEntry> log)
            {
                foe.ParalyzeTurns = Math.Max(foe.ParalyzeTurns, 1);
                log.Add(CombatLogEntry.Incapacitated(Round, foe.Def.Name, "얼어붙었다"));
            }

            /// <summary>합공을 할 수 있는가. 기세가 차고, 그 동료가 서 있어야 한다.</summary>
            public bool CanUseUnison(int ally) =>
                Phase == LiveBattlePhase.Fighting && ally >= 0 && ally < allyInfo.Length && Momentum >= UnisonNeed(ally) && !heroSide[ally + 1].IsDown;

            /// <summary>합공 — 나와 동료가 한 사람을 잇달아 친다. 어떤 자세로도 막히지 않는다. 먼저 쓰러지면 동료는 다음 적을 찾는다.</summary>
            public IReadOnlyList<CombatLogEntry> UseUnison(int ally)
            {
                if (!CanUseUnison(ally)) throw new InvalidOperationException("지금 쓸 수 없는 합공이다: " + ally);
                Momentum = 0;
                var log = new List<CombatLogEntry>();
                var struck = new List<Fighter>();
                Fighter other = heroSide[ally + 1];
                LearnedArt mine = hero.Def.Loadout.Attack ?? BasicStrike, theirs = allyInfo[ally].Signature ?? other.Def.Loadout.Attack ?? BasicStrike;
                PickTargets(foes, mine.Art, 1, rng, struck);
                Strike(hero, struck[0], mine, UnisonPowerPercent, "[합공]", log, true);
                if (struck[0].IsDown) PickTargets(foes, theirs.Art, 1, rng, struck);
                int power = (allyInfo[ally].Signature != null ? SignaturePowerPercent : UnisonPowerPercent) + allyInfo[ally].UnisonBonus;
                if (allyInfo[ally].Duo is MateSecret duo)
                {
                    Unleash(other, theirs, duo, log, power, "[합공]", struck.Count > 0 ? struck[0] : null);
                    foreach (Fighter each in heroSide) if (!each.IsDown && duo.Heals) Heal(each, duo.Rule.HealPercent);
                    Linger(duo);
                }
                else if (struck.Count > 0) Strike(other, struck[0], theirs, power, "[합공]", log, true);
                Relay(ally, struck, log);
                Settle(log);
                return log;
            }

            // ─────────────── 공용 ───────────────

            private CombatLogEntry Missed(Fighter from, LearnedArt art, string note, Fighter to = null) =>
                CombatLogEntry.Action(Round, from.Def.Name, (to ?? hero).Def.Name, art.Art.Name, 1, 0, 0, 0, (to ?? hero).Health, note);

            /// <summary>빗나가지 않는 큰 한 방. 살초·맞받아치기·절초가 함께 쓴다.</summary>
            /// <param name="through">자세에 막히지 않는다.</param>
            /// <param name="exposes">어떤 자세든 허점으로 본다.</param>
            private void Strike(Fighter from, Fighter to, LearnedArt art, int powerPercent, string note, List<CombatLogEntry> log, bool through = false, bool exposes = false)
            {
                int mastery = from.Def.MasteryOf(art.Art.Discipline);
                int full = DamagePerHit(from.Def, to.Def, art, 1, mastery);
                StanceMatch match = StanceRule.Of(art.Art, to.Stance);
                if (through && match == StanceMatch.Weak) match = StanceMatch.Even;
                if (exposes) match = StanceMatch.Strong;
                if (field != null)
                {
                    match = Read(from, to, match);
                    powerPercent = powerPercent * PercentBetween(from, to, art.Art, note.StartsWith("[합공]")) / 100;
                }
                int damage = (int)Math.Round(full * powerPercent / 100.0 * StanceRule.Percent(match) / 100.0, MidpointRounding.AwayFromZero);
                if (match == StanceMatch.Strong) note += " [허점]";
                else if (match == StanceMatch.Weak) note += " [막힘]";

                if (to.Ward > 0 && damage > 0) note += " " + WardNote;
                damage = to.Soak(damage);
                int before = to.Health;
                to.Health = Math.Max(to.Floor, to.Health - damage);
                if (Guarded(from, to, before, damage))
                {
                    log.Add(CombatLogEntry.Action(Round, from.Def.Name, to.Def.Name, art.Art.Name, 1, 0, 0, 0, to.Health, FormationRule.Tag(FormationRule.NameOf(TieRule.Guard))));
                    return;
                }
                if (field != null && HoldOn(to)) note += " " + FormationRule.Tag(FormationRule.NameOf(SetRule.HoldOn));
                string applied = damage > 0 && !to.IsDown
                    ? ApplyEffects(Round, from, to, art.Art, mastery, art.Proficiency, rng, log)
                    : null;

                log.Add(CombatLogEntry.Action(
                    Round, from.Def.Name, to.Def.Name, art.Art.Name, 1, damage > 0 ? 1 : 0, damage, 0, to.Health,
                    string.IsNullOrEmpty(applied) ? note : note + " " + applied));
            }

            private void GainMomentum(List<CombatLogEntry> log)
            {
                GainSpirit(log);
                for (int i = 0; i < log.Count; i++)
                {
                    CombatLogEntry e = log[i];
                    if (e.Kind != CombatLogKind.Action || e.LandedHits <= 0) continue;
                    AddMomentum(e.ActorName == hero.Def.Name ? MomentumOfMine : e.TargetName == hero.Def.Name ? MomentumPerHitTaken : MomentumOfAlly(e.ActorName));
                }
            }

            private void AddMomentum(int amount)
            {
                int percent = (Worn(ArtKind.Internal)?.MomentumPercent ?? 100) * (100 + hero.Def.Stats.Ardor);
                Momentum = Clamp(Momentum + (amount * percent + 5000) / 10000, 0, MaxMomentum);
            }

            // ─────────────── 둘째 국면 ───────────────

            /// <summary>그 적이 둘째 국면에 들어섰는가.</summary>
            public bool Turned(int index) => foeInfo[index].Turn != null && foes[index].Floor == 0;

            /// <summary>둘째 국면이 남은 적의 문턱(%). 없거나 이미 넘었으면 0.</summary>
            public int TurnAt(int index) => foes[index].Floor > 0 ? foeInfo[index].Turn.At : 0;

            public string TurnName(int index) => foeInfo[index].Turn?.Name;

            private IReadOnlyList<FoeStance> StancesOf(int index) => Turned(index) ? foeInfo[index].Turn.Stances : foeInfo[index].Stances;

            /// <summary>문턱에 닿은 보스가 걸린 것을 떨치고 일어선다. 다음 차례가 곧 살초다.</summary>
            private void TurnOver(List<CombatLogEntry> log)
            {
                for (int i = 0; i < foes.Length; i++)
                {
                    Fighter foe = foes[i];
                    if (foe.Floor == 0 || foe.Health > foe.Floor) continue;
                    FoeTurn turn = foeInfo[i].Turn;
                    foe.Floor = 0;
                    foe.Def = turn.Fighter;
                    foe.Statuses.Clear();
                    foe.ParalyzeTurns = 0;
                    foe.Qi = foe.Def.EffectiveMaxQi;
                    stanceStep[i] = 0;
                    if (turn.Stances.Count > 0) foe.Stance = turn.Stances[0];
                    turnsSinceCrisis[i] = turn.CrisisEvery;
                    log.Add(CombatLogEntry.StatusTick(Round, foe.Def.Name, turn.Name, 0, 0, foe.Health));
                }
            }

            private void Settle(List<CombatLogEntry> log)
            {
                TurnOver(log);
                Requite(log);
                if (!hero.IsDown) Pursue(log);
                int rises = Worn(ArtKind.Internal)?.RisesAt ?? 0;
                if (hero.IsDown && rises > 0 && !risen)
                {
                    risen = true;
                    hero.Health = hero.Def.Stats.MaxHealth * rises / 100;
                    hero.Statuses.Clear();
                    hero.ParalyzeTurns = 0;
                    log.Add(CombatLogEntry.StatusTick(Round, hero.Def.Name, "환골탈태", 0, 0, hero.Health));
                }
                if (hero.IsDown) Phase = LiveBattlePhase.Lost;
                else if (!AnyAlive(foes)) Phase = LiveBattlePhase.Won;
                if (!IsOver) return;
                crisisFoe = null;
                crisisArt = null;
                crisisMark = null;
            }
        }
    }
}
