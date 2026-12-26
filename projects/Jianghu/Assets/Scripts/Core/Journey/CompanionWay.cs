using System;
using System.Collections.Generic;

namespace Jianghu.Core.Journey
{
    /// <summary>함께 걷게 되는 까닭. 같은 문파 · 같은 성향 · 성향은 다르지만 둘 사이에 생긴 사연.</summary>
    public enum WayKind { School, Side, Story }

    /// <summary>
    /// 한 주인공이 한 사람을 동료로 들이는 길(<c>Story/ways.txt</c>). 길이 없는 사람과는 벗으로 남는다.
    /// 같은 사람이라도 누구를 따라나섰는가에 따라 다른 특성(<see cref="Trait"/>)이 하나 더 붙는다.
    ///
    /// 길은 주인공의 배경으로 정해지므로 저장하지 않는다. 사연만 장면이 남기는 기억(<see cref="StoryMark"/>)으로 열린다.
    /// </summary>
    public sealed class CompanionWay
    {
        private static readonly string[] Kinds = { "동문", "같은 길", "사연" };

        public string Mate { get; private set; }

        /// <summary>주인공의 배경. 이름은 새 여정에서 바꿀 수 있어 배경으로 찾는다.</summary>
        public string Background { get; private set; }
        public WayKind Kind { get; private set; }
        public Trait Trait { get; private set; }
        public IReadOnlyList<(BloomStat stat, int amount)> Gives { get; private set; }

        /// <summary>타고난 결에 이 길의 특성을 얹은 것.</summary>
        internal Growth Growth { get; private set; }

        public static string StoryMark(string mate) => "사연_" + mate.Replace(" ", "");

        /// <summary>사연이 아니면 언제나 열려 있다.</summary>
        public bool IsOpen(JourneyState state) => Kind != WayKind.Story || state.MarkOf(StoryMark(Mate)) != 0;

        internal static IEnumerable<CompanionWay> Read(TextBlock b, Companion mate, IReadOnlyList<Protagonist> heroes)
        {
            if (mate == null || mate.ByStory) throw new FormatException("ways: 청해서 들이는 동료가 아니다 — " + b.Name);
            foreach (string key in b.HeaderKeys)
            {
                Protagonist hero = null;
                foreach (Protagonist each in heroes) if (each.Name == key) hero = each;
                if (hero == null) throw new FormatException(b.Name + ": 없는 주인공이다 — " + key);
                string[] part = b.Get(key).Split('/');
                int kind = Array.IndexOf(Kinds, part[0].Trim());
                if (kind < 0 || part.Length != 4) throw new FormatException(b.Name + ": 길은 '동문 · 같은 길 · 사연 / 특성 / 효과 / 풀이' 다 — " + b.Get(key));
                List<(BloomStat, int)> gives = Blossom.ReadGives(b.Name, TextBlock.SplitList(part[2]));
                foreach ((BloomStat stat, int _) in gives) if (Blossom.HeroOnly(stat)) throw new FormatException(b.Name + ": 주인공에게만 뜻이 있는 능력이다 — " + part[2]);
                var way = new CompanionWay
                {
                    Mate = mate.Name, Background = hero.Background, Kind = (WayKind)kind, Gives = gives,
                    Trait = new Trait { Name = part[1].Trim(), Effect = Blossom.Words(gives), About = part[3].Trim() },
                };
                way.Growth = mate.Growth.With(way);
                yield return way;
            }
        }
    }
}
