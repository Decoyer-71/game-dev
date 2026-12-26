using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>적의 자세를 그리는 법. 싸움 화면과 채비 화면이 같은 그림과 색을 쓴다.</summary>
    internal static class StanceLook
    {
        public static readonly FoeStance[] All = { FoeStance.Guard, FoeStance.Flow, FoeStance.Press };

        public static Color ColorOf(FoeStance stance) =>
            stance == FoeStance.Guard ? new Color(0.55f, 0.74f, 0.95f) : stance == FoeStance.Flow ? InkUi.Jade : new Color(0.97f, 0.52f, 0.36f);

        public static Glyph GlyphOf(FoeStance stance) =>
            stance == FoeStance.Guard ? Glyph.Guard : stance == FoeStance.Flow ? Glyph.Dodge : Glyph.Strike;
    }

    /// <summary>
    /// 초식 순서 — 비급을 붉은 실에 꿰어 놓았다. 왼쪽부터 보고 때가 맞는 첫 초식이 나간다. 싸움을 앞두면 왼쪽에 적의 초식과 자세가 보인다.
    /// 이길지 질지는 말해 주지 않는다. 적을 읽고 짜는 것이 사람의 일이다.
    /// </summary>
    internal sealed class OrderScreen : GameScreen, IVisit
    {
        private readonly IReadOnlyList<LiveFoe> foes;
        private readonly IReadOnlyList<string> looks;
        private readonly Transform left, right;
        private readonly bool together;

        /// <summary>지금 누구의 순서를 짜는가. 전투 준비에서는 함께 나서는 동료로 바꿔 가며 정한다.</summary>
        private Trainee who;
        private JourneyState Mine => who.Body;

        private bool done, picking, asking;

        /// <summary>오른쪽에 편성을 펴 두었는가. 아니면 초식 순서다. 동료와 나서는 싸움은 편성부터 본다.</summary>
        private bool lining;

        private bool Fighting => foes != null;

        /// <param name="of">누구의 순서인가. 비우면 나다.</param>
        /// <param name="together">동료와 함께 나서는 싸움이다.</param>
        /// <param name="foes">맞붙을 적. 무공 화면에서 열었으면 null 이고, 그때는 자세의 상성만 보인다.</param>
        public OrderScreen(GameApp app, IReadOnlyList<LiveFoe> foes = null, IReadOnlyList<string> looks = null, bool together = false, Trainee of = null, Surprise surprise = Surprise.None) : base(app, "Order")
        {
            this.together = together;
            lining = together && foes != null;
            who = of ?? Trainee.Me(app);
            this.foes = foes;
            this.looks = looks;
            if (Fighting) InkUi.Place(InkUi.Fill(Root, "Dim", new Color(0.02f, 0.02f, 0.025f, 0.72f), true).gameObject, 0, 0, 1, 1);
            else InkUi.Page(Root);
            InkUi.Heading(Root, Fighting ? "전투 준비" : of?.Mate == null ? "초식 순서" : "초식 순서 · " + of.Name);

            if (surprise != Surprise.None)
            {
                bool ours = surprise == Surprise.Ours;
                Shard mark = InkUi.Panel(Root, "Surprise", 0.92f, Cut.Slab);
                InkUi.Pin(mark.gameObject, 0f, 1f, 330, -34, 560, 56, 0f, 1f);
                Text word = InkUi.Label(mark.transform, "Word", ours ? "기습 성공" : "기습당함", 28, ours ? InkUi.Gold : new Color(1f, 0.45f, 0.36f), TextAnchor.MiddleLeft, true);
                InkUi.Pin(word.gameObject, 0f, 0.5f, 28, 0, 170, 44, 0f, 0.5f);
                Text rule = InkUi.Label(mark.transform, "Rule", ours ? "적은 상처 입고 첫 차례 상실" : "우리 편 첫 차례 상실", 23, InkUi.Paper, TextAnchor.MiddleLeft);
                InkUi.Pin(rule.gameObject, 0f, 0.5f, 196, 0, 350, 44, 0f, 0.5f);
            }
            left = Sheet("Left", 0f, 0.46f, 40, 10);
            right = Sheet("Mine", 0.46f, 1f, 10, 40);
            Button go = InkUi.Button(Root, Fighting ? "Engage" : "CloseOrder", Fighting ? "전투 개시" : "닫기", 28, () => done = true, Fighting);
            InkUi.Pin(go.gameObject, 1f, 1f, -40, -30, Fighting ? 300 : 180, 62, 1f, 1f);
            if (Fighting) InkUi.Pin(InkUi.Key(go.transform, "Space", 24f), 1f, 0.5f, -16, 0, 66, 24, 1f, 0.5f);
            Button guide = InkUi.Button(Root, "Guidebook", "전투 가이드", 25, () => asking = true);
            InkUi.Pin(guide.gameObject, 1f, 1f, Fighting ? -360 : -240, -30, 220, 62, 1f, 1f);
            Refresh();
        }

        private Transform Sheet(string name, float x0, float x1, float a, float b)
        {
            Image back = InkUi.Panel(Root, name, 0.94f, Cut.Slab);
            InkUi.Place(back.gameObject, x0, 0, x1, 1, a, 34, b, 118);
            return InkUi.Place(InkUi.Group(back.transform, "Body"), 0, 0, 1, 1, 34, 26, 34, 26);
        }

        private void Refresh()
        {
            picking = false;
            UiFactory.Clear(left);
            UiFactory.Clear(right);
            if (Fighting) ShowFoes(); else ShowChart();
            ShowRight();
        }

        private void ShowRight()
        {
            if (lining) FormationPanel.Show(right, App, foes, Refresh); else ShowOrder();
            if (!together || !Fighting) return;
            for (int i = 0; i < 2; i++)
            {
                bool line = i == 0;
                Button tab = InkUi.Button(right, line ? "TabLine" : "TabOrder", line ? "편성" : "초식 순서", 25, () => { lining = line; Refresh(); }, lining == line);
                InkUi.Pin(tab.gameObject, 0f, 1f, line ? 0 : 158, 8, line ? 150 : 190, 50, 0f, 1f);
            }
        }

        private static Text Head(Transform parent, string text)
        {
            Text head = InkUi.Label(parent, "Head", text, 27, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 4, 0, 560, 38, 0f, 1f);
            return head;
        }

        // ─────────────── 적 ───────────────

        /// <summary>지금 들고 있는 초식들의 형. 적의 약점과 맞으면 환하게 보인다.</summary>
        private readonly HashSet<string> ready = new HashSet<string>();

        private void ShowFoes()
        {
            Head(left, "상대");
            Text legend = InkUi.Label(left, "Legend", "자세 밑 글자가 그 자세의 약점", 21, InkUi.Faint, TextAnchor.MiddleRight);
            InkUi.Pin(legend.gameObject, 1f, 1f, -6, 0, 420, 38, 1f, 1f);
            ready.Clear();
            foreach (LearnedArt art in Mine.Arts) if (Mine.IsWorn(art) && CrisisRule.FormOf(art.Art) is Morpheme form) ready.Add(form.Meaning);
            float tall = Mathf.Min(224f, 640f / foes.Count);
            BattleRow[] rows = together ? FormationRule.RowsOf(foes) : null;
            for (int i = 0; i < foes.Count; i++)
            {
                LiveFoe foe = foes[i];
                Transform row = InkUi.Pin(InkUi.Group(left, "Foe" + i), 0f, 1f, 0, -52 - i * tall, 640, tall - 12, 0f, 1f);
                Texture2D bust = DotSheet.LoadPortrait(looks[i]);
                RawImage face = InkUi.Picture(row, "Face", bust != null ? bust : DotSheet.LoadFace(looks[i]));
                face.enabled = face.texture != null;
                float size = Mathf.Min(176f, tall - 16f);
                InkUi.Pin(face.gameObject, 0f, 1f, 0, -4, size, size, 0f, 1f);
                if (bust != null) face.uvRect = new Rect(1f, 1f - (float)bust.width / bust.height * 0.86f, -1f, (float)bust.width / bust.height * 0.86f);   // 흉상의 위쪽만

                float x = size + 22f;
                Text name = InkUi.Label(row, "Name", foe.Fighter.Name, 28, InkUi.Paper, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, x, -2, 400, 38, 0f, 1f);
                LearnedArt art = foe.Fighter.Loadout.Attack;
                Text uses = InkUi.Label(row, "Uses", art == null ? "" : art.Art.Name + (rows == null ? "" : art.Art.PreferredRow == BattleRow.Rear ? " · 뒷줄 조준" : " · 앞줄 조준"), rows == null ? 23 : 20, InkUi.Faint, TextAnchor.MiddleRight);
                InkUi.Pin(uses.gameObject, 1f, 1f, -6, -2, 260, 38, 1f, 1f);
                if (rows != null) InkUi.Chip(row, rows[i] == BattleRow.Rear ? "뒷줄" : "앞줄", x + name.preferredWidth + 16f, tall - 48f, rows[i] == BattleRow.Rear ? InkUi.Sky : InkUi.Gold, 28f);

                // 자세가 도는 차례. 아래 패는 그 자세에 잘 듣는 형이다.
                // 차례가 길면 잇달아 같은 자세를 한 번만 적고 몇 번인지 센다
                var runs = new List<(FoeStance stance, int times)>();
                foreach (FoeStance stance in foe.Stances)
                    if (foe.Stances.Count > 3 && runs.Count > 0 && runs[runs.Count - 1].stance == stance) runs[runs.Count - 1] = (stance, runs[runs.Count - 1].times + 1);
                    else runs.Add((stance, 1));
                float step = (640f - x) / Mathf.Max(foe.Stances.Count > 3 ? 2 : 3, runs.Count);
                for (int s = 0; s < runs.Count; s++) Stance(row, runs[s].stance, runs[s].times, x + s * step, -46f, step, tall > 190f);
            }
        }

        private static readonly string[] Times = { "", "", "두 번", "세 번", "네 번", "다섯 번", "여섯 번", "여러 번" };

        private void Stance(Transform parent, FoeStance stance, int times, float x, float y, float width, bool roomy)
        {
            Color color = StanceLook.ColorOf(stance);
            RawImage icon = InkUi.Icon(parent, StanceLook.GlyphOf(stance));
            icon.color = color;
            InkUi.Pin(icon.gameObject, 0f, 1f, x - 6f, y, 46, 46, 0f, 1f);
            Text word = InkUi.Label(parent, "Stance", StanceRule.NameOf(stance) + (times > 1 ? " " + Times[Mathf.Min(times, Times.Length - 1)] : ""), width < 130f ? 20 : 23, color, TextAnchor.MiddleLeft, true);
            word.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(word.gameObject, 0f, 1f, x + 40f, y - 5f, width - 40f, 36, 0f, 1f);
            IReadOnlyList<string> forms = StanceRule.FormsAgainst(stance);
            for (int f = 0; f < forms.Count; f++) Word(parent, forms[f], x + (roomy ? 0f : f * 62f), y - 54f - (roomy ? f * 38f : 0f), ready.Contains(forms[f]) ? InkUi.Gold : InkUi.Faint);
        }

        /// <summary>왼쪽 위를 기준으로 놓는 패. 다음 패가 설 x 를 돌려준다.</summary>
        private static float Word(Transform parent, string word, float x, float y, Color color)
        {
            float next = InkUi.Chip(parent, word, x, 0f, color, 30f);
            RectTransform chip = (RectTransform)parent.GetChild(parent.childCount - 1);
            InkUi.Pin(chip.gameObject, 0f, 1f, x, y, chip.sizeDelta.x, 30f, 0f, 1f);
            return next;
        }

        private void ShowChart()
        {
            Head(left, "적의 자세");
            for (int i = 0; i < StanceLook.All.Length; i++)
            {
                FoeStance stance = StanceLook.All[i];
                Transform row = InkUi.Pin(InkUi.Group(left, "Chart" + i), 0f, 1f, 0, -66 - i * 176, 640, 160, 0f, 1f);
                Color color = StanceLook.ColorOf(stance);
                RawImage icon = InkUi.Icon(row, StanceLook.GlyphOf(stance));
                icon.color = color;
                InkUi.Pin(icon.gameObject, 0f, 1f, 0, 0, 84, 84, 0f, 1f);
                Text name = InkUi.Label(row, "Name", StanceRule.NameOf(stance), 32, color, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, 100, -4, 300, 42, 0f, 1f);
                Text how = InkUi.Label(row, "How", stance == FoeStance.Guard ? "버티고 서서 받아 내는 자세"
                    : stance == FoeStance.Flow ? "힘을 비껴 보내는 자세" : "막을 생각 없이 밀고 드는 자세", 23, InkUi.Paper);
                InkUi.Pin(how.gameObject, 0f, 1f, 100, -48, 540, 34, 0f, 1f);
                float x = Tag(row, "약점", 100f);
                foreach (string form in StanceRule.FormsAgainst(stance)) x = Word(row, form, x, -92f, InkUi.Gold);
                x = Tag(row, "막히는 형", x + 26f);
                foreach (string form in StanceRule.FormsStoppedBy(stance)) x = Word(row, form, x, -92f, InkUi.Faint);
            }
        }

        private static float Tag(Transform row, string word, float x)
        {
            Text tag = InkUi.Label(row, "Tag", word, 22, InkUi.Faint);
            float wide = tag.preferredWidth + 14f;
            InkUi.Pin(tag.gameObject, 0f, 1f, x, -92f, wide, 30f, 0f, 1f);
            return x + wide;
        }

        // ─────────────── 내 순서 ───────────────

        private const float Column = 242f, Gap = 7f, BookSize = 124f;

        private void ShowOrder()
        {
            if (!together || !Fighting) Head(right, "초식 순서");
            if (Fighting) People();
            IReadOnlyList<Tactic> lines = Mine.Tactics;
            bool more = lines.Count < JourneyState.MaxTactics && Spare().Count > 0;
            int all = lines.Count + (more ? 1 : 0) + 1;
            float x = (740f - all * Column - (all - 1) * Gap) * 0.5f, first = x;
            var books = new List<(LearnedArt art, float x)>();
            for (int i = 0; i < lines.Count; i++)
            {
                int index = i;
                Tactic line = lines[i];
                Volume(x, "When" + i, TacticRule.NameOf(line.Whens), () => PickWhen(index), line.Art, "Pick" + i, () => PickArt(index));
                books.Add((line.Art, x));
                Button drop = InkUi.Button(right, "Drop" + i, "빼기", 20, () => { Mine.ClearTactic(index); Refresh(); });
                InkUi.Pin(drop.gameObject, 0f, 1f, x + (lines.Count == 2 ? 38f : 80f), -464, 80, 40, 0f, 1f);
                if (lines.Count == 2)
                {
                    Button swap = InkUi.Button(right, "Swap" + i, i == 0 ? "뒤" : "앞", 20, () => { Mine.SwapTactics(); Refresh(); });
                    InkUi.Pin(swap.gameObject, 0f, 1f, x + 124f, -464, 80, 40, 0f, 1f);
                }
                x += Column + Gap;
            }
            if (more)
            {
                Button add = InkUi.Button(right, "Add", "초식 더하기", 25, () => PickArt(lines.Count));
                InkUi.Pin(add.gameObject, 0f, 1f, x, -162, Column, 296, 0f, 1f);
                InkUi.Place(add.transform.Find("Text").gameObject, 0, 0, 1, 0, 14, 116, 14, -160);
                books.Add((null, x));
                x += Column + Gap;
            }
            LearnedArt plain = Mine.EquippedIn(ArtKind.Attack);
            Volume(x, "WhenElse", "그 밖의 모든 때", null, plain, "PickBase", () => PickArt(-1));
            books.Add((plain, x));
            String(first, books);
            SetBand.Draw(right, Mine, 0f, 66f, 740f);
            Text foot = InkUi.Label(right, "Foot", "왼쪽부터 때가 맞는 첫 초식 발동 · 강공 절초와 반격은 맨 끝 초식\n치는 힘은 그때 초식의 구결 · 회피와 막기, 반격, 기력 회복은 맨 끝 초식의 구결", 20, InkUi.Faint);
            InkUi.Pin(foot.gameObject, 0f, 0f, 4, 0, 740, 58, 0f, 0f);
        }

        /// <summary>책들을 꿴 붉은 실과 그 위의 비급. 실은 표지의 매듭 높이를 지나므로 책을 묶은 끈이 이어진 것처럼 보인다.</summary>
        private void String(float from, List<(LearnedArt art, float x)> books)
        {
            const float top = -172f, knot = top - BookSize * 0.43f;
            float to = books[books.Count - 1].x + Column * 0.5f;
            if (books.Count > 1)
            {
                InkUi.Pin(InkUi.Fill(right, "ThreadEdge", new Color(0.12f, 0.03f, 0.02f)).gameObject, 0f, 1f, from + 8f, knot, to - from - 8f, 9f, 0f, 0.5f);
                InkUi.Pin(InkUi.Fill(right, "Thread", new Color(0.91f, 0.11f, 0.07f)).gameObject, 0f, 1f, from + 8f, knot, to - from - 8f, 4f, 0f, 0.5f);
            }
            foreach ((LearnedArt art, float x) in books) Book(right, art, x + (Column - BookSize) * 0.5f, top, BookSize);
        }

        /// <summary>초식 하나는 비급 한 권이다. 구결 세트가 서면 인주 묻은 활자가 표지에 눌린다. 든 것이 없으면 빈 활자 칸이다.</summary>
        private void Book(Transform parent, LearnedArt art, float x, float y, float size)
        {
            RawImage book = art == null ? Relics.Type(parent, "NoBook", "", false, 0) : Relics.Show(parent, "Book", RelicKind.Book, art.Art.Secret != null ? 3 : (int)art.Art.Kind);
            InkUi.Pin(book.gameObject, 0f, 1f, x, y, size, size, 0f, 1f);
            ElementSet set = art == null ? null : SetBand.Standing(Mine, art.Art);
            if (set == null) return;
            float stamp = Mathf.Max(34f, size * 0.4f);
            InkUi.Pin(SetBand.Stamp(book.transform, set, stamp).gameObject, 1f, 0f, stamp * 0.25f, 0, stamp, stamp, 1f, 0f);
        }

        /// <summary>함께 나서는 사람들의 얼굴. 탭 옆에 서고, 누르거나 [Q] [E] 로 바꿔 가며 저마다의 순서를 짠다.</summary>
        private void People()
        {
            if (!together) return;
            var all = new List<Trainee> { Trainee.Me(App) };
            foreach (Companion mate in App.Library.Party(App.State)) all.Add(Trainee.Of(App, mate));
            int at = Mathf.Max(0, all.FindIndex(who.Is));
            who = all[at];
            if (all.Count < 2) return;
            const float tall = 50f, whole = 386f, key = 26f;
            Transform row = InkUi.Pin(InkUi.Group(right, "People"), 1f, 1f, 0, 8, whole, tall, 1f, 1f);
            InkUi.PinKey(row, "Q", 20f, 0f, 0.5f, 10, 0);
            InkUi.PinKey(row, "E", 20f, 1f, 0.5f, -10, 0);
            void Turn(Trainee to) { who = to; Refresh(); }
            float wide = (whole - 2f * key) / Mathf.Max(3, all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                Trainee each = all[i];
                Button card = InkUi.Button(row, "Order " + each.Name, "", 18, () => Turn(each), i == at);
                InkUi.Pin(card.gameObject, 0f, 1f, key + i * wide, 0, wide - 4f, tall, 0f, 1f);
                Gem.Set(card.transform, "Face", each.Look, each.Name, 34f, i == at ? InkUi.Gold : InkUi.Faint, 25f, tall * 0.5f);
                Text name = InkUi.Label(card.transform, "Who", each.Name, each.Name.Length > 4 ? 15 : 18, i == at ? InkUi.Paper : InkUi.Faint, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 0.5f, 45, 0, wide - 54f, tall - 6f, 0f, 0.5f);
            }
            row.gameObject.AddComponent<RosterKeys>().Bind(Root, step => Turn(all[(at + step + all.Count) % all.Count]));
        }

        /// <summary>순서의 한 권 — 위는 때, 아래는 비급과 초식의 이름과 그 형이 잘 듣는 자세. 책 그림은 실을 놓은 뒤에 얹는다.</summary>
        private void Volume(float x, string whenName, string when, UnityEngine.Events.UnityAction onWhen, LearnedArt art, string artName, UnityEngine.Events.UnityAction onArt)
        {
            int count = when.Split('\n').Length;
            Button time = InkUi.Button(right, whenName, when, count < 3 ? 23 : Mathf.FloorToInt(74f / count), onWhen ?? (() => { }));
            time.enabled = onWhen != null;
            InkUi.Pin(time.gameObject, 0f, 1f, x, -52, Column, 104, 0f, 1f);

            Button pick = InkUi.Button(right, artName, art == null ? "맨손" : art.Art.Name, 28, onArt, true);
            InkUi.Pin(pick.gameObject, 0f, 1f, x, -162, Column, 296, 0f, 1f);
            var name = pick.transform.Find("Text").GetComponent<Text>();
            InkUi.Place(name.gameObject, 0, 0, 1, 0, 14, 118, 14, -158);
            name.Fit(Column - 40f);
            Dress(pick, art, 34f, 86f);
        }

        /// <summary>초식의 형과 상성. 왼쪽 아래를 기준으로 형을 적고 그 밑에 자세를 두 줄 놓는다.</summary>
        private static void Dress(Button button, LearnedArt art, float x, float y)
        {
            Morpheme form = art == null ? null : CrisisRule.FormOf(art.Art);
            if (form == null) return;
            InkUi.Chip(button.transform, form.Meaning, x, y, InkUi.Jade, 28f);          // 형의 패는 어느 화면에서나 초록이다
            foreach (FoeStance stance in StanceLook.All)
            {
                StanceMatch match = StanceRule.Of(art.Art, stance);
                if (match == StanceMatch.Strong) Mark(button.transform, stance, "에 강함", x - 4f, y - 38f, 1f);
                else if (match == StanceMatch.Weak) Mark(button.transform, stance, "에 약함", x - 4f, y - 72f, 0.5f);
            }
        }

        private static void Mark(Transform parent, FoeStance stance, string word, float x, float y, float alpha)
        {
            Color color = StanceLook.ColorOf(stance);
            color.a = alpha;
            RawImage icon = InkUi.Icon(parent, StanceLook.GlyphOf(stance));
            icon.color = color;
            InkUi.Pin(icon.gameObject, 0f, 0f, x, y, 36, 36, 0f, 0f);
            Text text = InkUi.Label(parent, "Mark", StanceRule.NameOf(stance) + word, 21, color, TextAnchor.MiddleLeft, true);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(text.gameObject, 0f, 0f, x + 38, y + 1, 60, 34, 0f, 0f);
        }

        // ─────────────── 고르기 ───────────────

        private List<LearnedArt> Known()
        {
            var known = new List<LearnedArt>();
            foreach (LearnedArt art in Mine.Arts) if (art.Art.Kind == ArtKind.Attack && Mine.CanWield(art.Art)) known.Add(art);
            return known;
        }

        private List<LearnedArt> Spare() => Known().FindAll(art => !Mine.IsWorn(art));

        private void PickWhen(int index)
        {
            Transform list = Picker("때", "확인");
            float y = -54f;
            foreach ((string name, TacticWhen[] whens) in TacticRule.Groups)
            {
                Text head = InkUi.Label(list, "Group", name, 22, InkUi.Faint, TextAnchor.MiddleLeft, true);
                InkUi.Pin(head.gameObject, 0f, 1f, 6, y, 300, 32, 0f, 1f);
                for (int i = 0; i < whens.Length; i++)
                {
                    TacticWhen mine = whens[i];
                    bool on = Mine.Tactics[index].Aims(mine);
                    Button button = InkUi.Button(list, "Choose" + (int)mine, TacticRule.NameOf(mine), TacticRule.NameOf(mine).Length > 9 ? 20 : 23, () =>
                    {
                        Tactic line = Mine.Tactics[index];
                        Mine.SetTactic(index, TacticRule.Toggle(line.Whens, mine), line.Art);
                        UiFactory.Clear(right);
                        ShowRight();
                        PickWhen(index);
                    }, on);
                    InkUi.Pin(button.gameObject, 0f, 1f, i * 200, y - 32f, 193, 60, 0f, 1f);
                }
                y -= 100f;
            }
            Text rule = InkUi.Label(list, "Rule", "여러 개 선택 가능. 고른 때가 모두 맞을 때만 발동", 22, InkUi.Paper);
            InkUi.Pin(rule.gameObject, 0f, 0f, 6, -8, 600, 34, 0f, 0f);
        }

        /// <param name="index">순서의 줄. -1 이면 기본 초식이다.</param>
        private void PickArt(int index)
        {
            Transform list = Picker("초식");
            bool adding = index >= Mine.Tactics.Count;
            LearnedArt now = index < 0 ? Mine.EquippedIn(ArtKind.Attack) : adding ? null : Mine.Tactics[index].Art;
            RectTransform rows = InkUi.Scroll(InkUi.Place(InkUi.Group(list, "Arts"), 0, 0, 1, 1, 0, 0, 0, 48), "Scroll");
            float y = 0f;
            foreach (LearnedArt art in adding ? Spare() : Known())
            {
                LearnedArt mine = art;
                Button button = InkUi.Button(rows, "Choose " + art.Art.Name, art.Art.Name, 28, () => { Put(index, mine); Refresh(); }, art == now);
                InkUi.Pin(button.gameObject, 0f, 1f, 0, y, 600, 140, 0f, 1f);
                var name = button.transform.Find("Text").GetComponent<Text>();
                name.alignment = TextAnchor.MiddleLeft;
                InkUi.Place(name.gameObject, 0, 1, 1, 1, 156, -52, 100, 12);
                Book(button.transform, art, 36f, -16f, 108f);
                Dress(button, art, 156f + Mathf.Max(130f, name.preferredWidth) + 20f, 96f);
                Text stage = InkUi.Label(button.transform, "Stage", art.Stage + "성", 24, InkUi.Faint, TextAnchor.MiddleRight, true);
                InkUi.Place(stage.gameObject, 0, 0.5f, 1, 1, 0, 0, 40, 0);
                y -= 148f;
            }
            rows.sizeDelta = new Vector2(rows.sizeDelta.x, -y);
        }

        private void Put(int index, LearnedArt art)
        {
            if (index < 0) { Mine.Equip(art); return; }
            Mine.SetTactic(index, index < Mine.Tactics.Count ? Mine.Tactics[index].Whens
                : new[] { TacticRule.Against(StanceRule.StrongAgainst(art.Art)) ?? TacticWhen.QiAmple }, art);
        }

        private Transform Picker(string title, string leave = "그대로")
        {
            picking = true;
            UiFactory.Clear(left);
            Head(left, title);
            Button back = InkUi.Button(left, "Back", leave, 22, Refresh);
            InkUi.Pin(back.gameObject, 1f, 1f, 0, 2, 130, 42, 1f, 1f);
            return left;
        }

        public IEnumerator Run()
        {
            if (Fighting) yield return BattleGuide.Once(App);
            EventSystem.current?.SetSelectedGameObject(null);
            yield return null;
            while (!done)
            {
                if (asking)
                {
                    asking = false;
                    yield return BattleGuide.Show(App);
                    EventSystem.current?.SetSelectedGameObject(null);
                    continue;
                }
                if (Dismissed()) { if (picking) Refresh(); else done = !Fighting; }
                else if (Fighting && !picking && EventSystem.current?.currentSelectedGameObject == null && Press.Go()) { Sound.Play("confirm", 0.5f); done = true; }
                yield return null;
            }
        }
    }
}
