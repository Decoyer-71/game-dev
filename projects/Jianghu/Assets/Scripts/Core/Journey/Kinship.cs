using System;
using System.Collections.Generic;
using Jianghu.Core.Combat;

namespace Jianghu.Core.Journey
{
    /// <summary>지기를 넘어선 사이의 이름. 합공의 특전은 똑같고, 의형제와 정인에게는 저마다의 규칙이 하나 더 있다(2026-12-26 사용자 지시).</summary>
    public enum KinKind { Friend = 0, Sworn = 1, Beloved = 2 }

    /// <summary>
    /// 동료가 된 뒤의 사이(2026-12-26 사용자 지시 173). 지기 다음에 세 단계가 더 있다 — 맺음 · 합격 · 한마음.
    /// 새 수치는 없다. 거리에서 쌓던 인연(<see cref="Bond"/>)이 계속 쌓이고, 문턱을 넘은 사람은 고을에서 찾아와 이야기를 꺼낸다(<c>Story/ch60.txt</c>).
    /// 단계는 그 이야기의 명령(<c>> 맺음 하연 / 의형제</c> · <c>> 깊어짐 하연</c>)이 올린다. <c>사이:하연>=2</c> · <c>의형제:하연</c> · <c>정인:하연</c> 으로 조건을 걸 수 있다.
    /// </summary>
    public static class Kinship
    {
        public static readonly string[] Steps = { "지기", "맺음", "합격", "한마음" };

        /// <summary>그 단계의 이야기가 찾아오는 인연. 맨 앞은 지기의 문턱이다.</summary>
        private static readonly int[] Needs = { 12, 20, 30, 42 };

        /// <summary>합격기가 열리는 단계와, 기세가 덜 차도 합공할 수 있는 단계.</summary>
        public const int DuoStep = 2, EarlyStep = 3;

        /// <summary>이야기가 한꺼번에 몰려오지 않게 두는 날수. 누가 찾아왔든 함께 센다.</summary>
        private const int DaysApart = 2;

        public static readonly string[] Kinds = { "지기", "의형제", "정인" };

        /// <summary>정인이 있다는 기억. 한 사람뿐이다.</summary>
        public const string BelovedMark = "정인";

        private const string CameOn = "사이날";

        public static string StepMark(string who) => "사이:" + who;
        public static string KindMark(string who, KinKind kind) => Kinds[(int)kind] + ":" + who;

        public static int StepOf(JourneyState state, string who) => state.MarkOf(StepMark(who));

        public static KinKind KindOf(JourneyState state, string who) =>
            state.MarkOf(KindMark(who, KinKind.Beloved)) != 0 ? KinKind.Beloved : state.MarkOf(KindMark(who, KinKind.Sworn)) != 0 ? KinKind.Sworn : KinKind.Friend;

        /// <summary>화면에 적는 사이 — '의형제 · 합격'. 아직 맺지 않았으면 초면부터 지기까지의 이름 그대로다.</summary>
        public static string NameOf(JourneyState state, string who)
        {
            int step = StepOf(state, who);
            return step == 0 ? Bond.NameOf(state, who) : Kinds[(int)KindOf(state, who)] + " · " + Steps[step];
        }

        /// <summary>다음 단계의 문턱. 끝까지 왔으면 0.</summary>
        public static int NextNeed(JourneyState state, string who) => StepOf(state, who) + 1 < Needs.Length ? Needs[StepOf(state, who) + 1] : 0;

        /// <summary>그 단계가 주는 것. 화면의 말.</summary>
        public static string PerkOf(int step, Companion mate)
        {
            switch (step)
            {
                case 0: return "합공 위력 증가";
                case 1: return "합공 위력 추가 증가";
                case DuoStep: return "합격기 「" + mate.Duo.Name + "」";
                case EarlyStep: return "기세가 덜 차도 합공 가능";
                default: return "";
            }
        }

