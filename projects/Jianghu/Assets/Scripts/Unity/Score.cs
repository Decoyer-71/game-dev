using System.Collections.Generic;
using UnityEngine;

namespace Jianghu.Unity
{
    /// <summary>
    /// 배경음악. 어디서 무엇이 흐르는지는 <c>Resources/Music/곡목.txt</c> 가 안다.
    /// 자리가 바뀌면 앞 곡이 잦아들고 새 곡이 올라온다. 싸움이 끝나면 그 자리의 곡으로 돌아온다.
    /// </summary>
    internal sealed class Score : MonoBehaviour
    {
        private const string BattleSong = "전투";
        private const float Loud = 0.42f, FadeSeconds = 1.4f, Aside = 0.4f;

        private static Score player;
        private static Dictionary<string, string> songs;

        private AudioSource now, before;
        private float level, fading;          // 고요와 사람이 고른 크기가 덜어 내기 전의 크기
        private float rise = FadeSeconds;
        private string place = "", playing = "", wanted = "";
        private readonly Dictionary<string, int> fought = new Dictionary<string, int>();

        /// <summary>그 마을이나 무대의 곡으로 바꾼다.</summary>
        public static void At(string name)
        {
            Player.place = name;
            Back();
        }

        /// <summary>
        /// 싸움이 붙었다. 이름난 적이 하나라도 있으면 그 곡을, 아니면 상대 문파의 곡을 튼다.
        /// 문파의 곡은 <c>Music/전투_문파이름.ogg</c> 다. 파일을 넣기만 하면 흐르고, 없으면 여느 싸움의 곡이다.
        /// </summary>
        public static void Fight(IEnumerable<string> foes, string school)
        {
            string song = !string.IsNullOrEmpty(school) && Clip(BattleSong + "_" + school) != null ? BattleSong + "_" + school : BattleSong;
            foreach (string foe in foes)
                if (Songs.TryGetValue(foe, out string named)) { song = named; break; }
            Player.fought.TryGetValue(song, out int times);
            Player.fought[song] = times + 1;
            Player.Turn(times % 2 == 1 && Clip(song + "_2") != null ? song + "_2" : song);
        }

        /// <summary>따로 곡이 정해진 이야기면 그 곡을 튼다.</summary>
        public static void Tell(string scene)
        {
            if (Songs.TryGetValue(scene, out string song)) Player.Turn(song);
        }

        /// <summary>서 있는 자리의 곡으로 돌아간다.</summary>
        public static void Back() => Player.Turn(Songs.TryGetValue(Player.place, out string song) ? song : "");

        public static void Hush() => Player.Turn("");

        /// <summary>다음에 흐를 곡은 이만큼(초)에 걸쳐 스민다. 다 올라오면 여느 빠르기로 돌아간다.</summary>
        public static void Seep(float seconds) => Player.rise = seconds;

        private static Score Player
        {
            get
            {
                if (player != null) return player;
                var go = new GameObject("[Jianghu Score]");
                DontDestroyOnLoad(go);
                player = go.AddComponent<Score>();
                player.now = player.Voice();
                player.before = player.Voice();
                return player;
            }
        }

        private AudioSource Voice()
        {
            var voice = gameObject.AddComponent<AudioSource>();
            voice.loop = true;
            voice.volume = 0f;
            voice.priority = 0;
            return voice;
        }

        private static AudioClip Clip(string song) => song.Length == 0 ? null : Resources.Load<AudioClip>("Music/" + song);

        /// <summary>한 순간에 자리와 이야기가 잇달아 바뀌어도 마지막 것만 튼다.</summary>
        private void Turn(string song)
        {
            wanted = song;
            Sound.Still(0f, rise);          // 고요한 절초 도중에 싸움을 떠나도 다음 자리의 곡은 들린다
        }

        private void Change()
        {
            playing = wanted;
            (now, before) = (before, now);
            fading = level * Sound.Left;
            now.Stop();
            now.clip = Clip(playing);
            now.volume = level = 0f;
            if (now.clip != null) now.Play();
        }

        private void Update()
        {
            if (wanted != playing) Change();
            float gain = Loudness.Gain(SoundPart.Music);
            Sound.Breathe(Tick.Step);
            level = Mathf.MoveTowards(level, Sound.Narrating ? Loud * Aside : Loud, Tick.Step / rise * Loud);
            now.volume = level * Sound.Left * gain;
            if (now.clip != null && level >= Loud) rise = FadeSeconds;
            if (!before.isPlaying) return;
            fading = Mathf.MoveTowards(fading, 0f, Tick.Step / FadeSeconds * Loud);
            before.volume = fading * gain;
            if (fading <= 0f) before.Stop();
        }

        private static Dictionary<string, string> Songs
        {
            get
            {
                if (songs != null) return songs;
                songs = new Dictionary<string, string>();
                foreach (string line in Resources.Load<TextAsset>("Music/곡목").text.Split('\n'))
                {
                    int cut = line.IndexOf(':');
                    if (cut < 0 || line.StartsWith("//")) continue;
                    foreach (string where in line.Substring(cut + 1).Split(',')) songs[where.Trim()] = line.Substring(0, cut).Trim();
                }
                return songs;
            }
        }
    }
}
