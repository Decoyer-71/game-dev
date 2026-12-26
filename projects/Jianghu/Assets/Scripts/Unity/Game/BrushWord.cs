using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 먹방울이 떨어져 터지며 찍히는 붓글씨. 무공 이름처럼 싸움에서 크게 외치는 말은 모두 이것으로 쓴다.
    /// 글자 그림은 <c>Resources/Ui/brush.png</c>(열여덟 칸씩), 차례는 <c>brush_letters.txt</c>, 터지는 먹은 <c>brush_burst.png</c>(여섯 순간)다.
    /// 그림에 없는 글자는 굵은 고딕으로 섞여 나온다. 이름에 새 글자가 생기면 <c>BrushLetterTests</c> 가 잡는다.
    /// </summary>
    internal sealed class BrushWord : MonoBehaviour
    {
        private const int Columns = 18, BurstColumns = 3, BurstRows = 2;

        /// <summary>글자 하나가 내려앉는 시간과, 터진 먹이 다 퍼지는 시간(초).</summary>
        private const float Fall = 0.09f, Spread = 0.26f;

        private static string letters;
        private static Texture2D sheet, burst;

        private sealed class Stroke
        {
            public Graphic Letter;
            public RawImage Blot, Rim;
            public RectTransform[] Drops;
            public Vector2[] Ways;
            public float Born, Turn;
            public Color Ink;
        }

        private readonly List<Stroke> strokes = new List<Stroke>();
        private float clock, size, leaveAt = -1f, leaveFor;
        private CanvasGroup group;

        /// <summary>모든 글자가 내려앉는 데 걸리는 시간.</summary>
        public float Seconds { get; private set; }

        /// <param name="size">글자 한 칸의 크기.</param>
        /// <param name="gap">글자와 글자 사이의 시간.</param>
        /// <param name="rim">터진 먹 가장자리에 도는 빛.</param>
        /// <param name="blot">먹이 터지는 크기(글자의 배). 0 이면 글자만 찍힌다.</param>
        public static BrushWord Write(Transform parent, string word, float size, Color ink, Color rim, float gap = 0.07f, float blot = 2.1f)
        {
            if (sheet == null)
            {
                sheet = Resources.Load<Texture2D>("Ui/brush");
                burst = Resources.Load<Texture2D>("Ui/brush_burst");
                TextAsset list = Resources.Load<TextAsset>("Ui/brush_letters");
                letters = list == null ? "" : list.text.Trim();
            }
            GameObject go = InkUi.Group(parent, "BrushWord");
            var made = go.AddComponent<BrushWord>();
            made.group = go.AddComponent<CanvasGroup>();
            made.group.blocksRaycasts = false;
            made.size = size;
            made.Compose(word, ink, rim, gap, blot);
            return made;
        }

        private void Compose(string word, Color ink, Color rim, float gap, float blot)
        {
            float step = size * 0.86f, wide = 0f;
            foreach (char c in word) wide += c == ' ' ? step * 0.4f : step;
            InkUi.Pin(gameObject, 0.5f, 0.5f, 0, 0, wide, size);
            // 터진 먹이 이웃 글자를 덮지 않도록 먹을 모두 깔고 그 위에 글자를 쓴다.
            Transform under = InkUi.Group(transform, "Ink").transform, over = InkUi.Group(transform, "Letters").transform;
            float x = -wide * 0.5f, born = 0f;
            foreach (char c in word)
            {
                if (c == ' ') { x += step * 0.4f; continue; }
                x += step * 0.5f;
                var stroke = new Stroke { Born = born, Ink = ink, Turn = Random.Range(0f, 360f) };
                Vector2 at = new Vector2(x, Random.Range(-0.04f, 0.04f) * size);
                if (blot > 0f && burst != null)
                {
                    stroke.Rim = Blot(under, at, size * blot * 1.08f, new Color(rim.r, rim.g, rim.b, 0.55f), stroke.Turn);
                    stroke.Rim.transform.SetAsFirstSibling();
                    stroke.Blot = Blot(under, at, size * blot, new Color(0.03f, 0.028f, 0.03f, 0.96f), stroke.Turn);
                    stroke.Drops = new RectTransform[5];
                    stroke.Ways = new Vector2[5];
                    for (int i = 0; i < stroke.Drops.Length; i++)
                    {
                        RawImage drop = Blot(under, at, size * Random.Range(0.25f, 0.6f), new Color(0.03f, 0.028f, 0.03f, 1f), Random.Range(0f, 360f));
                        drop.uvRect = Moment(0);
                        stroke.Drops[i] = drop.rectTransform;
                        stroke.Ways[i] = Random.insideUnitCircle.normalized * size * Random.Range(0.8f, 1.7f);
                    }
                }
                stroke.Letter = Letter(over, c, at, ink);
                strokes.Add(stroke);
                x += step * 0.5f;
                born += gap;
            }
            Seconds = born + Fall;
            Update();
        }

        private Graphic Letter(Transform parent, char c, Vector2 at, Color ink)
        {
            int index = letters.IndexOf(c);
            if (index >= 0 && sheet != null)
            {
                int rows = sheet.height / (sheet.width / Columns);
                RawImage drawn = InkUi.Picture(parent, "Letter", sheet);
                drawn.uvRect = new Rect(index % Columns / (float)Columns, 1f - (index / Columns + 1f) / rows, 1f / Columns, 1f / rows);
                drawn.color = ink;
                InkUi.Pin(drawn.gameObject, 0.5f, 0.5f, at.x, at.y, size, size);
                return drawn;
            }
            Text plain = InkUi.Label(parent, "Letter", c.ToString(), Mathf.RoundToInt(size * 0.74f), ink, TextAnchor.MiddleCenter, true);
            InkUi.Pin(plain.gameObject, 0.5f, 0.5f, at.x, at.y, size * 1.2f, size * 1.2f);
            return plain;
        }

        private static RawImage Blot(Transform parent, Vector2 at, float size, Color color, float turn)
        {
            RawImage blot = InkUi.Picture(parent, "Blot", burst);
            blot.color = color;
            InkUi.Pin(blot.gameObject, 0.5f, 0.5f, at.x, at.y, size, size);
            blot.transform.localRotation = Quaternion.Euler(0f, 0f, turn);
            return blot;
        }

        private static Rect Moment(int i) => new Rect(i % BurstColumns / (float)BurstColumns, i < BurstColumns ? 0.5f : 0f, 1f / BurstColumns, 1f / BurstRows);

        /// <summary>한 글자만 다른 빛깔로 쓴다.</summary>
        public void Tint(int index, Color ink) => strokes[index].Letter.color = ink;

        /// <summary>먹이 번지며 스러진다.</summary>
        public void Leave(float after = 0f, float seconds = 0.25f)
        {
            leaveAt = clock + after;
            leaveFor = seconds;
        }

        private void Update()
        {
            clock += Tick.Step;
            foreach (Stroke stroke in strokes)
            {
                float t = clock - stroke.Born;
                bool here = t >= 0f;
                stroke.Letter.enabled = here;
                float fall = Mathf.Clamp01(t / Fall), settle = Mathf.Clamp01((t - Fall) / 0.12f);
                stroke.Letter.transform.localScale = Vector3.one * (Mathf.Lerp(2.3f, 0.93f, fall * fall) + 0.07f * settle);
                if (stroke.Blot == null) continue;
                float p = Mathf.Clamp01((t - Fall * 0.6f) / Spread);
                bool wet = t > Fall * 0.6f;
                stroke.Blot.enabled = stroke.Rim.enabled = wet;
                stroke.Blot.uvRect = stroke.Rim.uvRect = Moment(Mathf.Min(4, 1 + (int)(p * 4f)));
                stroke.Blot.transform.localScale = stroke.Rim.transform.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, 1f - (1f - p) * (1f - p));
                float fly = Mathf.Clamp01((t - Fall) / 0.45f), eased = 1f - (1f - fly) * (1f - fly);
                Vector2 from = stroke.Blot.rectTransform.anchoredPosition;
                for (int i = 0; i < stroke.Drops.Length; i++)
                {
                    stroke.Drops[i].gameObject.SetActive(t > Fall);
                    stroke.Drops[i].anchoredPosition = from + stroke.Ways[i] * eased + Vector2.down * (fly * fly * size * 0.5f);
                    stroke.Drops[i].localScale = Vector3.one * (1f - 0.6f * fly);
                }
            }
            if (leaveAt < 0f || clock < leaveAt) return;
            float gone = Mathf.Clamp01((clock - leaveAt) / leaveFor);
            group.alpha = 1f - gone;
            if (gone >= 1f) Destroy(gameObject);
        }
    }
}
