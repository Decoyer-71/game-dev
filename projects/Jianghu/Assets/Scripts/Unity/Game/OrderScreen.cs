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
    /// 초식 순서 — 위에서부터 보고 때가 맞는 첫 초식이 나간다. 싸움을 앞두면 왼쪽에 적의 초식과 자세가 보인다.
    /// 이길지 질지는 말해 주지 않는다. 적을 읽고 짜는 것이 사람의 일이다.
    /// </summary>
    internal sealed class OrderScreen : GameScreen, IVisit
    {
        private readonly IReadOnlyList<LiveFoe> foes;
        private readonly IReadOnlyList<string> looks;
        private readonly Transform left, right;
        private readonly bool together;
        private readonly JourneyState Mine;
        private bool done, picking, asking;

        private bool Fighting => foes != null;

        /// <param name="of">누구의 순서인가. 비우면 나다.</param>
        /// <param name="together">동료와 함께 나서는 싸움이다.</param>
        /// <param name="foes">맞붙을 적. 무공 화면에서 열었으면 null 이고, 그때는 자세의 상성만 보인다.</param>
        public OrderScreen(GameApp app, IReadOnlyList<LiveFoe> foes = null, IReadOnlyList<string> looks = null, bool together = false, Trainee of = null) : base(app, "Order")
        {
            this.together = together;
            Mine = (of ?? Trainee.Me(app)).Body;
            this.foes = foes;
            this.looks = looks;
            if (Fighting) InkUi.Place(InkUi.Fill(Root, "Dim", new Color(0.02f, 0.02f, 0.025f, 0.72f), true).gameObject, 0, 0, 1, 1);
            else InkUi.Page(Root);
            InkUi.Heading(Root, Fighting ? "전투 준비" : of?.Mate == null ? "초식 순서" : "초식 순서 · " + of.Name);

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
            ShowOrder();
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
            if (together) ShowMates();
            float tall = Mathf.Min(224f, (together ? 444f : 640f) / foes.Count);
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
                Text uses = InkUi.Label(row, "Uses", art == null ? "" : art.Art.Name, 23, InkUi.Faint, TextAnchor.MiddleRight);
                InkUi.Pin(uses.gameObject, 1f, 1f, -6, -2, 260, 38, 1f, 1f);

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

        /// <summary>함께 나설 사람. 누르면 나서고 다시 누르면 쉰다.</summary>
        private void ShowMates()
        {
            List<Companion> all = App.Library.Following(App.State), party = App.Library.Party(App.State);
            Transform row = InkUi.Pin(InkUi.Group(left, "Mates"), 0f, 0f, 0, 0, 660, 196, 0f, 0f);
            Text head = InkUi.Label(row, "MateHead", "동행", 27, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 4, 0, 300, 38, 0f, 1f);
            const int columns = 3;
            all.Sort((a, b) => party.Contains(b).CompareTo(party.Contains(a)));          // 나설 사람이 앞에 선다
            if (all.Count > columns)
            {
                row = InkUi.Scroll(InkUi.Pin(InkUi.Group(row, "Many"), 0f, 0f, 0, 0, 676, 154, 0f, 0f), "Rows");
                ((RectTransform)row).sizeDelta = new Vector2(0f, (all.Count + columns - 1) / columns * 154f);
            }
            for (int i = 0; i < all.Count; i++)
            {
                Companion who = all[i];
                bool goes = party.Contains(who);
                Button card = InkUi.Button(row, "Mate " + who.Name, "", 24, () => { App.Library.TogglePick(App.State, who); Refresh(); }, goes);
                InkUi.Pin(card.gameObject, 0f, 1f, i % columns * 222f, (all.Count > columns ? -4f : -50f) - i / columns * 154f, 214, 146, 0f, 1f);
                card.gameObject.AddComponent<CanvasGroup>().alpha = goes ? 1f : 0.5f;
                Gem.Set(card.transform, "Face", who.Look, who.Name, 84f, goes ? InkUi.Gold : InkUi.Faint, 56f, 86f);
                Text name = InkUi.Label(card.transform, "Who", who.Name, 25, InkUi.Paper, TextAnchor.MiddleLeft, true).Outlined();
                InkUi.Pin(name.gameObject, 0f, 0f, 106, 92, 108, 34, 0f, 0f);
                Text state = InkUi.Label(card.transform, "Goes", goes ? "출전" : "휴식", 22, goes ? InkUi.Gold : InkUi.Faint, TextAnchor.MiddleLeft, true);
                InkUi.Pin(state.gameObject, 0f, 0f, 106, 60, 100, 30, 0f, 0f);
                // 살초를 맡겼을 때의 버릇
                float x = 18f;
                foreach (string form in CrisisRule.StrongForms(who.Knack)) x = InkUi.Chip(card.transform, form, x, 14f, InkUi.Jade, 28f);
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

        private void ShowOrder()
        {
            Head(right, "초식 순서");
            IReadOnlyList<Tactic> lines = Mine.Tactics;
            float y = -56f;
            for (int i = 0; i < JourneyState.MaxTactics; i++)
            {
                int index = i;
                if (i < lines.Count)
                {
                    Tactic line = lines[i];
                    Button when = Line(y, "When" + i, TacticRule.NameOf(line.Whens), () => PickWhen(index), line.Art, "Pick" + i, () => PickArt(index));
                    Button drop = InkUi.Button(right, "Drop" + i, "빼기", 21, () => { Mine.ClearTactic(index); Refresh(); });
                    InkUi.Pin(drop.gameObject, 1f, 1f, 0, y - 22, 84, 44, 1f, 1f);
                    if (lines.Count == 2)
                    {
                        Button swap = InkUi.Button(right, "Swap" + i, i == 0 ? "아래" : "위", 21, () => { Mine.SwapTactics(); Refresh(); });
                        InkUi.Pin(swap.gameObject, 1f, 1f, 0, y - 76, 84, 44, 1f, 1f);
                    }
                }
                else if (i == lines.Count && Spare().Count > 0)
                {
                    Button add = InkUi.Button(right, "Add", "초식 더하기", 27, () => PickArt(index));
                    InkUi.Pin(add.gameObject, 0f, 1f, 0, y, 674, 144, 0f, 1f);
                }
                y -= 196f;
            }
            LearnedArt plain = Mine.EquippedIn(ArtKind.Attack);
            Line(y, "WhenElse", "그 밖의 모든 때", null, plain, "PickBase", () => PickArt(-1));
            Text foot = InkUi.Label(right, "Foot", "위에서부터 때가 모두 맞는 첫 초식 발동. 강공 절초와 반격은 맨 아래 초식 사용", 21, InkUi.Faint);
            InkUi.Pin(foot.gameObject, 0f, 0f, 4, 0, 740, 32, 0f, 0f);
        }

        /// <summary>순서의 한 줄 — 왼쪽은 때, 오른쪽은 초식과 그 형이 잘 듣는 자세.</summary>
        private Button Line(float y, string whenName, string when, UnityEngine.Events.UnityAction onWhen, LearnedArt art, string artName, UnityEngine.Events.UnityAction onArt)
        {
            Button time = InkUi.Button(right, whenName, when, when.Split('\n').Length > 3 ? 19 : when.Contains("\n") ? 23 : 25, onWhen ?? (() => { }));
            time.enabled = onWhen != null;
            InkUi.Pin(time.gameObject, 0f, 1f, 0, y, 272, 144, 0f, 1f);

            Button pick = InkUi.Button(right, artName, art == null ? "맨손" : art.Art.Name, 31, onArt, true);
            InkUi.Pin(pick.gameObject, 0f, 1f, 284, y, 390, 144, 0f, 1f);
            Dress(pick, art);
            return time;
        }

        /// <summary>초식 이름 밑에 형과 상성을 늘어놓는다.</summary>
        private static void Dress(Button button, LearnedArt art)
        {
            var name = button.transform.Find("Text").GetComponent<Text>();
            name.alignment = TextAnchor.LowerLeft;
            InkUi.Place(name.gameObject, 0, 0.6f, 1, 1, 40, 0, 20, 6);
            Morpheme form = art == null ? null : CrisisRule.FormOf(art.Art);
            if (form == null) return;
            float x = InkUi.Chip(button.transform, form.Meaning, 40f, 50f, InkUi.Gold, 30f) + 6f;
            foreach (FoeStance stance in StanceLook.All)
            {
                StanceMatch match = StanceRule.Of(art.Art, stance);
                if (match == StanceMatch.Strong) Mark(button.transform, stance, "에 강함", x, 47f, 1f);
                else if (match == StanceMatch.Weak) Mark(button.transform, stance, "에 약함", x, 11f, 0.5f);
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
                    Button button = InkUi.Button(list, "Choose" + (int)mine, TacticRule.NameOf(mine), 23, () =>
                    {
                        Tactic line = Mine.Tactics[index];
                        Mine.SetTactic(index, TacticRule.Toggle(line.Whens, mine), line.Art);
                        UiFactory.Clear(right);
                        ShowOrder();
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
                Dress(button, art);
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

        private static readonly (Glyph, string, string)[] Guide =
        {
            (Glyph.Arts, "싸우는 법", "공격은 자동. 미리 정한 초식 순서를 위에서부터 보고, 때가 맞는 첫 초식을 사용"),
            (Glyph.Guard, "적의 막기", "무거움 초식에 약함. 빠름 · 정직 초식은 막혀서 피해 감소"),
            (Glyph.Dodge, "적의 흘리기", "기만 · 변화 초식에 약함. 무거움 초식은 비껴가서 피해 감소"),
            (Glyph.Strike, "적의 몰아치기", "빠름 · 정직 초식에 약함. 기만 · 변화 초식은 짓눌려서 피해 감소"),
            (Glyph.Look, "초식의 형", "초식 이름 밑의 금빛 글자. 적의 약점과 맞추면 피해 1.6배"),
            (Glyph.Parry, "살초 대응", "적이 큰 기술을 쓰는 순간 방어 · 회피 · 반격 중 하나를 직접 선택. 시간 제한 있음"),
            (Glyph.Duel, "절초", "기세가 가득 차면 화면 아래 단추로 직접 사용"),
        };

        public IEnumerator Run()
        {
            if (Fighting) yield return GuideCard.Once(App, "전투 가이드", "전투 가이드", Guide);
            EventSystem.current?.SetSelectedGameObject(null);
            yield return null;
            while (!done)
            {
                if (asking)
                {
                    asking = false;
                    yield return GuideCard.Show(App, "전투 가이드", Guide);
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
