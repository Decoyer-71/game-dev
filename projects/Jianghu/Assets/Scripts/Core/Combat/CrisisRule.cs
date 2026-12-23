using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Combat
{
    /// <summary>적의 살초(殺招)에 맞서 고르는 답.</summary>
    public enum CrisisAnswer
    {
        /// <summary>막기 — 내공으로 버틴다. 잘 막으면 상대의 자세가 무너진다.</summary>
        Block = 0,

        /// <summary>피하기 — 경공으로 비킨다. 잘 피하면 기세가 크게 오른다.</summary>
        Dodge = 1,

        /// <summary>맞받아치기 — 공격으로 끊는다. 잘 끊으면 크게 되갚는다.</summary>
        Clash = 2,
    }

    /// <summary>답이 얼마나 맞았는가.</summary>
    public enum CrisisGrade { Good = 0, Fair = 1, Bad = 2 }

    /// <summary>
    /// 살초를 읽는 규칙 — **무공의 형(形)이 답을 정한다.**
    ///
    /// 무공 이름에 형태 글자(중·쾌·환·정·유 …)가 그대로 들어 있으므로, 이름을 읽을 줄 아는
    /// 플레이어는 화면의 묘사 없이도 답을 안다. 무공을 모으며 익힌 지식이 전투 실력이 된다.
    /// </summary>
    public static class CrisisRule
    {
        /// <summary>형 하나의 성질. 형을 더하려면 <see cref="Table"/> 에 한 줄만 넣는다.</summary>
        private readonly struct FormRead
        {
            public readonly CrisisAnswer Good;
            public readonly CrisisAnswer Bad;
            public readonly string Tell;
            public readonly string Why;

            public FormRead(CrisisAnswer good, CrisisAnswer bad, string tell, string why)
            {
                Why = why;
                Good = good;
                Bad = bad;
                Tell = tell;
            }
        }

        /// <summary>열쇠는 형태소의 뜻(<see cref="Morpheme.Meaning"/>)이다. 중(重)과 후(厚)는 같은 "무거움" 이다.</summary>
        private static readonly Dictionary<string, FormRead> Table = new Dictionary<string, FormRead>
        {
            { "무거움", new FormRead(CrisisAnswer.Dodge, CrisisAnswer.Block, "기세가 천 근처럼 가라앉는다. 느리지만, 받으면 부러진다.", "무거운 초식은 힘으로 받을수록 손해다.") },
            { "빠름", new FormRead(CrisisAnswer.Block, CrisisAnswer.Dodge, "움직임이 보이지 않는다. 비킬 틈은 이미 지났다.", "빠른 초식은 피하기 전에 닿는다.") },
            { "기만", new FormRead(CrisisAnswer.Clash, CrisisAnswer.Block, "어깨는 왼쪽으로 흐르는데 눈은 오른쪽을 본다.", "속이는 초식은 끝까지 볼수록 말려든다.") },
            { "정직", new FormRead(CrisisAnswer.Dodge, CrisisAnswer.Clash, "군더더기 없이 정면으로 온다. 힘이 한 점에 실렸다.", "곧은 초식은 비키면 허공을 친다.") },
            { "변화", new FormRead(CrisisAnswer.Clash, CrisisAnswer.Dodge, "초식의 끝이 물처럼 휘어 따라온다.", "휘어 따라오는 초식은 먼저 끊어야 한다.") },
        };

        private const string UnknownTell = "살기가 한 점으로 모인다. 읽히지 않는다.";

        /// <summary>형이 없는 무공(상성 무공)은 읽을 단서가 없어 어떤 답도 <see cref="CrisisGrade.Fair"/> 다.</summary>
        public static CrisisGrade Grade(MartialArt art, CrisisAnswer answer)
        {
            FormRead read;
            if (!TryRead(art, out read)) return CrisisGrade.Fair;
            if (answer == read.Good) return CrisisGrade.Good;
            return answer == read.Bad ? CrisisGrade.Bad : CrisisGrade.Fair;
        }

        /// <summary>살초 직전에 보이는 기색. 형을 이름 대신 묘사로 알려 준다.</summary>
        public static string TellOf(MartialArt art)
        {
            FormRead read;
            return TryRead(art, out read) ? read.Tell : UnknownTell;
        }

        /// <summary>왜 그 답이 맞는가. 읽을 글자가 없으면 빈 문자열.</summary>
        public static string WhyOf(MartialArt art) => TryRead(art, out FormRead read) ? read.Why : "";

        /// <summary>이 답이 잘 듣는 형(形)들 — "무거움 · 정직". 화면이 답 단추에 적는다.</summary>
        public static string StrongAgainst(CrisisAnswer answer)
        {
            var forms = new List<string>();
            foreach (KeyValuePair<string, FormRead> each in Table) if (each.Value.Good == answer) forms.Add(each.Key);
            return string.Join(" · ", forms);
        }

        /// <summary>이 살초를 읽는 열쇠가 되는 글자. 읽을 글자가 없으면 null.</summary>
        public static Morpheme FormOf(MartialArt art)
        {
            if (art == null || !art.IsMorphemeDerived) return null;

            IReadOnlyList<Morpheme> body = MartialArtFactory.Decompose(art).Body;
            for (int i = 0; i < body.Count; i++)
            {
                if (body[i].Category == MorphemeCategory.Form && Table.ContainsKey(body[i].Meaning)) return body[i];
            }
            return null;
        }

        /// <summary>이 살초에 가장 좋은 답. 읽을 글자가 없으면 null.</summary>
        public static CrisisAnswer? BestAnswer(MartialArt art)
        {
            FormRead read;
            return TryRead(art, out read) ? read.Good : (CrisisAnswer?)null;
        }

        private static bool TryRead(MartialArt art, out FormRead read)
        {
            Morpheme form = FormOf(art);
            read = form == null ? default : Table[form.Meaning];
            return form != null;
        }
    }
}
