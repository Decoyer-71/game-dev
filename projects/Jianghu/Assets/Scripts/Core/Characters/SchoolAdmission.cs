using System;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Display;

namespace Jianghu.Core.Characters
{
    /// <summary>
    /// **이 문파에 들어갈 수 있는가.** 막는 이유를 한 줄로 돌려준다 — 들어갈 수 있으면 <c>null</c>.
    ///
    /// ⚠⚠ 2026-12-19 사용자 지시 *"문파 소속 기구부터 만들어"* 로 만들었다.
    ///
    /// ⛔⛔ **지금은 어느 문파에도 들어갈 수 없다.** 입문 조건이 정의서에 **없기 때문**이다
    ///   (정의서 §5-1 주석: *"「낮은 조건」·「대문파 입문」 은 이름뿐이고 조건의 내용이 정의돼
    ///   있지 않다"*). 구조만 세우고 **조건은 사용자가 정할 때까지 비워 둔다.**
    ///   ⚠ 조건을 0(조건 없음)으로 두는 안은 `verify` 가 기각했다 — 그것은 **같은 날 확정한
    ///     원칙**(*"조건이 미정인 계층을 여는 것은 「조건 = 없음」 이라는 새 규칙을 만드는 것"*,
    ///     정의서 §5-1)을 뒤집는 것이고, 경로 A·B 의 비용을 **둘 다 0** 으로 만들어
    ///     *"A 가 엄격 지배"*(§7 ⑳)를 더 악화시킨다.
    /// </summary>
    public static class SchoolAdmission
    {
        /// <summary>
        /// **소문파 입문 조건 — 주병 무공 숙련 20(2성).** 2026-12-19 사용자 확정(*"후보2로 가고"*).
        /// </summary>
        /// <remarks>
        /// ✅ 실측 비용: 정파 29세션 · 사파 13 · 마도 45.
        /// ⚠ 대문파와 **다른 칸**이다(정의서 §5-1 표에서 서로 다른 행).
        /// ⚠ `static` 가변 필드다 — 테스트가 임시로 갈아끼우고 되돌린다. 게임 중에는 바꾸지 않는다.
        /// </remarks>
        public static IAdmissionRequirement MinorRequirement = new MainWeaponProficiency(20);

        /// <summary>
        /// **대문파 입문 조건 — 주병 무공 숙련 50(5성).** 2026-12-19 사용자 확정.
        /// `concepts/disciple-inheritance-loop.md` §7 ㉑(*"정의가 아예 없다"*)이 이것으로 닫혔다.
        /// </summary>
        /// <remarks>
        /// ✅ 실측 비용: 정파 72세션 · 사파 32 · 마도 112.
        /// ⚠⚠ **갈아타기가 이 값을 막지 않는다** — 관문을 강호무학으로 넘은 뒤 문파 무공으로
        ///   갈아탈 때 분기점이 비도·도 **1성(즉시)**, 검 1~3성이다(`Sandbox --metrics` 의 `switch.*`).
        ///   창·권만 5~8성으로 밀리므로 **숙련 70(후보 3)은 그 둘에게 과하다고 보고 택하지 않았다.**
        /// ⛔ **분모는 여전히 미정이다** — 운명 단가·회차 길이가 0건이라
        ///   *"예산의 1/6"* 이라는 환산은 **하한 산출 위에 선 값**이다(`samdanjeon-stats.md`).
        /// </remarks>
        public static IAdmissionRequirement MajorRequirement = new MainWeaponProficiency(50);

