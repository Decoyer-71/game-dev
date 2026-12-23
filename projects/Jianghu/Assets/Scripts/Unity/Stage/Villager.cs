using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>마을 사람의 하루 — 제 일을 하다가 둘레를 거닌다. 주인공이 다가오면 손을 멈추고 돌아본다.</summary>
    internal sealed class Villager : MonoBehaviour
    {
        /// <summary>이만큼 다가오면 하던 일을 멈춘다(m).</summary>
        private const float Notice = 1.5f;
        private const float WorkFrame = 0.19f, StepFrame = 0.15f, Speed = 0.85f;

        private DotActor body;
        private Transform hero;
        private float roams, clock, pause;
        private int turns;
        private bool walking;
        private Vector3 home, goal;
        private System.Func<Vector3, bool> open;

        public static void Settle(DotActor body, Transform hero, float roams, System.Func<Vector3, bool> open)
        {
            var villager = body.gameObject.AddComponent<Villager>();
            villager.body = body;
            villager.hero = hero;
            villager.roams = roams;
            villager.open = open;
            villager.home = villager.goal = body.transform.position;
            villager.pause = Random.Range(0f, 1.6f);       // 다 같이 한 박자로 일하지 않게
        }

        private void Update()
        {
            if (hero == null || body.Rest != DotMotion.Stand) return;
            Vector3 gap = hero.position - transform.position;
            if (gap.sqrMagnitude < Notice * Notice)
            {
                if (Mathf.Abs(gap.x) > 0.1f) body.Face(gap.x > 0f);
                walking = false;
                clock = 0f;
                pause = 0.7f;
                body.Pose(false, 0);
                return;
            }
            clock += Time.deltaTime;
            if (walking) { Stroll(); return; }
            if (clock < pause) { body.Pose(false, 0); return; }
            int frame = (int)((clock - pause) / WorkFrame);
            if (frame < DotSheet.LifeFrames) { body.Pose(false, frame); return; }
            clock = 0f;
            turns++;
            pause = turns % 4 == 0 ? Random.Range(0.8f, 2f) : Random.Range(0.05f, 0.35f);
            if (roams > 0f && turns % 4 == 0) Leave();
        }

        private void Leave()
        {
            Vector2 turn = Random.insideUnitCircle * roams;
            goal = home + new Vector3(turn.x, 0f, turn.y * 0.6f);
            if ((goal - transform.position).magnitude < 0.5f || !open(goal) || !open(Vector3.Lerp(transform.position, goal, 0.5f))) return;
            walking = true;
            body.Face(goal.x > transform.position.x);
        }

        private void Stroll()
        {
            transform.position = Vector3.MoveTowards(transform.position, goal, Speed * Time.deltaTime);
            body.Pose(true, (int)(clock / StepFrame) % DotSheet.LifeFrames);
            if ((transform.position - goal).sqrMagnitude > 0.0001f) return;
            walking = false;
            clock = 0f;
        }
    }
}
