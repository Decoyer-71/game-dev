using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 낱말 가운데서 줄을 끊지 않는 글. uGUI 는 한글을 아무 데서나 끊어 '날씨 / 가' 로 갈라놓는다.
    /// 띄어쓰기에서만 끊도록 미리 줄을 나눠 그린다. 줄바꿈이 띄어쓰기를 대신하므로 글자 수는 변하지 않는다.
    /// </summary>
    internal sealed class InkText : Text
    {
        private int shown = int.MaxValue;
        private string source, wrapped;
        private float wrappedAt;
        private int wrappedSize;

        /// <summary>
        /// 0 이 아니면 대사처럼 나눈다 — 문장이 끝나는 곳에서 줄을 바꾸고, 한 문장이 길면 줄 길이를 고르게 맞춘다.
        /// 그렇게 해서 이 줄 수를 넘으면 문장을 이어 붙인다.
        /// </summary>
        public int Sentences { get; set; }

        /// <summary>앞에서부터 이만큼만 보인다. 줄은 전체 글을 기준으로 나누므로 쓰이는 동안 낱말이 옮겨 다니지 않는다.</summary>
        public void Reveal(int count)
        {
            if (shown == count) return;
            shown = count;
            SetVerticesDirty();
        }

        public void RevealAll() => Reveal(int.MaxValue);

        protected override void OnPopulateMesh(VertexHelper toFill)
        {
            string whole = m_Text;
            string lines = Wrapped();
            m_Text = shown < lines.Length ? lines.Substring(0, Mathf.Max(0, shown)) : lines;
            try { base.OnPopulateMesh(toFill); }
            finally { m_Text = whole; }
        }

        public override float preferredHeight
        {
            get
            {
                string whole = m_Text;
                m_Text = Wrapped();
                try { return base.preferredHeight; }
                finally { m_Text = whole; }
            }
        }

        private string Wrapped()
        {
            string text = m_Text ?? "";
            float room = rectTransform.rect.width;
            if (font == null || room <= 1f || horizontalOverflow != HorizontalWrapMode.Wrap || text.IndexOf(' ') < 0) return text;
            if (source == text && Mathf.Approximately(wrappedAt, room) && wrappedSize == fontSize) return wrapped;

            bool quiet = m_DisableFontTextureRebuiltCallback;
            m_DisableFontTextureRebuiltCallback = true;         // 재는 동안 글꼴 그림이 다시 구워져도 스스로를 다시 부르지 않는다
            TextGenerationSettings plain = GetGenerationSettings(Vector2.zero);
            var made = new StringBuilder(text.Length);
            bool first = true;
            float Wide(string words) => cachedTextGeneratorForLayout.GetPreferredWidth(words, plain) / pixelsPerUnit;
            foreach (string paragraph in text.Split('\n'))
            {
                if (!first) made.Append('\n');
                first = false;
                if (Sentences > 0) { made.Append(string.Join("\n", Spoken(paragraph, room - 1f, Wide))); continue; }
                string line = "";
                foreach (string word in paragraph.Split(' '))
                {
                    string longer = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && cachedTextGeneratorForLayout.GetPreferredWidth(longer, plain) / pixelsPerUnit > room - 1f)
                    {
                        made.Append(line).Append('\n');
                        line = word;
                    }
                    else line = longer;
                }
                made.Append(line);
            }
            m_DisableFontTextureRebuiltCallback = quiet;
            source = text;
            wrappedAt = room;
            wrappedSize = fontSize;
            return wrapped = made.ToString();
        }

        /// <summary>대사 한 덩이를 줄로 나눈다. 줄 끝마다 빈칸 하나가 줄바꿈으로 바뀔 뿐 글자는 그대로다.</summary>
        private List<string> Spoken(string words, float room, System.Func<string, float> wide)
        {
            var whole = new List<string> { words };
            if (wide(words) <= room) return whole;

            var sentences = new List<string>();
            int from = 0;
            for (int i = 0; i < words.Length - 1; i++)
                if (words[i + 1] == ' ' && Ends(words, i)) { sentences.Add(words.Substring(from, i + 1 - from)); from = i + 2; }
            if (from < words.Length) sentences.Add(words.Substring(from));

            // "예." 처럼 짧은 말은 뒤 문장에 붙인다
            for (int i = 0; i + 1 < sentences.Count;)
            {
                string both = sentences[i] + " " + sentences[i + 1];
                if (sentences[i].Length <= 8 && wide(both) <= room) { sentences[i] = both; sentences.RemoveAt(i + 1); }
                else i++;
            }

            var lines = new List<string>();
            foreach (string sentence in sentences) lines.AddRange(Even(sentence, room, wide));
            if (lines.Count <= Sentences) return lines;

            // 문장마다 줄을 바꾸면 상자를 넘는다. 한 줄에 드는 문장끼리 이어 본다
            lines.Clear();
            foreach (string sentence in sentences)
            {
                int top = lines.Count - 1;
                if (top >= 0 && wide(lines[top] + " " + sentence) <= room) lines[top] += " " + sentence;
                else lines.AddRange(Even(sentence, room, wide));
            }
            return lines.Count <= Sentences ? lines : Even(words, room, wide);
        }

        /// <summary>문장이 끝나는 자리인가. 따옴표로 닫히는 말도 문장이다.</summary>
        private static bool Ends(string words, int at)
        {
            while (at > 0 && "\"'”’」』)".IndexOf(words[at]) >= 0) at--;
            return ".?!…".IndexOf(words[at]) >= 0;
        }

        /// <summary>낱말 사이에서 나누되 줄 길이를 고르게 한다. 마지막 줄에 한 낱말만 남지 않는다.</summary>
        private static List<string> Even(string words, float room, System.Func<string, float> wide)
        {
            List<string> best = Greedy(words, room, wide);
            if (best.Count == 1) return best;
            float low = room * 0.4f, high = room;
            for (int step = 0; step < 7; step++)
            {
                float middle = (low + high) * 0.5f;
                List<string> tried = Greedy(words, middle, wide);
                if (tried.Count == best.Count && tried.TrueForAll(line => wide(line) <= room)) { best = tried; high = middle; }
                else low = middle;
            }
            return best;
        }

        private static List<string> Greedy(string words, float room, System.Func<string, float> wide)
        {
            var lines = new List<string>();
            string line = null;
            foreach (string word in words.Split(' '))
            {
                string longer = line == null ? word : line + " " + word;
                if (line != null && wide(longer) > room) { lines.Add(line); line = word; }
                else line = longer;
            }
            lines.Add(line ?? "");
            return lines;
        }
    }
}
