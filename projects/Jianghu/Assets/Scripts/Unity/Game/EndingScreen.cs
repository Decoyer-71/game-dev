using System.Collections;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>장의 매듭 — 여기까지의 여정이 무엇이었는지 한 장에 남기고, 이어 가거나 쉰다.</summary>
    internal sealed class EndingScreen : GameScreen
    {
        private bool done;

        /// <summary>표지로 돌아간다. 여정은 저장돼 있다.</summary>
        public bool Leaving { get; private set; }

        public EndingScreen(GameApp app, string ending) : base(app, "Ending")
        {
            Image night = InkUi.Fill(Root, "Night", new Color(0.03f, 0.028f, 0.027f, 0.68f), true);
            app.Stage.ClearActors();
            InkUi.Place(night.gameObject, 0, 0, 1, 1);
            Image record = InkUi.Panel(Root, "Record", InkUi.InkSoft);
            InkUi.Pin(record.gameObject, 0.5f, 0.5f, 0, 30, 1380, 556);
            Image heading = InkUi.Panel(Root, "Journey", InkUi.Ink, "Plate");
            InkUi.Pin(heading.gameObject, 0.5f, 0.5f, 0, 104, 630, 66);
            JourneyState state = app.State;

            Put("Name", ending, 64, InkUi.Gold, 208, true);
            Put("Hero", state.HeroName + " · 강호에서 " + state.Day + "일", 28, InkUi.Paper, 106);
            var arts = new System.Text.StringBuilder();
            foreach (var art in state.Arts) arts.Append(arts.Length > 0 ? " · " : "").Append(art.Art.Name).Append(' ').Append(art.Stage).Append("성");
            Put("Arts", arts.ToString(), 24, InkUi.Faint, 10);
            Put("Marks", "의협 " + state.MarkOf("의협") + "   악명 " + state.MarkOf("악명") + "   싸움 " + state.Battles, 24, InkUi.Jade, -78);
            Put("Next", "다음 장은 준비 중 · 강호의 다른 일은 계속", 24, InkUi.Paper, -164);

            Button go = InkUi.Button(Root, "GoOn", "여정 계속", 26, () => done = true, true);
            InkUi.Pin(go.gameObject, 0.5f, 0.5f, -150, -302, 280, 68);
            Button leave = InkUi.Button(Root, "Leave", "표지", 26, () => { Leaving = true; done = true; });
            InkUi.Pin(leave.gameObject, 0.5f, 0.5f, 150, -302, 280, 68);
        }

        private void Put(string name, string text, int size, Color color, float y, bool bold = false)
        {
            Text label = InkUi.Label(Root, name, text, size, color, TextAnchor.MiddleCenter, bold).Outlined();
            InkUi.Pin(label.gameObject, 0.5f, 0.5f, 0, y, 1300, 80);
        }

        public IEnumerator Run()
        {
            yield return App.Uncover(1.2f);
            while (!done) yield return null;
            yield return App.Cover();
        }
    }
}
