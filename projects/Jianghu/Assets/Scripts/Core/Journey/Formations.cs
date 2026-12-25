using System;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 함께 서면 켜지는 세트 하나 — <c>Story/sets.txt</c> 의 한 줄이다.
    /// <code>세트: 이름 / 원정 앞, 하연 뒤 / 대신 서기 / 까닭</code>
    /// 사람 자리에는 동료의 이름, 주인공의 이름, 또는 결(정 · 사 · 마)을 적는다. 뒤에 앞 · 뒤를 붙이면 그 줄에 서야 켜진다.
    /// </summary>
    public sealed class FormationSet
    {
        /// <summary>세트의 한 자리.</summary>
        public sealed class Seat
        {
            /// <summary>이름이나 결. 파일에 적힌 그대로다.</summary>
            public string Who { get; internal set; }

            /// <summary>null 이면 어느 줄이든 좋다.</summary>
            public BattleRow? Row { get; internal set; }

            /// <summary>이름이 아니라 결로 적힌 자리면 그 결.</summary>
            public Alignment? Side { get; internal set; }
        }

        public string Name { get; private set; }
        public SetRule Rule { get; private set; }

        /// <summary>왜 이 사람들인가.</summary>
        public string Why { get; private set; }
        public IReadOnlyList<Seat> Seats { get; private set; }

        /// <summary>쉬운 말로 적은 효과.</summary>
        public string About => FormationRule.AboutOf(Rule, Seats[0].Who);

        internal static FormationSet Read(string line)
        {
            string[] parts = line.Split('/');
            if (parts.Length != 4) throw new FormatException("세트는 '이름 / 사람 앞, 사람 뒤 / 규칙 / 까닭' 이다 — " + line);
            string name = parts[0].Trim();
            var seats = new List<Seat>();
            foreach (string each in TextBlock.SplitList(parts[1]))
            {
                BattleRow? row = each.EndsWith(" 앞", StringComparison.Ordinal) ? BattleRow.Front : each.EndsWith(" 뒤", StringComparison.Ordinal) ? BattleRow.Rear : (BattleRow?)null;
                string who = row == null ? each : each.Substring(0, each.Length - 2).Trim();
                seats.Add(new Seat { Who = who, Row = row, Side = who == "정" ? Alignment.Orthodox : who == "사" ? Alignment.Unorthodox : who == "마" ? Alignment.Demonic : (Alignment?)null });
            }
            if (seats.Count < 2 || seats.Count > Companion.MaxParty + 1) throw new FormatException(name + ": 세트는 둘이나 셋이 선다 — " + line);
            SetRule rule = FormationRule.ParseSet(parts[2].Trim()) ?? throw new FormatException(name + ": 없는 규칙이다 — " + parts[2]);
            if (rule == SetRule.Relief && (seats.Count != 2 || seats[0].Row != BattleRow.Front || seats[1].Row != BattleRow.Rear))
                throw new FormatException(name + ": 자리바꿈은 앞사람과 뒷사람 둘의 세트다 — " + line);
            return new FormationSet { Name = name, Seats = seats, Rule = rule, Why = parts[3].Trim() };
        }
    }

    /// <summary>편성 — 누가 어느 줄에 서고 어떤 세트가 켜지는가. 고른 줄은 강호의 기억에 남아 저장된다.</summary>
    public static class Formations
    {
        private const string HeroKey = "나";

        internal static string RowMark(string who) => "줄:" + who;

        // 0 은 고른 적 없음 — 옛 저장이 그렇다. 그때는 그 사람의 처음 줄에 선다.
        private static BattleRow RowIn(JourneyState state, string who, BattleRow first)
        {
            int mark = state.MarkOf(RowMark(who));
            return mark == 0 ? first : mark == 2 ? BattleRow.Rear : BattleRow.Front;
        }

        public static BattleRow HeroRow(JourneyState state) => RowIn(state, HeroKey, BattleRow.Front);
        public static BattleRow RowOf(JourneyState state, Companion who) => RowIn(state, who.Name, who.Row);

        /// <param name="who">null 이면 나.</param>
        public static void Place(JourneyState state, Companion who, BattleRow row) => state.SetMark(RowMark(who?.Name ?? HeroKey), row == BattleRow.Rear ? 2 : 1);

        /// <summary>지금 나설 사람들과 줄로 짠 편성. 함께 나설 사람이 없으면 null 이고, 그때 싸움은 예전 그대로다.</summary>
        public static Formation Of(StoryLibrary library, JourneyState state)
        {
            List<Companion> party = library.Party(state);
            return party.Count == 0 ? null : new Formation(HeroRow(state), Lit(library, state, party));
        }

        /// <summary>켜진 세트들.</summary>
        public static List<LitSet> Lit(StoryLibrary library, JourneyState state, IReadOnlyList<Companion> party)
        {
            var lit = new List<LitSet>();
            foreach (FormationSet set in library.Sets)
            {
                int[] members = Seat(library, state, party, set, true, 0);
                if (members != null) lit.Add(new LitSet(set.Name, set.Rule, members));
            }
            return lit;
        }

        /// <summary>조금만 고치면 켜질 세트.</summary>
        public readonly struct Hint
        {
            public readonly FormationSet Set;

            /// <summary>이 사람만 데려오면 된다. null 이면 사람은 다 있고 줄만 어긋났다.</summary>
            public readonly Companion Missing;

            /// <summary>세트에 드는 사람들과 서야 할 줄. null 은 나다. 줄을 가리지 않는 자리는 지금 선 줄이다.</summary>
            public readonly IReadOnlyList<(Companion who, BattleRow row)> Posts;

            internal Hint(FormationSet set, Companion missing, IReadOnlyList<(Companion, BattleRow)> posts) { Set = set; Missing = missing; Posts = posts; }
        }

        /// <summary>줄만 바꾸거나, 쉬고 있는 한 사람만 데려오면 켜질 세트들. 곁에 없는 사람은 알려 주지 않는다.</summary>
        public static List<Hint> Near(StoryLibrary library, JourneyState state, IReadOnlyList<Companion> party)
        {
            var near = new List<Hint>();
            foreach (FormationSet set in library.Sets)
            {
                if (Seat(library, state, party, set, true, 0) != null) continue;
                if (Seat(library, state, party, set, false, 0) is int[] here) { near.Add(new Hint(set, null, PostsOf(state, party, set, here))); continue; }
                foreach (Companion each in library.Following(state))
                {
                    if (Contains(party, each)) continue;
                    var more = new List<Companion>(party) { each };
                    int[] members = Seat(library, state, more, set, false, 0);
                    if (members == null || Array.IndexOf(members, more.Count) < 0) continue;
                    if (Bodies(members) > Companion.MaxParty) continue;
                    near.Add(new Hint(set, each, PostsOf(state, more, set, members)));
                    break;
                }
            }
            return near;
        }

        private static List<(Companion, BattleRow)> PostsOf(JourneyState state, IReadOnlyList<Companion> party, FormationSet set, int[] members)
        {
            var posts = new List<(Companion, BattleRow)>();
            for (int i = 0; i < members.Length; i++)
            {
                Companion who = members[i] == 0 ? null : party[members[i] - 1];
                posts.Add((who, set.Seats[i].Row ?? (who == null ? HeroRow(state) : RowOf(state, who))));
            }
            return posts;
        }

        /// <summary>알려 준 대로 선다. 자리가 모자라면 이 세트에 들지 않는 사람이 비켜 준다.</summary>
        public static void Follow(StoryLibrary library, JourneyState state, Hint hint)
        {
            if (hint.Missing != null)
            {
                List<Companion> party = library.Party(state);
                if (party.Count >= Companion.MaxParty)
                    foreach (Companion each in party)
                    {
                        bool needed = false;
                        foreach ((Companion who, _) in hint.Posts) needed |= who == each;
                        if (needed) continue;
                        library.TogglePick(state, each);
                        break;
                    }
                library.TogglePick(state, hint.Missing);
            }
            foreach ((Companion who, BattleRow row) in hint.Posts) Place(state, who, row);
        }

        private static int Bodies(int[] members)
        {
            int allies = 0;
            foreach (int member in members) if (member > 0) allies++;
            return allies;
        }

        private static bool Contains(IReadOnlyList<Companion> party, Companion who)
        {
            foreach (Companion each in party) if (each == who) return true;
            return false;
        }

        /// <summary>자리마다 다른 사람을 앉혀 본다. 다 앉으면 그 번호들(0 이 나, 그 뒤가 동료), 아니면 null.</summary>
        private static int[] Seat(StoryLibrary library, JourneyState state, IReadOnlyList<Companion> party, FormationSet set, bool rows, int from, int[] taken = null)
        {
            taken = taken ?? new int[set.Seats.Count];
            if (from == set.Seats.Count) return (int[])taken.Clone();
            FormationSet.Seat seat = set.Seats[from];
            for (int who = 0; who <= party.Count; who++)
            {
                if (Array.IndexOf(taken, who, 0, from) >= 0 || !Fits(library, state, who == 0 ? null : party[who - 1], seat)) continue;
                if (rows && seat.Row != null && seat.Row != (who == 0 ? HeroRow(state) : RowOf(state, party[who - 1]))) continue;
                taken[from] = who;
                int[] all = Seat(library, state, party, set, rows, from + 1, taken);
                if (all != null) return all;
            }
            return null;
        }

        private static bool Fits(StoryLibrary library, JourneyState state, Companion who, FormationSet.Seat seat)
        {
            if (seat.Side != null) return seat.Side == (who == null ? state.Alignment : Affinity.SideOf(who.School));
            return who == null ? library.HeroOf(state.Alignment).Name == seat.Who : who.Name == seat.Who;
        }
    }
}
