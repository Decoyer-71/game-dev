using System;
using System.Collections.Generic;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 고을의 명성(<c>Story/fame.txt</c>). 그 고을 사람들과의 사이를 모두 더해 0~100 으로 잰다. 문턱을 넘을 때마다 고을이 내어 주는 것이 는다.
    /// <code>
    /// === 청하진
    /// 함께: 숭산 길                       이 고을 사람으로 치는 길 위의 사람들
    /// 명성: 15 / 낯익은 손님 / 가게 5     문턱 / 부르는 말 / 새로 얻는 것
    /// </code>
    /// </summary>
    public sealed class Fame
    {
        public sealed class Tier
        {
            public int Need { get; internal set; }
            public string Name { get; internal set; }
            public IReadOnlyList<Boon> Boons { get; internal set; }
        }

        public string Town { get; private set; }
        internal IReadOnlyList<string> Beside { get; private set; }
        public IReadOnlyList<Tier> Tiers { get; private set; }

        internal static Fame Read(TextBlock b, StoryLibrary library)
        {
            var tiers = new List<Tier>();
            foreach (string line in b.GetAll("명성"))
            {
                string[] parts = line.Split('/');
                if (parts.Length != 3 || !int.TryParse(parts[0], out int need) || need < 1 || need > 100) throw new FormatException(b.Name + ": 명성은 '문턱 / 이름 / 얻는 것' 이다 — " + line);
                if (tiers.Count > 0 && need <= tiers[tiers.Count - 1].Need) throw new FormatException(b.Name + ": 명성의 문턱이 차례로 오르지 않는다 — " + line);
                tiers.Add(new Tier { Need = need, Name = parts[1].Trim(), Boons = Boon.ReadAll(b.Name, parts[2], library) });
            }
            return new Fame { Town = b.Name, Beside = b.GetList("함께"), Tiers = tiers };
        }

        internal string GivenMark(int tier) => "명성선물:" + Town + ":" + tier;
    }
}
