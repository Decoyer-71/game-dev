using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 떨어진 두 자리가 같은 뜻임을 잇는 점선. 빛이 첫 자리에서 끝 자리로 흐르고, 닿으면 두 끝이 함께 반짝인다.
    /// 안내 화면은 시간을 멈춰 두므로 멈추지 않는 시계를 쓴다.
    /// </summary>
    internal sealed class DottedTrail : MonoBehaviour
    {
        private const float Gap = 15f, Dot = 7f, Speed = 620f, Tail = 150f, Rest = 0.55f;

        private readonly List<Image> dots = new List<Image>();
        private readonly List<(Graphic Graphic, float Low, float High, float At)> ends = new List<(Graphic, float, float, float)>();
        private Color tone;
        private float length, clock;

        /// <param name="corners">꺾이는 자리들. <paramref name="parent"/> 의 왼쪽 위에서 잰다.</param>
        public static DottedTrail Draw(Transform parent, Color tone, params Vector2[] corners)
        {
            var made = new GameObject("Trail", typeof(RectTransform)).AddComponent<DottedTrail>();
            made.transform.SetParent(parent, false);
            InkUi.Pin(made.gameObject, 0f, 1f, 0, 0, 0, 0, 0f, 1f);
            made.tone = tone;
            float left = 0f;
            for (int i = 1; i < corners.Length; i++)
            {
                Vector2 way = corners[i] - corners[i - 1];
                float run = way.magnitude;
                for (; left <= run; left += Gap)
                {
                    Image dot = InkUi.Fill(made.transform, "Dot", tone);
                    dot.raycastTarget = false;
                    Vector2 spot = corners[i - 1] + way * (left / run);
                    InkUi.Pin(dot.gameObject, 0f, 1f, spot.x, spot.y, Dot, Dot, 0.5f, 0.5f);
                    made.dots.Add(dot);
                }
                left -= run;
            }
            made.length = made.dots.Count * Gap;
            made.Update();
            return made;
        }

        /// <summary>빛이 떠날 때와 닿을 때 함께 반짝일 것.</summary>
        public DottedTrail Glint(Graphic graphic, float low, float high, bool far)
        {
            ends.Add((graphic, low, high, far ? 1f : 0f));
            return this;
        }

        private void Update()
        {
            clock += Time.unscaledDeltaTime;
            float round = length / Speed + Rest, now = clock % round * Speed;
            for (int i = 0; i < dots.Count; i++)
            {
                float behind = now - i * Gap, light = behind < 0f ? 0f : Mathf.Clamp01(1f - behind / Tail);
                Color tint = Color.Lerp(tone, Color.white, light * 0.6f);
                tint.a = Mathf.Lerp(0.6f, 1f, light);
                dots[i].color = tint;
                dots[i].rectTransform.localScale = Vector3.one * (1f + light * 0.7f);
            }
            foreach ((Graphic graphic, float low, float high, float at) in ends)
            {
                float since = Mathf.Repeat(now / Speed - at * length / Speed, round);
                Color tint = graphic.color;
                tint.a = Mathf.Lerp(high, low, Mathf.Clamp01(since / 0.6f));
                graphic.color = tint;
            }
        }
    }
}
