using Jianghu.Core.Combat;
using Jianghu.Core.Martial;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 초식의 박자 — **이름의 형(形)과 병기가 정한다.** 무거운 초식은 오래 당겼다 크게 멎고, 빠른 초식은 짧게 잇달아 든다.
    /// 모든 초식이 같은 빠르기로 오가면 맞아도 맞은 것 같지 않다.
    /// </summary>
    public readonly struct Tempo
    {
        /// <summary>달려드는 시간 · 휘두르는 시간 · 맞는 순간 멎는 시간 · 물러난 뒤의 틈(초).</summary>
        public readonly float Dash, Swing, Stop, Gap;

        /// <summary>화면 흔들림 · 다가섬(도) · 밀려나는 거리(m).</summary>
        public readonly float Shake, Punch, Knock;
        public readonly string Swish, Hit;

        private Tempo(float dash, float swing, float stop, float gap, float shake, float punch, float knock, string swish, string hit)
        {
            Dash = dash; Swing = swing; Stop = stop; Gap = gap; Shake = shake; Punch = punch; Knock = knock; Swish = swish; Hit = hit;
        }

        private static readonly Tempo Quick = new Tempo(0.15f, 0.36f, 0.045f, 0.02f, 0.03f, 0.4f, 0.18f, "swish_quick", "hit");
        private static readonly Tempo Plain = new Tempo(0.24f, 0.56f, 0.075f, 0.12f, 0.05f, 0.9f, 0.32f, "swish", "hit");
        private static readonly Tempo Heavy = new Tempo(0.34f, 0.98f, 0.16f, 0.34f, 0.13f, 2.6f, 0.85f, "swish_heavy", "hit_heavy");

        /// <summary>절초와 살초는 형이 무엇이든 크게 멎는다.</summary>
        public static readonly Tempo Grand = new Tempo(0.20f, 0.80f, 0.22f, 0.30f, 0.16f, 3.6f, 1.0f, "swish_heavy", "hit_heavy");

        public static Tempo Of(MartialArt art)
        {
            string form = CrisisRule.FormOf(art)?.Meaning;
            if (form == "무거움") return Heavy;
            if (form == "빠름") return Quick;
            switch (art.Discipline)
            {
                case Discipline.Blade: return Heavy;
                case Discipline.Dagger: case Discipline.Fist: return Quick;
                default: return Plain;
            }
        }
    }
}
