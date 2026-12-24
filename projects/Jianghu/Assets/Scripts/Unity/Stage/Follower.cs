using System.Collections.Generic;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>함께 걷는 사람 — 주인공이 지나온 자취를 밟아 온다. 자취는 걸을 수 있는 땅뿐이라 벽에 걸리지 않는다.</summary>
    internal sealed class Follower : MonoBehaviour
    {
        private const float CrumbGap = 0.18f, StepFrame = 0.1f, Hurry = 3.4f, TopSpeed = 9f;

        private DotActor body;
        private Transform hero;
        private float gap, clock;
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
                clock = 0f;
                body.Pose(false, 0);
                float aside = hero.position.x - transform.position.x;
                if (Mathf.Abs(aside) > 0.25f) body.Face(aside > 0f);
                return;
            }

            clock += Time.deltaTime;
            Vector3 before = transform.position;
            while (step > 0f)
            {
                float next = Vector3.Distance(transform.position, trail[0]);
                transform.position = Vector3.MoveTowards(transform.position, trail[0], step);
                step -= next;
                if (step <= 0f || trail.Count == 1) break;
                trail.RemoveAt(0);
            }
            float dx = transform.position.x - before.x;
            if (Mathf.Abs(dx) > 0.002f) body.Face(dx > 0f);
            body.Pose(true, (int)(clock / StepFrame) % DotSheet.LifeFrames);
        }
    }
}
