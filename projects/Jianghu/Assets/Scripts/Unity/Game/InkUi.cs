using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>게임 화면의 붓과 먹 — 색·글꼴·틀·단추. 화면들은 이것만 조합한다.</summary>
    internal static class InkUi
    {
        public static readonly Color Ink = new Color(0.045f, 0.054f, 0.105f, 0.94f);
        public static readonly Color InkSoft = new Color(0.045f, 0.054f, 0.105f, 0.88f);
        public static readonly Color Paper = new Color(0.95f, 0.91f, 0.82f);
        public static readonly Color Faint = new Color(0.79f, 0.77f, 0.73f);
        public static readonly Color Gold = new Color(1f, 0.83f, 0.52f);
        public static readonly Color Blood = new Color(0.84f, 0.25f, 0.20f);
        public static readonly Color Jade = new Color(0.53f, 0.85f, 0.75f);
        public static readonly Color Sky = new Color(0.38f, 0.60f, 0.86f);

        private static Font serif;
        private static readonly System.Collections.Generic.Dictionary<string, Sprite> frames = new();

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

        // 양쪽 끝의 회문과 구름은 고정하고 그 사이의 직선만 늘린다.
        internal static Sprite Frame(string key)
        {
            if (frames.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            Texture2D tex = Resources.Load<Texture2D>("Ui/" + key);
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            (int x, int y) = key switch
            {
                "Plate" => (46, 30),
                "Glyph" => (18, 18),
                "Meter" => (8, 6),
                "Quiet" or "Light" => (12, 13),
                "Cursor" => (0, 0),
                _ => (22, 20)
            };
            return frames[key] = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(x, y, x, y));
        }

        public static Image Panel(Transform parent, string name, Color fill, string key = "Panel")
        {
            Image back = Fill(parent, name, fill, true);
            back.sprite = Frame(key);
            if (back.sprite != null) back.color = new Color(1, 1, 1, fill.a);
            back.type = Image.Type.Sliced;
            return back;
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
            Image back = Panel(parent, name, Ink, strong ? "Light" : "Quiet");
            var button = back.gameObject.AddComponent<InkButton>();
            button.targetGraphic = back;
            button.transition = Selectable.Transition.None;
            Image cursor = Fill(back.transform, "Cursor", Color.white);
            cursor.sprite = Frame("Cursor");
            Pin(cursor.gameObject, 0, 0.5f, 5, 0, 32, 16);
            button.Style(cursor, strong);
            button.onClick.AddListener(() => Sound.Play(strong ? "confirm" : "page", strong ? 0.5f : 0.8f));
            button.onClick.AddListener(onClick);

            Text text = Label(back.transform, "Text", label, size, strong ? Gold : Paper, TextAnchor.MiddleCenter);
            Place(text.gameObject, 0, 0, 1, 1, 14, 4, 14, 4);
            return button;
        }

        /// <summary>판 안에서 위아래로 굴리는 목록. 줄을 다 놓은 뒤 돌려받은 것의 높이(sizeDelta.y)를 정한다.</summary>
        public static RectTransform Scroll(Transform parent, string name)
        {
            // 투명한 그림을 깔아야 줄 사이의 빈 자리에서도 휠과 끌기가 먹는다.
            Image view = Fill(parent, name, Color.clear, true);
            Place(view.gameObject, 0, 0, 1, 1, 0, 14, 0, 14);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform rows = Place(Group(view.transform, "Rows"), 0, 1, 1, 1);
            rows.pivot = new Vector2(0.5f, 1f);

            Image track = Fill(view.transform, "Track", new Color(1f, 1f, 1f, 0.07f), true);
            Place(track.gameObject, 1, 0, 1, 1, -13, 12, 7, 12);
            Image grip = Fill(track.transform, "Grip", new Color(Gold.r, Gold.g, Gold.b, 0.6f), true);
            Place(grip.gameObject, 0, 0, 1, 1);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = grip.rectTransform;
            bar.targetGraphic = grip;

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view.rectTransform;
            scroll.content = rows;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 44f;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return rows;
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
            Image back = Panel(parent, name, Ink, "Meter");
            back.raycastTarget = false;
            Transform track = Group(back.transform, "Track").transform;
            Place(track.gameObject, 0, 0, 1, 1, 6, 3, 6, 3);
            Image late = Fill(track, "Late", new Color(1f, 0.93f, 0.78f, 0.75f));
            Image fill = Fill(track, "Fill", color);
            Place(late.gameObject, 0, 0, 1, 1);
            Place(fill.gameObject, 0, 0, 1, 1);
            var gauge = back.gameObject.AddComponent<Gauge>();
            gauge.Bind(fill.rectTransform, late.rectTransform);
            return gauge;
        }
    }

    // uGUI가 정한 선택 상태만 따라가므로 키보드와 마우스의 표식이 같다.
    internal sealed class InkButton : Button
    {
        private Image cursor;
        private bool strong;

        public void Style(Image mark, bool emphasis)
        {
            cursor = mark;
            strong = emphasis;
            DoStateTransition(currentSelectionState, true);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (cursor == null || image == null) return;
            bool active = state != SelectionState.Normal && state != SelectionState.Disabled;
            if (active && !cursor.gameObject.activeSelf && !instant) Sound.Play("cursor", 0.6f);
            cursor.gameObject.SetActive(active);
            image.sprite = InkUi.Frame(active || (strong && state != SelectionState.Disabled) ? "Light" : "Quiet");
            image.color = state == SelectionState.Pressed ? InkUi.Gold :
                state == SelectionState.Disabled ? new Color(0.70f, 0.74f, 0.81f, 0.84f) :
                new Color(1, 1, 1, active ? 1f : 0.94f);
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
