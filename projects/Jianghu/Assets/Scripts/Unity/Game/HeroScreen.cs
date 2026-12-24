using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 세 주인공 가운데 하나를 고르고 이름을 짓는다. 고른 사람이 앞에 크게 서고, 오른쪽에 그 사람의 내력이 적힌다.
    /// 고르지 않은 두 사람은 본래 이름으로 같은 강호에 산다.
    /// </summary>
    internal sealed class HeroScreen : GameScreen
    {
        private const float Tall = 760f, Center = 560f, Side = 330f;

        private sealed class Card
        {
            public Protagonist Hero;
            public RectTransform Body, Seal;
            public RawImage Face;
            public Image Disc;
            public Text Name;
        }

        private readonly List<Card> cards = new List<Card>();
        private readonly InputField nameField;
        private readonly Text mark, name, title, nature, about;
        private readonly Transform gifts;
        private bool done;

        /// <summary>고른 사람. 표지로 돌아가면 null.</summary>
        public Protagonist Chosen { get; private set; }
        public string HeroName => string.IsNullOrWhiteSpace(nameField.text) ? Chosen.Name : nameField.text.Trim();

        private static (string letter, Color color) SealOf(Alignment side) =>
            side == Alignment.Orthodox ? ("正", new Color(0.16f, 0.36f, 0.66f)) : side == Alignment.Unorthodox ? ("邪", new Color(0.80f, 0.46f, 0.10f)) : ("魔", new Color(0.70f, 0.11f, 0.11f));

        public HeroScreen(GameApp app) : base(app, "Heroes")
        {
            InkUi.Page(Root);
            IReadOnlyList<Protagonist> heroes = app.Library.Heroes;
            for (int i = 0; i < heroes.Count; i++) AddBody(heroes[i]);
            InkUi.Heading(Root, "누구의 강호인가", 210f);

            // 아래의 먹줄 위에 세 갈래의 인장을 놓는다.
            RawImage rule = InkUi.Picture(Root, "Line", Resources.Load<Texture2D>("Ui/stroke"));
            InkUi.Pin(rule.gameObject, 0f, 0f, Center, 132, 1020, 26);
            for (int i = 0; i < heroes.Count; i++) AddSeal(cards[i], Center + (i - (heroes.Count - 1) * 0.5f) * 300f);

            Image record = InkUi.Panel(Root, "RecordPaper", 1f, Cut.Paper);
            record.raycastTarget = false;
            InkUi.Pin(record.gameObject, 1f, 0.5f, -22, 14, 476, 836, 1f, 0.5f);
            Transform side = InkUi.Pin(InkUi.Group(Root, "Record"), 1f, 0.5f, -48, 14, 420, 800, 1f, 0.5f);
            mark = InkUi.Label(side, "Mark", "", 104, InkUi.Black, TextAnchor.MiddleCenter, true);
            InkUi.Pin(mark.gameObject, 0f, 1f, 0, 0, 116, 130, 0f, 1f);
            name = InkUi.Label(side, "Name", "", 46, InkUi.Black, TextAnchor.LowerLeft, true);
            InkUi.Pin(name.gameObject, 0f, 1f, 130, -44, 290, 76, 0f, 1f);
            title = InkUi.Label(side, "Who", "", 25, InkUi.Bronze, TextAnchor.UpperLeft, true);
            InkUi.Pin(title.gameObject, 0f, 1f, 4, -130, 416, 70, 0f, 1f);
            nature = InkUi.Label(side, "Nature", "", 22, InkUi.Ash, TextAnchor.UpperLeft);
            InkUi.Pin(nature.gameObject, 0f, 1f, 4, -166, 416, 70, 0f, 1f);
            Image thin = InkUi.Fill(side, "Rule", new Color(0f, 0f, 0f, 0.5f));
            InkUi.Pin(thin.gameObject, 0f, 1f, 0, -206, 420, 2, 0f, 1f);
            about = InkUi.Label(side, "About", "", 23, InkUi.Black, TextAnchor.UpperLeft);
            about.lineSpacing = 1.02f;
            InkUi.Pin(about.gameObject, 0f, 1f, 4, -216, 416, 150, 0f, 1f);
            gifts = InkUi.Pin(InkUi.Group(side, "Gifts"), 0f, 1f, 4, -376, 416, 260, 0f, 1f);

            Text hint = InkUi.Label(side, "NameHint", "이름", 23, InkUi.Ash);
            InkUi.Pin(hint.gameObject, 0f, 0f, 4, 104, 70, 56, 0f, 0f);
            Image box = InkUi.Panel(side, "NameBox", 1f, Cut.Card);
            InkUi.Pin(box.gameObject, 0f, 0f, 80, 104, 340, 56, 0f, 0f);
            Text typed = InkUi.Label(box.transform, "Typed", "", 25, InkUi.Paper, TextAnchor.MiddleCenter);
            InkUi.Place(typed.gameObject, 0, 0, 1, 1, 14, 4, 14, 2);
            nameField = box.gameObject.AddComponent<InputField>();
            nameField.textComponent = typed;
            nameField.characterLimit = 6;
            Button go = InkUi.Button(side, "Depart", "여정 시작", 29, () => done = true, true);
            InkUi.Pin(go.gameObject, 0f, 0f, 0, 8, 420, 82, 0f, 0f);
            Button back = InkUi.Button(Root, "BackToTitle", "표지", 22, () => { Chosen = null; done = true; });
            InkUi.Pin(back.gameObject, 0f, 1f, 30, -34, 150, 50, 0f, 1f);
            Pick(heroes[0]);
        }

        private void AddBody(Protagonist hero)
        {
            Texture2D bust = DotSheet.LoadPortrait(hero.Look) ?? DotSheet.LoadFace(hero.Look);
            RawImage face = InkUi.Picture(Root, "Body " + hero.Background, bust);
            face.enabled = bust != null;
            face.raycastTarget = true;
            float width = bust == null ? Tall : Tall * bust.width / bust.height;
            RectTransform body = InkUi.Pin(face.gameObject, 0f, 0f, Center, 0, width, Tall, 0.5f, 0f);
            Clickable(face, hero);
            cards.Add(new Card { Hero = hero, Face = face, Body = body });
        }

        private void AddSeal(Card card, float x)
        {
            (string letter, Color color) = SealOf(card.Hero.Alignment);
            RawImage ring = InkUi.Picture(Root, "Card " + card.Hero.Background, Resources.Load<Texture2D>("Ui/seal"));
            ring.raycastTarget = true;
            card.Seal = InkUi.Pin(ring.gameObject, 0f, 0f, x, 136, 116, 116);
            Clickable(ring, card.Hero);
            card.Disc = InkUi.Fill(ring.transform, "Disc", color);
            card.Disc.sprite = InkUi.Frame("disc");
            InkUi.Pin(card.Disc.gameObject, 0.5f, 0.5f, 0, 0, 72, 72);
            Text word = InkUi.Label(ring.transform, "Letter", letter, 40, InkUi.Paper, TextAnchor.MiddleCenter, true);
            InkUi.Pin(word.gameObject, 0.5f, 0.5f, 0, 1, 80, 80);
            card.Name = InkUi.Label(Root, "Label", card.Hero.Background + " · " + card.Hero.Name, 25, InkUi.Paper, TextAnchor.MiddleCenter, true);
            InkUi.Pin(card.Name.gameObject, 0f, 0f, x, 54, 280, 40);
        }

        private void Clickable(RawImage picture, Protagonist hero)
        {
            var button = picture.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => { Sound.Play("page"); Pick(hero); });
        }

        private void Pick(Protagonist hero)
        {
            // 이름을 손대지 않았으면 고른 사람의 이름을 따라간다
            if (Chosen == null || nameField.text.Trim().Length == 0 || nameField.text == Chosen.Name) nameField.text = hero.Name;
            Chosen = hero;
            int beside = 0;
            foreach (Card card in cards)
            {
                bool on = card.Hero == hero;
                card.Body.anchoredPosition = new Vector2(on ? Center : Center + (beside++ == 0 ? -Side : Side), 150f);
                card.Body.localScale = Vector3.one * (on ? 0.94f : 0.76f);
                card.Face.color = on ? Color.white : new Color(0.60f, 0.60f, 0.60f, 0.92f);
                card.Seal.localScale = Vector3.one * (on ? 1.16f : 0.92f);
                Color own = SealOf(card.Hero.Alignment).color;
                card.Disc.color = on ? own : Color.Lerp(own, new Color(0.24f, 0.23f, 0.22f), 0.72f);
                card.Name.color = on ? InkUi.Paper : InkUi.Faint;
                if (on) card.Body.SetSiblingIndex(cards.Count + 1);      // 고른 사람이 앞에 선다(0 과 1 은 뒷배경)
            }
            InkUi.Follow(hero.Alignment);
            foreach (Graphic one in Root.GetComponentsInChildren<Graphic>()) if (one is Shard || one is Backcloth) one.SetVerticesDirty();
            mark.color = InkUi.Accent;
            mark.text = SealOf(hero.Alignment).letter;
            name.text = hero.Name;
            title.text = hero.Title;
            nature.text = hero.Nature;
            about.text = hero.About;
            UiFactory.Clear(gifts);
            GrowthView.Draw(gifts, hero.Growth, 416f);
        }

        public IEnumerator Run()
        {
            while (!done)
            {
                int step = nameField.isFocused ? 0 : (Press.Down(KeyCode.RightArrow) ? 1 : 0) - (Press.Down(KeyCode.LeftArrow) ? 1 : 0);
                if (step != 0) { Sound.Play("page"); Pick(cards[(cards.FindIndex(c => c.Hero == Chosen) + step + cards.Count) % cards.Count].Hero); }
                yield return null;
            }
        }
    }
}
