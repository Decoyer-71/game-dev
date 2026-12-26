using System;
using System.Collections.Generic;
using System.Text;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;

namespace Jianghu.Core.Combat
{
    /// <summary>
    /// 턴제 전투를 끝까지 해결한다. **완전 자동**이다.
    ///
    /// ⚠ 책임별로 파일을 나눴다(2026-12-23). 무엇을 고칠지에 따라 여는 파일이 갈린다:
    ///   <c>CombatResolver.cs</c> 턴 진행·타격 · <c>.Rules.cs</c> 상수와 그 근거 · <c>.Damage.cs</c> 피해·기력 공식
    ///   · <c>.Statuses.cs</c> 상태이상 · <c>.Teams.cs</c> 다대다 루프·행동 순서·대상 선정
    ///
    /// 플레이어의 결정은 전투가 시작되기 *전에* 전부 들어간다 — 어떤 무공을 어떤 성향으로
    /// 얼마나 익혔는가. 전투는 그 답안을 채점하는 장치다.
    ///
    /// 입력 <see cref="Combatant"/> 를 변형하지 않는다. 그래서 같은 조합 × 같은 시드를
    /// 몇 번 돌려도 결과가 같고, 승률표를 뽑을 수 있다.
    /// </summary>
    public static partial class CombatResolver
    {
        /// <summary>쓸 수 있는 초식이 없을 때의 맨손 공격. 기력을 쓰지 않는다.</summary>
        private static readonly LearnedArt BasicStrike = new LearnedArt(
            MartialArt.Technique("basic_strike", "평타", Discipline.Fist, Alignment.Orthodox, basePower: 0, qiCost: 0));

        /// <summary>전투 중에만 존재하는 가변 상태. Combatant 를 오염시키지 않기 위해 분리했다.</summary>
        internal sealed class Fighter
        {
            public Combatant Def;
            public int Health;
            public int Qi;
            public readonly List<ActiveStatus> Statuses = new List<ActiveStatus>();
            public int ParalyzeTurns;
            public int StaggerLockTurns;
            public bool IsDown => Health <= 0;

            /// <summary>
            /// 어느 편인가 — <see cref="TeamSideA"/> 또는 <see cref="TeamSideB"/>.
            /// ⚠ 1대1 <see cref="Resolve"/> 는 이 값을 쓰지 않는다(양쪽 다 기본값 0 으로 남는다).
            ///   팀 전투에서 **큐 하나에 양 팀이 섞여 서므로** 자기 적이 누구인지 표시가 필요하다.
            /// </summary>
            public int Team;

            /// <summary>
            /// 이 전투에서 선 열(진형). ⚠ 1대1은 열이 없으므로 기본값 <see cref="BattleRow.Front"/> 로 남고
            /// 읽히지도 않는다(설계 §D3-8).
            /// </summary>
            public BattleRow Row;

            /// <summary>개입 전투의 적만 자세를 갖는다. 나머지 싸움은 None 이라 피해가 그대로다.</summary>
            public FoeStance Stance;

            /// <summary>장검의 한 칼에 실은 위력(%). 0 이면 보통 공격이다.</summary>
            public int Stroke;

            /// <summary>장검을 든 채 숨을 고르는 중인가. 그동안은 덜 맞는다.</summary>
            public bool Settled;

            /// <summary>호신강기. 받는 피해를 이만큼 대신 받아 내고 사라진다. 개입 전투의 내공 절초만 두른다.</summary>
            public int Ward;

            /// <summary>체력이 이 밑으로는 내려가지 않는다. 다음 국면이 남은 보스만 0 보다 크다.</summary>
            public int Floor;

            /// <summary>호신강기가 먼저 받아 내고 남은 피해.</summary>
            public int Soak(int damage)
            {
                int held = Math.Min(Ward, damage);
                Ward -= held;
                return damage - held;
            }

            /// <summary>낸 행동 수 — 평타 전락률의 분모.</summary>
            public int Actions;

            /// <summary>그중 기력이 모자라 평타로 내려앉은 횟수.</summary>
            public int BasicStrikes;

            /// <summary>편성이 있는 싸움이면 그 싸움. 1대1과 팀 측정에서는 언제나 null 이라 아무것도 달라지지 않는다.</summary>
            public LiveBattle Field;

            public ActiveStatus Find(StatusEffectKind kind)
            {
                for (int i = 0; i < Statuses.Count; i++)
                {
                    if (Statuses[i].Kind == kind) return Statuses[i];
                }
                return null;
            }
        }

