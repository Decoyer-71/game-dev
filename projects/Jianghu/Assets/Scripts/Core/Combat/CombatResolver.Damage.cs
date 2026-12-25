using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;

namespace Jianghu.Core.Combat
{
    // 초식 선택 · 피해 · 기력 공식.
    public static partial class CombatResolver
    {
        // ─────────────────────────── 행동 선택·피해 ───────────────────────────

        /// <summary>
        /// **범위 대가 배수** — <see cref="ArtStatDelta.AttackPercent"/> 를 곱할 수 있는 배수로 바꾼다.
        /// 대가가 없으면 1.0 이고, 100% 를 넘게 깎이면 0 에서 멈춘다(음수 피해가 생기면 안 된다).
        ///
        /// ⚠⚠ **피해 계산과 무공 선택이 이 함수 하나를 함께 쓴다.** 따로 지으면 갈라진다 —
        ///   실제로 이 축을 넣은 첫 판에서 갈라졌고 `verify` 가 잡았다.
        /// ⚠ **직격 피해에만 걸린다.** 지속 피해(출혈·중독·화상)는 <see cref="TickStatuses"/> 에서
        ///   상수로 나가므로 이 배수를 받지 않는다 — 그래서 *"총 피해가 T배"* 가 아니라
        ///   **"직격 피해가 T배"** 다. 상태이상을 문 범위 무공이 그만큼 유리해진다(실측 확인).
        /// </summary>
        private static double ScopePowerFactor(MartialArt art)
        {
            if (!art.IsMorphemeDerived || art.Delta.AttackPercent == 0) return 1.0;

            double percent = 100.0 + art.Delta.AttackPercent;
            return percent < 0 ? 0 : percent / 100.0;
        }

        /// <summary>
        /// 이번 행동에 낼 초식 — **장착한 공격 무공**, 못 내면 평타. 난수를 쓰지 않는다.
        /// </summary>
        /// <param name="free">
        /// 기력을 쓰지 않는 행동인가(쌍雙의 두 번째). ⚠⚠ 참이면 **기력 게이트를 건너뛴다** —
        /// 비용을 안 내는 행동이 잔고를 이유로 평타로 내려앉으면 규칙이 반쪽이 된다.
        /// </param>
        private static LearnedArt SelectArt(Fighter actor, bool free = false)
        {
            // ⚠⚠ **여기엔 "고르는" 일이 없다** (2026-09-10 · 정의서 §0-1 장착 규정).
            //   전투에 나가는 공격 무공은 **플레이어가 전투 전에 정한 하나**뿐이다.
            //   남은 판단은 *"그것을 지금 낼 기력이 있는가"* 하나이고, 없으면 맨손으로 내려앉는다.
            //
            // ⚠⚠ **그전에는 여기에 점수식이 있었고, 그 주석은 거짓말이었다.**
            //   *"지금 쓸 수 있는 초식 중 기대 피해가 가장 큰 것을 고른다"* 고 적혀 있었지만
            //   `ArtPower` 는 **공격축 하나만** 봤다 — 명중·속도·치명·상태이상·방어가 전부 빠져 있었다.
            //   실측(2026-08-23, 4대4 10성 500판): 공격이 더 센 `중혈창`을 3,477회 전부 골랐는데
            //   승률은 **47.0% → 42.2%** 로 떨어졌다. `환몽자혈`의 명중 +10%p 와 속도 +1 을 잃어서다.
            //   ⛔ 그리고 범위 무공은 **4,510회 중 0회** 골랐다 — 대상 수를 곱하는 곳이 없어
            //     같은 짝의 비범위보다 점수가 구조적으로 항상 낮았다.
            //   → **둘 다 "엔진이 고른다"는 전제 위의 결함이었고, 그 전제가 틀렸다.** 점수식을 고치는
            //     대신 없앴다. 경위는 `concepts/select-art-multi-candidate.md`(판정: 1·3 기각).
            //
            // ⚠ 그전 결함 기록도 남긴다 — 2026-08-05 에는 이 자리가 `BasePower × …` 였는데
            //   형태소 무공은 `BasePower` 가 0 이라 **모든 후보의 점수가 0**, 비교가 엄격 부등호라
            //   **맨 처음 배운 것만 평생** 나갔다. 그 결함은 이제 **도달 불가**다(후보가 하나뿐이다).
            //   구조적 보장은 `LoadoutTests.공격_무공을_둘_넘기면_거부한다` 가 지킨다.
            //
            // ⚠ `IsSupport()` 로 거르지 않는다 — <see cref="Loadout.Attack"/> 슬롯에는 정의상
            //   공격 무공만 들어간다(`Discipline.KindOf()`). 거를 것이 없다.
            LearnedArt equipped = actor.Def.Loadout.Attack;
            if (equipped == null) return BasicStrike;      // 공격 슬롯이 비었다 — 게임 초반의 정상 상태

            // ⚠ 숙달로 깎인 실제 소모량으로 판단해야 한다. 권 숙달자는 남들이 못 쓰는 상황에서도 초식을 낸다.
            int mastery = actor.Def.MasteryOf(equipped.Art.Discipline);
            if (!free && EffectiveQiCost(equipped.Art, mastery, actor.Def) > actor.Qi) return BasicStrike;

            return equipped;
        }

