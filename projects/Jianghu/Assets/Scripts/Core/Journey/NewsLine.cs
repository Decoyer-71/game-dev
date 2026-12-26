using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Jianghu.Core.Journey
{
    /// <summary>알림이 무엇을 말하는가. 화면은 이것으로 그림과 빛깔을 고른다.</summary>
    public enum NewsKind { Plain, Silver, Lore, Exp, Item, Art, Book, Lesson, Level, Dantian, Bond, Merit, Tally, Wound, Heal, Day, Defeat, Echo, Mate, Hero, Place, Saved }

    /// <summary>
    /// 알림 한 줄을 화면에 놓을 토막으로 나눈 것 — 「무공을 얻었다 — 중한참경」 은 머리 「무공 습득」 과 이름 「중한참경」 이 된다.
    /// 이야기 명령과 화면들은 한 줄 글로 알리므로, 모양을 바꾸는 일은 모두 여기서 한다. 모르는 모양은 글 그대로 둔다.
    /// </summary>
    public sealed class NewsLine
    {
        public NewsKind Kind { get; private set; }

        /// <summary>작게 적는 머리. 없으면 비어 있다.</summary>
        public string Head { get; private set; } = "";

        /// <summary>크게 적는 이름.</summary>
        public string Name { get; private set; } = "";

        /// <summary>이름 뒤에 덧붙이는 말. 없으면 비어 있다.</summary>
        public string Note { get; private set; } = "";

        /// <summary>오르내린 수. 짧은 것만 뜻이 있다.</summary>
        public int Amount { get; private set; }

        /// <summary>이름과 수뿐이라 여럿을 한 줄에 늘어놓을 수 있는가.</summary>
        public bool IsBrief { get; private set; }

        /// <summary>짧은 것의 수를 적는 말 — 「+30」. 헤아린 수는 부호가 없다.</summary>
        public string Sum => (Kind == NewsKind.Tally || Amount < 0 ? "" : "+") + Amount.ToString(CultureInfo.InvariantCulture);

        private sealed class Form
        {
            public Regex Shape;
            public NewsKind Kind;
            public string Head, Name, Note = "";
        }

        /// <summary>글의 모양들. 위에서부터 맞춰 보고 처음 맞는 것을 쓴다. $ 뒤의 수는 괄호의 차례다.</summary>
        private static readonly Form[] Forms =
        {
            Of(@"^무공을 (?:얻었다|배웠다) — (.+)$", NewsKind.Art, "무공 습득", "$1"),
            Of(@"^(.+) · 무공을 배웠다 — (.+)$", NewsKind.Art, "$1 · 무공 습득", "$2"),
            Of(@"^(병기|장비)를 얻었다 — (.+)$", NewsKind.Item, "$1 획득", "$2"),
            Of(@"^맡아 둔 서책을 익혔다 — (.+)$", NewsKind.Art, "무공 습득", "$1"),
            Of(@"^(.+) — 맡아 둔 서책으로 (.+) 습득$", NewsKind.Art, "$1 · 무공 습득", "$2"),
            Of(@"^(.+?) (?:—|·) 서책 개봉\. (.+) 습득$", NewsKind.Art, "$1 · 무공 습득", "$2"),
            Of(@"^(.+) 서책 보관 — (.+)$", NewsKind.Book, "서책 보관", "$1", "$2"),
            Of(@"^(.+) 서책 — (.+) 사람을 위해 보관$", NewsKind.Book, "서책 보관", "$1", "$2 동료의 몫"),
            Of(@"^(.+) — (.+)의 무공\. (경험 \+\d+)$", NewsKind.Exp, "$2의 무공", "$1", "$3"),
            Of(@"^(.+?) (\d+성) — 구결 습득: (.+)$", NewsKind.Art, "구결 습득", "$1 $2", "$3"),
            Of(@"^(.+?) (\d+성) — 몸에 밴 나의 무공\. (.+)$", NewsKind.Art, "몸에 밴 무공", "$1 $2", "$3"),
            Of(@"^무공 삭제 — (.+)[.,] (심득 \+\d+)$", NewsKind.Art, "무공 삭제", "$1", "$2"),
            Of(@"^(.+) — (.+) 습득$", NewsKind.Art, "$1 · 무공 습득", "$2"),
            Of(@"^무공 (.+) 습득$", NewsKind.Art, "무공 습득", "$1"),
            Of(@"^(.+) · 수련 (\d+번)$", NewsKind.Art, "$1 · 수련", "$2"),
            Of(@"^(.+) 획득$", NewsKind.Item, "획득", "$1"),
            Of(@"^(.+) 입문$", NewsKind.Merit, "입문", "$1"),
            Of(@"^(.+)의 비급 한 권 — 읽고 덮음\. (.+)$", NewsKind.Lore, "$1의 비급", "$2"),
            Of(@"^익힐 것 · (.+) — (.+)$", NewsKind.Lesson, "배울 자리", "$1", "$2"),
            Of(@"^깨달음 — (.+)$", NewsKind.Level, "깨달음", "$1"),
            Of(@"^(레벨 \d+) 도달 *(.*)$", NewsKind.Level, "레벨 상승", "$1", "$2"),
            Of(@"^동료 레벨 상승 — (.+)$", NewsKind.Level, "동료 레벨 상승", "$1"),
            Of(@"^(.+)  ([상중하]단전) 개화  (.+)$", NewsKind.Dantian, "$1 · 개화", "$2", "$3"),
            Of(@"^([상중하]단전) 개화  (.+)$", NewsKind.Dantian, "개화", "$1", "$2"),
            Of(@"^(\d+일)이 지났다\.$", NewsKind.Day, "시간 경과", "$1"),
            Of(@"^(\d+일)째 아침\. (.+)$", NewsKind.Day, "아침", "$1째", "$2"),
            Of(@"^내상이 가라앉는다\.$", NewsKind.Heal, "", "내상 회복"),
            Of(@"^내상을 입었다\.$", NewsKind.Wound, "", "내상"),
            Of(@"^비무에서 졌다\. (.+)$", NewsKind.Defeat, "비무 패배", "$1"),
            Of(@"^쓰러졌다\. (\d+일)이 지나고, 내상이 남았다\.$", NewsKind.Defeat, "패배", "내상", "$1 경과"),
            Of(@"^만상비에 새겨진 그림자 — (.+)$", NewsKind.Echo, "만상비의 그림자", "$1"),
            Of(@"^만상비의 새 그림자 {3}(.+)$", NewsKind.Echo, "만상비의 새 그림자", "$1"),
            Of(@"^(.+?) (\+\d+) {3}(.+)$", NewsKind.Item, "$3", "$1", "$2"),
            Of(@"^(.+) — 결별\. (.+)$", NewsKind.Mate, "결별", "$1", "$2"),
            Of(@"^새 주인공 — (.+)$", NewsKind.Hero, "새 주인공", "$1"),
            Of(@"^구입 — (.+)$", NewsKind.Item, "구입", "$1"),
            Of(@"^(.+) 사용 — (.+)$", NewsKind.Item, "사용", "$1", "$2"),
            Of(@"^(.+) — (무척 반가운 기색|고마운 기색)$", NewsKind.Item, "선물", "$1", "$2"),
            Of(@"^(.+?) {3}(.+?) {3}(호감도 \d+)$", NewsKind.Bond, "$1", "$2", "$3"),
            Of(@"^(.+) 도착 {3}(.+)$", NewsKind.Place, "도착", "$1", "$2"),
            Of(@"^숨은 길 발견 {3}(.+)$", NewsKind.Place, "숨은 길 발견", "$1"),
            Of(@"^(.+)\. (체력 .+)$", NewsKind.Day, "$1", "$2"),
            Of(@"^저장 완료$", NewsKind.Saved, "", "저장 완료"),
            Of(@"^(.+?) {3}(.+)$", NewsKind.Plain, "$1", "$2"),
            Of(@"^(.+?) — (.+)$", NewsKind.Plain, "$1", "$2"),
        };

        private static readonly Regex Change = new Regex(@"^(?:(고을의 명성) 덕에 )?(.+?) ([+-]\d+)$", RegexOptions.CultureInvariant), Counted = new Regex(@"^(.+) — (\d+)번째$", RegexOptions.CultureInvariant);

        private static Form Of(string shape, NewsKind kind, string head, string name, string note = "") =>
            new Form { Shape = new Regex(shape, RegexOptions.CultureInvariant), Kind = kind, Head = head, Name = name, Note = note };

        public static NewsLine Read(string line)
        {
            line = line.Trim();
            Match match = Counted.Match(line);
            if (match.Success) return new NewsLine { Kind = NewsKind.Tally, Name = match.Groups[1].Value, Amount = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture), IsBrief = true };
            foreach (Form form in Forms)
            {
                match = form.Shape.Match(line);
                if (match.Success) return new NewsLine { Kind = form.Kind, Head = match.Result(form.Head), Name = Bare(match.Result(form.Name)), Note = Bare(match.Result(form.Note)) };
            }
            match = Change.Match(line);
            if (!match.Success) return new NewsLine { Name = Bare(line) };
            string name = match.Groups[2].Value;
            return new NewsLine { Kind = KindOf(name), Head = match.Groups[1].Value, Name = name, Amount = int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture), IsBrief = true };
        }

        /// <summary>한꺼번에 온 것을 읽는다. 같은 것의 오르내림은 하나로 더한다.</summary>
        public static List<NewsLine> ReadAll(IEnumerable<string> lines)
        {
            var all = new List<NewsLine>();
            foreach (string line in lines)
            {
                NewsLine fresh = Read(line), same = fresh.IsBrief && fresh.Kind != NewsKind.Tally ? all.Find(n => n.IsBrief && n.Kind == fresh.Kind && n.Name == fresh.Name) : null;
                if (same != null) same.Amount += fresh.Amount;
                else all.Add(fresh);
            }
            return all;
        }

        private static NewsKind KindOf(string name)
        {
            if (name == "은전") return NewsKind.Silver;
            if (name == "심득") return NewsKind.Lore;
            if (name == "경험") return NewsKind.Exp;
            if (System.Array.IndexOf(Growth.Names, name) >= 0) return NewsKind.Dantian;
            if (name.EndsWith(" 인연", System.StringComparison.Ordinal)) return NewsKind.Bond;
            return name == "의협" || name == "악명" || name.EndsWith(" 공적", System.StringComparison.Ordinal) ? NewsKind.Merit : NewsKind.Item;
        }

        private static string Bare(string text) => text.Trim().TrimEnd('.');
    }
}
