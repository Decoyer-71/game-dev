using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 머무는 곳. 마을을 걸어 다니며 사람을 사귀고, 부탁을 듣고, 숨은 것을 찾고, 길을 떠난다.
    /// 땅 위의 것(사건 · 사람 · 가게 · 길목)은 전부 <see cref="Spot"/> 하나로 다룬다 — 새 시설은 한 줄을 더한다.
    /// </summary>
    internal sealed class PlaceScreen : GameScreen
    {
        private const float Speed = 5.0f, RunSpeed = 8.0f, Reach = 1.8f, StandOff = 1.15f, NameWithin = 7.5f, GlintWithin = 6f;

        private enum Kind { Story, Side, Folk, House, Gate, Hidden }

        private sealed class Spot
        {
            public Kind Kind;
            public FieldPoint At;
            public float Lift = 2.35f;
            public System.Func<IEnumerator> Act;
            public Button Tag;
            public RectTransform Rect;
            public string Title;
            public Text Label;

            /// <summary>할 이야기가 있는 사람 · 사건. 이름 앞에 표시가 붙는다.</summary>
            public bool News;

            /// <summary>다가가면 돌아보는 이. 움직이는 짐승이면 이름표도 따라간다.</summary>
            public Component Body;

            /// <summary>숨은 것의 반짝임.</summary>
            public Image Glint;
        }

        private readonly Text day, silver, lore, injury, trackHead, trackLine;
        private readonly GameObject track;
        private readonly Transform street, hud;
        private readonly RectTransform bubble;
        private readonly Text bubbleText;
        private readonly List<Spot> spots = new List<Spot>(), shown = new List<Spot>();
        private readonly FieldView view;
        private readonly List<FieldPoint> path = new List<FieldPoint>();
        private Spot heading, speaking;
        private float speakLeft, stepLeft;
        private bool done, busy;

        /// <summary>고른 이야기. 길을 떠났거나 나갔으면 null.</summary>
        public StoryScene Chosen { get; private set; }

        /// <summary>표지로 돌아간다.</summary>
        public bool Leaving { get; private set; }

        /// <summary>제자리 이야기에서 결말에 닿았다.</summary>
        public string Ending { get; private set; }

        /// <summary>길을 떠났다.</summary>
        public bool Travelled { get; private set; }

        private Place Here => view.Place;

        public PlaceScreen(GameApp app) : base(app, "Place")
        {
            view = new FieldView(app, app.Library.Places[app.State.Place]);
            Image ground = InkUi.Fill(Root, "Ground", Color.clear, true);
            InkUi.Place(ground.gameObject, 0, 0, 1, 1);
            var walk = ground.gameObject.AddComponent<Button>();
            walk.transition = Selectable.Transition.None;
            walk.navigation = new Navigation { mode = Navigation.Mode.None };
            walk.onClick.AddListener(() => WalkTo(App.ToGround(Input.mousePosition), null));
            street = InkUi.Group(Root, "Street").transform;
            hud = InkUi.Group(Root, "Hud").transform;

            Image sign = InkUi.Panel(hud, "Sign", InkUi.Ink);
            InkUi.Pin(sign.gameObject, 0f, 1f, 28, -24, 440, 128, 0f, 1f);
            Text name = InkUi.Label(sign.transform, "Name", Here.Name, 36, InkUi.Gold, TextAnchor.UpperLeft, true);
            InkUi.Place(name.gameObject, 0, 0, 1, 1, 30, 0, 24, 12);
            Text about = InkUi.Label(sign.transform, "About", Here.Description, 20, InkUi.Paper, TextAnchor.UpperLeft);
            InkUi.Place(about.gameObject, 0, 0, 1, 1, 30, 8, 24, 62);

            Image status = InkUi.Panel(hud, "Status", InkUi.Ink, "Jade");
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

            Image tracker = InkUi.Panel(hud, "Track", InkUi.Ink);
            track = tracker.gameObject;
            InkUi.Pin(track, 1f, 1f, -28, -92, 530, 104, 1f, 1f);
            trackHead = InkUi.Label(tracker.transform, "Head", "", 22, InkUi.Gold, TextAnchor.UpperLeft, true);
            InkUi.Place(trackHead.gameObject, 0, 0, 1, 1, 28, 0, 20, 12);
            trackLine = InkUi.Label(tracker.transform, "Line", "", 20, InkUi.Paper, TextAnchor.UpperLeft);
            InkUi.Place(trackLine.gameObject, 0, 0, 1, 1, 28, 8, 20, 44);

            Image talk = InkUi.Panel(Root, "Bubble", InkUi.Ink);
            talk.raycastTarget = false;
            bubble = InkUi.Pin(talk.gameObject, 0.5f, 0.5f, 0, 0, 480, 92, 0.5f, 0f);
            bubbleText = InkUi.Label(talk.transform, "Text", "", 23, InkUi.Paper, TextAnchor.MiddleCenter);
            InkUi.Place(bubbleText.gameObject, 0, 0, 1, 1, 22, 8, 22, 8);
            talk.gameObject.SetActive(false);

            var menu = new (string name, string label, System.Func<IEnumerator> act)[]
            {
                ("Arts", "무공 [C]", OpenArts), ("Goods", "소지품 [I]", OpenGoods), ("Journal", "일지 [J]", OpenJournal), ("Rest", "휴식 [R]", OpenRest),
                ("Road", "지도 [M]", OpenMap), ("Quit", "표지", Quit),
            };
            for (int i = 0; i < menu.Length; i++)
            {
                System.Func<IEnumerator> act = menu[i].act;
                Button button = InkUi.Button(hud, menu[i].name, menu[i].label, 22, () => Do(act));
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                InkUi.Pin(button.gameObject, 1f, 0f, -28 - (menu.Length - 1 - i) * 156, 26, 148, 56, 1f, 0f);
            }
            Image plate = InkUi.Panel(hud, "HintPlate", InkUi.Ink);
            InkUi.Pin(plate.gameObject, 0f, 0f, 28, 26, 560, 56, 0f, 0f);
            Text hint = InkUi.Label(plate.transform, "Hint", "이동 [방향키 · 클릭]  ·  달리기 [Shift]  ·  대화 [Space]", 21, InkUi.Paper, TextAnchor.MiddleCenter);
            InkUi.Place(hint.gameObject, 0, 0, 1, 1);
            Refresh();
        }

        // ─────────────── 마을을 차린다 ───────────────

        private void Refresh()
        {
            JourneyState state = App.State;
            day.text = state.Day + "일째";
            silver.text = "은전 " + state.Silver;
            lore.text = "심득 " + state.Lore;
            injury.text = state.Injury > 0 ? "내상 " + state.Injury + "%" : state.Fresh ? "기운 충만" : "내상 없음";
            injury.color = state.Injury > 0 ? new Color(1f, 0.55f, 0.46f) : InkUi.Jade;
            Quest quest = JournalScreen.Tracked(App);
            track.SetActive(quest != null);
            if (quest != null)
            {
                Quest.Step step = quest.Now(state);
                trackHead.text = quest.Kind + " — " + quest.Name;
                trackLine.text = step == null ? quest.About : step.Text + (step.PlaceName.Length > 0 && step.PlaceName != state.Place ? "  (" + step.PlaceName + ")" : "");
            }

            UiFactory.Clear(street);
            spots.Clear();
            path.Clear();
            heading = speaking = null;
            view.Close = 0f;
            view.Raise();

            foreach (StoryScene scene in App.Library.OpenScenes(state))
            {
                if (scene.At == null) continue;
                StoryScene picked = scene;
                FieldPoint at = scene.Waiting.Count > 1 ? new FieldPoint(scene.At.Value.X + (scene.Waiting.Count - 1) * 0.475, scene.At.Value.Z) : scene.At.Value;
                Spot spot = Add(scene.Hidden ? Kind.Hidden : scene.Side ? Kind.Side : Kind.Story, "Scene " + scene.Name, scene.Title, at, () => Begin(picked));
                spot.News = !scene.Hidden && scene.Again == 0 && !scene.Repeatable;
                if (scene.Waiting.Count > 0) spot.Body = view.BodyOf(scene.Name + "/" + scene.Waiting[0]);
                else spot.Lift = scene.Prop.Length > 0 ? (float)scene.PropHeight * FieldStage.Stretch + 0.35f : 1.2f;
            }
            foreach (Passerby each in App.Library.FolkAt(state))
            {
                Passerby person = each;
                Spot spot = null;
                spot = Add(Kind.Folk, "Folk " + person.Name, person.Title, person.At, () => Greet(spot, person));
                spot.Body = view.BodyOf(person.Name);
                spot.News = App.Library.TopicsOf(person, state).Exists(s => s.Again == 0 && !s.Repeatable);
                if (person.Height > 0) spot.Lift = (float)person.Height * FieldStage.Stretch + 0.3f;
            }
            if (Here.InnPrice > 0) Add(Kind.House, "Inn", "객잔", Here.InnAt, OpenRest).Lift = 3.1f;
            if (Here.HasShop) Add(Kind.House, "Shop", Here.ShopName, Here.ShopAt, OpenShop).Lift = 3.1f;
            foreach (FieldGate gate in view.Field.Gates)
            {
                string to = gate.To;
                Add(Kind.Gate, "Gate " + to, to + " 방면", gate.At, () => Depart(to)).Lift = 1.7f;
            }
        }

        private Spot Add(Kind kind, string name, string title, FieldPoint at, System.Func<IEnumerator> act)
        {
            var spot = new Spot { Kind = kind, At = at, Act = act, Title = title };
            bool story = kind == Kind.Story;
            spot.Tag = InkUi.Button(street, name, title, story ? 24 : 21, () => WalkTo(spot.At, spot), story);
            spot.Tag.navigation = new Navigation { mode = Navigation.Mode.None };
            spot.Label = spot.Tag.GetComponentInChildren<Text>();
            spot.Rect = InkUi.Pin(spot.Tag.gameObject, 0.5f, 0.5f, 0, 0, 110, story ? 50 : 42, 0.5f, 0f);
            if (kind == Kind.Hidden)
            {
                spot.Glint = InkUi.Fill(street, "Glint", new Color(1f, 0.95f, 0.7f));
                InkUi.Pin(spot.Glint.gameObject, 0.5f, 0.5f, 0, 0, 12, 12).localRotation = Quaternion.Euler(0, 0, 45);
            }
            spots.Add(spot);
            return spot;
        }

        // ─────────────── 걷는다 ───────────────

        /// <summary>그곳까지 막힌 것을 돌아 걸어간다. spot 이 있으면 그 앞에 서서 말을 건다.</summary>
        private void WalkTo(FieldPoint to, Spot spot)
        {
            path.Clear();
            heading = spot;
            if (spot != null)
            {
                to = PointOf(spot);
                if (App.At.To(to) <= Reach) return;
                double far = App.At.To(to), side = App.At.X <= to.X ? -1 : 1;
                if (spot.Body != null) to = new FieldPoint(to.X + side * StandOff, to.Z);        // 사람은 옆에 가서 선다
                else to = new FieldPoint(to.X + (App.At.X - to.X) / far * 0.6, to.Z + (App.At.Z - to.Z) / far * 0.6);
            }
            List<FieldPoint> way = view.Field.Path(App.At, to);
            if (way != null) path.AddRange(way);
            else heading = null;
        }

        private static FieldPoint PointOf(Spot spot) =>
            spot.Body == null ? spot.At : new FieldPoint(spot.Body.transform.position.x, spot.Body.transform.position.z);

        private static float Held(KeyCode a, KeyCode b) => Input.GetKey(a) || Input.GetKey(b) ? 1f : 0f;

        private void Walk()
        {
            var push = new Vector2(Held(KeyCode.RightArrow, KeyCode.D) - Held(KeyCode.LeftArrow, KeyCode.A), Held(KeyCode.UpArrow, KeyCode.W) - Held(KeyCode.DownArrow, KeyCode.S));
            if (push != Vector2.zero) { path.Clear(); heading = null; }
            bool running = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            float step = (running || path.Count > 0 && Left() > 14f ? RunSpeed : Speed) * Time.deltaTime;
            FieldPoint before = App.At;
            if (push != Vector2.zero)
            {
                push = push.normalized;
                App.At = view.Field.Move(App.At, push.x * step, push.y * step);
            }
            else
            {
                while (path.Count > 0 && step > 0f)
                {
                    float left = (float)App.At.To(path[0]);
                    push = new Vector2((float)(path[0].X - App.At.X), (float)(path[0].Z - App.At.Z));
                    if (left <= step) { App.At = path[0]; path.RemoveAt(0); step -= left; continue; }
                    App.At = new FieldPoint(App.At.X + push.x / left * step, App.At.Z + push.y / left * step);
                    break;
                }
            }

            bool moving = before.To(App.At) > 0.0005;
            if (push.sqrMagnitude > 0.0001f && (moving || path.Count == 0)) { App.Way = push; view.Hero.Turn(push); }
            view.Hero.transform.position = FieldView.World(App.At);
            view.Hero.Rest = moving ? DotMotion.Walk : DotMotion.Stand;
            stepLeft -= moving ? Time.deltaTime : 0f;
            if (moving && stepLeft <= 0f) { stepLeft = running ? 0.26f : 0.36f; Sound.Play("step", 0.55f, 1f, 0.15f); }

            if (heading == null || path.Count > 0) return;
            Spot reached = heading;
            heading = null;
            Do(() => Meet(reached));
        }

        private float Left()
        {
            double sum = App.At.To(path[0]);
            for (int i = 1; i < path.Count; i++) sum += path[i - 1].To(path[i]);
            return (float)sum;
        }

        private IEnumerator Meet(Spot spot)
        {
            view.Hero.Rest = DotMotion.Stand;
            view.FaceEachOther(spot.Body);
            return spot.Act();
        }

        private Spot Nearest()
        {
            Spot best = null;
            double gap = Reach;
            foreach (Spot spot in spots)
            {
                double far = App.At.To(PointOf(spot)) - (spot.Kind == Kind.Story ? 0.4 : 0);
                if (far < gap) { gap = far; best = spot; }
            }
            return best;
        }

        // ─────────────── 이름표와 말풍선 ───────────────

        private void DrawTags(Spot near)
        {
            Vector2 half = App.Screen.rect.size * 0.5f, head = App.ToScreen(new Vector3((float)App.At.X, 2.3f, (float)App.At.Z));
            foreach (Spot spot in spots)
            {
                FieldPoint where = PointOf(spot);
                Vector2 at = App.ToScreen(new Vector3((float)where.X, spot.Lift, (float)where.Z));
                float far = (float)App.At.To(where);
                bool off = Mathf.Abs(at.x) > half.x - 40f || at.y > half.y - 40f || at.y < -half.y + 40f;
                bool pointing = spot.Kind == Kind.Story && spot.News;       // 되풀이되는 일은 가까이 가야 보인다
                if (spot.Glint != null)
                {
                    spot.Glint.gameObject.SetActive(!off && far < GlintWithin && spot != near);
                    float pulse = Mathf.Abs(Mathf.Sin(Time.time * 3.1f));
                    spot.Glint.rectTransform.anchoredPosition = App.ToScreen(new Vector3((float)where.X, 0.25f, (float)where.Z));
                    spot.Glint.rectTransform.localScale = Vector3.one * (0.35f + pulse * 0.8f);
                }
                bool show = spot == near || pointing || !off && (spot.News || spot.Kind == Kind.House || spot.Kind == Kind.Gate || spot.Kind != Kind.Hidden && far < NameWithin);
                if (spot.Tag.gameObject.activeSelf != show) spot.Tag.gameObject.SetActive(show);
                if (!show) continue;

                bool brief = spot.News && !pointing && spot != near && far >= NameWithin;       // 멀리서는 할 말이 있다는 표시만
                string title = (spot.News && !pointing ? "◆ " : "") + spot.Title;
                spot.Label.text = brief ? "◆" : spot == near ? title + "  [Space]" : title;
                spot.Label.color = spot == near || spot.News || pointing ? InkUi.Gold : InkUi.Paper;
                spot.Rect.sizeDelta = new Vector2(brief ? 58f : Mathf.Max(100, spot.Label.text.Length * 21 + 56), spot.Rect.sizeDelta.y);
                if (pointing && off)
                {
                    // 화면 밖의 큰 이야기는 가장자리에서 그쪽을 가리킨다
                    spot.Label.text = (at.x < -half.x + 40f ? "◀ " : at.y > half.y - 40f ? "▲ " : at.y < -half.y + 40f ? "▼ " : "") + spot.Title + (at.x > half.x - 40f ? " ▶" : "");
                    spot.Rect.sizeDelta = new Vector2(spot.Label.text.Length * 22 + 60, spot.Rect.sizeDelta.y);
                }
                float width = spot.Rect.sizeDelta.x * 0.5f + 16f;
                if (pointing) at = new Vector2(Mathf.Clamp(at.x, -half.x + width, half.x - width), Mathf.Clamp(at.y, -half.y + 100f, half.y - 260f));
                else if (Mathf.Abs(at.x - head.x) < width + 20f && at.y > head.y - 130f && at.y < head.y) at.y = head.y;       // 주인공의 얼굴을 덮지 않는다
                spot.Rect.anchoredPosition = at;
                if (spot == near) spot.Rect.SetAsLastSibling();
            }
            Untangle();

            bool talking = speaking != null && speakLeft > 0f;
            if (bubble.gameObject.activeSelf != talking) bubble.gameObject.SetActive(talking);
            if (!talking) return;
            speakLeft -= Time.deltaTime;
            FieldPoint mouth = PointOf(speaking);
            Vector2 over = App.ToScreen(new Vector3((float)mouth.X, speaking.Lift, (float)mouth.Z));
            bubble.anchoredPosition = new Vector2(Mathf.Clamp(over.x, -half.x + 280f, half.x - 280f), over.y + 56f);
        }

        /// <summary>가까이 붙은 이름표끼리 겹치지 않게 위로 올린다.</summary>
        private void Untangle()
        {
            shown.Clear();
            foreach (Spot spot in spots) if (spot.Tag.gameObject.activeSelf) shown.Add(spot);
            shown.Sort((a, b) => a.Rect.anchoredPosition.y.CompareTo(b.Rect.anchoredPosition.y));
            for (int i = 1; i < shown.Count; i++)
                for (int j = 0; j < i; j++)
                {
                    RectTransform one = shown[i].Rect, other = shown[j].Rect;
                    Vector2 gap = one.anchoredPosition - other.anchoredPosition;
                    if (Mathf.Abs(gap.x) >= (one.sizeDelta.x + other.sizeDelta.x) * 0.5f + 6f || Mathf.Abs(gap.y) >= 48f) continue;
                    one.anchoredPosition = new Vector2(one.anchoredPosition.x, other.anchoredPosition.y + 50f);
                }
        }

        // ─────────────── 만난다 ───────────────

        /// <summary>제자리 이야기는 여기서 바로 하고, 무대가 필요한 이야기는 화면을 내준다.</summary>
        private IEnumerator Begin(StoryScene scene)
        {
            if (!scene.InPlace) { Chosen = scene; done = true; yield break; }
            var story = new StoryPlayer(App, scene, view);
            yield return story.Run();
            Ending = story.Ending;
            if (Ending != null || App.State.Place != Here.Name) done = true;       // 이야기가 다른 곳으로 데려갔다
        }

        private IEnumerator Greet(Spot spot, Passerby person)
        {
            JourneyState state = App.State;
            if (!person.HasBond && person.Duel == null && App.Library.TopicsOf(person, state).Count == 0)
            {
                Speak(spot, App.WordOf(person));
                speaking = spot;
                yield break;
            }
            var talk = new FolkTalk(App, person, view);
            yield return talk.Run();
            if (talk.Chosen != null) yield return Begin(talk.Chosen);
            else if (talk.Gifting) yield return Visit(new GoodsScreen(App, person));
        }

        private void Speak(Spot spot, string line)
        {
            bubbleText.text = line;
            bubble.sizeDelta = new Vector2(500f, line.Length > 40 ? 118f : line.Length > 20 ? 90f : 60f);
            speakLeft = 2.5f + line.Length * 0.08f;
            Sound.Play("page", 0.8f);
        }

        /// <summary>길목 — 물어보고 떠난다.</summary>
        private IEnumerator Depart(string to)
        {
            var talk = new TalkBox(App);
            yield return talk.Ask("", to + "까지 " + Here.Roads[to] + "일 걸린다.", to + "(으)로 출발", "조금 더 머물기");
            talk.Close();
            if (talk.Chosen == 0) Go(to);
        }

        private void Go(string to)
        {
            int days = App.Library.Travel(App.State, to);
            App.Announce(new[] { to + " — " + days + "일 만에 도착" });
            Travelled = done = true;
        }

        // ─────────────── 딸린 화면 ───────────────

        private void Do(System.Func<IEnumerator> act)
        {
            if (!busy && !done) App.StartCoroutine(Busy(act));
        }

        /// <summary>한 번에 하나씩. 끝나면 저장하고, 그 사이 저절로 시작되는 이야기가 생겼으면 화면을 내준다.</summary>
        private IEnumerator Busy(System.Func<IEnumerator> act)
        {
            busy = true;
            path.Clear();
            heading = null;
            if (view.Hero != null) view.Hero.Rest = DotMotion.Stand;
            Spot was = speaking;
            float left = speakLeft;
            speaking = null;
            bubble.gameObject.SetActive(false);
            Shown(false);
            yield return act();
            busy = false;
            if (done) yield break;
            Shown(true);
            if (speaking != null) yield break;          // 말풍선만 띄웠다. 바뀐 것이 없다
            App.Save();
            if (App.Library.AutomaticScene(App.State) != null) done = true;
            else Refresh();
        }

        private void Shown(bool visible)
        {
            street.gameObject.SetActive(visible);
            hud.gameObject.SetActive(visible);
        }

        private IEnumerator Visit(IVisit screen)
        {
            yield return screen.Run();
            screen.Close();
        }

        private IEnumerator OpenArts() => Visit(new ArtsScreen(App));
        private IEnumerator OpenGoods() => Visit(new GoodsScreen(App));
        private IEnumerator OpenJournal() => Visit(new JournalScreen(App));
        private IEnumerator OpenRest() => Visit(new RestScreen(App, Here));
        private IEnumerator OpenShop() => Visit(new ShopScreen(App, Here));
        private IEnumerator Quit() { Leaving = done = true; yield break; }

        private IEnumerator OpenMap()
        {
            var map = new MapScreen(App);
            yield return Visit(map);
            if (map.Target != null) Go(map.Target);
        }

        private static readonly (KeyCode key, string button)[] Keys =
        {
            (KeyCode.C, "Arts"), (KeyCode.I, "Goods"), (KeyCode.J, "Journal"), (KeyCode.R, "Rest"), (KeyCode.M, "Road"),
        };

        public IEnumerator Run()
        {
            while (!done)
            {
                if (!busy)
                {
                    // 단추가 선택된 채 남으면 [Space] 가 그 단추까지 누른다.
                    UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
                    Walk();
                    Spot near = Nearest();
                    if (!busy) DrawTags(near);
                    foreach ((KeyCode key, string button) in Keys) if (Input.GetKeyDown(key)) hud.Find(button).GetComponent<Button>().onClick.Invoke();
                    if (near != null && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))) Do(() => Meet(near));
                }
                view.Look();
                yield return null;
            }
            view.Clear();
        }
    }

    /// <summary>마을에서 잠깐 들르는 화면.</summary>
    internal interface IVisit
    {
        IEnumerator Run();
        void Close();
    }
}
