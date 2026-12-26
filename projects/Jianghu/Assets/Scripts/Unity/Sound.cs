using System.Collections.Generic;
using UnityEngine;

namespace Jianghu.Unity
{
    /// <summary>
    /// 소리. <c>Resources/Sound</c> 의 파일 이름으로 부른다. <c>이름_2 · 이름_3</c> 이 있으면 부를 때마다 섞어 낸다.
    /// 녹음에서 잘라 내는 표는 <c>AgentScripts/sound/cut_sounds.py</c> 에 있다.
    /// </summary>
    internal static class Sound
    {
        private const string OffKey = "sound_off";
        private const int Voices = 10;

        private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        private static AudioSource[] voices;
        private static AudioSource air;
        private static int next;

        /// <summary>'-mute' 로 띄웠는가. 자동 점검은 소리 없이 돈다. 사람이 고른 설정은 건드리지 않는다.</summary>
        private static readonly bool Hushed = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mute") >= 0;

        public static bool Off
        {
            get => Hushed || PlayerPrefs.GetInt(OffKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(OffKey, value ? 1 : 0);
                AudioListener.volume = value ? 0f : 1f;
            }
        }

        /// <param name="spread">높낮이를 흔드는 폭. 같은 소리가 잇달아도 기계처럼 들리지 않는다.</param>
        public static void Play(string name, float volume = 1f, float pitch = 1f, float spread = 0.06f)
        {
            Ready();
            AudioSource voice = voices[next++ % Voices];
            voice.clip = Take(name);
            loud[System.Array.IndexOf(voices, voice)] = volume;
            voice.volume = voice == speaker ? volume : volume * aside;
            voice.pitch = pitch * (1f + Random.Range(-spread, spread));
            voice.Play();
        }

        /// <summary>사람의 목소리. 그 사람에게 없는 소리면 조용히 넘어간다. 높낮이를 흔들지 않는다 — 사람이 바뀐 것처럼 들린다.</summary>
        /// <returns>그 소리의 길이(초). 없는 목소리면 0.</returns>
        public static float Voice(string who, string what, float volume = 1f)
        {
            var clip = Resources.Load<AudioClip>("Sound/Voice/" + who + "_" + what);
            if (clip == null) return 0f;
            Ready();
            speaker = voices[next % Voices];
            Play("Voice/" + who + "_" + what, volume, 1f, 0f);
            talking = what == "after" || what == "breath" ? speaker.clip : null;          // 기합은 타격과 함께 터지므로 물리지 않는다
            return clip.length;
        }

        /// <summary>영상 위에 얹는 말. 말하는 동안 곡이 물러난다.</summary>
        public static void Narrate(string name)
        {
            Ready();
            speaker = narrator = voices[next % Voices];
            Play(name, 1f, 1f, 0f);
            line = narrator.clip;
        }

        public static bool Narrating => narrator != null && narrator.isPlaying && narrator.clip == line;

        private static AudioSource narrator;
        private static AudioClip line;

        /// <summary>목소리를 미리 올려 둔다. 처음 부를 때 읽으면 입보다 늦게 나온다.</summary>
        public static void Rehearse(string who)
        {
            foreach (string what in new[] { "breath", "laugh", "short", "again", "shout", "after" })
                if (Resources.Load<AudioClip>("Sound/Voice/" + who + "_" + what) != null) Clip("Voice/" + who + "_" + what).LoadAudioData();
        }

        /// <summary>입이 화면에서 사라지면 목소리도 그친다.</summary>
        public static System.Collections.IEnumerator Hush(float seconds)
        {
            AudioSource speaking = speaker;
            AudioClip said = speaking != null ? speaking.clip : null;
            float from = speaking != null ? speaking.volume : 0f;
            for (float t = 0f; t < seconds && speaking != null && speaking.clip == said; t += Tick.Step)
            {
                speaking.volume = from * (1f - t / seconds);
                yield return null;
            }
            if (speaking != null && speaking.clip == said) speaking.Stop();
        }

        private static AudioSource speaker;

        /// <summary>동료가 말하는 동안 효과음이 물러나는 크기. 끊지 않고 줄이기만 한다 — 목소리만 남으면 녹음실에서 읽는 것처럼 들린다(2026-12-26 사용자).</summary>
        private const float Under = 0.5f;
        private static readonly float[] loud = new float[Voices];
        private static AudioClip talking;
        private static float aside = 1f;

