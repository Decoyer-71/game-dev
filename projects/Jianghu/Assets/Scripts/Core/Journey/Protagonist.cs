using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 고를 수 있는 주인공(<c>Story/heroes.txt</c>). 배경마다 한 사람이라 **배경이 곧 누구인가**다 — 저장에는 성향만 남는다.
    /// </summary>
    public sealed class Protagonist
    {
        private static readonly Dictionary<string, Alignment> Backgrounds = new Dictionary<string, Alignment>
        {
            { "정파", Alignment.Orthodox }, { "사파", Alignment.Unorthodox }, { "마교", Alignment.Demonic },
        };

        /// <summary>처음 이름. 고른 사람이 바꿀 수 있고, 고르지 않은 사람은 이 이름으로 강호에 산다.</summary>
        public string Name { get; private set; }
        public Alignment Alignment { get; private set; }
        public string Background { get; private set; }

        /// <summary>겉모습. 든 병기에 따라 <c>_도</c> · <c>_창</c> 이 붙는다.</summary>
        public string Look { get; private set; }

        /// <summary>여정이 시작되는 곳.</summary>
        public string PlaceName { get; private set; }
        public string Title { get; private set; }
        public string Nature { get; private set; }
        public string About { get; private set; }

        /// <summary>처음부터 몸담은 문파들. 비어 있으면 이야기에서 한 곳에 입문한다.</summary>
        public IReadOnlyList<string> Schools { get; private set; }

        /// <summary>자라는 결과 타고난 특성.</summary>
        public Growth Growth { get; private set; }

        /// <summary>여정에서 얻는 차림들. 뒤로 갈수록 나중에 얻는다.</summary>
        public IReadOnlyList<Outfit> Outfits { get; private set; }

        public Outfit OutfitOf(string name)
        {
            foreach (Outfit each in Outfits) if (each.Name == name) return each;
            return null;
        }

        /// <summary>지금의 겉모습.</summary>
        public string LookIn(JourneyState state) => Outfit.WornFrom(Outfits, state)?.Look ?? Look;

        public Outfit WornBy(JourneyState state) => Outfit.WornFrom(Outfits, state);

        /// <param name="which">null 이면 처음 옷.</param>
        public void Wear(JourneyState state, Outfit which) => Outfit.Wear(Outfits, state, which);

        /// <summary>조건을 이룬 새 차림을 얻는다. 여럿이면 맨 나중 것을 입고 그것을 돌려준다. 없으면 null.</summary>
        public Outfit Claim(JourneyState state)
        {
            Outfit newest = null;
            foreach (Outfit each in Outfits)
                if (!each.IsEarned(state) && each.When.IsMet(state)) { state.SetMark(Outfit.EarnedMark(each.Name), 1); newest = each; }
            if (newest != null) Wear(state, newest);
            return newest;
        }

        /// <summary>조건을 묻지 않고 이야기가 바로 입힌다.</summary>
        internal void Bestow(JourneyState state, Outfit which)
        {
            state.SetMark(Outfit.EarnedMark(which.Name), 1);
            Wear(state, which);
        }

        public static Alignment ParseBackground(string text) =>
            Backgrounds.TryGetValue(text.Trim(), out Alignment found) ? found : throw new FormatException("배경은 정파 · 사파 · 마교 중 하나다 — " + text);

        internal static Protagonist Read(TextBlock b) => new Protagonist
        {
            Name = b.Name, Background = b.Get("배경"), Alignment = ParseBackground(b.Get("배경")), Look = b.Get("모습"), PlaceName = b.Get("시작"),
            Title = b.Get("소개"), Nature = b.Get("성향"), About = string.Join("\n", b.Body), Growth = Growth.Read(b), Schools = b.GetList("소속"), Outfits = Outfit.ReadAll(b),
        };
    }
}
