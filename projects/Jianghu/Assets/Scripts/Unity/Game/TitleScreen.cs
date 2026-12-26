using System.Collections;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>표지. 새 여정을 떠나거나, 하던 여정을 잇는다.</summary>
    internal sealed class TitleScreen : GameScreen
    {
        private bool done;

        /// <summary>이어 갈 여정. 새로 떠나면 null.</summary>
        public JourneyState Loaded { get; private set; }

        public TitleScreen(GameApp app) : base(app, "Title")
        {
            Text title = InkUi.Label(Root, "Name", "강호", 150, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined(3f);
            InkUi.Pin(title.gameObject, 0.63f, 0.84f, 0, 0, 600, 200);
            Image ribbon = InkUi.Panel(Root, "Motto", 0.94f, Cut.Slab);
            InkUi.Pin(ribbon.gameObject, 0.63f, 0.84f, 0, -126, 520, 66);
            Text sub = InkUi.Label(Root, "Sub", "이름을 읽는 자가 칼을 본다", 30, InkUi.Gold, TextAnchor.MiddleCenter);
            InkUi.Pin(sub.gameObject, 0.63f, 0.84f, 0, -124, 412, 44);

            Button fresh = InkUi.Button(Root, "NewGame", "새 여정", 28, () => done = true, true);
            InkUi.Pin(fresh.gameObject, 0.5f, 0.17f, -270, 0, 250, 70);
            resume = InkUi.Button(Root, "Continue", "이어하기", 28, () => done = (Loaded = JourneySlots.Read(0, app.Library)) != null);
            InkUi.Pin(resume.gameObject, 0.5f, 0.17f, 0, 0, 250, 70);
            load = InkUi.Button(Root, "LoadList", "불러오기", 28, () => app.StartCoroutine(PickSave()));
            InkUi.Pin(load.gameObject, 0.5f, 0.17f, 270, 0, 250, 70);
            Offer();
            Button sound = InkUi.Button(Root, "SoundLevels", "소리", 22, () => app.StartCoroutine(OpenSounds()));
            InkUi.Pin(sound.gameObject, 1f, 1f, -262, -44, 170, 50);
            Button window = null;
            window = InkUi.Button(Root, "WindowSwitch", GameWindow.Full ? "전체 화면" : "창 화면", 22, () =>
            {
                window.GetComponentInChildren<Text>().text = GameWindow.Full ? "창 화면" : "전체 화면";     // 바뀌는 것은 다음 장면부터라 미리 적는다
                GameWindow.Switch();
            });
            InkUi.Pin(window.gameObject, 1f, 1f, -440, -44, 170, 50);
            Button quit = InkUi.Button(Root, "Quit", "종료", 22, Application.Quit);
            InkUi.Pin(quit.gameObject, 1f, 1f, -96, -44, 150, 50);
        }

        private readonly Button resume, load;

        /// <summary>이을 것이 있는 단추만 살린다. 저장을 지우고 돌아오면 다시 본다.</summary>
        private void Offer()
        {
            resume.interactable = GameApp.HasSave;
            load.interactable = JourneySlots.Any;
        }

        private IEnumerator OpenSounds()
        {
            Root.gameObject.SetActive(false);
            yield return SoundScreen.Open(App);
            Root.gameObject.SetActive(true);
        }

        private IEnumerator PickSave()
        {
            Root.gameObject.SetActive(false);
            var saves = new SaveScreen(App, false, false);
            yield return saves.Run();
            saves.Close();
            Root.gameObject.SetActive(true);
            Offer();
            Loaded = saves.Loaded;
            done = Loaded != null;
        }

        public IEnumerator Run()
        {
            while (!done)
            {
                if (Root.gameObject.activeSelf && Press.Down(KeyCode.Escape)) yield return LeaveBox.Ask(App, false, null);
                yield return null;
            }
        }
    }
}
