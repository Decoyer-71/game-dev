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
    /// <summary>
    /// 창안 화면 — 왼쪽의 습득한 구결을 눌러 이으면, 오른쪽에 그 이름의 무공이 떠오른다.
    /// 왼쪽은 두 갈래다. 글자를 하나씩 잇는 「습득 구결」과, 지을 수 있는 무공을 모두 펼쳐 놓고 고르는 「가능한 조합」(InventScreen.Recipes.cs).
    /// </summary>
    internal sealed partial class InventScreen : GameScreen
    {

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
            ShowTabs();
            if (browsing) ShowRecipes(); else ShowLetters();
            ShowScroll();
        }

        private void ShowLetters()
        {
            if (known.Count == 0)
            {
                Text none = InkUi.Label(letters, "None", "습득 구결 없음\n무공 " + Invention.InsightStage + "성에 그 이름의 구결 습득", 24, InkUi.Black, TextAnchor.UpperLeft);
                InkUi.Pin(none.gameObject, 0f, 1f, 30, -96, 700, 90, 0f, 1f);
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

            // 활자 한 벌을 상자에 고르게 늘어놓는다. 많아지면 작아지고, 아주 작으면 뜻은 커서를 올렸을 때만 읽힌다.
            var soon = new List<string>();
            foreach (LearnedArt art in App.State.Arts)
                if (art.Stage < Invention.InsightStage) soon.Add(art.Art.Name + " " + art.Stage + "성");
            Text line = InkUi.Label(letters, "Soon", soon.Count == 0 ? "" : "습득 중   " + string.Join(" · ", soon), 24, InkUi.Ash, TextAnchor.MiddleLeft).Fit(740f);
            InkUi.Pin(line.gameObject, 0f, 0f, 34, 22, 740, 40, 0f, 0f);
            const float gap = 14f, read = 40f;
            float size = TypeCase.SizeFor(known.Count, 746f, 572f, gap, read, out int columns);
            for (int i = 0; i < known.Count; i++)
            {
                Morpheme letter = known[i];
                bool on = chosen.Contains(letter);
                string blocked = on ? null : Invention.WhyNot(chosen, letter, kind, limit);
                float x = 34f + i % columns * (size + gap), y = -92f - i / columns * (size + read);
                Button block = TypeCase.Block(letters, "Letter " + letter.Korean, letter.Hanja, on, x, y, size, () =>
                {
                    if (!chosen.Remove(letter)) chosen.Add(letter);
                    Refresh();
                }, blocked == null);
                Caption.On(block.gameObject, line, TypeCase.Tale(letter) + (blocked != null ? "   " + blocked : ""), blocked != null ? InkUi.Crimson : InkUi.Black);
                Text word = InkUi.Label(letters, "Read", size >= 72f ? letter.Korean + " · " + letter.Meaning : letter.Korean.ToString(), 18, blocked == null ? InkUi.Black : InkUi.Ash, TextAnchor.MiddleCenter, on).Fit(size + gap - 4f, 12);
                InkUi.Pin(word.gameObject, 0f, 1f, x + size * 0.5f, y - size - 2f, size + gap, 28, 0.5f, 1f);
            }
        }

        private void ShowScroll()
        {
            for (int i = 0; i < Kinds.Length; i++)
            {
                ArtKind pick = Kinds[i].kind;
                Button tab = InkUi.Button(scroll, "Kind " + Kinds[i].label, Kinds[i].label, 30, () => { Turn(pick); Refresh(); }, pick == kind);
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
            int seats = Mathf.Max(limit, chosen.Count);
            float hole = Mathf.Min(128f, 572f / seats);
            for (int i = 0; i < seats; i++)
            {
                // 빈 홈이 나란히 파인 판에 활자가 차례로 꽂힌다. 꽂힌 활자를 누르면 힘이 같은 다른 글자로 바뀐다 — 이름을 고르는 자리다.
                int seat = i;
                float x = 34f + i * (hole + 4f), y = -162f;
                RawImage empty = Relics.Type(scroll, "Hole" + i, "", false, 0);
                InkUi.Pin(empty.gameObject, 0f, 1f, x, y, hole, hole, 0f, 1f);
                if (i >= chosen.Count)
                {
                    bool must = waiting.Count > 0;
                    Text need = InkUi.Label(scroll, "Need", must ? waiting.Dequeue() : "자유", 20, must ? InkUi.Crimson : InkUi.Ash, TextAnchor.MiddleCenter, must).Fit(hole);
                    InkUi.Pin(need.gameObject, 0f, 1f, x, y - hole, hole, 30, 0f, 1f);
                    continue;
                }
                List<Morpheme> same = known.FindAll(each => Invention.IsSame(each, chosen[seat]));
                TypeCase.Block(scroll, "Slot" + i, chosen[i].Hanja, true, x, y + 5f, hole, () => { chosen[seat] = same[(same.IndexOf(chosen[seat]) + 1) % same.Count]; Refresh(); }).enabled = same.Count > 1;
                int share = own ? Invention.ShareAt(i, chosen.Count) : 100;
                Text read = InkUi.Label(scroll, "Read", chosen[i].Korean + "  힘 " + share + "%" + (same.Count > 1 ? "  " + (same.IndexOf(chosen[i]) + 1) + "/" + same.Count : ""), 19, i >= limit ? InkUi.Blood : share > 100 ? InkUi.Moss : share < 100 ? InkUi.Crimson : InkUi.Black, TextAnchor.MiddleCenter, true).Fit(hole, 13);
                InkUi.Pin(read.gameObject, 0f, 1f, x, y - hole, hole, 30, 0f, 1f);
            }

            string shown = chosen.Count == 0 ? "" : Invention.NameOf(chosen, kind);
            Text name = InkUi.Label(scroll, "Name", shown, 46, InkUi.Black, TextAnchor.MiddleLeft, true).Fit(580f);
            InkUi.Pin(name.gameObject, 0f, 1f, 32, -324, 580, 58, 0f, 1f);

            if (art != null) ShowPower(art);
            else if (chosen.Count > 0)
            {
                Text about = InkUi.Label(scroll, "About", problem, 23, InkUi.Ash, TextAnchor.UpperLeft);
                InkUi.Place(about.gameObject, 0, 0, 1, 1, 34, 110, 30, 390);
            }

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
            float top = -386f;
            string from = !Invention.IsOwn(art) ? "옛 무공 복원   " + (art.IsWandererArt ? "강호" : art.School) : "";
            float x = 34f;
            Transform chips = InkUi.Pin(InkUi.Group(scroll, "Chips"), 0f, 1f, 0, top, 620, 30, 0f, 1f);
            if (kind == ArtKind.Attack) x = InkUi.Chip(chips, "위력 " + PowerOf(art), x, 0, InkUi.Crimson, 30f);
            if (art.QiCost > 0) x = InkUi.Chip(chips, "기력 " + art.QiCost, x, 0, InkUi.Bronze, 30f);
            if (from.Length > 0) InkUi.Chip(chips, from, x, 0, InkUi.Moss, 30f);
            if (x > 34f || from.Length > 0) top -= 40f;
            List<StatAxisValue> axes = ArtScale.Of(art);
            for (int i = 0; i < axes.Count && i < 6; i++)
            {
                StatAxisValue axis = axes[i];
                bool cost = axis.Name == "기력소모" == axis.IsGain;
                float left = 34f + i % 2 * (wide + 18f), y = top - i / 2 * tall;
                Text name = InkUi.Label(scroll, "Axis", axis.Name, 21, InkUi.Black, TextAnchor.MiddleLeft, true).Fit(160f);
                InkUi.Pin(name.gameObject, 0f, 1f, left, y, 180, 30, 0f, 1f);
                Text value = InkUi.Label(scroll, "Value", axis.Text, 23, cost ? InkUi.Crimson : InkUi.Moss, TextAnchor.MiddleRight, true);
                InkUi.Pin(value.gameObject, 0f, 1f, left + wide - 130f, y, 122, 30, 0f, 1f);
                Stripe.Draw(scroll, "Power " + axis.Name, left, y - 31f, wide, 11f, Mathf.Max(0.05f, (float)System.Math.Abs(axis.Value) / ArtScale.Most(kind, axis.Name)), 0f, cost ? new Color(0.68f, 0.2f, 0.16f, 0.85f) : InkUi.Moss, Color.clear);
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
            if (Made == null) yield break;
            var birth = new BirthScene(App, Made.Art);
            yield return birth.Run();
            birth.Close();
        }
    }
}
