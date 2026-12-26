using System.Collections.Generic;
using System.Globalization;
using Jianghu.Core.Journey;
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

        /// <summary>나뭇잎 사이로 드는 볕의 얼룩. 0 이면 없고 1 이면 그늘이 해를 다 가린다. 해가 기울면 옅어진다.</summary>
        public float Dapple;

        /// <summary>집집의 불이 얼마나 밝은가. 낮 0, 밤 1.</summary>
        public float Kindled;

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
                case "잎그늘": Dapple = Number(w[1]); return true;
                default: return false;
            }
        }

        private void Take(StageMood from)
        {
            Sun = from.Sun; SunPower = from.SunPower; SunAngle = from.SunAngle; Fill = from.Fill; FillPower = from.FillPower;
            Sky = from.Sky; Ground = from.Ground; Haze = from.Haze; Exposure = from.Exposure; Dark = from.Dark;
        }

        private static float Number(string word) => float.Parse(word, CultureInfo.InvariantCulture);

        public static Color Hex(string word)
        {
            int rgb = int.Parse(word, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        private static StageMood Dawn() => new StageMood
        {
            Sun = new Color(1f, 0.84f, 0.70f), SunPower = 1.3f, SunAngle = new Vector3(28f, -46f, 0f),
            Fill = new Color(0.60f, 0.62f, 0.92f), FillPower = 0.72f,
            Sky = new Color(0.52f, 0.52f, 0.70f), Ground = new Color(0.25f, 0.23f, 0.26f),
            Haze = new Color(0.80f, 0.72f, 0.80f), Exposure = 0.38f,
        };

        /// <summary>그 시각의 빛. 때와 때 사이는 두 빛이 섞인다.</summary>
        public StageMood At(float clock)
        {
            if (Dark) return this;
            (DayPart from, DayPart to, double share) = DayCycle.At(clock);
            if (from == to || share <= 0) return At(from);
            StageMood late = At(to), made = Blend(At(from), late, (float)share);
            if (share > 0.5) made.Air = late.Air;
            return made;
        }

        /// <summary>같은 자리의 다른 때. 굴이나 밤 무대처럼 본디 어두운 곳은 때를 타지 않는다.</summary>
        public StageMood At(DayPart part)
        {
            if (Dark || part == DayPart.Noon) return this;
            StageMood made = Blend(this, part == DayPart.Dawn ? Dawn() : part == DayPart.Dusk ? Dusk() : Late(), part == DayPart.Dawn ? 0.55f : part == DayPart.Dusk ? 0.85f : 0.96f);
            if (part != DayPart.Night) made.Exposure = Mathf.Max(made.Exposure, Exposure);
            made.Kindled = part == DayPart.Dawn ? 0.25f : part == DayPart.Dusk ? 0.6f : 1f;
            if (part == DayPart.Night && (Air == null || Air == "town" || Air == "wind")) made.Air = "night";
            return made;
        }

        public static StageMood Blend(StageMood a, StageMood b, float t) => new StageMood
        {
            Sun = Color.Lerp(a.Sun, b.Sun, t), SunPower = Mathf.Lerp(a.SunPower, b.SunPower, t),
            SunAngle = Quaternion.Slerp(Quaternion.Euler(a.SunAngle), Quaternion.Euler(b.SunAngle), t).eulerAngles,
            Fill = Color.Lerp(a.Fill, b.Fill, t), FillPower = Mathf.Lerp(a.FillPower, b.FillPower, t),
            Sky = Color.Lerp(a.Sky, b.Sky, t), Ground = Color.Lerp(a.Ground, b.Ground, t), Haze = Color.Lerp(a.Haze, b.Haze, t),
            HazeStart = a.HazeStart, HazeEnd = a.HazeEnd, Exposure = Mathf.Lerp(a.Exposure, b.Exposure, t), Dapple = Mathf.Lerp(a.Dapple, b.Dapple, t),
            Weather = a.Weather, Dark = a.Dark, Air = a.Air, Kindled = Mathf.Lerp(a.Kindled, b.Kindled, t),
        };

        public static StageMood Day() => new StageMood();

        public static StageMood Dusk() => new StageMood
        {
            Sun = new Color(1f, 0.66f, 0.42f), SunPower = 1.35f, SunAngle = new Vector3(22f, 42f, 0f),
            Fill = new Color(0.46f, 0.52f, 0.86f), FillPower = 0.7f,
            Sky = new Color(0.44f, 0.40f, 0.56f), Ground = new Color(0.22f, 0.18f, 0.20f),
            Haze = new Color(0.82f, 0.50f, 0.40f), Exposure = 0.4f,
        };

        /// <summary>마을의 밤. 달빛은 푸르고 어둡다 — 밝은 것은 집집의 불이다. 길은 보여야 하므로 캄캄하지는 않다.</summary>
        private static StageMood Late() => new StageMood
        {
            Sun = new Color(0.46f, 0.60f, 1f), SunPower = 0.72f, SunAngle = new Vector3(52f, -34f, 0f),
            Fill = new Color(0.34f, 0.42f, 0.86f), FillPower = 0.34f,
            Sky = new Color(0.17f, 0.21f, 0.42f), Ground = new Color(0.08f, 0.09f, 0.19f),
            Haze = new Color(0.06f, 0.09f, 0.20f), Exposure = 0.12f,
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
