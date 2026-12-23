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

        public static bool Off
        {
            get => PlayerPrefs.GetInt(OffKey, 0) == 1;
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
            voice.volume = volume;
            voice.pitch = pitch * (1f + Random.Range(-spread, spread));
            voice.Play();
        }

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
            air.volume = 0.5f;
            AudioListener.volume = Off ? 0f : 1f;
        }
    }
}
