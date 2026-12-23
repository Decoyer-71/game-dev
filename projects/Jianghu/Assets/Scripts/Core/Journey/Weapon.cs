using System.Collections.Generic;
using Jianghu.Core.Martial;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 병기 한 자루. **무공은 그 종류의 병기가 있어야 쓴다** — 창법은 창, 도법은 도. 권법만 맨손이다.
    /// 새 병기는 <c>Resources/Story/items.txt</c> 에 덩어리를 더하면 생긴다.
    /// </summary>
    public sealed class Weapon
    {
        public string Name { get; internal set; }
        public Discipline Kind { get; internal set; }

        /// <summary>이 병기로 싸울 때 몸의 공격력에 더해진다.</summary>
        public int Attack { get; internal set; }

        /// <summary>병기점의 값(은전). 0 이면 팔지 않는다.</summary>
        public int Price { get; internal set; }
        public string About { get; internal set; }

        private static readonly Dictionary<string, Discipline> Kinds = new Dictionary<string, Discipline>
        {
            { "검", Discipline.Sword }, { "도", Discipline.Blade }, { "창", Discipline.Spear }, { "단검", Discipline.Dagger },
        };

        public static bool TryKind(string word, out Discipline kind) => Kinds.TryGetValue(word, out kind);

        /// <summary>병기가 있어야 쓰는 무공인가. 권법과 내공·경공은 맨몸이면 된다.</summary>
        public static bool Needed(MartialArt art) => !art.Discipline.IsSupport() && art.Discipline != Discipline.Fist;
    }
}
