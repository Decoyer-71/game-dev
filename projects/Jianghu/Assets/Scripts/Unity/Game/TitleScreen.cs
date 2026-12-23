using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>표지. 새 여정을 떠나거나, 하던 여정을 잇는다.</summary>
    internal sealed class TitleScreen : GameScreen
    {
        private bool done;

        public bool Continued { get; private set; }

        public TitleScreen(GameApp app) : base(app, "Title")
        {
            Text title = InkUi.Label(Root, "Name", "강호", 150, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined(3f);
            InkUi.Pin(title.gameObject, 0.63f, 0.84f, 0, 0, 600, 200);
            Image ribbon = InkUi.Panel(Root, "Motto", InkUi.Ink, "Plate");
            InkUi.Pin(ribbon.gameObject, 0.63f, 0.84f, 0, -126, 520, 66);
            Text sub = InkUi.Label(Root, "Sub", "이름을 읽는 자가 칼을 본다", 30, InkUi.Gold, TextAnchor.MiddleCenter);
            InkUi.Pin(sub.gameObject, 0.63f, 0.84f, 0, -124, 412, 44);

            Button fresh = InkUi.Button(Root, "NewGame", "새 여정", 28, () => Finish(false), true);
            InkUi.Pin(fresh.gameObject, 0.5f, 0.17f, -140, 0, 250, 70);
            Button resume = InkUi.Button(Root, "Continue", "이어하기", 28, () => Finish(true));
            InkUi.Pin(resume.gameObject, 0.5f, 0.17f, 140, 0, 250, 70);
            resume.interactable = GameApp.HasSave;
            Button sound = null;
            sound = InkUi.Button(Root, "SoundSwitch", Sound.Off ? "소리 꺼짐" : "소리 켜짐", 22, () =>
            {
                Sound.Off = !Sound.Off;
                sound.GetComponentInChildren<Text>().text = Sound.Off ? "소리 꺼짐" : "소리 켜짐";
            });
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

        private void Finish(bool resume)
        {
            Continued = resume;
            done = true;
        }

        public IEnumerator Run()
        {
            while (!done) yield return null;
        }
    }
}
