using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;

namespace Jianghu.Core.Journey
{
    /// <summary>몸의 어디에 차는가.</summary>
    public enum GearSlot { Weapon = 0, Hat = 1, Robe = 2, Shoes = 3, Charm = 4 }

    /// <summary>등급. 높을수록 드물고, 덤으로 붙는 결(<see cref="GearItem.Traits"/>)이 하나씩 많다.</summary>
    public enum GearGrade { Common = 0, Fine = 1, Rare = 2, Legendary = 3, Mythic = 4 }

    /// <summary>장비가 주는 것. 횡재는 장비를 얻을 확률, 깨침은 싸움에서 얻는 경험을 그만큼(%) 늘린다.</summary>
    public enum GearStat { Attack = 0, Defense = 1, Health = 2, Agility = 3, Fortune = 4, Insight = 5 }

    /// <summary>
    /// 장비의 본 — 병기 · 모자 · 옷 · 신발 · 장신구. **무공은 그 종류의 병기가 있어야 쓴다**(권법만 맨손도 된다).
    /// 새 장비는 <c>Resources/Story/items.txt</c> 에 덩어리를 더하면 생긴다. 손에 들어온 하나하나는 <see cref="GearItem"/> 이다.
    /// </summary>
    public sealed class Gear
    {
        public static readonly string[] GradeNames = { "일반", "고급", "희귀", "전설", "신화" };
        public static readonly string[] SlotNames = { "병기", "모자", "옷", "신발", "장신구" };
        public static readonly string[] StatNames = { "공격", "방어", "체력", "민첩", "횡재", "깨침" };

        /// <summary>장검. 검의 무공을 쓰지만 싸우는 박자가 다르다(CombatResolver.LongSword.cs).</summary>
        public const string LongSword = "장검";

        private static readonly Dictionary<string, Discipline> Kinds = new Dictionary<string, Discipline>
        {
            { "검", Discipline.Sword }, { LongSword, Discipline.Sword }, { "도", Discipline.Blade }, { "창", Discipline.Spear }, { "단검", Discipline.Dagger }, { "권갑", Discipline.Fist },
        };

        private readonly int[][] amounts = new int[StatNames.Length][];

        public string Name { get; private set; }
        public string About { get; private set; }

        /// <summary>아이콘의 이름. 여럿이 한 그림을 나눠 쓰기도 한다.</summary>
        public string Picture { get; private set; }
        public GearSlot Slot { get; private set; }

        /// <summary>검 · 도 · 모자 처럼 무엇인지 부르는 말.</summary>
        public string KindName { get; private set; }

        /// <summary>한 차례 숨을 고르고 다음 차례에 몰아 베는 병기인가.</summary>
        public bool IsLong => KindName == LongSword;

        /// <summary>병기의 종류. 병기가 아니면 뜻이 없다.</summary>
        public Discipline Kind { get; private set; }

        /// <summary>나올 수 있는 등급의 처음과 끝. 이름난 물건은 둘이 같다.</summary>
        public GearGrade Low { get; private set; }
        public GearGrade High { get; private set; }

        /// <summary>가게의 값(은전). 0 이면 팔지 않는다.</summary>
        public int Price { get; private set; }

        /// <summary>아무 싸움에서나 떨어지는가.</summary>
        public bool Everywhere { get; private set; }

        /// <summary>이야기에서만 얻는 것. 팔 수 없다.</summary>
        public bool Keepsake { get; internal set; }

        public int AmountOf(GearStat stat, GearGrade grade)
        {
            int[] row = amounts[(int)stat];
            return row == null ? 0 : row[Math.Min(Math.Max(grade - Low, 0), row.Length - 1)];
        }

        /// <summary>병기가 있어야 쓰는 무공인가. 권법과 내공·경공은 맨몸이면 된다.</summary>
        public static bool Needed(MartialArt art) => !art.Discipline.IsSupport() && art.Discipline != Discipline.Fist;

        internal static Gear Read(TextBlock b)
        {
            var gear = new Gear { Name = b.Name, About = string.Join("\n", b.Body), Picture = b.Get("그림", b.Name), KindName = b.Get("종류"), Price = b.GetInt("값", 0), Everywhere = b.Get("떨굼") == "어디서나" };
            if (Kinds.TryGetValue(gear.KindName, out Discipline kind)) gear.Kind = kind;
            else
            {
                int slot = Array.IndexOf(SlotNames, gear.KindName);
                if (slot <= 0) throw new FormatException(b.Name + ": 모르는 장비 종류다 — " + gear.KindName);
                gear.Slot = (GearSlot)slot;
            }
            string[] range = b.Get("등급", GradeNames[0]).Split('~');
            gear.Low = GradeOf(b, range[0]);
            gear.High = GradeOf(b, range[range.Length - 1]);
            int steps = gear.High - gear.Low + 1;
            for (int i = 0; i < StatNames.Length; i++)
            {
                string written = b.Get(StatNames[i]);
                if (written.Length == 0) continue;
                string[] parts = written.Split('/');
                if (parts.Length != 1 && parts.Length != steps) throw new FormatException(b.Name + ": " + StatNames[i] + " 은(는) 등급 수만큼 적는다 — " + written);
                gear.amounts[i] = Array.ConvertAll(parts, int.Parse);
            }
            return gear;
        }

