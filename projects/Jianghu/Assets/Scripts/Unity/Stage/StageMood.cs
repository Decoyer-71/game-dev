using UnityEngine;

namespace Jianghu.Unity.Stage
{
    public enum StageWeather { Clear, Rain, Petals, Embers, Fireflies }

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
