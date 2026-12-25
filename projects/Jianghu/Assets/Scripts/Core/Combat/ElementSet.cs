using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Combat
{
    /// <summary>
    /// 자연 속성의 합일 — 찬 초식 · 내공 · 경공의 이름에 같은 자연(풍 · 뇌 · 수 · 화 · 냉)이 들었으면 선다(2026-12-26 사용자 지시 117).
    /// 초식의 위력이 오르고, 맞힐 때마다 그 자연의 상태이상을 한 번 더 노린다. 나 · 동료 · 적이 모두 같은 규칙이다.
    /// 초식 순서의 줄마다 따로 셈한다 — 그 줄의 초식이 어긋나면 그 초식을 쓸 때만 꺼진다.
    /// </summary>
    public sealed class ElementSet
    {
        /// <summary>오르는 초식 위력(%).</summary>
        public const int PowerPercent = 15;

        /// <summary>맞힐 때마다 그 자연의 상태이상이 걸릴 확률(%). 상대의 저항만큼 준다.</summary>
        public const int Chance = 25;

        /// <summary>이름에 드는 글자. 풍 · 뇌 · 수 · 화 · 냉.</summary>
        public char Letter { get; }

        public string Name { get; }

        /// <summary>한 줄 소개.</summary>
        public string Tale { get; }

        public StatusEffectKind Afflicts { get; }

        private ElementSet(char letter, string name, StatusEffectKind afflicts, string tale)
        {
            Letter = letter;
            Name = name;
            Afflicts = afflicts;
            Tale = tale;
        }

        public static readonly IReadOnlyList<ElementSet> All = new[]
        {
            new ElementSet('풍', "바람", StatusEffectKind.Bleed, "숨과 걸음과 칼이 한 바람. 스치기만 해도 베임"),
            new ElementSet('뇌', "벼락", StatusEffectKind.Stagger, "발끝에서 주먹까지 한 줄기 벼락. 맞은 몸이 굳음"),
            new ElementSet('수', "물", StatusEffectKind.QiDrain, "끊기지 않는 물길. 맞은 이의 기력이 씻겨 나감"),
            new ElementSet('화', "불", StatusEffectKind.Burn, "숨이 불씨가 되고 걸음이 바람이 됨. 닿은 자리마다 불길"),
            new ElementSet('냉', "얼음", StatusEffectKind.Frostbite, "숨도 걸음도 서리. 맞은 이가 얼어 더 깊이 다침"),
        };

        /// <summary>이 무공의 자연. 없으면 null.</summary>
        public static ElementSet OfArt(MartialArt art)
        {
            if (art == null || !art.IsMorphemeDerived) return null;
            foreach (Morpheme letter in MartialArtFactory.Decompose(art).Body)
                if (letter.Category == MorphemeCategory.Element)
                    foreach (ElementSet each in All) if (each.Letter == letter.Korean) return each;
            return null;
        }

        /// <summary>셋이 다 같은 자연이면 그 자연, 아니면 null.</summary>
        public static ElementSet Of(MartialArt attack, MartialArt inner, MartialArt steps)
        {
            ElementSet found = OfArt(attack);
            return found != null && OfArt(inner) == found && OfArt(steps) == found ? found : null;
        }
    }
}
