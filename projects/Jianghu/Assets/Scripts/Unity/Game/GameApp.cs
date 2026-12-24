using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 게임의 흐름. 표지 → (이야기 ↔ 머무는 곳 ↔ 길) → 결말.
    /// 화면은 저마다 <c>Run()</c> 하나를 가진 코루틴이고, 여기서 차례로 부른다. 규칙은 전부 Core 에 있다.
    /// </summary>
    internal sealed class GameApp : MonoBehaviour
    {
        public StoryLibrary Library { get; private set; }
        private JourneyState state;
        public JourneyState State { get => state; private set { state = value; if (value != null) InkUi.Follow(value.Alignment); } }
        public WorldStage Stage { get; private set; }

        /// <summary>화면들이 붙는 자리.</summary>
        public RectTransform Screen { get; private set; }

        /// <summary>마을에서 주인공이 선 자리와 보는 쪽(동 · 북). 이야기를 보고 돌아와도 그 자리다.</summary>
        public FieldPoint At { get; set; }
        public Vector2 Way { get; set; } = Vector2.down;
        private string standing;
        private bool resting;

        private readonly Dictionary<string, int> spoken = new Dictionary<string, int>();

        /// <summary>그 사람의 다음 말.</summary>
        public string WordOf(Passerby person)
        {
            int turn = spoken.TryGetValue(person.Name, out int before) ? before : 0;
            spoken[person.Name] = turn + 1;
            return person.Say(State, turn);
        }

        /// <summary>다른 곳에서 왔으면 그쪽 길목에, 저장을 이었으면 객잔 앞이나 첫 길목에 선다.</summary>
        private void Arrive()
        {
            if (standing == State.Place) return;
            Place place = Library.Places[State.Place];
            FieldGate gate = standing == null ? null : Library.GateFrom(place, standing);
            FieldPoint at = gate != null ? gate.At : place.InnPrice > 0 ? place.InnAt : place.Field.Gates[0].At;
            At = place.Field.Nearest(at);
            var inward = new Vector2(place.Field.Width * 0.5f - (float)At.X, place.Field.Depth * 0.5f - (float)At.Z);
            Way = gate != null ? inward : Vector2.down;
            standing = State.Place;
            Shaken.Clear();
        }

        /// <summary>목소리와 영상의 이름. 무엇을 입든 같은 사람이다.</summary>
        public string HeroSelf => Library.HeroOf(State.Alignment).Look;

        /// <summary>지금 차림의 주인공 — 대화 그림과 지도의 얼굴.</summary>
        public string HeroFace => Library.HeroOf(State.Alignment).LookIn(State);

        /// <summary>든 병기에 맞는 주인공의 모습. 그려 두지 않은 병기는 지금 차림으로 선다.</summary>
        public string HeroLook
        {
            get
            {
                LearnedArt art = State?.EquippedIn(ArtKind.Attack);
                switch (art?.Art.Discipline)
                {
                    case Discipline.Blade: return Holding("_도");
                    case Discipline.Spear: return Holding("_창");
                    case Discipline.Fist: return Holding("_권");
                    case Discipline.Dagger: return Holding("_단검");
                    default: return HeroFace;
                }
            }
        }

        private string Holding(string weapon) => DotSheet.Exists(HeroFace + weapon) ? HeroFace + weapon : HeroFace;

        /// <summary>새로 이룬 일이 있으면 차림이 바뀐다. 막이 내려 있을 때 부른다.</summary>
        public IEnumerator Attire()
        {
            string before = HeroFace;
            Outfit fresh = Library.HeroOf(State.Alignment).Claim(State);
            if (fresh != null) yield return PutOn(fresh, before);
        }

        /// <summary>새 차림을 보인다. 막이 내린 채 시작하고 내린 채 끝난다.</summary>
        public IEnumerator PutOn(Outfit fresh, string before)
        {
            var screen = new OutfitScreen(this, fresh, before);
            yield return Uncover(0.3f);
            yield return screen.Run();
            yield return Cover();
            screen.Close();
        }

        private Image curtain;
        private ToastLine toast;

        /// <summary>저장 파일 이름. 자동으로 걷는 점검 스크립트는 다른 이름을 써서 사람의 여정을 덮지 않는다.</summary>
        public static string SaveName = "journey.txt";
        public static bool HasSave => JourneySlots.Has(0);

        /// <summary>여정 중에 저장 목록에서 불러오기로 한 것. 표지를 거치지 않고 바로 이어진다.</summary>
        public JourneyState Reloading { get; set; }

        /// <summary>한 번 덮쳤다가 놓아준 것들. 멀어졌다 돌아와야 다시 덤빈다.</summary>
        public readonly HashSet<string> Shaken = new HashSet<string>();

        public static GameApp Build(Transform canvas)
        {
            GameObject root = InkUi.Group(canvas, "Game");
            var app = root.AddComponent<GameApp>();
            app.Compose(root.transform);
            return app;
        }

        private void Compose(Transform root)
        {
            Screen = InkUi.Group(root, "Screen").GetComponent<RectTransform>();
            toast = ToastLine.Build(root);
            curtain = InkUi.Fill(root, "Curtain", Color.black, true);
            InkUi.Place(curtain.gameObject, 0, 0, 1, 1);

            GameWindow.Open();
            Library = LoadLibrary();
            Stage = WorldStage.Create();
            StartCoroutine(Flow());
        }

        private static StoryLibrary LoadLibrary()
        {
            var chapters = new List<string>();
            var files = new List<TextAsset>(Resources.LoadAll<TextAsset>("Story"));
            files.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (TextAsset file in files) if (file.name.StartsWith("ch")) chapters.Add(file.text);
            return StoryLibrary.Load(name => Resources.Load<TextAsset>("Story/" + name)?.text ?? "", chapters);
        }

        // ─────────────── 흐름 ───────────────

        private IEnumerator Flow()
        {
            while (true)
            {
                Stage.ClearActors();
                Stage.Show("나루");
                Score.At("표지");
                Stage.Enter(Library.Heroes[0].Look, -1.9f, true).Rest = DotMotion.Stand;
                Stage.Aim(StageShot.Wide, 0f);
                var title = new TitleScreen(this);
                yield return Uncover();
                yield return title.Run();
                title.Close();
                if (title.Loaded != null) State = title.Loaded;
                else
                {
                    var heroes = new HeroScreen(this);
                    yield return heroes.Run();
                    heroes.Close();
                    if (heroes.Chosen == null) continue;
                    State = Library.Begin(heroes.Chosen, heroes.HeroName, (uint)System.Environment.TickCount | 1u);
                    yield return Cover();
                    yield return Prologue(heroes.Chosen.Background, false);
                }
                yield return Cover();
                do
                {
                    if (Reloading != null) State = Reloading;
                    Reloading = null;
                    standing = null;
                    resting = false;
                    spoken.Clear();
                    Shaken.Clear();
                    yield return Journey();
                }
                while (Reloading != null);
            }
        }

        /// <summary>주인공의 오프닝. 새로 떠날 때나, 대본이 정했으면 첫 장면 뒤에 본다. 막이 내린 채 시작하고 내린 채 끝난다.</summary>
        internal IEnumerator Prologue(string background, bool midway)
        {
            var prologue = new PrologueScreen(this, background);
            if (!prologue.Empty && prologue.Midway == midway)
            {
                toast.Hush(true);
                yield return Uncover(0f);
                yield return prologue.Run();
                yield return Cover(0f);
                toast.Hush(false);
            }
            prologue.Close();
        }

        /// <summary>한 사람의 여정. 표지로 돌아가면 멈춘다. 장이 매듭지어져도 여정은 이어진다.</summary>
        private IEnumerator Journey()
        {
            while (true)
            {
                yield return Attire();
                StoryScene scene = Library.AutomaticScene(State);
                if (scene == null)
                {
                    Arrive();
                    var place = new PlaceScreen(this);
                    yield return Uncover();
                    yield return place.Run();
                    yield return Cover();
                    place.Close();
                    if (Reloading != null) yield break;
                    if (place.Leaving) { Save(); yield break; }
                    if (place.Ending != null)
                    {
                        yield return Tie(place.Ending);
                        if (resting) yield break;
                        continue;
                    }
                    scene = place.Travelled ? Library.RoadScene(State) : place.Chosen;
                }

                if (scene != null)
                {
                    var story = new StoryPlayer(this, scene);
                    yield return story.Run();
                    if (story.Ending != null)
                    {
                        yield return Tie(story.Ending);
                        if (resting) yield break;
                        continue;
                    }
                }
                Save();
            }
        }

        /// <summary>장의 매듭을 보여 준다. 표지로 가겠다고 하면 <see cref="resting"/>.</summary>
        private IEnumerator Tie(string name)
        {
            Save();
            var ending = new EndingScreen(this, name);
            yield return ending.Run();
            resting = ending.Leaving;
            ending.Close();
        }

        /// <summary>자동 저장 한 장을 새로 넘기는 간격(초). 땅을 옮기면 그 전이라도 넘긴다.</summary>
        private const float AutoEvery = 180f;
        private float autoAt = -1f;
        private string autoPlace;

        /// <summary>이어하기를 적고, 때가 되면 자동 저장 한 장을 더 남긴다.</summary>
        public void Save()
        {
            JourneySlots.Write(0, State);
            if (autoAt >= 0f && Time.realtimeSinceStartup - autoAt < AutoEvery && autoPlace == State.Place) return;
            KeepBehind();
        }

        /// <summary>지금 여정을 자동 저장 한 장으로 남긴다. 다른 기록을 불러오기 전에도 부른다 — 하던 것이 날아가지 않게.</summary>
        public void KeepBehind()
        {
            JourneySlots.WriteAuto(State);
            autoAt = Time.realtimeSinceStartup;
            autoPlace = State.Place;
        }

        // ─────────────── 화면 사이 ───────────────

        public IEnumerator Cover(float seconds = 0.35f) => Fade(1f, seconds);
        public IEnumerator Uncover(float seconds = 0.5f) => Fade(0f, seconds);

        private IEnumerator Fade(float to, float seconds)
        {
            float from = curtain.color.a;
            curtain.raycastTarget = true;
            for (float t = 0f; t < seconds && !Mathf.Approximately(from, to); t += Tick.Step)
            {
                curtain.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            curtain.color = new Color(0, 0, 0, to);
            curtain.raycastTarget = to > 0.5f;
        }

        public void Announce(IEnumerable<string> lines)
        {
            bool any = false, paid = false;
            foreach (string line in lines) { toast.Add(line); any = true; paid |= line.Contains("은전 +"); }
            if (any) Sound.Play(paid ? "coin" : "notice", 0.7f);
        }

        /// <summary>화면의 한 점이 마을 땅의 어디인가.</summary>
        public FieldPoint ToGround(Vector3 pixel)
        {
            Ray ray = Stage.Eye.ScreenPointToRay(pixel);
            Vector3 at = ray.GetPoint(ray.direction.y < -0.01f ? -ray.origin.y / ray.direction.y : 60f);
            return new FieldPoint(at.x, at.z);
        }

        /// <summary>세계의 한 점이 화면 어디인가 — 머리 위 이름표와 피해 숫자의 자리.</summary>
        public Vector2 ToScreen(Vector3 world)
        {
            Vector3 pixel = Stage.Eye.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Screen, pixel, null, out Vector2 local);
            return local;
        }
    }

    /// <summary>화면 위쪽에 잠깐 떴다 사라지는 알림.</summary>
    internal sealed class ToastLine : MonoBehaviour
    {
        private const float Seconds = 3.4f;

        private bool hushed;

        /// <summary>영상이 도는 동안에는 알림을 감추고 시계도 멈춘다. 끝나면 이어서 보인다.</summary>
        public void Hush(bool on) => hushed = on;

        public static ToastLine Build(Transform parent)
        {
            GameObject go = InkUi.Group(parent, "Toasts");
            InkUi.Pin(go, 0.5f, 1f, 0f, -26f, 480f, 10f, 0.5f, 1f);
            VerticalLayoutGroup stack = UiFactory.VerticalStack(go, 0, 8f);
            stack.childAlignment = TextAnchor.UpperCenter;
            go.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return go.AddComponent<ToastLine>();
        }

        public void Add(string line)
        {
            Image back = InkUi.Panel(transform, "Toast", 0.94f, Cut.Slab);
            back.raycastTarget = false;
            back.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
            Text text = InkUi.Label(back.transform, "Text", line, 22, InkUi.Gold, TextAnchor.MiddleCenter);
            InkUi.Place(text.gameObject, 0, 0, 1, 1, 12, 2, 12, 2);
            StartCoroutine(Leave(back.gameObject.AddComponent<CanvasGroup>()));
        }

        private IEnumerator Leave(CanvasGroup group)
        {
            for (float t = 0f; t < Seconds; t += Tick.Step)
            {
                while (hushed) { group.alpha = 0f; yield return null; }
                group.alpha = Mathf.Min(1f, t / 0.25f, (Seconds - t) / 0.6f);
                yield return null;
            }
            Destroy(group.gameObject);
        }
    }

    /// <summary>화면 하나의 뼈대 — 뿌리 오브젝트 하나를 세우고 치운다.</summary>
    internal abstract class GameScreen
    {
        protected readonly GameApp App;
        protected readonly Transform Root;

        protected GameScreen(GameApp app, string name)
        {
            App = app;
            InkUi.Open();
            Root = InkUi.Group(app.Screen, name).transform;
        }

        public void Close()
        {
            if (Root != null) Object.Destroy(Root.gameObject);
        }

        private string held;

        /// <summary>
        /// 목록 화면이 매 순간 묻는다 — 닫는 자판(<paramref name="same"/> 는 연 자판)을 눌렀는가.
        /// 방향키를 누르면 첫 단추가 잡히고, 줄이 새로 그려져도 잡고 있던 단추를 다시 잡는다.
        /// </summary>
        protected bool Dismissed(KeyCode same = KeyCode.None)
        {
            if (Press.Back() || same != KeyCode.None && Press.Down(same)) return true;
            UnityEngine.EventSystems.EventSystem events = UnityEngine.EventSystems.EventSystem.current;
            if (events == null) return false;
            GameObject now = events.currentSelectedGameObject;
            if (now != null && now.transform.IsChildOf(Root)) { held = now.name; return false; }
            bool arrow = Input.GetAxisRaw("Vertical") != 0f || Input.GetAxisRaw("Horizontal") != 0f;
            if (held == null && !arrow) return false;
            Button first = null;
            foreach (Button button in Root.GetComponentsInChildren<Button>())
            {
                if (!button.interactable || button.navigation.mode == Navigation.Mode.None) continue;
                first ??= button;
                if (button.name == held) { first = button; break; }
            }
            if (first != null) events.SetSelectedGameObject(first.gameObject);
            return false;
        }
    }
}
