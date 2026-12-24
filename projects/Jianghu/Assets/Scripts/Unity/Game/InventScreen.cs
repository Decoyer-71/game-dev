using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Display;
using Jianghu.Core.Martial.Morphemes;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>창안 화면 — 왼쪽의 습득한 구결을 눌러 이으면, 오른쪽에 그 이름의 무공이 떠오른다.</summary>
    internal sealed class InventScreen : GameScreen
    {
        private const int Columns = 6;
        private const float CardWidth = 118f, CardHeight = 124f, Gap = 10f;

        private static readonly (ArtKind kind, string label)[] Kinds =
        {
            (ArtKind.Attack, "초식"), (ArtKind.Internal, "내공"), (ArtKind.Movement, "경공"),
        };

        private readonly Transform letters, scroll;
        private readonly List<Morpheme> chosen = new List<Morpheme>();
        private readonly List<Morpheme> known;
        private readonly List<Discipline> weapons;
        private ArtKind kind = ArtKind.Attack;
        private Discipline weapon = Discipline.Sword;
        private bool done;

        /// <summary>지은 무공. 그냥 나왔으면 null.</summary>
        public LearnedArt Made { get; private set; }

        public InventScreen(GameApp app) : base(app, "InventRoom")
        {
            known = Invention.KnownLetters(app.State);
            weapons = Invention.Weapons(app.State);
            if (weapons.Count > 0) weapon = weapons[0];

            InkUi.Page(Root);
            InkUi.Heading(Root, "창안");

            Image left = InkUi.Panel(Root, "Letters", 1f, Cut.Paper);
            InkUi.Place(left.gameObject, 0, 0, 0.55f, 1, 60, 40, 10, 116);
            letters = InkUi.Group(left.transform, "Cards").transform;
            Image right = InkUi.Panel(Root, "Scroll", 1f, Cut.Paper);
            InkUi.Place(right.gameObject, 0.55f, 0, 1, 1, 10, 40, 60, 116);
            scroll = InkUi.Group(right.transform, "Body").transform;

            Button close = InkUi.Button(Root, "CloseInvent", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            Refresh();
        }

        private void Refresh()
        {
            UiFactory.Clear(letters);
            UiFactory.Clear(scroll);
            ShowLetters();
            ShowScroll();
        }

        private void ShowLetters()
        {
            Text head = InkUi.Label(letters, "Head", "습득 구결", 24, InkUi.Bronze, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 30, -24, 400, 34, 0f, 1f);
            if (known.Count == 0)
            {
                Text none = InkUi.Label(letters, "None", "습득 구결 없음.\n무공을 " + Invention.InsightStage + "성까지 수련하면 그 이름의 구결 습득.", 24, InkUi.Black, TextAnchor.UpperLeft);
                InkUi.Pin(none.gameObject, 0f, 1f, 30, -74, 700, 90, 0f, 1f);
            }

            // 이 종류에 꼭 필요한 갈래부터 갈래별로 모아 보인다.
            IReadOnlyList<MorphemeCategory> required = Invention.Required(kind);
            int Order(Morpheme m)
            {
                for (int i = 0; i < required.Count; i++) if (required[i] == m.Category) return i;
                return 10 + (int)m.Category;
            }
            known.Sort((a, b) => Order(a) != Order(b) ? Order(a).CompareTo(Order(b)) : a.Korean.CompareTo(b.Korean));
            int limit = Invention.LetterLimit(App.State.Realm);

            int rows = (known.Count + Columns - 1) / Columns;
            float shrink = rows > 4 ? 4f / rows : 1f;       // 글자가 늘어도 한 화면에 다 보인다
            for (int i = 0; i < known.Count; i++)
            {
                Morpheme letter = known[i];
                int at = chosen.IndexOf(letter);
                bool open = at >= 0 || Invention.WhyNot(chosen, letter, kind, limit) == null;
                Button card = InkUi.Button(letters, "Letter " + letter.Korean, "", 20, () =>
                {
                    if (!chosen.Remove(letter)) chosen.Add(letter);
                    Refresh();
                }, at >= 0);
                float height = CardHeight * shrink;
                InkUi.Pin(card.gameObject, 0f, 1f, 30 + i % Columns * (CardWidth + Gap), -72 - i / Columns * (height + Gap), CardWidth, height, 0f, 1f);
                card.interactable = open;
                Text hanja = InkUi.Label(card.transform, "Hanja", letter.Hanja.ToString(), (int)(46 * shrink), open ? InkUi.Gold : new Color(0.5f, 0.5f, 0.52f), TextAnchor.MiddleCenter);
                InkUi.Place(hanja.gameObject, 0, 0.42f, 1, 1, 0, 0, 0, 4);
                Text read = InkUi.Label(card.transform, "Read", letter.Korean + " · " + letter.Meaning + "\n" + KoreanNames.Of(letter.Category), (int)(18 * Mathf.Max(0.8f, shrink)), open ? InkUi.Paper : InkUi.Faint, TextAnchor.MiddleCenter);
                InkUi.Place(read.gameObject, 0, 0, 1, 0.46f, 2, 6, 2, 0);
            }

            var soon = new List<string>();
            foreach (LearnedArt art in App.State.Arts)
                if (art.Stage < Invention.InsightStage) soon.Add(art.Art.Name + " " + art.Stage + "성");
            if (soon.Count == 0) return;
            Text next = InkUi.Label(letters, "Soon", "습득 중 — " + string.Join(" · ", soon), 24, InkUi.Ash, TextAnchor.LowerLeft);
            InkUi.Place(next.gameObject, 0, 0, 1, 0, 30, 24, 30, -84);
        }

        private void ShowScroll()
        {
            for (int i = 0; i < Kinds.Length; i++)
            {
                ArtKind pick = Kinds[i].kind;
                Button tab = InkUi.Button(scroll, "Kind " + Kinds[i].label, Kinds[i].label, 30, () => { kind = pick; Refresh(); }, pick == kind);
                InkUi.Pin(tab.gameObject, 0f, 1f, 28 + i * 200, -20, 190, 64, 0f, 1f);
                RawImage mark = InkUi.Icon(tab.transform, i == 0 ? Glyph.Strike : i == 1 ? Glyph.Breathe : Glyph.Afterimage);
                InkUi.Pin(mark.gameObject, 0f, 0.5f, 22, 0, 40, 40, 0f, 0.5f);
                InkUi.Place(tab.transform.Find("Text").gameObject, 0, 0, 1, 1, 60, 2, 10, 2);
            }
            // 병기는 초식에만 딸린다. 종류 단추와 섞여 보이지 않게 이름표를 달고 작은 글씨로 아래에 둔다.
            if (kind == ArtKind.Attack)
            {
                Text held = InkUi.Label(scroll, "WeaponHead", "병기", 23, InkUi.Bronze, TextAnchor.MiddleLeft, true);
                InkUi.Pin(held.gameObject, 0f, 1f, 34, -98, 60, 40, 0f, 1f);
            }
            Image line = InkUi.Fill(scroll, "Rule", new Color(0f, 0f, 0f, 0.25f));
            InkUi.Place(line.gameObject, 0, 1, 1, 1, 30, -148, 30, 146);
            for (int i = 0; kind == ArtKind.Attack && i < weapons.Count; i++)
            {
                Discipline pick = weapons[i];
                bool on = pick == weapon;
                Button tab = InkUi.Button(scroll, "Weapon " + pick, (on ? "◆ " : "") + Describe.Weapon(pick), 22, () => { weapon = pick; Refresh(); }, on);
                InkUi.Pin(tab.gameObject, 0f, 1f, 96 + i * 100, -98, 94, 40, 0f, 1f);
            }

            MartialArt art = Invention.Compose(App.State, chosen, kind, weapon, out string problem);
            int limit = Invention.LetterLimit(App.State.Realm);
            bool own = art == null || Invention.IsOwn(art);
            var waiting = new Queue<string>();          // 아직 채우지 않은 필수 갈래
            foreach (MorphemeCategory need in Invention.Required(kind))
                if (!chosen.Exists(m => m.Category == need)) waiting.Enqueue(KoreanNames.Of(need));
            for (int i = 0; i < Mathf.Max(limit, chosen.Count); i++)
            {
                Image slot = InkUi.Panel(scroll, "Slot" + i, i < chosen.Count ? 1f : 0.45f, Cut.Card);
                InkUi.Pin(slot.gameObject, 0f, 1f, 30 + i * 142, -160, 132, 128, 0f, 1f);
                if (i >= chosen.Count)
                {
                    Text need = InkUi.Label(slot.transform, "Need", waiting.Count > 0 ? waiting.Dequeue() + "\n필수" : "자유", 21, InkUi.Paper, TextAnchor.MiddleCenter);
                    InkUi.Place(need.gameObject, 0, 0, 1, 1, 4, 4, 4, 4);
                    continue;
                }
                Text hanja = InkUi.Label(slot.transform, "Hanja", chosen[i].Hanja.ToString(), 76, i < limit ? InkUi.Gold : InkUi.Blood, TextAnchor.MiddleCenter);
                InkUi.Place(hanja.gameObject, 0, 0, 1, 1, 0, 22, 0, 0);
                int share = own ? Invention.ShareAt(i, chosen.Count) : 100;
                Text part = InkUi.Label(slot.transform, "Share", "힘 " + share + "%", 19, share > 100 ? InkUi.Jade : share < 100 ? InkUi.Blood : InkUi.Paper, TextAnchor.LowerCenter, true);
                InkUi.Place(part.gameObject, 0, 0, 1, 1, 0, 10, 0, 0);
            }

            string shown = chosen.Count == 0 ? "글자 선택 — 최대 " + limit + "자, 갈래마다 한 글자" : Invention.NameOf(chosen, kind);
            Text name = InkUi.Label(scroll, "Name", shown, chosen.Count == 0 ? 26 : 46, chosen.Count == 0 ? InkUi.Ash : InkUi.Black, TextAnchor.MiddleLeft, true);
            InkUi.Pin(name.gameObject, 0f, 1f, 32, -294, 580, 58, 0f, 1f);

            if (art != null) ShowPower(art);
            else
            {
                Text about = InkUi.Label(scroll, "About", chosen.Count > 0 ? problem : "앞에 둔 글자일수록 짙고, 끝에 둔 글자일수록 옅다. 같은 글자도 차례가 다르면 다른 무공이다.", 23, InkUi.Ash, TextAnchor.UpperLeft);
                InkUi.Place(about.gameObject, 0, 0, 1, 1, 34, 300, 30, 362);
            }

            ShowExamples();

            Button make = InkUi.Button(scroll, "Make", "창안 · " + Invention.Days + "일", 25, () =>
            {
                Made = Invention.Create(App.State, chosen, kind, weapon);
                done = true;
            }, true);
            InkUi.Pin(make.gameObject, 0f, 0f, 30, 30, 250, 64, 0f, 0f);
            make.interactable = art != null;
            Button clear = InkUi.Button(scroll, "Wipe", "초기화", 25, () => { chosen.Clear(); Refresh(); });
            InkUi.Pin(clear.gameObject, 0f, 0f, 476, 30, 130, 64, 0f, 0f);
            clear.interactable = chosen.Count > 0;
            Button swap = InkUi.Button(scroll, "Reverse", "차례 뒤집기", 25, () => { chosen.Reverse(); Refresh(); });
            InkUi.Pin(swap.gameObject, 0f, 0f, 290, 30, 176, 64, 0f, 0f);
            swap.interactable = chosen.Count > 1;
        }

        /// <summary>지어질 무공의 힘 — 두 줄로 늘어놓은 막대. 이득은 푸르고 대가는 붉다.</summary>
        private void ShowPower(MartialArt art)
        {
            const float wide = 290f, tall = 50f;
            float top = -356f;
            string from = !Invention.IsOwn(art) ? "옛 무공 복원   " + (art.IsWandererArt ? "강호" : art.School) : "";
            float x = 34f;
            if (art.QiCost > 0) x = InkUi.Chip(scroll, "기력 " + art.QiCost, x, top, InkUi.Bronze, 30f);
            if (from.Length > 0) InkUi.Chip(scroll, from, x, top, InkUi.Moss, 30f);
            if (art.QiCost > 0 || from.Length > 0) top -= 40f;
            List<StatAxisValue> axes = ArtScale.Of(art);
            for (int i = 0; i < axes.Count && i < 6; i++)
            {
                StatAxisValue axis = axes[i];
                bool cost = axis.Name == "기력소모" == axis.IsGain;
                float left = 34f + i % 2 * (wide + 18f), y = top - i / 2 * tall;
                Text name = InkUi.Label(scroll, "Axis", axis.Name, 21, InkUi.Black, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, left, y, 180, 30, 0f, 1f);
                Text value = InkUi.Label(scroll, "Value", axis.Text, 23, cost ? InkUi.Crimson : InkUi.Moss, TextAnchor.MiddleRight, true);
                InkUi.Pin(value.gameObject, 0f, 1f, left + wide - 130f, y, 122, 30, 0f, 1f);
                Stripe.Draw(scroll, "Power " + axis.Name, left, y - 31f, wide, 11f, Mathf.Max(0.05f, (float)System.Math.Abs(axis.Value) / ArtScale.Most(kind, axis.Name)), 0f, cost ? new Color(0.68f, 0.2f, 0.16f, 0.85f) : InkUi.Moss, Color.clear);
            }
        }

        /// <summary>지금 습득한 구결로 되는 조합들. 누르면 그대로 놓인다 — 무엇이 되는지 몰라 헤매지 않게.</summary>
        private void ShowExamples()
        {
            const int most = 6;
            var examples = new List<IReadOnlyList<Morpheme>>();
            foreach (MartialArt old in Invention.Revivable(App.State, kind)) if (examples.Count < 3) examples.Add(Invention.LettersOf(old));
            foreach (Morpheme a in known) foreach (Morpheme b in known)
            {
                if (examples.Count >= most || a == b) continue;
                var pair = new List<Morpheme> { a, b };
                MartialArt made = Invention.Compose(App.State, pair, kind, weapon, out _);
                if (made != null && App.State.Find(made.Name) == null && !examples.Exists(e => e.Count == 2 && Has(e, a) && Has(e, b))) examples.Add(pair);       // 차례만 다른 짝은 하나만. 뒤집기 단추가 있다
            }
            Text head = InkUi.Label(scroll, "ExampleHead", examples.Count > 0 ? "가능한 조합" : "가능한 조합 없음 — " + Missing(), 23, InkUi.Bronze, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 0f, 32, 236, 580, 34, 0f, 0f);
            for (int i = 0; i < examples.Count; i++)
            {
                IReadOnlyList<Morpheme> pick = examples[i];
                Button button = InkUi.Button(scroll, "Example" + i, Invention.NameOf(pick, kind), 22, () => { chosen.Clear(); chosen.AddRange(pick); Refresh(); });
                InkUi.Pin(button.gameObject, 0f, 0f, 30 + i % 3 * 196, 176 - i / 3 * 56, 186, 50, 0f, 0f);
            }
        }

        private static bool Has(IReadOnlyList<Morpheme> letters, Morpheme wanted)
        {
            foreach (Morpheme each in letters) if (each == wanted) return true;
            return false;
        }

        private string Missing()
        {
            var need = new List<string>();
            foreach (MorphemeCategory category in Invention.Required(kind)) if (!known.Exists(m => m.Category == category)) need.Add(KoreanNames.Of(category));
            return need.Count > 0 ? string.Join(" · ", need) + " 글자 필요" : "다른 글자 필요";
        }

        public IEnumerator Run()
        {
            while (!done) yield return null;
            if (Made == null) yield break;
            var birth = new BirthScene(App, Made.Art);
            yield return birth.Run();
            birth.Close();
        }
    }
}
