using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 주인공마다의 빛깔과 글자. 화면마다 배경을 따로 묻지 않도록 여기 한곳에 모은다 — 주인공이 늘면 여기 한 줄만 더한다.
    /// </summary>
    internal sealed class HeroTone
    {
        /// <summary>고르는 화면의 인장.</summary>
        public string Letter { get; private set; }
        public Color Seal { get; private set; }

        /// <summary>단추와 판 뒤 조각의 색.</summary>
        public Color Tint { get; private set; }

        /// <summary>싸움에서 두르는 기운. 1 을 넘으면 밝아지는 것이 아니라 희어진다.</summary>
        public Color Aura { get; private set; }

        /// <summary>큰 타격의 불꽃.</summary>
        public string Burst { get; private set; }

        /// <summary>무공을 지을 때와 운기조식할 때의 빛.</summary>
        public Color Birth { get; private set; }
        public Color Breath { get; private set; }

        private static readonly HeroTone Orthodox = new HeroTone
        {
            Letter = "正", Seal = new Color(0.16f, 0.36f, 0.66f), Tint = new Color(0.11f, 0.30f, 0.72f), Aura = new Color(0.30f, 0.62f, 1.15f), Burst = "burst_cold",
            Birth = new Color(0.40f, 0.74f, 1f), Breath = new Color(0.42f, 0.78f, 1f),
        };

        private static readonly HeroTone Unorthodox = new HeroTone
        {
            Letter = "邪", Seal = new Color(0.80f, 0.46f, 0.10f), Tint = new Color(0.80f, 0.35f, 0.03f), Aura = new Color(1.2f, 0.52f, 0.14f), Burst = "burst",
            Birth = new Color(1f, 0.62f, 0.20f), Breath = new Color(0.98f, 0.66f, 0.24f),
        };

        private static readonly HeroTone Demonic = new HeroTone
        {
            Letter = "魔", Seal = new Color(0.70f, 0.11f, 0.11f), Tint = new Color(0.74f, 0.05f, 0.10f), Aura = new Color(0.92f, 0.05f, 0.12f), Burst = "burst_dark",       // 마공은 핏빛이다. 더 밝히면 분홍으로 뜬다
            Birth = new Color(0.95f, 0.16f, 0.20f), Breath = new Color(0.92f, 0.24f, 0.30f),
        };

        /// <summary>제천성 — 등꽃빛. 하늘 천(天) 을 새긴 은패를 찬다.</summary>
        private static readonly HeroTone Heaven = new HeroTone
        {
            Letter = "天", Seal = new Color(0.42f, 0.27f, 0.58f), Tint = new Color(0.36f, 0.20f, 0.56f), Aura = new Color(0.62f, 0.46f, 1.1f), Burst = "burst_cold",
            Birth = new Color(0.74f, 0.60f, 1f), Breath = new Color(0.76f, 0.64f, 1f),
        };

        public static HeroTone Of(string background) =>
            background == "사파" ? Unorthodox : background == "마교" ? Demonic : background == "제천성" ? Heaven : Orthodox;
    }
}
