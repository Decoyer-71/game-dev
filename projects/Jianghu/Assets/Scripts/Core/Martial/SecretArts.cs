using System.Collections.Generic;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Martial
{
    /// <summary>
    /// 절대비기 — 문파마다 하나, 강호가 다 아는 이름. 무공 138종(<see cref="MartialArtCatalog"/>)과 따로 세므로 승률표에는 들지 않는다.
    ///
    /// 이름은 세상이 부르는 대로 두고, 수치는 뒤에 적은 네 글자에서 나온다. 글자의 규칙은 전승무학과 같다(극한경지 한 자까지).
    /// 무엇이 다른지는 <see cref="SecretRule"/> 이 정한다. 배우는 길은 문파의 마지막 시험이다(<c>Story/sects.txt</c> 의 '비기').
    /// </summary>
    public static class SecretArts
    {
        private static readonly List<MartialArt> AllArts = new List<MartialArt>();
        private static readonly Dictionary<string, string> Tales = new Dictionary<string, string>();

        private static readonly Dictionary<string, string> Hanjas = new Dictionary<string, string>();

        public static IReadOnlyList<MartialArt> All => AllArts;

        public static MartialArt ByName(string name)
        {
            foreach (MartialArt art in AllArts) if (art.Name == name) return art;
            return null;
        }

        public static MartialArt OfSchool(string school)
        {
            foreach (MartialArt art in AllArts) if (art.School == school) return art;
            return null;
        }

        /// <summary>세상이 부르는 이름의 한자. 이름과 글자 수가 같다.</summary>
        public static string HanjaOf(MartialArt art) => Hanjas[art.Name];

        /// <summary>강호에 떠도는 한마디.</summary>
        public static string TaleOf(MartialArt art) => Tales[art.Name];

        static SecretArts()
        {
            Add("소림사", "역근경", "易筋經", "성중명양", ArtKind.Internal, Discipline.InnerArt,
                new SecretRule { Words = "쓰러져도 한 번은 일어섬", RisesAt = 40, HealPercent = 50 },
                "힘줄을 새로 짜는 경. 달마가 벽을 보고 앉아 쓴 책이라고 한다.");

            Add("무당파", "태극혜검", "太極慧劍", "제유현참", ArtKind.Attack, Discipline.Sword,
                new SecretRule { Words = "절초 뒤 다음 살초 하나를 흘림", Afterimage = true },
                "느린 원이 빠른 칼을 삼킨다. 시작한 자리에서 끝난다.");

            Add("화산파", "이십사수매화검", "二十四手梅花劍", "황풍쾌참", ArtKind.Attack, Discipline.Sword,
                new SecretRule { Words = "절초 뒤에도 기세 절반이 남음", MomentumKept = 50 },
                "스물네 번 피고 스물네 번 진다. 마지막 꽃잎은 아무도 보지 못했다.");

            Add("남궁세가", "창궁무애검", "蒼穹無涯劍", "제명정참", ArtKind.Attack, Discipline.Sword,
                new SecretRule { Words = "어떤 자세로도 막지 못하는 절초", Through = true, PowerPercent = 115 },
                "하늘에는 끝이 없고, 끝이 없는 것은 막을 수 없다.");

            Add("사천당가", "만천화우", "滿天花雨", "왕독쾌사", ArtKind.Attack, Discipline.Dagger,
                new SecretRule { Words = "절초가 적 모두를 치고 반드시 중독", AllFoes = true, PowerPercent = 80, Afflicts = new[] { StatusEffectKind.Poison } },
                "하늘 가득 꽃비가 내린다. 꽃잎마다 날이 서 있다.");

            Add("종남파", "태을무극창", "太乙無極槍", "존풍정창", ArtKind.Attack, Discipline.Spear,
                new SecretRule { Words = "절초 뒤 기력이 가득 참", RefillsQi = true, PowerPercent = 110 },
                "끝이 없는 데서 시작해 한 점에서 끝난다.");

            Add("점창파", "사일검법", "射日劍法", "존명쾌자", ArtKind.Attack, Discipline.Sword,
                new SecretRule { Words = "맞은 적의 살초 준비가 처음으로 돌아감", Interrupts = true, PowerPercent = 110 },
                "해를 쏘아 떨어뜨렸다는 활에서 나온 검.");

            Add("하북팽가", "오호단문도", "五虎斷門刀", "패화후단", ArtKind.Attack, Discipline.Blade,
                new SecretRule { Words = "절초의 위력이 셋의 하나 더", PowerPercent = 135 },
                "다섯 마리 범이 문을 끊는다. 문은 열리지 않고 부서진다.");

            Add("서량군문", "백조조봉창", "百鳥朝鳳槍", "패명중창", ArtKind.Attack, Discipline.Spear,
                new SecretRule { Words = "체력이 절반 아래인 적에게 절초가 배로 깊음", WornPower = 70 },
                "백 마리 새가 봉황에게 고개를 숙인다. 창끝이 봉황이다.");

            Add("살문", "무영살", "無影殺", "황암쾌참", ArtKind.Attack, Discipline.Sword,
                new SecretRule { Words = "싸움을 기세가 가득 찬 채로 엶", OpensFull = true },
                "그림자가 없다. 그림자가 생길 만큼 머물지 않는다.");

            Add("녹림", "흑호투심도", "黑虎偸心刀", "왕혈환벌", ArtKind.Attack, Discipline.Blade,
                new SecretRule { Words = "절초로 쓰러뜨리면 기세가 다시 가득 참", MomentumOnKill = 100 },
                "검은 범은 심장만 훔친다.");

            Add("장강수로채", "장강삼첩랑", "長江三疊浪", "왕수유벌", ArtKind.Attack, Discipline.Blade,
                new SecretRule { Words = "절초가 적 모두를 덮고 다음 차례를 빼앗음", AllFoes = true, PowerPercent = 80, Stuns = true },
                "첫 물결은 발을, 둘째는 숨을, 셋째는 배를 가져간다.");

            Add("천마신교", "천마신공", "天魔神功", "마중한양", ArtKind.Internal, Discipline.InnerArt,
                new SecretRule { Words = "기세가 두 배로 차고, 절초가 적 모두를 얼어붙게 함", MomentumPercent = 200, Stuns = true },
                "하늘 아래 마(魔)는 하나다. 나머지는 흉내다.");

            Add("혈교", "혈마대수인", "血魔大手印", "마혈환격", ArtKind.Attack, Discipline.Fist,
                new SecretRule { Words = "절초로 준 피해의 절반을 체력으로 거둠", DrainPercent = 50 },
                "붉은 손바닥이 찍힌 자리는 십 년이 지나도 마르지 않는다.");

            Add("시마궁", "시왕독조", "屍王毒爪", "왕독궤격", ArtKind.Attack, Discipline.Fist,
                new SecretRule { Words = "절초에 맞으면 반드시 중독과 마비", Afflicts = new[] { StatusEffectKind.Poison, StatusEffectKind.Paralysis } },
                "죽은 왕의 손톱은 무덤에서도 자란다.");

            Add("흑문", "일점홍", "一點紅", "황암직창", ArtKind.Attack, Discipline.Spear,
                new SecretRule { Words = "막지 못하는 절초와 반드시 터지는 출혈", Through = true, Afflicts = new[] { StatusEffectKind.Bleed } },
                "붉은 점 하나. 본 사람은 그것이 제 피인 줄 모른다.");

            Add("무림맹", "만류귀종", "萬流歸宗", "종명정절", ArtKind.Attack, Discipline.Sword,
                new SecretRule { Words = "어떤 자세든 허점이 되는 절초", Exposes = true },
                "만 갈래 물이 한 바다로 든다. 그 바다가 이 검이다.");

            Add("사도련", "수라파천도", "修羅破天刀", "패혈환참", ArtKind.Attack, Discipline.Blade,
                new SecretRule { Words = "절초가 적 모두를 치고 반드시 출혈", AllFoes = true, PowerPercent = 80, Afflicts = new[] { StatusEffectKind.Bleed } },
                "수라가 하늘을 찢는다. 비 대신 다른 것이 내린다.");

            Add("제천성", "건곤일척", "乾坤一擲", "패뇌중격", ArtKind.Attack, Discipline.Fist,
                new SecretRule { Words = "체력이 빌수록 배로 무거워지는 절초", DesperatePower = 100 },
                "하늘과 땅을 걸고 한 번 던진다.");
        }

        private static void Add(string school, string name, string hanja, string roots, ArtKind kind, Discipline discipline, SecretRule rule, string tale)
        {
            Alignment? side = school == "무림맹" ? Alignment.Orthodox : school == "사도련" ? Alignment.Unorthodox : SchoolCatalog.ByName(school)?.Alignment;       // 제천성은 정 · 사 · 마를 가리지 않는다
            MartialArt body = MartialArtFactory.Create("s" + (AllArts.Count + 1).ToString("D2"), roots, kind, ArtTier.Legacy, discipline, side, school);
            AllArts.Add(MartialArt.AsSecret(body, body.Id, name, rule));
            Tales.Add(name, tale);
            Hanjas.Add(name, hanja);
        }
    }
}
