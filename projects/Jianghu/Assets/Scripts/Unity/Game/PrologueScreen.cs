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
    /// 두 번 누르면 건너뛴다.
    /// </summary>
    internal sealed class PrologueScreen : GameScreen
    {
        private const float Melt = 0.55f, Bar = 60f, Lower = 36f, Late = 0.25f;

        private struct Cut
        {
            public string Picture, Words;
            public float Seconds;
            public Vector3 From, To;         // x · y 는 옮김(%), z 는 배율
            public List<KeyValuePair<float, string>> Sounds;
        }

        private readonly List<Cut> cuts = new List<Cut>();
        private readonly string folder;
        private readonly RawImage back, front;
        private readonly Text words, hint;
        private readonly CanvasGroup veil;
        private float hinted;
        private bool done;

        public PrologueScreen(GameApp app, string background) : base(app, "Prologue")
        {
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
            string[] part = line.Split('|');
            string[] way = part[2].Split('>');
            cuts.Add(new Cut { Picture = part[0].Trim(), Seconds = Number(part[1]), From = Spot(way[0]), To = Spot(way[1]), Words = part[3].Trim(), Sounds = Cues(part.Length > 4 ? part[4] : "") });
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

        private static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);

        private static Vector3 Spot(string text)
        {
            string[] part = text.Trim().Split(' ');
            return new Vector3(Number(part[1]), Number(part[2]), Number(part[0]));
        }

        public IEnumerator Run()
        {
            Score.At("오프닝");
            Sound.Ambience("wind");
            VideoClip film = Resources.Load<VideoClip>(folder + "film");
            if (film != null) yield return Reel(film);
            else yield return Paintings();
            words.text = "";
            hint.text = "";
            back.color = Color.clear;
            for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime) { front.color = Color.Lerp(Color.white, Color.black, t / 0.7f); yield return null; }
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
                Say(cut.Words);
                for (float t = 0f; t < cut.Seconds && !done; t += Time.unscaledDeltaTime)
                {
                    float p = Mathf.SmoothStep(0f, 1f, t / cut.Seconds * 0.85f + 0.075f);
                    Vector3 at = Vector3.Lerp(cut.From, cut.To, p);
                    Rect screen = ((RectTransform)Root).rect;
                    front.rectTransform.localScale = Vector3.one * at.z;
                    front.rectTransform.anchoredPosition = new Vector2(at.x, at.y) * (screen.width * 0.01f);
                    front.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / Melt));
                    veil.alpha = i == 0 ? Mathf.Clamp01(t / 0.8f) : 1f;
                    Tick(t, cut.Seconds, cut.Sounds);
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
            for (float wait = 0f; !player.isPrepared && wait < 3f; wait += Time.unscaledDeltaTime) yield return null;
            front.texture = screen;
            front.color = Color.white;
            front.rectTransform.anchoredPosition = new Vector2(0f, -Lower);       // 머리가 위쪽 띠에 물리지 않게
            player.Play();
            for (float wait = 0f; player.frame < 1 && wait < 1f; wait += Time.unscaledDeltaTime) yield return null;      // 말과 소리가 그림보다 앞서지 않게
            float t = 0f, start = 0f, seen = 0f;
            for (int i = 0; i < cuts.Count && !done; start += cuts[i].Seconds, i++)
            {
                Say(cuts[i].Words);
                for (; t < start + cuts[i].Seconds && !done; t += Time.unscaledDeltaTime)
                {
                    // 말은 영상의 시계를 따른다. 영상이 멎었으면 제 시계로 흘러 갇히지 않는다
                    if ((float)player.time > seen) t = seen = (float)player.time;
                    veil.alpha = Mathf.Clamp01(t / 0.8f);
                    Tick(t - start, cuts[i].Seconds, cuts[i].Sounds);
                    yield return null;
                }
            }
            player.Pause();
        }

        // ─────────────── 말 ───────────────

        private void Say(string text)
        {
            words.text = text;
            words.color = Color.clear;
        }

        private void Tick(float at, float length, List<KeyValuePair<float, string>> sounds)
        {
            while (sounds.Count > 0 && at >= sounds[0].Key) { Sound.Play(sounds[0].Value); sounds.RemoveAt(0); }
            float shown = Mathf.Clamp01((at - Late) / 0.35f) * Mathf.Clamp01((length - at) / 0.35f);
            words.color = new Color(InkUi.Paper.r, InkUi.Paper.g, InkUi.Paper.b, shown);
            hinted -= Time.unscaledDeltaTime;
            hint.color = new Color(InkUi.Paper.r, InkUi.Paper.g, InkUi.Paper.b, Mathf.Clamp01(hinted) * 0.9f);
            if (!Press.Go() && !Press.Back() && !Input.GetMouseButtonDown(0)) return;
            if (hinted > 0f) done = true;
            hinted = 2.4f;
        }
    }
}