        private static void GiveWay(float step)
        {
            bool now = talking != null && speaker != null && speaker.isPlaying && speaker.clip == talking;
            if (!now) talking = null;
            if (voices == null || (!now && aside >= 1f)) return;
            aside = Mathf.MoveTowards(aside, now ? Under : 1f, 4f * step);
            for (int i = 0; i < Voices; i++) if (voices[i] != speaker && voices[i].isPlaying) voices[i].volume = loud[i] * aside;
        }

        /// <summary>
        /// 고요의 깊이. 1 이면 곡이 사라지고 바탕의 바람만 가늘게 남는다. 소리 하나를 또렷이 들려줄 때 쓰고, 끝나면 0 으로 돌린다.
        /// 여기에는 갈 곳만 적는다. 실제로는 <see cref="Calm"/> 이 <paramref name="seconds"/> 에 걸쳐 스민다 — 뚝 줄이면 소리가 고장 난 것처럼 들린다(2026-12-26 사용자).
        /// </summary>
        public static void Still(float depth, float seconds)
        {
            from = Calm;
            to = Mathf.Clamp01(depth);
            spent = 0f;
            taking = Mathf.Max(0.01f, seconds);
        }

        /// <summary>지금 얼마나 고요한가.</summary>
        public static float Calm { get; private set; }

        /// <summary>귀에 고르게 줄어드는 크기. 크기를 곧게 줄이면 끝에서 갑자기 사라진 것처럼 들린다.</summary>
        public static float Left => (1f - Calm) * (1f - Calm);

        /// <summary>고요를 한 걸음 옮긴다. 곡을 맡은 <c>Score</c> 가 장면마다 부른다.</summary>
        public static void Breathe(float step)
        {
            GiveWay(step);
            if (cover != null && cover.isPlaying)
            {
                cover.volume = Mathf.MoveTowards(cover.volume, coverTo, coverRate * step);
                if (cover.volume <= 0f && coverTo <= 0f) cover.Stop();
            }
            if (spent >= taking) return;
            spent += step;
            Calm = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, spent / taking));
            Ready();
            air.volume = AirLoud * (0.3f + 0.7f * Left);
        }

        private const float AirLoud = 0.5f;
        private static float from, to, spent, taking;

        /// <summary>무대의 바탕 소리를 바꾼다.</summary>
        public static void Ambience(string name)
        {
            Ready();
            AudioClip clip = Clip(name);
            if (air.clip == clip && air.isPlaying) return;
            air.clip = clip;
            air.Play();
        }

        private static readonly Dictionary<string, List<AudioClip>> Takes = new Dictionary<string, List<AudioClip>>();

        /// <summary>무대의 바탕 위에 한 겹 더 까는 소리(비). 빈 이름이면 걷는다. 고요 속에서도 들린다.</summary>
        public static void Lay(string name, float volume, float seconds)
        {
            Ready();
            if (name.Length > 0 && (cover.clip != Clip(name) || !cover.isPlaying))
            {
                cover.clip = Clip(name);
                cover.volume = 0f;
                cover.Play();
            }
            coverTo = name.Length > 0 ? volume : 0f;
            coverRate = Mathf.Abs(coverTo - cover.volume) / Mathf.Max(0.01f, seconds);
        }

        private static AudioSource cover;
        private static float coverTo, coverRate;

        /// <summary>같은 소리의 여러 벌 가운데 하나.</summary>
        private static AudioClip Take(string name)
        {
            if (!Takes.TryGetValue(name, out List<AudioClip> takes))
            {
                Takes[name] = takes = new List<AudioClip> { Clip(name) };
                for (int i = 2; Resources.Load<AudioClip>("Sound/" + name + "_" + i) is AudioClip more; i++) takes.Add(more);
            }
            return takes[Random.Range(0, takes.Count)];
        }

        private static AudioClip Clip(string name)
        {
            if (Clips.TryGetValue(name, out AudioClip clip) && clip != null) return clip;
            clip = Resources.Load<AudioClip>("Sound/" + name);
            if (clip == null) Debug.LogWarning("[Sound] 소리가 없다: " + name);
            return Clips[name] = clip;
        }

        private static void Ready()
        {
            if (air != null) return;
            var go = new GameObject("[Jianghu Sound]");
            Object.DontDestroyOnLoad(go);
            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++) voices[i] = go.AddComponent<AudioSource>();
            air = go.AddComponent<AudioSource>();
            air.loop = true;
            air.volume = AirLoud;
            cover = go.AddComponent<AudioSource>();
            cover.loop = true;
            AudioListener.volume = Off ? 0f : 1f;
        }
    }
}
