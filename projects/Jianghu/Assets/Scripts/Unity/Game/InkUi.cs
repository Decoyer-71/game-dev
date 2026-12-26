using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Jianghu.Core.Martial;

namespace Jianghu.Unity.Game
{
    /// <summary>게임 화면의 붓과 먹 — 색·글꼴·틀·단추. 화면들은 이것만 조합한다.</summary>
    internal static class InkUi
    {
        // 어두운 바탕(먹) 위에서 쓰는 색
        public static readonly Color Ink = new Color(0.040f, 0.037f, 0.036f, 0.94f);
        public static readonly Color InkSoft = new Color(0.040f, 0.037f, 0.036f, 0.88f);
        public static readonly Color Paper = new Color(0.96f, 0.95f, 0.92f);
        public static readonly Color Faint = new Color(0.74f, 0.73f, 0.70f);
        public static readonly Color Gold = new Color(0.93f, 0.77f, 0.44f);
        public static readonly Color Blood = new Color(0.80f, 0.22f, 0.17f);
        public static readonly Color Jade = new Color(0.58f, 0.82f, 0.68f);
        public static readonly Color Sky = new Color(0.45f, 0.65f, 0.88f);

        // 밝은 바탕(수묵 종이, <see cref="Page"/>) 위에서 쓰는 색
        public static readonly Color Black = new Color(0.07f, 0.06f, 0.06f);
        public static readonly Color Ash = new Color(0.37f, 0.35f, 0.33f);
        public static readonly Color Bronze = new Color(0.52f, 0.37f, 0.08f);
        public static readonly Color Moss = new Color(0.10f, 0.40f, 0.20f);
        public static readonly Color Slate = new Color(0.13f, 0.29f, 0.50f);
        public static readonly Color Crimson = new Color(0.62f, 0.12f, 0.09f);

        /// <summary>주인공의 빛깔. 고른 단추, 판 뒤에 어긋난 조각, 목록 화면의 뒤가 모두 이 색을 따른다.</summary>
        public static Color Accent { get; private set; } = HeroTone.Of("마교").Tint;

        public static void Follow(string background) => Accent = HeroTone.Of(background).Tint;

        private static float opened = -1f;
        /// <summary>화면이 막 열렸는가. 이때 세운 조각만 베이듯 펼쳐진다. 줄을 새로 그릴 때마다 펼치면 어지럽다.</summary>
        public static bool Fresh => Time.unscaledTime - opened < 0.02f;
        public static void Open() => opened = Time.unscaledTime;

        private static Font plain, heavy, serif;
        private static readonly System.Collections.Generic.Dictionary<string, Sprite> frames = new();

        /// <summary>반듯한 고딕(본고딕). 게임 안에 들어 있어 어느 컴퓨터에서나 같은 글씨로 보인다.</summary>
        public static Font Plain => plain != null ? plain : plain = Resources.Load<Font>("Fonts/NotoSansKR-Medium");
        public static Font Heavy => heavy != null ? heavy : heavy = Resources.Load<Font>("Fonts/NotoSansKR-Bold");

