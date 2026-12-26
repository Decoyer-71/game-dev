using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Display;
using Jianghu.Core.Martial.Morphemes;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>무공 화면 — 얻은 무공을 장착하고, 글자를 읽고, 심득을 들여 수련한다.</summary>
    internal sealed class ArtsScreen : GameScreen, IVisit
    {
        private static readonly (ArtKind kind, string label)[] Kinds =
        {
            (ArtKind.Attack, "초식"), (ArtKind.Internal, "내공"), (ArtKind.Movement, "경공"),
        };

        private readonly RectTransform list;
        private readonly Transform detail;
        private readonly LoreMark lore;
        private readonly Button invent, evenly, blend;
        private readonly Transform shelf, family, tabs;
        private readonly LineageView lineage;
        private bool tracing;                     // 계보를 펼쳐 두었는가
        private LearnedArt picked;
        private ElementSet sought;                // 구결 띠에서 고른 글자. 목록을 그 글자가 든 무공으로 거른다
        private MartialArt lost;                  // 고른 사문 무공. 아직 되살리지 않은 것이다
        private bool done;
        private Trainee who;
        private JourneyState Mine => who.Body;

        public ArtsScreen(GameApp app, Trainee of = null) : base(app, "Arts")
        {
            who = of ?? Trainee.Me(app);
            InkUi.Page(Root);
            InkUi.Heading(Root, "무공");

            shelf = InkUi.Place(InkUi.Group(Root, "Learned"), 0, 0, 1, 1);
            family = InkUi.Place(InkUi.Group(Root, "Lineage"), 0, 0, 1, 1);
            Image left = InkUi.Panel(shelf, "List", 1f, Cut.Paper);
            InkUi.Place(left.gameObject, 0, 0, 0.38f, 1, 60, 40 + SetBand.Tall + 10, 10, 116);
            list = InkUi.Scroll(left.transform, "Scroll");
            Image right = InkUi.Panel(shelf, "Detail", 1f, Cut.Paper);
            InkUi.Place(right.gameObject, 0.38f, 0, 1, 1, 10, 40, 60, 116);
            detail = InkUi.Group(right.transform, "Body").transform;

            // 새 무공은 나만 짓는다. 동료에게는 맡겨 두는 단추가 선다.
            invent = InkUi.Button(Root, "Invent", "무공 창안", 24, () => app.StartCoroutine(OpenInvent()), true);
            InkUi.Pin(invent.gameObject, 1f, 1f, -200, -34, 164, 56, 1f, 1f);
            evenly = InkUi.Button(Root, "Evenly", "알아서 수련", 24, TrainEvenly, true);
            InkUi.Pin(evenly.gameObject, 1f, 1f, -200, -34, 164, 56, 1f, 1f);
            Button close = InkUi.Button(Root, "Close", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -50, -34, 142, 56, 1f, 1f);
            Button order = InkUi.Button(Root, "OpenOrder", "초식 순서", 24, () => app.StartCoroutine(OpenOrder()), true);
            InkUi.Pin(order.gameObject, 1f, 1f, -372, -34, 164, 56, 1f, 1f);
            blend = InkUi.Button(Root, "Blending", "구결 혼합", 24, () => app.StartCoroutine(OpenBlend()), true);
            InkUi.Pin(blend.gameObject, 1f, 1f, -544, -34, 164, 56, 1f, 1f);

            tabs = InkUi.Pin(InkUi.Group(Root, "Tabs"), 0f, 1f, 200, -34, 340, 56, 0f, 1f);
            lore = LoreMark.Make(Root, -750);
            lineage = new LineageView(app, family, art => { tracing = false; picked = art; lost = null; Refresh(); });
            Look(who);
        }

        /// <summary>이 사람의 무공을 펼친다.</summary>
        private void Look(Trainee whom)
        {
            who = whom;
            sought = null;
            picked = Mine.EquippedIn(ArtKind.Attack) ?? (Mine.Arts.Count > 0 ? Mine.Arts[0] : null);
            lost = null;
            lore.Show(Mine.Lore, true);
            Refresh();
        }

        /// <summary>찬 무공을 심득이 닿는 데까지 고루 닦게 한다.</summary>
        private void TrainEvenly()
        {
            int times = Mine.TrainEvenly();
            if (times == 0) return;
            Sound.Play("finisher", 0.5f, 1.25f);
            Mine.TakeInsights();
            App.Announce(new[] { who.Name + " · 수련 " + times + "번" });
            OpenBooks();
            Refresh();
        }

        /// <summary>수련으로 서열이 풀렸으면 맡아 둔 서책을 편다.</summary>
        private void OpenBooks()
        {
            foreach ((string name, LearnedArt art) in App.Library.OpenBooks(App.State)) App.Announce(new[] { name + " · 서책 개봉. " + art.Art.Name + " 습득" });
        }

        private void Refresh()
        {
            lore.Show(Mine.Lore);
            UiFactory.Clear(tabs);
            for (int i = 0; i < 2; i++)
            {
                bool trace = i == 1;
                Button tab = InkUi.Button(tabs, trace ? "TabLineage" : "TabLearned", trace ? "무공 계보" : "익힌 무공", 24, () => { tracing = trace; Refresh(); }, tracing == trace);
                InkUi.Pin(tab.gameObject, 0f, 1f, i * 168, 0, 160, 56, 0f, 1f);
            }
            shelf.gameObject.SetActive(!tracing);
            family.gameObject.SetActive(tracing);
            Roster.Switch(App, Root, who, Look);
            invent.gameObject.SetActive(who.Mate == null);
            blend.gameObject.SetActive(who.Mate == null);
            evenly.gameObject.SetActive(who.Mate != null);
            evenly.interactable = who.Mate != null && Mine.CanTrainAny();
            if (tracing) { lineage.Show(who); return; }
            UiFactory.Clear(list);
            UiFactory.Clear(detail);
            Transform old = shelf.Find("SetBand");
            if (old != null) { old.name = "SetBandGone"; Object.Destroy(old.gameObject); }
            SetBand.Draw(shelf, Mine, 66, 40, 530, sought, set => { sought = set; Refresh(); });
            float y = -12f;
            if (sought != null)
            {
                Button all = InkUi.Button(list, "ShowAll", SetBand.NameOf(sought) + " 무공만 · 모두 보기", 23, () => { sought = null; Refresh(); }, true).Fit(480f);
                InkUi.Place(all.gameObject, 0, 1, 1, 1, 26, y - 50, 26, -y);
                y -= 66f;
            }
            foreach ((ArtKind kind, string label) in Kinds)
            {
                Text head = InkUi.Label(list, label, label, 24, InkUi.Bronze, TextAnchor.MiddleLeft, true);
                InkUi.Pin(head.gameObject, 0f, 1f, 30, y, 300, 34, 0f, 1f);
                y -= 44f;
                int count = 0;
                foreach (LearnedArt art in Mine.Arts)
                {
                    if (art.Art.Kind != kind || sought != null && !sought.IsIn(art.Art)) continue;
                    LearnedArt mine = art;
                    bool worn = Mine.EquippedIn(kind) == art;
                    Button row = InkUi.Button(list, "Art " + art.Art.Name, art.Art.Name, 26,
                        () => { picked = mine; lost = null; Refresh(); }, art == picked && lost == null);
                    InkUi.Place(row.gameObject, 0, 1, 1, 1, 26, y - 56, 26, -y);
                    Text title = row.transform.Find("Text").GetComponent<Text>();
                    title.alignment = TextAnchor.MiddleLeft;
                    InkUi.Place(title.gameObject, 0, 0, 1, 1, Spine, 4, 90, 3);
                    Book(row, art.Art);
                    Text stage = InkUi.Label(row.transform, "Stage", art.Stage + "성", 24, InkUi.Paper, TextAnchor.MiddleRight, true);
                    InkUi.Place(stage.gameObject, 0, 0, 1, 1, 0, 4, 20, 3);
                    if (!worn && Mine.IsWorn(art)) InkUi.Chip(row.transform, "순서", Spine + title.preferredWidth + 16f, 15f, InkUi.Jade, 26f);
                    else if (worn) InkUi.Chip(row.transform, "장착", Spine + title.preferredWidth + 16f, 15f, InkUi.Gold, 26f);
                    else if (!Mine.CanWield(art.Art)) InkUi.Chip(row.transform, "병기 없음", Spine + title.preferredWidth + 16f, 15f, InkUi.Faint, 26f);
                    y -= 64f;
                    count++;
                }
                if (count == 0)
                {
                    Text none = InkUi.Label(list, label + " 없음", "없음", 24, InkUi.Ash);
                    InkUi.Pin(none.gameObject, 0f, 1f, 40, y, 300, 30, 0f, 1f);
                    y -= 40f;
                }
                y -= 18f;
            }
            if (who.Mate != null) y = ShowLost(y);
            if (sought != null) y = ShowTeachable(y);
            list.sizeDelta = new Vector2(list.sizeDelta.x, -y);
            if (lost != null) ShowDetail(new LearnedArt(lost, 0, Mine.Alignment));
            else if (picked != null) ShowDetail(picked);
        }

        private const float Spine = 84f;          // 비급 그림 다음에 이름이 오는 자리

        /// <summary>목록의 한 줄은 비급 한 권이다. 초식 · 내공 · 경공 · 절대비기의 차례로 표지가 다르다(그림이 한 칸이면 모두 같다).</summary>
        private static void Book(Button row, MartialArt art) =>
            InkUi.Pin(Relics.Show(row.transform, "Book", RelicKind.Book, art.Secret != null ? 3 : (int)art.Kind).gameObject, 0f, 0.5f, 30, 0, 46, 46, 0f, 0.5f);

        /// <summary>연무장이 먼 문파에서 온 동료는 사문의 무공을 스스로 되살린다.</summary>
        private float ShowLost(float y)
        {
            List<MartialArt> left = Heritage.Of(App.Library, who.Mate, Mine).FindAll(each => sought == null || sought.IsIn(each));
            if (left.Count == 0) return y;
            Text head = InkUi.Label(list, "Lost", "되살릴 사문 무공", 24, InkUi.Bronze, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 30, y, 300, 34, 0f, 1f);
            y -= 44f;
            foreach (MartialArt each in left)
            {
                MartialArt art = each;
                Button row = InkUi.Button(list, "Lost " + art.Name, art.Name, 26, () => { lost = art; Refresh(); }, art == lost);
                InkUi.Place(row.gameObject, 0, 1, 1, 1, 26, y - 56, 26, -y);
                Text title = row.transform.Find("Text").GetComponent<Text>();
                title.alignment = TextAnchor.MiddleLeft;
                InkUi.Place(title.gameObject, 0, 0, 1, 1, Spine, 4, 90, 3);
                Book(row, art);
                InkUi.Chip(row.transform, Describe.Weapon(art.Discipline) + (art.Kind == ArtKind.Attack ? "법" : ""), Spine + title.preferredWidth + 16f, 15f, InkUi.Faint, 26f);
                y -= 64f;
            }
            return y - 18f;
        }

        /// <summary>찾는 글자가 든, 아직 익히지 않은 무공. 누르면 그 문파의 계보로 간다.</summary>
        private float ShowTeachable(float y)
        {
            List<MartialArt> own = who.Mate != null ? Heritage.Of(App.Library, who.Mate, Mine) : new List<MartialArt>();
            List<MartialArt> left = SetSeek.Teachable(Mine, sought).FindAll(each => !own.Contains(each));
            if (left.Count == 0) return y;
            Text head = InkUi.Label(list, "Teachable", "배울 수 있는 " + SetBand.NameOf(sought) + " 무공", 24, InkUi.Bronze, TextAnchor.MiddleLeft, true).Fit(480f);
            InkUi.Pin(head.gameObject, 0f, 1f, 30, y, 480, 34, 0f, 1f);
            y -= 44f;
            foreach (MartialArt each in left)
            {
                MartialArt art = each;
                bool open = Succession.IsOpen(Mine, art);
                Button row = InkUi.Button(list, "Teach " + art.Name, art.Name, 24, () => { tracing = true; lineage.Seek(art.School); Refresh(); });
                InkUi.Place(row.gameObject, 0, 1, 1, 1, 26, y - 56, 26, -y);
                row.interactable = !art.IsWandererArt;
                Text title = row.transform.Find("Text").GetComponent<Text>();
                title.alignment = TextAnchor.MiddleLeft;
                InkUi.Place(title.gameObject, 0, 0, 1, 1, Spine, 4, 90, 3);
                Book(row, art);
                string kind = art.Kind == ArtKind.Attack ? Describe.Weapon(art.Discipline) + "법" : art.Kind == ArtKind.Internal ? "내공" : "경공";
                Text state = InkUi.Label(row.transform, "State", art.IsWandererArt ? kind + " · 강호 서책" : kind + " · " + (open ? art.School : LineageView.Wants(Mine, art)), 18, open ? InkUi.Jade : InkUi.Faint, TextAnchor.MiddleRight, true).Fit(270f, 12);
                InkUi.Pin(state.gameObject, 1f, 0.5f, -22, 0, 270, 40, 1f, 0.5f);
                y -= 64f;
            }
            return y - 18f;
        }

        private void ShowDetail(LearnedArt art)
        {
            Text name = InkUi.Label(detail, "Name", art.Art.Name, 48, InkUi.Black, TextAnchor.MiddleLeft, true).Fit(560f);
            InkUi.Pin(name.gameObject, 0f, 1f, 40, -28, 560, 66, 0f, 1f);
            Text kind = InkUi.Label(detail, "Kind", (Invention.IsOwn(art.Art) ? "내가 지은 무공   " : art.Art.IsWandererArt ? "강호   " : art.Art.School + "   " + ArtLadder.NameOf(art.Art) + "   ") + Describe.Weapon(art.Art.Discipline) + (art.Art.Kind == ArtKind.Attack ? "법   " + Held(art.Art) : "")
                + (art.Art.QiCost > 0 ? "   기력 " + art.Art.QiCost : ""), 24, InkUi.Ash).Fit(500f);
            InkUi.Pin(kind.gameObject, 0f, 1f, 42, -98, 570, 34, 0f, 1f);
            // 성취는 대나무 열 마디로 자란다.
            RectTransform bamboo = Relics.Bamboo(detail, "Stage", art.Stage, 330f, out float thick);
            InkUi.Pin(bamboo.gameObject, 1f, 1f, -40, -104, 330, thick, 1f, 1f);

            IReadOnlyList<Morpheme> letters = Invention.LettersOf(art.Art);
            for (int i = 0; i < letters.Count; i++)
            {
                TypeCase.Make(detail, "Letter" + i, letters[i].Hanja, true, 42 + i * 172, -146, 152);
                Text read = InkUi.Label(detail, "Read", letters[i].Korean + " · " + letters[i].Meaning, 22, InkUi.Black, TextAnchor.MiddleCenter, true).Fit(168f);
                InkUi.Pin(read.gameObject, 0f, 1f, 42 + i * 172 + 76, -302, 172, 34, 0.5f, 1f);
            }

            ShowPower(art);
            ShowTraits(art);
            if (art.Art.Secret != null) ShowSecret(art.Art);

            if (lost != null)
            {
                Button recover = InkUi.Button(detail, "Recover", "되살리기   심득 " + Heritage.Lore, 25, () =>
                {
                    picked = Heritage.Recover(Mine, lost);
                    lost = null;
                    Sound.Play("finisher", 0.5f, 1.2f);
                    Refresh();
                }, true);
                InkUi.Pin(recover.gameObject, 0f, 0f, 40, 36, 320, 64, 0f, 0f);
                recover.interactable = Heritage.CanRecover(Mine, lost);
                if (Succession.WhyNot(Mine, lost) is string first)
                {
                    Text need = InkUi.Label(detail, "Need", first, 24, InkUi.Crimson, TextAnchor.MiddleLeft, true).Fit(500f);
                    InkUi.Pin(need.gameObject, 0f, 0f, 380, 36, 500, 64, 0f, 0f);
                }
                return;
            }
            bool worn = Mine.EquippedIn(art.Art.Kind) == art, wield = Mine.CanWield(art.Art);
            Button equip = InkUi.Button(detail, "Equip", worn ? "장착 중" : wield ? "장착" : ShopScreen.KindOf(art.Art.Discipline) + " 필요", 25, () => { Mine.Equip(art); Refresh(); }, true).Fit(260f);
            InkUi.Pin(equip.gameObject, 0f, 0f, 40, 36, 260, 64, 0f, 0f);
            equip.interactable = !worn && wield;
            Button train = InkUi.Button(detail, "Train", Mine.IsAtPeak(art) ? "대성" : (Mine.Lore < Mine.TrainCost(art) ? "심득 부족   " + Mine.Lore + " / " : "수련   심득 ") + Mine.TrainCost(art) + (who.Mate == null && Mine.CanTrain(art) ? "   " + JourneyState.TrainDays + "일" : ""), 25, () => { if (!training) App.StartCoroutine(Meditate(art)); }).Fit(320f);
            InkUi.Pin(train.gameObject, 0f, 0f, 316, 36, 320, 64, 0f, 0f);
            train.interactable = Mine.CanTrain(art);
            if (!Mine.CanForget(art)) return;
            Button forget = InkUi.Button(detail, "Forget", "삭제", 25, () => { if (!training) App.StartCoroutine(AskForget(art)); });
            InkUi.Pin(forget.gameObject, 0f, 0f, 652, 36, 150, 64, 0f, 0f);
        }

        /// <summary>
        /// 능력치 막대. 같은 종류의 무공 가운데 가장 센 것을 끝으로 삼아 길이로 견준다. 맨 위의 본바탕은 수련하면 느는 몫까지 이어 그린다.
        /// </summary>
        private void ShowPower(LearnedArt art)
        {
            const float left = 172f, width = 296f, side = 626f;          // side — 여기부터 오른쪽은 특성의 자리
            ArtKind kind = art.Art.Kind;
            int might = Mine.WholeStats.Attack;
            int now = ArtScale.PowerOf(art.Art, art.PowerMultiplier, might), then = now, leap = art.Stage;
            // 마공은 계단처럼 자란다. 바로 다음 성에 오르지 않으면 언제 오르는지를 적는다.
            while (!Mine.IsAtPeak(art) && then <= now && leap < MartialStage.MaxStage)
                then = Mathf.Max(now, ArtScale.PowerOf(art.Art, AlignmentCurve.PowerMultiplier(art.EffectiveAlignment, MartialStage.ProficiencyForStage(++leap)), might));
            float full = ArtScale.Root(kind, might);

            float y = -366f;
            Row(kind == ArtKind.Attack ? "위력" : kind == ArtKind.Internal ? "공력" : "신법", y, 27);
            Stripe.Draw(detail, "Power", left, y - 5, width, 28, now / full, then / full, InkUi.Crimson, new Color(0.86f, 0.62f, 0.18f, 0.95f));
            // 성마다 눈금을 긋는다. 다음 눈금까지가 이번 수련의 몫이다.
            for (int stage = 1; stage <= MartialStage.MaxStage; stage++)
            {
                float at = ArtScale.PowerOf(art.Art, AlignmentCurve.PowerMultiplier(art.EffectiveAlignment, MartialStage.ProficiencyForStage(stage)), might) / full;
                InkUi.Pin(InkUi.Fill(detail, "Notch", new Color(0f, 0f, 0f, 0.45f)).gameObject, 0f, 1f, left + width * Mathf.Clamp01(at), y - 34, 2, 7, 0.5f, 1f);
            }
            Text number = InkUi.Label(detail, "PowerNow", now.ToString(), 30, InkUi.Black, TextAnchor.MiddleLeft, true);
            InkUi.Pin(number.gameObject, 0f, 1f, left + width + 18, y, 90, 38, 0f, 1f);
            if (then > now)
            {
                Text gain = InkUi.Label(detail, "PowerGain", "+" + (then - now) + (leap > art.Stage + 1 ? "  " + leap + "성" : ""), 24, new Color(0.70f, 0.44f, 0.05f), TextAnchor.MiddleLeft, true).Fit(side - (left + width + 26 + number.preferredWidth));
                InkUi.Pin(gain.gameObject, 0f, 1f, left + width + 26 + number.preferredWidth, y, 130, 38, 0f, 1f);
            }
            y -= 52f;

            int shown = 0;
            foreach (StatAxisValue axis in ArtScale.Of(art.Art))
            {
                if (++shown > 5) break;
                Row(axis.Name, y, 22);
                Stripe.Draw(detail, "Axis " + axis.Name, left, y - 9, width, 14, Mathf.Max(0.04f, (float)System.Math.Abs(axis.Value) / ArtScale.Most(kind, axis.Name)), 0f, axis.Name == "기력소모" == axis.IsGain ? new Color(0.62f, 0.25f, 0.20f, 0.75f) : InkUi.Moss, Color.clear);
                Text value = InkUi.Label(detail, "Value", axis.Text, 22, axis.Name == "기력소모" == axis.IsGain ? InkUi.Crimson : InkUi.Moss, TextAnchor.MiddleLeft, true).Fit(side - left - width - 24f);
                InkUi.Pin(value.gameObject, 0f, 1f, left + width + 18, y, 130, 32, 0f, 1f);
                y -= 36f;
            }

            void Row(string word, float at, int size)
            {
                Text name = InkUi.Label(detail, "Axis", word, size, InkUi.Black, TextAnchor.MiddleLeft, true).Fit(124f);
                InkUi.Pin(name.gameObject, 0f, 1f, 42, at, 130, size + 10, 0f, 1f);
            }
        }

        /// <summary>오른쪽에 늘어놓는 것 — 어느 문파의 무엇이고, 무엇을 걸며, 절초가 무엇을 하는가.</summary>
        private void ShowTraits(LearnedArt art)
        {
            MartialArt of = art.Art;
            var lines = new List<(Glyph glyph, string word, Color ink)>();
            Dantian used = JourneyState.DantianUsedBy(of.Kind);
            lines.Add((Glyph.Middle, Growth.Names[(int)used], InkUi.Black));
            foreach (StatusApplication each in of.Effects) lines.Add((Glyph.Strike, StatusApplication.NameOf(each.Kind) + " " + each.ChancePercent + "%", InkUi.Crimson));
            lines.Add(of.Kind == ArtKind.Attack ? (Glyph.Duel, "[절초] 필중 강공", InkUi.Black) : of.Kind == ArtKind.Internal ? (Glyph.Guard, "[절초] 회복, 호신강기", InkUi.Black) : (Glyph.Dodge, "[절초] 1턴 추가, 잔영", InkUi.Black));
            lines.Add((Glyph.Arts, Invention.IsOwn(of) ? art.Stage >= Invention.MasteryStage ? "몸에 익은 나의 무공" : (art.Stage >= Invention.InsightStage ? Invention.MasteryStage : Invention.InsightStage) + "성에 " + Growth.Names[(int)used] + " +" + Invention.OwnInsight
                : art.Stage >= Invention.InsightStage ? "습득 구결" : Invention.InsightStage + "성에 구결 습득", art.Stage >= Invention.InsightStage ? InkUi.Moss : InkUi.Ash));
            AffinityGrade fit = Affinity.Of(Mine, of);
            if (fit != AffinityGrade.Fit) lines.Add((Glyph.Sealed, Affinity.NameOf(fit) + "  최대 " + Affinity.MaxStage(fit) + "성", InkUi.Crimson));
            float y = -362f;
            foreach ((Glyph glyph, string word, Color ink) in lines)
            {
                RawImage icon = y > -363f ? GrowthView.Icon(detail, used, who.Look, who.Woman) : InkUi.Icon(detail, glyph);          // 첫 줄은 단전이다
                InkUi.Pin(icon.gameObject, 1f, 1f, -258, y, 38, 38, 1f, 1f);
                Text text = InkUi.Label(detail, "Trait", word, 22, ink, TextAnchor.MiddleLeft, true).Fit(228f);
                InkUi.Pin(text.gameObject, 1f, 1f, -22, y, 228, 38, 1f, 1f);
                y -= 42f;
            }
        }

        /// <summary>절대비기만의 한 줄. 단추 바로 위에 금빛으로 선다.</summary>
        private void ShowSecret(MartialArt art)
        {
            Image bed = InkUi.Panel(detail, "Secret", 0.95f, Cut.Card);
            InkUi.Place(bed.gameObject, 0, 0, 1, 0, 36, 112, 30, -200);
            Text rule = InkUi.Label(bed.transform, "Words", art.Secret.Words, 26, InkUi.Gold, TextAnchor.MiddleLeft, true).Fit(800f);
            InkUi.Place(rule.gameObject, 0, 0, 1, 1, 28, 0, 20, 0);
            Caption.On(bed.gameObject, rule, SecretArts.TaleOf(art), InkUi.Paper);          // 내력은 커서를 올렸을 때 읽힌다
        }

        private bool training;

        private IEnumerator Meditate(LearnedArt art)
        {
            training = true;
            bool great = Mine.WillBeGreat();
            var trance = new MeditateScreen(App, who, art, great);
            yield return trance.Run();
            Mine.Train(art, great);
            OpenBooks();
            Refresh();
            trance.Close();
            foreach (LearnedArt fresh in Mine.TakeInsights()) App.Announce(new[] { Invention.InsightLine(fresh) });
            training = false;
        }

        /// <summary>지은 무공을 버릴지 묻고, 그러기로 하면 심득의 절반을 돌려받는다.</summary>
        private IEnumerator AskForget(LearnedArt art)
        {
            training = true;
            var ask = new ForgetScreen(App, Mine, art);
            yield return ask.Run();
            ask.Close();
            training = false;
            if (!ask.Agreed) yield break;
            int back = Mine.Forget(art);
            Sound.Play("page", 0.9f, 0.8f);
            App.Announce(new[] { "무공 삭제 — " + art.Art.Name + ", 심득 +" + back });
            picked = Mine.EquippedIn(art.Art.Kind) ?? (Mine.Arts.Count > 0 ? Mine.Arts[0] : null);
            Refresh();
        }

        /// <summary>이 무공을 쓸 때 손에 드는 것.</summary>
        private string Held(MartialArt art)
        {
            GearItem weapon = Mine.WeaponOf(art.Discipline);
            return weapon != null ? weapon.Name : Gear.Needed(art) ? ShopScreen.KindOf(art.Discipline) + " 없음" : "맨손";
        }

        private IEnumerator OpenOrder()
        {
            Root.gameObject.SetActive(false);
            var order = new OrderScreen(App, of: who);
            yield return order.Run();
            order.Close();
            Root.gameObject.SetActive(true);
            Refresh();
        }

        private IEnumerator OpenBlend()
        {
            Root.gameObject.SetActive(false);
            var room = new BlendScreen(App);
            yield return room.Run();
            Root.gameObject.SetActive(true);
            room.Close();
            Refresh();
        }

        private IEnumerator OpenInvent()
        {
            Root.gameObject.SetActive(false);
            var invent = new InventScreen(App);
            yield return invent.Run();
            Root.gameObject.SetActive(true);
            invent.Close();
            if (invent.Made != null) picked = invent.Made;
            Refresh();
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !(Root.gameObject.activeSelf && !training && Dismissed(KeyCode.C))) yield return null;
        }
    }

    /// <summary>능력치 막대의 끝. 온 강호의 같은 종류 무공 가운데 가장 큰 값이다.</summary>
    internal static class ArtScale
    {
        private static readonly Dictionary<(ArtKind, string), float> most = new Dictionary<(ArtKind, string), float>();
        private const float Scale = 10f;

        /// <summary>한 번 휘두를 때의 위력 — 몸의 공격에 무공이 보태는 몫을 더한 것. 내공과 경공은 수련의 배율(%)이다. 화면에는 열 배로 적어 한 성의 차이가 숫자로도 보이게 한다.</summary>
        public static int PowerOf(MartialArt art, double multiplier, int might) =>
            Mathf.RoundToInt((float)(art.Kind == ArtKind.Attack ? (might + Jianghu.Core.Combat.CombatResolver.ArtPower(art, multiplier)) * Scale : 100.0 * multiplier));

        /// <summary>글자들이 바꾼 능력치를 큰 것부터. 공격은 위력 막대에 이미 들어 있다.</summary>
        public static List<StatAxisValue> Of(MartialArt art)
        {
            var axes = new List<StatAxisValue>();
            foreach (StatAxisValue axis in ArtStatDeltaDisplay.NonZeroAxes(art.Delta)) if (art.Kind != ArtKind.Attack || axis.Name != "공격") axes.Add(axis);
            axes.Sort((a, b) => Share(art.Kind, b).CompareTo(Share(art.Kind, a)));
            return axes;
        }

        private static float Share(ArtKind kind, StatAxisValue axis) => (float)System.Math.Abs(axis.Value) / Most(kind, axis.Name);

        public static float Most(ArtKind kind, string axis)
        {
            if (most.TryGetValue((kind, axis), out float found)) return found;
            float top = 0.01f;
            foreach (MartialArt art in MartialArtCatalog.All)
                if (art.Kind == kind)
                    foreach (StatAxisValue each in ArtStatDeltaDisplay.NonZeroAxes(art.Delta))
                        if (each.Name == axis) top = Mathf.Max(top, (float)System.Math.Abs(each.Value));
            return most[(kind, axis)] = top;
        }

        /// <summary>맨 위 막대의 끝 — 열 성에 이른 가장 센 무공.</summary>
        public static float Root(ArtKind kind, int might)
        {
            float top = 1f;
            foreach (MartialArt art in MartialArtCatalog.All)
                if (art.Kind == kind)
                    foreach (Alignment side in new[] { Alignment.Orthodox, Alignment.Unorthodox, Alignment.Demonic })
                        top = Mathf.Max(top, PowerOf(art, AlignmentCurve.PowerMultiplier(side, AlignmentCurve.MaxProficiency(side)), might));
            return top;
        }
    }
}
