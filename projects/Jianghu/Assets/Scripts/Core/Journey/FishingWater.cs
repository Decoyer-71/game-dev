using System;
using System.Collections.Generic;
using Jianghu.Core.Rng;

namespace Jianghu.Core.Journey
{
    /// <summary>물린 것 하나.</summary>
    public sealed class Bite
    {
        public Goods Goods { get; internal set; }

        /// <summary>당기는 힘 0~5. 0 은 물고기가 아니라 줄다리기 없이 딸려 온다.</summary>
        public int Strength { get; internal set; }

        /// <summary>찌가 가라앉기 전에 건드리기만 하는 횟수(0~2).</summary>
        public int Nibbles { get; internal set; }

        /// <summary>찌를 드리우고 첫 기척까지(초).</summary>
        public double Patience { get; internal set; }

        internal int Weight;
    }

    /// <summary>물 한 곳(<c>Story/waters.txt</c>) — 무엇이 얼마나 자주 무는가. 채고 당기는 솜씨는 화면이 재고, 무엇이 무는지는 여기서 정한다.</summary>
    public sealed class FishingWater
    {
        private const string CastMark = "드리운_낚시";

        public string Name { get; private set; }
        public IReadOnlyList<Bite> Bites { get; private set; }

        /// <summary>낚싯대를 한 번 드리운다. 같은 여정의 같은 번째 낚시면 언제나 같은 것이 문다.</summary>
        public Bite Cast(JourneyState state)
        {
            state.AddMark(CastMark, 1);
            var dice = new XorShiftRandom(unchecked(state.Seed * 131u + (uint)state.MarkOf(CastMark) * 2654435761u) | 1u);
            dice.NextUInt();
            int all = 0;
            foreach (Bite each in Bites) all += each.Weight;
            int roll = (int)(dice.NextUInt() % (uint)all);
            Bite found = Bites[0];
            foreach (Bite each in Bites) { found = each; roll -= each.Weight; if (roll < 0) break; }
            return new Bite { Goods = found.Goods, Strength = found.Strength, Weight = found.Weight, Nibbles = (int)(dice.NextUInt() % 3u), Patience = 1.4 + dice.NextUInt() % 200u / 100.0 };
        }

        internal static FishingWater Read(TextBlock b, IReadOnlyDictionary<string, Goods> goods)
        {
            var bites = new List<Bite>();
            foreach (string item in b.GetList("무는것"))
            {
                string[] w = item.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                int n = w.Length;
                string name = n < 3 ? "" : string.Join(" ", w, 0, n - 2);
                if (!goods.TryGetValue(name, out Goods thing)) throw new FormatException(b.Name + ": 무는것은 '물건 잦기 힘' 이다 — " + item);
                bites.Add(new Bite { Goods = thing, Weight = int.Parse(w[n - 2]), Strength = int.Parse(w[n - 1]) });
            }
            if (bites.Count == 0) throw new FormatException(b.Name + ": 무는 것이 없다.");
            return new FishingWater { Name = b.Name, Bites = bites };
        }
    }
}
