using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Combat
{
    /// <summary>
    /// 구결 세트 — 찬 초식 · 내공 · 경공의 이름에 같은 구결이 들었으면 선다(2026-12-26 사용자 지시 117 · 140 · 152).
    /// 자연(풍 · 뇌 · 수 · 화 · 빙)만이 아니라 독 · 혈 · 암처럼 문파가 즐겨 쓰는 글자마다 하나씩이고, 이득의 갈래가 저마다 다르다.
    /// 뜻이 같은 글자는 한 구결로 친다(냉과 빙, 야와 암과 한). 나 · 동료 · 적이 모두 같은 규칙이다.
    /// 둘이 함께 서면 **초식 이름에서 앞선 글자**의 것 하나만 듣는다. 지은 무공이 앞 글자일수록 짙은 것과 같은 이치다.
    ///
    /// 초식 순서의 줄마다 세트가 따로 선다. 칠 때의 이득(속도 · 치명 · 위력 …)은 그 차례에 쓰는 초식의 것을, 맞을 때의 이득과 기력 회복은 맨 아래 기본 초식의 것을 따른다.
    ///
    /// **새 구결은 <see cref="All"/> 에 한 줄이다.** 효과 글은 수치에서 저절로 나온다.
    /// </summary>
    public sealed class ElementSet
    {
        /// <summary>이 구결로 치는 글자들. 첫 글자가 이름이다.</summary>
        public string Letters { get; }

        /// <summary>대표 글자.</summary>
        public char Letter => Letters[0];

        /// <summary>대표 글자의 한자.</summary>
        public char Hanja => MorphemeDictionary.Get(Letter).Hanja;

        /// <summary>'빙' 구결.</summary>
        public string Name => "'" + Letter + "' 구결";

        /// <summary>화면에 칠하는 빛깔(0xRRGGBB).</summary>
        public int Tone { get; }

        /// <summary>한 줄 소개.</summary>
        public string Tale { get; }

        /// <summary>몸에 얹히는 몫. 특성망의 것과 더해진다.</summary>
        public InnateGift Gift { get; }

        /// <summary>더해지는 속도.</summary>
        public int Speed { get; }

        /// <summary>맞힐 때마다 돌아오는 체력(최대 체력의 %).</summary>
        public int Leech { get; }

        /// <summary>맞힐 때마다 노리는 상태이상. 없으면 null.</summary>
        public StatusEffectKind? Afflicts { get; }

        /// <summary>그 상태이상이 걸릴 확률(%). 상대의 저항만큼 준다.</summary>
        public int Chance { get; }

        private ElementSet(string letters, int tone, string tale, InnateGift gift = null, int speed = 0, int leech = 0, StatusEffectKind? afflicts = null, int chance = 0)
        {
            Letters = letters;
            Tone = tone;
            Tale = tale;
            Gift = gift ?? InnateGift.None;
            Speed = speed;
            Leech = leech;
            Afflicts = afflicts;
            Chance = chance;
        }

        public static readonly IReadOnlyList<ElementSet> All = new[]
        {
            new ElementSet("풍", 0x94D99E, "숨과 걸음과 칼이 한 줄기 바람", new InnateGift(evasion: 6)),
            new ElementSet("뇌", 0xCCA8FF, "발끝에서 주먹까지 한 줄기 벼락", new InnateGift(crit: 16)),
            new ElementSet("수", 0x6BADF5, "끊기지 않는 물길", new InnateGift(evasion: 4, qiRegen: 6, qiSave: 30)),
            new ElementSet("화염", 0xFF8C52, "숨이 불씨, 닿은 자리마다 불길", afflicts: StatusEffectKind.Burn, chance: 65),
            new ElementSet("빙냉", 0xA8E6FA, "숨도 걸음도 서리", afflicts: StatusEffectKind.Frostbite, chance: 80),
            new ElementSet("독", 0xA6D13D, "소매 끝에서 숨결까지 배어든 독", afflicts: StatusEffectKind.Poison, chance: 32),
            new ElementSet("혈", 0xF0524A, "흘린 피로 데우는 몸", leech: 1, afflicts: StatusEffectKind.Bleed, chance: 20),
            new ElementSet("경비", 0xE0B36B, "뼈마디를 얼어붙게 하는 울림", afflicts: StatusEffectKind.Stagger, chance: 80),
            new ElementSet("암야한", 0x9C8FE0, "빛이 닿지 않는 자리의 한 수", new InnateGift(critPower: 50)),
            new ElementSet("명광휘월", 0xFFE48A, "흐트러짐 없는 밝은 눈", new InnateGift(accuracy: 7)),
            new ElementSet("중후", 0xC9A582, "태산처럼 받아 내는 몸", new InnateGift(block: 17)),
            new ElementSet("쾌속신급", 0x7DE8DC, "생각보다 먼저 닿는 손발", speed: 2),
            new ElementSet("환궤", 0xF29BD0, "어디를 막아도 빈 곳", new InnateGift(crit: 9, pierce: 50)),
            new ElementSet("유변", 0x8FC7B0, "받은 힘을 그대로 돌려주는 손", new InnateGift(counter: 22)),
            new ElementSet("정직", 0xF2F0E6, "잔재주 없는 바른 힘", new InnateGift(power: 12)),
        };

        private static readonly Dictionary<char, ElementSet> ByLetter = Index();

        private static Dictionary<char, ElementSet> Index()
        {
            var index = new Dictionary<char, ElementSet>();
            foreach (ElementSet set in All) foreach (char letter in set.Letters) index.Add(letter, set);
            return index;
        }

        /// <summary>이 무공에 든 구결들. 이름에 적힌 차례다.</summary>
        public static IReadOnlyList<ElementSet> In(MartialArt art)
        {
            if (art == null || !art.IsMorphemeDerived) return Array.Empty<ElementSet>();
            var found = new List<ElementSet>();
            foreach (Morpheme letter in MartialArtFactory.Decompose(art).Body)
                if (ByLetter.TryGetValue(letter.Korean, out ElementSet set) && !found.Contains(set)) found.Add(set);
            return found;
        }

        /// <summary>이 구결이 든 무공인가.</summary>
        public bool IsIn(MartialArt art)
        {
            foreach (ElementSet each in In(art)) if (each == this) return true;
            return false;
        }

        /// <summary>세 무공이 함께 품은 구결들. 앞의 것이 듣는다.</summary>
        public static List<ElementSet> Shared(MartialArt attack, MartialArt inner, MartialArt steps)
        {
            var shared = new List<ElementSet>();
            if (attack == null || inner == null || steps == null) return shared;
            foreach (ElementSet each in In(attack)) if (each.IsIn(inner) && each.IsIn(steps)) shared.Add(each);
            return shared;
        }

        /// <summary>이 셋으로 듣는 구결. 없으면 null.</summary>
        public static ElementSet Of(MartialArt attack, MartialArt inner, MartialArt steps)
        {
            List<ElementSet> shared = Shared(attack, inner, steps);
            return shared.Count > 0 ? shared[0] : null;
        }

        /// <summary>쉬운 말로 적은 효과. 수치에서 짓는다.</summary>
        public string About
        {
            get
            {
                var words = new List<string>();
                void Add(string name, int value, string unit = "") { if (value != 0) words.Add(name + " +" + value + unit); }
                Add("위력", Gift.Power, "%");
                Add("치명률", Gift.Crit, "%");
                Add("치명타 위력", Gift.CritPower, "%");
                Add("명중", Gift.Accuracy, "%");
                Add("방어 무시", Gift.Pierce, "%");
                Add("회피", Gift.Evasion, "%");
                Add("막기", Gift.Block, "%");
                Add("반격", Gift.Counter, "%");
                Add("상태이상 저항", Gift.Resist, "%");
                Add("속도", Speed);
                Add("차례마다 기력", Gift.QiRegen);
                if (Gift.QiSave != 0) words.Add("기력 소모 -" + Gift.QiSave + "%");
                if (Leech != 0) words.Add("명중마다 체력 " + Leech + "% 회복");
                if (Afflicts.HasValue) words.Add("명중마다 " + StatusApplication.NameOf(Afflicts.Value) + " " + Chance + "%");
                return string.Join(" · ", words);
            }
        }

        /// <summary>몸에 밴 것 위에 이 구결의 몫을 더한다.</summary>
        internal InnateGift Over(InnateGift own) => new InnateGift(
            own.Accuracy + Gift.Accuracy, own.Crit + Gift.Crit, own.CritPower + Gift.CritPower, own.Evasion + Gift.Evasion, own.Resist + Gift.Resist, own.Power + Gift.Power,
            own.Pierce + Gift.Pierce, own.Block + Gift.Block, own.Counter + Gift.Counter, own.QiRegen + Gift.QiRegen, own.QiSave + Gift.QiSave, own.ArtLift);
    }
}
