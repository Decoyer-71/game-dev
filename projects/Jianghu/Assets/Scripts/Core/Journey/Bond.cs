using System;
using System.Collections.Generic;

namespace Jianghu.Core.Journey
{
    /// <summary>사이가 깊어져야 들려주는 말. 숨은 것의 자리를 알려 주면 <see cref="Mark"/> 가 남는다.</summary>
    public sealed class Secret
    {
        /// <summary>이 단계부터 말한다. <see cref="Bond.Names"/> 의 순번.</summary>
        public int Level { get; internal set; }
        public string Text { get; internal set; }
        public string Mark { get; internal set; }

        /// <summary>누구에게나 하는 말이 아니다 — 배경에 따라 들려주지 않는 것도 있다.</summary>
        internal StoryCondition When = StoryCondition.Always;
    }

    /// <summary>
    /// 인연 — 거리의 사람과 쌓는 사이. 하루 한 번의 인사, 하루 한 번의 선물, 비무와 부탁으로 깊어진다.
    /// 주인공의 배경에 따라 처음부터 반기거나 꺼린다. 0 아래면 <b>경계</b> — 말은 섞지만 부탁은 하지 않는다.
    /// 수치는 강호의 기억에 적힌다. 이야기의 조건이 <c>인연:철우>=7</c> 로 읽는다.
    /// </summary>
    public static class Bond
    {
        public static readonly string[] Names = { "초면", "안면", "벗", "지기" };
        private static readonly int[] Needs = { 0, 3, 7, 12 };

        public const string WaryName = "경계";

        public const int GreetGain = 1, GiftGain = 1, FavoriteGain = 3, DuelGain = 1;

        public static string MarkOf(string who) => "인연:" + who;
        private static string GreetedOn(string who) => "인사한날:" + who;
        private static string GiftedOn(string who) => "선물한날:" + who;
        private static string Told(string who, int index) => "들은말:" + who + ":" + index;

        public static int Points(JourneyState state, string who) => state.MarkOf(MarkOf(who));

        public static int Level(JourneyState state, string who)
        {
            int points = Points(state, who), level = 0;
            if (points < 0) return -1;
            while (level + 1 < Needs.Length && points >= Needs[level + 1]) level++;
            return level;
        }

        public static bool IsWary(JourneyState state, string who) => Points(state, who) < 0;

        public static string NameOf(JourneyState state, string who) => IsWary(state, who) ? WaryName : Names[Level(state, who)];

        /// <summary>화면에 적는 호감도 0~100. 지기의 문턱에서 100 이다. 기억에 적힌 수와 이야기의 조건은 그대로 둔다.</summary>
        public static int Score(JourneyState state, string who) => ScoreOf(Points(state, who));

        /// <summary>그 단계의 문턱이 100 가운데 어디인가.</summary>
        public static int ScoreAt(int level) => ScoreOf(Needs[level]);

        private static int ScoreOf(int points) => Math.Max(0, Math.Min(100, points * 100 / Needs[Needs.Length - 1]));

        /// <summary>다음 단계까지 남은 만큼. 끝이면 0.</summary>
        public static int ToNext(JourneyState state, string who)
        {
            int level = Level(state, who);
            return level + 1 < Needs.Length ? Needs[level + 1] - Points(state, who) : 0;
        }

        /// <summary>인사. 하루 한 번만 사이가 는다. 늘었으면 true.</summary>
        public static bool Greet(JourneyState state, string who)
        {
            if (state.MarkOf(GreetedOn(who)) == state.Day) return false;
            state.SetMark(GreetedOn(who), state.Day);
            state.AddMark(MarkOf(who), GreetGain);
            return true;
        }

        public static bool CanGift(JourneyState state, string who) => state.MarkOf(GiftedOn(who)) != state.Day;

        /// <summary>물건 하나를 건넨다. 좋아하는 것이면 크게 는다. 는 만큼을 돌려준다.</summary>
        public static int Gift(JourneyState state, Passerby person, Goods goods)
        {
            if (!CanGift(state, person.BondName)) throw new InvalidOperationException("오늘은 이미 선물했다.");
            state.Spend(goods, 1);
            state.SetMark(GiftedOn(person.BondName), state.Day);
            int gain = Likes(person, goods) ? FavoriteGain : GiftGain;
            state.AddMark(MarkOf(person.BondName), gain);
            return gain;
        }

        public static bool Likes(Passerby person, Goods goods)
        {
            foreach (string liked in person.Likes) if (liked == goods.Name) return true;
            return false;
        }

        /// <summary>아직 안 들려준 속말 가운데 지금 사이에서 할 수 있는 첫 마디. 없으면 null.</summary>
        public static Secret Confide(JourneyState state, Passerby person)
        {
            int level = Level(state, person.BondName);
            for (int i = 0; i < person.Secrets.Count; i++)
            {
                Secret secret = person.Secrets[i];
                if (secret.Level > level || !secret.When.IsMet(state) || state.MarkOf(Told(person.BondName, i)) != 0) continue;
                state.SetMark(Told(person.BondName, i), 1);
                if (secret.Mark.Length > 0) state.SetMark(secret.Mark, 1);
                return secret;
            }
            return null;
        }

        internal static List<Secret> ReadSecrets(TextBlock b)
        {
            var secrets = new List<Secret>();
            foreach (string line in b.GetAll("속말"))
            {
                (StoryCondition when, string rest) = StoryCondition.Split(line);
                string[] parts = rest.Split('/');
                int level = Array.IndexOf(Names, parts[0].Trim());
                if (level < 0 || parts.Length < 2) throw new FormatException(b.Name + ": 속말은 '[조건] 안면|벗|지기 / 말 / 깃발' 이다 — " + line);
                secrets.Add(new Secret { When = when, Level = level, Text = parts[1].Trim(), Mark = parts.Length > 2 ? parts[2].Trim() : "" });
            }
            return secrets;
        }
    }
}
