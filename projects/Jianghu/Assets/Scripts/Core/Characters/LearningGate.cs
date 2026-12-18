using Jianghu.Core.Martial.Display;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Characters
{
    /// <summary>
    /// **지금 이 무공을 배울 수 있는가.** 막는 이유를 한 줄로 돌려준다 — 배울 수 있으면 <c>null</c>.
    ///
    /// ⚠⚠ 2026-12-19 사용자 확정: *"성향·계층으로 제한해"*. 그전에는 입문 직후에 138종이
    ///   **전부 열려** 있었다.
    ///
    /// ⚠ **목록에서 지우지 않고 잠근다.** 지우면 플레이어가 *"무공이 9개뿐인 게임"* 으로 읽는다.
    ///   §5-1 이 강호무학을 *"시작점이자 최후의 보루"* 라고 부른 것은 **위가 있다는 전제**다.
    /// </summary>
    public static class LearningGate
    {
        /// <summary>계층이 막는 이유. 막지 않으면 <c>null</c>.</summary>
        /// <remarks>
        /// ⚠⚠ **강호무학만 연다.** 정의서 §5-1 의 접근 조건 중 **조건 없음은 강호무학뿐**이고,
        ///   나머지 셋("낮은 조건"·"대문파 입문"·"대문파 최고 조건")은 **이름뿐이고 내용이
        ///   정의돼 있지 않다**(정의서 §5-1 주석, 2026-12-02 `verify` 전수 확인).
        ///   조건이 미정인 계층을 여는 것은 *"조건 = 없음"* 이라는 **새 규칙을 만드는 것**이다.
        /// ⚠ 문파·세력 소속 기구가 아직 **0 파일**이라 실제로 판정할 수단도 없다.
        /// ⚠ 화면에 *"조건 미정"* 을 내보내지 않는다 — 정의서 용어로만 적는다.
        /// </remarks>
        public static string TierLock(MartialArt art)
        {
            if (art == null) return null;
            switch (art.Tier)
            {
                case ArtTier.Wanderer: return null;
                case ArtTier.Minor: return "소문파 입문 필요";
                case ArtTier.Major: return "문파 입문 필요";
                case ArtTier.Legacy: return "장문제자 전용";
                case ArtTier.Absolute: return "세력 공헌 최고점 또는 기연";
                default: return null;
            }
        }

        /// <summary>
        /// 성향 배타가 막는 이유. 막지 않으면 <c>null</c>.
        /// </summary>
        /// <remarks>
        /// ⚠⚠ **고른 성향이 아니라 「처음 익힌 무공의 성향」으로 건다.** 정의서 §5-5-b 원문이
        ///   *"한 성향의 무공을 **배우면** 다른 성향의 무공을 배울 수 없다"* 이다.
        ///   입문 화면의 성향 선택은 **성장 곡선**을 정하는 것이지 배타를 거는 것이 아니다 —
        ///   같은 절이 *"성향을 박아 두면 시작 무공 하나로 성향이 확정되어 어긋난다"* 고 적는다.
        /// ⚠ 그래서 **입문 직후에는 이 함수가 아무것도 막지 않는다.** 강호무학 9종이 전부
        ///   성향 없음이기 때문이다. 성향 축은 **첫 문파 입문 이후**에 일하기 시작한다.
        /// ⚠ <paramref name="lockedTo"/> 가 null 이면 아직 아무 성향에도 묶이지 않은 것이다.
        /// </remarks>
        public static string AlignmentLock(MartialArt art, Alignment? lockedTo)
        {
            if (art == null || lockedTo == null) return null;
            if (art.Alignment == null) return null;      // 강호무학 · 제천성 · 절대경지 — 아래 Describe 참조
            if (art.Alignment.Value == lockedTo.Value) return null;
            return "이미 " + KoreanNames.Of(lockedTo.Value) + " 무공을 익혔다";
        }

        /// <summary>
        /// ⚠⚠ <c>Alignment == null</c> 은 **세 뜻**이라 계층으로 갈라 읽는다.
        /// 한 문구로 뭉개면 거짓말이 된다(프로젝트 지뢰 — 전에 17종 중 8종에 틀린 문구를 냈다).
        /// </summary>
        /// <remarks>
        /// ⚠ 2026-12-19 `verify` 교정 — 절대경지를 *"기연"* 으로만 적으면 틀린다.
        ///   통로가 **둘**이다(정의서 §5-5-c · §5-1: 세력 공헌 최고점과 기연, 2026-12-03 사용자 확정).
        ///   제천성도 *"배타 해제"* 만으로는 모자라다 — **문파 탈퇴자만** 들어간다(정의서 §5-5 표).
        /// </remarks>
        public static string DescribeNoAlignment(MartialArt art)
        {
            if (art == null || art.Alignment != null) return null;
            switch (art.Tier)
            {
                case ArtTier.Wanderer: return "성향 없음 — 익힌 사람의 성향을 따라 자란다";
                case ArtTier.Major: return "제천성 — 문파 탈퇴자 전용, 성향 배타가 풀린다";
                case ArtTier.Absolute: return "절대경지 — 세력 공헌 최고점 또는 기연";
                default: return "성향 없음";
            }
        }
    }
}
