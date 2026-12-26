using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 이야기의 조건 — 쉼표로 이은 것을 **모두** 만족해야 한다.
    ///   <c>소소_구함</c> 있다 · <c>!소소_구함</c> 없다 · <c>의협>=3</c> 견준다 · <c>무공=쾌풍절탈</c> 익혔다 · <c>배경=사파</c> 그 주인공이다(<c>배경=사파|마교</c> 는 둘 중 하나) · <c>배경=정파 또는 사연_원정</c> 하나만 맞아도 된다
    /// 견줄 수 있는 특별한 이름은 <c>날</c> · <c>깨달음</c> · <c>내상</c> 이고, 나머지는 강호의 기억이다.
    /// </summary>
    public sealed class StoryCondition
    {
        public static readonly StoryCondition Always = new StoryCondition(new List<Func<JourneyState, bool>>(), new List<string>());

        private static readonly Regex Compare = new Regex(@"^(.+?)\s*(>=|<=|>|<|=)\s*(.+)$");

        private const string Either = " 또는 ";

        private readonly List<Func<JourneyState, bool>> tests;

        /// <summary>조건이 읽는 기억의 이름들. 아무도 남기지 않는 이름을 검사로 잡는 데 쓴다.</summary>
        public IReadOnlyList<string> MarksRead { get; }

        /// <summary>둘 넘게 모아야 하는 조건(<c>찾은_닭>=3</c>)이면 지금 센 수와 모아야 할 수. 일지가 (1/3) 로 보인다.</summary>
        internal Func<JourneyState, int> Counter { get; private set; }
        internal int Goal { get; private set; }

        private StoryCondition(List<Func<JourneyState, bool>> tests, List<string> marks)
        {
            this.tests = tests;
            MarksRead = marks;
        }

        public bool IsMet(JourneyState state)
        {
            for (int i = 0; i < tests.Count; i++) if (!tests[i](state)) return false;
            return true;
        }

        /// <summary>둘 다 만족해야 하는 조건.</summary>
        public StoryCondition And(StoryCondition other)
        {
            var both = new List<Func<JourneyState, bool>>(tests);
            both.AddRange(other.tests);
            var marks = new List<string>(MarksRead);
            marks.AddRange(other.MarksRead);
            return new StoryCondition(both, marks);
        }

        /// <summary><c>[조건] 글</c> 을 나눈다. 대괄호가 없으면 언제나다.</summary>
        internal static (StoryCondition when, string rest) Split(string line)
        {
            if (!line.StartsWith("[", StringComparison.Ordinal)) return (Always, line);
            int close = line.IndexOf(']');
            if (close < 0) throw new FormatException("조건이 닫히지 않았다 — " + line);
            return (Parse(line.Substring(1, close - 1)), line.Substring(close + 1).Trim());
        }

        public static StoryCondition Parse(string text)
        {
            string[] parts = TextBlock.SplitList(text ?? "");
            if (parts.Length == 0) return Always;

            var tests = new List<Func<JourneyState, bool>>();
            var marks = new List<string>();
            Func<JourneyState, int> counter = null;
            int goal = 0;
            foreach (string part in parts)
            {
                if (part.Contains(Either))
                {
                    var any = new List<StoryCondition>();
                    foreach (string one in part.Split(new[] { Either }, StringSplitOptions.RemoveEmptyEntries)) any.Add(Parse(one));
                    foreach (StoryCondition one in any) marks.AddRange(one.MarksRead);
                    tests.Add(s => any.Exists(one => one.IsMet(s)));
                    continue;
                }

                Match match = Compare.Match(part);
                if (!match.Success)
                {
                    bool wanted = part[0] != '!';
                    string name = wanted ? part : part.Substring(1).Trim();
                    marks.Add(name);
                    tests.Add(s => s.MarkOf(name) != 0 == wanted);
                    continue;
                }

                string left = match.Groups[1].Value, op = match.Groups[2].Value, right = match.Groups[3].Value;
                if (left == "무공")
                {
                    tests.Add(s => s.Find(right) != null);
                    continue;
                }

                if (left == "배경")
                {
                    var wanted = new List<string>();
                    foreach (string one in right.Split('|')) { Protagonist.ParseBackground(one); wanted.Add(one.Trim()); }
                    tests.Add(s => wanted.Contains(s.Background));
                    continue;
                }

                if (!int.TryParse(right, out int number)) throw new FormatException("조건의 오른쪽이 수가 아니다: " + part);
                Func<JourneyState, int> read = Reader(left);
                if (read == null) { marks.Add(left); read = s => s.MarkOf(left); }
                tests.Add(s => Holds(read(s), op, number));
                if (op == ">=" && number > 1) { counter = read; goal = number; }
            }
            return new StoryCondition(tests, marks) { Counter = counter, Goal = goal };
        }

        private static Func<JourneyState, int> Reader(string name)
        {
            switch (name)
            {
                case "날": return s => s.Day;
                case "깨달음": return s => s.Realm;
                case "레벨": return s => s.Level;
                case "심득": return s => s.Lore;
                case "내상": return s => s.Injury;
                case "은전": return s => s.Silver;
                default: return null;
            }
        }

        private static bool Holds(int value, string op, int number)
        {
            switch (op)
            {
                case ">=": return value >= number;
                case "<=": return value <= number;
                case ">": return value > number;
                case "<": return value < number;
                default: return value == number;
            }
        }
    }
}
