using System;
using System.Collections.Generic;

namespace Jianghu.Core.Martial
{
    /// <summary>문파 안에서 무공이 놓인 자리.</summary>
    public enum ArtRank { Free = 0, Entry = 1, Middle = 2, Upper = 3, Ultimate = 4 }

    /// <summary>
    /// 무공의 서열 — 문파마다 어느 무공을 먼저 익혀야 그 위의 무공이 열리는가(2026-12-26 사용자 지시 125).
    /// 화살표 왼쪽을 끝까지 닦아야 오른쪽을 배운다. 쉼표로 이으면 둘 다 닦아야 한다. 이야기가 맨 먼저 쥐여 주는 무공을 맨 아래에 두었다.
    /// <para>강호의 임자 없는 무공과 스스로 지은 무공은 서열 밖이다. 닦았는지는 <c>Journey.Succession</c> 이 본다.</para>
    /// </summary>
    public static class ArtLadder
    {
        private static readonly string[] Lines =
        {
            // 큰 문파 — 초식은 두 갈래로 갈라지고, 비전은 한 갈래의 끝에 있다
            "쾌풍절탈 → 풍정단 → 존풍쾌절", "쾌풍절탈 → 유풍명참 → 급쾌벌탈", "쾌풍양공 → 신음유결", "섬풍쾌보 → 반신풍보", "존풍쾌절, 쾌풍양공 → 이십사수매화검",
            "후뇌격비 → 직뇌타비 → 성뇌후격", "후뇌격비 → 중뇌창 → 유천창군", "명식후결 → 중뇌양공", "응후급보 → 계중명보", "성뇌후격, 중뇌양공 → 역근경",
            "유수참탈 → 유운박탈 → 참천멸월", "유수참탈 → 변현격탈", "유식수공 → 변명양결 → 선음유수", "피현유보 → 역변명보", "참천멸월, 선음유수 → 태극혜검",
            "정화참탈 → 직천참화 → 제화정참", "정화참탈 → 직명벌탈 → 정화단광", "정화양공 → 직명합결", "방정화보 → 반직명보", "제화정참, 정화양공 → 창궁무애검",
            "쾌독척 → 환독타 → 만우쾌사", "쾌독척 → 궤암포독 → 유암격독", "암음독공 → 쾌양독결", "둔암쾌보 → 피급독술", "만우쾌사, 암음독공 → 만천화우",
            "중혈창 → 후냉자혈 → 패혈중창", "중혈창 → 중명벌혈 → 후참혈군", "중냉양공 → 야음혈결", "항중냉보 → 거후혈보", "패혈중창, 중냉양공 → 백조조봉창",
            "궤암척혈 → 환한투독 → 황야환투", "궤암척혈 → 환야절혈 → 절해망혼", "야음환공 → 한양궤결", "둔야환보 → 섬암궤술", "황야환투, 야음환공 → 무영살",
            "중한참경 → 후냉절경 → 마한중참", "중한참경 → 중야격경 → 궤격비전", "중한참경 → 후암타비 → 환야참비", "중한양공 → 후음비결 → 암음환결", "호중한보 → 역후비보 → 섬환야술", "마한중참, 중한양공 → 천마신공",
            "환화격혈 → 궤화박경 → 종환화격", "환화격혈 → 환몽자혈 → 정창혈만", "환화양공 → 휘음궤결", "어환화보 → 반궤경보", "종환화격, 환화양공 → 혈마대수인",

            // 작은 문파와 세력 — 초식 둘과 심법 하나를 다 닦으면 절대비기가 보인다
            "정풍창 → 정탈창", "정탈창, 신풍양공 → 태을무극창",
            "쾌자탈 → 창천낙월", "창천낙월, 양명정공 → 사일검법",
            "중화참 → 후탈벌", "후탈벌, 화중양공 → 오호단문도",
            "궤독벌 → 환혈참", "환혈참, 암음혈공 → 흑호투심도",
            "변혈투 → 유독척", "유독척, 음수유공 → 장강삼첩랑",
            "야궤타 → 환비격", "환비격, 암음궤공 → 시왕독조",
            "암중자 → 중경창", "중경창, 한음중공 → 일점홍",
            "명정자탈 → 절지낙월", "절지낙월, 광양직공 → 만류귀종",
            "궤야척혈 → 환벌혈군", "환벌혈군, 한음궤공 → 수라파천도",
            "중냉참경 → 후명격경", "후명격경, 냉음중공 → 건곤일척",
        };

        private static readonly Dictionary<string, List<string>> Needs = new Dictionary<string, List<string>>();
        private static readonly string[] Nothing = new string[0];

        public static readonly IReadOnlyList<string> RankNames = new[] { "강호무학", "입문무공", "정통무공", "상승무공", "절대비기" };

        static ArtLadder()
        {
            foreach (string line in Lines)
            {
                string[] steps = line.Split('→');
                for (int i = 1; i < steps.Length; i++)
                {
                    string name = steps[i].Trim();
                    if (!Needs.TryGetValue(name, out List<string> needs)) Needs.Add(name, needs = new List<string>());
                    foreach (string each in steps[i - 1].Split(',')) if (!needs.Contains(each.Trim())) needs.Add(each.Trim());
                }
            }
        }

        /// <summary>표에 적힌 모든 이름. 시험이 틀린 글자를 찾는다.</summary>
        public static IEnumerable<string> Names
        {
            get
            {
                foreach (string line in Lines) foreach (string each in line.Split('→', ',')) yield return each.Trim();
            }
        }

        /// <summary>먼저 끝까지 닦아야 하는 무공들. 바로 아래 것만 준다.</summary>
        public static IReadOnlyList<string> NeedsOf(MartialArt art) => Needs.TryGetValue(art.Name, out List<string> needs) ? needs : (IReadOnlyList<string>)Nothing;

        public static ArtRank RankOf(MartialArt art) =>
            art.IsWandererArt ? ArtRank.Free : art.Secret != null ? ArtRank.Ultimate : (ArtRank)Math.Min((int)ArtRank.Upper, 1 + DepthOf(art.Name));

        public static string NameOf(MartialArt art) => RankNames[(int)RankOf(art)];

        /// <summary>맨 아래에서 몇 걸음 위인가.</summary>
        public static int DepthOf(string name)
        {
            if (!Needs.TryGetValue(name, out List<string> needs)) return 0;
            int deepest = 0;
            foreach (string each in needs) deepest = Math.Max(deepest, DepthOf(each));
            return deepest + 1;
        }

        /// <summary>한 문파의 무공 전부. 절대비기까지 든다.</summary>
        public static List<MartialArt> Of(string school)
        {
            var arts = new List<MartialArt>();
            foreach (MartialArt art in MartialArtCatalog.All) if (art.School == school && !art.IsWandererArt) arts.Add(art);
            MartialArt secret = SecretArts.OfSchool(school);          // 비기는 카탈로그 밖에 따로 있다
            if (secret != null) arts.Add(secret);
            return arts;
        }
    }
}
