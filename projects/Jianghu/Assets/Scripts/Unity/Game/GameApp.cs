using System.Collections;
using System.Collections.Generic;
using System.IO;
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
        public JourneyState State { get; private set; }
        public WorldStage Stage { get; private set; }

        /// <summary>화면들이 붙는 자리.</summary>
        public RectTransform Screen { get; private set; }

        /// <summary>거리에서 주인공이 선 자리와 보는 쪽. 이야기를 보고 돌아와도 그 자리다.</summary>
        public float StreetX { get; set; }
        public bool StreetRight { get; set; } = true;
        private string street;

        /// <summary>든 병기에 맞는 주인공의 모습.</summary>
        public string HeroLook
        {
            get
            {
                LearnedArt art = State?.EquippedIn(ArtKind.Attack);
                switch (art?.Art.Discipline)
                {
                    case Discipline.Blade: return "주인공_도";
                    case Discipline.Spear: return "주인공_창";
                    case Discipline.Fist: return "주인공_권";
                    case Discipline.Dagger: return "주인공_단검";
                    default: return "주인공";
                }
            }
        }

        private Image curtain;
        private ToastLine toast;

        /// <summary>저장 파일 이름. 자동으로 걷는 점검 스크립트는 다른 이름을 써서 사람의 여정을 덮지 않는다.</summary>
        public static string SaveName = "journey.txt";
        private static string SavePath => Path.Combine(Application.persistentDataPath, SaveName);
        public static bool HasSave => File.Exists(SavePath);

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
            return StoryLibrary.Load(name => Resources.Load<TextAsset>("Story/" + name).text, chapters);
        }

        // ─────────────── 흐름 ───────────────

        private IEnumerator Flow()
        {
            while (true)
            {
                Stage.ClearActors();
                Stage.Show("나루");
                Stage.Enter("주인공", -1.9f, true).Rest = DotMotion.Stand;
                Stage.Aim(StageShot.Wide, 0f);
                var title = new TitleScreen(this);
                yield return Uncover();
                yield return title.Run();
                State = title.Continued ? JourneySave.Read(File.ReadAllText(SavePath), StoryLibrary.FindArt, Library.Weapons)
                                        : new JourneyState(title.HeroName, FirstPlace(), (uint)System.Environment.TickCount | 1u);
                yield return Cover();
                title.Close();
                yield return Journey();
            }
        }

        private string FirstPlace()
        {
            foreach (string name in Library.Places.Keys) return name;
            return null;
        }

        /// <summary>한 사람의 여정. 결말에 닿거나 표지로 돌아가면 끝난다.</summary>
        private IEnumerator Journey()
        {
            while (true)
            {
                StoryScene scene = Library.AutomaticScene(State);
                if (scene == null)
                {
                    if (street != State.Place) { street = State.Place; StreetX = 0.5f; StreetRight = true; }
                    var place = new PlaceScreen(this);
                    yield return Uncover();
                    yield return place.Run();
                    yield return Cover();
                    place.Close();
                    if (place.Leaving) { Save(); yield break; }
                    scene = place.Chosen;
                }

                if (scene != null)
                {
                    var story = new StoryPlayer(this, scene);
                    yield return story.Run();
                    if (story.Ending != null)
                    {
                        var ending = new EndingScreen(this, story.Ending);
                        yield return ending.Run();
                        ending.Close();
                        File.Delete(SavePath);      // 끝난 여정이다. 다음은 새 여정으로 시작한다
                        yield break;
                    }
                }
                Save();
            }
        }

        public void Save() => File.WriteAllText(SavePath, JourneySave.Write(State));

        // ─────────────── 화면 사이 ───────────────

        public IEnumerator Cover(float seconds = 0.35f) => Fade(1f, seconds);
        public IEnumerator Uncover(float seconds = 0.5f) => Fade(0f, seconds);

        private IEnumerator Fade(float to, float seconds)
        {
            float from = curtain.color.a;
            curtain.raycastTarget = true;
            for (float t = 0f; t < seconds && !Mathf.Approximately(from, to); t += Time.unscaledDeltaTime)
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

        /// <summary>화면의 한 점이 거리의 어디인가.</summary>
        public float ToStreet(Vector3 pixel)
        {
            Ray ray = Stage.Eye.ScreenPointToRay(pixel);
            return ray.origin.x + ray.direction.x * ((WorldStage.ActorZ - ray.origin.z) / ray.direction.z);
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
            Image back = InkUi.Panel(transform, "Toast", InkUi.Ink);
            back.raycastTarget = false;
            back.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
            Text text = InkUi.Label(back.transform, "Text", line, 22, InkUi.Gold, TextAnchor.MiddleCenter);
            InkUi.Place(text.gameObject, 0, 0, 1, 1, 12, 2, 12, 2);
            StartCoroutine(Leave(back.gameObject.AddComponent<CanvasGroup>()));
        }

        private static IEnumerator Leave(CanvasGroup group)
        {
            for (float t = 0f; t < Seconds; t += Time.unscaledDeltaTime)
            {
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
            Root = InkUi.Group(app.Screen, name).transform;
        }

        public void Close()
        {
            if (Root != null) Object.Destroy(Root.gameObject);
        }
    }
}
