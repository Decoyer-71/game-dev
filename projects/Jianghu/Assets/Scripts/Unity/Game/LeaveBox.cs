using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>그만둘지, 저장하거나 불러올지, 소리를 고칠지 묻는 작은 판. [Esc] 로 열고 [Esc] 로 닫는다.</summary>
    internal sealed class LeaveBox : GameScreen
    {
        private const float Step = 260f;

        private bool done;

        /// <summary>잠깐 다녀올 화면. 다녀오면 이 판이 다시 묻는다.</summary>
        private System.Func<IEnumerator> aside;

        private readonly bool playing;
        private readonly System.Collections.Generic.List<(KeyCode key, Button button)> keys = new System.Collections.Generic.List<(KeyCode, Button)>();

        private LeaveBox(GameApp app, bool playing, System.Action toTitle, System.Func<IEnumerator> save, System.Func<IEnumerator> load) : base(app, "Leave")
        {
            this.playing = playing;
            InkUi.Place(InkUi.Fill(Root, "Dim", new Color(0.02f, 0.02f, 0.025f, 0.72f), true).gameObject, 0, 0, 1, 1);
            Image card = InkUi.Panel(Root, "Card", 0.96f, Cut.Slab);
            int across = playing ? 3 : 2, rows = playing ? 2 : 1;
            InkUi.Pin(card.gameObject, 0.5f, 0.5f, 0, 0, 100 + across * Step, 164 + rows * 96);
            Text asked = InkUi.Label(card.transform, "Asked", playing ? "저장과 종료" : "게임 종료", 38, InkUi.Gold, TextAnchor.MiddleCenter, true);
            InkUi.Pin(asked.gameObject, 0.5f, 1f, 0, -26, 600, 54, 0.5f, 1f);
            Text about = InkUi.Label(card.transform, "About", playing ? (JourneySlots.Has(0) ? "마지막 저장   " + JourneySlots.WhenOf(0) : "아직 저장 없음") : "다음에 이어서 진행 가능", 23, InkUi.Faint, TextAnchor.MiddleCenter);
            InkUi.Pin(about.gameObject, 0.5f, 1f, 0, -82, 600, 36, 0.5f, 1f);
            int at = 0;
            Button Add(string name, string label, string cap, KeyCode key, UnityEngine.Events.UnityAction act, bool strong = false)
            {
                Button button = InkUi.Button(card.transform, name, label, 27, act, strong);
                InkUi.Pin(button.gameObject, 0.5f, 0f, (at % across - (across - 1) * 0.5f) * Step, 30 + (rows - 1 - at / across) * 96f, 236, 70, 0.5f, 0f);
                at++;
                InkUi.PinKey(button.transform, cap, 24f, 1f, 1f, -8, 4, 1f, 0.5f);
                if (key != KeyCode.None) keys.Add((key, button));
                return button;
            }
            Add("QuitGame", playing ? "저장 후 종료" : "종료", "Space", KeyCode.None, Quit, true);
            if (playing)
            {
                Add("SaveGame", "저장", "K", KeyCode.K, () => aside = save);
                Add("LoadGame", "불러오기", "L", KeyCode.L, () => aside = load).interactable = JourneySlots.Any;
                Add("SoundLevels", "소리", "O", KeyCode.O, () => aside = () => SoundScreen.Open(app));
                Add("ToTitle", "표지로", "T", KeyCode.T, () => { toTitle(); done = true; });
            }
            Add("StayGame", "계속", "esc", KeyCode.None, () => done = true);
        }

        private void Quit()
        {
            if (playing) App.Save();
            done = true;
            Application.Quit();
        }

        /// <param name="playing">여정을 가는 중인가. 그러면 저장 · 불러오기 · 소리 · 표지도 함께 묻는다.</param>
        /// <param name="save">저장 목록을 여는 법. 다 고르면 이 판으로 돌아온다.</param>
        /// <param name="load">불러오기 목록을 여는 법. 고르지 않으면 이 판으로 돌아온다.</param>
        public static IEnumerator Ask(GameApp app, bool playing, System.Action toTitle, System.Func<IEnumerator> save = null, System.Func<IEnumerator> load = null)
        {
            Sound.Play("cursor", 0.6f);
            while (true)
            {
                var box = new LeaveBox(app, playing, toTitle, save, load);
                UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
                yield return null;
                while (!box.done && box.aside == null)
                {
                    foreach ((KeyCode key, Button button) in box.keys) if (button.interactable && Press.Down(key)) { button.onClick.Invoke(); break; }
                    if (box.done || box.aside != null) break;
                    if (Press.Go()) box.Quit();
                    else if (box.Dismissed()) box.done = true;
                    yield return null;
                }
                box.Close();
                if (box.done) yield break;
                yield return box.aside();
                if (app.Reloading != null) yield break;          // 다른 여정을 불러왔으면 그대로 물러난다
            }
        }
    }
}
