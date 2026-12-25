using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;

namespace Jianghu.Core.Journey
{
    /// <summary>섞어서 나오는 구결의 갈래. 무공의 세 종류와 같다.</summary>
    public enum BlendKind { Strike = 0, Breath = 1, Step = 2 }

    /// <summary>
    /// 구결 혼합 — 남는 구결 둘을 녹여 다른 구결 하나를 얻는다. 무엇이 나올지는 모르고, 초식 · 내공 · 경공 가운데 하나다.
    /// 구결의 수는 그 글자를 5성까지 익힌 무공의 수다. 여러 무공에 겹친 글자가 곧 남는 글자다.
    /// 남의 구결을 풀어 다시 잇는 일이라 무공을 이해하는 힘(상단전)이 있어야 한다.
    /// </summary>
    public static class Blending
    {
        /// <summary>이만큼 꺼내 쓸 수 있는 상단전이라야 섞을 수 있다.</summary>
        public const int UpperNeeded = 25;

        /// <summary>한 번 섞는 데 드는 날.</summary>
        public const int Days = 1;

        private const string CountMark = "구결:", TimesMark = "구결_혼합";

        private static readonly MorphemeCategory[][] Pools =
        {
            new[] { MorphemeCategory.AttackMethod, MorphemeCategory.Form, MorphemeCategory.Status, MorphemeCategory.Negation, MorphemeCategory.Tag, MorphemeCategory.Scope },
            new[] { MorphemeCategory.Internal, MorphemeCategory.Element },
            new[] { MorphemeCategory.Defense, MorphemeCategory.Modifier },
        };

        public static bool IsOpen(JourneyState state) => state.ReleasedOf(Dantian.Upper) >= UpperNeeded;

        /// <summary>그 구결을 몇이나 지녔는가. 스스로 지은 무공은 있던 글자를 이은 것이라 세지 않는다.</summary>
        public static int CountOf(JourneyState state, Morpheme letter)
        {
            int count = state.MarkOf(CountMark + letter.Korean);
            foreach (LearnedArt art in state.Arts)
            {
                if (art.Stage < Invention.InsightStage || Invention.IsOwn(art.Art)) continue;
                foreach (Morpheme each in Invention.LettersOf(art.Art)) if (each == letter) count++;
            }
            return Math.Max(0, count);
        }

        /// <summary>이 글자는 어느 종류의 무공에 쓰이는 갈래인가. 한 사람이 평생을 바친 글자는 섞여 나오지 않으므로 null 이다.</summary>
        public static BlendKind? KindOf(Morpheme letter)
        {
            for (int i = 0; i < Pools.Length; i++) if (Array.IndexOf(Pools[i], letter.Category) >= 0) return (BlendKind)i;
            return null;
        }

        /// <summary>섞을 수 없으면 까닭을, 있으면 null 을 준다.</summary>
        public static string WhyNot(JourneyState state, Morpheme a, Morpheme b)
        {
            if (!IsOpen(state)) return "상단전 부족. 지금 " + state.ReleasedOf(Dantian.Upper) + ", 필요 " + UpperNeeded;
            if (KindOf(a) == null || KindOf(b) == null) return "섞을 수 없는 구결";
            return CountOf(state, a) < (a == b ? 2 : 1) || CountOf(state, b) < 1 ? "구결 부족" : null;
        }

        /// <summary>
        /// 섞는다. 둘은 하나씩 줄고 새 구결 하나가 는다. 넣은 글자가 도로 나오지 않고, 아직 모르는 글자가 남아 있으면 그 가운데서 나온다.
        /// 같은 여정의 몇 번째 혼합인지로 정해지므로 저장을 되돌려 다시 굴릴 수 없다.
        /// </summary>
        public static Morpheme Blend(JourneyState state, Morpheme a, Morpheme b)
        {
            string problem = WhyNot(state, a, b);
            if (problem != null) throw new InvalidOperationException(problem);
            int times = state.MarkOf(TimesMark);
            var rng = new XorShiftRandom(unchecked(state.Seed * 2246822519u + (uint)times * 3266489917u + (uint)a.Korean * 31u + b.Korean) | 1u);
            rng.NextUInt();

            var pool = Results((BlendKind)rng.Range(0, Pools.Length), a, b);
            List<Morpheme> fresh = pool.FindAll(each => CountOf(state, each) == 0);
            if (fresh.Count > 0) pool = fresh;
            Morpheme made = pool[rng.Range(0, pool.Count)];

            state.AddMark(TimesMark, 1);
            state.AddMark(CountMark + a.Korean, -1);
            state.AddMark(CountMark + b.Korean, -1);
            state.AddMark(CountMark + made.Korean, 1);
            state.PassDays(Days);
            return made;
        }

        private static List<Morpheme> Results(BlendKind kind, Morpheme a, Morpheme b)
        {
            var pool = new List<Morpheme>();
            foreach (MorphemeCategory category in Pools[(int)kind])
                foreach (Morpheme each in MorphemeDictionary.ByCategory(category)) if (each != a && each != b) pool.Add(each);
            return pool;
        }

        /// <summary>섞어서 얻었고 아직 남아 있는 글자들. 무공에서 오지 않은 글자도 아는 글자다.</summary>
        internal static void AddBlended(JourneyState state, List<Morpheme> known)
        {
            foreach (KeyValuePair<string, int> mark in state.Marks)
                if (mark.Value > 0 && mark.Key.Length == CountMark.Length + 1 && mark.Key.StartsWith(CountMark, StringComparison.Ordinal)
                    && MorphemeDictionary.TryGet(mark.Key[CountMark.Length], out Morpheme letter) && !known.Contains(letter)) known.Add(letter);
        }
    }
}