        public static CombatResult Resolve(
            Combatant attacker, Combatant defender, IRandomSource rng, int maxTurns = DefaultMaxTurns)
        {
            if (attacker == null) throw new ArgumentNullException(nameof(attacker));
            if (defender == null) throw new ArgumentNullException(nameof(defender));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (maxTurns < 1) throw new ArgumentOutOfRangeException(nameof(maxTurns), "최대 턴은 1 이상이어야 한다.");

            Fighter a = NewFighter(attacker);
            Fighter d = NewFighter(defender);
            var log = new List<CombatLogEntry>();

            // 1대1은 "적이 한 명인 팀" 이다. 차례 규칙은 다대다와 한 벌을 쓴다(`TakeTurn`).
            var foesOfA = new[] { d };
            var foesOfD = new[] { a };
            var targets = new List<Fighter>(1);

            // 선공 판정. 동률이면 난수로 가른다 — 주입받은 rng 를 쓰므로 결정론이 유지된다.
            bool attackerFirst = a.Def.Initiative > d.Def.Initiative
                                 || (a.Def.Initiative == d.Def.Initiative && rng.Chance(50));

            int turn = 0;
            while (turn < maxTurns)
            {
                turn++;

                // ⚠⚠ 턴 시작 회복 (2026-07-30 신설). 설계안 §2 격차표의 1순위 미구현 항목이었다.
                //   이게 없으면 **기력이 영영 돌아오지 않아** 3턴 만에 평타(피해 1)로 전락하고,
                //   체력 100 을 50턴 안에 못 깎아 무승부가 난다 — 형태소 무공으로 처음 싸운
                //   2026-07-30 측정에서 실제로 승률 0 · 전원 무승부가 나왔다.
                //
                // ⚠ 회복은 **양쪽 모두** 턴 시작에 받는다. 선공 순서와 무관해야 공평하다.
                Regenerate(a);
                Regenerate(d);

                Fighter first = attackerFirst ? a : d;
                Fighter second = attackerFirst ? d : a;
                Fighter[] foesOfFirst = attackerFirst ? foesOfA : foesOfD;
                Fighter[] foesOfSecond = attackerFirst ? foesOfD : foesOfA;

                TakeTurn(turn, first, foesOfFirst, rng, targets, log);
                if (first.IsDown || second.IsDown) break;   // 출혈로 자기가 죽을 수도 있다

                TakeTurn(turn, second, foesOfSecond, rng, targets, log);
                if (first.IsDown || second.IsDown) break;
            }

            CombatOutcome outcome;
            string winner;
            if (d.IsDown && !a.IsDown)
            {
                outcome = CombatOutcome.AttackerWin;
                winner = a.Def.Name;
            }
            else if (a.IsDown && !d.IsDown)
            {
                outcome = CombatOutcome.DefenderWin;
                winner = d.Def.Name;
            }
            else
            {
                // 둘 다 쓰러졌거나(동시에 출혈사) 최대 턴 도달
                outcome = CombatOutcome.Draw;
                winner = null;
            }

            return new CombatResult(
                outcome, winner, turn, a.Health, d.Health, log,
                a.Actions, a.BasicStrikes, d.Actions, d.BasicStrikes);
        }

        private static Fighter NewFighter(Combatant c)
        {
            return new Fighter
            {
                Def = c,
                Health = c.Stats.MaxHealth,
                Qi = c.EffectiveMaxQi / StartingQiDivisor,
            };
        }

        // ─────────────────────────── 한 사람의 행동 ───────────────────────────

