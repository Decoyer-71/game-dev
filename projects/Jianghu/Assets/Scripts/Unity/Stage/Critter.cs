using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>마을의 짐승 — 그림 한 장이 제자리 둘레를 깡충거리며 다닌다.</summary>
    internal sealed class Critter : MonoBehaviour
    {
        private Vector3 home, from, to;
        private float roams, clock, seconds, width;

        /// <summary>갈 수 있는 자리인지 묻는다.</summary>
        private System.Func<Vector3, bool> open;

        public static Critter Release(GameObject body, float roams, System.Func<Vector3, bool> open)
        {
            var critter = body.AddComponent<Critter>();
            critter.home = critter.from = critter.to = body.transform.localPosition;
            critter.roams = roams;
            critter.open = open;
            critter.width = 1f;
            critter.seconds = Random.Range(0.6f, 3f);
            return critter;
        }

        /// <summary>그쪽을 본다. 그림은 오른쪽을 보고 그려져 있다.</summary>
        public void Face(bool right) => width = right ? 1f : -1f;

        private void Update()
        {
            clock += Time.deltaTime;
            bool going = (to - from).sqrMagnitude > 0.001f;
            float p = Mathf.Clamp01(clock / seconds), breath = Mathf.Floor(Time.time * 2f + home.x) % 2f * 0.018f;
            Vector3 at = Vector3.Lerp(from, to, p);
            if (going) at.y = Mathf.Abs(Mathf.Sin(p * Mathf.PI * Mathf.Max(1f, Mathf.Round((to - from).magnitude * 2.4f)))) * 0.10f;
            transform.localPosition = at;
            transform.localScale = new Vector3(width, 1f - breath, 1f);
            if (p < 1f) return;
            clock = 0f;
            from = to;
            if (going || roams <= 0f || Random.value < 0.45f) { seconds = Random.Range(0.8f, 3.6f); return; }
            Vector2 turn = Random.insideUnitCircle * roams;
            Vector3 next = home + new Vector3(turn.x, 0f, turn.y);
            if (!open(next) || !open(Vector3.Lerp(from, next, 0.5f))) return;
            to = next;
            Face(to.x > from.x);
            seconds = Mathf.Max(0.3f, (to - from).magnitude / 1.3f);
        }
    }
}
