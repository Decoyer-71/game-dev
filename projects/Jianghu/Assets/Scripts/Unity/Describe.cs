using Jianghu.Core.Martial;

namespace Jianghu.Unity
{
    /// <summary>
    /// **enum 을 사람이 읽는 한국어로 바꾸는 자리.**
    ///
    /// ⚠ 화면 둘이 같은 말을 쓰게 되면서 생겼다. 한쪽만 고치면 **같은 것을 다르게 부르게 된다** —
    ///   §1-0 의 *"이름과 실제 동작이 일치하는가"* 가 표기에도 걸린다.
    /// ⚠ **여기에 게임 규칙을 두지 않는다.** 문구뿐이다(프로젝트 §1-1).
    /// </summary>
    internal static class Describe
    {
        public static string Alignment(Jianghu.Core.Martial.Alignment alignment)
        {
            switch (alignment)
            {
                case Jianghu.Core.Martial.Alignment.Orthodox: return "정파";
                case Jianghu.Core.Martial.Alignment.Unorthodox: return "사파";
                case Jianghu.Core.Martial.Alignment.Demonic: return "마도";
                default: return alignment.ToString();
            }
        }

        public static string Weapon(Discipline discipline)
        {
            switch (discipline)
            {
                case Discipline.Sword: return "검";
                case Discipline.Blade: return "도";
                case Discipline.Spear: return "창";
                case Discipline.Fist: return "권";
                case Discipline.Dagger: return "비도";
                case Discipline.InnerArt: return "내공";
                case Discipline.Movement: return "경공";
                default: return discipline.ToString();
            }
        }
    }
}
