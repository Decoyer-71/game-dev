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
        private const float Width = 1290f, Height = 800f, IconSize = 74f;
        private static readonly Color MapInk = new Color(0.17f, 0.11f, 0.08f);

        /// <summary>지도 그림 한 장과 그 안에서 보여 줄 범위(도).</summary>
        private sealed class Sheet
        {
            public string Picture;
            public double West, East, South, North;                 // 그림 전체
            public double Left, Right, Bottom, Top;                 // 화면에 보이는 만큼

            public Rect Crop() => new Rect((float)((Left - West) / (East - West)), (float)((Bottom - South) / (North - South)), (float)((Right - Left) / (East - West)), (float)((Top - Bottom) / (North - South)));
            public Vector2 At(double longitude, double latitude) => new Vector2((float)((longitude - Left) / (Right - Left)) * Width, (float)((latitude - Bottom) / (Top - Bottom)) * Height);
        }

        private static readonly Sheet Near = new Sheet { Picture = "mid", West = 108.5, East = 114.7, South = 33.4, North = 35.3, Left = 109.3, Right = 113.7, Bottom = 33.62, Top = 35.05 };
        private static readonly Sheet Far = new Sheet { Picture = "china", West = 92, East = 129, South = 20.5, North = 42, Left = 98, Right = 124.5, Bottom = 21, Top = 41.8 };

        /// <summary>표식 그림의 순서(<c>Resources/Map/icons</c>).</summary>
        private static readonly string[] Icons = { "도성", "마을", "절", "도관", "세가", "산채", "나루", "묘지" };
        private static readonly Dictionary<string, string> IconOf = new Dictionary<string, string> { { "암자", "절" }, { "산문", "도관" }, { "방파", "산채" }, { "명소", "마을" } };

        private readonly RawImage paper;
        private readonly RectTransform sheet;
        private readonly Text title, note;
        private readonly Button toggle;
        private readonly List<Rect> taken = new List<Rect>();
        private bool wide, done;
        private RectTransform hero;

        /// <summary>고른 이웃. 고르지 않고 닫았으면 null.</summary>
        public string Target { get; private set; }

        public MapScreen(GameApp app) : base(app, "Map")
        {
            Image dim = InkUi.Fill(Root, "Dim", new Color(0.025f, 0.04f, 0.09f, 0.82f), true);
            InkUi.Place(dim.gameObject, 0, 0, 1, 1);
            Image edge = InkUi.Fill(Root, "Edge", new Color(0.30f, 0.20f, 0.12f));
            InkUi.Pin(edge.gameObject, 0.5f, 0.5f, -120, 0, Width + 16, Height + 16);
            paper = InkUi.Picture(Root, "Paper", null);
            sheet = InkUi.Pin(paper.gameObject, 0.5f, 0.5f, -120, 0, Width, Height);
            paper.gameObject.AddComponent<RectMask2D>();

            title = InkUi.Label(Root, "Title", "", 44, InkUi.Gold, TextAnchor.UpperCenter, true).Outlined();
            InkUi.Pin(title.gameObject, 1f, 1f, -14, -60, 232, 60, 1f, 1f);
            note = InkUi.Label(Root, "Note", "", 21, InkUi.Paper, TextAnchor.UpperLeft);
            InkUi.Pin(note.gameObject, 1f, 1f, -18, -140, 224, 440, 1f, 1f);
            toggle = InkUi.Button(Root, "Sheet", "", 24, () => { wide = !wide; Draw(); }, true);
            InkUi.Pin(toggle.gameObject, 1f, 0f, -22, 130, 216, 62, 1f, 0f);
            Button close = InkUi.Button(Root, "Close", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 0f, -22, 54, 216, 62, 1f, 0f);
            Draw();
        }

        private void Draw()
        {
            Sheet shown = wide ? Far : Near;
            Texture2D picture = Resources.Load<Texture2D>("Map/" + shown.Picture);
            paper.texture = picture;
            paper.uvRect = shown.Crop();
            UiFactory.Clear(sheet);
            taken.Clear();
            title.text = wide ? "천하도" : "중원도";
            toggle.GetComponentInChildren<Text>().text = wide ? "중원도 보기" : "천하도 보기";
            if (wide) DrawWorld(); else DrawNear();

            Place here = App.Library.Places[App.State.Place];
            RawImage mark = InkUi.Picture(sheet, "Hero", Jianghu.Unity.Stage.DotSheet.LoadFace("주인공"));
            hero = InkUi.Pin(mark.gameObject, 0f, 0f, 0, 0, wide ? 44 : 78, wide ? 44 : 78, 0.5f, 0f);
            hero.anchoredPosition = shown.At(here.Longitude, here.Latitude) + new Vector2(0f, wide ? 8f : 26f);
        }

        // ─────────────── 중원도 ───────────────

        private void DrawNear()
        {
            JourneyState state = App.State;
            StoryLibrary library = App.Library;
            Place here = library.Places[state.Place];
            note.text = "이웃한 곳을 고르면 출발.\n\n◆ 본줄기 사건\n◇ 의뢰 · 곁가지\n\n현재 위치\n" + here.Name;
            foreach (Place a in library.Places.Values)
                foreach (string to in a.Roads.Keys)
                    if (string.CompareOrdinal(a.Name, to) < 0) Road(a, library.Places[to]);

            foreach (Place place in library.Places.Values)
            {
                Vector2 at = Near.At(place.Longitude, place.Latitude);
                Icon(place.Kind, at, IconSize);
                bool current = place == here, near = here.Roads.TryGetValue(place.Name, out int days);
                string name = place.Name;
                string news = (library.HasStory(state, name, false) ? "◆" : "") + (library.HasStory(state, name, true) ? "◇" : "");
                string label = (news.Length > 0 ? news + " " : "") + name + (current ? "" : near ? " · " + days + "일" : "");
                Button button = InkUi.Button(sheet, "Go " + name, label, 22, () => Target = name, near);
                InkUi.Pin(button.gameObject, 0f, 0f, at.x, at.y - IconSize * 0.5f - 2f, label.Length * 20 + 44, 42, 0.5f, 1f);
                button.interactable = near;
                Button face = InkUi.Fill(sheet, "Icon " + name, Color.clear, true).gameObject.AddComponent<Button>();
                InkUi.Pin(face.gameObject, 0f, 0f, at.x, at.y, IconSize, IconSize);
                face.onClick.AddListener(() => { if (near) Target = name; else note.text = name + "\n" + place.Kind + "\n\n" + place.Description; });
            }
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
                Image dash = InkUi.Fill(sheet, "Road", new Color(0.98f, 0.93f, 0.76f, 0.95f));
                Vector2 at = Along(a, b, t), way = Along(a, b, t + 0.01f) - at;
                InkUi.Pin(dash.gameObject, 0f, 0f, at.x, at.y, 9, 5).localRotation = Quaternion.FromToRotation(Vector3.right, way);
                var line = dash.gameObject.AddComponent<Outline>();
                line.effectColor = new Color(0.25f, 0.13f, 0.08f, 0.85f);
                line.effectDistance = new Vector2(2f, -2f);
            }
        }

        // ─────────────── 천하도 ───────────────

        private void DrawWorld()
        {
            note.text = "이름난 도시와 문파.\n아직 길이 열리지 않은 곳은 풍문만 전해진다.\n\n표식을 고르면 풍문 표시.";
            foreach (Place place in App.Library.Places.Values) taken.Add(Box(Far.At(place.Longitude, place.Latitude), 20f, 20f));
            foreach (Landmark each in App.Library.Landmarks) taken.Add(Box(Far.At(each.Longitude, each.Latitude), 34f, 34f));
            foreach (Landmark each in App.Library.Landmarks)
            {
                Landmark mark = each;
                Pinned(mark.Kind, mark.Name, Far.At(mark.Longitude, mark.Latitude), 40f, MapInk, () => note.text = mark.Name + "\n" + mark.Kind + "\n\n" + mark.About);
            }
            foreach (Place each in App.Library.Places.Values)
            {
                Place place = each;
                if (place.Kind == "도성" || place.Kind == "산문") Pinned(place.Kind, place.Name, Far.At(place.Longitude, place.Latitude), 34f, new Color(0.62f, 0.12f, 0.06f), () => note.text = place.Name + "\n" + place.Kind + "\n\n" + place.Description);
            }
        }

        private void Pinned(string kind, string name, Vector2 at, float size, Color ink, UnityEngine.Events.UnityAction act)
        {
            Icon(kind, at, size);
            float wide = name.Length * 18f + 6f;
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
            Text label = InkUi.Label(sheet, "Name", name, 18, ink, TextAnchor.MiddleCenter, true);
            InkUi.Pin(label.gameObject, 0f, 0f, spot.center.x, spot.center.y, wide + 20f, high);
            var glow = label.gameObject.AddComponent<Outline>();
            glow.effectColor = new Color(0.97f, 0.90f, 0.72f, 0.9f);
            glow.effectDistance = new Vector2(1.6f, -1.6f);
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
            while (!done && Target == null && !Input.GetKeyDown(KeyCode.Escape) && !Input.GetKeyDown(KeyCode.M)) yield return null;
            if (Target == null) yield break;
            Place from = App.Library.Places[App.State.Place], to = App.Library.Places[Target];
            float seconds = 0.6f + from.Roads[Target] * 0.35f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float hop = Mathf.Abs(Mathf.Sin(t * 9f)) * 6f;
                hero.anchoredPosition = Along(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)) + new Vector2(0f, 26f + hop);
                yield return null;
            }
            yield return App.Cover();
        }
    }
}
