using System;
using System.Collections.Generic;
using Jianghu.Core.Characters;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Journey
{
    /// <summary>지닌 장비와 몸에 찬 장비.</summary>
    public sealed partial class JourneyState
    {
        private readonly List<GearItem> items = new List<GearItem>();
        private readonly Dictionary<int, GearItem> worn = new Dictionary<int, GearItem>();

        public IReadOnlyList<GearItem> Items => items;

        public bool Has(Gear gear) => items.Exists(i => i.Origin == gear);

        /// <summary>이야기와 가게에서 하나뿐인 것을 얻는다. 이미 있으면 false. 쥐던 병기보다 좋으면 바로 바꿔 쥔다.</summary>
        public bool Take(Gear gear)
        {
            if (gear == null) throw new ArgumentNullException(nameof(gear));
            if (Has(gear)) return false;
            var item = new GearItem(gear, gear.Low);
            Gain(item);
            if (gear.Slot == GearSlot.Weapon && item.Attack > WeaponOf(gear.Kind).Attack) Wear(item);
            return true;
        }

        /// <summary>장비가 손에 들어온다. 빈 자리면 바로 찬다.</summary>
        public void Gain(GearItem item)
        {
            items.Add(item);
            if (!worn.ContainsKey(GearItem.SeatOf(item.Origin))) Wear(item);
        }

        public void Buy(Gear gear)
        {
            if (Silver < gear.Price) throw new InvalidOperationException("은전이 모자란다.");
            if (Take(gear)) Silver -= gear.Price;
        }

        public bool CanSell(GearItem item) => items.Contains(item) && !IsWorn(item) && !item.Origin.Keepsake;

        /// <summary>모루에서 녹인다.</summary>
        internal void Melt(GearItem item)
        {
            if (!CanSell(item)) throw new InvalidOperationException("녹일 수 없는 장비다: " + item.Name);
            items.Remove(item);
        }

        public void Sell(GearItem item)
        {
            if (!CanSell(item)) throw new InvalidOperationException("팔 수 없는 장비다: " + item.Name);
            items.Remove(item);
            Silver += item.SellPrice;
        }

        public bool IsWorn(GearItem item) => WornBeside(item) == item;

        /// <summary>그 장비를 차면 벗게 될 것. 빈 자리면 null.</summary>
        public GearItem WornBeside(GearItem item) => worn.TryGetValue(GearItem.SeatOf(item.Origin), out GearItem now) ? now : null;

        public GearItem WornIn(GearSlot slot) => slot == GearSlot.Weapon ? HeldWeapon : worn.TryGetValue((int)slot, out GearItem item) ? item : null;

        public void Wear(GearItem item)
        {
            if (!items.Contains(item)) throw new ArgumentException("지니지 않은 장비다.", nameof(item));
            worn[GearItem.SeatOf(item.Origin)] = item;
            if (item.Origin.Slot != GearSlot.Weapon) return;
            foreach (LearnedArt art in arts) Settle(art);            // 병기가 없어 못 차던 무공이 빈 자리에 들어간다
        }

        /// <summary>병기는 바꿔 쥘 뿐 내려놓지 않는다. 맨손이 되는 권갑만 벗을 수 있다.</summary>
        public static bool CanTakeOff(GearItem item) => item.Origin.Slot != GearSlot.Weapon || item.Origin.Kind == Discipline.Fist;

        public void TakeOff(GearItem item)
        {
            if (!IsWorn(item) || !CanTakeOff(item)) throw new InvalidOperationException("벗을 수 없는 장비다: " + item.Name);
            worn.Remove(GearItem.SeatOf(item.Origin));
        }

        /// <summary>그 종류로 쥐고 있는 병기. 없으면 null.</summary>
        public GearItem WeaponOf(Discipline kind) => worn.TryGetValue(100 + (int)kind, out GearItem item) ? item : null;

        /// <summary>기본 초식을 쓸 때 드는 병기.</summary>
        public GearItem HeldWeapon => EquippedIn(ArtKind.Attack) is LearnedArt art ? WeaponOf(art.Art.Discipline) : null;

        public bool CanWield(MartialArt art) => !Gear.Needed(art) || WeaponOf(art.Discipline) != null;

        /// <summary>찬 것들이 더해 주는 몫. 병기는 지금 쥔 것 하나만 센다.</summary>
        public int BonusOf(GearStat stat) => ArmorOf(stat) + (HeldWeapon?.AmountOf(stat) ?? 0);

        private int ArmorOf(GearStat stat)
        {
            int sum = 0;
            foreach (GearItem item in worn.Values) if (item.Origin.Slot != GearSlot.Weapon) sum += item.AmountOf(stat);
            return sum;
        }

        private static CharacterStats Armed(CharacterStats body, GearItem weapon) => weapon == null ? body
            : new CharacterStats(body.MaxHealth, body.MaxQi, body.Attack + weapon.Attack, body.Defense + weapon.AmountOf(GearStat.Defense), body.Agility + weapon.AmountOf(GearStat.Agility), body.Ardor);

        /// <summary>저장에서 되살린다. 무엇을 차고 있었는지는 저장이 안다.</summary>
        internal void RestoreItem(GearItem item, bool wear)
        {
            items.Add(item);
            if (wear) Wear(item);
        }
    }
}