        /// <summary>
        /// **한 사람의 차례.** 상태이상 진행 → 마비 판정 → 행동 → 추가 행동.
        ///
        /// ⚠⚠ **1대1과 다대다가 이 함수 하나를 함께 쓴다** (2026-12-23). 그전에는 `Act`·`ActTeam` 두 벌이었고
        ///   같은 규칙을 두 번 적어 두어, 턴 규칙을 고칠 때마다 두 곳을 맞춰야 했다.
        ///   1대1은 <b>적이 한 명인 팀</b>이다 — 고를 것이 없으면 <see cref="PickTargets"/> 가 난수를 쓰지 않으므로
        ///   시드별 전개까지 그대로다(9만 전투의 로그 전문을 통합 전후로 대조했다).
        ///
        /// ⚠ 추가 행동의 속도 비교 상대는 **그 행동이 실제로 고른 첫 대상**이다.
        ///   1대1에서는 상대가 하나뿐이라 물음 자체가 없던 값이고, 여럿을 때리는 행동에서는
        ///   기준이 하나 필요하다. 첫 대상으로 잡는 이유는 그것이 **그 행동의 주 대상**이기 때문이다
        ///   (범위 무공에서도 우선 열부터 채운 첫 사람이 된다 — 설계 §D4).
        /// ⚠ 아무도 못 때렸으면(적이 전멸) 추가 행동도 없다.
        /// </summary>
        /// <param name="targets">대상 목록을 담을 재사용 버퍼. 내용은 매 행동마다 새로 채운다.</param>
        private static void TakeTurn(
            int turn, Fighter actor, Fighter[] enemies, IRandomSource rng,
            List<Fighter> targets, List<CombatLogEntry> log)
        {
            // 1) 자기에게 걸린 상태이상이 먼저 발동한다. 여기서 죽을 수도 있다.
            TickStatuses(turn, actor, log);
            if (actor.IsDown) return;

            if (actor.StaggerLockTurns > 0) actor.StaggerLockTurns--;

            // 2) 마비면 그 턴을 통째로 잃는다.
            if (actor.ParalyzeTurns > 0)
            {
                actor.ParalyzeTurns--;
                log.Add(CombatLogEntry.Incapacitated(turn, actor.Def.Name, "마비"));
                return;
            }

            Fighter primary = PerformAction(turn, actor, enemies, rng, targets, log);
            if (actor.IsDown || primary == null) return;
            if (!AnyAlive(enemies)) return;

            // 3) **속도 우위면 한 번 더 친다** (2026-07-31 사용자 확정).
            //
            // ⚠⚠ 이게 없으면 속도는 **이진값**이다. 선공 판정만으로는 ±2 든 ±5 든
            //   "먼저 치느냐"만 바뀌어 승률이 소수점까지 같았다 — 실제로 재봤다.
            //   그러면 속도를 사는 형태소(쾌 25.7%)는 사전 수치를 어떻게 만져도 살아나지 않는다.
            //   *"빠른 무공은 몇 턴에 한 번 더 친다"* 는 무협적으로도 자연스럽고,
            //   절대경지의 **2회 행동**(확정)과 개념이 이어진다 — 이쪽은 확률형 하위 단계다.
            //
            // ⚠ **상대와의 차이**로 굴린다. 절대 속도로 굴리면 양쪽이 같이 빨라져 전투만 짧아진다.
            // ⚠ 상태이상 진행(1)과 마비(2)를 다시 거치지 않는다 — 추가 행동은 '행동'만이다.
            // ⚠⚠ **절대경지 쌍(雙) — 한 턴에 2회 행동** (2026-08-02 신설). 확정 1회다.
            //   **속공과 겹치지 않는다** — 확정 추가 행동을 쓴 턴에는 속공 판정을 건너뛴다.
            //   겹치면 한 턴에 3회가 되어 *"2회 행동"* 이라는 이름이 거짓말이 된다(§5-C 대원칙).
            // ⚠⚠ **두 번째 행동은 기력을 쓰지 않는다** (2026-08-02 사용자 확정 · 재조정).
            //   ~~그전에는 `PerformAction` 이 호출마다 `EffectiveQiCost` 를 다시 차감해 **소모가 2배**였다.~~
            //   그 2배는 **설계된 대가가 아니라 구현 부산물**이었고, 이 자리 옛 주석이 스스로
            //   *"축이 살아나면 보유자가 스스로 말라붙는다"* 고 예고해 뒀다. 실제로 그렇게 됐다 —
            //   시작 기력 25% 로 압력이 생기자 **공격 무공이 비쌀수록 쌍이 나빠지고 4자에서
            //   부호가 뒤집혔다**(2자 +11.41 · 3자 +6.50 · 4자 **−7.66**%p, 10성. 3·6성도 단조).
            //
            //   ⚠⚠ **대가가 둘이면 조절할 수 없다.** 설계된 대가는 위력 <see cref="DoubleActionPowerPercent"/>
            //     하나인데, 기력 2배는 **무공 가격에 따라 크기가 변하는** 대가라 위력%로 상쇄가 안 된다.
            //     → 대가를 하나로 줄이고 위력%로만 조절한다. 상세는 HANDOFF §4-4.
            //
            //   ⚠⚠ **`free` 는 차감과 선택 게이트를 동시에 면제한다. 한쪽만 고치면 반쪽 규칙이 된다** —
            //     차감만 0 으로 두면 `SelectArt` 가 여전히 비용으로 거르므로 *"공짜인데 잔고가 있어야
            //     쓸 수 있는"* 상태가 된다. 실제로 그 반쪽을 만들어 재다가 잡았다(HANDOFF §4-3-6 일반화 7).
            // ⚠ 두 번째 행동은 **대상을 다시 고른다**(설계 §D5) — `PerformAction` 이 매번 새로 고르므로
            //   따로 할 일이 없다. 같은 대상을 두 번 치게 만들면 그것은 집중 공격 정책을 규칙에 박는 것이다.
            if (actor.Def.ActsTwice)
            {
                PerformAction(turn, actor, enemies, rng, targets, log, extra: true, free: true);
                return;
            }

            int advantage = actor.Def.Speed - primary.Def.Speed;
            if (advantage <= 0) return;

            int extraChance = Clamp(advantage * ExtraActionPercentPerSpeed, 0, MaxExtraActionChance);
            if (!rng.Chance(extraChance)) return;

            PerformAction(turn, actor, enemies, rng, targets, log, extra: true);
        }

