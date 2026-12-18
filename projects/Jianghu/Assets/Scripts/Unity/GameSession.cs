using Jianghu.Core.Characters;

namespace Jianghu.Unity
{
    /// <summary>
    /// **지금 플레이 중인 인물을 화면들 사이에서 들고 있는 자리.**
    ///
    /// ⚠⚠ **왜 필요한가** — <see cref="ScreenRouter"/> 는 탭을 누를 때마다 화면을 **통째로 다시 만든다.**
    ///   그래서 화면 안에 인물을 두면 탭을 옮기는 순간 수련이 날아간다. 전투 편성은 그래도 됐지만
    ///   (*"편성 프리셋은 안 만든다"*), **인물은 아니다** — 수련은 회차 내내 쌓이는 것이다.
    ///
    /// ⚠ **이것은 세이브가 아니다.** Play 를 끄면 사라진다. 직렬화는 코드 0줄이고 저장 대상도
    ///   전부 미확정이다(정의서 *"세이브는 결정이 아니라 제약"*). 그 설계가 서면 이 자리가 그 입구가 된다.
    ///
    /// ⚠ Core 가 아니라 Unity 층에 둔 이유는 *"지금 화면에 올라와 있는 것이 무엇인가"* 가
    ///   게임 규칙이 아니라 **표현 상태**이기 때문이다(프로젝트 §1-1).
    /// </summary>
    internal static class GameSession
    {
        /// <summary>아직 입문하지 않았으면 <c>null</c>.</summary>
        public static PlayerCharacter Hero { get; private set; }

        public static bool HasHero => Hero != null;

        public static void Begin(PlayerCharacter hero)
        {
            Hero = hero;
        }

        /// <summary>인물을 버린다. ⚠ 되돌릴 수 없다 — 입문 화면이 다시 만들라고 부른다.</summary>
        public static void Clear()
        {
            Hero = null;
        }
    }
}
