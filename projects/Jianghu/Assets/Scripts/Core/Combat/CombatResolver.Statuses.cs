using System;
using System.Collections.Generic;
using System.Text;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;

namespace Jianghu.Core.Combat
{
    // 상태이상 — 부여 · 진행 · 효과 조회.
    public static partial class CombatResolver
    {
        // ─────────────────────────── 상태이상 ───────────────────────────

        /// <summary>전투 중에만 존재하는 상태이상 하나.</summary>
        internal sealed class ActiveStatus
        {
            public StatusEffectKind Kind;
            public int Potency;
            public int RemainingTurns;  // 출혈 · 기력소실 · 경직 · 동상 · 화상
            public int Stacks;          // 중독 · 경직(명중 페널티 중첩) · 화상(경과 턴수)

            /// <summary>
            /// 경직 전용 — **마비 게이지.** 이게 <see cref="StaggerStacksForParalysis"/> 에 닿으면 마비가 확정 발동한다.
            ///
            /// ⚠⚠ 명중 페널티 중첩(<see cref="Stacks"/>)과 **갈라 둔 이유** (2026-07-31 측정): 비(痺)가
            ///   한 번에 두 겹을 쌓게 했더니 마비만 빨라지는 게 아니라 **명중 페널티도 즉시 −16** 이 되어
            ///   민감도 65~69% 로 지배적이 됐다. 정의서 §3-4 는 비를 *"마비 스택 +1"* 이라 적었지
            ///   *"경직 세기 2배"* 라고 하지 않았다 — 둘을 나누면 글자 뜻 그대로가 된다.
            ///   **비는 마비에 빨리 닿고, 경직의 아픔 자체는 경(硬)과 같다.**
            /// </summary>
            public int ParalysisGauge;
        }

        /// <summary>턴 시작에 걸려 있는 상태이상을 발동시킨다.</summary>
        private static void TickStatuses(int turn, Fighter f, List<CombatLogEntry> log)
        {
            for (int i = f.Statuses.Count - 1; i >= 0; i--)
            {
                ActiveStatus s = f.Statuses[i];
                bool expired = false;

                switch (s.Kind)
                {
                    case StatusEffectKind.Bleed:
                        // 지속제. 매 턴 고정 피해, 방어 무시.
                        f.Health -= s.Potency;
                        if (f.Health < 0) f.Health = 0;
                        log.Add(CombatLogEntry.StatusTick(turn, f.Def.Name, "출혈", s.Potency, 0, f.Health));
                        expired = --s.RemainingTurns <= 0;
                        break;

                    case StatusEffectKind.Poison:
                    {
                        // 스택제. 쌓일수록 아프고, 매 턴 한 겹씩 빠진다.
                        int dmg = s.Potency * s.Stacks;
                        f.Health -= dmg;
                        if (f.Health < 0) f.Health = 0;
                        log.Add(CombatLogEntry.StatusTick(turn, f.Def.Name, "중독 " + s.Stacks + "중첩", dmg, 0, f.Health));
                        expired = --s.Stacks <= 0;
                        break;
                    }

                    case StatusEffectKind.QiDrain:
                    {
                        // ⚠⚠ 이게 체감되려면 '초식을 못 쓰게 만드는' 수준이어야 한다(§5-4).
                        int before = f.Qi;
                        f.Qi -= s.Potency;
                        if (f.Qi < 0) f.Qi = 0;
                        log.Add(CombatLogEntry.StatusTick(turn, f.Def.Name, "기력소실", 0, before - f.Qi, f.Health));
                        expired = --s.RemainingTurns <= 0;
                        break;
                    }

                    case StatusEffectKind.Burn:
                    {
                        // ⚠⚠ 체증형. `Stacks` 를 **경과 턴수**로 쓴다 — 중독의 `Stacks`(중첩 수)와
                        //   이름은 같지만 의미가 다르다. 다시 걸려도 이 값은 리셋되지 않는다.
                        if (s.Stacks < MaxBurnEscalation) s.Stacks++;
                        int burn = s.Potency * s.Stacks;
                        f.Health -= burn;
                        if (f.Health < 0) f.Health = 0;
                        log.Add(CombatLogEntry.StatusTick(turn, f.Def.Name, "화상 " + s.Stacks + "단계", burn, 0, f.Health));
                        expired = --s.RemainingTurns <= 0;
                        break;
                    }

                    case StatusEffectKind.Frostbite:
                        // 발동 효과가 없다. 피해 계산에서 증폭으로 작용한다(`VulnerabilityPercent`).
                        expired = --s.RemainingTurns <= 0;
                        break;

                    case StatusEffectKind.Stagger:
                        // 발동 효과가 없다. 명중 판정에서 깎인다.
                        expired = --s.RemainingTurns <= 0;
                        break;

                    case StatusEffectKind.Paralysis:
                        // 마비는 Fighter.ParalyzeTurns 로 따로 관리한다.
                        expired = true;
                        break;
                }

                if (expired) f.Statuses.RemoveAt(i);
                if (f.IsDown) return;
            }
        }

