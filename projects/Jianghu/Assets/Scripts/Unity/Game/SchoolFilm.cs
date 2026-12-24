using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 문파의 상징이 화면을 가득 채우는 짧은 영상. <c>Resources/Cutin/Schools/문파.mp4</c> 를 넣기만 하면 그 문파의 절초에 나온다.
    /// 모두 같은 차례다 — 고요(처음~<see cref="Hushed"/>) · 터짐(<see cref="Breaks"/>~끝). 그 사이에 주인공의 얼굴이 끼어든다. 두 자리는 <c>자리.txt</c> 에 적는다.
    /// 소리는 영상과 한 몸으로 뽑혀 나온 것을 <c>문파.ogg</c> 로 떼어 나란히 튼다 — 영상에 묶어 두면 소리 장치를 기다리느라 그림까지 멈춘다.
    /// </summary>
    internal sealed class SchoolFilm : MonoBehaviour
    {
        private const string Folder = "Cutin/Schools/";
        private const float Loud = 0.9f;

        /// <summary>고요가 끝나는 자리와, 터지기 시작하는 자리(영상의 초).</summary>
        public float Hushed { get; private set; } = 1.7f;
        public float Breaks { get; private set; } = 2.1f;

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
            made.player = picture.gameObject.AddComponent<VideoPlayer>();
            made.player.playOnAwake = false;
            made.player.clip = clip;
            made.player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;       // 절초 중에는 게임의 시간이 느리다. 영상은 제 걸음으로 간다
            made.player.renderMode = VideoRenderMode.RenderTexture;
            made.player.targetTexture = made.screen;
            made.player.audioOutputMode = VideoAudioOutputMode.None;
            made.voice = picture.gameObject.AddComponent<AudioSource>();
            made.voice.playOnAwake = false;
            made.voice.priority = 0;
            made.voice.volume = Loud;
            made.voice.clip = Resources.Load<AudioClip>(Folder + school);
            made.player.Prepare();
            return made;
        }

        private void Mark(string school)
        {
            TextAsset list = Resources.Load<TextAsset>(Folder + "자리");
            if (list == null) return;
            foreach (string line in list.text.Split('\n'))
            {
                int cut = line.IndexOf(':');
                if (cut < 0 || line.StartsWith("//") || line.Substring(0, cut).Trim() != school) continue;
                string[] at = line.Substring(cut + 1).Trim().Split(' ');
                Hushed = float.Parse(at[0], CultureInfo.InvariantCulture);
                Breaks = float.Parse(at[1], CultureInfo.InvariantCulture);
            }
        }

        /// <summary>이 자리부터 저 자리까지 화면 가득 튼다. 누르면 그 자리에서 그친다.</summary>
        /// <param name="flash">하얗게 튀며 열린다.</param>
        /// <param name="skipped">절초를 건너뛰는 중인가.</param>
        public IEnumerator Play(float from, float to, float speed, bool flash, System.Func<bool> skipped)
        {
            for (float wait = 0f; !player.isPrepared && wait < 1.5f && !skipped(); wait += Time.unscaledDeltaTime) yield return null;
            if (!player.isPrepared || skipped()) yield break;
            if (Mathf.Abs((float)player.time - from) > 0.06f) yield return Seek(from);
            player.playbackSpeed = speed;
            player.Play();
            for (float wait = 0f; (float)player.time <= from + 0.01f && wait < 0.4f; wait += Time.unscaledDeltaTime) yield return null;       // 첫 장이 그려지기 전의 빈 화면을 보이지 않는다
            transform.SetAsLastSibling();
            picture.enabled = true;
            if (voice.clip != null)
            {
                voice.pitch = speed;
                voice.time = Mathf.Clamp((float)player.time, 0f, voice.clip.length - 0.1f);
                voice.Play();
            }
            float end = Mathf.Min(to, (float)player.length - 0.05f), at = from, stuck = 0f, lit = 0f;
            while (at < end && stuck < 0.6f && !skipped())
            {
                float now = (float)player.time;
                stuck = now > at ? 0f : stuck + Time.unscaledDeltaTime;
                at = Mathf.Max(at, now);
                lit += Time.unscaledDeltaTime;
                float left = flash ? Mathf.Clamp01(1f - lit / 0.22f) : 0f;
                light.color = new Color(1f, 0.99f, 0.96f, left * left * 0.85f);
                yield return null;
            }
            player.Pause();
            voice.Stop();
            Ended = at >= end;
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

        /// <summary>감추고, 다음에 틀 자리로 미리 옮겨 둔다.</summary>
        public void Hide(float next)
        {
            picture.enabled = false;
            if (player.isPrepared) player.time = next;
        }

        private IEnumerator Seek(float to)
        {
            bool there = false;
            void Done(VideoPlayer _) => there = true;
            player.seekCompleted += Done;
            player.time = to;
            for (float wait = 0f; !there && wait < 0.5f; wait += Time.unscaledDeltaTime) yield return null;
            player.seekCompleted -= Done;
        }

        private void OnDestroy()
        {
            if (screen != null) screen.Release();
        }
    }
}
