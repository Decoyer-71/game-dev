using System;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Journey
{
    /// <summary>바꿔 찰 것 하나. 비어 있던 자리면 <see cref="Off"/> 가 null 이다.</summary>
    public readonly struct GearSwap
    {
        public GearSwap(GearItem off, GearItem on) { Off = off; On = on; }
        public GearItem Off { get; }
        public GearItem On { get; }

        /// <summary>이 한 자리에서 달라지는 능력.</summary>
        public int GapOf(GearStat stat) => On.AmountOf(stat) - (Off?.AmountOf(stat) ?? 0);
    }

    /// <summary>
    /// 자동 착용 — 그 사람에게 가장 좋은 장비를 자리마다 고른다.
    /// 장비의 값은 **그 몸이 몇 퍼센트 세지는가**로 견준다. 같은 체력 30 도 몸이 약한 사람에게는 크고 단단한 사람에게는 작다.
    /// 그래서 레벨과 단전, 지금 쓰는 초식의 위력, 병기의 종류가 저절로 셈에 들어간다.
    /// 잠근 것, 다른 사람이 찬 것, 남의 제 물건은 건드리지 않는다.
    /// </summary>
    public sealed class GearFit
    {
        // 민첩 하나 = 상대보다 빠를 때 한 번 더 움직일 확률 6%(CombatResolver.ExtraActionPercentPerSpeed)와 회피 0.5. 언제나 빠르지는 않으므로 그 사분의 삼만 친다.
        // 창은 숙달이 속도까지 더해 거의 늘 앞서므로 온전히 친다.
        private const double AgilityShare = 0.75;

        /// <summary>횡재와 깨침 하나(%)의 값. 싸움을 이기게 하지는 않으므로 작게 치고, 같은 값이면 이쪽이 이긴다.</summary>
        private const double SideShare = 0.25;

        private readonly SharedBag bag;
        private readonly Companion who;
        private readonly JourneyState body;
        private readonly double[] weights = new double[Gear.StatNames.Length];

        /// <param name="who">누구에게 입히는가. null 이면 주인공.</param>
        public GearFit(SharedBag bag, Companion who)
        {
            this.bag = bag ?? throw new ArgumentNullException(nameof(bag));
            this.who = who;
            body = bag.BodyOf(who);
            Weigh();
            Plan();
        }

        /// <summary>바꿔 찰 것들. 지금 찬 것이 가장 좋으면 비어 있다.</summary>
        public IReadOnlyList<GearSwap> Swaps => swaps;
        private readonly List<GearSwap> swaps = new List<GearSwap>();

        /// <summary>더 좋은데 잠겨 있어 건너뛴 것의 수.</summary>
        public int Held { get; private set; }

        /// <summary>능력 하나가 이 사람을 몇 퍼센트 세게 하는가.</summary>
        public double WeightOf(GearStat stat) => weights[(int)stat];

        public double ValueOf(GearItem item)
        {
            double sum = 0;
            for (int i = 0; i < weights.Length; i++) sum += weights[i] * item.AmountOf((GearStat)i);
            return sum;
        }

        private void Weigh()
        {
            Characters.CharacterStats whole = body.WholeStats;
            int Bare(int all, GearStat stat) => Math.Max(1, all - body.BonusOf(stat));
            LearnedArt art = body.EquippedIn(ArtKind.Attack);
            double blow = Bare(whole.Attack, GearStat.Attack) + (art == null ? 0 : Math.Max(0, art.Art.Delta.Attack * art.PowerMultiplier));
            weights[(int)GearStat.Attack] = 100.0 / blow;
            weights[(int)GearStat.Health] = 100.0 / Bare(whole.MaxHealth, GearStat.Health);
            weights[(int)GearStat.Defense] = 100.0 * CombatResolver.DefenseScale / (100 + CombatResolver.DefenseScale * Bare(whole.Defense, GearStat.Defense));
            weights[(int)GearStat.Agility] = CombatResolver.ExtraActionPercentPerSpeed * (art != null && art.Art.Discipline == Discipline.Spear ? 1 : AgilityShare);
            // 장비를 줍는 운과 싸움의 경험은 주인공의 것만 센다(Loot · StoryRunner). 동료가 차면 쓰이지 않는다.
            if (who == null) weights[(int)GearStat.Fortune] = weights[(int)GearStat.Insight] = SideShare;
        }

        private void Plan()
        {
            var best = new Dictionary<int, GearItem>();
            var locked = new List<GearItem>();
            var seats = new List<int>();
            foreach (GearItem item in bag.For(who))
            {
                if (!Fits(item)) continue;
                int seat = GearItem.SeatOf(item.Origin);
                if (!seats.Contains(seat))
                {
                    seats.Add(seat);
                    if (body.WornBeside(item) is GearItem now) best[seat] = now;
                }
                if (body.IsWorn(item)) continue;
                if (item.Locked) { locked.Add(item); continue; }
                if (Beats(item, best.TryGetValue(seat, out GearItem so) ? so : null)) best[seat] = item;
            }
            foreach (GearItem item in locked) if (Beats(item, best.TryGetValue(GearItem.SeatOf(item.Origin), out GearItem so) ? so : null)) Held++;
            seats.Sort((a, b) => Order(a).CompareTo(Order(b)));
            foreach (int seat in seats) if (best.TryGetValue(seat, out GearItem on) && !body.IsWorn(on)) swaps.Add(new GearSwap(body.WornBeside(on), on));

            int Order(int seat) => seat >= 100 ? seat - 100 : seat + 100;          // 병기가 먼저, 그다음 머리에서 발끝으로
        }

        /// <summary>이 사람이 고를 수 있는가.</summary>
        private bool Fits(GearItem item)
        {
            if (bag.WhyNotWear(item, who) != null) return false;
            if (bag.IsWorn(item) && bag.HolderOf(item) != who) return false;
            GearItem now = body.WornBeside(item);
            if (now != null && now.Locked && now != item) return false;                     // 잠근 채로 찬 것은 벗기지 않는다
            if (item.Origin.Slot != GearSlot.Weapon) return true;
            if (now != null && now.Origin.IsLong != item.Origin.IsLong) return false;       // 장검은 싸우는 박자가 다르다. 그 박자는 사람이 고른다
            foreach (LearnedArt art in body.Arts)
                if (art.Art.Kind == ArtKind.Attack && art.Art.Discipline == item.Origin.Kind) return true;
            return false;                                                                   // 쓰는 무공이 없는 병기
        }

        /// <summary>값이 같으면 등급이 높은 것, 그것도 같으면 지금 것. 빈 손에는 무엇이든 쥐여 주지만, 쓸모없는 것으로 빈 자리를 채우지는 않는다.</summary>
        private bool Beats(GearItem item, GearItem now)
        {
            double mine = ValueOf(item);
            if (now == null) return item.Origin.Slot == GearSlot.Weapon || mine > 0;
            double gap = mine - ValueOf(now);
            return gap > 1e-9 || gap > -1e-9 && item.Grade > now.Grade;
        }

        /// <summary>고른 대로 갈아입힌다.</summary>
        public void Wear()
        {
            foreach (GearSwap swap in swaps) bag.Wear(swap.On, who);
        }
    }
}