        /// <summary>
        /// 초식 하나를 실제로 쓴다. 상태이상 진행·마비 판정은 포함하지 않는다.
        ///
        /// ⚠⚠ **행동 단위와 대상 단위의 구분이 여기서 실제로 쓰인다**(2026-08-09 갈라낸 선):
        ///   무공 선택·기력 차감·행동 계수는 **행동당 1회**, <see cref="StrikeTarget"/> 은 **맞는 사람마다 1회**.
        ///   범위 무공이 기력을 대상 수만큼 내면 안 된다.
        /// ⚠ 로그의 기력 표기는 **첫 대상에만** 붙인다. 두 번째부터 0 이 보이는 것이
        ///   *"한 번 냈다"* 를 그대로 드러낸다.
        /// ⚠ 반격에 맞아 행동자가 쓰러지면 남은 대상은 때리지 못한다 — 죽은 사람이 계속 치면 안 된다.
        /// </summary>
        /// <param name="extra">그 턴의 **추가** 행동인가(속공 또는 쌍雙). 로그 표기용.</param>
        /// <param name="free">
        /// 기력을 **쓰지 않고** 내는 행동인가. 절대경지 쌍(雙)의 두 번째 행동만 해당한다.
        /// ⚠⚠ 차감뿐 아니라 <see cref="SelectArt"/> 의 **선택 게이트까지** 면제한다 — 둘은 한 몸이다.
        /// ⚠ 속공 추가 행동은 <c>free</c> 가 아니다. 그쪽은 기력을 정상으로 낸다.
        /// </param>
        /// <returns>실제로 고른 첫 대상. 때릴 상대가 없었으면 null.</returns>
        private static Fighter PerformAction(
            int turn, Fighter actor, Fighter[] enemies, IRandomSource rng,
            List<Fighter> targets, List<CombatLogEntry> log,
            bool extra = false, bool free = false)
        {
            LearnedArt chosen = SelectArt(actor, free);

            // ⚠⚠ **평타 전락률 계측** (2026-08-01 신설). 설계안 §5-3 이 목표 10~30% 로 못박고
            //   `MorphemeParser.QiCostPerMorpheme` 주석이 *"이 상수는 전락률로 판정한다"* 고 적었는데
            //   **정작 그 값을 재는 코드가 없었다.** 기력 상수를 4↔3 으로 놓고 두 번 논쟁하는 동안
            //   판정 기준이 산술 추정뿐이었다 — 측정 도구의 분해능을 먼저 본다는 규율(§5)의 반복 사례다.
            //
            // ⚠ **분모는 '턴' 이 아니라 '행동' 이다.** 설계안 §5-3 의 문구는 "초식을 못 쓴 **턴** 비율" 인데,
            //   그 뒤 속도 우위의 **추가 행동**이 생겨(2026-07-31) 한 턴에 두 번 칠 수 있게 됐다.
            //   그러면 "초식 한 번 + 평타 한 번" 인 턴을 어느 쪽으로 셀지가 모호해진다.
            //   행동 기준은 그 모호함이 없고 *"기력이 모자라 초식을 못 낸 비율"* 이라는 원래 물음에 직답한다.
            // ⚠ **반격은 세지 않는다.** 반격도 기력이 마르면 평타로 내려앉지만(`ResolveCounter`),
            //   그건 피격이 방아쇠인 반응이지 행동 선택이 아니다. 섞으면 분모의 뜻이 흐려진다.
            actor.Actions++;
            if (ReferenceEquals(chosen, BasicStrike)) actor.BasicStrikes++;

            int mastery = actor.Def.MasteryOf(chosen.Art.Discipline);

            // ⚠ `free` 면 차감하지 않는다 — 쌍(雙)의 두 번째 행동. 위 `TakeTurn` 의 주석 참조.
            int qiCost = free ? 0 : EffectiveQiCost(chosen.Art, mastery, actor.Def);  // 내공(식息) + 권 숙달 → 소모 감소
            actor.Qi -= qiCost;

            PickTargets(enemies, chosen.Art, TargetCount(chosen.Art.Scope), rng, targets);
            if (targets.Count == 0) return null;

            Fighter primary = targets[0];
            for (int i = 0; i < targets.Count; i++)
            {
                StrikeTarget(turn, actor, targets[i], chosen, mastery, i == 0 ? qiCost : 0, extra, rng, log);
                if (actor.IsDown) break;
            }

            return primary;
        }