        /// <summary>
        /// **무공이 위력에 더하는 몫.** 어느 초식을 낼지(<see cref="SelectArt"/>)와 얼마나 아픈지
        /// (<see cref="DamagePerHit"/>)가 **반드시 같은 식을 쓰도록** 여기 하나로 둔다.
        ///
        /// ⚠⚠ **갈라져 있던 동안 선택 쪽이 통째로 고장 나 있었다** (2026-08-05 발견).
        ///   피해는 `Delta.Attack` 을 읽는데 선택은 `BasePower` 를 읽었고, 형태소 무공은 후자가 0 이다.
        ///   **한 값을 두 곳에서 따로 계산하면 언젠가 갈라진다** — 그래서 함수로 묶는다.
        ///
        /// 규칙 셋이 여기 모여 있다(근거는 <see cref="DamagePerHit"/> 안의 주석):
        ///   ⓐ 형태소 무공은 `Delta.Attack`, 레거시는 `BasePower` — **같은 자리에 들어가지만 스케일이 다르다**
        ///   ⓑ **이득은 배율 안, 대가(음수 공격)는 배율 밖** (§4-6-8)
        ///   ⓒ **맨손보다 약해질 수 없다** — 하한 0 (§1-3-e)
        /// </summary>
        private static double ArtPower(LearnedArt art) => ArtPower(art.Art, art.PowerMultiplier);

        /// <summary>그 배율에서 무공이 공격에 보태는 몫. 화면도 이 식을 읽는다 — 따로 적으면 어긋난다.</summary>
        public static double ArtPower(MartialArt art, double multiplier)
        {
            double basePower = art.IsMorphemeDerived ? art.Delta.Attack : art.BasePower;
            double penalty = art.IsMorphemeDerived ? art.Delta.AttackPenalty : 0;
            double power = (basePower - penalty) * multiplier + penalty;
            return power < 0 ? 0 : power;
        }

        /// <summary>
        /// 턴 시작 회복 — 기력을 되돌린다.
        ///
        /// ⚠⚠ **이것이 없으면 전투가 성립하지 않는다** (2026-07-30 실측). 기력이 영영 안 돌아오면
        ///   4자 무공(당시 기력 16 · 상수 4) 기준 3턴 만에 고갈되고, 그 뒤로는 평타(피해 1)만 나가
        ///   체력 100 을 50턴 안에 못 깎는다. 실제로 **전원 무승부 · 승률 0** 이 나왔다.
        ///   ⚠ 현재 상수는 3 이라 4자 무공은 **12** 다. 위 수치를 현재 값으로 읽지 말 것.
        ///
        /// **기력 고갈 → 평타 전락은 살려 두되 영구적이지 않게 하는 것**이 이 단계의 목적이다.
        /// 그 드라마가 현재 전투의 핵심이고(HANDOFF §3-2), 회복 속도가 그 빈도를 정한다.
        /// 설계안 §5-3 의 **평타 전락률**(목표 10~30%)이 이 값의 적정성을 판정한다.
        ///
        /// ⚠ 회복량은 정의서 §1-1 의 **기력회복속도 2** 가 기준이며, 내공 형태소(음 +2 · 합 +0.5 ·
        ///   수 +1 · 선 +3)가 더한다. ⚠ 전부 미검증 초기값이다.
        /// ⚠ 체력 회복은 아직 없다 — 회복 형태소를 넣을 때 같은 자리에 붙인다(2026-07-30 설계).
        /// </summary>
        private static void Regenerate(Fighter f)
        {
            if (f.IsDown) return;

            int max = f.Def.EffectiveMaxQi;
            if (f.Qi >= max) return;

            f.Qi += f.Def.QiRegenPerTurn;
            if (f.Qi > max) f.Qi = max;
        }