        /// <summary>사이의 이름이 싸움에 더하는 규칙. 벗은 없다.</summary>
        public static TieRule TieOf(KinKind kind) => kind == KinKind.Sworn ? TieRule.Relay : kind == KinKind.Beloved ? TieRule.Guard : TieRule.None;

        /// <summary>이번 단계의 문턱에서 다음 문턱까지 얼마나 왔나(0~1). 끝까지 왔으면 1.</summary>
        public static float Progress(JourneyState state, string who)
        {
            int from = Needs[StepOf(state, who)], to = NextNeed(state, who), at = Bond.Points(state, who);
            return to == 0 ? 1f : at < Needs[0] ? Math.Max(0, at) / (float)Needs[0] : Math.Min(1f, (at - from) / (float)(to - from));
        }

        /// <summary>다음 이야기가 언제 찾아오나. 화면의 말.</summary>
        /// <param name="beside">지금 곁을 걷는가. 쉬는 사람은 찾아오지 않는다.</param>
        public static string WaitingOf(JourneyState state, string who, bool beside)
        {
            int need = NextNeed(state, who), at = Bond.Points(state, who);
            if (need == 0) return "끝까지 맺은 사이";
            if (at < Needs[0]) return "지기까지 인연 " + (Needs[0] - at);
            if (at < need) return Steps[StepOf(state, who) + 1] + "까지 인연 " + (need - at);
            return !beside ? "함께 나서면 이야기" : IsDue(state, who) ? "고을에 들면 이야기" : "며칠 뒤 이야기";
        }

        // ─────────────── 자라는 길 ───────────────

        /// <summary>함께 겪으면 느는 일. 저마다 하루 한 번이다.</summary>
        public const string Fought = "싸운날:", Slept = "쉰날:";

        /// <summary>함께 겪었다. 오늘 처음이면 인연이 하나 는다.</summary>
        public static bool Share(JourneyState state, string who, string what)
        {
            if (Bond.IsWary(state, who) || state.MarkOf(what + who) == state.Day) return false;
            state.SetMark(what + who, state.Day);
            state.AddMark(Bond.MarkOf(who), 1);
            return true;
        }

        // ─────────────── 단계 ───────────────

        /// <summary>사이를 정한다. 정인은 한 사람뿐이고, 그 길이 있는 사람과 주인공만이다. 아니면 벗으로 남는다. 정해진 사이를 돌려준다.</summary>
        public static KinKind Tie(JourneyState state, Companion mate, KinKind kind)
        {
            KinKind was = KindOf(state, mate.Name);
            if (kind == KinKind.Beloved && was != kind && (state.MarkOf(BelovedMark) != 0 || !mate.CanLove(state))) kind = KinKind.Friend;
            if (was == KinKind.Beloved && kind != was) state.SetMark(BelovedMark, 0);
            foreach (KinKind each in new[] { KinKind.Sworn, KinKind.Beloved }) state.SetMark(KindMark(mate.Name, each), each == kind ? 1 : 0);
            if (kind == KinKind.Beloved) state.SetMark(BelovedMark, 1);
            if (StepOf(state, mate.Name) == 0) Rise(state, mate);
            return kind;
        }

        internal static int Rise(JourneyState state, Companion mate)
        {
            int step = Math.Min(StepOf(state, mate.Name) + 1, Steps.Length - 1);
            state.SetMark(StepMark(mate.Name), step);
            state.SetMark(CameOn, state.Day);
            return step;
        }

        /// <summary>오늘 이야기를 꺼낼 만한가 — 곁을 걷고, 문턱을 넘었고, 앞의 이야기에서 며칠 지났다.</summary>
        public static bool IsDue(JourneyState state, string who)
        {
            int need = NextNeed(state, who), last = state.MarkOf(CameOn);
            return need > 0 && Bond.Points(state, who) >= need && (last == 0 || state.Day - last >= DaysApart);
        }
    }