        /// <summary>
        /// **한 대상에게 실제로 때린다** — 명중·치명·막기·피해·상태이상·반격.
        ///
        /// ⚠⚠ **2026-08-09 에 <see cref="PerformAction"/> 에서 갈라냈다. 동작은 한 줄도 안 바꿨다.**
        ///   가른 선은 **행동 단위 / 대상 단위**다:
        ///     · 행동 단위(`PerformAction`) — 무공 선택 · 기력 차감 · 행동 계수. **행동당 한 번**
        ///     · 대상 단위(이 함수)       — 명중부터 반격까지. **맞는 사람마다 한 번**
        ///   1대1에서는 둘이 붙어 있어도 구분이 없었지만, **범위 무공은 한 행동에 여럿을 때린다.**
        ///   기력을 대상 수만큼 내면 안 되므로 이 선이 필요하다(`docs/multi-combat-plan.md`).
        ///
        /// ⚠ 이 갈라내기 자체는 **밸런스에 영향이 0** 이어야 한다 — `--compare` 바뀜 0 으로 확인했다.
        /// ⚠ `qiCost` 는 **로그 표기용으로만** 받는다. 차감은 이미 `PerformAction` 이 했다.
        ///   범위 무공에서 두 번째 대상부터 0 을 넘기면 *"한 번 냈다"* 가 로그에 그대로 보인다.
        /// </summary>
        private static void StrikeTarget(
            int turn, Fighter actor, Fighter target, LearnedArt chosen, int mastery, int qiCost,
            bool extra, IRandomSource rng, List<CombatLogEntry> log)
        {
            LiveBattle field = actor.Field;
            bool shielded = false;
            if (field != null) target = field.Shield(target, out shielded);

            bool stroke = actor.Stroke > 0 && !extra;
            int attempts = stroke || chosen.Art.HitCount < 1 ? 1 : chosen.Art.HitCount;
            int basePerHit = DamagePerHit(actor.Def, target.Def, chosen, attempts, mastery);

            // ⚠⚠ 2026-07-30 — 명중도 형태소에서 읽는다(수식 '맞히다' 적·확, 무공형태 '정직' 등).
            //   ⚠ 2026-08-09 정정 — 여기 적혀 있던 "적·확 +2 / 정직 −2" 는 **옛 값**이다.
            //     지금 사전은 적·확 `1.4` · 정직 `−2` 다. 주석에 수치를 박으면 이렇게 낡는다.
            //   이전에는 형태소 무공의 명중이 통째로 0 이라, **수식 12자가 민감도표에서 전부 승률 0%** 였다.
            //   글자를 넣으면 기력만 4 더 쓰고 효과는 없었으니 당연한 결과였다.
            int artAccuracy = chosen.Art.IsMorphemeDerived
                ? (int)System.Math.Round(actor.Def.Gift.Lift(chosen.Art.Delta.Accuracy) * AccuracyPointToPercent)
                : chosen.Art.AccuracyBonus;

            int accuracy = artAccuracy + actor.Def.Gift.Accuracy
                           + DisciplineCurve.AccuracyBonus(chosen.Art.Discipline, mastery)  // 검 숙달
                           + (stroke ? LiveBattle.StrokeAccuracy : 0)
                           - StaggerPenalty(actor);                                          // 자기가 경직이면 빗나간다
            int hitChance = Clamp(BaseHitChance + accuracy - target.Def.Evasion, MinHitChance, MaxHitChance);

            // ⚠ 무공 자신의 성향이 아니라 **유효 성향**을 쓴다 — 강호무학은 성향이 없고
            //   익힌 사람의 성향을 따르기 때문이다(2026-07-30 결정).
            int variance = AlignmentCurve.DamageVariancePercent(chosen.EffectiveAlignment);

            // ⚠⚠ 2026-07-31 — 치명 축 연결. 그전까지 사전에는 값이 있는데 엔진이 안 읽어
            //   치명 형태소(명·광·휘·야·암·한·뇌)가 민감도표에서 전부 **49% = 무영향**이었다.
            //   글자를 넣으면 기력만 4 더 쓰고 얻는 게 없었으니 넣을 이유가 없는 글자였다.
            //
            // ⚠ **확률축에는 숙련 배율을 곱하지 않는다.** 바로 위 명중이 이미 그렇게 돼 있고,
            //   곱하면 수련이 확률을 밀어올려 위 `BaseCritMultiplier` 주석의 함정이 확률 쪽으로 되살아난다.
            // ⚠ 레거시 36종에는 치명 필드 자체가 없다 — 기본값 10% / 2.0배로만 굴린다.
            //   위력·명중과 같은 과도기 분기이며, 카탈로그가 138종으로 온전히 넘어가면 함께 사라진다.
            // ⚠⚠ **비도 숙달의 치명률이 여기 얹힌다** (2026-08-09 신설).
            //   비도의 나머지 두 보상은 상태이상 축이라 **상태이상 형태소가 없으면 숙달이 통째로 죽었다**
            //   (10종 중 3종). 다섯 유형 중 비도만 조건부였고, 이 축이 그 구멍을 메운다 —
            //   근거는 `DisciplineCurve.DaggerMaxCritChance` 주석.
            // ⚠⚠ **무공 숙련도로 굴린다**(유형 숙련도가 아니다). 확률축인데 그렇게 한 이유는
            //   `DisciplineCurve.DaggerMaxCritChance` 주석에 있다 — 유형 숙달은 측정에서 만렙 고정이라
            //   유형 숙련도로 굴리면 3성부터 보너스가 통째로 들어가 초반이 과해진다.
            int critChance = BaseCritChance
                             + DisciplineCurve.CritChanceBonus(chosen.Art.Discipline, chosen.Proficiency);
            // ⚠⚠ **도 숙달의 치명 배율이 여기 얹힌다** (2026-12-19 신설).
            //   도의 유일한 보상이던 방어관통은 **깎을 방어가 없어 죽어 있었다**(피해 +6%).
            //   경위·수치·과잉 교정 위험은 `DisciplineCurve.BladeMaxCritMultiplier` 주석에 있다.
            // ⚠ 비도 치명률과 같이 **무공 숙련도**로 굴린다(같은 이유).
            double critMultiplier = BaseCritMultiplier
                                    + DisciplineCurve.CritMultiplierBonus(
                                          chosen.Art.Discipline, chosen.Proficiency);
            if (chosen.Art.IsMorphemeDerived)
            {
                critChance += (int)Math.Round(actor.Def.Gift.Lift(chosen.Art.Delta.CritChance), MidpointRounding.AwayFromZero);
                critMultiplier += actor.Def.Gift.Lift(chosen.Art.Delta.CritMultiplier);
            }
            critChance = Clamp(critChance + actor.Def.Gift.Crit, 0, 100);
            if (critMultiplier < MinCritMultiplier) critMultiplier = MinCritMultiplier;
            critMultiplier = critMultiplier * (100 + actor.Def.Gift.CritPower) / 100.0;

            // ⚠⚠ 2026-07-31 — 막기 축 연결. 방어자의 무공 수치를 읽는 첫 경로다.
            //   회피(빗나감 = 피해 0)와 갈리는 지점이 여기다 — **막기는 피해를 절반으로 줄인다.**
            int blockChance = Clamp(BaseBlockChance + target.Def.BlockChanceBonus, 0, MaxBlockChance);

            int landed = 0;
            int crits = 0;
            int blocks = 0;
            int damage = 0;
            for (int i = 0; i < attempts; i++)
            {
                if (!rng.Chance(hitChance)) continue;

                landed++;
                int perHit = RollDamage(basePerHit, variance, rng);

                // ⚠⚠ **타격당 판정**이다 (2026-07-31 확정). 행동당 한 번이 아니다.
                //   3타 권법은 치명 기회가 3번이지만 한 번 터져도 그 턴 피해의 1/3 만 부푼다 —
                //   `DamagePerHit` 주석의 *"다단은 분산이 낮다"* 는 성격이 치명 축에서도 유지된다.
                //   행동당으로 굴리면 단타와 다단의 치명 가치가 같아져 그 정체성이 지워진다.
                if (rng.Chance(critChance))
                {
                    crits++;
                    perHit = (int)Math.Round(perHit * critMultiplier, MidpointRounding.AwayFromZero);
                }

                // ⚠ 막기도 **타격당 판정**이다. 치명과 같은 자리에서 굴려 대칭을 맞춘다 —
                //   치명이 공격의 폭발이면 막기는 방어의 폭발이고, 다단 초식은 둘 다 기회가 많되
                //   한 번의 결과가 그 턴 피해의 1/n 만 흔든다.
                // ⚠ 치명 **뒤에** 적용한다. 그래야 "크게 터진 한 방을 막았다" 가 성립한다.
                if (rng.Chance(blockChance))
                {
                    blocks++;
                    perHit = (int)Math.Round(perHit * (100 - BlockDamageReductionPercent) / 100.0,
                        MidpointRounding.AwayFromZero);
                    if (perHit < MinDamagePerHit) perHit = MinDamagePerHit;   // 막아도 최소치는 들어간다
                }

                damage += perHit;
            }

            // ⚠⚠ 동상(취약) — 걸린 상대는 더 아프게 맞는다 (2026-07-31 신설).
            //   ⚠ 타격마다가 아니라 **행동의 총 피해에** 곱한다. 타격당 곱하면 반올림 손실이
            //     타격 수만큼 누적되어, 다단 초식일수록 취약이 옅어지는 엉뚱한 성질이 생긴다.
            //   ⚠ 지속 피해(출혈·중독·화상)에는 곱하지 않는다 — 그쪽은 이미 방어를 무시하므로
            //     둘을 겹치면 "무시 × 증폭" 이 되어 한쪽 조합만 과하게 커진다.
            int vulnerability = VulnerabilityPercent(target);
            if (vulnerability > 0 && damage > 0)
            {
                damage = (int)Math.Round(damage * (100 + vulnerability) / 100.0, MidpointRounding.AwayFromZero);
            }

            if (stroke) damage = damage * actor.Stroke / 100;
            if (target.Settled && damage > 0) damage = Math.Max(1, damage * LiveBattle.SettledPercent / 100);

            StanceMatch match = StanceRule.Of(chosen.Art, target.Stance);
            if (field != null && landed > 0)
            {
                match = field.Read(actor, target, match);
                int percent = field.PercentBetween(actor, target, chosen.Art, false) * (shielded ? FormationRule.ShieldPercent : 100) / 100;
                if (percent != 100) damage = Math.Max(1, (int)Math.Round(damage * percent / 100.0, MidpointRounding.AwayFromZero));
            }
            if (match != StanceMatch.Even && damage > 0)
                damage = Math.Max(1, (int)Math.Round(damage * StanceRule.Percent(match) / 100.0, MidpointRounding.AwayFromZero));

            bool warded = target.Ward > 0 && damage > 0;
            damage = target.Soak(damage);
            int before = target.Health;
            target.Health = Math.Max(target.Floor, target.Health - damage);
            if (field != null && field.Guarded(actor, target, before, damage))          // 정인이 대신 막았다. 닿지 않은 공격이라 뒤따르는 것도 없다
            {
                log.Add(CombatLogEntry.Action(turn, actor.Def.Name, target.Def.Name, chosen.Art.Name, attempts, 0, 0, qiCost, target.Health, FormationRule.Tag(FormationRule.NameOf(TieRule.Guard))));
                return;
            }
            bool held = field != null && field.HoldOn(target);

            // 4) 명중했으면 상태이상 부여를 판정한다.
            string note = landed > 0
                ? ApplyEffects(turn, actor, target, chosen.Art, mastery, chosen.Proficiency, rng, log)
                : null;

            // ⚠ 치명은 로그에 **반드시 보여야 한다.** 안 보이면 "왜 갑자기 크게 맞았지" 가 남고,
            //   그건 설계 §1 의 반증 조건 1("차이를 체감할 수 없다")에 그대로 걸린다.
            if (crits > 0)
            {
                string mark = "[치명" + (crits > 1 ? " ×" + crits : "") + "]";
                note = string.IsNullOrEmpty(note) ? mark : mark + " " + note;
            }

            // ⚠ 막기도 같은 이유로 보여야 한다. 피해가 왜 작았는지 설명되지 않으면
            //   플레이어에게는 그냥 "약한 무공" 으로 보인다.
            if (blocks > 0)
            {
                string mark = "[막기" + (blocks > 1 ? " ×" + blocks : "") + "]";
                note = string.IsNullOrEmpty(note) ? mark : mark + " " + note;
            }

            if (warded) note = string.IsNullOrEmpty(note) ? LiveBattle.WardNote : LiveBattle.WardNote + " " + note;
            if (match != StanceMatch.Even && landed > 0)
            {
                string mark = match == StanceMatch.Strong ? "[허점]" : "[막힘]";
                note = string.IsNullOrEmpty(note) ? mark : mark + " " + note;
            }

            if (shielded) note = FormationRule.Tag(FormationRule.NameOf(FormationRole.Shield)) + (string.IsNullOrEmpty(note) ? "" : " " + note);
            if (held) note = FormationRule.Tag(FormationRule.NameOf(SetRule.HoldOn)) + (string.IsNullOrEmpty(note) ? "" : " " + note);

            if (stroke && landed > 0) note = LiveBattle.StrokeTag + (string.IsNullOrEmpty(note) ? "" : " " + note);

            // ⚠ 추가 행동도 보여야 한다. 안 보이면 "왜 두 번 맞았지" 가 남는다.
            if (extra) note = string.IsNullOrEmpty(note) ? "[속공]" : "[속공] " + note;

            log.Add(CombatLogEntry.Action(
                turn, actor.Def.Name, target.Def.Name, chosen.Art.Name,
                attempts, landed, damage, qiCost, target.Health, note));

            // 5) 맞은 쪽이 받아친다.
            if (landed > 0 && !target.IsDown) Counter(turn, target, actor, rng, log);
        }

