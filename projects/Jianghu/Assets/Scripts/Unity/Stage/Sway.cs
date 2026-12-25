using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>얻어맞은 허수아비. 맞은 쪽으로 젖혀졌다가 흔들리며 돌아온다.</summary>
    internal sealed class Sway : MonoBehaviour
    {
        private const float Span = 0.9f, Lean = 15f;
        private float left, side;
        private Quaternion rest;

        public static void Knock(Transform body, bool right)
        {
            Sway sway = body.GetComponent<Sway>();
            if (sway == null) { sway = body.gameObject.AddComponent<Sway>(); sway.rest = body.localRotation; }
            sway.left = Span;
            sway.side = right ? -1f : 1f;
        }

        private void Update()
        {
            if (left <= 0f) return;
            left = Mathf.Max(0f, left - Time.deltaTime);
            float gone = 1f - left / Span;
            transform.localRotation = rest * Quaternion.Euler(0f, 0f, side * Lean * Mathf.Cos(gone * 19f) * (1f - gone) * (1f - gone));
        }
    }
}
