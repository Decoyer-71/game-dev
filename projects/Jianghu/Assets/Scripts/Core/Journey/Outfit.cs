using System;
using System.Collections.Generic;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 주인공의 차림 하나(<c>Story/heroes.txt</c> 의 <c>차림: 이름 / 모습 / 조건 / 풀이</c>). 조건을 이루면 한 번 얻고 다시 잃지 않는다.
    /// 이야기가 그 자리에서 입힐 때는 <c>> 차림 이름</c> 을 쓴다.
    /// </summary>
    public sealed class Outfit
    {
        /// <summary>지금 입은 차림의 번호(1부터). 0 은 처음 옷이다.</summary>
        private const string WornMark = "입은_차림";

        public string Name { get; private set; }

        /// <summary>흉상과 도트 시트의 이름. 처음 모습의 이름으로 시작한다(<c>마교주인공_소교주</c>).</summary>
        public string Look { get; private set; }
        public string About { get; private set; }
        internal StoryCondition When { get; private set; }

        internal static string EarnedMark(string name) => "차림:" + name;

        public bool IsEarned(JourneyState state) => state.MarkOf(EarnedMark(Name)) != 0;

        /// <summary>세어서 얻는 차림이면 지금 센 수와 모을 수. 아니면 둘 다 0.</summary>
        public (int now, int goal) ProgressIn(JourneyState state) => When.Counter == null ? (0, 0) : (Math.Min(When.Counter(state), When.Goal), When.Goal);

        /// <summary>이 차림을 얻은 일이 곧 봉인을 푼 일인가.</summary>
        public bool Frees(Growth growth)
        {
            foreach (string mark in When.MarksRead) if (mark == growth.FreeMark) return true;
            return false;
        }

        internal static IReadOnlyList<Outfit> ReadAll(TextBlock b)
        {
            var all = new List<Outfit>();
            foreach (string line in b.GetAll("차림"))
            {
                string[] part = line.Split('/');
                if (part.Length != 4) throw new FormatException(b.Name + ": 차림은 '이름 / 모습 / 조건 / 풀이' 다 — " + line);
                all.Add(new Outfit { Name = part[0].Trim(), Look = part[1].Trim(), When = StoryCondition.Parse(part[2]), About = part[3].Trim() });
            }
            return all;
        }

        /// <summary>지금 입은 차림. 처음 옷이면 null.</summary>
        internal static Outfit WornFrom(IReadOnlyList<Outfit> all, JourneyState state)
        {
            int worn = state.MarkOf(WornMark);
            return worn > 0 && worn <= all.Count ? all[worn - 1] : null;
        }

        /// <param name="which">null 이면 처음 옷.</param>
        internal static void Wear(IReadOnlyList<Outfit> all, JourneyState state, Outfit which)
        {
            for (int i = 0; i < all.Count; i++)
                if (all[i] == which && which.IsEarned(state)) { state.SetMark(WornMark, i + 1); return; }
            state.SetMark(WornMark, 0);
        }
    }
}
