using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 이야기의 조건 — 쉼표로 이은 것을 **모두** 만족해야 한다.
    ///   <c>소소_구함</c> 있다 · <c>!소소_구함</c> 없다 · <c>의협>=3</c> 견준다 · <c>무공=쾌풍절탈</c> 익혔다
    /// 견줄 수 있는 특별한 이름은 <c>날</c> · <c>깨달음</c> · <c>내상</c> 이고, 나머지는 강호의 기억이다.
    /// </summary>
    public sealed class StoryCondition
    {
        public static readonly StoryCondition Always = new StoryCondition(new List<Func<JourneyState, bool>>(), new List<string>());

        private static readonly Regex Compare = new Regex(@"^(\S+?)\s*(>=|<=|>|<|=)\s*(\S+)$");

        private readonly List<Func<JourneyState, bool>> tests;

        /// <summary>조건이 읽는 기억의 이름들. 아무도 남기지 않는 이름을 검사로 잡는 데 쓴다.</summary>
        public IReadOnlyList<string> MarksRead { get; }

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

        public static StoryCondition Parse(string text)
        {
            string[] parts = TextBlock.SplitList(text ?? "");
            if (parts.Length == 0) return Always;

            var tests = new List<Func<JourneyState, bool>>();
            var marks = new List<string>();
            foreach (string part in parts)
            {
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

                if (!int.TryParse(right, out int number)) throw new FormatException("조건의 오른쪽이 수가 아니다: " + part);
                Func<JourneyState, int> read = Reader(left);
                if (read == null) { marks.Add(left); read = s => s.MarkOf(left); }
                tests.Add(s => Holds(read(s), op, number));
            }
            return new StoryCondition(tests, marks);
        }

        private static Func<JourneyState, int> Reader(string name)
        {
            switch (name)
            {
                case "날": return s => s.Day;
                case "깨달음": return s => s.Realm;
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
