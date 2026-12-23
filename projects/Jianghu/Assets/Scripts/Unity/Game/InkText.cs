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
            foreach (string paragraph in text.Split('\n'))
            {
                if (!first) made.Append('\n');
                first = false;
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
    }
}
