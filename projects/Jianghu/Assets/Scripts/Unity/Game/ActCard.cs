using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>장과 장 사이의 막. 검은 바탕에 큰 글과 작은 글 한 줄 — 누르면 넘어간다.</summary>
    internal sealed class ActCard : GameScreen
    {
        private bool clicked;

        public ActCard(GameApp app, string title, string line) : base(app, "Act")
        {
            Image night = InkUi.Fill(Root, "Night", new Color(0.02f, 0.025f, 0.05f, 1f), true);
            InkUi.Place(night.gameObject, 0, 0, 1, 1);
            var button = night.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => clicked = true);

            Text small = InkUi.Label(Root, "Title", title, 32, InkUi.Jade, TextAnchor.MiddleCenter);
            InkUi.Pin(small.gameObject, 0.5f, 0.5f, 0, 92, 1200, 50);
            Image rule = InkUi.Fill(Root, "Rule", new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, 0.6f));
            InkUi.Pin(rule.gameObject, 0.5f, 0.5f, 0, 54, 300, 2);
            Text big = InkUi.Label(Root, "Line", line, 84, InkUi.Gold, TextAnchor.MiddleCenter, true);
            InkUi.Pin(big.gameObject, 0.5f, 0.5f, 0, -24, 1700, 120);
        }

        public IEnumerator Run()
        {
            yield return App.Uncover(0.9f);
            clicked = false;
            for (float t = 0f; t < 3.2f && !clicked && !Input.GetKeyDown(KeyCode.Space) && !Input.GetKeyDown(KeyCode.Return); t += Time.unscaledDeltaTime) yield return null;
            yield return App.Cover(0.7f);
        }
    }
}
