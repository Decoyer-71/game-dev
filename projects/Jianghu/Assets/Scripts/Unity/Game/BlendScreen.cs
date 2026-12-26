using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial.Display;
using Jianghu.Core.Martial.Morphemes;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>구결 혼합 — 왼쪽에서 남는 구결 둘을 고르면 오른쪽에서 녹아 초식 · 내공 · 경공 가운데 한 글자가 된다.</summary>
    internal sealed class BlendScreen : GameScreen
    {
        private const int Columns = 7;
        private const float CardWidth = 88f, CardHeight = 116f, Gap = 16f;
        private static readonly string[] KindNames = { "초식", "내공", "경공" };

        private readonly Transform letters, pot;
        private readonly Text head;          // 커서를 올린 구결의 뜻이 여기에 뜬다
        private readonly List<Morpheme> chosen = new List<Morpheme>();
        private Morpheme made;
        private bool done, blending;

        public BlendScreen(GameApp app) : base(app, "BlendRoom")
        {
            InkUi.Page(Root);
            InkUi.Heading(Root, "구결 혼합");
            Image left = InkUi.Panel(Root, "Letters", 1f, Cut.Paper);
            InkUi.Place(left.gameObject, 0, 0, 0.55f, 1, 60, 40, 10, 116);
            letters = InkUi.Place(InkUi.Group(left.transform, "Cards"), 0, 0, 1, 1, 20, 20, 14, 70);
            head = InkUi.Label(left.transform, "Head", "지닌 구결", 24, InkUi.Bronze, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 30, -22, 700, 34, 0f, 1f);
            Image right = InkUi.Panel(Root, "Pot", 1f, Cut.Paper);
            InkUi.Place(right.gameObject, 0.55f, 0, 1, 1, 10, 40, 60, 116);
            pot = InkUi.Group(right.transform, "Body").transform;
            Button close = InkUi.Button(Root, "CloseBlend", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            Refresh();
        }

        private int Left(Morpheme letter) => Blending.CountOf(App.State, letter) - chosen.FindAll(each => each == letter).Count;

        private void Refresh()
        {
            UiFactory.Clear(letters);
            UiFactory.Clear(pot);
            ShowLetters();
            ShowPot();
        }

        private void ShowLetters()
        {
            RectTransform shelf = InkUi.Scroll(letters, "Shelf");
            List<Morpheme> known = Invention.KnownLetters(App.State).FindAll(each => Blending.KindOf(each) != null);
            if (known.Count == 0)
            {
                Text none = InkUi.Label(shelf, "None", "섞을 구결 없음\n무공 " + Invention.InsightStage + "성에 그 이름의 구결 습득", 24, InkUi.Black, TextAnchor.UpperLeft);
                InkUi.Pin(none.gameObject, 0f, 1f, 10, -10, 700, 90, 0f, 1f);
            }
            // 겹쳐서 남는 글자부터 보인다.
            known.Sort((a, b) =>
            {
                int more = Blending.CountOf(App.State, b).CompareTo(Blending.CountOf(App.State, a));
                if (more == 0) more = Blending.KindOf(a).Value.CompareTo(Blending.KindOf(b).Value);
                return more != 0 ? more : a.Korean.CompareTo(b.Korean);
            });
            bool open = Blending.IsOpen(App.State) && !blending;
            for (int i = 0; i < known.Count; i++)
            {
                Morpheme letter = known[i];
                int left = Left(letter);
                float x = 10 + i % Columns * (CardWidth + Gap), y = -8 - i / Columns * (CardHeight + Gap);
                Button block = TypeCase.Block(shelf, "Letter " + letter.Korean, letter.Hanja, chosen.Contains(letter), x, y, CardWidth, () =>
                {
                    made = null;
                    chosen.Add(letter);
                    Refresh();
                }, open && left > 0 && chosen.Count < 2);
                Caption.On(block.gameObject, head, letter.Korean + "   " + letter.Meaning + "   " + KindNames[(int)Blending.KindOf(letter).Value], InkUi.Black);
                // 남은 벌 수는 활자의 옆면에 새긴다.
                Text count = InkUi.Label(shelf, "Count", "×" + left, 17, left > 1 ? InkUi.Jade : InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
                InkUi.Pin(count.gameObject, 0f, 1f, x + CardWidth * 0.5f, y - CardWidth + 20f, CardWidth, 22, 0.5f, 1f);
                Text read = InkUi.Label(shelf, "Read", letter.Korean + " · " + letter.Meaning, 17, InkUi.Black, TextAnchor.MiddleCenter).Fit(CardWidth + 4f, 11);
                InkUi.Pin(read.gameObject, 0f, 1f, x + CardWidth * 0.5f, y - CardWidth, CardWidth + Gap, 26, 0.5f, 1f);
            }
            shelf.sizeDelta = new Vector2(0f, (known.Count + Columns - 1) / Columns * (CardHeight + Gap) + 16f);
        }

        private void ShowPot()
        {
            for (int i = 0; i < 2; i++)
            {
                int at = i;
                float x = i == 0 ? -140f : 140f;
                RawImage hole = Relics.Type(pot, "Hole" + i, "", false, 0);
                InkUi.Pin(hole.gameObject, 0.5f, 1f, x, -50, 180, 180, 0.5f, 1f);
                if (i >= chosen.Count) continue;
                Button slot = TypeCase.Block(hole.transform, "Slot" + i, chosen[i].Hanja, true, 0, 6, 180, () => { chosen.RemoveAt(at); Refresh(); });
                slot.interactable = !blending;
                Text read = InkUi.Label(pot, "Read", chosen[i].Korean + " · " + chosen[i].Meaning, 22, InkUi.Black, TextAnchor.MiddleCenter, true).Fit(200f);
                InkUi.Pin(read.gameObject, 0.5f, 1f, x, -232, 210, 34, 0.5f, 1f);
            }
            RawImage plus = InkUi.Icon(pot, Glyph.Arts);
            InkUi.Pin(plus.gameObject, 0.5f, 1f, 0, -112, 66, 66, 0.5f, 1f);

            Text rule = InkUi.Label(pot, "Rule", "", 21, InkUi.Ash, TextAnchor.MiddleCenter);
            InkUi.Pin(rule.gameObject, 0.5f, 1f, 0, -340, 600, 32, 0.5f, 1f);
            for (int i = 0; i < KindNames.Length; i++)
            {
                bool hit = made != null && (int)Blending.KindOf(made).Value == i;
                Shard kind = Shard.Make(pot, "Kind" + i, hit ? Cut.Tile : Cut.TileDark, made == null || hit ? 1f : 0.5f);
                InkUi.Pin(kind.gameObject, 0.5f, 1f, (i - 1) * 190f, -274, 170, 54, 0.5f, 1f);
                Text word = InkUi.Label(kind.transform, "Word", KindNames[i], 26, InkUi.Paper, TextAnchor.MiddleCenter, true);
                InkUi.Place(word.gameObject, 0, 0, 1, 1);
                Caption.On(kind.gameObject, rule, "셋 중 하나에서 무작위 한 글자, 미습득 구결 우선", InkUi.Ash);
            }

            if (made != null)
            {
                Text hanja = InkUi.Label(pot, "Made", made.Hanja.ToString(), 120, InkUi.Crimson, TextAnchor.MiddleCenter, true);
                InkUi.Pin(hanja.gameObject, 0.5f, 1f, 0, -376, 240, 140, 0.5f, 1f);
                Text read = InkUi.Label(pot, "MadeRead", made.Korean + " · " + made.Meaning, 26, InkUi.Black, TextAnchor.MiddleCenter, true);
                InkUi.Pin(read.gameObject, 0.5f, 1f, 0, -520, 500, 40, 0.5f, 1f);
            }

            // 상단전이 얼마나 찼는가.
            int upper = App.State.ReleasedOf(Dantian.Upper);
            bool open = Blending.IsOpen(App.State);
            if (!open)
            {
                Transform bar = InkUi.Pin(InkUi.Group(pot, "Upper"), 0.5f, 0f, 0, 128, 460, 104, 0.5f, 0f);
                Text name = InkUi.Label(bar, "Name", "나의 상단전", 24, InkUi.Black, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, 0, 0, 220, 40, 0f, 1f);
                Text now = InkUi.Label(bar, "Now", upper + " / " + Blending.UpperNeeded, 32, InkUi.Crimson, TextAnchor.MiddleRight, true);
                InkUi.Pin(now.gameObject, 1f, 1f, 0, 0, 200, 40, 1f, 1f);
                Stripe.Draw(bar, "Fill", 0, -46, 460, 18, Mathf.Clamp01(upper / (float)Blending.UpperNeeded), 0f, InkUi.Crimson, Color.clear);
                Text need = InkUi.Label(bar, "Need", "혼합 개방까지 상단전 +" + (Blending.UpperNeeded - upper), 22, InkUi.Black, TextAnchor.MiddleCenter);
                InkUi.Pin(need.gameObject, 0.5f, 1f, 0, -70, 460, 32, 0.5f, 1f);
            }

            Button go = InkUi.Button(pot, "Blend", "혼합 · " + Blending.Days + "일", 28, () => App.StartCoroutine(Mix()), true);
            InkUi.Pin(go.gameObject, 0.5f, 0f, 0, 40, 280, 74, 0.5f, 0f);
            go.interactable = !blending && chosen.Count == 2 && Blending.WhyNot(App.State, chosen[0], chosen[1]) == null;
        }

        private IEnumerator Mix()
        {
            if (blending) yield break;
            blending = true;
            Morpheme a = chosen[0], b = chosen[1], got = Blending.Blend(App.State, a, b);
            Root.gameObject.SetActive(false);
            var birth = new BirthScene(App, new[] { a, b }, got.Korean.ToString(), got.Hanja + "   " + got.Meaning, KindNames[(int)Blending.KindOf(got).Value] + " 구결");
            yield return birth.Run();
            Root.gameObject.SetActive(true);
            birth.Close();
            chosen.Clear();
            made = got;
            blending = false;
            Refresh();
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !(!blending && Dismissed())) yield return null;
        }
    }
}
