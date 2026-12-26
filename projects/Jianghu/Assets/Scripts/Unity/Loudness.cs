using UnityEngine;

namespace Jianghu.Unity
{
    /// <summary>따로 키우고 줄이는 소리의 갈래. <see cref="All"/> 은 나머지 셋을 함께 다스린다.</summary>
    internal enum SoundPart { All, Music, Effect, Voice }

    /// <summary>
    /// 사람이 고른 소리의 크기. 갈래마다 열 칸이고, 크기를 남긴 채 끌 수도 있다. 다음에 켜도 그대로다(PlayerPrefs).
    /// 소리를 내는 쪽(<see cref="Sound"/> · <see cref="Score"/>)은 제 크기에 <see cref="Gain"/> 을 곱하기만 한다.
    /// </summary>
    internal static class Loudness
    {
        public const int Steps = 10;

        private static readonly string[] Keys = { "sound", "sound_music", "sound_effect", "sound_voice" };
        private static readonly int[] steps = new int[Keys.Length];
        private static readonly bool[] off = new bool[Keys.Length];

        /// <summary>'-mute' 로 띄웠는가. 자동 점검은 무엇을 고르든 소리 없이 돌고, 사람이 고른 것을 고쳐 적지도 않는다.</summary>
        private static readonly bool Hushed = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mute") >= 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Recall()
        {
            for (int i = 0; i < Keys.Length; i++)
            {
                steps[i] = Mathf.Clamp(PlayerPrefs.GetInt(Keys[i] + "_level", Steps), 0, Steps);
                off[i] = PlayerPrefs.GetInt(Keys[i] + "_off", 0) == 1;
            }
            Apply();
        }

        public static int StepOf(SoundPart part) => steps[(int)part];
        public static bool IsOff(SoundPart part) => off[(int)part];

        /// <summary>그 갈래에 곱하는 크기(0~1). 귀에는 칸마다 고르게 커지도록 제곱한다.</summary>
        public static float Gain(SoundPart part) => off[(int)part] ? 0f : steps[(int)part] * steps[(int)part] / (float)(Steps * Steps);

        /// <summary>크기를 고른다. 꺼 둔 갈래를 건드리면 다시 켜진다.</summary>
        public static void Set(SoundPart part, int step)
        {
            steps[(int)part] = Mathf.Clamp(step, 0, Steps);
            off[(int)part] = false;
            Keep(part);
        }

        public static void Switch(SoundPart part)
        {
            off[(int)part] = !off[(int)part];
            Keep(part);
        }

        private static void Keep(SoundPart part)
        {
            Apply();
            if (Hushed) return;
            PlayerPrefs.SetInt(Keys[(int)part] + "_level", steps[(int)part]);
            PlayerPrefs.SetInt(Keys[(int)part] + "_off", off[(int)part] ? 1 : 0);
        }

        private static void Apply()
        {
            AudioListener.volume = Hushed ? 0f : Gain(SoundPart.All);
            Sound.Retune();
        }
    }
}