        /// <summary>
        /// 한 번의 타격 피해.
        ///
        /// 총 위력을 먼저 구한 뒤 타격 횟수로 나눈다. 그래서 다단 초식(권법)은
        /// **방어력에 상대적으로 약하고 분산이 낮다** — 잽을 여러 번 넣는 감각이다.
        /// 반대로 단타 초식(도법)은 방어를 한 번만 통과하는 대신 빗나가면 그 턴이 통째로 날아간다.
        /// </summary>
        private static int DamagePerHit(Combatant actor, Combatant target, LearnedArt art, int attempts, int mastery)
        {
            // ⚠⚠ 2026-07-30 — 위력의 출처가 바뀌었다. 손으로 박은 `BasePower` 가 아니라
            //   **무공명을 분해해 얻은 형태소 공격 합**(`Delta.Attack`)을 쓴다.
            //   공식의 모양은 그대로다 — 정의서 §1-3 의 `캐릭터 공격 + (형태소 공격 합 × 성향 배율)` 과
            //   이미 같은 꼴이었고, 곱할 대상만 교체됐다.
            //
            // ⚠ 레거시 36종(`MartialArtCatalog`)은 아직 손으로 박은 수치를 쓰므로 갈라서 읽는다.
            //   카탈로그가 138종으로 교체되면 이 분기는 사라진다.
            //
            // ⚠⚠ **스케일이 완전히 다르다.** 레거시는 `BasePower` 22~28 인데 형태소 공격 합은 최대 5 다.
            //   그래서 캐릭터 기본 능력치도 정의서 §1-1(공격 1)로 맞춰야 하며,
            //   **2026-07-30 이전의 승률표 측정값은 전부 무의미하다**(HANDOFF §5-2).
            // ⚠⚠ 2026-08-05 — 이 계산은 <see cref="ArtPower"/> 로 옮겼다. **선택(`SelectArt`)과
            //   피해가 같은 식을 쓰게 하려는 것**이며, 갈라져 있던 동안 선택 쪽이 통째로 고장 나
            //   있었다(아래 `SelectArt` 주석). 아래 주석들은 그 식의 근거로 여기 남긴다.

            // ⚠⚠ **공격 페널티는 배율 밖에 둔다** (2026-08-05 · HANDOFF §4-6-6/§4-6-8).
            //   ~~`artPower = basePower * PowerMultiplier`~~ 였다.
            //
            //   문제 — **배율을 타는 축과 안 타는 축이 갈려 있었다.** 공격은 여기서 배율을 타는데
            //   명중은 `Clamp(65 + 명중 − 회피, …)` 라 경지와 **완전히 무관**하고, 상태이상도 상수다.
            //   그래서 *"명중을 사고 공격을 파는"* 기만(幻詭)은 **이득은 고정인데 대가만 자라서**
            //   3성 60.5 → 10성 51.7 로 혼자 시들었다. 대조군 유변(柔變)은 이득이 똑같이 명중 +2 인데
            //   대가가 속도(배율 밖)라 52.2 → 50.7 로 거의 평평했다 — **원인이 축의 위치임이 확정된다.**
            //
            //   → **이득은 배율 안, 대가는 배율 밖.** 그러면 대가의 크기가 경지와 무관해진다.
            //
            // ⚠ 왜 사전 수정이 아니라 여기인가 — 대가를 배율 안 타는 축으로 옮기는 안(치명률·회피)을
            //   먼저 쟀는데, **치명배율(야·암·한)과 정면 충돌**했다. 두 축을 함께 가진 무공이 **18종**이고
            //   그건 우연이 아니라 살문·시마궁 같은 문파의 *"어둡고 기만적인"* 정체성 배정이다.
            //   사전으로는 풀 수 없어 공식으로 옮겼다.
            //
            // ⚠ 파급 — 범위 형태소(다 −1 · 군 −2 · 전 −3)도 음수 공격이라 함께 배율에서 빠진다.
            //   지금 죽어 있는 범위 무공이 후반에 덜 나빠진다. 의도한 방향이지만 측정으로 확인할 것.
            double artPower = actor.Gift.Lift(ArtPower(art));

            // ⚠⚠ **무공은 아무리 대가가 커도 맨손보다 약해질 수 없다** (2026-08-02 신설 · 사용자 확정).
            //   그전까지 공격 합이 음수인 무공이 **7종** 있었고(궤암포독·궤암척혈·환한투독·궤야척혈·
            //   황야환투 −0.25 · 환벌혈군 −0.75 · 궤격비전 −2.75), 이 식이 `Stats.Attack + artPower` 라
            //   **수련할수록(PowerMultiplier ↑) 총 위력이 줄었다.**
            //   ⛔ 실측: 궤격비전을 3성 상대에게 붙이면 **1성 78.0% → 10성 1.2%** 다. 설계안 §1-E 의
            //     *"수련해도 세지지 않는 무공"* 보다 나쁘다 — **수련이 전투력을 파괴한다.**
            //
            //   원인은 기만(幻·詭 공격 −0.75)과 범위(다 −1 · 군 −2 · 전 −3)다.
            //   ⚠⚠ HANDOFF §4-2-a 는 *"공격을 파는 유일한 글자가 기만인데 공격방식 최소가 던지기(+0.5)라
            //     0 아래로 안 내려간다"* 며 이 문제를 닫았다고 적어 뒀는데, **−0.75 + 0.5 = −0.25** 이고
            //     **범위 형태소를 아예 빠뜨렸다.** 산수 실수가 아니라 원인 분석이 불완전했던 것이다.
            //
            //   ⚠ 대가 — 하한에 걸리는 조합에서는 기만의 *"공격 −0.75"* 가 실제로 실현되지 않는다.
            //     그래도 사전 값 수정으로는 범위 무공(−2.75)을 못 닫으므로 이쪽을 택했다(정의서 §1-3-e).
            //   ⚠ 하한 처리도 <see cref="ArtPower"/> 안으로 들어갔다.
            double totalPower = (actor.Stats.Attack + artPower) * (100 + actor.PowerBonusPercent) / 100.0;

            // ⚠⚠ **범위 대가 — 총 위력에 곱한다** (2026-08-09 신설).
            //   ⓐ **`artPower` 안이 아니라 밖에서** 곱하는 것이 요점이다. 옛 감산 방식은 형태소 공격 합에만
            //     들어가서 **캐릭터 공격(만렙 8)을 건드리지 못했고**, `ArtPower` 의 0 클램프에 걸리면
            //     아예 무료가 됐다. 그래서 공격 합 −2.75(카탈로그 최저)인 `궤격비전` 이 4대4에서 99.5% 였다.
            //   ⓑ **성향·경지 배율보다 바깥이다.** 안쪽이면 수련이 대가를 갉아먹어 경지가 오를수록
            //     범위가 유리해진다 — §4-6-6 에서 기만 형태소가 겪은 것과 같은 병이다.
            //   ⚠ 곱하는 값은 `MorphemeDictionary.ScopeDamageBudget ÷ 대상 수` 로 유도된다. 근거는 그 자리.
            //   ⚠ 이 축은 지금 범위 형태소만 쓴다. 다른 글자가 쓰기 시작하면 합산(%p)이 되므로
            //     그때 상한을 다시 봐야 한다 — 지금은 카테고리당 1자 규칙이 겹침을 막는다.
            totalPower = totalPower * ScopePowerFactor(art.Art);
            if (actor.Loadout.SetWith(art.Art) != null) totalPower = totalPower * (100 + ElementSet.PowerPercent) / 100.0;      // 자연 속성의 합일
            if (actor.Gift.Power != 0) totalPower = totalPower * (100 + actor.Gift.Power) / 100.0;

            // ⚠ 실험(2026-08-02): 쌍(雙) 2회 행동에 위력 −50% — 되돌리거나 확정할 것
            if (actor.ActsTwice) totalPower = totalPower * DoubleActionPowerPercent / 100.0;

            // 도 숙달 → 방어 관통. 위력을 올리는 게 아니라 상대 방어를 무시한다 —
            // 그래서 단단한 상대에게만 강하고, 물렁한 상대에겐 이점이 거의 없다.
            // ⚠ 2026-07-31 — `Stats.Defense` 가 아니라 **무공이 더한 방어**를 읽는다.
            //   방어 형태소가 엔진에 닿는 유일한 경로다(`Combatant.EffectiveDefense`).
            // ⚠⚠ **방어무시 형태소**(극한경지 마 魔, 25%)를 여기 합류시킨다 — 2026-08-02 연결.
            //   그전까지 `Delta.DefenseIgnore` 를 아무도 읽지 않아 마(魔)의 두 축 중 방어무시만
            //   죽어 있었다(공격 +2.5 는 살아 있어 부분 손실). 인계문서 §3-2 의 미연결 축이다.
            //
            // ⚠ 도(刀) 숙달의 관통과 **같은 자리에서 더한다.** 둘 다 *"상대 방어를 무시한다"* 는
            //   같은 뜻이고, 따로 곱하면 곱셈 누적이 새로 생긴다(HANDOFF §5 금지).
            // ⚠⚠ 상한 100 — 방어를 100% 무시하면 **더 무시할 것이 없다.** 도 숙달 100 에 마 25 를
            //   더해 125 가 되면 방어가 음수로 뒤집혀 *"피해 증폭"* 이라는 다른 효과가 된다.
            //   이것이 2026-07-31 에 실제로 밟은 실패다(방어관통 160% — CLAUDE.md §5-C).
            int penetration = Clamp(
                DisciplineCurve.DefensePenetrationPercent(art.Art.Discipline, mastery)
                + (int)Math.Round(actor.Gift.Lift(art.Art.Delta.DefenseIgnore), MidpointRounding.AwayFromZero) + actor.Gift.Pierce, 0, 100);
            double effectiveDefense = target.EffectiveDefense * (100 - penetration) / 100.0;

            // ⚠⚠ 2026-07-31 — **뺄셈에서 비율 경감으로 바꿨다** (사용자 확정).
            //   뺄셈은 이 스케일에서 어떤 형태로도 지배적이었다 — 무공 방어를 처음 이었을 때
            //   방(防) 형태소 하나로 **승률 100%** 가 나왔다. 타격이 7~8 인데 형태소 방어 +2 에
            //   숙련 배율까지 곱하면 −4.3, 상대 공격의 절반이 통째로 지워졌기 때문이다.
            //   ⚠ 1:1 전투에서 *"받는 피해 −X%"* 는 *"주는 피해 +X%"* 보다 값이 크다 —
            //     내 수명은 늘리고 상대 수명은 그대로다. 두 축을 같은 크기로 넣으면 안 된다.
            double afterDefense = totalPower * 100.0 / (100.0 + effectiveDefense * DefenseScale);

            // ⚠⚠ **상성**(정의서 §4) — 2026-08-02 신설. 그전까지 파서가 만든 상성이 팩토리에서
            //   버려져 **엔진에 한 번도 닿은 적이 없었다**(`MartialArt.CounterTargets` 주석 참조).
            //
            //   공격 쪽은 **지금 쓰는 초식**의 상성만 센다 — 상성은 그 초식의 성질이고,
            //   `Delta.Attack` 이 활성 무공에서만 오는 것과 같은 취급이다.
            //   방어 쪽은 **익힌 무공 전부**를 합산한다(`Combatant.CounterCountAgainst`) —
            //   *"받는 피해 −5%"* 는 어느 초식을 쓰는 중인지와 무관한 상시 성질이기 때문이다.
            //
            // ⚠⚠ **덧셈으로 합친다.** `(1 + 0.10a) × (1 − 0.05d)` 로 곱하지 않는다 —
            //   HANDOFF §5 와 정의서가 *"곱셈 누적을 새로 만들지 말 것"* 을 반복해서 못박았고
            //   (유형 숙달 × 성향이 후반을 독식한 실패), 상성은 그 규칙의 예외가 될 이유가 없다.
            //
            // ⚠ 하한 0 — 상성 배수가 음수가 되면 *"때릴수록 상대가 회복한다"* 는 뜻이 되어
            //   개념적으로 존재할 수 없다. 지금 사전으로는 방어 상성이 20 을 넘을 수 없어
            //   실제로는 도달하지 않지만, 절대경지 4번(*"모든 분류에 상성"*)이 붙으면
            //   경로가 생기므로 미리 막는다.
            // ⚠⚠ **절대경지 통(統) — 모든 분류에 상성 +1, 상대 상성 무효** (2026-08-02 신설 · 2차 조정).
            //   **양방향이다.** 공격할 때 +1 을 얻고, **피격당할 때 상대의 상성을 0** 으로
            //   만든다. 한쪽만 걸면 *"상대 상성 무효"* 라는 이름의 절반이 실현되지 않는다 —
            //   `verify` 가 잡은 지점이다(§5-C 대원칙: 이름과 성능이 일치해야 한다).
            // ⚠ 양쪽이 다 보유하면 서로 무효화되어 **대칭**이 된다.
            //   순서가 중요하다 — **"상대 상성 무효" 를 먼저 본다.** 그래야 양쪽이 다 보유했을 때
            //   둘 다 0 이 되어 대칭이 된다. 반대로 짜면 서로 +2 를 얻어 **둘 다 강해지는** 꼴이 된다.
            // ⚠⚠ **통(統)의 +2 는 상대가 무학분류를 가질 때만 붙는다** (2026-08-02 2차 · 사용자 확정).
            //   처음엔 *"'모든 분류에' 이므로 과녁을 가리지 않는다"* 며 무소속 상대에게도 붙였는데,
            //   실측 **+31.8%p 무조건**이 나왔다. 과녁이 없어도 붙으면 그건 상성이 아니라
            //   **그냥 주는 피해 +20%** 다 — 상성은 정의상 *"무엇에 강한가"* 이기 때문이다(§3-10-a).
            //   ⚠ 이것은 **정의서 §5-3-a 를 다시 연 변경**이다. 그 문서의 배선표가 *"공격 시 분류 무관 +2"*
            //     라고 적고 사용자 승인을 받았었다 — 버그 수정이 아니라 승인된 규칙의 재결정이다.
            int counterFor;
            if (target.HasCounterSupremacy) counterFor = 0;                       // 방어자가 절대 → 내 상성 무효
            else if (actor.HasCounterSupremacy) counterFor = SupremacyAgainst(target.Lineage);
            else counterFor = CountCounters(art.Art.CounterTargets, target.Lineage);

            int counterAgainst;
            if (actor.HasCounterSupremacy) counterAgainst = 0;                    // 공격자가 절대 → 상대 상성 무효
            else if (target.HasCounterSupremacy) counterAgainst = SupremacyAgainst(actor.Lineage);
            else counterAgainst = target.CounterCountAgainst(actor.Lineage);
            if (counterFor > 0 || counterAgainst > 0)
            {
                double counterPercent = 100
                                        + counterFor * CounterDamageBonusPercent
                                        - counterAgainst * CounterDamageReductionPercent;
                if (counterPercent < 0) counterPercent = 0;
                afterDefense = afterDefense * counterPercent / 100.0;
            }

            // ⚠ 눈금 배수는 **마지막에** 곱한다. 방어(비율)·성향 배율은 단위가 없으므로
            //   어디서 곱하든 결과가 같고, 여기서 곱해야 위 수치들이 정의서와 같은 단위로 읽힌다.
            int perHit = (int)Math.Round(afterDefense * DamageScale / attempts, MidpointRounding.AwayFromZero);
            return perHit < MinDamagePerHit ? MinDamagePerHit : perHit;   // 교착 방지
        }

