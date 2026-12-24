using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 고를 수 있는 주인공(<c>Story/heroes.txt</c>). 배경마다 한 사람이라 **배경이 곧 누구인가**다 — 저장에는 성향만 남는다.
    /// </summary>
    public sealed class Protagonist
    {
        private static readonly Dictionary<string, Alignment> Backgrounds = new Dictionary<string, Alignment>
        {
            { "정파", Alignment.Orthodox }, { "사파", Alignment.Unorthodox }, { "마교", Alignment.Demonic },
        };

        /// <summary>처음 이름. 고른 사람이 바꿀 수 있고, 고르지 않은 사람은 이 이름으로 강호에 산다.</summary>
        public string Name { get; private set; }
        public Alignment Alignment { get; private set; }
        public string Background { get; private set; }

        /// <summary>겉모습. 든 병기에 따라 <c>_도</c> · <c>_창</c> 이 붙는다.</summary>
        public string Look { get; private set; }

        /// <summary>여정이 시작되는 곳.</summary>
        public string PlaceName { get; private set; }
        public string Title { get; private set; }
        public string Nature { get; private set; }
        public string About { get; private set; }

        /// <summary>처음부터 몸담은 문파들. 비어 있으면 이야기에서 한 곳에 입문한다.</summary>
        public IReadOnlyList<string> Schools { get; private set; }

        /// <summary>자라는 결과 타고난 특성.</summary>
        public Growth Growth { get; private set; }

        public static Alignment ParseBackground(string text) =>
            Backgrounds.TryGetValue(text.Trim(), out Alignment found) ? found : throw new FormatException("배경은 정파 · 사파 · 마교 중 하나다 — " + text);

        internal static Protagonist Read(TextBlock b) => new Protagonist
        {
            Name = b.Name, Background = b.Get("배경"), Alignment = ParseBackground(b.Get("배경")), Look = b.Get("모습"), PlaceName = b.Get("시작"),
            Title = b.Get("소개"), Nature = b.Get("성향"), About = string.Join("\n", b.Body), Growth = Growth.Read(b), Schools = b.GetList("소속"),
        };
    }
}