        /// <summary>들어갈 수 없는 이유. 들어갈 수 있으면 <c>null</c>.</summary>
        public static string CanJoin(PlayerCharacter hero, School school)
        {
            if (hero == null || school == null) return "사람이나 문파가 없다";

            // ── ① 이미 소속이 있다 ──
            // ⚠⚠ *"소속이면 전부 막는다"* 로 적었다가 `verify` 에 기각당했다 — 그러면
            //   **경로 A(소문파 → 대문파)가 영구히 불가능**해진다. 그것은 2026-12-02 사용자가
            //   확정한 길이고(§5-5-a), 정의서 §5-5 도 *"정파는 문파를 옮겨도 무림맹 4는 남는다"*
            //   라고 적어 **이동의 존재를 전제**한다.
            //   ⇒ 막는 것이 아니라 **미정이라 아직 못 한다**고 말한다. 뜻이 다르다.
            if (hero.School != null)
            {
                if (hero.School == school) return "이미 이 문파 소속이다";

                // ⭐ 2026-12-19 사용자 확정 — *"소문파 -> 대문파 허용하고"*.
                //   정의서 §7 ㉒ 가 *"제4의 이탈 유형, 미정"* 으로 열어 둔 칸이 이것으로 닫혔다.
                // ⚠ **올라가는 것만** 열렸다. 대문파 → 소문파(하향)와 대문파 → 대문파(횡적)는
                //   사용자가 말하지 않았으므로 **열지 않는다** — 넓혀 읽지 않는다.
                if (hero.School.Tier == SchoolTier.Minor && school.Tier == SchoolTier.Major)
                {
                    // 통과 — 아래 성향·주병·조건 검사를 그대로 받는다.
                    // ⚠⚠ 성향 검사가 이것을 자동으로 좁힌다: 소속이 성향을 묶으므로
                    //   (`PlayerCharacter.BoundAlignment`) **같은 성향의 대문파로만** 갈 수 있다.
                }
                else
                {
                    return "문파를 옮기는 규칙이 아직 정해지지 않았다";
                }
            }

            // ── ② 성향이 어긋난다 (정의서 §5-5-b) ──
            // ⚠ 한계 — `BoundAlignment` 는 **실제로 익힌 무공**이 정한다. 강호무학만 익힌
            //   시점에는 null 이므로, **마도 곡선을 고른 사람이 정파 문파에 드는 것을 막지 못한다.**
            //   이것이 정의서의 의도인지 빈칸인지 판정할 근거를 못 찾았다 — 사용자에게 물을 것.
            if (hero.BoundAlignment != null && hero.BoundAlignment.Value != school.Alignment)
            {
                return "이미 " + KoreanNames.Of(hero.BoundAlignment.Value) + " 무공을 익혔다";
            }

            // ── ③ 주병을 가르치지 않는다 ──
            // ⚠ **명문 조항이 아니라 유도다.** 근거 둘:
            //   §5-5-a 가 경로 B 를 만든 이유가 *"정파 소문파는 창·검·도 셋뿐이라 경유가
            //   의무면 정파 권·비도 주인공이 아예 불가능"* 이고,
            //   §5-2 가 *"사파 권·마도 도·마도 비도는 대문파가 아예 없다 … 강호무학만 가능"* 이다.
            //   둘 다 **주병이 입문 가능성을 가른다는 것을 전제**한다.
            // ⚠ 주병 전향이 가능한지는 미정이다(§7 ⑱). 여기서는 **지금 주병**만 본다.
            bool teaches = false;
            foreach (Discipline w in school.Weapons)
            {
                if (w == hero.MainWeapon) { teaches = true; break; }
            }
            if (!teaches) return KoreanNames.Of(hero.MainWeapon) + " 을(를) 가르치지 않는다";

            // ── ④ 입문 조건 ──
            IAdmissionRequirement need =
                school.Tier == SchoolTier.Major ? MajorRequirement : MinorRequirement;

            if (need == null) return "입문 조건이 아직 정해지지 않았다";
            return need.Unmet(hero, school);
        }
    }

    /// <summary>입문 조건. 사용자가 값을 정하면 이 자리에 구현을 끼운다.</summary>
    public interface IAdmissionRequirement
    {
        /// <summary>못 채운 이유. 채웠으면 <c>null</c>.</summary>
        string Unmet(PlayerCharacter hero, School school);
    }

    /// <summary>
    /// **주병 무공의 숙련이 기준선에 닿았는가.** 2026-12-19 사용자 확정
    /// (*"주병 무공 숙련 기준으로 가자"*).
    /// </summary>
    /// <remarks>
    /// ✅ **2026-12-19 수치도 확정됐다** — 소문파 20(2성) · 대문파 50(5성).
    /// ⚠ **무엇의 숙련인가** — 사용자 말은 *"주병 무공 숙련"* 이다. 이것을
    ///   **주병과 같은 유형인 장착 무공의 숙련**으로 읽었다(`LearnedArt.Proficiency`).
    ///   ⚠⚠ 다른 읽기는 `DisciplineMastery`(유형 숙달)인데, 그쪽은 *"무공 숙련"* 이 아니라
    ///     *"유형 숙달"* 이라 글자가 다르다. **이 독해는 추정이다.**
    ///   ⚠ 이 사람은 **보유 목록이 없고 슬롯 3개가 전부**다(`Learn` 이 곧 `Equip`).
    ///     그래서 *"장착을 바꾸면 자격이 사라진다"* 가 실제로 일어난다 — 주병 무공을 내리고
    ///     다른 것을 올리면 입문 자격을 잃는다. **보유 개념이 생기면 다시 봐야 한다.**
    /// </remarks>
    public sealed class MainWeaponProficiency : IAdmissionRequirement
    {
        private readonly int required;

        public MainWeaponProficiency(int requiredProficiency)
        {
            if (requiredProficiency < 0 || requiredProficiency > 100)
                throw new ArgumentOutOfRangeException(nameof(requiredProficiency), "숙련은 0~100 이다");
            required = requiredProficiency;
        }

        public int Required => required;

        public string Unmet(PlayerCharacter hero, School school)
        {
            if (hero == null) return "사람이 없다";

            int best = hero.BestProficiencyIn(hero.MainWeapon);
            if (best >= required) return null;

            return KoreanNames.Of(hero.MainWeapon) + " 무공 숙련 " + required + " 필요 (지금 " + best + ")";
        }
    }
}
