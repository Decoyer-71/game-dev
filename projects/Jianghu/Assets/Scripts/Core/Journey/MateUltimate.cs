using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 동료가 제 문파의 절대비기를 익히는 길(2026-12-26 사용자 지시 — 처음부터 갖지 않고, 수련한 뒤에 배운다). 익히면 제 절초(<see cref="Companion.Secret"/>)도 그때 열린다.
    ///
    /// 연무장이 있는 문파의 사람은 그곳에서 전수받는다(<see cref="Sect"/>). 연무장이 없는 문파의 사람은 같은 서열을 다 닦고 나와 지기가 되면 스스로 깨친다.
    /// 처음부터 비기와 절초를 쥐여 주던 때의 저장은 몸에 <see cref="Trainee"/> 표시가 없다 — 그 사람에게서는 아무것도 거두지 않는다.
    /// </summary>
    public static class MateUltimate
    {
        /// <summary>혼자 깨치는 데 드는 심득. 연무장의 비기와 같다.</summary>
        public const int Lore = 30;

        /// <summary>혼자 깨치려면 이르러야 하는 사이 — 지기.</summary>
        private const int BondLevel = 3;

        /// <summary>비기를 나중에 배우는 몸이라는 표시.</summary>
        private const string Trainee = "비기수련";

        /// <summary>조건 하나와 그것을 채웠는가.</summary>
        public readonly struct Step
        {
            public readonly string Name, State;
            public readonly bool Done;
            public Step(string name, string state, bool done) { Name = name; State = state; Done = done; }
        }

        internal static void Begin(JourneyState body) => body.SetMark(Trainee, 1);

        /// <summary>그 사람의 문파가 가진 절대비기.</summary>
        public static MartialArt Of(Companion who) => SecretArts.OfSchool(who.School);

        public static bool Knows(Companion who, JourneyState body) => body.Find(Of(who).Name) != null;

        /// <summary>제 절초를 쓸 수 있는가.</summary>
        public static bool IsOpen(Companion who, JourneyState body) => Knows(who, body) || body.MarkOf(Trainee) == 0;

        /// <summary>비기를 전수받을 연무장. 없으면 null — 스스로 깨친다.</summary>
        public static Sect HallOf(StoryLibrary library, Companion who)
        {
            foreach (Sect sect in library.Sects) if (sect.Name == who.School) return sect;
            return null;
        }

        /// <summary>비기까지 남은 길. 아래 무공 · 공적이나 사이 · 심득의 차례다.</summary>
        public static List<Step> Steps(StoryLibrary library, JourneyState state, Companion who)
        {
            JourneyState body = who.BodyIn(state);
            MartialArt art = Of(who);
            var steps = new List<Step>();
            foreach (string each in ArtLadder.NeedsOf(art))
            {
                int goal = Succession.GoalOf(body, StoryLibrary.FindArt(each));
                steps.Add(new Step(each + " " + goal + "성", body.Find(each) is LearnedArt known ? known.Stage + "성" : "미습득", Succession.IsDone(body, each)));
            }
            int cost = LoreOf(library, body, who);
            if (HallOf(library, who) is Sect hall)
            {
                int need = hall.NeedOf(state, body, LessonOf(hall)), have = hall.MeritOf(state);
                steps.Add(new Step(hall.Name + " 공적 " + need, have.ToString(), have >= need));
            }
            else steps.Add(new Step("나와 " + Bond.Names[BondLevel], Bond.NameOf(state, who.Name), Bond.Level(state, who.Name) >= BondLevel));
            steps.Add(new Step("심득 " + cost, body.Lore.ToString(), body.Lore >= cost));
            return steps;
        }

        public static int LoreOf(StoryLibrary library, JourneyState body, Companion who) =>
            HallOf(library, who) is Sect hall ? hall.LoreOf(body, LessonOf(hall)) : body.LoreFor(Of(who), Lore);

        /// <summary>지금 스스로 깨칠 수 있는가. 연무장이 있는 문파의 비기는 여기서 열리지 않는다.</summary>
        public static bool CanAwaken(StoryLibrary library, JourneyState state, Companion who)
        {
            JourneyState body = who.BodyIn(state);
            return HallOf(library, who) == null && !Knows(who, body) && Affinity.CanLearn(body, Of(who)) && Steps(library, state, who).TrueForAll(step => step.Done);
        }

        public static LearnedArt Awaken(StoryLibrary library, JourneyState state, Companion who)
        {
            if (!CanAwaken(library, state, who)) throw new InvalidOperationException("아직 깨칠 수 없는 비기다: " + who.Name);
            JourneyState body = who.BodyIn(state);
            body.EarnLore(-LoreOf(library, body, who));
            return body.Learn(Of(who));
        }

        private static SectArt LessonOf(Sect hall)
        {
            foreach (SectArt lesson in hall.Arts) if (lesson.Ultimate) return lesson;
            throw new InvalidOperationException("비기가 없는 연무장이다: " + hall.Name);
        }
    }
}
