using System;
using System.Reflection;
using Jianghu.Core.Martial.Display;
using Jianghu.Core.Martial.Morphemes;
using NUnit.Framework;

namespace Jianghu.Tests.Martial
{
    /// <summary>
    /// 수치 축을 하나 더할 때 **고쳐야 할 자리를 빠뜨리면 여기서 걸린다.**
    ///
    /// ⚠ 축 하나는 생성자·합·곱·<c>IsZero</c>·표시까지 여러 자리에 적힌다. 2026-08-13 에
    ///   <c>AttackPercent</c> 를 더하면서 <c>IsZero</c> 를 빠뜨렸고, 넉 달 동안 아무도 몰랐다.
    ///   축 이름을 여기 적지 않고 <see cref="ArtStatDelta.Of"/> 의 인자를 훑으므로 새 축도 저절로 검사된다.
    /// </summary>
    public class ArtStatDeltaAxisTests
    {
        [Test]
        public void 축을_하나만_켜면_합과_곱과_영판정과_표시가_모두_그_축을_본다()
        {
            MethodInfo of = typeof(ArtStatDelta).GetMethod(nameof(ArtStatDelta.Of));
            ParameterInfo[] axes = of.GetParameters();
            Assert.AreEqual(ArtStatDeltaDisplay.AxisCount, axes.Length, "표시 축 수와 사전 축 수가 다르다.");

            for (int i = 0; i < axes.Length; i++)
            {
                var values = new object[axes.Length];
                for (int k = 0; k < values.Length; k++) values[k] = k == i ? 1.0 : 0.0;
                var delta = (ArtStatDelta)of.Invoke(null, values);

                string axis = axes[i].Name;
                PropertyInfo property = typeof(ArtStatDelta).GetProperty(
                    char.ToUpperInvariant(axis[0]) + axis.Substring(1));
                Assert.IsNotNull(property, axis + " 축의 속성이 없다.");

                Assert.AreEqual(1.0, (double)property.GetValue(delta), axis + " 값이 담기지 않는다.");
                Assert.AreEqual(2.0, (double)property.GetValue(delta + delta), axis + " 이 합산에서 빠졌다.");
                Assert.AreEqual(3.0, (double)property.GetValue(delta * 3), axis + " 이 곱셈에서 빠졌다.");
                Assert.IsFalse(delta.IsZero, axis + " 이 IsZero 에서 빠졌다.");
                Assert.AreEqual(1, ArtStatDeltaDisplay.NonZeroAxes(delta).Count, axis + " 이 화면 표시에서 빠졌다.");
            }
        }
    }
}