        /// <summary>경직으로 인한 명중 감소량.</summary>
        private static int StaggerPenalty(Fighter f)
        {
            ActiveStatus s = f.Find(StatusEffectKind.Stagger);
            return s == null ? 0 : s.Potency * s.Stacks;
        }

        /// <summary>동상(취약)으로 이 사람이 **더 받는** 피해 비율(%). 안 걸렸으면 0.</summary>
        private static int VulnerabilityPercent(Fighter f)
        {
            return f.Find(StatusEffectKind.Frostbite) == null ? 0 : FrostbiteVulnerabilityPercent;
        }

        /// <summary>명중한 초식의 상태이상 부여를 판정한다. 로그에 붙일 설명을 돌려준다.</summary>
        private static string ApplyArtEffects(
            int turn, Fighter actor, Fighter target, MartialArt art, int mastery, int artProficiency,
            IRandomSource rng, List<CombatLogEntry> log)
        {
            // ⚠⚠ **절대경지 면(免) — 모든 상태이상 면역** (2026-08-02 신설).
            //   여기가 **두 경로가 갈라지기 전**이라는 것이 요점이다. 아래에서 형태소 유도 경로
            //   (`ApplyMorphemeStatus`)와 레거시 경로(`art.Effects`)로 나뉘는데, 한쪽만 막으면
            //   **레거시 36종이 거는 상태이상에는 면역이 뚫린다.** `verify` 가 잡은 구멍이다.
            // ⚠ **부여 단계에서 막는다.** 이미 걸린 것을 지우는 것이 아니라 안 걸리게 하는 것이
            //   "면역" 이다 — 지속피해 틱(`TickStatuses`)을 건드리지 않는 이유가 이것이다.
            if (target.Def.IsStatusImmune) return null;

            // 비도 숙달 → 상태이상이 더 잘 걸린다.
            int chanceBonus = DisciplineCurve.StatusChanceBonus(art.Discipline, mastery);

            // ⚠⚠ 2026-07-31 — 상태이상 축 연결. 그전까지 형태소 7자(독·혈·비·염·빙·탈·경)는
            //   사전에 값이 있는데 엔진에 **도달할 경로 자체가 없었다** — 카탈로그 138종은
            //   `StatusApplication` 을 하나도 넘기지 않으므로 `art.Effects` 가 항상 비어 있었다.
            //   측정에서 7자 전부 **45~46%**, 즉 무의미(47~53%)보다도 **낮게** 나온 이유가 이것이다.
            //   기력은 글자 수로 매겨지는데 얻는 것이 0 이었으니 **넣으면 손해인 글자**였다.
            if (art.IsMorphemeDerived)
            {
                // 극한경지 왕(王) — 모든 상태이상 부여확률 +15%p. 여기가 그 축이 붙는 유일한 자리다.
                chanceBonus += (int)Math.Round(actor.Def.Gift.Lift(art.Delta.StatusApplyBonus), MidpointRounding.AwayFromZero);

                // 비도 숙달 → 상태이상이 더 **세게** 걸린다 (2026-08-05 신설).
                // ⚠ 확률 축은 이미 90%(상한 100)로 포화라 크기를 못 준다. **가산**이다 —
                //   경위는 `DisciplineCurve.StatusPotencyBonus` 주석.
                // ⚠⚠ 2026-08-08 — 이 축의 구동자가 **유형 숙련도 → 무공 숙련도**로 바뀌었다.
                //   비도가 후반에만 시들던 원인이 여기였다. 같은 주석에 전문이 있다.
                //   ⚠ 위 확률 축(`chanceBonus`)은 여전히 `mastery`(유형 숙련도)를 탄다. 둘은 다른 축이다.
                int potencyBonus = DisciplineCurve.StatusPotencyBonus(art.Discipline, artProficiency);
                return ApplyMorphemeStatus(turn, actor.Def.Gift, target, art, chanceBonus, potencyBonus, rng, log);
            }

            if (art.Effects.Count == 0) return null;

            StringBuilder note = null;
            for (int i = 0; i < art.Effects.Count; i++)
            {
                StatusApplication app = art.Effects[i];
                int chance = Clamp(app.ChancePercent + chanceBonus, 0, 100);
                if (!rng.Chance(chance)) continue;

                string applied = Apply(turn, target, app.Kind, app.Potency, app.DurationTurns, 1, log);
                if (applied == null) continue;

                if (note == null) note = new StringBuilder();
                else note.Append(' ');
                note.Append('[').Append(applied).Append(']');
            }

            return note?.ToString();
        }

