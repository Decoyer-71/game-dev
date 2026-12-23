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
    /// <summary>창안 화면 — 왼쪽의 깨친 글자를 눌러 이으면, 오른쪽에 그 이름의 무공이 떠오른다.</summary>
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

            Image dim = InkUi.Fill(Root, "Dim", new Color(0.025f, 0.04f, 0.09f, 0.62f), true);
            InkUi.Place(dim.gameObject, 0, 0, 1, 1);
            Text title = InkUi.Label(Root, "Title", "창안", 46, InkUi.Gold, TextAnchor.MiddleLeft, true).Outlined();
            InkUi.Pin(title.gameObject, 0f, 1f, 78, -22, 400, 64, 0f, 1f);

            Image left = InkUi.Panel(Root, "Letters", InkUi.InkSoft, "Jade");
            InkUi.Place(left.gameObject, 0, 0, 0.55f, 1, 60, 40, 10, 116);
            letters = InkUi.Group(left.transform, "Cards").transform;
            Image right = InkUi.Panel(Root, "Scroll", InkUi.Ink);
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
            Text head = InkUi.Label(letters, "Head", "깨친 글자", 24, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 30, -24, 400, 34, 0f, 1f);
            if (known.Count == 0)
            {
                Text none = InkUi.Label(letters, "None", "깨친 글자 없음.\n무공을 " + Invention.InsightStage + "성까지 수련하면 그 이름의 글자를 깨친다.", 24, InkUi.Paper, TextAnchor.UpperLeft);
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
            Text next = InkUi.Label(letters, "Soon", "깨치는 중 — " + string.Join(" · ", soon), 24, InkUi.Faint, TextAnchor.LowerLeft);
            InkUi.Place(next.gameObject, 0, 0, 1, 0, 30, 24, 30, -84);
        }

        private void ShowScroll()
        {
            for (int i = 0; i < Kinds.Length; i++)
            {
                ArtKind pick = Kinds[i].kind;
                Button tab = InkUi.Button(scroll, "Kind " + Kinds[i].label, Kinds[i].label, 24, () => { kind = pick; Refresh(); }, pick == kind);
                InkUi.Pin(tab.gameObject, 0f, 1f, 30 + i * 132, -26, 122, 52, 0f, 1f);
            }
            for (int i = 0; kind == ArtKind.Attack && i < weapons.Count; i++)
            {
                Discipline pick = weapons[i];
                Button tab = InkUi.Button(scroll, "Weapon " + pick, Describe.Weapon(pick), 24, () => { weapon = pick; Refresh(); }, pick == weapon);
                InkUi.Pin(tab.gameObject, 0f, 1f, 30 + i * 100, -88, 92, 46, 0f, 1f);
            }

            MartialArt art = Invention.Compose(App.State, chosen, kind, weapon, out string problem);
            int limit = Invention.LetterLimit(App.State.Realm);
            var waiting = new Queue<string>();          // 아직 채우지 않은 필수 갈래
            foreach (MorphemeCategory need in Invention.Required(kind))
                if (!chosen.Exists(m => m.Category == need)) waiting.Enqueue(KoreanNames.Of(need));
            for (int i = 0; i < Mathf.Max(limit, chosen.Count); i++)
            {
                Image slot = InkUi.Panel(scroll, "Slot" + i, i < chosen.Count ? InkUi.Ink : new Color(1, 1, 1, 0.42f), "Glyph");
                InkUi.Pin(slot.gameObject, 0f, 1f, 30 + i * 142, -152, 132, 132, 0f, 1f);
                if (i >= chosen.Count)
                {
                    Text need = InkUi.Label(slot.transform, "Need", waiting.Count > 0 ? waiting.Dequeue() + "\n필수" : "자유", 21, InkUi.Paper, TextAnchor.MiddleCenter);
                    InkUi.Place(need.gameObject, 0, 0, 1, 1, 4, 4, 4, 4);
                    continue;
                }
                Text hanja = InkUi.Label(slot.transform, "Hanja", chosen[i].Hanja.ToString(), 76, i < limit ? InkUi.Gold : InkUi.Blood, TextAnchor.MiddleCenter);
                InkUi.Place(hanja.gameObject, 0, 0, 1, 1, 0, 14, 0, 0);
            }

            string shown = chosen.Count == 0 ? "글자 선택 — 최대 " + limit + "자, 갈래마다 한 글자" : Invention.NameOf(chosen, kind);
            Text name = InkUi.Label(scroll, "Name", shown, chosen.Count == 0 ? 26 : 46, chosen.Count == 0 ? InkUi.Faint : InkUi.Paper, TextAnchor.MiddleLeft, true);
            InkUi.Pin(name.gameObject, 0f, 1f, 32, -302, 580, 62, 0f, 1f);

            var lines = new List<string>();
            if (art != null)
            {
                lines.Add(ArtStatDeltaDisplay.Join(ArtStatDeltaDisplay.NonZeroAxes(art.Delta), "효과 없음"));
                if (art.QiCost > 0) lines.Add("기력 소모 " + art.QiCost);
                if (!Invention.IsOwn(art)) lines.Add("옛 무공 복원 — " + (art.IsWandererArt ? "강호" : art.School) + "의 무공");
            }
            else if (chosen.Count > 0) lines.Add(problem);
            Text about = InkUi.Label(scroll, "About", string.Join("\n", lines), 24, art == null && chosen.Count > 0 ? InkUi.Faint : InkUi.Paper, TextAnchor.UpperLeft);
            InkUi.Place(about.gameObject, 0, 0, 1, 1, 34, 116, 30, 376);

            ShowExamples();

            Button make = InkUi.Button(scroll, "Make", "창안 · " + Invention.Days + "일", 25, () =>
            {
                Made = Invention.Create(App.State, chosen, kind, weapon);
                App.Announce(new[] { "창안 — " + Made.Art.Name });
                done = true;
            }, true);
            InkUi.Pin(make.gameObject, 0f, 0f, 30, 34, 280, 64, 0f, 0f);
            make.interactable = art != null;
            Button clear = InkUi.Button(scroll, "Wipe", "초기화", 25, () => { chosen.Clear(); Refresh(); });
            InkUi.Pin(clear.gameObject, 0f, 0f, 324, 34, 160, 64, 0f, 0f);
            clear.interactable = chosen.Count > 0;
        }

        /// <summary>지금 깨친 글자로 되는 조합들. 누르면 그대로 놓인다 — 무엇이 되는지 몰라 헤매지 않게.</summary>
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
                if (made != null && App.State.Find(made.Name) == null && !examples.Exists(e => Invention.NameOf(e, kind) == made.Name)) examples.Add(pair);
            }
            Text head = InkUi.Label(scroll, "ExampleHead", examples.Count > 0 ? "가능한 조합" : "가능한 조합 없음 — " + Missing(), 23, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 0f, 32, 236, 580, 34, 0f, 0f);
            for (int i = 0; i < examples.Count; i++)
            {
                IReadOnlyList<Morpheme> pick = examples[i];
                Button button = InkUi.Button(scroll, "Example" + i, Invention.NameOf(pick, kind), 22, () => { chosen.Clear(); chosen.AddRange(pick); Refresh(); });
                InkUi.Pin(button.gameObject, 0f, 0f, 30 + i % 3 * 196, 176 - i / 3 * 56, 186, 50, 0f, 0f);
            }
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
        }
    }
}
