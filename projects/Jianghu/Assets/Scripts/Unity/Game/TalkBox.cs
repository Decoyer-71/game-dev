using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>대화 화면 — 아래 글상자, 말하는 이의 큰 상반신, 선택지.</summary>
    internal sealed class TalkBox : GameScreen
    {
        private const float LettersPerSecond = 46f;
        private const float FaceSize = 468f, PortraitHeight = 700f;

        private readonly GameObject box;
        private readonly Text body, plate, more;
        private readonly GameObject platePanel;
        private readonly RawImage face;
        private readonly Transform choices;
        private bool clicked;
        private int chosen;

        public TalkBox(GameApp app) : base(app, "Talk")
        {
            Image catcher = InkUi.Fill(Root, "Advance", Color.clear, true);
            InkUi.Place(catcher.gameObject, 0, 0, 1, 1);
            var button = catcher.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => clicked = true);

            Image panel = InkUi.Panel(Root, "Box", InkUi.Ink);
            panel.raycastTarget = false;
            box = panel.gameObject;
            InkUi.Place(box, 0, 0, 1, 0, 130, 34, 130, -234);
            face = InkUi.Picture(Root, "Face", null);
            body = InkUi.Label(box.transform, "Body", "", 29, InkUi.Paper, TextAnchor.UpperLeft);
            more = InkUi.Label(box.transform, "More", "▼", 20, InkUi.Gold, TextAnchor.MiddleCenter);
            InkUi.Pin(more.gameObject, 1f, 0f, -40, 30, 30, 30);

            Image name = InkUi.Panel(Root, "Plate", new Color(0.24f, 0.09f, 0.07f, 0.96f));
            name.raycastTarget = false;
            platePanel = name.gameObject;
            plate = InkUi.Label(name.transform, "Text", "", 25, InkUi.Gold, TextAnchor.MiddleCenter, true);
            InkUi.Place(plate.gameObject, 0, 0, 1, 1, 8, 2, 8, 2);

            choices = InkUi.Group(Root, "Choices").transform;
        }

        public void Show(bool visible) => Root.gameObject.SetActive(visible);

        // ─────────────── 말 ───────────────

        /// <param name="look">말하는 이의 모습. 서술이면 null.</param>
        public IEnumerator Say(string speaker, string look, bool isHero, string text)
        {
            bool narration = string.IsNullOrEmpty(speaker);
            Texture2D portrait = narration || look == null ? null : DotSheet.LoadPortrait(look);
            Texture2D bust = portrait != null || narration || look == null ? portrait : DotSheet.LoadFace(look);
            float height = portrait != null ? PortraitHeight : FaceSize;
            float width = portrait != null ? height * portrait.width / portrait.height : FaceSize;
            face.gameObject.SetActive(bust != null);
            face.texture = bust;
            // 주인공은 왼쪽, 남은 오른쪽. 서로 마주 본다(그림은 오른쪽을 본다).
            face.uvRect = isHero ? new Rect(0, 0, 1, 1) : new Rect(1, 0, -1, 1);
            InkUi.Pin(face.gameObject, isHero ? 0f : 1f, 0f, isHero ? 112f : -112f, 40f, width, height, isHero ? 0f : 1f, 0f);
            platePanel.SetActive(!narration);
            InkUi.Pin(platePanel, isHero ? 0f : 1f, 0f, isHero ? width + 140f : -width - 140f, 244f, 250f, 54f, isHero ? 0f : 1f, 0f);
            plate.text = speaker;

            float beside = width + 6f;
            float textLeft = bust != null && isHero ? beside : 70f, textRight = bust != null && !isHero ? beside : 70f;
            InkUi.Place(body.gameObject, 0, 0, 1, 1, textLeft, 26, textRight, 50);
            body.color = narration ? new Color(0.84f, 0.82f, 0.78f) : InkUi.Paper;

            more.gameObject.SetActive(false);
            clicked = false;
            for (float t = 0f; !Pressed(); t += Time.unscaledDeltaTime)
            {
                int count = (int)(t * LettersPerSecond);
                if (count >= text.Length) break;
                body.text = text.Substring(0, count);
                yield return null;
            }
            body.text = text;
            more.gameObject.SetActive(true);
            yield return null;
            clicked = false;
            while (!Pressed())
            {
                more.color = new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f));
                yield return null;
            }
        }

        private bool Pressed()
        {
            if (!clicked && !Input.GetKeyDown(KeyCode.Space) && !Input.GetKeyDown(KeyCode.Return)) return false;
            clicked = false;
            return true;
        }

        // ─────────────── 고르기 ───────────────

        public int Chosen => chosen;

        public IEnumerator Choose(IReadOnlyList<StoryOption> options)
        {
            chosen = -1;
            more.gameObject.SetActive(false);
            for (int i = 0; i < options.Count; i++)
            {
                int index = i;
                Button button = InkUi.Button(choices, "Choice" + i, options[i].Text, 27, () => chosen = index);
                InkUi.Pin(button.gameObject, 0.5f, 0.5f, 0, 110 + (options.Count - 1) * 39 - i * 78, 760, 66);
            }
            while (chosen < 0)
            {
                for (int i = 0; i < options.Count; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) chosen = i;
                yield return null;
            }
            UiFactory.Clear(choices);
        }
    }
}
