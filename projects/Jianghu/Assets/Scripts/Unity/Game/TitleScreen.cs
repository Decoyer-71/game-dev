using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>표지. 이름을 짓고 새 여정을 떠나거나, 하던 여정을 잇는다.</summary>
    internal sealed class TitleScreen : GameScreen
    {
        private const string DefaultName = "강운";
        private readonly InputField nameField;
        private bool done;

        public bool Continued { get; private set; }
        public string HeroName => string.IsNullOrWhiteSpace(nameField.text) ? DefaultName : nameField.text.Trim();

        public TitleScreen(GameApp app) : base(app, "Title")
        {
            Text title = InkUi.Label(Root, "Name", "강호", 150, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined(3f);
            InkUi.Pin(title.gameObject, 0.5f, 0.80f, 0, 0, 900, 200);
            Text sub = InkUi.Label(Root, "Sub", "이름을 읽는 자가 칼을 본다", 27, InkUi.Gold, TextAnchor.MiddleCenter).Outlined();
            InkUi.Pin(sub.gameObject, 0.5f, 0.80f, 0, -112, 900, 40);

            const float left = -250f;
            Image box = InkUi.Panel(Root, "NameBox", InkUi.Ink);
            InkUi.Pin(box.gameObject, 0.5f, 0.17f, left, 0, 300, 62);
            Text typed = InkUi.Label(box.transform, "Typed", "", 26, InkUi.Paper, TextAnchor.MiddleCenter);
            InkUi.Place(typed.gameObject, 0, 0, 1, 1, 14, 4, 14, 4);
            nameField = box.gameObject.AddComponent<InputField>();
            nameField.textComponent = typed;
            nameField.characterLimit = 6;
            nameField.text = DefaultName;
            Text hint = InkUi.Label(Root, "NameHint", "이름", 20, InkUi.Faint, TextAnchor.MiddleCenter).Outlined();
            InkUi.Pin(hint.gameObject, 0.5f, 0.17f, left, 50, 300, 28);

            Button fresh = InkUi.Button(Root, "NewGame", "새 여정", 28, () => Finish(false), true);
            InkUi.Pin(fresh.gameObject, 0.5f, 0.17f, 40, 0, 240, 62);
            Button resume = InkUi.Button(Root, "Continue", "이어 가기", 28, () => Finish(true));
            InkUi.Pin(resume.gameObject, 0.5f, 0.17f, 300, 0, 240, 62);
            resume.interactable = GameApp.HasSave;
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