    // 찾아오는 이야기(Story/ch60.txt). 머리의 '사이: 하연 / 1' 이 누구의 몇째 단계인지다. '사이: 누구나 / 2' 는 제 장면이 없는 사람이 함께 쓴다.
    public sealed partial class StoryLibrary
    {
        private const string Anyone = "누구나", KinWords = "사이말:";

        private static (string who, int step) KinOf(TextBlock b)
        {
            string text = b.Get("사이");
            if (text.Length == 0) return ("", 0);
            string[] parts = text.Split('/');
            if (parts.Length != 2 || !int.TryParse(parts[1], out int step) || step < 1 || step >= Kinship.Steps.Length) throw new FormatException(b.Name + ": 사이는 '하연 / 1' 이다 — " + text);
            return (parts[0].Trim(), step);
        }

        /// <summary>그 사람의 다음 단계 이야기. 끝까지 왔으면 null.</summary>
        public StoryScene KinScene(JourneyState state, Companion mate)
        {
            int step = Kinship.StepOf(state, mate.Name) + 1;
            if (step >= Kinship.Steps.Length) return null;
            StoryScene shared = null;
            foreach (StoryScene scene in sceneOrder)
            {
                if (scene.KinStep != step) continue;
                if (scene.KinWho == mate.Name && scene.Condition.IsMet(state)) return scene;
                if (scene.KinWho == Anyone) shared = scene;
            }
            if (shared == null || !scenes.TryGetValue(KinWords + step, out StoryScene all)) return null;
            foreach (StoryLine line in all.Lines) if (line.Speaker == mate.Name) return Recast(shared, mate, line.Text, shared.Name + ":" + mate.Name);
            return null;
        }

        /// <summary>고을에 있는 동안 찾아온 이야기. 나란히 문턱을 넘었으면 사이가 덜 깊은 사람이 먼저다. 없으면 null.</summary>
        private StoryScene KinVisit(JourneyState state)
        {
            if (places[state.Place].IsRoad) return null;
            Companion first = null;
            foreach (Companion each in Party(state))
                if (Kinship.IsDue(state, each.Name) && (first == null || Kinship.StepOf(state, each.Name) < Kinship.StepOf(state, first.Name))) first = each;
            return first == null ? null : KinScene(state, first);
        }

        /// <summary>함께 묵은 밤. 곁에 있던 사람마다 사이가 는다.</summary>
        private void ShareNight(JourneyState state)
        {
            foreach (Companion each in Party(state)) Kinship.Share(state, each.Name, Kinship.Slept);
        }

        private void CheckKin(HashSet<string> reached, List<string> found)
        {
            var told = new HashSet<string>();
            foreach (StoryScene scene in sceneOrder)
            {
                if (scene.Name.StartsWith(KinWords, StringComparison.Ordinal))
                {
                    reached.Add(scene.Name);
                    foreach (StoryLine line in scene.Lines) told.Add(scene.Name.Substring(KinWords.Length) + line.Speaker);
                }
                if (scene.KinStep == 0) continue;
                reached.Add(scene.Name);
                told.Add(scene.KinStep + scene.KinWho);
                if (scene.KinWho != Anyone && CompanionOf(scene.KinWho) == null) found.Add("[" + scene.Name + "] 동료가 될 수 없는 사람의 사이다 — " + scene.KinWho);
            }
            foreach (Companion each in companions)
                foreach (Protagonist hero in heroes)
                    if (each.Loves(hero.Background) && each.Woman == hero.Woman) found.Add(each.Name + ": 정인은 성별이 서로 다른 사람끼리다 — " + hero.Name);
            foreach (Companion each in companions)
                for (int step = 1; step < Kinship.Steps.Length; step++) if (!told.Contains(step + each.Name)) found.Add(each.Name + ": " + Kinship.Steps[step] + "의 이야기가 없다.");
        }
    }
}
