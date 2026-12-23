using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 머무는 곳. 거리를 걸어 다니며 사람을 만나고, 묵고, 병기를 사고, 길을 떠난다.
    /// 거리에 선 것(사건 · 사람 · 가게 · 길목)은 전부 <see cref="Spot"/> 하나로 다룬다 — 새 시설은 한 줄을 더한다.
    /// </summary>
    internal sealed class PlaceScreen : GameScreen
    {
        private const float Speed = 4.6f, Edge = 14.6f, RoadAt = 14.2f, Reach = 1.5f, StandOff = 1.0f;

        private sealed class Spot
        {
            public float X, Lift = 2.25f;
            public System.Action Act;
            public Button Tag;
            public RectTransform Rect;
            public string Title;
            public Text Label;

            /// <summary>화면 밖에 있어도 가장자리에 방향을 알린다.</summary>
            public bool Pointing;

            /// <summary>다가가면 돌아보는 사람들.</summary>
            public readonly List<DotActor> People = new List<DotActor>();
        }

        private readonly Text day, silver, lore, injury;
        private readonly Transform street;
        private readonly RectTransform bubble;
        private readonly Text bubbleText;
        private readonly List<Spot> spots = new List<Spot>(), shown = new List<Spot>();
        private readonly Dictionary<string, int> heard = new Dictionary<string, int>();
        private DotActor hero;
        private Spot heading, speaking;
        private float? walkTo;
        private float speakLeft, stepLeft;
        private bool done;

        /// <summary>고른 이야기. 길을 떠났거나 나갔으면 null.</summary>
        public StoryScene Chosen { get; private set; }

        /// <summary>표지로 돌아간다.</summary>
        public bool Leaving { get; private set; }

        private Place Here => App.Library.Places[App.State.Place];

        public PlaceScreen(GameApp app) : base(app, "Place")
        {
            Image ground = InkUi.Fill(Root, "Ground", Color.clear, true);
            InkUi.Place(ground.gameObject, 0, 0, 1, 1);
            var walk = ground.gameObject.AddComponent<Button>();
            walk.transition = Selectable.Transition.None;
            walk.navigation = new Navigation { mode = Navigation.Mode.None };
            walk.onClick.AddListener(() => { heading = null; walkTo = App.ToStreet(Input.mousePosition); });
            street = InkUi.Group(Root, "Street").transform;

            Image sign = InkUi.Panel(Root, "Sign", InkUi.Ink);
            InkUi.Pin(sign.gameObject, 0f, 1f, 28, -24, 440, 128, 0f, 1f);
            Text name = InkUi.Label(sign.transform, "Name", Here.Name, 36, InkUi.Gold, TextAnchor.UpperLeft, true);
            InkUi.Place(name.gameObject, 0, 0, 1, 1, 30, 0, 24, 12);
            Text about = InkUi.Label(sign.transform, "About", Here.Description, 20, InkUi.Paper, TextAnchor.UpperLeft);
            InkUi.Place(about.gameObject, 0, 0, 1, 1, 30, 8, 24, 62);

            Image status = InkUi.Panel(Root, "Status", InkUi.Ink, "Jade");
            InkUi.Pin(status.gameObject, 1f, 1f, -28, -24, 530, 60, 1f, 1f);
            day = Figure(0f, 0.27f, "Day", InkUi.Paper);
            silver = Figure(0.27f, 0.50f, "Silver", InkUi.Gold);
            lore = Figure(0.50f, 0.71f, "Lore", InkUi.Sky);
            injury = Figure(0.71f, 1f, "Injury", InkUi.Jade);
            Text Figure(float from, float to, string key, Color color)
            {
                Text text = InkUi.Label(status.transform, key, "", 23, color, TextAnchor.MiddleCenter);
                InkUi.Place(text.gameObject, from, 0, to, 1, 4, 0, 4, 0);
                return text;
            }

            Image talk = InkUi.Panel(Root, "Bubble", InkUi.Ink);
            talk.raycastTarget = false;
            bubble = InkUi.Pin(talk.gameObject, 0.5f, 0.5f, 0, 0, 480, 92, 0.5f, 0f);
            bubbleText = InkUi.Label(talk.transform, "Text", "", 23, InkUi.Paper, TextAnchor.MiddleCenter);
            InkUi.Place(bubbleText.gameObject, 0, 0, 1, 1, 22, 8, 22, 8);
            talk.gameObject.SetActive(false);

            var menu = new (string name, string label, UnityEngine.Events.UnityAction act)[]
            {
                ("Arts", "무공 [C]", OpenArts), ("Rest", "휴식 [R]", OpenRest), ("Road", "지도 [M]", OpenMap), ("Quit", "표지", () => { Leaving = true; done = true; }),
            };
            for (int i = 0; i < menu.Length; i++)
            {
                Button button = InkUi.Button(Root, menu[i].name, menu[i].label, 23, menu[i].act);
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                InkUi.Pin(button.gameObject, 1f, 0f, -28 - (menu.Length - 1 - i) * 166, 26, 156, 56, 1f, 0f);
            }
            Image plate = InkUi.Panel(Root, "HintPlate", InkUi.Ink);
            InkUi.Pin(plate.gameObject, 0f, 0f, 28, 26, 330, 56, 0f, 0f);
            Text hint = InkUi.Label(plate.transform, "Hint", "이동 [← →]  ·  대화 [Space]", 22, InkUi.Paper, TextAnchor.MiddleCenter);
            InkUi.Place(hint.gameObject, 0, 0, 1, 1);

            app.Stage.Show(Here.Stage);
            app.Stage.Aim(StageShot.Wide, 0f);
            Refresh();
        }

        // ─────────────── 거리를 차린다 ───────────────

        private void Refresh()
        {
            JourneyState state = App.State;
            day.text = state.Day + "일째";
            silver.text = "은전 " + state.Silver;
            lore.text = "심득 " + state.Lore;
            injury.text = state.Injury > 0 ? "내상 " + state.Injury + "%" : state.Fresh ? "기운 충만" : "내상 없음";
            injury.color = state.Injury > 0 ? new Color(1f, 0.55f, 0.46f) : InkUi.Jade;

            UiFactory.Clear(street);
            spots.Clear();
            heading = speaking = null;
            walkTo = null;
            App.Stage.ClearActors();
            hero = App.Stage.Enter(App.HeroLook, App.StreetX, App.StreetRight);
            hero.Rest = DotMotion.Stand;

            foreach (StoryScene scene in App.Library.OpenScenes(state))
            {
                StoryScene picked = scene;
                Spot spot = Add("Scene " + scene.Name, scene.Title, (float)(scene.At ?? 0), () => { Chosen = picked; done = true; }, true);
                spot.Pointing = true;
                for (int i = 0; i < scene.Waiting.Count; i++)
                    spot.People.Add(Stand(App.Library.People[scene.Waiting[i]].Look, spot.X + i * 0.95f));
                if (spot.People.Count > 1) spot.X += (spot.People.Count - 1) * 0.475f;
                if (spot.People.Count == 0) spot.Lift = 1.3f;
            }
            foreach (Passerby each in App.Library.FolkAt(state))
            {
                Passerby person = each;
                Spot spot = null;
                spot = Add("Folk " + person.Name, person.Title, (float)person.At, () => Speak(spot, person), false);
                spot.People.Add(Stand(person.Look, spot.X));
            }
            if (Here.InnPrice > 0) Add("Inn", "객잔", (float)Here.InnAt, OpenRest, false).Lift = 3.0f;
            if (Here.Wares.Count > 0) Add("Shop", Here.ShopName, (float)Here.ShopAt, OpenShop, false).Lift = 3.0f;
            Add("Gate", "길목 ▶", RoadAt, OpenMap, false).Lift = 1.6f;
        }

        private DotActor Stand(string look, float x)
        {
            DotActor actor = App.Stage.Enter(look, x, x < App.StreetX, 0.35f);
            actor.Rest = DotMotion.Stand;
            return actor;
        }

        private Spot Add(string name, string title, float x, System.Action act, bool story)
        {
            var spot = new Spot { X = x, Act = act, Title = title };
            spot.Tag = InkUi.Button(street, name, title, story ? 24 : 21, () => GoTo(spot), story);
            spot.Tag.navigation = new Navigation { mode = Navigation.Mode.None };
            spot.Label = spot.Tag.GetComponentInChildren<Text>();
            spot.Rect = InkUi.Pin(spot.Tag.gameObject, 0.5f, 0.5f, 0, 0, Mathf.Max(110, title.Length * (story ? 25 : 22) + 64), story ? 50 : 42, 0.5f, 0f);
            spots.Add(spot);
            return spot;
        }

        // ─────────────── 걷는다 ───────────────

        /// <summary>그 앞까지 걸어가 말을 건다.</summary>
        private void GoTo(Spot spot)
        {
            heading = spot;
            float side = App.StreetX <= spot.X ? -1f : 1f;
            walkTo = Mathf.Abs(App.StreetX - spot.X) <= Reach ? App.StreetX : spot.X + side * StandOff;
        }

        private void Walk()
        {
            float push = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1f : 0f);
            if (push != 0f) { walkTo = null; heading = null; }
            float step = Speed * Time.deltaTime, x = App.StreetX;
            if (walkTo.HasValue)
            {
                float left = walkTo.Value - x;
                if (Mathf.Abs(left) <= step) { x = walkTo.Value; walkTo = null; }
                else push = Mathf.Sign(left);
            }
            x = Mathf.Clamp(x + push * step, -Edge, Edge);
            bool moving = push != 0f && !Mathf.Approximately(x, App.StreetX);
            if (moving) { App.StreetRight = push > 0f; hero.Face(App.StreetRight); }
            if (!moving && walkTo.HasValue) walkTo = null;       // 거리 끝에 막혔다
            App.StreetX = x;
            hero.transform.position = new Vector3(x, 0f, WorldStage.ActorZ);
            hero.Rest = moving ? DotMotion.Walk : DotMotion.Stand;
            App.Stage.Follow(x);

            stepLeft -= moving ? Time.deltaTime : 0f;
            if (moving && stepLeft <= 0f) { stepLeft = 0.36f; Sound.Play("step", 0.8f, 1f, 0.15f); }

            if (heading == null || walkTo.HasValue) return;
            Spot reached = heading;
            heading = null;
            Meet(reached);
        }

        private void Meet(Spot spot)
        {
            if (Mathf.Abs(spot.X - App.StreetX) > 0.05f) { App.StreetRight = spot.X > App.StreetX; hero.Face(App.StreetRight); }
            foreach (DotActor person in spot.People) person.Face(App.StreetX > person.transform.position.x);
            spot.Act();
        }

        private Spot Nearest()
        {
            Spot best = null;
            float gap = Reach;
            foreach (Spot spot in spots)
            {
                float far = Mathf.Abs(spot.X - App.StreetX);
                if (far < gap) { gap = far; best = spot; }
            }
            return best;
        }

        // ─────────────── 이름표와 말풍선 ───────────────

        private void DrawTags(Spot near)
        {
            float half = App.Screen.rect.width * 0.5f;
            int leftEdge = 0, rightEdge = 0;
            foreach (Spot spot in spots)
            {
                Vector2 at = App.ToScreen(new Vector3(spot.X, spot.Lift, WorldStage.ActorZ));
                bool off = Mathf.Abs(at.x) > half - 60f;
                bool show = spot == near || spot.Pointing || !off;
                if (spot.Tag.gameObject.activeSelf != show) spot.Tag.gameObject.SetActive(show);
                if (!show) continue;
                spot.Label.text = spot == near ? spot.Title + "  [Space]" : off ? (at.x < 0 ? "◀ " + spot.Title : spot.Title + " ▶") : spot.Title;
                spot.Label.color = spot == near || spot.Pointing ? InkUi.Gold : InkUi.Paper;
                float width = spot.Rect.sizeDelta.x * 0.5f + (spot == near ? 50f : 14f);
                if (off) at.y = -150f - 56f * (at.x < 0 ? leftEdge++ : rightEdge++);      // 발치의 빈 땅에 세로로 모은다
                at.x = Mathf.Clamp(at.x, -half + width + 16f, half - width - 16f);
                spot.Rect.anchoredPosition = at;
                spot.Rect.sizeDelta = new Vector2(Mathf.Max(110, spot.Label.text.Length * 21 + 60), spot.Rect.sizeDelta.y);
                if (spot == near) spot.Rect.SetAsLastSibling();
            }
            Untangle();

            bool talking = speaking != null && speakLeft > 0f;
            if (bubble.gameObject.activeSelf != talking) bubble.gameObject.SetActive(talking);
            if (!talking) return;
            speakLeft -= Time.deltaTime;
            Vector2 over = App.ToScreen(new Vector3(speaking.X, speaking.Lift, WorldStage.ActorZ));
            bubble.anchoredPosition = new Vector2(Mathf.Clamp(over.x, -half + 280f, half - 280f), over.y + 56f);
        }

        /// <summary>가까이 붙은 이름표끼리 겹치지 않게 위로 올린다.</summary>
        private void Untangle()
        {
            shown.Clear();
            foreach (Spot spot in spots) if (spot.Tag.gameObject.activeSelf) shown.Add(spot);
            shown.Sort((a, b) => a.X.CompareTo(b.X));
            for (int i = 1; i < shown.Count; i++)
                for (int j = 0; j < i; j++)
                {
                    RectTransform one = shown[i].Rect, other = shown[j].Rect;
                    Vector2 gap = one.anchoredPosition - other.anchoredPosition;
                    if (Mathf.Abs(gap.x) >= (one.sizeDelta.x + other.sizeDelta.x) * 0.5f + 6f || Mathf.Abs(gap.y) >= 50f) continue;
                    one.anchoredPosition = new Vector2(one.anchoredPosition.x, other.anchoredPosition.y + 56f);
                }
        }

        private void Speak(Spot spot, Passerby person)
        {
            heard.TryGetValue(person.Name, out int turn);
            heard[person.Name] = turn + 1;
            string line = person.Words[turn % person.Words.Count];
            bubbleText.text = line;
            bubble.sizeDelta = new Vector2(500f, line.Length > 40 ? 118f : line.Length > 20 ? 90f : 60f);
            speaking = spot;
            speakLeft = 2.5f + line.Length * 0.08f;
            Sound.Play("page", 0.8f);
        }

        // ─────────────── 딸린 화면 ───────────────

        /// <summary>날이 지났거나 무공이 바뀌었다. 그 사이 저절로 시작되는 이야기가 있으면 화면을 내준다.</summary>
        private void After()
        {
            App.Save();
            if (App.Library.AutomaticScene(App.State) != null) done = true;
            else Refresh();
        }

        private void OpenArts() => App.StartCoroutine(Visit(new ArtsScreen(App)));
        private void OpenRest() => App.StartCoroutine(Visit(new RestScreen(App, Here)));
        private void OpenShop() => App.StartCoroutine(Visit(new ShopScreen(App, Here)));

        private IEnumerator Visit(IVisit screen)
        {
            Root.gameObject.SetActive(false);
            yield return screen.Run();
            Root.gameObject.SetActive(true);
            screen.Close();
            After();
        }

        private void OpenMap() => App.StartCoroutine(Travel());

        private IEnumerator Travel()
        {
            Root.gameObject.SetActive(false);
            var map = new MapScreen(App);
            yield return map.Run();
            Root.gameObject.SetActive(true);
            map.Close();
            if (map.Travelled) done = true;
        }

        public IEnumerator Run()
        {
            while (!done)
            {
                if (Root.gameObject.activeSelf)
                {
                    // 단추가 선택된 채 남으면 [Space] 가 그 단추까지 누른다.
                    UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
                    Walk();
                    if (done) break;
                    Spot near = Nearest();
                    if (Root.gameObject.activeSelf) DrawTags(near);
                    if (Input.GetKeyDown(KeyCode.C)) OpenArts();
                    else if (Input.GetKeyDown(KeyCode.R)) OpenRest();
                    else if (Input.GetKeyDown(KeyCode.M)) OpenMap();
                    else if (near != null && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))) Meet(near);
                }
                yield return null;
            }
        }
    }

    /// <summary>거리에서 잠깐 들르는 화면.</summary>
    internal interface IVisit
    {
        IEnumerator Run();
        void Close();
    }
}