        /// <summary>
        /// **형태소에서 상태이상을 유도해 부여한다.** 형태소 체계의 마지막 미연결 축이었다(2026-07-31).
        ///
        /// ⚠⚠ 무공 하나가 거는 상태이상은 **최대 1종**이다. 손으로 정한 제약이 아니라
        ///   조합 규칙 §2-2 의 *"카테고리당 1자"* 에서 자동으로 나오는 성질이다 —
        ///   그래서 여기서 델타를 위에서부터 훑어 **처음 걸리는 하나**로 끝낸다.
        ///
        /// ⚠ 세기·지속은 델타에 없다. 정의서 §3-4 가 확률만 적었기 때문이며,
        ///   그래서 상수(<see cref="BleedPotency"/> 등)로 둔다 — **무공별로 다르지 않다.**
        ///   달라지는 것은 "무엇이 걸리는가" 뿐이고, 그게 일곱 글자를 가르는 축이다.
        ///
        /// ⚠⚠ 2026-08-05 — `potencyBonus`(%) 가 생겼다. **여전히 무공별로 다르지 않다** —
        ///   무공이 아니라 **사람의 유형 숙달**이 정하는 값이다(비도만 0 이 아니다).
        ///   위 문단의 원칙은 그대로다.
        /// </summary>
        private static string ApplyMorphemeStatus(
            int turn, InnateGift gift, Fighter target, MartialArt art, int chanceBonus, int potencyBonus,
            IRandomSource rng, List<CombatLogEntry> log)
        {
            ArtStatDelta d = art.Delta;

            StatusEffectKind kind;
            double points;
            int potency;
            int duration;
            int stackGain = 1;

            if (d.PoisonChance > 0)
            {
                kind = StatusEffectKind.Poison; points = d.PoisonChance;
                potency = PoisonPotencyPerStack; duration = 1;   // 스택제 — 지속 개념이 없다
            }
            else if (d.BleedChance > 0)
            {
                kind = StatusEffectKind.Bleed; points = d.BleedChance;
                potency = BleedPotency; duration = BleedTurns;
            }
            else if (d.BurnChance > 0)
            {
                kind = StatusEffectKind.Burn; points = d.BurnChance;
                potency = BurnPotency; duration = BurnTurns;
            }
            else if (d.FrostbiteChance > 0)
            {
                kind = StatusEffectKind.Frostbite; points = d.FrostbiteChance;
                potency = 0; duration = FrostbiteTurns;          // 스스로는 피해를 주지 않는다
            }
            else if (d.QiDrainChance > 0)
            {
                kind = StatusEffectKind.QiDrain; points = d.QiDrainChance;
                potency = QiDrainPotency; duration = QiDrainTurns;
            }
            else if (d.StaggerChance > 0)
            {
                kind = StatusEffectKind.Stagger; points = d.StaggerChance;
                potency = StaggerPotency; duration = StaggerTurns;
            }
            else if (d.ParalysisStack > 0)
            {
                // ⚠⚠ 비(痺). 유일하게 확률이 아니라 스택으로 적힌 글자다 —
                //   확률은 경(硬)과 같게 두고(그래서 `points` 를 형태소 1자분으로 환산),
                //   **한 번에 두 겹을 쌓아** 2회 성공에 마비에 닿는다. 경은 3회다.
                kind = StatusEffectKind.Stagger;
                points = d.ParalysisStack * StatusPointsPerMorpheme;
                potency = StaggerPotency; duration = StaggerTurns;
                stackGain = ParalysisMorphemeStaggerGain;
            }
            else
            {
                return null;   // 상태이상 형태소가 없는 무공. 대다수가 여기로 빠진다
            }

            // ⚠⚠ **상태이상 저항**(극한경지 성 聖, −30%p)을 여기서 뺀다 — 2026-08-02 연결.
            //   그전까지 `Delta.StatusResist` 를 아무도 읽지 않아 성(聖)의 세 축 중 저항만 죽어 있었다.
            // ⚠ 곱셈(*"저항 30% 만큼 확률을 줄인다"*)이 아니라 **뺄셈**이다. 정의서 §1-1 이 이 축의
            //   단위를 `%p` 로 적었고, 부여확률 자체가 `기본 30 + 형태소 10 + …` 인 덧셈 축이라
            //   같은 단위로 맞춰야 이름이 뜻하는 대로 읽힌다(곱셈 누적 금지 — HANDOFF §5).
            int chance = Clamp(
                BaseStatusChance + (int)Math.Round(gift.Lift(points), MidpointRounding.AwayFromZero) + chanceBonus
                - target.Def.StatusResistPercent, 0, 100);
            if (!rng.Chance(chance)) return null;

            // 비도 숙달 — 세기를 키운다 (2026-08-05). **가산이다. 곱이 아니다.**
            //
            // ⚠⚠ 처음에 `세기 × 1.4` 로 만들었다가 되돌렸다(사용자 확정 · `verify` 지적).
            //   HANDOFF §5 의 *"숙련·성향 배율을 곱하지 않는다"* 에 배수판이 정면으로 걸렸다 —
            //   숙련도에 정비례해 스케일하는 곱이었기 때문이다. 경위는
            //   `DisciplineCurve.StatusPotencyBonus` 주석.
            //   → 가산으로 바꾸면 **직접가산형 축들과 같은 모양**이 된다(검 명중 · 창 선공 · 창 속도 ·
            //     비도 확률). ⚠ 권·도는 여전히 비율 곱셈형이라 *"유형 숙달에 곱이 없다"* 는 말은
            //     사실이 아니다 — 상세는 `DisciplineCurve.StatusPotencyBonus` 주석.
            //
            // ⚠ 동상은 potency 가 0 이다(스스로는 피해를 주지 않는다). 거기에 더하면 **없던 피해가
            //   생겨** 동상의 정의가 바뀌므로 `potency > 0` 조건으로 막는다 — 한계는 위 주석 그대로.
            if (potencyBonus > 0 && potency > 0) potency += potencyBonus;

            string applied = Apply(turn, target, kind, potency, duration, stackGain, log);
            return applied == null ? null : "[" + applied + "]";
        }