        /// <summary>
        /// 절대경지 통(統)이 <paramref name="lineage"/> 를 가진 상대에게 갖는 상성 수.
        /// **무소속(`null`)이면 0** — 과녁이 없으면 상성이 성립하지 않는다(§4 · §3-10-a).
        /// </summary>
        private static int SupremacyAgainst(ArtLineage? lineage)
        {
            return lineage == null ? 0 : CounterSupremacyAdvantage;
        }

        /// <summary>
        /// <paramref name="targets"/> 안에 <paramref name="lineage"/> 가 몇 번 들어 있는가.
        /// 같은 분류가 두 번 있으면 상성 +2 다 — 한 이름에 부정+분류 짝이 둘 들어간 경우다.
        /// </summary>
        private static int CountCounters(IReadOnlyList<ArtLineage> targets, ArtLineage? lineage)
        {
            if (lineage == null || targets == null) return 0;

            int count = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] == lineage.Value) count++;
            }
            return count;
        }

        /// <summary>
        /// 기본 피해에 성향별 변동폭을 적용한다.
        ///
        /// **여기가 사파의 존재 이유다.** 사파는 변동폭이 ±5% 라 최저 피해가 사실상 보장되고,
        /// 마도는 ±35% 라 같은 기대값이어도 결과가 크게 흔들린다.
        /// </summary>
        private static int RollDamage(int basePerHit, int variancePercent, IRandomSource rng)
        {
            if (variancePercent <= 0) return basePerHit;

            int roll = 100 + rng.Range(-variancePercent, variancePercent + 1);
            int result = (int)Math.Round(basePerHit * roll / 100.0, MidpointRounding.AwayFromZero);
            return result < 1 ? 1 : result;   // 최소 1 은 보장(교착 방지)
        }

        /// <summary>
        /// 이 사람이 실제로 내는 기력 소모량.
        ///
        /// 두 감면이 순서대로 걸린다:
        ///   1. **보조 무공의 소모율**(<see cref="Combatant.SupportQiCostPercent"/>) — 식(息 −10%)
        ///   2. **유형 숙달**(권 −100%)
        ///
        /// ⚠ 순서가 이렇게인 이유 — 숙달은 *"이 사람이 이 무기를 얼마나 잘 다루는가"* 라서 **마지막**에
        ///   와야 한다. 반대로 넣으면 내공을 익힐수록 권 숙달의 절대 감면폭이 줄어드는 모양이 된다.
        /// </summary>
        private static int EffectiveQiCost(MartialArt art, int mastery, Combatant owner)
        {
            // ⚠⚠ **절대경지 무(無) — 기력 무소모** (2026-08-02 신설).
            //   기존 감면(보조 무공 소모율 → 유형 숙달) **뒤가 아니라 앞**에서 즉시 끝낸다.
            //   0 에 무엇을 곱하고 무엇을 빼도 0 이므로 순서 논쟁 자체가 성립하지 않는다.
            // ⚠⚠ **이 규칙은 지금 효과가 0 이다.** 평타 전락률이 전 무공·전 경지 0.0% 라
            //   아무도 기력이 마르지 않는다(HANDOFF §4-2-d). 극한경지 선(仙)과 권(拳)의
            //   기력소모 −100% 가 같은 이유로 죽어 있다. **기력 축 제로섬(§4-2-O)이 풀려야 산다.**
            //   측정 블록은 그때까지 판정불가로 낸다 — 공허한 통과를 만들지 않는다.
            if (owner != null && owner.HasNoQiCost) return 0;

            double cost = art.QiCost;

            if (owner != null)
            {
                double percent = owner.SupportQiCostPercent;
                if (percent != 0) cost = cost * (100.0 + percent) / 100.0;
            }

            int reduction = DisciplineCurve.QiCostReductionPercent(art.Discipline, mastery);
            if (reduction > 0) cost = cost * (100 - reduction) / 100.0;

            int result = (int)Math.Round(cost, MidpointRounding.AwayFromZero);
            return result < 0 ? 0 : result;
        }
    }
}
