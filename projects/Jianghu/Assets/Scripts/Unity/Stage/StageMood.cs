using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    public enum StageWeather { Clear, Rain, Petals, Embers, Fireflies, Snow }

    /// <summary>빛과 공기. 같은 무대도 이것으로 낮이 되고 밤이 된다.</summary>
    public sealed class StageMood
    {
        public Color Sun = new Color(1f, 0.96f, 0.88f);
        public float SunPower = 1.5f;
        public Vector3 SunAngle = new Vector3(46f, 28f, 0f);
        public Color Fill = new Color(0.62f, 0.74f, 1f);
        public float FillPower = 0.7f;
        public Color Sky = new Color(0.52f, 0.60f, 0.74f);
        public Color Ground = new Color(0.26f, 0.25f, 0.24f);
        public Color Haze = new Color(0.66f, 0.75f, 0.86f);
        public float HazeStart = 11f, HazeEnd = 34f;
        public float Exposure = 0.35f;
        public StageWeather Weather = StageWeather.Clear;
        public bool Dark;

        /// <summary>바탕 소리. 정하지 않으면 날씨와 때를 따른다.</summary>
        public string Air;

        private static readonly Dictionary<string, StageWeather> Weathers = new Dictionary<string, StageWeather>
        {
            { "맑음", StageWeather.Clear }, { "비", StageWeather.Rain }, { "꽃잎", StageWeather.Petals }, { "불티", StageWeather.Embers }, { "반딧불", StageWeather.Fireflies }, { "눈", StageWeather.Snow },
        };

        /// <summary>배치 파일의 한 줄이 빛이나 공기를 말하면 받아들인다. 무대(set.txt)와 마을(field)이 같은 말을 쓴다.</summary>
        public bool Read(string[] w)
        {
            switch (w[0])
            {
                case "공기":
                    Take(w[1] == "밤" ? Night() : w[1] == "노을" ? Dusk() : Day());
                    if (w.Length > 2) Weather = Weathers[w[2]];
                    return true;
                case "노출": Exposure = Number(w[1]); return true;
                case "안개": HazeStart = Number(w[1]); HazeEnd = Number(w[2]); Haze = Hex(w[3]); return true;
                case "해": SunPower = Number(w[1]); SunAngle = new Vector3(Number(w[2]), Number(w[3]), 0f); if (w.Length > 4) Sun = Hex(w[4]); return true;
                case "하늘빛": Sky = Hex(w[1]); Ground = Hex(w[2]); return true;
                case "소리": Air = w[1]; return true;
                default: return false;
            }
        }

        private void Take(StageMood from)
        {
            Sun = from.Sun; SunPower = from.SunPower; SunAngle = from.SunAngle; Fill = from.Fill; FillPower = from.FillPower;
            Sky = from.Sky; Ground = from.Ground; Haze = from.Haze; Exposure = from.Exposure; Dark = from.Dark;
        }

        private static float Number(string word) => float.Parse(word, CultureInfo.InvariantCulture);

        internal static Color Hex(string word)
        {
            int rgb = int.Parse(word, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        public static StageMood Day() => new StageMood();

        public static StageMood Dusk() => new StageMood
        {
            Sun = new Color(1f, 0.66f, 0.42f), SunPower = 1.35f, SunAngle = new Vector3(22f, 42f, 0f),
            Fill = new Color(0.46f, 0.52f, 0.86f), FillPower = 0.7f,
            Sky = new Color(0.44f, 0.40f, 0.56f), Ground = new Color(0.22f, 0.18f, 0.20f),
            Haze = new Color(0.82f, 0.50f, 0.40f), Exposure = 0.4f,
        };

        public static StageMood Night() => new StageMood
        {
            Sun = new Color(0.70f, 0.78f, 1f), SunPower = 0.95f, SunAngle = new Vector3(48f, -30f, 0f),
            Fill = new Color(0.52f, 0.56f, 0.80f), FillPower = 0.5f,
            Sky = new Color(0.33f, 0.36f, 0.48f), Ground = new Color(0.17f, 0.16f, 0.20f),
            Haze = new Color(0.13f, 0.16f, 0.26f), Exposure = 0.65f, Dark = true,
        };
    }

    /// <summary>무대 하나 — 그림과 공기.</summary>
    public sealed class StageSet
    {
        public PaintedSet Painted;
        public StageMood Mood;
        /// <summary>카메라를 물리는 배수. 멀리서 길게 당겨 봐야 납작한 판이 드러나지 않는다.</summary>
        public float Pull = 1f;
    }
}
