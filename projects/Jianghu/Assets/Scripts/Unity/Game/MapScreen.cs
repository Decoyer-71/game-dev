using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 지도 세 장. 중원도와 서역도는 걸어갈 수 있는 곳, 천하도는 강호의 이름난 도시와 문파다.
    /// 자리는 전부 실제 경도와 위도이고, 그림이 담은 범위(<see cref="Sheet"/>)에 맞춰 찍는다.
    /// </summary>
    internal sealed class MapScreen : GameScreen, IVisit
    {
        private const float Width = 1600f, Height = 900f, IconSize = 84f;

        /// <summary>핀 그림에서 얼굴이 들어갈 검은 원의 자리(그림 크기에 대한 비율, 왼쪽 아래부터)와 지름.</summary>
        private static readonly Vector2 PinHole = new Vector2(0.396f, 0.529f), PinSize = new Vector2(116f, 140f);

        /// <summary>지도 그림 한 장과 그 가장자리의 경위도.</summary>
        private sealed class Sheet
        {
            public string Picture;
            public double West, East, South, North;

            /// <summary>이 경도보다 동쪽의 고을은 다른 장에 맡긴다. 붙어 있어 이름이 겹친다.</summary>
            public double Until = 180;

            public bool Holds(Place place) => place.Longitude >= West && place.Longitude <= Until && place.Longitude < East;

            public Vector2 At(double longitude, double latitude) => new Vector2((float)((longitude - West) / (East - West)) * Width, (float)((latitude - South) / (North - South)) * Height);
        }

        // 범위는 AgentScripts/map/paint_maps.py 의 RANGE 와 같아야 한다.
        private static readonly Sheet Near = new Sheet { Picture = "mid", West = 109.2, East = 113.7, South = 33.25, North = 35.35 };
        private static readonly Sheet Dawn = new Sheet { Picture = "west", West = 92.6, East = 112, South = 31.3, North = 42.2, Until = 110.6 };
        private static readonly Sheet Far = new Sheet { Picture = "china", West = 92, East = 130, South = 20.8, North = 42.2 };
        private static readonly (Sheet sheet, string name)[] Sheets = { (Near, "중원도"), (Dawn, "서역도"), (Far, "천하도") };

        /// <summary>표식 그림의 순서(<c>Resources/Map/icons</c>).</summary>
        private static readonly string[] Icons = { "도성", "마을", "절", "도관", "세가", "산채", "나루", "묘지" };
        private static readonly Dictionary<string, string> IconOf = new Dictionary<string, string> { { "암자", "절" }, { "산문", "도관" }, { "방파", "산채" }, { "명소", "마을" } };

        private readonly RawImage paper;
        private readonly RectTransform sheet, slip;
        private readonly Text title;
        private readonly Button toggle;
        private readonly List<Rect> taken = new List<Rect>();
        private int turned;
        private bool done;
        private bool wide => shown == Far;
        private Sheet shown => Sheets[turned].sheet;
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
            Image card = InkUi.Panel(Root, "Slip", 0.94f, Cut.Slab);
            card.raycastTarget = false;
            slip = card.rectTransform;
            toggle = InkUi.Button(Root, "Sheet", "", 24, () => { turned = (turned + 1) % Sheets.Length; Draw(); }, true);
            InkUi.Pin(toggle.gameObject, 1f, 0f, -234, 26, 210, 60, 1f, 0f);
            Button close = InkUi.Button(Root, "Close", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 0f, -26, 26, 190, 60, 1f, 0f);
            turned = Near.Holds(app.Library.TownOf(app.State.Place)) ? 0 : 1;
            Draw();
        }

        private void Draw()
        {
            Texture2D picture = Resources.Load<Texture2D>("Map/" + shown.Picture);
            paper.texture = picture;
            UiFactory.Clear(sheet);
            taken.Clear();
            title.text = Sheets[turned].name;
            toggle.GetComponentInChildren<Text>().text = Sheets[(turned + 1) % Sheets.Length].name + " 보기";
            if (wide) { InkUi.Pin(slip.gameObject, 1f, 0f, -26, 108, 390, 226, 1f, 0f); DrawWorld(); }
            else
            {
                if (shown == Dawn) InkUi.Pin(slip.gameObject, 1f, 1f, -24, -24, 390, 236, 1f, 1f);       // 서역도는 왼쪽 아래에 신교가 있다
                else InkUi.Pin(slip.gameObject, 0f, 0f, 24, 24, 390, 236, 0f, 0f);
                DrawNear();
            }

            Place here = Standing;
            RawImage pin = InkUi.Picture(sheet, "Hero", Resources.Load<Texture2D>("Map/pin"));
            hero = InkUi.Pin(pin.gameObject, 0f, 0f, 0, 0, PinSize.x, PinSize.y, PinHole.x, 0.04f);
            hero.localScale = Vector3.one * (wide ? 0.8f : 1.1f);
            Image hole = InkUi.Fill(pin.transform, "Hole", Color.white);
            hole.sprite = InkUi.Frame("disc");
            hole.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            InkUi.Pin(hole.gameObject, PinHole.x, PinHole.y, 0, 0, 50, 50);
            RawImage face = InkUi.Picture(hole.transform, "Face", Jianghu.Unity.Stage.DotSheet.LoadPortrait(App.HeroFace));
            if (face.texture is Texture2D bust) face.uvRect = BattleTally.FaceOf(bust);          // 머리끝부터 턱까지 다 들어오게
            InkUi.Pin(face.gameObject, 0.5f, 0.5f, 0, 0, 50, 50);
            hero.anchoredPosition = shown.At(here.Longitude, here.Latitude) + new Vector2(Aside, Rise);
            hero.gameObject.SetActive(here.Longitude >= shown.West && here.Longitude <= shown.East);
        }

        /// <summary>지도에서 주인공이 선 곳 — 구역에 있으면 그 고을, 길 위면 길 한가운데.</summary>
        private Place Standing => App.Library.TownOf(App.State.Place);

        /// <summary>깃대 끝이 표식의 지붕에 닿는 높이.</summary>
        /// <summary>깃발은 성 왼쪽 땅에 꽂는다. 한가운데에 꽂으면 바로 위 고을의 그림을 가린다.</summary>
        private const float Aside = -44f;
        private float Rise => wide ? 12f : 30f;

        // ─────────────── 쪽지 ───────────────

        /// <summary>지금 있는 곳의 이름판과, 지도에 찍힌 별이 무엇인지.</summary>
        private void Legend(Place here)
        {
            Plate(here.Name, "지금 있는 곳", InkUi.Jade);
            float y = -90f;
            Row("Map/star", Color.white, "본줄기 사건");
            Row("Map/star2", new Color(0.80f, 0.90f, 1f), "의뢰와 곁가지");
            Text way = InkUi.Label(slip, "Way", "이웃한 고을을 골라 출발", 21, InkUi.Faint, TextAnchor.MiddleLeft);
            InkUi.Pin(way.gameObject, 0f, 1f, 36, y - 2f, 330, 36, 0f, 1f);

            void Row(string star, Color tint, string word)
            {
                RawImage mark = InkUi.Picture(slip, "Mark", Resources.Load<Texture2D>(star));
                mark.color = tint;
                InkUi.Pin(mark.gameObject, 0f, 1f, 32, y - 2f, 36, 36, 0f, 1f);
                Word(word, word, y);
                y -= 42f;
            }
            void Word(string name, string word, float at)
            {
                Text text = InkUi.Label(slip, name, word, 23, InkUi.Paper, TextAnchor.MiddleLeft);
                InkUi.Pin(text.gameObject, 0f, 1f, 82, at, 290, 40, 0f, 1f);
            }
        }

        /// <summary>고른 곳의 이름과 풍문.</summary>
        private void Tell(string name, string kind, string about)
        {
            Plate(name, kind, InkUi.Gold);
            Text text = InkUi.Label(slip, "About", about, 21, InkUi.Paper, TextAnchor.UpperLeft);
            InkUi.Place(text.gameObject, 0, 0, 1, 1, 34, 14, 28, 92);
        }

        /// <summary>쪽지의 머리 — 이름을 크게, 무엇인지는 작은 패로.</summary>
        private void Plate(string name, string kind, Color ink)
        {
            UiFactory.Clear(slip);
            Text word = InkUi.Label(slip, "Place", name, 34, InkUi.Paper, TextAnchor.MiddleLeft, true);
            word.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(word.gameObject, 0f, 1f, 34, -18, 200, 50, 0f, 1f);
            RectTransform tag = InkUi.Pin(InkUi.Group(slip, "Kind"), 0f, 1f, 34f + word.preferredWidth + 18f, -28f, 10, 30, 0f, 1f);
            InkUi.Chip(tag, kind, 0f, 0f, ink);
            Image line = Skew.On(InkUi.Fill(slip, "Line", InkUi.Accent), 0.45f);
            InkUi.Place(line.gameObject, 0, 1, 1, 1, 34, -80, 40, 76);
        }

        // ─────────────── 중원도 ───────────────

        private void DrawNear()
        {
            JourneyState state = App.State;
            StoryLibrary library = App.Library;
            Place here = Standing;
            Legend(here);
            var towns = new List<Place>();
            foreach (Place place in library.Places.Values) if (!place.IsDistrict && !place.IsRoad && shown.Holds(place)) towns.Add(place);
            foreach (Place a in towns)
                foreach (string to in a.Roads.Keys)
                    if (string.CompareOrdinal(a.Name, to) < 0 && towns.Contains(library.Places[to])) Road(a, library.Places[to]);

            var plates = new List<Rect>();
            Vector2 home = shown.At(here.Longitude, here.Latitude);
            foreach (Place place in towns)
            {
                Vector2 at = shown.At(place.Longitude, place.Latitude);
                Icon(place.Kind, at, IconSize);
                int days = library.DaysTo(state.Place, place.Name);
                bool current = place == here, near = days > 0;
                string name = place.Name;
                string label = name + (current ? "" : near ? " · " + days + "일" : "");
                Button button = InkUi.Button(sheet, "Go " + name, label, 21, () => Target = name, near);
                float width = label.Length * 19 + 40;
                bool hidden = place != here && Mathf.Abs(at.x - home.x) < width && at.y > home.y && at.y < home.y + PinSize.y + 60f;       // 바로 위 고을의 이름은 내 얼굴 표식에 가린다
                Vector2 plate = hidden ? new Vector2(at.x + IconSize * 0.5f + width * 0.5f + 8f, at.y + 20f) : new Vector2(at.x, at.y - IconSize * 0.42f);
                while (plates.Exists(p => p.Overlaps(new Rect(plate.x - width * 0.5f, plate.y - 40f, width, 40f)))) plate.y -= 6f;       // 붙어 있는 고을의 이름끼리 겹치지 않게 내려 단다
                plates.Add(new Rect(plate.x - width * 0.5f, plate.y - 40f, width, 40f));
                InkUi.Pin(button.gameObject, 0f, 0f, plate.x, plate.y, width, 40, 0.5f, 1f);
                button.interactable = near;
                float side = hidden ? 1f : -1f, beside = plate.x + side * (width * 0.5f + 14f);
                if (library.HasStory(state, name, false)) { Star(beside, plate.y - 20f, Color.white); beside += side * 32f; }
                if (library.HasStory(state, name, true)) Star(beside, plate.y - 20f, new Color(0.80f, 0.90f, 1f), true);
                Button face = InkUi.Fill(sheet, "Icon " + name, Color.clear, true).gameObject.AddComponent<Button>();
                InkUi.Pin(face.gameObject, 0f, 0f, at.x, at.y, IconSize, IconSize);
                face.onClick.AddListener(() => { if (near) Target = name; else if (current) Legend(here); else Tell(name, place.Kind, place.Description); });
            }
        }

        private void Star(float x, float y, Color tint, bool pale = false)
        {
            RawImage star = InkUi.Picture(sheet, "Star", Resources.Load<Texture2D>(pale ? "Map/star2" : "Map/star"));
            star.color = tint;
            InkUi.Pin(star.gameObject, 0f, 0f, x, y, 36, 36);
        }

        private Vector2 Along(Place a, Place b, float t)
        {
            Vector2 from = shown.At(a.Longitude, a.Latitude), to = shown.At(b.Longitude, b.Latitude);
            // 어느 쪽에서 가도 같은 길이 되도록 이름 순서로 굽는 쪽을 정한다
            float side = string.CompareOrdinal(a.Name, b.Name) < 0 ? 1f : -1f;
            return Vector2.Lerp(from, to, t) + Vector2.Perpendicular(to - from) * (0.09f * side * Mathf.Sin(t * Mathf.PI));
        }

        private void Road(Place a, Place b)
        {
            int steps = Mathf.Max(3, (int)((shown.At(a.Longitude, a.Latitude) - shown.At(b.Longitude, b.Latitude)).magnitude / 17f));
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
            Tell("천하", "풍문", "이름난 도시와 문파. 아직 길이 열리지 않은 곳은 풍문만 전해진다.\n\n표식을 고르면 풍문 표시");
            foreach (Place place in App.Library.Places.Values) if (!place.IsDistrict && !place.IsRoad) taken.Add(Box(Far.At(place.Longitude, place.Latitude), 20f, 20f));
            foreach (Landmark each in App.Library.Landmarks) taken.Add(Box(Far.At(each.Longitude, each.Latitude), 34f, 34f));
            foreach (Landmark each in App.Library.Landmarks)
            {
                Landmark mark = each;
                Pinned(mark.Kind, mark.Name, Far.At(mark.Longitude, mark.Latitude), 44f, false, () => Tell(mark.Name, mark.Kind, mark.About));
            }
            foreach (Place each in App.Library.Places.Values)
            {
                Place place = each;
                if (!place.IsDistrict && !place.IsRoad && (place.Kind == "도성" || place.Kind == "산문" || place.Longitude < Near.West)) Pinned(place.Kind, place.Name, Far.At(place.Longitude, place.Latitude), 40f, !App.Library.IsSealed(App.State, place.Name), () => Tell(place.Name, place.Kind, place.Description));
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
            Image plate = Skew.On(InkUi.Fill(sheet, "Name", new Color(0.05f, 0.045f, 0.04f, 0.92f)), 0.3f);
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
        }

        /// <summary>고른 곳까지 핀이 걸어간다. 서둘러 갈 때 보여 준다.</summary>
        public IEnumerator March()
        {
            Place from = Standing, to = App.Library.Places[Target];
            float seconds = 0.6f + App.Library.DaysTo(App.State.Place, Target) * 0.25f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float hop = Mathf.Abs(Mathf.Sin(t * 9f)) * 6f;
                hero.anchoredPosition = Along(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)) + new Vector2(Aside, Rise + hop);
                yield return null;
            }
            yield return App.Cover();
        }
    }
}
