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
        /// <summary>흉상은 화면 구석에 붙어 글상자를 덮는다. 상자 끝이 어깨 뒤로 들어간다.</summary>
        private const float FaceSize = 468f, PortraitHeight = 640f, Tuck = 70f, Edge = 18f;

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

            Image panel = InkUi.Panel(Root, "Box", InkUi.InkSoft);
            panel.raycastTarget = false;
            box = panel.gameObject;
            InkUi.Place(box, 0, 0, 1, 0, Edge, 26, Edge, -244);
            face = InkUi.Picture(Root, "Face", null);
            face.gameObject.SetActive(false);        // 그림 없는 RawImage 는 하얀 네모로 보인다
            box.SetActive(false);
            body = InkUi.Label(box.transform, "Body", "", 34, InkUi.Paper, TextAnchor.UpperLeft);
            body.lineSpacing = 1f;
            more = InkUi.Label(box.transform, "More", "◆", 22, InkUi.Gold, TextAnchor.MiddleCenter);
            InkUi.Pin(more.gameObject, 1f, 0f, -40, 30, 30, 30);

            Image plaque = InkUi.Panel(box.transform, "Plate", InkUi.Ink, "Plate");
            plaque.raycastTarget = false;
            platePanel = plaque.gameObject;
            plate = InkUi.Label(platePanel.transform, "Text", "", 29, InkUi.Gold, TextAnchor.MiddleCenter, true);
            InkUi.Place(plate.gameObject, 0, 0, 1, 1);

            choices = InkUi.Group(Root, "Choices").transform;
        }

        public void Show(bool visible) => Root.gameObject.SetActive(visible);

        /// <summary>장면이 바뀌었다. 다음 말이 나올 때까지 글상자와 얼굴을 치운다.</summary>
        public void Hush()
        {
            face.gameObject.SetActive(false);
            box.SetActive(false);
        }

        // ─────────────── 말 ───────────────

        /// <param name="look">말하는 이의 모습. 서술이면 null.</param>
        public IEnumerator Say(string speaker, string look, bool isHero, string text)
        {
            bool narration = string.IsNullOrEmpty(speaker);
            Texture2D portrait = narration || look == null ? null : DotSheet.LoadPortrait(look);
            Texture2D bust = portrait != null || narration || look == null ? portrait : DotSheet.LoadFace(look);
            float height = portrait != null ? PortraitHeight : FaceSize;
            float width = portrait != null ? height * portrait.width / portrait.height : FaceSize;
            face.texture = bust;
            face.gameObject.SetActive(bust != null);
            box.SetActive(true);
            // 주인공은 왼쪽, 남은 오른쪽. 서로 마주 본다(그림은 오른쪽을 본다).
            face.uvRect = isHero ? new Rect(0, 0, 1, 1) : new Rect(1, 0, -1, 1);
            InkUi.Pin(face.gameObject, isHero ? 0f : 1f, 0f, 0f, 0f, width, height, isHero ? 0f : 1f, 0f);

            bool left = bust != null && isHero, right = bust != null && !isHero;
            InkUi.Place(box, 0, 0, 1, 0, left ? width - Tuck : Edge, 26, right ? width - Tuck : Edge, -244f);
            float textLeft = left ? Tuck + 40f : 52f, textRight = right ? Tuck + 40f : 52f;
            platePanel.SetActive(!narration);
            InkUi.Pin(platePanel, 0, 1, textLeft - 20, -10, 302, 62, 0, 0.5f);
            plate.text = speaker;
            InkUi.Place(body.gameObject, 0, 0, 1, 1, textLeft, 26, textRight, narration ? 36f : 50f);
            InkUi.Pin(more.gameObject, 1f, 0f, right ? -Tuck - 34f : -40f, 30, 30, 30);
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
            Sound.Play("cursor", 0.5f, 0.8f);
            return true;
        }

        // ─────────────── 고르기 ───────────────

        public int Chosen => chosen;

        /// <summary>한마디 하고 고르게 한다. 앞의 말은 넘기지 않아도 된다.</summary>
        public IEnumerator Ask(string speaker, string text, params string[] options)
        {
            platePanel.SetActive(speaker.Length > 0);
            plate.text = speaker;
            body.text = text;
            body.color = InkUi.Paper;
            yield return Choose(options);
        }

        public IEnumerator Choose(IReadOnlyList<string> options)
        {
            chosen = -1;
            box.SetActive(true);
            // 선택 중에는 직전 말을 왼쪽에 남겨 두고 아래 띠 안에 답을 모은다.
            face.gameObject.SetActive(false);
            float tall = Mathf.Max(266f, options.Count * 76f + 30f);      // 답이 넷을 넘으면 띠를 높인다
            InkUi.Place(box, 0, 0, 1, 0, Edge, 22, Edge, -22f - tall);
            InkUi.Pin(platePanel, 0, 1, 32, -10, 302, 62, 0, 0.5f);
            InkUi.Place(body.gameObject, 0, 0, 0.5f, 1, 48, 20, 26, 48);
            more.gameObject.SetActive(false);
            for (int i = 0; i < options.Count; i++)
            {
                int index = i;
                Button button = InkUi.Button(choices, "Choice" + i, options[i], 27, () => chosen = index);
                float center = 22f + tall * 0.5f + (options.Count - 1 - 2 * i) * 38;
                InkUi.Place(button.gameObject, 0.5f, 0, 1, 0, 10, center - 33, 56, -center - 33);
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
