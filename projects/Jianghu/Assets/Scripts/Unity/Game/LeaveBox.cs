using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>그만둘지, 저장할지 묻는 작은 판. [Esc] 로 열고 [Esc] 로 닫는다.</summary>
    internal sealed class LeaveBox : GameScreen
    {
        private bool done, saving;

        private LeaveBox(GameApp app, bool playing, System.Action toTitle) : base(app, "Leave")
        {
            InkUi.Place(InkUi.Fill(Root, "Dim", new Color(0.02f, 0.02f, 0.025f, 0.72f), true).gameObject, 0, 0, 1, 1);
            Image card = InkUi.Panel(Root, "Card", 0.96f, Cut.Slab);
            int count = playing ? 4 : 2;
            InkUi.Pin(card.gameObject, 0.5f, 0.5f, 0, 0, 100 + count * 260, 260);
            Text asked = InkUi.Label(card.transform, "Asked", playing ? "저장과 종료" : "게임 종료", 38, InkUi.Gold, TextAnchor.MiddleCenter, true);
            InkUi.Pin(asked.gameObject, 0.5f, 1f, 0, -26, 600, 54, 0.5f, 1f);
            Text about = InkUi.Label(card.transform, "About", playing ? (JourneySlots.Has(0) ? "마지막 저장   " + JourneySlots.WhenOf(0) : "아직 저장 없음") : "다음에 이어서 진행 가능", 23, InkUi.Faint, TextAnchor.MiddleCenter);
            InkUi.Pin(about.gameObject, 0.5f, 1f, 0, -82, 600, 36, 0.5f, 1f);
            int at = 0;
            void Add(string name, string label, string key, UnityEngine.Events.UnityAction act, bool strong = false)
            {
                Button button = InkUi.Button(card.transform, name, label, 27, act, strong);
                InkUi.Pin(button.gameObject, 0.5f, 0f, (at++ - (count - 1) * 0.5f) * 260f, 30, 236, 70, 0.5f, 0f);
                InkUi.PinKey(button.transform, key, 24f, 1f, 1f, -8, 4, 1f, 0.5f);
            }
            Add("QuitGame", playing ? "저장 후 종료" : "종료", "Space", Quit, true);
            if (playing) Add("SaveGame", "저장", "K", () => saving = true);
            if (playing) Add("ToTitle", "표지로", "T", () => { toTitle(); done = true; });
            Add("StayGame", "계속", "esc", () => done = true);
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
        /// <param name="save">저장 목록을 여는 법. 다 고르면 이 판으로 돌아온다.</param>
        public static IEnumerator Ask(GameApp app, bool playing, System.Action toTitle, System.Func<IEnumerator> save = null)
        {
            var box = new LeaveBox(app, playing, toTitle);
            Sound.Play("cursor", 0.6f);
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            yield return null;
            while (!box.done)
            {
                if (box.saving || playing && Press.Down(KeyCode.K))
                {
                    // 저장 목록을 다녀오면 새 판으로 다시 묻는다. 다른 여정을 불러왔으면 그대로 물러난다.
                    box.Close();
                    yield return save();
                    if (app.Reloading == null) yield return Ask(app, true, toTitle, save);
                    yield break;
                }
                if (Press.Go()) box.Quit();
                else if (playing && Press.Down(KeyCode.T)) { toTitle(); box.done = true; }
                else if (box.Dismissed()) box.done = true;
                yield return null;
            }
            box.Close();
        }
    }
}
