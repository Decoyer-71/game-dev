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
        private readonly InkText body;
        private readonly Text plate, more;
        private readonly GameObject platePanel;
        private readonly RawImage face;
        private readonly Transform choices;
        private bool clicked;
        private float held = -1f;
        private readonly GameObject hints;
        private readonly InkMark rushMark;
        private readonly RectTransform holdLine;

        /// <summary>[Esc] 를 눌러 이 장면의 말을 건너뛰는 중. 고를 것이나 싸움이 나오면 풀린다.</summary>
        public bool Skipping { get; set; }

        /// <summary>[Space] 를 누르고 있는 동안. 말이 쏟아지고 저절로 넘어간다.</summary>
        public bool Rushing
        {
            get
            {
                bool down = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Return);
                if (!down) held = -1f;
                else if (held < 0f) held = Time.unscaledTime;
                float full = down ? Mathf.Clamp01((Time.unscaledTime - held) / HoldSeconds) : 0f;
                holdLine.anchorMax = new Vector2(full, 0f);          // 누르고 있는 만큼 글쇠 밑의 금이 찬다
                rushMark.color = full >= 1f ? InkUi.Gold : InkUi.Paper;
                return full >= 1f;
            }
        }

        /// <summary>이만큼(초) 누르고 있으면 빨리 넘어간다.</summary>
        private const float HoldSeconds = 0.4f;
        private int chosen;
        private float boxLeft, boxRight, textLeft, textRight;

        public TalkBox(GameApp app) : base(app, "Talk")
        {
            Image catcher = InkUi.Fill(Root, "Advance", Color.clear, true);
            InkUi.Place(catcher.gameObject, 0, 0, 1, 1);
            var button = catcher.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => clicked = true);

            Image panel = InkUi.Panel(Root, "Box", 0.88f, Cut.Slab);
            panel.raycastTarget = false;
            box = panel.gameObject;
            InkUi.Place(box, 0, 0, 1, 0, Edge, 26, Edge, -244);
            face = InkUi.Picture(Root, "Face", null);
            face.gameObject.SetActive(false);        // 그림 없는 RawImage 는 하얀 네모로 보인다
            box.SetActive(false);
            body = InkUi.Label(box.transform, "Body", "", 34, InkUi.Paper, TextAnchor.UpperLeft);
            body.lineSpacing = 1f;
            body.Sentences = 3;
            more = InkUi.Label(box.transform, "More", "◆", 22, InkUi.Gold, TextAnchor.MiddleCenter);
            InkUi.Pin(more.gameObject, 1f, 0f, -40, 30, 30, 30);

            Image plaque = InkUi.Panel(box.transform, "Plate", 1f, Cut.Name);
            plaque.raycastTarget = false;
            platePanel = plaque.gameObject;
            plate = InkUi.Label(platePanel.transform, "Text", "", 31, InkUi.Black, TextAnchor.MiddleCenter, true);
            InkUi.Place(plate.gameObject, 0, 0, 1, 1);

            choices = InkUi.Group(Root, "Choices").transform;
            hints = InkUi.Group(Root, "Hints");
            // 글쇠와 하는 일을 그림으로만 — [스페이스] ▶▶ 는 누르고 있는 동안, [esc] ▶| 는 한 번
            Image strip = InkUi.Panel(hints.transform, "Strip", 0.9f, Cut.Blade);
            strip.raycastTarget = false;
            InkUi.Pin(strip.gameObject, 1f, 1f, -24f, -40f, 250f, 50f, 1f);
            RectTransform space = InkUi.PinKey(strip.transform, "Space", 26f, 0f, 0.5f, 24f, 1f, 0f);
            rushMark = InkMark.Make(strip.transform, Mark.Rush, InkUi.Paper);
            InkUi.Pin(rushMark.gameObject, 0f, 0.5f, 84f, 0f, 30f, 26f, 0f);
            Image under = InkUi.Fill(space, "Hold", InkUi.Gold);
            holdLine = InkUi.Place(under.gameObject, 0, 0, 0, 0, 0, -8, 0, 5);
            Image hit = InkUi.Fill(strip.transform, "SkipTalk", Color.clear, true);
            InkUi.Place(hit.gameObject, 0.5f, 0, 1, 1);
            var skip = hit.gameObject.AddComponent<Button>();
            skip.transition = Selectable.Transition.None;
            skip.navigation = new Navigation { mode = Navigation.Mode.None };
            skip.onClick.AddListener(() => { Skipping = true; Sound.Play("cursor", 0.5f, 0.7f); });
            RectTransform escape = InkUi.PinKey(hit.transform, "esc", 26f, 0f, 0.5f, 18f, 1f, 0f);
            InkUi.Pin(InkMark.Make(hit.transform, Mark.Skip, InkUi.Paper).gameObject, 0f, 0.5f, 28f + escape.sizeDelta.x, 0f, 26f, 26f, 0f);
            hints.SetActive(false);
        }

        public void Show(bool visible) => Root.gameObject.SetActive(visible);

        /// <summary>장면이 바뀌었다. 다음 말이 나올 때까지 글상자와 얼굴을 치운다.</summary>
        public void Hush()
        {
            face.gameObject.SetActive(false);
            box.SetActive(false);
            hints.SetActive(false);
        }

        // ─────────────── 말 ───────────────

        /// <param name="look">말하는 이의 모습. 서술이면 null.</param>
        public IEnumerator Say(string speaker, string look, bool isHero, string text)
        {
            if (Skipping) yield break;
            hints.SetActive(true);
            bool narration = string.IsNullOrEmpty(speaker);
            Seat(narration ? null : look, isHero);
            InkUi.Place(box, 0, 0, 1, 0, boxLeft, 26, boxRight, -244f);
            platePanel.SetActive(!narration);
            plate.text = speaker;
            Tag();
            InkUi.Place(body.gameObject, 0, 0, 1, 1, textLeft, 26, textRight, narration ? 36f : 50f);
            InkUi.Pin(more.gameObject, 1f, 0f, boxRight > Edge ? -Tuck - 34f : -40f, 30, 30, 30);
            body.color = narration ? new Color(0.84f, 0.82f, 0.78f) : InkUi.Paper;

            more.gameObject.SetActive(false);
            clicked = false;
            Select(null);
            body.text = text;
            // 쉼표와 마침표에서 숨을 고른다. 줄은 처음부터 전체 글로 나눠 두어 낱말이 옮겨 다니지 않는다.
            float next = 0f;
            for (int count = 0; count < text.Length && !Pressed();)
            {
                if (Escaped()) yield break;
                for (next -= Rushing ? 0.5f : Tick.Step; next <= 0f && count < text.Length; count++)
                {
                    char letter = text[count];
                    next += letter == ',' ? 0.16f : letter == '.' || letter == '?' || letter == '!' || letter == '…' ? 0.24f : 1f / LettersPerSecond;
                }
                body.Reveal(count);
                yield return null;
            }
            body.RevealAll();
            more.gameObject.SetActive(true);
            yield return null;
            clicked = false;
            for (float read = 0f; !Pressed(); read += Time.unscaledDeltaTime)
            {
                if (Escaped()) yield break;
                if (Rushing && read > 0.07f) break;
                more.color = new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f));
                yield return null;
            }
        }

        /// <summary>말하는 이의 흉상을 앉히고, 글상자가 그 어깨 뒤에서 시작하게 한다. 모습이 없으면 상자가 화면을 다 쓴다.</summary>
        private void Seat(string look, bool isHero)
        {
            Texture2D portrait = look == null ? null : DotSheet.LoadPortrait(look);
            Texture2D bust = portrait != null || look == null ? portrait : DotSheet.LoadFace(look);
            float height = portrait != null ? PortraitHeight : FaceSize;
            float width = portrait != null ? height * portrait.width / portrait.height : FaceSize;
            face.texture = bust;
            face.gameObject.SetActive(bust != null);
            box.SetActive(true);
            // 주인공은 왼쪽, 남은 오른쪽. 서로 마주 본다(그림은 오른쪽을 본다).
            face.uvRect = isHero ? new Rect(0, 0, 1, 1) : new Rect(1, 0, -1, 1);
            InkUi.Pin(face.gameObject, isHero ? 0f : 1f, 0f, 0f, 0f, width, height, isHero ? 0f : 1f, 0f);
            bool left = bust != null && isHero, right = bust != null && !isHero;
            boxLeft = left ? width - Tuck : Edge;
            boxRight = right ? width - Tuck : Edge;
            textLeft = left ? Tuck + 40f : 52f;
            textRight = right ? Tuck + 40f : 52f;
        }

        /// <summary>이름표. 이름 길이만큼만 오려 비스듬히 붙인다.</summary>
        private void Tag() => InkUi.Pin(platePanel, 0, 1, textLeft - 26, -2, Mathf.Max(150f, plate.preferredWidth + 84f), 58, 0, 0.5f).localRotation = Quaternion.Euler(0f, 0f, 2.6f);

        private bool Escaped()
        {
            if (!Skipping && Press.Down(KeyCode.Escape)) { Skipping = true; Sound.Play("cursor", 0.5f, 0.7f); }
            return Skipping;
        }

        private bool Pressed()
        {
            if (!Press.Go() && !clicked) return false;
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
            body.RevealAll();
            body.color = InkUi.Paper;
            yield return Choose(options, options.Length - 1);
        }

        /// <summary>마우스 · 방향키와 [Space] · 숫자 어느 것으로든 고른다.</summary>
        /// <param name="back">물러나는 자판([Esc])이 고르는 답. 없으면 -1 — 이야기의 갈림길은 물러날 수 없다.</param>
        public IEnumerator Choose(IReadOnlyList<string> options, int back = -1)
        {
            chosen = -1;
            Skipping = false;
            hints.SetActive(false);
            var buttons = new List<Button>();
            // 물은 사람이 그대로 곁에 있다. 아무도 없었으면 고르는 주인공이 나선다. 상자가 위로 자라며 물음 아래에 답이 놓인다.
            if (!face.gameObject.activeSelf) Seat(App.HeroFace, true);
            Tag();
            more.gameObject.SetActive(false);
            for (int i = 0; i < options.Count; i++)
            {
                int index = i;
                Button button = InkUi.Button(choices, "Choice" + i, options[i], 27, () => chosen = index);
                button.navigation = new Navigation { mode = Navigation.Mode.None };      // 오르내리는 것은 아래에서 직접 한다
                ((Shard)button.image).OnDark();
                buttons.Add(button);
            }
            // 두 줄이 되는 답은 단추를 높인다
            float room = ((RectTransform)Root).rect.width - boxLeft - boxRight - textLeft - textRight, sum = 0f, head = platePanel.activeSelf ? 46f : 26f;
            var heights = new float[options.Count];
            for (int i = 0; i < options.Count; i++) sum += heights[i] = buttons[i].GetComponentInChildren<Text>().preferredWidth > room - 80f ? 96f : 68f;
            InkUi.Place(box, 0, 0, 1, 0, boxLeft, 26, boxRight, -244f);
            InkUi.Place(body.gameObject, 0, 0, 1, 1, textLeft, 26, textRight, head);
            float asked = body.text.Length == 0 ? 0f : body.preferredHeight;
            float top = 26f + 24f + sum, tall = top + 12f + asked + head;
            InkUi.Place(box, 0, 0, 1, 0, boxLeft, 26, boxRight, -tall);
            InkUi.Place(body.gameObject, 0, 0, 1, 1, textLeft, 26, textRight, head);
            for (int i = 0; i < options.Count; i++)
            {
                InkUi.Place(buttons[i].gameObject, 0, 0, 1, 0, boxLeft + textLeft - 14f + i % 2 * 26f, top - heights[i] + 5f, boxRight + textRight + 12f - i % 2 * 26f, 5f - top);
                top -= heights[i];
            }
            int cursor = 0;
            yield return null;                  // 앞의 말을 넘긴 누름이 답까지 고르지 않게
            Select(buttons[0].gameObject);
            while (chosen < 0)
            {
                // 마우스가 다른 답 위로 갔으면 자판도 거기서부터 오르내린다
                GameObject on = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
                for (int i = 0; i < buttons.Count; i++) if (buttons[i].gameObject == on) cursor = i;
                int step = Press.Step();
                if (step != 0) Select(buttons[cursor = (cursor + step + buttons.Count) % buttons.Count].gameObject);
                for (int i = 0; i < options.Count; i++) if (Press.Down(KeyCode.Alpha1 + i)) chosen = i;
                if (back >= 0 && Press.Down(KeyCode.Escape)) chosen = back;
                if (Press.Go()) chosen = cursor;
                if (chosen < 0) yield return null;
            }
            Press.Go();                         // 단추가 먼저 알아들은 누름을 마저 쓴다
            Select(null);
            UiFactory.Clear(choices);
        }

        private static void Select(GameObject what)
        {
            UnityEngine.EventSystems.EventSystem events = UnityEngine.EventSystems.EventSystem.current;
            if (events != null) events.SetSelectedGameObject(what);
        }
    }
}
