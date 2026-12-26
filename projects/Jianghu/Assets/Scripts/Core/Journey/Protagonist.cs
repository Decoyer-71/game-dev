using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 고를 수 있는 주인공(<c>Story/heroes.txt</c>). 배경마다 한 사람이라 **배경이 곧 누구인가**다 — 저장에는 배경의 이름만 남는다.
    /// </summary>
    public sealed class Protagonist
    {
        private static readonly Dictionary<string, Alignment> Backgrounds = new Dictionary<string, Alignment>
        {
            { "정파", Alignment.Orthodox }, { "사파", Alignment.Unorthodox }, { "마교", Alignment.Demonic },
            { "제천성", Alignment.Orthodox },       // 황실의 사람. 어느 길에도 서지 않지만 몸은 정파의 결로 자란다
        };

        /// <summary>배경이 적히지 않은 몸(동료 · 옛 저장)의 배경. 성향마다 하나다.</summary>
        internal static string BackgroundOf(Alignment side) => side == Alignment.Orthodox ? "정파" : side == Alignment.Unorthodox ? "사파" : "마교";

        /// <summary>이름. 고르든 고르지 않든 이 이름으로 강호에 산다.</summary>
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

        private IReadOnlyList<StoryCondition> keys;

        /// <summary>처음에는 고를 수 없는 사람인가.</summary>
        public bool Locked => keys.Count > 0;

        /// <summary>잠긴 동안 내력 대신 보이는 말.</summary>
        public string LockWords { get; private set; }

        /// <summary>이 여정이 잠긴 사람을 열어 주는가. '잠금' 가운데 하나만 맞으면 된다.</summary>
        public bool OpenedBy(JourneyState state)
        {
            foreach (StoryCondition key in keys) if (key.IsMet(state)) return true;
            return !Locked;
        }

        /// <summary>쉬어야 하는 몸일 때 혼잣말로 하는 말.</summary>
        public string WearyWords { get; private set; }

        /// <summary>자라는 결과 타고난 특성.</summary>
        public Growth Growth { get; private set; }

        /// <summary>길을 떠날 때 입고 있던 옷의 이름과 풀이. 얻는 차림이 아니라 늘 지닌 것이다.</summary>
        public string FirstWear { get; private set; }
        public string FirstWearAbout { get; private set; }

        /// <summary>여정에서 얻는 차림들. 뒤로 갈수록 나중에 얻는다.</summary>
        public IReadOnlyList<Outfit> Outfits { get; private set; }

        public Outfit OutfitOf(string name)
        {
            foreach (Outfit each in Outfits) if (each.Name == name) return each;
            return null;
        }

        /// <summary>지금 입은 옷의 이름.</summary>
        public string WearNameIn(JourneyState state) => WornBy(state)?.Name ?? FirstWear;

        /// <summary>인물 화면의 단전 그림이 본다.</summary>
        public bool Woman { get; private set; }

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
            Backgrounds.TryGetValue(text.Trim(), out Alignment found) ? found : throw new FormatException("배경은 정파 · 사파 · 마교 · 제천성 중 하나다 — " + text);

        private static List<StoryCondition> KeysOf(TextBlock b)
        {
            var keys = new List<StoryCondition>();
            foreach (string line in b.GetAll("잠금")) keys.Add(StoryCondition.Parse(line));
            return keys;
        }

        internal static Protagonist Read(TextBlock b)
        {
            string[] first = b.Get("처음옷").Split('/');
            return new Protagonist
            {
                FirstWear = first[0].Trim(), FirstWearAbout = first.Length > 1 ? first[1].Trim() : "",
                keys = KeysOf(b), LockWords = b.Get("잠금말"), WearyWords = b.Get("지친말"),
                Name = b.Name, Background = b.Get("배경"), Alignment = ParseBackground(b.Get("배경")), Look = b.Get("모습"), Woman = b.Get("성별") == "여", PlaceName = b.Get("시작"),
                Title = b.Get("소개"), Nature = b.Get("성향"), About = string.Join("\n", b.Body), Growth = Growth.Read(b), Schools = b.GetList("소속"), Outfits = Outfit.ReadAll(b),
            };
        }
    }
}