        /// <summary>게임이 하는 말이 아니라 그 말을 풀어 주는 글의 명조. 보기와 풀이가 나란히 놓일 때 쓴다.</summary>
        public static Font Serif => serif != null ? serif : serif = Resources.Load<Font>("Fonts/NotoSerifKR-SemiBold");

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
            tex.filterMode = FilterMode.Trilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            (int x, int y) = key switch
            {
                "Cursor" or "Wash" or "WashLine" => (0, 0),
                _ => (12, 12)
            };
            return frames[key] = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(x, y, x, y));
        }

        /// <summary>벤 조각 하나. <see cref="Cut.Paper"/> 와 <see cref="Cut.Name"/> 위에는 검은 글씨, 나머지에는 흰 글씨를 쓴다.</summary>
        public static Shard Panel(Transform parent, string name, float alpha = 0.94f, Cut cut = Cut.Slab)
        {
            Shard back = Shard.Make(parent, name, cut, alpha);
            back.raycastTarget = true;
            return back;
        }

        /// <summary>목록 화면의 뒤. 어두운 먹 산을 주인공의 빛깔이 가른다. 글은 종이 조각 위에 쓴다.</summary>
        public static void Page(Transform parent)
        {
            RawImage page = Picture(parent, "Page", Resources.Load<Texture2D>("Ui/page"));
            page.raycastTarget = true;
            page.color = new Color(0.15f, 0.145f, 0.155f);
            Place(page.gameObject, 0, 0, 1, 1);
            var slash = new GameObject("Backcloth", typeof(Backcloth));
            slash.transform.SetParent(parent, false);
            slash.GetComponent<Backcloth>().raycastTarget = false;
            Place(slash, 0, 0, 1, 1);
        }

        /// <summary>화면 제목. 활자를 하나씩 오려 붙인 듯 글자마다 크기와 기울기와 바탕이 다르다.</summary>
        public static void Heading(Transform parent, string title, float x = 34f)
        {
            Tiles(Pin(Group(parent, "Heading"), 0f, 1f, x, -8, 10, 104, 0f, 1f), title, 84f);
        }

        /// <summary>오려 붙인 활자 한 줄. 첫 글자의 크기를 주면 나머지는 그보다 작다. 줄의 길이를 돌려준다.</summary>
        public static float Tiles(Transform row, string title, float most)
        {
            float at = 0f;
            for (int i = 0; i < title.Length; i++)
            {
                if (title[i] == ' ') { at += most * 0.26f; continue; }
                bool first = i == 0, white = i % 3 == 1;
                float size = first ? most : most * (0.69f + title[i] * 7 % 11 * 0.012f);
                var cut = Shard.Make(row, "Tile" + title[i] + i, first ? Cut.Tile : white ? Cut.TileLight : Cut.TileDark, 1f);
                cut.raycastTarget = false;
                Pin(cut.gameObject, 0f, 0.5f, at, title[i] * 13 % 13 - 6f - (first ? 0f : 6f), size, size, 0f, 0.5f).localRotation = Quaternion.Euler(0f, 0f, first ? 5f : title[i] * 5 % 13 - 6f);
                Text letter = Label(cut.transform, "Letter", title[i].ToString(), Mathf.RoundToInt(size * 0.74f), white ? Black : Paper, TextAnchor.MiddleCenter, true);
                letter.horizontalOverflow = HorizontalWrapMode.Overflow;
                Place(letter.gameObject, 0, 0, 1, 1, 0, 2, 0, 0);
                at += size - 3f;
            }
            return at;
        }

        public static InkText Label(Transform parent, string name, string value, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false)
        {
            var go = new GameObject(name, typeof(InkText));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<InkText>();
            text.font = bold ? Heavy : Plain;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.lineSpacing = 1f;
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
            Shard back = Shard.Make(parent, name, Cut.Blade, 1f, strong);
            back.raycastTarget = true;
            var button = back.gameObject.AddComponent<InkButton>();
            button.targetGraphic = back;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => Sound.Play(strong ? "confirm" : "page", strong ? 0.5f : 0.8f));
            button.onClick.AddListener(onClick);

            Text text = Label(back.transform, "Text", label, size, strong ? Gold : Paper, TextAnchor.MiddleCenter);
            Place(text.gameObject, 0, 0, 1, 1, 14, 5, 14, 3);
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

            Image track = Fill(view.transform, "Track", new Color(0.2f, 0.19f, 0.18f, 0.22f), true);
            Place(track.gameObject, 1, 0, 1, 1, -13, 12, 7, 12);
            Image grip = Fill(track.transform, "Grip", new Color(0.16f, 0.14f, 0.13f, 0.85f), true);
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
            ScrollKeep.On(parent, name, scroll);
            return rows;
        }

        /// <summary>아이콘 하나. 그림은 <c>Resources/Ui/icons.png</c> 한 장(8×5)이다.</summary>
        public static RawImage Icon(Transform parent, Glyph glyph)
        {
            RawImage icon = Picture(parent, "Icon", null);
            Draw(icon, glyph);
            return icon;
        }

        public static void Draw(RawImage icon, Glyph glyph)
        {
            Texture2D sheet = Resources.Load<Texture2D>("Ui/icons");
            icon.texture = sheet;
            icon.enabled = sheet != null;
            icon.uvRect = new Rect((int)glyph % 8 / 8f, (4 - (int)glyph / 8) / 5f, 1f / 8f, 1f / 5f);
        }

        /// <summary>아이콘만 있는 단추. 이름은 마우스를 올렸을 때만 옆에 뜬다.</summary>
        public static GlyphButton IconButton(Transform parent, string name, Glyph glyph, string key, string title, float size, UnityAction onClick)
        {
            Image back = Fill(parent, name, Color.clear, true);
            var button = back.gameObject.AddComponent<GlyphButton>();
            button.targetGraphic = back;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            RawImage icon = Icon(back.transform, glyph);
            Place(icon.gameObject, 0, 0, 1, 1, -size * 0.1f, -size * 0.1f, -size * 0.1f, -size * 0.1f);
            if (key.Length > 0) PinKey(back.transform, key, 22f, 1f, 0f, 4, -4, 1f, 0f);
            Text tip = Label(back.transform, "Tip", title, 23, Gold, TextAnchor.MiddleLeft, true).Outlined();
            tip.horizontalOverflow = HorizontalWrapMode.Overflow;
            Pin(tip.gameObject, 1f, 0.5f, 14, 0, 240, 40, 0f, 0.5f);
            button.Bind(icon, tip.gameObject);
            button.onClick.AddListener(() => Sound.Play("page", 0.8f));
            button.onClick.AddListener(onClick);
            return button;
        }

        /// <summary>한 낱말을 담은 작은 패. 글로 이어 쓰지 않고 늘어놓을 때 쓴다. 왼쪽 아래가 기준이고, 다음 패가 설 x 를 돌려준다.</summary>
        public static float Chip(Transform parent, string word, float x, float y, Color color, float height = 30f)
        {
            Image back = Skew.On(Fill(parent, "Chip " + word, new Color(color.r, color.g, color.b, 0.20f)), 0.3f);
            Image edge = Skew.On(Fill(back.transform, "Edge", new Color(color.r, color.g, color.b, 0.95f)), 0.3f);
            Place(edge.gameObject, 0, 0, 0, 1, 0, 0, -3, 0);
            Text text = Label(back.transform, "Word", word, Mathf.RoundToInt(height * 0.7f), color, TextAnchor.MiddleCenter, true);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(text.gameObject, 0, 0, 1, 1, 3);
            float width = text.preferredWidth + 25f;
            Pin(back.gameObject, 0f, 0f, x, y, width, height, 0f, 0f);
            return x + width + 8f;
        }

        /// <summary>위태로움을 알리는 패. 숨 쉬듯 밝아졌다 어두워진다. 자리는 부르는 쪽이 정하고, 처음에는 꺼져 있다.</summary>
        public static GameObject Alarm(Transform parent, string name, string word, Color color)
        {
            Image back = Skew.On(Fill(parent, name, color), 0.3f);
            Text text = Label(back.transform, "Word", word, 24, Color.white, TextAnchor.MiddleCenter, true).Outlined();
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(text.gameObject, 0, 0, 1, 1);
            back.gameObject.AddComponent<Breathing>();
            back.gameObject.SetActive(false);
            return back.gameObject;
        }

        /// <summary>자판 글쇠 하나. 아이콘 귀퉁이에 붙인다. 이름이 긴 글쇠는 글 대신 그 글쇠의 그림을 새긴다.</summary>
        public static GameObject Key(Transform parent, string key, float size = 26f)
        {
            InkMark cap = InkMark.Make(parent, Mark.Cap, Color.white);
            cap.name = "Key";
            Mark? drawn = key == "Space" ? Mark.Space : key == "Shift" ? Mark.Shift : key == "Pad" ? Mark.Pad : (Mark?)null;
            float wide = key == "Space" ? size * 1.9f : size;
            if (drawn.HasValue) Place(InkMark.Make(cap.transform, drawn.Value, Paper).gameObject, 0, 0, 1, 1);
            else
            {
                Text letter = Label(cap.transform, "Letter", key, Mathf.RoundToInt(size * (key.Length > 1 ? 0.54f : 0.68f)), Paper, TextAnchor.MiddleCenter, true);
                letter.horizontalOverflow = HorizontalWrapMode.Overflow;
                Place(letter.gameObject, 0, 0, 1, 1, 0, 1);
                wide = Mathf.Max(size, size * 0.5f + letter.preferredWidth);
            }
            cap.rectTransform.sizeDelta = new Vector2(wide, size);
            return cap.gameObject;
        }

        /// <summary>글쇠를 제 너비대로 한 점에 놓는다.</summary>
        public static RectTransform PinKey(Transform parent, string key, float size, float ax, float ay, float x, float y, float px = 0.5f, float py = 0.5f)
        {
            GameObject cap = Key(parent, key, size);
            return Pin(cap, ax, ay, x, y, cap.GetComponent<RectTransform>().sizeDelta.x, size, px, py);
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
            Image back = Panel(parent, name, 1f, Cut.Meter);
            back.raycastTarget = false;
            Transform track = Group(back.transform, "Track").transform;
            Place(track.gameObject, 0, 0, 1, 1, 6, 3, 6, 3);
            Image late = Skew.On(Fill(track, "Late", new Color(1f, 0.93f, 0.78f, 0.75f)), 0.9f);
            Image fill = Skew.On(Fill(track, "Fill", color), 0.9f);
            Place(late.gameObject, 0, 0, 1, 1);
            Place(fill.gameObject, 0, 0, 1, 1);
            var gauge = back.gameObject.AddComponent<Gauge>();
            gauge.Bind(fill.rectTransform, late.rectTransform);
            return gauge;
        }
    }

    /// <summary>
    /// 목록이 굴러 있던 자리를 기억한다. 화면들은 하나를 팔거나 고를 때마다 목록을 지우고 새로 그리므로, 그때 맨 위로 튀지 않게 있던 자리로 되돌린다.
    /// </summary>
    internal sealed class ScrollKeep : MonoBehaviour
    {
        private readonly System.Collections.Generic.Dictionary<string, float> places = new System.Collections.Generic.Dictionary<string, float>();

        public static void On(Transform parent, string name, ScrollRect scroll)
        {
            if (!parent.TryGetComponent(out ScrollKeep keep)) keep = parent.gameObject.AddComponent<ScrollKeep>();
            RectTransform rows = scroll.content;
            if (keep.places.TryGetValue(name, out float at)) rows.anchoredPosition = new Vector2(rows.anchoredPosition.x, at);          // 줄이 줄었으면 ScrollRect 가 끝에 맞춰 준다
            scroll.onValueChanged.AddListener(_ => { if (scroll.transform.parent == parent) keep.places[name] = rows.anchoredPosition.y; });
        }

        /// <summary>다른 것을 펼칠 때는 맨 위에서 시작한다.</summary>
        public static void Forget(Transform parent)
        {
            if (parent.TryGetComponent(out ScrollKeep keep)) keep.places.Clear();
        }
    }

    /// <summary>아이콘 단추. 올리면 커지고 이름이 뜬다. 못 쓰면 흐려진다.</summary>
    internal sealed class GlyphButton : Button
    {
        private RawImage icon;
        private GameObject tip;

        public void Bind(RawImage picture, GameObject title)
        {
            icon = picture;
            tip = title;
            DoStateTransition(currentSelectionState, true);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (icon == null) return;
            bool over = state == SelectionState.Highlighted || state == SelectionState.Pressed;
            if (tip != null) tip.SetActive(over);
            icon.color = state == SelectionState.Disabled ? new Color(0.55f, 0.58f, 0.66f, 0.55f) : Color.white;
            transform.localScale = Vector3.one * (state == SelectionState.Pressed ? 0.95f : over ? 1.1f : 1f);
        }
    }

    /// <summary>벤 조각 단추. uGUI 가 정한 선택 상태만 따라가므로 자판과 마우스의 표식이 같다. 고르면 기울며 커진다.</summary>
    internal sealed class InkButton : Button
    {
        private bool lit;

        /// <summary>불은 하나만 켜진다. 마우스가 올라온 단추가 자판이 짚고 있던 자리를 넘겨받는다.</summary>
        public override void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events != null && IsInteractable() && events.currentSelectedGameObject != null && events.currentSelectedGameObject != gameObject)
                events.SetSelectedGameObject(events.currentSelectedGameObject.transform.parent == transform.parent ? gameObject : null);
        }

        /// <summary>자판이 다른 단추로 옮겨 갔으면 마우스가 아직 올라와 있어도 불을 끈다.</summary>
        public override void OnDeselect(UnityEngine.EventSystems.BaseEventData eventData)
        {
            base.OnDeselect(eventData);
            if (IsHighlighted()) DoStateTransition(SelectionState.Normal, false);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (!(image is Shard shard)) return;
            bool on = state != SelectionState.Normal && state != SelectionState.Disabled;
            if (on && !lit && !instant) Sound.Play("cursor", 0.6f);
            lit = on;
            shard.Light(on, state == SelectionState.Pressed, state == SelectionState.Disabled);
            Rect r = shard.rectTransform.rect;
            // 긴 줄은 조금만 기울인다. 끝이 이웃 줄을 덮지 않게.
            transform.localRotation = Quaternion.Euler(0f, 0f, on ? Mathf.Min(1.6f, 260f / Mathf.Max(120f, r.width)) : 0f);
            transform.localScale = Vector3.one * (state == SelectionState.Pressed ? 0.98f : on ? 1.03f : 1f);
        }
    }

    /// <summary>막대 하나. 줄 때는 흰 자취가 뒤늦게 따라온다 — 얼마나 맞았는지가 보인다.</summary>
    internal sealed class Gauge : MonoBehaviour
    {
        private RectTransform fill, late;
        private float shown = 1f, target = 1f;

        public void Bind(RectTransform fillRect, RectTransform lateRect) { fill = fillRect; late = lateRect; }

        /// <summary>그릇에 담긴 것(<see cref="Relics.Vessel"/>). 폭 대신 셰이더의 수위를 움직인다.</summary>
        public void Bind(Graphic liquid, Material stuff) { inside = liquid; vessel = stuff; }
        private Graphic inside;
        private Material vessel;

        private void OnDestroy() { if (vessel != null) Destroy(vessel); }

        public void Tint(Color color)
        {
            if (inside != null) inside.color = color;
            else fill.GetComponent<Image>().color = color;
        }

        public void Set(float ratio, bool now = false)
        {
            target = Mathf.Clamp01(ratio);
            if (now || target > shown) shown = target;
            Draw();
        }

        /// <summary>지금(<paramref name="now"/>)에서 어디까지 찰지(<paramref name="then"/>)를 밝게 미리 보인다. 움직이지 않는다.</summary>
        public void Preview(float now, float then)
        {
            target = Mathf.Clamp01(now);
            shown = Mathf.Clamp01(then);
            Draw();
            enabled = false;
        }

        private void Update()
        {
            if (Mathf.Approximately(shown, target)) return;
            shown = Mathf.MoveTowards(shown, target, Tick.Step * 0.6f);
            Draw();
        }

        private void Draw()
        {
            if (vessel != null)
            {
                // 마스크 안에 놓이면 그리는 재질이 복사본이다. 둘 다에 적는다.
                foreach (Material each in new[] { vessel, inside.materialForRendering }) { each.SetFloat("_Fill", target); each.SetFloat("_Late", shown); }
                return;
            }
            fill.anchorMax = new Vector2(target, 1f);
            late.anchorMax = new Vector2(shown, 1f);
            fill.gameObject.SetActive(target > 0.001f);
            late.gameObject.SetActive(shown > 0.001f);
        }
    }
}