        private static GearGrade GradeOf(TextBlock b, string word)
        {
            int at = Array.IndexOf(GradeNames, word.Trim());
            return at >= 0 ? (GearGrade)at : throw new FormatException(b.Name + ": 모르는 등급이다 — " + word);
        }
    }

    /// <summary>손에 들어온 장비 하나. 같은 본이라도 등급과 덤이 저마다 다르다.</summary>
    public sealed class GearItem
    {
        private static readonly int[] Prices = { 2, 6, 20, 80, 300 };

        public GearItem(Gear origin, GearGrade grade, IReadOnlyList<(GearStat stat, int amount)> traits = null)
        {
            Origin = origin ?? throw new ArgumentNullException(nameof(origin));
            Grade = grade;
            Traits = traits ?? new (GearStat, int)[0];
        }

        public Gear Origin { get; }
        public GearGrade Grade { get; }

        /// <summary>덤으로 붙은 결.</summary>
        public IReadOnlyList<(GearStat stat, int amount)> Traits { get; }

        /// <summary>잠갔는가. 잠근 것은 팔지도 녹이지도 않는다.</summary>
        public bool Locked { get; set; }

        public string Name => Origin.Name;

        /// <summary>화면에 적는 이름. 벼린 만큼 「+2」 가 붙는다.</summary>
        public string Title => Level > 0 ? Name + " +" + Level : Name;

        // ─────────────── 벼리기 ───────────────

        /// <summary>재료로 녹였을 때의 힘. 같은 등급 하나면 +1, 둘을 더하면 +2 — 다음 단계는 한 개씩 더 든다.</summary>
        private static readonly int[] Heats = { 1, 3, 9, 30, 100 };

        /// <summary>한 단계마다 오르는 체력(모자 · 옷 · 신발).</summary>
        private static readonly int[] HealthSteps = { 3, 5, 8, 12, 18 };

        public const int MaxLevel = 5;

        /// <summary>녹여 넣은 힘의 합.</summary>
        public int Heat { get; internal set; }

        /// <summary>이 장비를 재료로 쓰면 더해지는 힘. 벼려 둔 힘도 함께 넘어간다.</summary>
        public int Worth => Heats[(int)Grade] + Heat;

        public int Level => LevelAt(Heat);

        /// <summary>그 단계에 이르는 데 드는 힘의 합.</summary>
        public int HeatFor(int level) => Heats[(int)Grade] * level * (level + 1) / 2;

        /// <summary>힘이 이만큼이면 몇 단계인가.</summary>
        public int LevelAt(int heat)
        {
            int level = 0;
            while (level < MaxLevel && heat >= HeatFor(level + 1)) level++;
            return level;
        }

        /// <summary>벼려서 오른 몫. 병기는 공격과 깨침이 번갈아, 입는 것은 체력이, 장신구는 운이 오른다.</summary>
        public int GainAt(GearStat stat, int level)
        {
            switch (Origin.Slot)
            {
                case GearSlot.Weapon: return stat == GearStat.Attack ? (level + 1) / 2 : stat == GearStat.Insight ? level / 2 * 3 : 0;
                case GearSlot.Charm: return stat == GearStat.Fortune || stat == GearStat.Insight ? level : 0;
                default:
                    if (stat == GearStat.Health) return level * HealthSteps[(int)Grade];
                    return stat == (Origin.Slot == GearSlot.Shoes ? GearStat.Agility : GearStat.Defense) ? level / 3 : 0;
            }
        }

        public int Attack => AmountOf(GearStat.Attack);
        public int SellPrice => Prices[(int)Grade];

        /// <summary>본래의 몫과 덤과 벼린 몫을 더한 것.</summary>
        public int AmountOf(GearStat stat)
        {
            int sum = Origin.AmountOf(stat, Grade) + GainAt(stat, Level);
            foreach ((GearStat which, int amount) in Traits) if (which == stat) sum += amount;
            return sum;
        }

        /// <summary>같은 자리에 차는 것끼리 같은 수. 병기는 종류마다 한 자루씩 찬다.</summary>
        internal static int SeatOf(Gear gear) => gear.Slot == GearSlot.Weapon ? 100 + (int)gear.Kind : (int)gear.Slot;
    }
}
