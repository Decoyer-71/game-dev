using System;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 하루의 하늘 — 때와 때 사이를 이어 준다. 규칙은 네 때(<see cref="DayPart"/>)로만 갈리지만, 빛은 그 사이를 끊기지 않고 흐른다.
    /// </summary>
    public static class DayCycle
    {
        /// <summary>하루의 길이(시진).</summary>
        public const double Length = 12;

        /// <summary>그 때의 빛이 가장 또렷한 시각. 0 이 자시(한밤)다. 같은 때가 이어지는 동안은 빛이 머문다.</summary>
        private static readonly (double at, DayPart part)[] Marks =
        {
            (0, DayPart.Night), (2.4, DayPart.Night), (3.7, DayPart.Dawn), (5.2, DayPart.Noon), (7.6, DayPart.Noon), (8.9, DayPart.Dusk), (10.4, DayPart.Night), (Length, DayPart.Night),
        };

        /// <summary>그 시각의 하늘은 무엇과 무엇 사이 어디쯤인가. 몫은 0~1 이다.</summary>
        public static (DayPart from, DayPart to, double share) At(double clock)
        {
            clock -= Math.Floor(clock / Length) * Length;
            for (int i = 1; i < Marks.Length; i++)
            {
                if (clock > Marks[i].at) continue;
                double share = (clock - Marks[i - 1].at) / (Marks[i].at - Marks[i - 1].at);
                return (Marks[i - 1].part, Marks[i].part, share * share * (3 - 2 * share));
            }
            return (DayPart.Night, DayPart.Night, 0);
        }

        /// <summary>앞으로만 흐르는 시계에서 a 에서 b 까지 남은 시진.</summary>
        public static double Ahead(double a, double b)
        {
            double gap = b - a;
            return gap - Math.Floor(gap / Length) * Length;
        }
    }
}
