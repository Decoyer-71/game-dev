using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;

namespace Jianghu.Core.Journey
{
    /// <summary>사람이나 고을이 내어 주는 것의 갈래. 심득은 없다 — 심득은 겨뤄서만 얻는다.</summary>
    public enum BoonKind { Silver, Goods, Gear, Art, ShopCut, InnCut, Bounty, Care, Shelf, Mate }

    /// <summary>
    /// 사이가 깊어지거나 고을에 이름이 나면 받는 것 하나. 글로 적은 꼴은 이렇다.
    /// <code>
    /// 은전 8 · 탁주 2 · 장비 옥패 희귀 · 무공 피신보 1 · 동행
    /// 가게 5 (값을 그만큼 % 깎는다) · 객잔 20 · 보수 10 (공고의 은전을 그만큼 % 더 받는다) · 요양 5 (쉴 때 내상이 그만큼 더 낫는다) · 진열 한철검 (단골에게만 내놓는다)
    /// </code>
    /// </summary>
    public sealed class Boon
    {
        private static readonly Dictionary<string, BoonKind> Rates = new Dictionary<string, BoonKind>
        {
            { "은전", BoonKind.Silver }, { "가게", BoonKind.ShopCut }, { "객잔", BoonKind.InnCut }, { "보수", BoonKind.Bounty }, { "요양", BoonKind.Care },
        };

        /// <summary>이미 아는 무공이거나 이미 지닌 장비면 대신 받는 은전.</summary>
        public const int Instead = 25;

        public BoonKind Kind { get; private set; }
        public int Amount { get; private set; } = 1;
        public Goods Goods { get; private set; }
        public Gear Gear { get; private set; }
        public GearGrade Grade { get; private set; }
        public MartialArt Art { get; private set; }

        /// <summary>받는 순간 손에 들어오고 끝나는 것인가. 아니면 그 뒤로 내내 작용한다.</summary>
        public bool IsGift => Kind <= BoonKind.Art;

        /// <summary>화면에 적는 말.</summary>
        public string Text
        {
            get
            {
                switch (Kind)
                {
                    case BoonKind.Silver: return "은전 " + Amount;
                    case BoonKind.Goods: return Amount > 1 ? Goods.Name + " " + Amount : Goods.Name;
                    case BoonKind.Gear: return Gear.GradeNames[(int)Grade] + " " + Gear.KindName + " " + Gear.Name;
                    case BoonKind.Art: return "무공 구결 " + Art.Name;
                    case BoonKind.ShopCut: return "가게 " + Amount + "% 할인";
                    case BoonKind.InnCut: return "객잔 " + Amount + "% 할인";
                    case BoonKind.Bounty: return "공고 은전 +" + Amount + "%";
                    case BoonKind.Care: return "휴식 때 내상 회복 +" + Amount;
                    case BoonKind.Shelf: return "단골 상품 " + (Gear != null ? Gear.Name : Goods.Name);
                    default: return "동행의 인연";
                }
            }
        }

        public static List<Boon> ReadAll(string where, string text, StoryLibrary library)
        {
            var boons = new List<Boon>();
            foreach (string each in TextBlock.SplitList(text)) boons.Add(Read(where, each, library));
            if (boons.Count == 0) throw new FormatException(where + ": 받는 것이 비었다.");
            return boons;
        }

        private static Boon Read(string where, string text, StoryLibrary library)
        {
            FormatException Wrong(string why) => new FormatException(where + ": " + why + " — " + text);
            if (text == "동행") return new Boon { Kind = BoonKind.Mate };
            int cut = text.IndexOf(' ');
            if (cut < 0) throw Wrong("받는 것은 '이름 수' 다");
            string head = text.Substring(0, cut), rest = text.Substring(cut + 1).Trim();
            int last = rest.LastIndexOf(' ');
            string tail = rest.Substring(last + 1);
            if (head == "심득") throw Wrong("심득은 내어 주지 않는다");
            if (Rates.TryGetValue(head, out BoonKind kind)) return new Boon { Kind = kind, Amount = int.TryParse(rest, out int rate) && rate > 0 ? rate : throw Wrong("수가 아니다") };
            if (head == "무공")
            {
                int stage = 1;
                string name = last > 0 && int.TryParse(tail, out stage) ? rest.Substring(0, last) : rest;
                MartialArt art = StoryLibrary.FindArt(name) ?? throw Wrong("없는 무공이다");
                if (!art.IsWandererArt) throw Wrong("누구나 배울 수 있는 강호 무공이 아니다");
                return new Boon { Kind = BoonKind.Art, Art = art, Amount = Math.Max(1, stage) };
            }
            if (head == "진열")
            {
                if (library.Gears.TryGetValue(rest, out Gear shown) && shown.Price > 0) return new Boon { Kind = BoonKind.Shelf, Gear = shown };
                if (library.Goods.TryGetValue(rest, out Goods thing) && thing.Price > 0) return new Boon { Kind = BoonKind.Shelf, Goods = thing };
                throw Wrong("값이 없는 것은 진열하지 못한다");
            }
            if (head == "장비")
            {
                int grade = Array.IndexOf(Gear.GradeNames, tail);
                string name = last > 0 && grade >= 0 ? rest.Substring(0, last) : rest;
                if (!library.Gears.TryGetValue(name, out Gear gear)) throw Wrong("없는 장비다");
                GearGrade given = grade >= 0 ? (GearGrade)grade : gear.Low;
                if (given < gear.Low || given > gear.High) throw Wrong("그 등급으로는 나오지 않는 장비다");
                return new Boon { Kind = BoonKind.Gear, Gear = gear, Grade = given };
            }
            int space = text.LastIndexOf(' ');
            if (!int.TryParse(text.Substring(space + 1), out int count) || !library.Goods.TryGetValue(text.Substring(0, space), out Goods goods)) throw Wrong("모르는 것을 준다");
            return new Boon { Kind = BoonKind.Goods, Goods = goods, Amount = count };
        }

        /// <summary>손에 쥐여 준다. 알림에 적을 말을 돌려준다. 내내 작용하는 것은 받았다는 말만 한다.</summary>
        internal string Give(JourneyState state)
        {
            switch (Kind)
            {
                case BoonKind.Silver:
                    state.EarnSilver(Amount);
                    return "은전 +" + Amount;
                case BoonKind.Goods:
                    state.Gain(Goods, Amount);
                    return Goods.Name + " +" + Amount;
                case BoonKind.Gear:
                    if (Gear.Keepsake && state.Has(Gear)) break;
                    state.Gain(new GearItem(Gear, Grade));
                    return Gear.Name + " 획득";
                case BoonKind.Art:
                    if (state.LearnAt(Art, Amount) == null) break;
                    return "무공 " + Art.Name + " 습득";
                default:
                    return Text;
            }
            state.EarnSilver(Instead);
            return "은전 +" + Instead;
        }
    }
}