        /// <summary>
        /// 상태이상 형태소 **1자가 주는 부여확률(%p)**. 정의서 §3-4 가 일곱 글자에 똑같이 적어 둔 값이다.
        /// ⚠ 비(痺)만 확률이 아니라 스택으로 적혀 있어, 그 스택을 이 값으로 환산해 확률을 맞춘다.
        /// </summary>
        private const int StatusPointsPerMorpheme = 10;

        /// <summary>상태이상 하나를 실제로 건다. 걸리지 않았으면 null.</summary>
        private static string Apply(
            int turn, Fighter target, StatusEffectKind kind, int potency, int durationTurns, int stackGain,
            List<CombatLogEntry> log)
        {
            switch (kind)
            {
                case StatusEffectKind.Bleed:
                case StatusEffectKind.QiDrain:
                case StatusEffectKind.Frostbite:
                {
                    // 지속제 — 중첩하지 않고 지속만 갱신한다.
                    // ⚠ 동상도 여기다. 세기가 0 이고 지속만 의미를 갖는다(효과는 피해 계산 쪽에 있다).
                    ActiveStatus s = target.Find(kind);
                    if (s == null)
                    {
                        target.Statuses.Add(new ActiveStatus
                        {
                            Kind = kind,
                            Potency = potency,
                            RemainingTurns = durationTurns,
                        });
                    }
                    else
                    {
                        s.Potency = potency;
                        s.RemainingTurns = durationTurns;
                    }
                    return StatusApplication.NameOf(kind);
                }

                case StatusEffectKind.Burn:
                {
                    // ⚠⚠ 체증형이고 **갱신되지 않는다.** 이미 타고 있으면 이번 부여는 버린다 —
                    //   갱신을 허용하면 상시 유지되어 지배적 형태소가 된다(상수 주석 참조).
                    if (target.Find(StatusEffectKind.Burn) != null) return null;

                    target.Statuses.Add(new ActiveStatus
                    {
                        Kind = StatusEffectKind.Burn,
                        Potency = potency,
                        RemainingTurns = durationTurns,
                        Stacks = 0,   // 경과 턴수. 매 턴 오르며 그게 곧 피해 배수다
                    });
                    return "화상";
                }

                case StatusEffectKind.Poison:
                {
                    // 스택제 — 지속 개념이 없고 중첩만 쌓인다.
                    ActiveStatus s = target.Find(StatusEffectKind.Poison);
                    if (s == null)
                    {
                        target.Statuses.Add(new ActiveStatus
                        {
                            Kind = StatusEffectKind.Poison,
                            Potency = potency,
                            Stacks = 1,
                        });
                        return "중독 1중첩";
                    }
                    if (s.Stacks >= MaxPoisonStacks) return null;   // 이미 최대
                    s.Stacks++;
                    s.Potency = potency;
                    return "중독 " + s.Stacks + "중첩";
                }

                case StatusEffectKind.Stagger:
                {
                    // ⚠⚠ 게이팅의 핵심. 확률은 '경직이 걸리는가'에만 개입하고
                    //     '마비가 터지는가'에는 개입하지 않는다.
                    if (target.StaggerLockTurns > 0) return null;   // 마비 직후엔 다시 못 쌓는다

                    ActiveStatus s = target.Find(StatusEffectKind.Stagger);
                    if (s == null)
                    {
                        s = new ActiveStatus
                        {
                            Kind = StatusEffectKind.Stagger,
                            Potency = potency,
                            RemainingTurns = durationTurns,
                            Stacks = 0,
                        };
                        target.Statuses.Add(s);
                    }
                    s.Potency = potency;
                    s.RemainingTurns = durationTurns;

                    // ⚠ 명중 페널티는 언제나 한 겹씩. 비(痺)가 더 쌓는 것은 **마비 게이지뿐**이다.
                    s.Stacks++;
                    s.ParalysisGauge += stackGain;

                    if (s.ParalysisGauge >= StaggerStacksForParalysis)
                    {
                        // 확정 발동. 경직은 전부 소멸하고, 한동안 다시 쌓을 수 없다.
                        target.Statuses.Remove(s);
                        target.ParalyzeTurns = ParalysisTurns;
                        target.StaggerLockTurns = StaggerLockAfterParalysis + ParalysisTurns;
                        log.Add(CombatLogEntry.StatusTick(turn, target.Def.Name,
                            ParalysisOnset, 0, 0, target.Health));
                        return "마비 유발";
                    }
                    return "경직 " + s.Stacks + "중첩";
                }

                case StatusEffectKind.Paralysis:
                    // ⚠ 무공이 마비를 직접 거는 것은 설계상 쓰지 않는다(확률형 행동불가는 조사에서
                    //   가장 일관되게 실패한 항목이다). 그래도 데이터가 들어오면 동작은 하게 둔다.
                    target.ParalyzeTurns = ParalysisTurns;
                    return "마비";

                default:
                    return null;
            }
        }
    }
}
