using System.Collections.Generic;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>길을 오가는 행인. 정해진 길의 끝까지 갔다가 한숨 돌리고 되돌아온다.</summary>
    internal sealed class Wayfarer : MonoBehaviour
    {
        private DotActor body;
        private IReadOnlyList<Vector3> way;
        private float pace, clock, rest;
        private int next, step = 1;

        public static void Send(DotActor body, IReadOnlyList<Vector3> way, float pace)
        {
            if (way.Count < 2) return;
            var made = body.gameObject.AddComponent<Wayfarer>();
            made.body = body;
            made.way = way;
            made.pace = pace;
            // 첫걸음부터 줄지어 나서지 않게 길의 아무 데서나 시작한다
            made.next = Random.Range(1, way.Count);
            body.transform.position = Vector3.Lerp(way[made.next - 1], way[made.next], Random.value);
        }

        private void Update()
        {
            clock += Time.deltaTime;
            if (rest > 0f)
            {
                rest -= Time.deltaTime;
                body.Pose(false, (int)(clock / 0.19f) % DotSheet.LifeFrames);
                return;
            }
            Vector3 goal = way[next], at = Vector3.MoveTowards(transform.position, goal, pace * Time.deltaTime);
            if (Mathf.Abs(goal.x - transform.position.x) > 0.05f) body.Face(goal.x > transform.position.x);
            transform.position = at;
            body.Pose(true, (int)(clock * pace / 0.128f) % DotSheet.LifeFrames);
            if ((at - goal).sqrMagnitude > 0.0004f) return;
            if (next + step < 0 || next + step >= way.Count)
            {
                step = -step;
                clock = 0f;
                rest = Random.Range(1.5f, 4.5f);
            }
            next += step;
        }
    }

    /// <summary>이름 없는 사람들의 하루. 해가 지면 하나둘 집에 들고 날이 밝으면 다시 나온다.</summary>
    internal sealed class Townsfolk : MonoBehaviour
    {
        private readonly List<GameObject> bodies = new List<GameObject>();
        private float clock;

        public void Add(GameObject body)
        {
            bodies.Add(body);
            Settle(bodies.Count - 1);
        }

        private void Settle(int i)
        {
            if (bodies[i] == null) return;
            bool out_ = NightLamp.Kindled < 0.62f + 0.3f * ((i * 7 % 10) / 10f);        // 사람마다 드는 때가 다르다
            if (bodies[i].activeSelf != out_) bodies[i].SetActive(out_);
        }

        private void Update()
        {
            if ((clock += Time.deltaTime) < 1f) return;
            clock = 0f;
            for (int i = 0; i < bodies.Count; i++) Settle(i);
        }
    }
}
