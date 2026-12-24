using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>처음 겪는 것을 한 번만 짚어 주는 도움말. 그림 하나에 낱말 하나, 그 옆에 한 줄이다.</summary>
    internal sealed class GuideCard : GameScreen
    {
        private bool done;

        private GuideCard(GameApp app, string title, IReadOnlyList<(Glyph glyph, string word, string line)> rows) : base(app, "Guide")
        {
            Image dim = InkUi.Fill(Root, "Dim", new Color(0.02f, 0.02f, 0.025f, 0.78f), true);
            InkUi.Place(dim.gameObject, 0, 0, 1, 1);
            float step = rows.Count > 5 ? 90f : 104f, size = step - 20f;
            float tall = 212f + rows.Count * step;
            Image panel = InkUi.Panel(Root, "Card", 0.94f, Cut.Slab);
            InkUi.Pin(panel.gameObject, 0.5f, 0.5f, 0, 0, 1060, tall);
            Text head = InkUi.Label(panel.transform, "Title", title, 38, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 56, -30, 700, 56, 0f, 1f);
            for (int i = 0; i < rows.Count; i++)
            {
                float y = -106f - i * step;
                RawImage icon = InkUi.Icon(panel.transform, rows[i].glyph);
                InkUi.Pin(icon.gameObject, 0f, 1f, 50, y, size, size, 0f, 1f);
                Text word = InkUi.Label(panel.transform, "Word", rows[i].word, 28, InkUi.Paper, TextAnchor.MiddleLeft, true);
                InkUi.Pin(word.gameObject, 0f, 1f, 154, y, 200, size, 0f, 1f);
                Text line = InkUi.Label(panel.transform, "Line", rows[i].line, 25, InkUi.Paper);
                InkUi.Pin(line.gameObject, 0f, 1f, 350, y, 656, size, 0f, 1f);
            }
            Button go = InkUi.Button(panel.transform, "CloseGuide", "확인", 26, () => done = true, true);
            InkUi.Pin(go.gameObject, 0.5f, 0f, 0, 26, 260, 62, 0.5f, 0f);
        }

        /// <summary>그 이름으로 아직 본 적이 없으면 보여 준다.</summary>
        public static IEnumerator Once(GameApp app, string name, string title, params (Glyph glyph, string word, string line)[] rows)
        {
            string mark = "도움말:" + name;
            if (app.State.MarkOf(mark) > 0) yield break;
            app.State.SetMark(mark, 1);
            yield return Show(app, title, rows);
        }

        /// <summary>몇 번이고 다시 펴 볼 수 있는 도움말.</summary>
        public static IEnumerator Show(GameApp app, string title, params (Glyph glyph, string word, string line)[] rows)
        {
            var card = new GuideCard(app, title, rows);
            float pace = Time.timeScale;
            Time.timeScale = 0f;
            yield return null;
            while (!card.done && !card.Dismissed() && !Press.Go()) yield return null;
            Time.timeScale = pace;
            card.Close();
            yield return null;
        }
    }
}
