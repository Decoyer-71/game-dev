using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 지도 두 장. 중원도는 걸어갈 수 있는 곳, 천하도는 강호의 이름난 도시와 문파다.
    /// 자리는 전부 실제 경도와 위도이고, 그림이 담은 범위(<see cref="Sheet"/>)에 맞춰 찍는다.
    /// </summary>
    internal sealed class MapScreen : GameScreen, IVisit
    {
        private const float Width = 1600f, Height = 900f, IconSize = 84f;

        /// <summary>핀 그림에서 얼굴이 들어갈 검은 원의 자리(그림 크기에 대한 비율, 왼쪽 아래부터)와 지름.</summary>
        private static readonly Vector2 PinHole = new Vector2(0.396f, 0.529f), PinSize = new Vector2(83f, 100f);

        /// <summary>지도 그림 한 장과 그 가장자리의 경위도.</summary>
        private sealed class Sheet
        {
            public string Picture;
            public double West, East, South, North;

            public Vector2 At(double longitude, double latitude) => new Vector2((float)((longitude - West) / (East - West)) * Width, (float)((latitude - South) / (North - South)) * Height);
        }

        // 범위는 AgentScripts/map/paint_maps.py 의 RANGE 와 같아야 한다.
        private static readonly Sheet Near = new Sheet { Picture = "mid", West = 109.2, East = 113.7, South = 33.25, North = 35.35 };
        private static readonly Sheet Far = new Sheet { Picture = "china", West = 92, East = 130, South = 20.8, North = 42.2 };

        /// <summary>표식 그림의 순서(<c>Resources/Map/icons</c>).</summary>
        private static readonly string[] Icons = { "도성", "마을", "절", "도관", "세가", "산채", "나루", "묘지" };
        private static readonly Dictionary<string, string> IconOf = new Dictionary<string, string> { { "암자", "절" }, { "산문", "도관" }, { "방파", "산채" }, { "명소", "마을" } };

        private readonly RawImage paper;
        private readonly RectTransform sheet, slip;
        private readonly Text title, note;
        private readonly Button toggle;
        private readonly List<Rect> taken = new List<Rect>();
        private bool wide, done;
        private RectTransform hero;

        /// <summary>고른 이웃. 고르지 않고 닫았으면 null.</summary>
        public string Target { get; private set; }

        public MapScreen(GameApp app) : base(app, "Map")
        {
            Image back = InkUi.Fill(Root, "Back", new Color(0.05f, 0.045f, 0.04f), true);
            InkUi.Place(back.gameObject, 0, 0, 1, 1);
            paper = InkUi.Picture(Root, "Paper", null);
            sheet = InkUi.Pin(paper.gameObject, 0.5f, 0.5f, 0, 0, Width, Height);
            paper.gameObject.AddComponent<RectMask2D>();

            RawImage corner = InkUi.Picture(Root, "Corner", Resources.Load<Texture2D>("Ui/corner"));
            InkUi.Pin(corner.gameObject, 0f, 1f, 0, 0, 430, 330, 0f, 1f);
            title = InkUi.Label(Root, "Title", "", 50, InkUi.Paper, TextAnchor.UpperLeft, true);
            InkUi.Pin(title.gameObject, 0f, 1f, 34, -20, 300, 70, 0f, 1f);
            Image card = InkUi.Panel(Root, "Slip", InkUi.Ink);
            card.raycastTarget = false;
            slip = card.rectTransform;
            note = InkUi.Label(card.transform, "Note", "", 21, InkUi.Paper, TextAnchor.UpperLeft);
            InkUi.Place(note.gameObject, 0, 0, 1, 1, 34, 20, 26, 26);
            toggle = InkUi.Button(Root, "Sheet", "", 24, () => { wide = !wide; Draw(); }, true);
            InkUi.Pin(toggle.gameObject, 1f, 0f, -234, 26, 210, 60, 1f, 0f);
            Button close = InkUi.Button(Root, "Close", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 0f, -26, 26, 190, 60, 1f, 0f);
            Draw();
        }

        private void Draw()
        {
            Sheet shown = wide ? Far : Near;
            Texture2D picture = Resources.Load<Texture2D>("Map/" + shown.Picture);
            paper.texture = picture;
            UiFactory.Clear(sheet);
            taken.Clear();
            title.text = wide ? "천하도" : "중원도";
            toggle.GetComponentInChildren<Text>().text = wide ? "중원도 보기" : "천하도 보기";
            if (wide) { InkUi.Pin(slip.gameObject, 1f, 0f, -26, 108, 390, 300, 1f, 0f); DrawWorld(); }
            else { InkUi.Pin(slip.gameObject, 0f, 0f, 24, 24, 430, 218, 0f, 0f); DrawNear(); }

            Place here = App.Library.Places[App.State.Place];
            RawImage pin = InkUi.Picture(sheet, "Hero", Resources.Load<Texture2D>("Map/pin"));
            hero = InkUi.Pin(pin.gameObject, 0f, 0f, 0, 0, PinSize.x, PinSize.y, PinHole.x, 0.04f);
            hero.localScale = Vector3.one * (wide ? 0.8f : 1.1f);
            Image hole = InkUi.Fill(pin.transform, "Hole", Color.white);
            hole.sprite = InkUi.Frame("disc");
            hole.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            InkUi.Pin(hole.gameObject, PinHole.x, PinHole.y, 0, 0, 34, 34);
            RawImage face = InkUi.Picture(hole.transform, "Face", Jianghu.Unity.Stage.DotSheet.LoadFace(App.HeroFace));
            InkUi.Pin(face.gameObject, 0.5f, 0.5f, 0, -2, 40, 40);
            hero.anchoredPosition = shown.At(here.Longitude, here.Latitude) + Vector2.up * Rise;
        }

        /// <summary>핀 끝이 표식의 지붕에 닿는 높이.</summary>
        private float Rise => wide ? 12f : 30f;

        // ─────────────── 중원도 ───────────────

        private void DrawNear()
        {
            JourneyState state = App.State;
            StoryLibrary library = App.Library;
            Place here = library.Places[state.Place];
            note.text = "현재 위치 — " + here.Name + "\n이웃한 곳을 고르면 출발\n\n금빛 별 — 본줄기 사건\n은빛 별 — 의뢰와 곁가지";
            foreach (Place a in library.Places.Values)
                foreach (string to in a.Roads.Keys)
                    if (string.CompareOrdinal(a.Name, to) < 0) Road(a, library.Places[to]);

            foreach (Place place in library.Places.Values)
            {
                Vector2 at = Near.At(place.Longitude, place.Latitude);
                Icon(place.Kind, at, IconSize);
                bool current = place == here, near = here.Roads.TryGetValue(place.Name, out int days);
                string name = place.Name;
                string label = name + (current ? "" : near ? " · " + days + "일" : "");
                Button button = InkUi.Button(sheet, "Go " + name, label, 21, () => Target = name, near);
                float width = label.Length * 19 + 40;
                InkUi.Pin(button.gameObject, 0f, 0f, at.x, at.y - IconSize * 0.42f, width, 40, 0.5f, 1f);
                button.interactable = near;
                float beside = at.x - width * 0.5f - 14f;
                if (library.HasStory(state, name, false)) { Star(beside, at.y - IconSize * 0.42f - 20f, Color.white); beside -= 32f; }
                if (library.HasStory(state, name, true)) Star(beside, at.y - IconSize * 0.42f - 20f, new Color(0.80f, 0.90f, 1f), true);
                Button face = InkUi.Fill(sheet, "Icon " + name, Color.clear, true).gameObject.AddComponent<Button>();
                InkUi.Pin(face.gameObject, 0f, 0f, at.x, at.y, IconSize, IconSize);
                face.onClick.AddListener(() => { if (near) Target = name; else note.text = name + " · " + place.Kind + "\n\n" + place.Description; });
            }
        }

        private void Star(float x, float y, Color tint, bool pale = false)
        {
            RawImage star = InkUi.Picture(sheet, "Star", Resources.Load<Texture2D>(pale ? "Map/star2" : "Map/star"));
            star.color = tint;
            InkUi.Pin(star.gameObject, 0f, 0f, x, y, 36, 36);
        }

        private static Vector2 Along(Place a, Place b, float t)
        {
            Vector2 from = Near.At(a.Longitude, a.Latitude), to = Near.At(b.Longitude, b.Latitude);
            // 어느 쪽에서 가도 같은 길이 되도록 이름 순서로 굽는 쪽을 정한다
            float side = string.CompareOrdinal(a.Name, b.Name) < 0 ? 1f : -1f;
            return Vector2.Lerp(from, to, t) + Vector2.Perpendicular(to - from) * (0.09f * side * Mathf.Sin(t * Mathf.PI));
        }

        private void Road(Place a, Place b)
        {
            int steps = Mathf.Max(3, (int)((Near.At(a.Longitude, a.Latitude) - Near.At(b.Longitude, b.Latitude)).magnitude / 17f));
            for (int i = 1; i < steps; i++)
            {
                float t = i / (float)steps;
                Image dash = InkUi.Fill(sheet, "Road", new Color(0.13f, 0.10f, 0.08f, 0.85f));
                Vector2 at = Along(a, b, t), way = Along(a, b, t + 0.01f) - at;
                InkUi.Pin(dash.gameObject, 0f, 0f, at.x, at.y, 9, 4).localRotation = Quaternion.FromToRotation(Vector3.right, way);
            }
        }

        // ─────────────── 천하도 ───────────────

        private void DrawWorld()
        {
            note.text = "이름난 도시와 문파.\n아직 길이 열리지 않은 곳은 풍문만 전해진다.\n\n표식을 고르면 풍문 표시";
            foreach (Place place in App.Library.Places.Values) taken.Add(Box(Far.At(place.Longitude, place.Latitude), 20f, 20f));
            foreach (Landmark each in App.Library.Landmarks) taken.Add(Box(Far.At(each.Longitude, each.Latitude), 34f, 34f));
            foreach (Landmark each in App.Library.Landmarks)
            {
                Landmark mark = each;
                Pinned(mark.Kind, mark.Name, Far.At(mark.Longitude, mark.Latitude), 44f, false, () => note.text = mark.Name + " · " + mark.Kind + "\n\n" + mark.About);
            }
            foreach (Place each in App.Library.Places.Values)
            {
                Place place = each;
                if (place.Kind == "도성" || place.Kind == "산문") Pinned(place.Kind, place.Name, Far.At(place.Longitude, place.Latitude), 40f, true, () => note.text = place.Name + " · " + place.Kind + "\n\n" + place.Description);
            }
        }

        private void Pinned(string kind, string name, Vector2 at, float size, bool reachable, UnityEngine.Events.UnityAction act)
        {
            Icon(kind, at, size);
            float wide = name.Length * 17f + 14f;
            const float high = 24f;
            // 이름은 빈 자리를 찾아 아래 · 위 · 오른쪽 · 왼쪽 차례로 놓는다
            Vector2[] tries = { new Vector2(0, -size * 0.5f - 11f), new Vector2(0, size * 0.5f + 11f), new Vector2(size * 0.5f + wide * 0.5f, 0), new Vector2(-size * 0.5f - wide * 0.5f, 0), new Vector2(0, -size * 0.5f - 32f), new Vector2(0, size * 0.5f + 32f) };
            Rect spot = Box(at + tries[0], wide, high);
            foreach (Vector2 off in tries)
            {
                Rect box = Box(at + off, wide, high);
                if (taken.Exists(t => t.Overlaps(box))) continue;
                spot = box;
                break;
            }
            taken.Add(spot);
            Image plate = InkUi.Fill(sheet, "Name", new Color(0.05f, 0.045f, 0.04f, 0.90f));
            InkUi.Pin(plate.gameObject, 0f, 0f, spot.center.x, spot.center.y, wide, high);
            Text label = InkUi.Label(plate.transform, "Word", name, 16, reachable ? InkUi.Gold : InkUi.Paper, TextAnchor.MiddleCenter);
            InkUi.Place(label.gameObject, 0, 0, 1, 1, -8, 0, -8, 0);
            Button face = InkUi.Fill(sheet, "Mark " + name, Color.clear, true).gameObject.AddComponent<Button>();
            InkUi.Pin(face.gameObject, 0f, 0f, at.x, at.y, size + 14f, size + 14f);
            face.onClick.AddListener(act);
        }

        private static Rect Box(Vector2 center, float wide, float high) => new Rect(center.x - wide * 0.5f, center.y - high * 0.5f, wide, high);

        private void Icon(string kind, Vector2 at, float size)
        {
            int which = System.Array.IndexOf(Icons, IconOf.TryGetValue(kind, out string same) ? same : kind);
            RawImage icon = InkUi.Picture(sheet, "Kind", Resources.Load<Texture2D>("Map/icons"));
            icon.uvRect = new Rect(Mathf.Max(0, which) / (float)Icons.Length, 0f, 1f / Icons.Length, 1f);
            InkUi.Pin(icon.gameObject, 0f, 0f, at.x, at.y, size, size);
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && Target == null && !Dismissed(KeyCode.M)) yield return null;
            if (Target == null) yield break;
            Place from = App.Library.Places[App.State.Place], to = App.Library.Places[Target];
            float seconds = 0.6f + from.Roads[Target] * 0.35f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float hop = Mathf.Abs(Mathf.Sin(t * 9f)) * 6f;
                hero.anchoredPosition = Along(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)) + new Vector2(0f, Rise + hop);
                yield return null;
            }
            yield return App.Cover();
        }
    }
}
