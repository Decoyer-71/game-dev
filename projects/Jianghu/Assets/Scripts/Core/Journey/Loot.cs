using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 싸움에서 떨어지는 장비. 아무나 이따금 흔한 것을 흘리고, 이름난 자는 자기만의 **보물**을 낮은 확률로 내놓는다.
    /// 같은 여정의 같은 싸움이면 언제나 같은 것이 나온다 — 저장을 되돌려 다시 굴릴 수 없다.
    /// </summary>
    public static class Loot
    {
        /// <summary>이름 없는 적 하나가 장비를 흘릴 확률(%).</summary>
        public const int CommonChance = 12;

        /// <summary>등급마다의 무게. 천에 신화 둘이다.</summary>
        private static readonly int[] Weights = { 600, 280, 100, 18, 2 };

        /// <summary>덤 하나의 세기 — 등급마다 가장 작은 값과 가장 큰 값.</summary>
        private static readonly (int low, int high)[][] TraitSizes =
        {
            new[] { (0, 0), (0, 0), (1, 1), (1, 1), (1, 2) },              // 공격
            new[] { (0, 0), (0, 0), (1, 1), (1, 1), (1, 2) },              // 방어
            new[] { (0, 0), (6, 10), (10, 18), (16, 28), (26, 42) },       // 체력
            new[] { (0, 0), (0, 0), (1, 1), (1, 1), (1, 2) },              // 민첩
            new[] { (0, 0), (2, 4), (3, 6), (5, 9), (8, 14) },             // 횡재
            new[] { (0, 0), (2, 4), (3, 6), (5, 9), (8, 14) },             // 깨침
        };

        /// <summary>보물이 나올 확률(천분율). 헛걸음할수록, 깊은 층일수록, 횡재가 붙을수록 오른다.</summary>
        public static int TreasurePermille(JourneyState state, Treasure treasure, int depth) =>
            Math.Min(1000, treasure.Percent * 10 * (100 + state.BonusOf(GearStat.Fortune) + DepthLuck(depth) + state.MarkOf(MissMark(treasure.Gear.Name)) * MissLuck) / 100);

        /// <summary>한 번 헛걸음할 때마다 본래 확률의 이만큼(%)이 더해진다. 얻으면 처음으로 돌아간다.</summary>
        public const int MissLuck = 10;
        public static string MissMark(string gear) => "헛걸음:" + gear;

        /// <summary>만상비의 한 층마다 붙는 운(%).</summary>
        public static int DepthLuck(int depth) => Math.Max(0, depth - 1) * 20;

        /// <param name="spar">비무인가. 흔한 물건은 목숨을 건 싸움에서만 떨어진다.</param>
        /// <param name="depth">만상비의 층. 이야기 속의 싸움이면 0.</param>
        public static List<GearItem> Roll(StoryLibrary library, JourneyState state, IReadOnlyList<FoeTemplate> foes, bool spar, int depth, IRandomSource rng)
        {
            var found = new List<GearItem>();
            var bosses = new List<FoeTemplate>();
            int luck = state.BonusOf(GearStat.Fortune) + DepthLuck(depth);
            foreach (FoeTemplate foe in foes)
            {
                FoeTemplate boss = library.BossOf(foe);
                if (boss != null && !bosses.Contains(boss)) { bosses.Add(boss); continue; }
                if (!spar && rng.Chance(Math.Min(60, CommonChance * (100 + luck) / 100))) found.Add(Common(library, state, luck + foe.Lore * 5, GearGrade.Common, rng));
            }
            foreach (FoeTemplate boss in bosses)
            {
                bool first = state.MarkOf(StoryLibrary.BeatenMark(boss.Name)) == 0;
                foreach (Treasure treasure in boss.Treasures)
                {
                    bool won = rng.Range(0, 1000) < TreasurePermille(state, treasure, depth);
                    if (won) found.Add(Make(treasure.Gear, treasure.Gear.Low, rng));
                    if (won) state.SetMark(MissMark(treasure.Gear.Name), 0); else state.AddMark(MissMark(treasure.Gear.Name), 1);
                }
                // 빈손으로 돌려보내지 않는다. 처음 꺾은 날은 고급이 넘는 것을 준다.
                found.Add(Common(library, state, luck + boss.Lore * 5, first ? GearGrade.Fine : GearGrade.Common, rng));
                state.AddMark(StoryLibrary.BeatenMark(boss.Name), 1);
            }
            return found;
        }

        private static GearItem Common(StoryLibrary library, JourneyState state, int luck, GearGrade least, IRandomSource rng)
        {
            GearGrade grade = GradeBy(luck, least, rng);
            return Pick(library, state, (GearSlot)rng.Range(0, Gear.SlotNames.Length), grade, rng);
        }

        /// <summary>그 자리 그 등급의 흔한 물건 하나.</summary>
        internal static GearItem Pick(StoryLibrary library, JourneyState state, GearSlot slot, GearGrade grade, IRandomSource rng)
        {
            // 병기의 절반은 지금 쓰는 무공에 맞는 것이다. 쥘 수 없는 것만 쌓이면 줍는 맛이 없다.
            LearnedArt own = state.EquippedIn(ArtKind.Attack);
            bool suited = slot == GearSlot.Weapon && own != null && rng.Chance(50);
            var fits = new List<Gear>();
            foreach (Gear each in library.Gears.Values)
                if (each.Everywhere && each.Slot == slot && each.Low <= grade && grade <= each.High && (!suited || each.Kind == own.Art.Discipline)) fits.Add(each);
            if (fits.Count == 0) throw new InvalidOperationException("떨어질 것이 없다: " + Gear.SlotNames[(int)slot] + " " + Gear.GradeNames[(int)grade]);
            return Make(fits[rng.Range(0, fits.Count)], grade, rng);
        }

        /// <summary>운은 희귀한 것부터 무게를 늘린다.</summary>
        public static GearGrade GradeBy(int luck, GearGrade least, IRandomSource rng)
        {
            int Weight(int i) => i < (int)least ? 0 : i >= (int)GearGrade.Rare ? Weights[i] * (100 + luck) : Weights[i] * 100;
            int all = 0;
            for (int i = 0; i < Weights.Length; i++) all += Weight(i);
            int at = rng.Range(0, all);
            for (int i = 0; i < Weights.Length; i++) { at -= Weight(i); if (at < 0) return (GearGrade)i; }
            return GearGrade.Mythic;
        }

        /// <summary>본에 등급을 입히고 덤을 붙인다. 덤의 수가 곧 등급이고, 같은 덤이 두 번 붙지 않는다.</summary>
        public static GearItem Make(Gear gear, GearGrade grade, IRandomSource rng)
        {
            var pool = new List<GearStat>();
            for (int i = 0; i < TraitSizes.Length; i++)
                if (TraitSizes[i][(int)grade].high > 0 && !(gear.Slot == GearSlot.Weapon && i == (int)GearStat.Health)) pool.Add((GearStat)i);      // 병기는 초식마다 바꿔 쥐므로 체력을 주지 않는다
            var traits = new List<(GearStat, int)>();
            for (int n = 0; n < (int)grade && pool.Count > 0; n++)
            {
                int at = rng.Range(0, pool.Count);
                (int low, int high) = TraitSizes[(int)pool[at]][(int)grade];
                traits.Add((pool[at], rng.Range(low, high + 1)));
                pool.RemoveAt(at);
            }
            return new GearItem(gear, grade, traits);
        }
    }

    /// <summary>이름난 자가 내놓는 보물 하나와 그 확률(%).</summary>
    public readonly struct Treasure
    {
        public Treasure(Gear gear, int percent) { Gear = gear; Percent = percent; }
        public Gear Gear { get; }
        public int Percent { get; }
    }
}
