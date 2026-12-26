using System;
using System.Collections.Generic;

namespace Jianghu.Core.Journey
{
    /// <summary>사이가 그만큼 깊어져야 알게 되는 이야기 한 토막.</summary>
    public sealed class Fact
    {
        /// <summary><see cref="Bond.Names"/> 의 순번. 0 은 만나기만 하면 안다.</summary>
        public int Level { get; internal set; }
        public string Text { get; internal set; }
        internal StoryCondition When = StoryCondition.Always;
    }

    /// <summary>사이가 한 단계 깊어지면 건네받는 것과 그때 하는 말.</summary>
    public sealed class BondGift
    {
        public int Level { get; internal set; }
        public IReadOnlyList<Boon> Boons { get; internal set; }
        public string Word { get; internal set; }
    }

    /// <summary>
    /// 사이를 쌓을 수 있는 사람 하나. 거리에서는 때에 따라 다른 덩어리(<see cref="Passerby"/>)로 나오지만 여기서는 하나다.
    /// <code>
    /// 정보: [조건] 초면|안면|벗|지기 / 글
    /// 보상: 안면|벗|지기 / 만상령 2, 은전 20 / 건네며 하는 말
    /// 배경: 사파                 그 주인공만 만날 수 있는 사람
    /// </code>
    /// </summary>
    public sealed class Acquaintance
    {
        private readonly List<Fact> facts = new List<Fact>();
        private readonly List<BondGift> gifts = new List<BondGift>();
        private readonly List<Passerby> forms = new List<Passerby>();
        private StoryCondition whose = StoryCondition.Always;

        public string Name { get; internal set; }

        /// <summary>하는 일 한마디(people.txt 의 소개).</summary>
        public string About { get; internal set; }

        /// <summary>딸린 고을.</summary>
        public string Town { get; internal set; }
        public string PlaceName => forms[0].PlaceName;
        public string Look => forms[0].Look;
        public IReadOnlyList<string> Likes => forms[0].Likes;
        public IReadOnlyList<Fact> Facts => facts;
        public IReadOnlyList<BondGift> Gifts => gifts;

        /// <summary>이 주인공이 만날 수 있는 사람인가.</summary>
        public bool IsFor(JourneyState state) => whose.IsMet(state);

        internal IEnumerable<string> MarksRead
        {
            get { foreach (Fact fact in facts) foreach (string mark in fact.When.MarksRead) yield return mark; }
        }

        /// <summary>한 번이라도 마주 섰는가. 처음부터 반기거나 꺼리는 것만으로는 만난 것이 아니다.</summary>
        public bool IsMet(JourneyState state) =>
            state.MarkOf(Passerby.MetMarkOf(Name)) != 0 || state.MarkOf(Companion.JoinedMark(Name)) != 0 || Bond.Points(state, Name) != forms[0].FirstBondIn(state);

        /// <summary>지금 아는 이야기들.</summary>
        public List<Fact> Known(JourneyState state)
        {
            int level = Bond.Level(state, Name);
            return IsMet(state) ? facts.FindAll(f => f.Level <= Math.Max(0, level) && f.When.IsMet(state)) : new List<Fact>();
        }

        private string GivenMark(int level) => "받음:" + Name + ":" + level;

        public bool HasTaken(JourneyState state, BondGift gift) => state.MarkOf(GivenMark(gift.Level)) != 0;

        /// <summary>보상에 만상령이 없던 때에 받아 간 단계인가. 그때는 기억에 1 을, 지금은 2 를 적는다.</summary>
        internal bool IsShort(JourneyState state, BondGift gift) => state.MarkOf(GivenMark(gift.Level)) == 1;

        internal void SettleShort(JourneyState state)
        {
            foreach (BondGift gift in gifts) if (IsShort(state, gift)) state.SetMark(GivenMark(gift.Level), 2);
        }

        /// <summary>사이는 닿았는데 아직 건네받지 않은 것. 없으면 null.</summary>
        public BondGift NextGift(JourneyState state) => IsMet(state) ? gifts.Find(g => g.Level <= Bond.Level(state, Name) && !HasTaken(state, g)) : null;

        /// <summary>건네받는다. 알림에 적을 말들을 돌려준다.</summary>
        public List<string> Take(JourneyState state, BondGift gift)
        {
            if (HasTaken(state, gift)) throw new InvalidOperationException("이미 받았다: " + Name + " " + gift.Level);
            if (gift.Level > Bond.Level(state, Name)) throw new InvalidOperationException("아직 그런 사이가 아니다: " + Name);
            state.SetMark(GivenMark(gift.Level), 2);
            var lines = new List<string>();
            foreach (Boon boon in gift.Boons) if (boon.Kind != BoonKind.Mate) lines.Add(boon.Give(state));
            return lines;
        }

        /// <summary>같은 사람의 덩어리를 하나 더한다. 소개와 보상은 어느 덩어리에 적어도 된다.</summary>
        internal void Add(Passerby form, TextBlock b, StoryLibrary library)
        {
            forms.Add(form);
            if (b.Get("배경").Length > 0) whose = StoryCondition.Parse("배경=" + b.Get("배경"));
            foreach (string line in b.GetAll("정보"))
            {
                (StoryCondition when, string rest) = StoryCondition.Split(line);
                (int level, string text, _) = Cut(b, rest);
                facts.Add(new Fact { When = when, Level = level, Text = text });
            }
            foreach (string line in b.GetAll("보상"))
            {
                (int level, string text, string word) = Cut(b, line);
                if (level == 0 || gifts.Exists(g => g.Level == level)) throw new FormatException(b.Name + ": 보상은 안면 · 벗 · 지기에 하나씩이다 — " + line);
                gifts.Add(new BondGift { Level = level, Boons = Boon.ReadAll(b.Name, text, library), Word = word });
            }
            gifts.Sort((x, y) => x.Level - y.Level);
            facts.Sort((x, y) => x.Level - y.Level);
        }

        private static (int level, string text, string word) Cut(TextBlock b, string line)
        {
            string[] parts = line.Split('/');
            int level = Array.IndexOf(Bond.Names, parts[0].Trim());
            if (level < 0 || parts.Length < 2) throw new FormatException(b.Name + ": '초면|안면|벗|지기 / 글' 이다 — " + line);
            return (level, parts[1].Trim(), parts.Length > 2 ? parts[2].Trim() : "");
        }
    }
}
