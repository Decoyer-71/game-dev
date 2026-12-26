using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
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
    internal sealed partial class PlaceScreen : GameScreen
    {
        private const float IconSize = 52f, Speed = 5.0f, RunSpeed = 8.0f, Reach = 1.8f, StandOff = 1.15f, NameWithin = 7.5f, GlintWithin = 6f;

        private enum Kind { Story, Side, Folk, House, Gate, Hidden, Board, Echo, Sign, Riddle }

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
            public GameObject Plate, Cap;
            public RawImage Icon;
            public Glyph Glyph;

            /// <summary>이 자리에서 벌어질 일.</summary>
            public StoryScene Scene;

            /// <summary>할 이야기가 있는 사람 · 사건. 이름 앞에 표시가 붙는다.</summary>
            public bool News;

            /// <summary>따라다니는 동료. 늘 곁에 있으므로 바싹 다가서야 말이 걸린다.</summary>
            public bool Beside;

            /// <summary>다가가면 돌아보는 이. 움직이는 짐승이면 이름표도 따라간다.</summary>
            public Component Body;

            /// <summary>덤벼드는 무리의 지금.</summary>
            public Hunt Hunt;

            /// <summary>숨은 것의 반짝임.</summary>
            public Image Glint;
        }

        /// <summary>걸어 다니면 이만큼(초)마다 한 시진이 간다.</summary>
        private const float WalkPerHour = 100f;
        private static float walked;

        private readonly DayDial dial;
        private readonly Gauge vigorBar, windBar;
        private readonly Text vigor, silver, lore, injury, level;
        private readonly Tooltip levelTip, injuryTip, vigorTip;
        private readonly RawImage injuryIcon, injuryJade;
        private readonly QuestStrip quests;
        private readonly MateStrip mates;
        private readonly CanvasGroup banner, hint, legend;
        private readonly RectTransform sign;
        private Vector3 signHome;
        private float shownFor;
        private static bool taught;
        private readonly Transform street, hud;
        private readonly RectTransform bubble;
        private readonly Text bubbleText;
        private readonly List<Spot> spots = new List<Spot>(), shown = new List<Spot>();
        private readonly FieldView view;
        private readonly List<FieldPoint> path = new List<FieldPoint>();
        private Spot heading, speaking;

        /// <summary>주인공의 혼잣말이 뜨는 자리. 걸음을 따라다닌다.</summary>
        private readonly Spot self = new Spot { Lift = 2.5f };
        private readonly DangerEdge edge;
        private readonly GameObject tired;

        /// <summary>쉬어야 한다고 이미 말했는가. 몸이 나으면 지운다. 화면이 바뀌어도 되풀이하지 않는다.</summary>
        private static bool warned;
        private float speakLeft, stepLeft;
        private bool done, busy;

        /// <summary>먼 길을 눌러서 뛰어가는 중. 다 와서도 걸음을 늦추지 않는다.</summary>
        private bool hasty;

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
            edge = DangerEdge.Build(hud, 0.42f);

            // 왼쪽 위에는 지닌 것을 아이콘과 수로만, 그 아래로 단추를 세로로 모은다.
            // 숫자들이 놓일 먹 한 획
            Shard band = Shard.Make(hud, "Band", Cut.Blade, 0.9f, true);
            band.raycastTarget = false;
            InkUi.Pin(band.gameObject, 0f, 1f, -40, -12, 690, 56, 0f, 1f);
            vigor = Figure(0, "Vigor", Glyph.Breathe, InkUi.Jade, out _);
            vigorBar = Relics.Vessel(hud, "VigorBar", VesselKind.Dragon, VigorGreen, 330f, out float tall);
            InkUi.Pin(vigorBar.gameObject, 0f, 1f, 14, -66, 330, tall, 0f, 1f);
            windBar = Relics.Vessel(hud, "WindBar", VesselKind.Gourd, WindBlue, 196f, out tall);
            InkUi.Pin(windBar.gameObject, 0f, 1f, 22, -98, 196, tall, 0f, 1f);
            windBar.Set(wind, true);
            // 쉬어야 하는 몸이면 체력 줄 옆에 패가 뜬다. 눌러도 휴식 화면이 열린다.
            tired = InkUi.Alarm(hud, "Tired", "휴식 필요", InkUi.Blood);
            InkUi.Pin(tired, 0f, 1f, 360, -66, 164, 38, 0f, 1f);
            Image press = tired.GetComponent<Image>();
            press.raycastTarget = true;
            Button rest = tired.AddComponent<Button>();
            rest.transition = Selectable.Transition.None;
            rest.navigation = new Navigation { mode = Navigation.Mode.None };
            rest.onClick.AddListener(() => Do(OpenRest));
            InkUi.PinKey(tired.transform, "R", 26f, 1f, 0.5f, 18, 0);
            dial = DayDial.Build(hud, app.Stage);
            // 오른쪽 위에는 지금 하는 일이, 그 밑에는 함께 걷는 사람이 같은 모양의 패로 선다.
            quests = QuestStrip.Build(hud, app, name => Do(() => Visit(new JournalScreen(App, name))));
            mates = MateStrip.Build(hud, app, who => Do(() => Visit(new MateScreen(App, who))));
            silver = Figure(1, "Silver", Glyph.Silver, InkUi.Gold, out _);
            lore = Figure(2, "Lore", Glyph.Lore, InkUi.Sky, out _);
            level = Figure(3, "Level", Glyph.Meditate, InkUi.Paper, out _);
            injury = Figure(4, "Injury", Glyph.Fresh, InkUi.Jade, out injuryIcon);
            injuryJade = Relics.Show(hud, "InjuryJade", RelicKind.Jade, 0);          // 내상은 금이 가는 옥패다
            InkUi.Pin(injuryJade.gameObject, 0f, 1f, 26 + 4 * 122, -18, 46, 46, 0f, 1f);
            vigorTip = Tooltip.Under(Over(0), "체력");
            Tooltip.Under(Over(1), "자금");
            Tooltip.Under(Over(2), "심득");
            levelTip = Tooltip.Under(Over(3), "레벨");
            injuryTip = Tooltip.Under(Over(4), "내상");
            GameObject Over(int index)
            {
                GameObject spot = InkUi.Fill(hud, "Over" + index, Color.clear, true).gameObject;
                InkUi.Pin(spot, 0f, 1f, 22 + index * 122, -16, 118, 50, 0f, 1f);
                return spot;
            }
            Text Figure(int index, string key, Glyph glyph, Color color, out RawImage icon)
            {
                icon = InkUi.Icon(hud, glyph);
                InkUi.Pin(icon.gameObject, 0f, 1f, 26 + index * 122, -20, 42, 42, 0f, 1f);
                Text text = InkUi.Label(hud, key, "", 25, color, TextAnchor.MiddleLeft, true).Outlined();
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(text.gameObject, 0f, 1f, 74 + index * 122, -21, 74, 40, 0f, 1f);
                return text;
            }

            var menu = new (string name, Glyph glyph, string key, string label, System.Func<IEnumerator> act)[]
            {
                ("Self", Glyph.Middle, "P", "인물", OpenSelf), ("Goods", Glyph.Goods, "I", "소지품", OpenGoods), ("Arts", Glyph.Arts, "C", "무공", OpenArts), ("Folk", Glyph.Bond, "B", "인연", OpenFolk), ("Journal", Glyph.Journal, "J", "일지", OpenJournal),
                ("Road", Glyph.Map, "M", "지도", OpenMap), ("Rest", Glyph.Rest, "R", "휴식", OpenRest), ("Saves", Glyph.Quest, "K", "저장", OpenSaves), ("Quit", Glyph.Leave, "", "저장 · 종료", Leave),
            };
            for (int i = 0; i < menu.Length; i++)
            {
                System.Func<IEnumerator> act = menu[i].act;
                Button button = InkUi.IconButton(hud, menu[i].name, menu[i].glyph, menu[i].key, menu[i].label, 60f, () => Do(act));
                InkUi.Pin(button.gameObject, 0f, 1f, 58, -154 - i * 70, 60, 60);          // 아이콘은 단추보다 조금 크다. 두 막대(-98 까지) 아래에서 시작한다
                if (menu[i].name == "Self")
                {
                    Trainee me = Trainee.Me(App);            // 인물 단추의 몸은 그 사람의 몸이다
                    RawImage body = button.transform.GetChild(0).GetComponent<RawImage>(), mine = GrowthView.Icon(button.transform, Dantian.Middle, me.Look, me.Woman);
                    (body.texture, body.uvRect) = (mine.texture, mine.uvRect);
                    Object.Destroy(mine.gameObject);
                    BloomScreen.Badge(App, button.transform);
                }
            }

            // 고을 이름은 들어설 때 한 번 크게 떴다 사라진다.
            banner = InkUi.Group(hud, "Sign").AddComponent<CanvasGroup>();
            banner.blocksRaycasts = false;
            InkUi.Pin(banner.gameObject, 0.5f, 1f, 0, -96, 1200, 150, 0.5f, 1f);
            sign = InkUi.Pin(InkUi.Group(banner.transform, "Name"), 0.5f, 1f, 0, 6, 10, 110, 0f, 1f);
            sign.anchoredPosition = new Vector2(-0.5f * InkUi.Tiles(sign, Here.Name, 104f), 6f);
            Image strip = InkUi.Panel(banner.transform, "Strip", 0.86f, Cut.Slab);
            strip.raycastTarget = false;
            legend = strip.gameObject.AddComponent<CanvasGroup>();
            Text about = InkUi.Label(strip.transform, "About", Here.Description, 23, InkUi.Paper, TextAnchor.MiddleCenter);
            InkUi.Place(about.gameObject, 0, 0, 1, 1, 10, 0, 10, 0);
            InkUi.Pin(strip.gameObject, 0.5f, 1f, 0, -110, about.preferredWidth + 72f, 48, 0.5f, 1f);

            hint = InkUi.Group(hud, "Hint").AddComponent<CanvasGroup>();
            banner.alpha = hint.alpha = 0f;          // 막이 천천히 걷히는 동안 비치지 않는다
            hint.blocksRaycasts = false;
            InkUi.Pin(hint.gameObject, 0.5f, 0f, 0, 34, 800, 40, 0.5f, 0f);
            float along = 0f;
            foreach ((string key, string what) in new[] { ("Pad", "걷기"), ("Shift", "달리기 전환"), ("Space", "말 걸기"), ("F", "공격") })
            {
                GameObject cap = InkUi.Key(hint.transform, key, 30f);
                float wide = cap.GetComponent<RectTransform>().sizeDelta.x;
                InkUi.Pin(cap, 0f, 0.5f, along, 0, wide, 30, 0f, 0.5f);
                Text word = InkUi.Label(hint.transform, what, what, 23, InkUi.Paper, TextAnchor.MiddleLeft).Outlined();
                InkUi.Pin(word.gameObject, 0f, 0.5f, along + wide + 10, 0, word.preferredWidth + 6f, 40, 0f, 0.5f);
                along += wide + word.preferredWidth + 40f;
            }
            hint.alpha = 0f;

            Image talk = InkUi.Panel(Root, "Bubble", 0.94f, Cut.Slab);
            talk.raycastTarget = false;
            bubble = InkUi.Pin(talk.gameObject, 0.5f, 0.5f, 0, 0, 480, 92, 0.5f, 0f);
            bubbleText = InkUi.Label(talk.transform, "Text", "", 23, InkUi.Paper, TextAnchor.MiddleCenter);
            InkUi.Place(bubbleText.gameObject, 0, 0, 1, 1, 22, 8, 22, 8);
            talk.gameObject.SetActive(false);

            Refresh();
        }

        // ─────────────── 마을을 차린다 ───────────────

        private void Refresh()
        {
            JourneyState state = App.State;
            App.Stage.Daylight(Clock);
            dial.Show(state);
            ShowVigor();
            silver.text = state.Silver.ToString();
            lore.text = state.Lore.ToString();
            level.text = state.Level.ToString();
            levelTip.Say(state.Level >= JourneyState.MaxLevel ? "레벨" : "레벨   경험 " + state.Exp + " / " + state.ExpNeeded);
            injuryTip.Say(state.Injury > 0 ? InjuryNote(state) : state.Fresh ? "충만한 기운" : "");
            bool hurt = state.Injury > 0;
            injury.text = hurt ? state.Injury + "%" : "";
            injury.color = new Color(1f, 0.55f, 0.46f);
            injuryIcon.enabled = !hurt && state.Fresh;              // 멀쩡할 때는 아무것도 띄우지 않는다
            injuryJade.enabled = hurt;
            Relics.Turn(injuryJade, Relics.CrackOf(state.Injury));
            TellInjury();
            mates.Below(quests.Show(Aside - mates.Mine));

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
                spot.News = !scene.Hidden && scene.Again == 0 && (!scene.Repeatable || scene.Unsettled);
                spot.Scene = scene;
                spot.Glyph = scene.Sort == StoryKind.Fight ? Glyph.Duel : scene.Sort == StoryKind.Drill ? Glyph.Meditate : scene.Sort == StoryKind.Lesson ? Glyph.Arts : scene.Sort == StoryKind.Find ? Glyph.Look : spot.Glyph;
                if (scene.Waiting.Count > 0) spot.Body = view.BodyOf(scene.Name + "/" + scene.Waiting[0]);
                if (spot.Body == null) spot.Lift = scene.Prop.Length > 0 ? (float)scene.PropHeight * FieldStage.Stretch + 0.35f : 1.2f;
            }
            foreach (Passerby each in App.Library.FolkAt(state))
            {
                Passerby person = each;
                Spot spot = null;
                spot = Add(Kind.Folk, "Folk " + person.Name, person.Title, person.At, () => Greet(spot, person));
                spot.Body = view.BodyOf(person.Name);
                spot.Beside = view.IsFollowing(person);
                spot.News = App.Library.TopicsOf(person, state).Exists(s => s.Again == 0 && !s.Repeatable);
                if (person.Height > 0) spot.Lift = (float)person.Height * FieldStage.Stretch + 0.3f;
            }
            if (Here.InnPrice > 0) Add(Kind.House, "Inn", "객잔", Here.InnAt, OpenRest).Lift = 3.1f;
            if (Here.HasShop) Add(Kind.House, "Shop", Here.ShopName, Here.ShopAt, OpenShop).Lift = 3.1f;
            Sect sect = App.Library.SectAt(state.Place);
            if (sect != null && sect.IsOpen(state)) Add(Kind.House, "Sect", sect.Name + " 연무장", sect.At, () => Train(sect)).Lift = Mathf.Max(1.4f, (float)sect.PropHeight * FieldStage.Stretch + 0.3f);
            foreach (FieldPiece piece in view.Field.Pieces)
            {
                if (piece.Picture == "echostele") Add(Kind.Echo, "Echo", "만상비", view.Field.Nearest(new FieldPoint(piece.At.X, piece.At.Z - 0.9)), FaceEcho).Lift = (float)piece.Height * FieldStage.Stretch + 0.3f;
                if (piece.Picture == "signpost")
                {
                    FieldPoint post = piece.At;
                    Add(Kind.Sign, "Sign", "표지판", view.Field.Nearest(new FieldPoint(post.X, post.Z - 0.9)), () => ReadSign(post)).Lift = (float)piece.Height * FieldStage.Stretch + 0.3f;
                }
                if (piece.Picture != "board") continue;
                Spot board = Add(Kind.Board, "Board", "게시판", view.Field.Nearest(new FieldPoint(piece.At.X, piece.At.Z - 0.9)), () => Visit(new BoardScreen(App)));
                board.Lift = (float)piece.Height * FieldStage.Stretch + 0.3f;
                board.News = App.Library.NoticesAt(state).Count > 0;
            }
            if (view.Riddle != null)
            {
                Riddle riddle = view.Riddle.Riddle;
                Spot clue = null;
                clue = Add(Kind.Riddle, "Clue", riddle.ClueName, riddle.ClueAt, () => Say(clue, view.Riddle.Read()));
                clue.Lift = 2.3f;
                for (int i = 0; i < riddle.Stones.Count && !riddle.IsSolved(state); i++)
                {
                    int pick = i;
                    Spot stone = null;
                    stone = Add(Kind.Riddle, "Stone" + i, riddle.Stones[i].Name, riddle.Stones[i].At, () => Kindle(stone, pick));
                    stone.Lift = 2.4f;
                }
            }
            foreach (FieldGate gate in view.Field.Gates)
            {
                string to = gate.To;
                if (App.Library.IsSealed(state, to)) continue;
                Add(Kind.Gate, "Gate " + to, to + " 방면", gate.At, () => Depart(to)).Lift = 1.7f;
            }
        }

        /// <summary>내상이 무엇을 깎고 어떻게 낫는지. 고을의 명성으로 더 낫는 몫까지 더한 값이다.</summary>
        private string InjuryNote(JourneyState state)
        {
            int care = App.Library.CareNow(state), lost = state.WholeStats.MaxHealth - state.Stats.MaxHealth;
            return "내상 " + state.Injury + "%\n최대 체력 -" + lost
                + "\n노숙 하루   내상 -" + (JourneyState.InjuryHealedPerDay + care) + "%"
                + (Here.InnPrice > 0 ? "\n객잔 하루   내상 -" + (JourneyState.InjuryHealedAtInn + care) + "%" : "")
                + "\n약초 등 약으로도 회복";
        }

        /// <summary>처음 내상을 입으면 한 번만 뜻을 알린다. 여정에 적혀 다시 뜨지 않는다.</summary>
        private void TellInjury()
        {
            const string told = "안내_내상";
            if (App.State.Injury <= 0 || App.State.MarkOf(told) > 0) return;
            App.State.SetMark(told, 1);
            App.Announce(new[] { "내상 " + App.State.Injury + "%   최대 체력 감소 · 휴식과 약으로 회복" });
        }

        internal static readonly Color VigorGreen = new Color(0.38f, 0.72f, 0.45f);

        /// <summary>남은 체력. 다음 싸움은 이 몸으로 시작하므로 낮으면 붉게 알린다.</summary>
        private void ShowVigor()
        {
            JourneyState state = App.State;
            vigor.text = state.Vigor + "%";
            vigor.color = state.Weary ? new Color(1f, 0.45f, 0.38f) : state.Vigor < 70 ? InkUi.Gold : InkUi.Jade;
            vigorBar.Tint(state.Weary ? new Color(0.82f, 0.22f, 0.18f) : state.Vigor < 70 ? new Color(0.86f, 0.62f, 0.22f) : VigorGreen);
            vigorBar.Set(state.Vigor / 100f);
            tired.SetActive(state.NeedsRest);
            edge.Show(state.NeedsRest);
            warned &= state.NeedsRest;
            vigorTip.Say(state.Weary ? "체력   이대로 싸우면 위험. 휴식이나 약 필요" : "체력   전투는 남은 체력으로 시작");
        }

        /// <summary>쉬어야 하는 몸이 되면 주인공이 한 번 혼잣말을 한다.</summary>
        private void Warn()
        {
            if (warned || !App.State.NeedsRest || shownFor < 4.2f || speaking != null && speakLeft > 0f) return;
            warned = true;
            Sound.Play("notice", 0.8f);
            Speak(self, App.Library.HeroOf(App.State).WearyWords);
            speaking = self;
        }

        /// <summary>시진이 흐른다.</summary>
        private void Pass(int hours)
        {
            App.State.PassHours(hours);
            dial.Show(App.State);
        }

        /// <summary>지금 시각. 다음 시진까지 걸은 몫을 더해 하늘이 걸음마다 조금씩 넘어간다.</summary>
        private float Clock => App.State.Hour + walked / WalkPerHour;

        private Spot Add(Kind kind, string name, string title, FieldPoint at, System.Func<IEnumerator> act)
        {
            var spot = new Spot { Kind = kind, At = at, Act = act, Title = title, Glyph = GlyphOf(kind, name, title) };
            Image back = InkUi.Fill(street, name, Color.clear, true);
            spot.Tag = back.gameObject.AddComponent<Button>();
            spot.Tag.transition = Selectable.Transition.None;
            spot.Tag.navigation = new Navigation { mode = Navigation.Mode.None };
            spot.Tag.onClick.AddListener(() => WalkTo(spot.At, spot));
            spot.Rect = InkUi.Pin(back.gameObject, 0.5f, 0.5f, 0, 0, IconSize, IconSize, 0.5f, 0f);
            Image plate = InkUi.Panel(back.transform, "Plate", 0.94f, Cut.Slab);
            plate.raycastTarget = false;
            InkUi.Place(plate.gameObject, 0, 0, 1, 1, IconSize * 0.5f, 3, 0, 3);
            spot.Plate = plate.gameObject;
            spot.Label = InkUi.Label(plate.transform, "Text", title, 24, InkUi.Gold, TextAnchor.MiddleLeft, true);
            spot.Label.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Place(spot.Label.gameObject, 0, 0, 1, 1, IconSize * 0.5f + 10f, 2, 0, 2);
            spot.Cap = InkUi.Key(plate.transform, "Space", 25f);
            InkUi.Pin(spot.Cap, 1f, 0.5f, -14, 1, spot.Cap.GetComponent<RectTransform>().sizeDelta.x, 25, 1f, 0.5f);
            spot.Icon = InkUi.Icon(back.transform, spot.Glyph);
            InkUi.Pin(spot.Icon.gameObject, 0f, 0.5f, 0, 0, IconSize, IconSize, 0f, 0.5f);
            if (kind == Kind.Hidden)
            {
                spot.Glint = InkUi.Fill(street, "Glint", new Color(1f, 0.95f, 0.7f));
                InkUi.Pin(spot.Glint.gameObject, 0.5f, 0.5f, 0, 0, 12, 12).localRotation = Quaternion.Euler(0, 0, 45);
            }
            spots.Add(spot);
            return spot;
        }

        private static Glyph GlyphOf(Kind kind, string name, string title)
        {
            switch (kind)
            {
                case Kind.Story: return Glyph.Story;
                case Kind.Gate: return Glyph.Gate;
                case Kind.Board: return Glyph.Notice;
                case Kind.Sign: return Glyph.Map;
                case Kind.Riddle: return name == "Clue" ? Glyph.Look : Glyph.Fresh;
                case Kind.Echo: return Glyph.Afterimage;
                case Kind.Hidden: return Glyph.Look;
                case Kind.House: return name == "Inn" ? Glyph.Inn : name == "Sect" ? Glyph.Duel : title == "대장간" ? Glyph.Smith : Glyph.Shop;
                default: return title.Contains("낚시") ? Glyph.Fish : Glyph.Quest;
            }
        }

        /// <summary>고을 이름과 첫 안내가 떴다 스러진다.</summary>
        private void DrawBanner()
        {
            // 알림과 같은 자리에 뜬다. 알림이 먼저면 기다리고, 뜬 뒤에 오면 일찍 비켜 준다.
            if (App.Announcing && shownFor <= 0f) { banner.alpha = hint.alpha = 0f; return; }
            float before = shownFor;
            shownFor += Time.deltaTime;
            if (App.Announcing) shownFor = Mathf.Max(shownFor, 3.3f);
            // 풀이가 먼저 스러지고, 이름은 작아지며 시각 위의 제자리로 날아가 앉는다
            if (before < 3.3f) signHome = sign.position;
            float fly = Mathf.SmoothStep(0f, 1f, (shownFor - 3.3f) / 0.9f);
            sign.position = Vector3.Lerp(signHome, dial.Seat, fly);
            sign.localScale = Vector3.one * Mathf.Lerp(1f, 0.24f, fly);
            legend.alpha = 1f - Mathf.Clamp01((shownFor - 3.2f) / 0.35f);
            banner.alpha = Mathf.Clamp01(Mathf.Min(shownFor / 0.6f, (4.2f - shownFor) / 0.2f));
            if (before < 4.2f && shownFor >= 4.2f) dial.Greet();
            hint.alpha = taught ? Mathf.MoveTowards(hint.alpha, 0f, Time.deltaTime) : Mathf.Clamp01((shownFor - 1f) / 0.6f);
        }

        // ─────────────── 걷는다 ───────────────

        /// <summary>그곳까지 막힌 것을 돌아 걸어간다. spot 이 있으면 그 앞에 서서 말을 건다.</summary>
        private void WalkTo(FieldPoint to, Spot spot)
        {
            path.Clear();
            hasty = false;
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

        // ─────────────── 달리기 ───────────────

        private static readonly Color WindBlue = new Color(0.46f, 0.74f, 0.86f);

        /// <summary>쉬지 않고 달릴 수 있는 때와, 다 쓴 숨이 돌아오기까지(초).</summary>
        private const float RunSeconds = 9f, RestSeconds = 5f;

        /// <summary>바닥난 뒤 이만큼 돌아와야 다시 달린다. 끝에서 걸음이 떨리지 않게 한다.</summary>
        private const float SecondWind = 0.35f;

        /// <summary>남은 지구력(0~1)과, 달리기로 돌려 놓았는가, 숨이 찬 상태인가. 땅을 옮겨도 이어진다.</summary>
        private static float wind = 1f;
        private static bool striding, winded;

        /// <summary>달리고 싶은 만큼 달려 주고 숨을 헤아린다.</summary>
        private bool Stride(bool wanted, bool moving)
        {
            bool runs = wanted && moving && !winded;
            wind = Mathf.Clamp01(wind + (runs ? -Time.deltaTime / RunSeconds : Time.deltaTime / RestSeconds));
            if (wind <= 0f) winded = true;
            else if (winded && wind >= SecondWind) winded = false;
            windBar.Tint(winded ? new Color(0.82f, 0.32f, 0.24f) : WindBlue);
            windBar.Set(wind, true);
            return runs;
        }

        private void Walk()
        {
            var push = new Vector2(Held(KeyCode.RightArrow, KeyCode.D) - Held(KeyCode.LeftArrow, KeyCode.A), Held(KeyCode.UpArrow, KeyCode.W) - Held(KeyCode.DownArrow, KeyCode.S));
            if (push != Vector2.zero) { path.Clear(); heading = null; }
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift)) { striding = !striding; Sound.Play("swish_quick", 0.35f); }
            bool running = Stride(striding || path.Count > 0 && (hasty |= Left() > 14f), push != Vector2.zero || path.Count > 0);
            float step = (running ? RunSpeed : Speed) * Time.deltaTime;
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
            view.Hero.Running = moving && running;
            if (moving && (walked += Time.deltaTime) >= WalkPerHour) { walked = 0f; Pass(1); }
            App.Stage.Daylight(Clock);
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
                double far = App.At.To(PointOf(spot)) - (spot.Kind == Kind.Story ? 0.4 : spot.Beside ? -0.8 : 0);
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
                bool underHud = at.x < -half.x + 130f && at.y > half.y - 800f || at.x < -half.x + 640f && at.y > half.y - 116f;       // 왼쪽 위 단추 자리에는 아이콘을 띄우지 않는다
                off |= underHud;
                // 오른쪽 위에는 임무와 동료의 패가 서 있다. 멀리 있는 것은 감추고, 말을 걸 것과 큰 이야기는 패의 왼쪽으로 비켜 세운다
                float panels = half.y - 24f - mates.Bottom;
                bool besidePanels = at.x > half.x - QuestStrip.Wide - 40f && at.y > panels;
                bool show = spot == near || pointing && (!off || banner.alpha < 0.3f) || !off && !besidePanels && (spot.News || spot.Kind == Kind.House || spot.Kind == Kind.Gate || spot.Kind == Kind.Board || spot.Kind == Kind.Sign || spot.Kind != Kind.Hidden && !spot.Beside && far < NameWithin);
                if (spot.Tag.gameObject.activeSelf != show) spot.Tag.gameObject.SetActive(show);
                if (!show) continue;

                // 멀리서는 아이콘만, 다가가면 이름과 누를 자판이 함께 뜬다. 길목은 어디로 가는 길인지 조금 먼저 보인다.
                bool close = spot == near && banner.alpha < 0.3f, named = close || spot.Kind == Kind.Gate && far < NameWithin || pointing && off;
                if (spot.Plate.activeSelf != named) spot.Plate.SetActive(named);
                if (spot.Cap.activeSelf != close) spot.Cap.SetActive(close);
                InkUi.Draw(spot.Icon, spot.Kind == Kind.Folk && !spot.News ? Glyph.Talk : spot.Glyph);
                string arrow = !(pointing && off) ? "" : underHud || at.x < -half.x + 40f ? "◀ " : at.x > half.x - 40f ? "▶ " : at.y > half.y - 40f ? "▲ " : "▼ ";
                spot.Label.text = arrow + spot.Title;           // 화면 밖의 큰 이야기는 가장자리에서 그쪽을 가리킨다
                spot.Rect.sizeDelta = new Vector2(named ? IconSize + spot.Label.preferredWidth + (close ? 98f : 34f) : IconSize, IconSize);
                float bob = spot.News && !close ? Mathf.Sin(Time.time * 3f + spot.Rect.GetSiblingIndex()) * 4f : 0f;
                float width = spot.Rect.sizeDelta.x * 0.5f + 16f;
                if (pointing) at = new Vector2(Mathf.Clamp(at.x, -half.x + width + 116f, half.x - width), Mathf.Clamp(at.y, -half.y + 100f, half.y - 260f));
                if (pointing && at.x + width > half.x - dial.Reach) at.y = Mathf.Max(at.y, -half.y + 182f);          // 오른쪽 아래의 곳 이름과 시각을 덮지 않는다
                if (!pointing && Mathf.Abs(at.x - head.x) < width + 20f && at.y > head.y - 130f && at.y < head.y) at.y = head.y;       // 주인공의 얼굴을 덮지 않는다
                if (!pointing && at.y > half.y - 800f) at.x = Mathf.Max(at.x, -half.x + 126f + width);          // 왼쪽 단추 밑으로 들어가지 않는다
                if (at.y > panels) at.x = Mathf.Min(at.x, half.x - QuestStrip.Wide - 40f - width);
                spot.Rect.anchoredPosition = at + new Vector2(0f, bob);
                if (spot == near) spot.Rect.SetAsLastSibling();
            }
            Untangle();

            bool talking = speaking != null && speakLeft > 0f;
            if (bubble.gameObject.activeSelf != talking) bubble.gameObject.SetActive(talking);
            if (!talking) return;
            speakLeft -= Time.deltaTime;
            FieldPoint mouth = speaking == self ? App.At : PointOf(speaking);
            Vector2 over = App.ToScreen(new Vector3((float)mouth.X, speaking.Lift, (float)mouth.Z));
            bubble.anchoredPosition = new Vector2(Mathf.Clamp(over.x, -half.x + 280f, half.x - 280f), Mathf.Min(over.y + 56f, half.y - 12f - bubble.sizeDelta.y));          // 길 끝에 서도 말이 화면 위로 잘리지 않는다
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
        private IEnumerator Begin(StoryScene scene, Surprise surprise = Surprise.None)
        {
            if (!scene.InPlace) { Chosen = scene; done = true; yield break; }
            var story = new StoryPlayer(App, scene, view) { Surprise = surprise };
            int today = App.State.Day, hour = App.State.Hour;
            yield return story.Run();
            if (story.Withdrawn) yield break;       // 청한 비무를 물렸다. 시간도 흐르지 않는다
            Ending = story.Ending;
            if (App.State.Day == today && App.State.Hour == hour) App.State.PassHours(1);       // 이야기 하나, 싸움 한 번에 한 시진
            if (Ending == null && App.State.Place == Here.Name)
            {
                string before = App.HeroFace;
                Outfit fresh = App.Library.HeroOf(App.State).Claim(App.State);
                if (fresh != null)
                {
                    yield return App.Cover();
                    yield return App.PutOn(fresh, before);
                    view.Raise();
                    yield return App.Uncover();
                }
            }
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

        /// <summary>연무장 — 전수를 받거나, 대련과 도장깨기로 이어진다.</summary>
        private IEnumerator Train(Sect sect)
        {
            var hall = new SectScreen(App, sect);
            yield return Visit(hall);
            if (hall.Chosen != null) yield return Begin(hall.Chosen);
        }

        /// <summary>표지판을 읽고, 팔을 골랐으면 그 길목으로 걸어간다.</summary>
        private IEnumerator ReadSign(FieldPoint at)
        {
            var sign = new SignScreen(App, Here, at);
            yield return Visit(sign);
            toward = sign.Toward?.To;
        }

        /// <summary>표지판에서 고른 길목. 화면이 돌아오면 그리로 걷는다.</summary>
        private string toward;

        private IEnumerator Say(Spot spot, string line)
        {
            Speak(spot, line);
            speaking = spot;
            yield break;
        }

        /// <summary>돌등에 불을 붙인다. 다 풀리면 숨은 길목이 나타난다.</summary>
        private IEnumerator Kindle(Spot spot, int stone)
        {
            yield return view.Riddle.Touch(stone, line => { Speak(spot, line); speaking = spot; });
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
            if (App.Library.DaysTo(App.State.Place, to) == 0) { Go(to); yield break; }       // 같은 고을의 옆 구역은 그대로 걸어 나간다
            yield return AskWay(to);
            if (way == Way.Road) StepOut(to);
            else if (way == Way.Haste) Go(to);
        }

        private enum Way { Stay, Road, Haste }
        private Way way;

        /// <summary>오른쪽 띠 둘이 함께 쓰는 높이. 그 밑에는 날과 시각이 선다.</summary>
        private const float Aside = 760f;

        /// <summary>길을 걸어서 갈지, 서둘러 갈지. 길이 그려진 곳만 걸을 수 있다. 길 위에서는 그냥 나아간다.</summary>
        private IEnumerator AskWay(string to)
        {
            Place town = App.Library.TownOf(Here.Name), road = Here.IsRoad ? null : App.Library.RoadBetween(town.Name, to);
            int days = App.Library.DaysTo(App.State.Place, to);
            var talk = new TalkBox(App);
            string asked = (App.State.NeedsRest ? "휴식이 필요한 몸. " : "") + to + "까지 " + days + "일 길.";
            if (road != null)
            {
                yield return talk.Ask("", asked + " 가는 길은 " + road.Name + ".", "길을 따라 걷기", "서둘러 가기", "조금 더 머물기");
                way = talk.Chosen == 0 ? Way.Road : talk.Chosen == 1 ? Way.Haste : Way.Stay;
            }
            else
            {
                yield return talk.Ask("", asked, Here.IsRoad ? "마저 걷기" : "출발", "조금 더 머물기");
                way = talk.Chosen == 0 ? Way.Haste : Way.Stay;
            }
            talk.Close();
        }

        private void StepOut(string to)
        {
            Place road = App.Library.SetOut(App.State, to);
            done = true;
        }

        private void Go(string to)
        {
            bool walked = Here.IsRoad;
            int days = App.Library.Travel(App.State, to);
            if (days > 0) App.Announce(new[] { App.Library.TownOf(to).Name + " 도착   " + days + "일" });
            Travelled = days > 0 && !walked;        // 길에서 생기는 일은 서둘러 갈 때만 저절로 벌어진다. 걸을 때는 길 위에 놓여 있다
            done = true;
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
            shownFor = Mathf.Max(shownFor, 10f);
            if (speaking != null) yield break;          // 말풍선만 띄웠다. 바뀐 것이 없다
            App.Save();
            if (App.Library.AutomaticScene(App.State) != null) { done = true; yield break; }
            Refresh();
            Spot gate = toward == null ? null : spots.Find(s => s.Kind == Kind.Gate && s.Tag.name == "Gate " + toward);
            toward = null;
            if (gate != null) WalkTo(gate.At, gate);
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

        /// <summary>소지품은 장비와 물건 두 장이다. 한 장에서 다른 장으로 넘긴다.</summary>
        private IEnumerator OpenGoods()
        {
            bool gears = true;
            while (true)
            {
                IPack pack = gears ? new GearScreen(App) : (IPack)new GoodsScreen(App);
                yield return Visit(pack);
                if (!pack.Turned) yield break;
                gears = !gears;
            }
        }

        /// <summary>만상비 앞. 상대를 고르면 그 자리에서 겨룬다.</summary>
        private IEnumerator FaceEcho()
        {
            var stele = new EchoScreen(App);
            yield return Visit(stele);
            if (stele.Boss == null) yield break;
            StoryRunner runner = App.Library.FaceEcho(App.State, stele.Boss, stele.Depth);
            yield return new StoryPlayer(App, App.Library.Echo, runner, view).Run();
        }

        private IEnumerator OpenFolk() => Visit(new FolkScreen(App));
        private IEnumerator OpenJournal() => Visit(new JournalScreen(App));
        private IEnumerator OpenRest() => Visit(new RestScreen(App, Here));
        private IEnumerator OpenShop() => Visit(new ShopScreen(App, Here));

        private IEnumerator OpenMap()
        {
            var map = new MapScreen(App);
            yield return map.Run();
            if (map.Target != null)
            {
                yield return AskWay(map.Target);
                if (way == Way.Road) StepOut(map.Target);
                else if (way == Way.Haste) { yield return map.March(); Go(map.Target); }
            }
            map.Close();
        }

        private IEnumerator OpenSelf() => Visit(new SelfScreen(App));

        private IEnumerator OpenSaves()
        {
            App.Save();
            return PickSave(true);
        }

        /// <summary>불러오기만 할 때는 먼저 저장하지 않는다. 마지막 자동 저장으로 되돌아가려는 것일 수 있다.</summary>
        private IEnumerator OpenLoads() => PickSave(false);

        private IEnumerator PickSave(bool writing)
        {
            var saves = new SaveScreen(App, writing, true);
            yield return Visit(saves);
            if (saves.Loaded == null) yield break;
            App.Reloading = saves.Loaded;
            done = true;
        }

        /// <summary>길을 막는 것이 다가오면 먼저 덤빈다. 한 번 겪고 나면 멀어졌다 돌아오기 전에는 놓아준다.</summary>
        private void Beset()
        {
            foreach (Spot spot in spots)
            {
                if (spot.Scene == null || spot.Scene.Ambush <= 0) continue;
                if (IsPrey(spot)) { Prowl(spot); if (busy) return; continue; }
                double far = App.At.To(PointOf(spot));
                if (far > spot.Scene.Ambush + 3) App.Shaken.Remove(spot.Scene.Name);
                if (far > spot.Scene.Ambush || !App.Shaken.Add(spot.Scene.Name)) continue;
                Sound.Play("notice", 0.8f);
                Do(() => Meet(spot));
                return;
            }
        }

        private static readonly (KeyCode key, string button)[] Keys =
        {
            (KeyCode.C, "Arts"), (KeyCode.B, "Folk"), (KeyCode.I, "Goods"), (KeyCode.J, "Journal"), (KeyCode.R, "Rest"), (KeyCode.M, "Road"), (KeyCode.P, "Self"), (KeyCode.K, "Saves"),
        };

        public IEnumerator Run()
        {
            while (!done)
            {
                if (!busy)
                {
                    // 단추가 선택된 채 남으면 [Space] 가 그 단추까지 누른다.
                    UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
                    if (!swinging) Walk();
                    if (Press.Down(KeyCode.F) && !busy && !swinging) { taught = true; App.StartCoroutine(Strike()); }
                    Spot near = Nearest();
                    if (!busy) DrawTags(near);
                    DrawBanner();
                    foreach ((KeyCode key, string button) in Keys) if (Press.Down(key)) hud.Find(button).GetComponent<Button>().onClick.Invoke();
                    if (!busy) Warn();
                    if (!busy) Beset();
                    if (!busy && Press.Down(KeyCode.Escape)) Do(Leave);
                    if (!busy && !swinging && near != null && Press.Go()) { taught = true; Do(() => Meet(near)); }
                }
                view.Look();
                yield return null;
            }
            view.Clear();
        }
    }

    /// <summary>소지품의 한 장.</summary>
    internal interface IPack : IVisit
    {
        /// <summary>닫힌 것이 아니라 다음 장으로 넘겼는가.</summary>
        bool Turned { get; }
    }

    /// <summary>마을에서 잠깐 들르는 화면.</summary>
    internal interface IVisit
    {
        IEnumerator Run();
        void Close();
    }
}
