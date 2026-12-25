using System.Collections.Generic;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>함께 걷는 사람 — 주인공이 지나온 자취를 밟아 온다. 자취는 걸을 수 있는 땅뿐이라 벽에 걸리지 않는다.</summary>
    internal sealed class Follower : MonoBehaviour
    {
        private const float CrumbGap = 0.18f, Hurry = 3.4f, TopSpeed = 9f;

        /// <summary>이보다 빨리 따라갈 때는 달린다(m/초). 두 값이 달라야 걸음과 달리기가 깜빡이지 않는다.</summary>
        private const float RunAbove = 6.4f, WalkBelow = 5.6f;

        /// <summary>걸음 한 바퀴에 나아가는 거리(m). 주인공의 걸음(초속 5m)과 같다.</summary>
        private const float Stride = 3.6f;

        private DotActor body;
        private Transform hero;
        private float gap, clock, pace;
        private readonly List<Vector3> trail = new List<Vector3>();

        /// <param name="gap">주인공과 두는 간격(m, 자취의 길이로 잰다).</param>
        public static void Attach(DotActor body, Transform hero, float gap)
        {
            var made = body.gameObject.AddComponent<Follower>();
            made.body = body;
            made.hero = hero;
            made.gap = gap;
            made.trail.Add(hero.position);
        }

        private void Update()
        {
            if (hero == null || body.Rest != DotMotion.Stand) return;
            if ((trail[trail.Count - 1] - hero.position).sqrMagnitude > CrumbGap * CrumbGap) trail.Add(hero.position);

            float left = Vector3.Distance(transform.position, trail[0]);
            for (int i = 1; i < trail.Count; i++) left += Vector3.Distance(trail[i - 1], trail[i]);
            float step = Mathf.Min((left - gap) * Hurry, TopSpeed) * Time.deltaTime;
            if (step < 0.004f)
            {
                clock = pace = 0f;
                body.Running = false;
                body.Hurry = 1f;
                body.Pose(false, 0);
                float aside = hero.position.x - transform.position.x;
                if (Mathf.Abs(aside) > 0.25f) body.Face(aside > 0f);
                return;
            }

            pace = Mathf.Lerp(pace, step / Time.deltaTime, 1f - Mathf.Exp(-10f * Time.deltaTime));
            body.Running = pace > (body.Running ? WalkBelow : RunAbove);
            body.Hurry = Mathf.Clamp(pace / Stride * DotActor.WalkSeconds, 0.7f, 2f);
            clock += Time.deltaTime * body.Hurry;
            Vector3 before = transform.position;
            while (step > 0f)
            {
                float next = Vector3.Distance(transform.position, trail[0]);
                transform.position = Vector3.MoveTowards(transform.position, trail[0], step);
                step -= next;
                if (step <= 0f || trail.Count == 1) break;
                trail.RemoveAt(0);
            }
            Vector3 moved = transform.position - before;
            if (Mathf.Abs(moved.z) > Mathf.Abs(moved.x) * 1.2f) body.Turn(new Vector2(0f, moved.z));
            else if (Mathf.Abs(moved.x) > 0.002f) body.Face(moved.x > 0f);
            body.Pose(true, (int)(clock / DotActor.WalkSeconds * DotSheet.LifeFrames) % DotSheet.LifeFrames);
        }
    }
}