        /// <summary>
        /// **반격** — 맞은 쪽이 확률로 되받아친다 (2026-07-31 사용자 확정).
        ///
        /// ⚠⚠ **막기 성공이 아니라 피격이 방아쇠다.** 막기·회피·반격 형태소는 전부 같은 `방어`
        ///   카테고리라 조합 규칙상 **한 무공에 둘 이상 넣을 수 없다.** 반격을 막기에 매달면
        ///   반·역·응을 넣은 무공은 막기가 기본치뿐이라 **반격이 거의 안 터진다** — 글자가 죽는다.
        ///
        /// ⚠ **행동당 1회**만 굴린다. 타격당으로 굴리면 3타 권법을 상대할 때 반격이 3배로 터져
        ///   반격 무공이 다단 상대에게만 극단적으로 강해진다 — 상성이 아니라 왜곡이다.
        ///
        /// ⚠ 기력을 쓰지 않고 턴도 잡아먹지 않는다. 대신 **위력이 절반**이고 치명·상태이상이 없다.
        ///   ⚠ 기력이 마르면 반격도 평타로 내려앉는다(`SelectArt` 가 쓸 수 있는 초식만 고른다) —
        ///     "기력 고갈 → 평타 전락" 이라는 전투의 드라마를 반격만 예외로 두지 않는다.
        /// </summary>
        private static void Counter(
            int turn, Fighter counterer, Fighter victim, IRandomSource rng, List<CombatLogEntry> log)
        {
            int rate = counterer.Def.CounterRate;
            if (rate <= 0 || !rng.Chance(Clamp(rate, 0, 100))) return;

            LearnedArt art = SelectArt(counterer);
            int mastery = counterer.Def.MasteryOf(art.Art.Discipline);
            int perHit = DamagePerHit(counterer.Def, victim.Def, art, 1, mastery);

            int damage = (int)Math.Round(perHit * CounterDamagePercent / 100.0, MidpointRounding.AwayFromZero);
            if (damage < MinDamagePerHit) damage = MinDamagePerHit;

            damage = victim.Soak(damage);
            victim.Health = Math.Max(victim.Floor, victim.Health - damage);

            log.Add(CombatLogEntry.Action(
                turn, counterer.Def.Name, victim.Def.Name, art.Art.Name,
                1, 1, damage, 0, victim.Health, "[반격]"));
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
