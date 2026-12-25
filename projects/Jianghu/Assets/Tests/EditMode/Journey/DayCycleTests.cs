using System;
using Jianghu.Core.Journey;
using NUnit.Framework;

namespace Jianghu.Tests.EditMode.Journey
{
    /// <summary>하늘은 규칙의 때와 어긋나지 않으면서 끊기지 않고 흐른다.</summary>
    public sealed class DayCycleTests
    {
        /// <summary>그 시각의 하늘에서 그 때가 차지하는 몫.</summary>
        private static double Share(double clock, DayPart part)
        {
            (DayPart from, DayPart to, double share) = DayCycle.At(clock);
            return (from == part ? 1 - share : 0) + (to == part ? share : 0);
        }

        [Test]
        public void 하늘은_한순간에_바뀌지_않는다()
        {
            foreach (DayPart part in (DayPart[])Enum.GetValues(typeof(DayPart)))
                for (double clock = 0; clock < DayCycle.Length; clock += 0.01)
                    Assert.Less(Math.Abs(Share(clock + 0.01, part) - Share(clock, part)), 0.03, "{0}시진의 {1}", clock, part);
        }

        [Test]
        public void 한밤은_캄캄하고_한낮은_환하다()
        {
            Assert.AreEqual(1, Share(0, DayPart.Night), 0.001);
            Assert.AreEqual(1, Share(6, DayPart.Noon), 0.001);
            Assert.AreEqual(Share(0.5, DayPart.Night), Share(12.5, DayPart.Night), 0.001);
        }

        [Test]
        public void 시계는_앞으로만_흐른다()
        {
            Assert.AreEqual(2, DayCycle.Ahead(11, 1), 0.001);
            Assert.AreEqual(3, DayCycle.Ahead(4, 7), 0.001);
        }

        [Test]
        public void 틈이_있는_문은_가운데로만_지나간다()
        {
            string land = "글자 . 풀\n세움 gate 8 4 5 발판 10 1.2 틈 2.6\n지도\n" + string.Join("\n", Rows(16, 10));
            Field field = Field.Parse(land);
            Assert.IsTrue(field.IsOpen(new FieldPoint(8, 4.6)));
            Assert.IsFalse(field.IsOpen(new FieldPoint(5, 4.6)));
            Assert.IsFalse(field.IsOpen(new FieldPoint(11, 4.6)));
        }

        private static string[] Rows(int wide, int deep)
        {
            var rows = new string[deep];
            for (int i = 0; i < deep; i++) rows[i] = new string('.', wide);
            return rows;
        }
    }
}
