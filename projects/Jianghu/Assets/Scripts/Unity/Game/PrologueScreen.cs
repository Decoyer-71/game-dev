using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 여정이 시작되기 직전까지를 보여 주는 오프닝. <c>Resources/Opening/배경/</c> 의 대본을 따른다.
    /// 영상(<c>film</c>)이 있으면 틀고, 없으면 원화를 천천히 밀고 당긴다. 폴더가 없는 주인공은 바로 이야기로 들어간다.
    /// 대본에 「이야기 도중」 이라고 적힌 주인공은 떠날 때가 아니라 첫 장면을 겪은 뒤에 본다(<c>> 오프닝</c>).
    /// 두 번 누르면 건너뛴다.
    /// </summary>
    internal sealed class PrologueScreen : GameScreen
    {
        private const float Melt = 0.55f, Bar = 60f, Lower = 36f, Late = 0.25f;

        private sealed class Cut
        {
            public string Picture;
            public List<KeyValuePair<float, string>> Words;          // 몇 초부터 무슨 말
            public float Seconds;
            public Vector3 From, To;         // x · y 는 옮김(%), z 는 배율
            public List<KeyValuePair<float, string>> Sounds;
        }

        private readonly List<Cut> cuts = new List<Cut>();
        private readonly string folder, background;
        private readonly RawImage back, front;
        private readonly Text words, hint;
        private readonly CanvasGroup veil;
        private float hinted;
        private bool done;

        public PrologueScreen(GameApp app, string background) : base(app, "Prologue")
        {
            this.background = background;
            folder = "Opening/" + background + "/";
            TextAsset script = Resources.Load<TextAsset>(folder + "대본");
            if (script != null) foreach (string line in script.text.Split('\n')) Read(line.Trim());
            veil = Root.gameObject.AddComponent<CanvasGroup>();
            veil.alpha = 0f;
            InkUi.Place(InkUi.Fill(Root, "Dark", Color.black, true).gameObject, 0, 0, 1, 1);
            back = Picture("Back");
            front = Picture("Front");
            for (int i = 0; i < 2; i++)
                InkUi.Place(InkUi.Fill(Root, "Bar", Color.black).gameObject, 0, i, 1, i, 0, i == 0 ? 0 : -Bar, 0, i == 0 ? -Bar : 0);
            words = InkUi.Label(Root, "Words", "", 34, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Pin(words.gameObject, 0.5f, 0f, 0, Bar + 46, 1300, 60);
            hint = InkUi.Label(Root, "Hint", "한 번 더 누르면 넘어가기", 20, InkUi.Paper, TextAnchor.MiddleRight).Outlined();
            InkUi.Pin(hint.gameObject, 1f, 0f, -36, Bar * 0.5f, 420, 40, 1f, 0.5f);
            hint.color = Color.clear;
        }

        public bool Empty => cuts.Count == 0;

        /// <summary>떠날 때 틀지 않고 이야기가 부를 때 튼다.</summary>
        public bool Midway { get; private set; }

        private RawImage Picture(string name)
        {
            RawImage picture = InkUi.Picture(Root, name, null);
            InkUi.Place(picture.gameObject, 0, 0, 1, 1);
            picture.color = Color.clear;
            return picture;
        }

        private void Read(string line)
        {
            if (line.Length == 0 || line.StartsWith("//")) return;
            if (line == "이야기 도중") { Midway = true; return; }
            string[] part = line.Split('|');
            string[] way = part[2].Split('>');
            cuts.Add(new Cut { Picture = part[0].Trim(), Seconds = Number(part[1]), From = Spot(way[0]), To = Spot(way[1]), Words = Lines(part[3]), Sounds = Cues(part.Length > 4 ? part[4] : "") });
        }

        /// <summary>「이름@초」를 쉼표로 늘어놓은 소리. 컷이 시작한 때부터 잰다.</summary>
        private static List<KeyValuePair<float, string>> Cues(string text)
        {
            var cues = new List<KeyValuePair<float, string>>();
            foreach (string one in text.Split(','))
            {
                string[] part = one.Trim().Split('@');
                if (part.Length == 2) cues.Add(new KeyValuePair<float, string>(Number(part[1]), part[0]));
            }
            return cues;
        }

        /// <summary>「말 / 말@초」. 초가 없는 첫 말은 컷과 함께 시작한다.</summary>
        private static List<KeyValuePair<float, string>> Lines(string text)
        {
            var lines = new List<KeyValuePair<float, string>>();
            foreach (string one in text.Split('/'))
            {
                string[] part = one.Trim().Split('@');
                lines.Add(new KeyValuePair<float, string>(part.Length == 2 ? Number(part[1]) : 0f, part[0].Trim()));
            }
            return lines;
        }

        private static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);

        private static Vector3 Spot(string text)
        {
            string[] part = text.Trim().Split(' ');
            return new Vector3(Number(part[1]), Number(part[2]), Number(part[0]));
        }

        public IEnumerator Run()
        {
            Score.At("오프닝 " + background);
            Sound.Ambience("wind");
            VideoClip film = Resources.Load<VideoClip>(folder + "film");
            if (film != null) yield return Reel(film);
            else yield return Paintings();
            if (done) App.StartCoroutine(Sound.Hush(0.4f));
            words.text = "";
            hint.text = "";
            back.color = Color.clear;
            float dim = done ? 0.6f : 1.4f;
            for (float t = 0f; t < dim; t += Tick.Step) { front.color = Color.Lerp(Color.white, Color.black, t / dim); yield return null; }
            front.color = Color.black;
            yield return App.Linger(done, 2.4f);
        }

        // ─────────────── 원화 ───────────────

        private IEnumerator Paintings()
        {
            for (int i = 0; i < cuts.Count && !done; i++)
            {
                Cut cut = cuts[i];
                back.texture = front.texture;
                back.color = front.color;
                back.rectTransform.localScale = front.rectTransform.localScale;
                back.rectTransform.anchoredPosition = front.rectTransform.anchoredPosition;
                front.texture = Resources.Load<Texture2D>(folder + cut.Picture);
                for (float t = 0f; t < cut.Seconds && !done; t += Tick.Step)
                {
                    float p = Mathf.SmoothStep(0f, 1f, t / cut.Seconds * 0.85f + 0.075f);
                    Vector3 at = Vector3.Lerp(cut.From, cut.To, p);
                    Rect screen = ((RectTransform)Root).rect;
                    front.rectTransform.localScale = Vector3.one * at.z;
                    front.rectTransform.anchoredPosition = new Vector2(at.x, at.y) * (screen.width * 0.01f);
                    front.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / Melt));
                    veil.alpha = i == 0 ? Mathf.Clamp01(t / 0.8f) : 1f;
                    Pass(t, cut);
                    yield return null;
                }
            }
        }

        // ─────────────── 영상 ───────────────

        private IEnumerator Reel(VideoClip film)
        {
            var screen = new RenderTexture((int)film.width, (int)film.height, 0);
            var player = Root.gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.clip = film;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = screen;
            player.audioOutputMode = VideoAudioOutputMode.None;       // 말과 곡은 게임이 튼다
            player.Prepare();
            Cut shown = null;
            for (float wait = 0f; !player.isPrepared && wait < 3f; wait += Tick.Step) yield return null;
            front.texture = screen;
            front.color = Color.white;
            front.rectTransform.anchoredPosition = new Vector2(0f, -Lower);       // 머리가 위쪽 띠에 물리지 않게
            player.Play();
            for (float wait = 0f; player.frame < 1 && wait < 1f; wait += Tick.Step) yield return null;      // 말과 소리가 그림보다 앞서지 않게
            float t = 0f, start = 0f, seen = 0f, idle = player.frame < 1 ? Frozen : 0f;
            for (int i = 0; i < cuts.Count && !done; start += cuts[i].Seconds, i++)
            {
                for (; t < start + cuts[i].Seconds && !done; t += Tick.Step)
                {
                    // 말은 영상의 시계를 따른다. 영상이 멎었으면 제 시계로 흘러 갇히지 않는다
                    if (idle < Frozen && (float)player.time > seen) { t = seen = (float)player.time; idle = 0f; }
                    else idle += Tick.Step;
                    if (idle >= Frozen && shown != cuts[i]) Still(shown = cuts[i]);
                    veil.alpha = Mathf.Clamp01(t / 0.8f);
                    Pass(t - start, cuts[i]);
                    yield return null;
                }
            }
            player.Pause();
        }

        /// <summary>영상이 이만큼(초) 멎어 있으면 다시 돌아오지 않는다고 본다. 남은 컷은 원화로 잇는다 — 까만 화면에 말만 흐르지 않게.</summary>
        private const float Frozen = 1.2f;

        private void Still(Cut cut)
        {
            front.texture = Resources.Load<Texture2D>(folder + cut.Picture);
            front.color = Color.white;
        }

        // ─────────────── 말 ───────────────

        private void Pass(float at, Cut cut)
        {
            while (cut.Sounds.Count > 0 && at >= cut.Sounds[0].Key) 
            {
                string sound = cut.Sounds[0].Value;
                if (sound.StartsWith("Voice/")) Sound.Narrate(sound);
                else if (sound.StartsWith("Scene/")) Sound.Play(sound, 0.6f, 1f, 0f);       // 영상과 한 몸인 현장 소리. 높낮이를 흔들면 그림과 어긋난다
                else Sound.Play(sound);
                cut.Sounds.RemoveAt(0);
            }
            int now = 0;
            while (now + 1 < cut.Words.Count && at >= cut.Words[now + 1].Key) now++;
            float from = cut.Words[now].Key, until = now + 1 < cut.Words.Count ? cut.Words[now + 1].Key : cut.Seconds;
            words.text = cut.Words[now].Value;
            float shown = Mathf.Clamp01((at - from - Late) / 0.35f) * Mathf.Clamp01((until - at) / 0.35f);
            words.color = new Color(InkUi.Paper.r, InkUi.Paper.g, InkUi.Paper.b, shown);
            hinted -= Tick.Step;
            hint.color = new Color(InkUi.Paper.r, InkUi.Paper.g, InkUi.Paper.b, Mathf.Clamp01(hinted) * 0.9f);
            if (!Press.Go() && !Press.Back() && !Input.GetMouseButtonDown(0)) return;
            if (hinted > 0f) done = true;
            hinted = 2.4f;
        }
    }
}
