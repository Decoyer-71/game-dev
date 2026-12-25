using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>그만둘지 묻는 작은 판. [Esc] 로 열고 [Esc] 로 닫는다.</summary>
    internal sealed class LeaveBox : GameScreen
    {
        private bool done;

        private LeaveBox(GameApp app, bool playing, System.Action toTitle) : base(app, "Leave")
        {
            InkUi.Place(InkUi.Fill(Root, "Dim", new Color(0.02f, 0.02f, 0.025f, 0.72f), true).gameObject, 0, 0, 1, 1);
            Image card = InkUi.Panel(Root, "Card", 0.96f, Cut.Slab);
            int count = playing ? 3 : 2;
            InkUi.Pin(card.gameObject, 0.5f, 0.5f, 0, 0, 120 + count * 260, 250);
            Text asked = InkUi.Label(card.transform, "Asked", "게임 종료", 38, InkUi.Gold, TextAnchor.MiddleCenter, true);
            InkUi.Pin(asked.gameObject, 0.5f, 1f, 0, -26, 600, 54, 0.5f, 1f);
            Text about = InkUi.Label(card.transform, "About", playing ? "지금까지의 여정은 저절로 저장" : "다음에 이어서 진행 가능", 23, InkUi.Faint, TextAnchor.MiddleCenter);
            InkUi.Pin(about.gameObject, 0.5f, 1f, 0, -82, 600, 36, 0.5f, 1f);
            int at = 0;
            void Add(string name, string label, string key, UnityEngine.Events.UnityAction act, bool strong = false)
            {
                Button button = InkUi.Button(card.transform, name, label, 27, act, strong);
                InkUi.Pin(button.gameObject, 0.5f, 0f, (at++ - (count - 1) * 0.5f) * 260f, 30, 236, 70, 0.5f, 0f);
                if (key.Length > 0) InkUi.Pin(InkUi.Key(button.transform, key, 22f), 1f, 1f, -8, 6, 26 + key.Length * 11, 24, 1f, 0.5f);
            }
            Add("QuitGame", "종료", "Space", Quit, true);
            if (playing) Add("ToTitle", "표지로", "T", () => { toTitle(); done = true; });
            Add("StayGame", "계속", "Esc", () => done = true);
            this.playing = playing;
        }

        private readonly bool playing;

        private void Quit()
        {
            if (playing) App.Save();
            done = true;
            Application.Quit();
        }

        /// <param name="playing">여정을 가는 중인가. 그러면 표지로 돌아가는 길도 함께 묻는다.</param>
        public static IEnumerator Ask(GameApp app, bool playing, System.Action toTitle)
        {
            var box = new LeaveBox(app, playing, toTitle);
            Sound.Play("cursor", 0.6f);
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            yield return null;
            while (!box.done)
            {
                if (Press.Go()) box.Quit();
                else if (playing && Press.Down(KeyCode.T)) { toTitle(); box.done = true; }
                else if (box.Dismissed()) box.done = true;
                yield return null;
            }
            box.Close();
        }
    }
}
