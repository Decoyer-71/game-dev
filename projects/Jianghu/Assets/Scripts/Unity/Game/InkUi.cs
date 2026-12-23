using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>게임 화면의 붓과 먹 — 색·글꼴·틀·단추. 화면들은 이것만 조합한다.</summary>
    internal static class InkUi
    {
        public static readonly Color Ink = new Color(0.055f, 0.050f, 0.065f, 0.90f);
        public static readonly Color InkSoft = new Color(0.055f, 0.050f, 0.065f, 0.66f);
        public static readonly Color Paper = new Color(0.95f, 0.91f, 0.82f);
        public static readonly Color Faint = new Color(0.72f, 0.68f, 0.60f);
        public static readonly Color Gold = new Color(0.90f, 0.74f, 0.42f);
        public static readonly Color Blood = new Color(0.84f, 0.25f, 0.20f);
        public static readonly Color Jade = new Color(0.36f, 0.70f, 0.56f);
        public static readonly Color Sky = new Color(0.38f, 0.60f, 0.86f);

        private static Font serif;
        private static Sprite frame;

        /// <summary>본명조가 있으면 그것을, 없으면 바탕체를 쓴다. 뒤의 것은 없는 글자를 메운다.</summary>
        public static Font Serif => serif != null ? serif
            : serif = Font.CreateDynamicFontFromOSFont(new[] { "Noto Serif KR", "Batang", "바탕", "Malgun Gothic" }, 32);

        // ─────────────── 자리 ───────────────

        /// <summary>화면 비율(0~1)로 자리를 잡고, 픽셀로 안쪽·바깥쪽을 다듬는다.</summary>
        public static RectTransform Place(GameObject go, float x0, float y0, float x1, float y1, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        /// <summary>한 점에 고정 크기로 놓는다.</summary>
        public static RectTransform Pin(GameObject go, float ax, float ay, float x, float y, float width, float height, float px = 0.5f, float py = 0.5f)
        {
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(ax, ay);
            rect.pivot = new Vector2(px, py);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        public static GameObject Group(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Place(go, 0, 0, 1, 1);
            return go;
        }

        // ─────────────── 그리기 ───────────────

        public static Image Fill(Transform parent, string name, Color color, bool blocksClicks = false)
        {
            var go = new GameObject(name, typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = blocksClicks;
            return image;
        }

        /// <summary>먹빛 바탕에 금실 테두리를 두른 틀.</summary>
        public static Image Panel(Transform parent, string name, Color fill)
        {
            Image back = Fill(parent, name, fill, true);
            Image line = Fill(back.transform, "Frame", new Color(Gold.r, Gold.g, Gold.b, 0.55f));
            line.sprite = Frame();
            line.type = Image.Type.Sliced;
            Place(line.gameObject, 0, 0, 1, 1, 5, 5, 5, 5);
            return back;
        }

        private static Sprite Frame()
        {
            if (frame != null) return frame;
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                int dx = Mathf.Min(x, n - 1 - x), dy = Mathf.Min(y, n - 1 - y);
                bool line = (dx == 0 && dy >= 7) || (dy == 0 && dx >= 7);
                bool corner = (dx == 6 && dy <= 6) || (dy == 6 && dx <= 6) || (dx == 3 && dy == 3);     // 모서리의 꺾임무늬
                tex.SetPixel(x, y, line || corner ? Color.white : Color.clear);
            }
            tex.Apply();
            return frame = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10, 10, 10, 10));
        }

        public static Text Label(Transform parent, string name, string value, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false)
        {
            var go = new GameObject(name, typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = Serif;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = anchor;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.lineSpacing = 1.12f;
            text.text = value;
            return text;
        }

        /// <summary>배경이 밝든 어둡든 읽히도록 글자에 먹선을 두른다.</summary>
        public static Text Outlined(this Text text, float width = 2f)
        {
            var line = text.gameObject.AddComponent<Outline>();
            line.effectColor = new Color(0.03f, 0.02f, 0.04f, 0.9f);
            line.effectDistance = new Vector2(width, -width);
            return text;
        }

        public static Button Button(Transform parent, string name, string label, int size, UnityAction onClick, bool strong = false)
        {
            Image back = Panel(parent, name, strong ? new Color(0.30f, 0.10f, 0.08f, 0.94f) : Ink);
            var button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.9f, 1.75f, 1.5f, 1f);
            colors.pressedColor = new Color(2.6f, 2.2f, 1.7f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.55f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
            button.onClick.AddListener(onClick);

            Text text = Label(back.transform, "Text", label, size, strong ? Gold : Paper, TextAnchor.MiddleCenter);
            Place(text.gameObject, 0, 0, 1, 1, 14, 4, 14, 4);
            return button;
        }

        public static RawImage Picture(Transform parent, string name, Texture texture)
        {
            var go = new GameObject(name, typeof(RawImage));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>차오르는 막대. <see cref="Gauge.Set"/> 으로 값을 준다.</summary>
        public static Gauge Bar(Transform parent, string name, Color color)
        {
            Image back = Fill(parent, name, new Color(0.03f, 0.03f, 0.04f, 0.88f));
            Image late = Fill(back.transform, "Late", new Color(1f, 0.93f, 0.78f, 0.75f));
            Image fill = Fill(back.transform, "Fill", color);
            Place(late.gameObject, 0, 0, 1, 1, 2, 2, 2, 2);
            Place(fill.gameObject, 0, 0, 1, 1, 2, 2, 2, 2);
            var gauge = back.gameObject.AddComponent<Gauge>();
            gauge.Bind(fill.rectTransform, late.rectTransform);
            return gauge;
        }
    }

    /// <summary>막대 하나. 줄 때는 흰 자취가 뒤늦게 따라온다 — 얼마나 맞았는지가 보인다.</summary>
    internal sealed class Gauge : MonoBehaviour
    {
        private RectTransform fill, late;
        private float shown = 1f, target = 1f;

        public void Bind(RectTransform fillRect, RectTransform lateRect) { fill = fillRect; late = lateRect; }

        public void Set(float ratio, bool now = false)
        {
            target = Mathf.Clamp01(ratio);
            if (now || target > shown) shown = target;
            Draw();
        }

        private void Update()
        {
            if (Mathf.Approximately(shown, target)) return;
            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 0.6f);
            Draw();
        }

        private void Draw()
        {
            fill.anchorMax = new Vector2(target, 1f);
            late.anchorMax = new Vector2(shown, 1f);
            fill.gameObject.SetActive(target > 0.001f);
            late.gameObject.SetActive(shown > 0.001f);
        }
    }
}
