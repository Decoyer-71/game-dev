using System;
using System.Collections.Generic;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 콘텐츠 파일의 한 덩어리. 장소·적·인물·장면이 모두 같은 모양이다.
    /// <code>
    /// === 이름
    /// 열쇠: 값
    ///
    /// 본문 …
    /// </code>
    /// 첫 빈 줄까지가 열쇠, 그 뒤가 본문이다. <c>//</c> 로 시작하는 줄은 메모라 읽지 않는다.
    /// </summary>
    public sealed class TextBlock
    {
        private readonly Dictionary<string, string> headers;
        private readonly List<KeyValuePair<string, string>> all;

        public string Name { get; }
        public int LineNumber { get; }
        public IReadOnlyList<string> Body { get; }
        public IEnumerable<string> HeaderKeys => headers.Keys;

        private TextBlock(string name, int lineNumber, Dictionary<string, string> headers, List<KeyValuePair<string, string>> all, List<string> body)
        {
            this.all = all;
            Name = name;
            LineNumber = lineNumber;
            this.headers = headers;
            Body = body;
        }

        /// <summary>열쇠의 값. 없으면 <paramref name="fallback"/>.</summary>
        public string Get(string key, string fallback = "")
        {
            return headers.TryGetValue(key, out string value) ? value : fallback;
        }

        public int GetInt(string key, int fallback)
        {
            if (!headers.TryGetValue(key, out string value)) return fallback;
            if (int.TryParse(value, out int number)) return number;
            throw new FormatException("'" + Name + "' 의 " + key + " 이(가) 수가 아니다: " + value);
        }

        /// <summary>쉼표로 나눈 목록. 비어 있으면 빈 배열.</summary>
        public string[] GetList(string key) => SplitList(Get(key));

        /// <summary>같은 열쇠를 여러 번 적은 것을 차례대로 모은다.</summary>
        public List<string> GetAll(string key)
        {
            var values = new List<string>();
            foreach (KeyValuePair<string, string> each in all) if (each.Key == key) values.Add(each.Value);
            return values;
        }

        public static string[] SplitList(string text)
        {
            var items = new List<string>();
            foreach (string part in text.Split(','))
            {
                string trimmed = part.Trim();
                if (trimmed.Length > 0) items.Add(trimmed);
            }
            return items.ToArray();
        }

        public static List<TextBlock> Parse(string text)
        {
            var blocks = new List<TextBlock>();
            string name = null;
            int start = 0;
            bool inHeader = false;
            Dictionary<string, string> headers = null;
            List<KeyValuePair<string, string>> all = null;
            List<string> body = null;

            string[] lines = text.Replace("\r\n", "\n").TrimStart('\uFEFF').Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("//", StringComparison.Ordinal)) continue;

                if (line.StartsWith("===", StringComparison.Ordinal))
                {
                    if (name != null) blocks.Add(new TextBlock(name, start, headers, all, body));
                    name = line.Substring(3).Trim();
                    if (name.Length == 0) throw new FormatException((i + 1) + "번째 줄: 이름 없는 덩어리다.");
                    start = i + 1;
                    inHeader = true;
                    headers = new Dictionary<string, string>();
                    all = new List<KeyValuePair<string, string>>();
                    body = new List<string>();
                    continue;
                }

                if (name == null)
                {
                    if (line.Length > 0) throw new FormatException((i + 1) + "번째 줄: '===' 앞에 글이 있다.");
                    continue;
                }

                if (line.Length == 0) { inHeader = false; continue; }
                if (!inHeader) { body.Add(line); continue; }

                int colon = line.IndexOf(':');
                if (colon <= 0) throw new FormatException("'" + name + "' " + (i + 1) + "번째 줄: '열쇠: 값' 이어야 한다 — " + line);
                string key = line.Substring(0, colon).Trim(), value = line.Substring(colon + 1).Trim();
                headers[key] = value;
                all.Add(new KeyValuePair<string, string>(key, value));
            }
            if (name != null) blocks.Add(new TextBlock(name, start, headers, all, body));
            return blocks;
        }
    }
}
