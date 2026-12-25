using UnityEngine;

namespace Jianghu.Unity
{
    /// <summary>
    /// 느려지지 않는 시계. 살초 · 멎는 순간에도 제 걸음으로 흐르는 연출이 모두 이것을 쓴다.
    /// ⚠⚠ 2026-12-24 실측 — 녹화 중(<c>Time.captureFramerate</c>)에는 <c>Time.unscaledDeltaTime</c> 이 실제로 걸린 시간을 낸다(60장에 2.0초여야 할 것이 1.47초). 그대로 쓰면 칼이 지나간 뒤에야 터지는 영상이 찍힌다.
    /// </summary>
    public static class Tick
    {
        public static float Step => Time.captureFramerate > 0 ? 1f / Time.captureFramerate : Time.unscaledDeltaTime;

        /// <summary>허점 공격을 느리게 보는 동안 켠다. 불꽃과 칼자국도 사람과 똑같이 느려진다.</summary>
        public static bool Together { get; set; }

        /// <summary>느려져도 제 걸음의 <paramref name="floor"/> 배보다는 빨리 흐르는 시계. 멎는 순간에도 이펙트가 얼어붙지 않는다.</summary>
        public static float Flow(float floor) => Together ? Time.deltaTime : Mathf.Max(Time.deltaTime, Step * floor);
    }
}
