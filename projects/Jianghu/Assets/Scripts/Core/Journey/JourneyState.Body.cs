using System;

namespace Jianghu.Core.Journey
{
    /// <summary>하루의 때. 네 때마다 세 시진이다.</summary>
    public enum DayPart { Dawn = 0, Noon = 1, Dusk = 2, Night = 3 }

    /// <summary>
    /// 지금 남은 체력과 지금 몇 시인가. 둘 다 여정의 기억(<see cref="Marks"/>)에 적혀 저장된다.
    /// **체력**은 싸우면 줄고 쉬면 차며, 다음 싸움은 남은 체력으로 시작한다. **내상**은 최대 체력 자체를 깎는 깊은 상처다.
    /// </summary>
    public sealed partial class JourneyState
    {
        private const string LostMark = "잃은체력", HourMark = "시각";

        /// <summary>이긴 뒤 한숨 돌리며 되찾는 몫(잃은 체력의 %). 남은 절반은 쉬거나 약을 써야 찬다.</summary>
        public const int BreathBack = 50;

        /// <summary>하루가 지나면 차는 체력 — 길 위에서, 한뎃잠에서.</summary>
        public const int VigorPerDay = 30, VigorAtCamp = 60;

        /// <summary>쓰러졌다 일어난 몸과, 비무에서 진 몸.</summary>
        public const int VigorAfterDefeat = 40, VigorAfterSpar = 60;

        /// <summary>약은 내상을 고치는 힘의 이 배만큼 체력도 채운다.</summary>
        public const int VigorPerHeal = 3;

        /// <summary>남은 체력(최대 체력의 %). 1~100.</summary>
        public int Vigor => 100 - Clamp(MarkOf(LostMark), 0, 99);

        /// <summary>이대로 싸우면 위험한 몸인가.</summary>
        public bool Weary => Vigor < 40;

        /// <summary>내상이 이만큼이면 깊다. 한 번 쓰러지면 바로 여기다.</summary>
        public const int GraveInjury = 20;

        /// <summary>쉬어야 하는 몸인가. 지쳤거나 내상이 깊다.</summary>
        public bool NeedsRest => Weary || Injury >= GraveInjury;

        public void Refresh(int percent) => SetVigor(Vigor + percent);

        private void SetVigor(int percent) => SetMark(LostMark, 100 - Clamp(percent, 1, 100));

        /// <summary>제자리에서 숨을 고르는 데 드는 시진과 그 값.</summary>
        public const int BreatherHours = 2, VigorPerBreather = 20;

        public void Breathe()
        {
            PassHours(BreatherHours);
            Refresh(VigorPerBreather);
        }

        // ─────────────── 시각 ───────────────

        private const int HoursPerDay = 12;

        /// <summary>날이 밝을 때의 시진 — 묘시.</summary>
        private const int Daybreak = 3;

        private static readonly string[] HourNames = { "자시", "축시", "인시", "묘시", "진시", "사시", "오시", "미시", "신시", "유시", "술시", "해시" };

        /// <summary>열두 시진 가운데 몇째인가. 0 이 자시(한밤)다. 여정은 진시(아침)에 시작한다.</summary>
        public int Hour => (MarkOf(HourMark) + Daybreak + 1) % HoursPerDay;

        public string HourName => HourNames[Hour];

        public DayPart Part => Hour < Daybreak ? DayPart.Night : Hour < 5 ? DayPart.Dawn : Hour < 8 ? DayPart.Noon : Hour < 10 ? DayPart.Dusk : DayPart.Night;

        /// <summary>시진이 흐른다. 자시를 넘기면 날이 바뀐다.</summary>
        public void PassHours(int hours)
        {
            if (hours < 0) throw new ArgumentOutOfRangeException(nameof(hours));
            for (int i = 0; i < hours; i++)
            {
                SetHour((Hour + 1) % HoursPerDay);
                if (Hour == 0) PassDays(1);
            }
        }

        /// <summary>자고 일어나면 아침이다.</summary>
        private void Wake() => SetHour(Daybreak + 1);

        private void SetHour(int hour) => SetMark(HourMark, (hour - Daybreak - 1 + HoursPerDay) % HoursPerDay);
    }
}
