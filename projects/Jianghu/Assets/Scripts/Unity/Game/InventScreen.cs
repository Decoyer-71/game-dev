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

            Button close = InkUi.Button(Root, "CloseInvent", "그만둔다", 24, () => done = true);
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
                Text none = InkUi.Label(letters, "None", "아직 깨친 글자가 없다.\n무공 하나를 " + Invention.InsightStage + "성까지 익히면 그 이름의 글자를 깨친다.", 24, InkUi.Paper, TextAnchor.UpperLeft);
                InkUi.Pin(none.gameObject, 0f, 1f, 30, -74, 700, 90, 0f, 1f);
            }

            int rows = (known.Count + Columns - 1) / Columns;
            float shrink = rows > 4 ? 4f / rows : 1f;       // 글자가 늘어도 한 화면에 다 보인다
            for (int i = 0; i < known.Count; i++)
            {
                Morpheme letter = known[i];
                int at = chosen.IndexOf(letter);
                Button card = InkUi.Button(letters, "Letter " + letter.Korean, "", 20, () =>
                {
                    if (!chosen.Remove(letter)) chosen.Add(letter);
                    Refresh();
                }, at >= 0);
                float height = CardHeight * shrink;
                InkUi.Pin(card.gameObject, 0f, 1f, 30 + i % Columns * (CardWidth + Gap), -72 - i / Columns * (height + Gap), CardWidth, height, 0f, 1f);
                Text hanja = InkUi.Label(card.transform, "Hanja", letter.Hanja.ToString(), (int)(52 * shrink), InkUi.Gold, TextAnchor.MiddleCenter);
                InkUi.Place(hanja.gameObject, 0, 0.36f, 1, 1);
                Text read = InkUi.Label(card.transform, "Read", letter.Korean + " · " + letter.Meaning, 20, InkUi.Paper, TextAnchor.MiddleCenter);
                InkUi.Place(read.gameObject, 0, 0, 1, 0.38f, 2, 6, 2, 0);
            }

            var soon = new List<string>();
            foreach (LearnedArt art in App.State.Arts)
                if (art.Stage < Invention.InsightStage) soon.Add(art.Art.Name + " " + art.Stage + "성");
            if (soon.Count == 0) return;
            Text next = InkUi.Label(letters, "Soon", "아직 글자를 깨치지 못한 무공 — " + string.Join(" · ", soon), 24, InkUi.Faint, TextAnchor.LowerLeft);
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
            for (int i = 0; i < Mathf.Max(limit, chosen.Count); i++)
            {
                Image slot = InkUi.Panel(scroll, "Slot" + i, i < chosen.Count ? InkUi.Ink : new Color(1, 1, 1, 0.42f), "Glyph");
                InkUi.Pin(slot.gameObject, 0f, 1f, 30 + i * 142, -152, 132, 132, 0f, 1f);
                if (i >= chosen.Count) continue;
                Text hanja = InkUi.Label(slot.transform, "Hanja", chosen[i].Hanja.ToString(), 76, i < limit ? InkUi.Gold : InkUi.Blood, TextAnchor.MiddleCenter);
                InkUi.Place(hanja.gameObject, 0, 0, 1, 1, 0, 14, 0, 0);
            }

            string shown = chosen.Count == 0 ? "글자를 골라 이름을 짓는다" : Invention.NameOf(chosen, kind);
            Text name = InkUi.Label(scroll, "Name", shown, chosen.Count == 0 ? 26 : 46, chosen.Count == 0 ? InkUi.Faint : InkUi.Paper, TextAnchor.MiddleLeft, true);
            InkUi.Pin(name.gameObject, 0f, 1f, 32, -302, 580, 62, 0f, 1f);

            var lines = new List<string>();
            if (art != null)
            {
                lines.Add(ArtStatDeltaDisplay.Join(ArtStatDeltaDisplay.NonZeroAxes(art.Delta), "아무 힘도 실리지 않는 이름이다."));
                if (art.QiCost > 0) lines.Add("기력 " + art.QiCost + "을 쓴다.");
                if (!Invention.IsOwn(art)) lines.Add("옛사람이 먼저 지은 이름이다. " + (art.IsWandererArt ? "강호" : art.School) + "의 무공을 스스로 되살린다.");
            }
            else if (chosen.Count > 0) lines.Add(problem);
            lines.Add("");
            lines.Add("지금의 깨달음으로 " + limit + "자까지 이을 수 있다.");
            Text about = InkUi.Label(scroll, "About", string.Join("\n", lines), 24, art == null && chosen.Count > 0 ? InkUi.Faint : InkUi.Paper, TextAnchor.UpperLeft);
            InkUi.Place(about.gameObject, 0, 0, 1, 1, 34, 116, 30, 376);

            Button make = InkUi.Button(scroll, "Make", "짓는다 — " + Invention.Days + "일", 25, () =>
            {
                Made = Invention.Create(App.State, chosen, kind, weapon);
                App.Announce(new[] { "새 무공을 지었다 — " + Made.Art.Name });
                done = true;
            }, true);
            InkUi.Pin(make.gameObject, 0f, 0f, 30, 34, 280, 64, 0f, 0f);
            make.interactable = art != null;
            Button clear = InkUi.Button(scroll, "Wipe", "지운다", 25, () => { chosen.Clear(); Refresh(); });
            InkUi.Pin(clear.gameObject, 0f, 0f, 324, 34, 160, 64, 0f, 0f);
            clear.interactable = chosen.Count > 0;
        }

        public IEnumerator Run()
        {
            while (!done) yield return null;
        }
    }
}
