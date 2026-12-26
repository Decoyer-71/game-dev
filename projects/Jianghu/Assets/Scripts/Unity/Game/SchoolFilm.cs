using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 문파의 상징이 화면을 가득 채우는 짧은 영상. <c>Resources/Cutin/Schools/문파.mp4</c> 를 넣기만 하면 그 문파의 절초에 나온다.
    /// 주인공의 모습 이름(<c>주인공.mp4</c>)으로 두면 어느 문파의 무공을 쓰든 그 사람은 제 영상이 나온다. <c>한칼</c> 이라고 적은 것은 그 칼로 끝난다(<c>BattleScreen.Once</c>).
    /// 모두 같은 차례다 — 고요 다음에 터진다. 터지기 시작하는 자리(<see cref="Breaks"/>)는 <c>자리.txt</c> 에 적는다. 한 절초에 한 번, 처음부터 끝까지 끊지 않고 튼다.
    /// 소리는 영상과 한 몸으로 뽑혀 나온 것을 <c>문파.ogg</c> 로 떼어 나란히 튼다 — 영상에 묶어 두면 소리 장치를 기다리느라 그림까지 멈춘다.
    /// </summary>
    internal sealed class SchoolFilm : MonoBehaviour
    {
        private const string Folder = "Cutin/Schools/";
        private const float Loud = 0.9f;

        /// <summary>
        /// 컴퓨터가 바빠 영상이 멎었을 때 이만큼(초) 기다렸다 깨우고, 그래도 끝내 움직이지 않으면 그만둔다.
        /// ⚠⚠ 2026-12-25 — 0.6초 만에 그만두었더니 버벅인 싸움에서 문파의 영상이 앞머리만 나오고 넘어갔다.
        /// ⚠⚠ 같은 날 — 멎은 재생기의 시각만 조금 밀어 깨웠더니 그때마다 한 장만 넘어가고 다시 멎어, 5초 영상이 1분 가까이 기어갔다.
        ///   한 번 굳은 재생기는 살아나지 않는다. 버리고 새로 만들어 그 자리부터 잇는다(<see cref="Renew"/>).
        /// </summary>
        private const float Nudge = 0.35f, GiveUp = 5f;

        /// <summary>고요가 끝나고 터지기 시작하는 자리(영상의 초).</summary>
        public float Breaks { get; private set; } = 2.1f;

        /// <summary>이 영상의 한 칼이 곧 절초의 전부인가(<c>자리.txt</c> 의 <c>한칼</c>). 은휴가 그렇다.</summary>
        public bool Whole { get; private set; }

        /// <summary>영상의 길이(초). 문파마다 다를 수 있다.</summary>
        public float Length => (float)player.clip.length;

        private VideoPlayer player;
        private AudioSource voice;
        private RenderTexture screen;
        private RawImage picture;
        private Image light;

        /// <summary>미리 풀어 둔 영상. 아직 그리지 않은 문파면 null.</summary>
        public static SchoolFilm Load(Transform root, string school)
        {
            VideoClip clip = string.IsNullOrEmpty(school) ? null : Resources.Load<VideoClip>(Folder + school);
            if (clip == null) return null;
            RawImage picture = InkUi.Picture(root, "SchoolFilm", null);
            InkUi.Place(picture.gameObject, 0, 0, 1, 1);
            picture.raycastTarget = false;
            picture.enabled = false;
            var made = picture.gameObject.AddComponent<SchoolFilm>();
            made.picture = picture;
            made.Mark(school);
            made.light = InkUi.Fill(picture.transform, "Light", Color.clear);
            InkUi.Place(made.light.gameObject, 0, 0, 1, 1);
            made.screen = new RenderTexture((int)clip.width, (int)clip.height, 0);
            picture.texture = made.screen;
            made.player = made.Projector(clip);
            made.voice = picture.gameObject.AddComponent<AudioSource>();
            made.voice.playOnAwake = false;
            made.voice.priority = 0;
            made.voice.volume = Loud * Loudness.Gain(SoundPart.Effect);
            made.voice.clip = Resources.Load<AudioClip>(Folder + school);
            made.player.Prepare();
            return made;
        }

        private VideoPlayer Projector(VideoClip clip)
        {
            var made = new GameObject("Projector").AddComponent<VideoPlayer>();
            made.transform.SetParent(transform, false);
            made.playOnAwake = false;
            made.clip = clip;
            made.timeUpdateMode = Time.captureFramerate > 0 ? VideoTimeUpdateMode.GameTime : VideoTimeUpdateMode.UnscaledGameTime;       // 절초 중에는 게임의 시간이 느리다. 영상은 제 걸음으로 간다
            made.renderMode = VideoRenderMode.RenderTexture;
            made.targetTexture = screen;
            made.audioOutputMode = VideoAudioOutputMode.None;
            return made;
        }

        /// <summary>굳은 재생기를 버리고 새것으로 그 자리부터 잇는다. 새것이 준비되는 동안 화면에는 마지막 장이 남아 있다.</summary>
        private IEnumerator Renew(float at, float speed, System.Func<bool> skipped)
        {
            VideoPlayer old = player;
            old.Stop();
            player = Projector(old.clip);
            Destroy(old.gameObject);
            player.Prepare();
            for (float wait = 0f; !player.isPrepared && wait < 1.5f && !skipped(); wait += Tick.Step) yield return null;
            if (!player.isPrepared || skipped()) yield break;
            yield return Seek(at);
            player.playbackSpeed = speed;
            player.Play();
        }

        /// <summary>단 한 칼로 끝내는 사람인가 — 그 이름의 영상에 <c>한칼</c> 이라고 적혀 있다.</summary>
        public static bool IsWhole(string look)
        {
            string[] at = MarksOf(look);
            return at != null && at.Length > 1 && at[1] == "한칼";
        }

        private void Mark(string school)
        {
            string[] at = MarksOf(school);
            if (at != null) Breaks = float.Parse(at[0], CultureInfo.InvariantCulture);
        }

        private static string[] MarksOf(string school)
        {
            TextAsset list = Resources.Load<TextAsset>(Folder + "자리");
            if (list == null) return null;
            foreach (string line in list.text.Split('\n'))
            {
                int cut = line.IndexOf(':');
                if (cut < 0 || line.StartsWith("//") || line.Substring(0, cut).Trim() != school) continue;
                return line.Substring(cut + 1).Trim().Split(' ');
            }
            return null;
        }

        /// <summary>이 자리부터 저 자리까지 화면 가득 튼다. 누르면 그 자리에서 그친다.</summary>
        /// <param name="melt">앞 장면에 이만큼(초) 녹아들며 열린다. 0 이면 하얗게 튀며 열린다.</param>
        /// <param name="skipped">절초를 건너뛰는 중인가.</param>
        public IEnumerator Play(float from, float to, float speed, float melt, System.Func<bool> skipped)
        {
            yield return Run(from, to, speed, melt, skipped);
            Over = true;
        }

        /// <summary>지금 화면에 나와 있는 자리(영상의 초). 아직 보이지 않으면 -1.</summary>
        public float At { get; private set; } = -1f;

        /// <summary>다 틀었거나, 틀 수 없었거나, 건너뛰었다.</summary>
        public bool Over { get; private set; }

        private IEnumerator Run(float from, float to, float speed, float melt, System.Func<bool> skipped)
        {
            for (float wait = 0f; !player.isPrepared && wait < GiveUp && !skipped(); wait += Tick.Step) yield return null;
            if (!player.isPrepared || skipped()) yield break;
            if (Mathf.Abs((float)player.time - from) > 0.06f) yield return Seek(from);
            player.playbackSpeed = speed;
            player.Play();
            for (float wait = 0f; (float)player.time <= from + 0.01f && wait < 0.4f; wait += Tick.Step) yield return null;       // 첫 장이 그려지기 전의 빈 화면을 보이지 않는다
            transform.SetAsLastSibling();
            Open(0f, melt);
            picture.enabled = true;
            if (voice.clip != null)
            {
                voice.pitch = speed;
                voice.time = Mathf.Clamp((float)player.time, 0f, voice.clip.length - 0.1f);
                voice.Play();
            }
            float end = Mathf.Min(to, (float)player.length - 0.05f), at = from, stuck = 0f, lit = 0f;
            bool woken = false;
            int renewed = 0, dead = 0;
            float moved = from;        // 새 재생기로 갈아 끼운 자리. 여기서 넉넉히 나아가야 살아난 것이다
            while (at < end && stuck < (at > end - 0.3f ? 0.1f : GiveUp) && !(dead >= 2 && stuck > 1f) && !skipped())       // 마지막 장에서 시각이 끝에 못 미친 채 멎기도 한다
            {
                float now = (float)player.time;
                if (now > at && woken && voice.clip != null) voice.time = Mathf.Clamp(now, 0f, voice.clip.length - 0.1f);          // 멎었던 만큼 소리를 다시 맞춘다
                if (now > at) woken = false;
                stuck = now > at ? 0f : stuck + Tick.Step;
                if (stuck > Nudge && !woken && at <= end - 0.3f) { woken = true; player.Play(); }
                if (stuck > Nudge * 2f && at <= end - 0.3f && renewed < 3)
                {
                    renewed++;
                    dead++;
                    moved = at;
                    yield return Renew(at, speed, skipped);
                    woken = true;
                    stuck = 0f;
                }
                At = at = Mathf.Max(at, now);
                if (at > moved + 0.25f) dead = 0;
                lit += Tick.Step;
                Open(lit, melt);
                yield return null;
            }
            player.Pause();
            voice.Stop();
            Ended = at > end - 0.3f;
        }

        /// <summary>열리는 순간. 녹아들 때는 가까이서 물러나며 넓어진다 — 앞 장면이 다가가던 걸음을 그대로 받는다.</summary>
        private void Open(float lit, float melt)
        {
            float left = Mathf.Clamp01(1f - lit / 0.22f), back = 1f - Mathf.Clamp01(lit / (melt * 3f + 0.01f));
            light.color = new Color(1f, 0.99f, 0.96f, melt > 0f ? 0f : left * left * 0.85f);
            picture.color = new Color(1f, 1f, 1f, melt > 0f ? Mathf.Clamp01(lit / melt) : 1f);
            picture.rectTransform.localScale = Vector3.one * (melt > 0f ? 1f + 0.35f * back * back * back : 1f);
        }

        /// <summary>끝까지 보았으면 마지막 장. 이어지는 장면이 배경으로 쓴다. 건너뛰었으면 null.</summary>
        public Texture Last => Ended ? screen : null;
        private bool Ended { get; set; }

        /// <summary>화면에서 내린다. 마지막 장은 잠시 더 남는다.</summary>
        public void Leave()
        {
            picture.enabled = false;
            Destroy(gameObject, 6f);
        }

        private IEnumerator Seek(float to)
        {
            bool there = false;
            void Done(VideoPlayer _) => there = true;
            player.seekCompleted += Done;
            player.time = to;
            for (float wait = 0f; !there && wait < 0.5f; wait += Tick.Step) yield return null;
            player.seekCompleted -= Done;
        }

        private void OnDestroy()
        {
            if (screen != null) screen.Release();
        }
    }
}
