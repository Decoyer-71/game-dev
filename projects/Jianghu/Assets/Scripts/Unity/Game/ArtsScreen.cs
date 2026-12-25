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
        private readonly Text lore;
        private readonly Button invent, evenly, blend;
        private LearnedArt picked;
        private MartialArt lost;                  // 고른 사문 무공. 아직 되살리지 않은 것이다
        private bool done;
        private Trainee who;
        private JourneyState Mine => who.Body;

        public ArtsScreen(GameApp app) : base(app, "Arts")
        {
            who = Trainee.Me(app);
            InkUi.Page(Root);
            InkUi.Heading(Root, "무공");

            Image left = InkUi.Panel(Root, "List", 1f, Cut.Paper);
            InkUi.Place(left.gameObject, 0, 0, 0.38f, 1, 60, 40, 10, 116);
            list = InkUi.Scroll(left.transform, "Scroll");
            Image right = InkUi.Panel(Root, "Detail", 1f, Cut.Paper);
            InkUi.Place(right.gameObject, 0.38f, 0, 1, 1, 10, 40, 60, 116);
            detail = InkUi.Group(right.transform, "Body").transform;

            // 새 무공은 나만 짓는다. 동료에게는 맡겨 두는 단추가 선다.
            invent = InkUi.Button(Root, "Invent", "무공 창안", 24, () => app.StartCoroutine(OpenInvent()), true);
            InkUi.Pin(invent.gameObject, 1f, 1f, -256, -34, 280, 56, 1f, 1f);
            evenly = InkUi.Button(Root, "Evenly", "알아서 수련", 24, TrainEvenly, true);
            InkUi.Pin(evenly.gameObject, 1f, 1f, -256, -34, 280, 56, 1f, 1f);
            Button close = InkUi.Button(Root, "Close", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            Button order = InkUi.Button(Root, "OpenOrder", "초식 순서", 24, () => app.StartCoroutine(OpenOrder()), true);
            InkUi.Pin(order.gameObject, 1f, 1f, -552, -34, 220, 56, 1f, 1f);

            blend = InkUi.Button(Root, "Blending", "구결 혼합", 24, () => app.StartCoroutine(OpenBlend()), true);
            InkUi.Pin(blend.gameObject, 1f, 1f, -788, -34, 200, 56, 1f, 1f);

            lore = InkUi.Label(Root, "LoreLeft", "", 28, InkUi.Paper, TextAnchor.MiddleRight, true);
            InkUi.Pin(lore.gameObject, 1f, 1f, -1036, -34, 220, 56, 1f, 1f);
            Look(who);
        }

        /// <summary>이 사람의 무공을 펼친다.</summary>
        private void Look(Trainee whom)
        {
            who = whom;
            picked = Mine.EquippedIn(ArtKind.Attack) ?? (Mine.Arts.Count > 0 ? Mine.Arts[0] : null);
            lost = null;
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
            Refresh();
        }

        private void Refresh()
        {
            lore.text = "심득 " + Mine.Lore;
            Roster.Switch(App, Root, who, 250f, Look);
            invent.gameObject.SetActive(who.Mate == null);
            blend.gameObject.SetActive(who.Mate == null);
            evenly.gameObject.SetActive(who.Mate != null);
            evenly.interactable = who.Mate != null && Mine.CanTrainAny();
            UiFactory.Clear(list);
            UiFactory.Clear(detail);
            float y = -12f;
            foreach ((ArtKind kind, string label) in Kinds)
            {
                Text head = InkUi.Label(list, label, label, 24, InkUi.Bronze, TextAnchor.MiddleLeft, true);
                InkUi.Pin(head.gameObject, 0f, 1f, 30, y, 300, 34, 0f, 1f);
                y -= 44f;
                int count = 0;
                foreach (LearnedArt art in Mine.Arts)
                {
                    if (art.Art.Kind != kind) continue;
                    LearnedArt mine = art;
                    bool worn = Mine.EquippedIn(kind) == art;
                    Button row = InkUi.Button(list, "Art " + art.Art.Name, art.Art.Name, 26,
                        () => { picked = mine; lost = null; Refresh(); }, art == picked && lost == null);
                    InkUi.Place(row.gameObject, 0, 1, 1, 1, 26, y - 56, 26, -y);
                    Text title = row.transform.Find("Text").GetComponent<Text>();
                    title.alignment = TextAnchor.MiddleLeft;
                    InkUi.Place(title.gameObject, 0, 0, 1, 1, 46, 4, 90, 3);
                    Text stage = InkUi.Label(row.transform, "Stage", art.Stage + "성", 24, InkUi.Paper, TextAnchor.MiddleRight, true);
                    InkUi.Place(stage.gameObject, 0, 0, 1, 1, 0, 4, 20, 3);
                    if (!worn && Mine.IsWorn(art)) InkUi.Chip(row.transform, "순서", 46f + title.preferredWidth + 16f, 15f, InkUi.Jade, 26f);
                    else if (worn) InkUi.Chip(row.transform, "장착", 46f + title.preferredWidth + 16f, 15f, InkUi.Gold, 26f);
                    else if (!Mine.CanWield(art.Art)) InkUi.Chip(row.transform, "병기 없음", 46f + title.preferredWidth + 16f, 15f, InkUi.Faint, 26f);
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
            list.sizeDelta = new Vector2(list.sizeDelta.x, -y);
            if (lost != null) ShowDetail(new LearnedArt(lost, 0, Mine.Alignment));
            else if (picked != null) ShowDetail(picked);
        }

        /// <summary>연무장이 먼 문파에서 온 동료는 사문의 무공을 스스로 되살린다.</summary>
        private float ShowLost(float y)
        {
            List<MartialArt> left = Heritage.Of(App.Library, who.Mate, Mine);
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
                InkUi.Place(title.gameObject, 0, 0, 1, 1, 46, 4, 90, 3);
                InkUi.Chip(row.transform, Describe.Weapon(art.Discipline) + (art.Kind == ArtKind.Attack ? "법" : ""), 46f + title.preferredWidth + 16f, 15f, InkUi.Faint, 26f);
                y -= 64f;
            }
            return y - 18f;
        }

        private void ShowDetail(LearnedArt art)
        {
            Text name = InkUi.Label(detail, "Name", art.Art.Name, 48, InkUi.Black, TextAnchor.MiddleLeft, true);
            InkUi.Pin(name.gameObject, 0f, 1f, 40, -28, 560, 66, 0f, 1f);
            Text kind = InkUi.Label(detail, "Kind", (art.Art.IsWandererArt ? "강호" : art.Art.School) + "   " + (art.Art.Secret != null ? "절대비기   " : "") + Describe.Weapon(art.Art.Discipline) + (art.Art.Kind == ArtKind.Attack ? "법   " + Held(art.Art) : "")
                + (art.Art.QiCost > 0 ? "   기력 " + art.Art.QiCost : ""), 24, InkUi.Ash);
            InkUi.Pin(kind.gameObject, 0f, 1f, 42, -98, 570, 34, 0f, 1f);
            // 성취는 숫자 대신 붉은 먹점으로 찬다.
            for (int i = 0; i < MartialStage.MaxStage; i++)
            {
                Image dot = InkUi.Fill(detail, "Stage" + i, i < art.Stage ? InkUi.Crimson : new Color(0.2f, 0.18f, 0.17f, 0.2f));
                dot.sprite = InkUi.Frame("disc");
                InkUi.Pin(dot.gameObject, 1f, 1f, -46 - (MartialStage.MaxStage - 1 - i) * 26, -114, 17, 17);
            }

            IReadOnlyList<Morpheme> letters = Invention.LettersOf(art.Art);
            for (int i = 0; i < letters.Count; i++)
            {
                Image card = InkUi.Panel(detail, "Letter" + i, 0.94f, Cut.Card);
                InkUi.Pin(card.gameObject, 0f, 1f, 42 + i * 180, -146, 164, 198, 0f, 1f);
                Text hanja = InkUi.Label(card.transform, "Hanja", letters[i].Hanja.ToString(), 74, InkUi.Gold, TextAnchor.MiddleCenter);
                InkUi.Place(hanja.gameObject, 0, 0.42f, 1, 1);
                Text read = InkUi.Label(card.transform, "Read", letters[i].Korean + "\n" + letters[i].Meaning, 24, InkUi.Paper, TextAnchor.MiddleCenter);
                InkUi.Place(read.gameObject, 0, 0, 1, 0.42f, 4, 8, 4, 0);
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
                return;
            }
            bool worn = Mine.EquippedIn(art.Art.Kind) == art, wield = Mine.CanWield(art.Art);
            Button equip = InkUi.Button(detail, "Equip", worn ? "장착 중" : wield ? "장착" : ShopScreen.KindOf(art.Art.Discipline) + " 필요", 25, () => { Mine.Equip(art); Refresh(); }, true);
            InkUi.Pin(equip.gameObject, 0f, 0f, 40, 36, 260, 64, 0f, 0f);
            equip.interactable = !worn && wield;
            Button train = InkUi.Button(detail, "Train", Mine.IsAtPeak(art) ? "더 오를 데 없음" : "수련   심득 " + Mine.TrainCost(art) + (who.Mate == null ? "   " + JourneyState.TrainDays + "일" : ""), 25, () => { if (!training) App.StartCoroutine(Meditate(art)); });
            InkUi.Pin(train.gameObject, 0f, 0f, 316, 36, 320, 64, 0f, 0f);
            train.interactable = Mine.CanTrain(art);
        }

        /// <summary>
        /// 능력치 막대. 같은 종류의 무공 가운데 가장 센 것을 끝으로 삼아 길이로 견준다. 맨 위의 본바탕은 수련하면 느는 몫까지 이어 그린다.
        /// </summary>
        private void ShowPower(LearnedArt art)
        {
            const float left = 172f, width = 330f;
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
                Text gain = InkUi.Label(detail, "PowerGain", "+" + (then - now) + (leap > art.Stage + 1 ? "  " + leap + "성" : ""), 24, new Color(0.70f, 0.44f, 0.05f), TextAnchor.MiddleLeft, true);
                InkUi.Pin(gain.gameObject, 0f, 1f, left + width + 26 + number.preferredWidth, y, 130, 38, 0f, 1f);
            }
            y -= 52f;

            int shown = 0;
            foreach (StatAxisValue axis in ArtScale.Of(art.Art))
            {
                if (++shown > 5) break;
                Row(axis.Name, y, 22);
                Stripe.Draw(detail, "Axis " + axis.Name, left, y - 9, width, 14, Mathf.Max(0.04f, (float)System.Math.Abs(axis.Value) / ArtScale.Most(kind, axis.Name)), 0f, axis.Name == "기력소모" == axis.IsGain ? new Color(0.62f, 0.25f, 0.20f, 0.75f) : InkUi.Moss, Color.clear);
                Text value = InkUi.Label(detail, "Value", axis.Text, 22, axis.Name == "기력소모" == axis.IsGain ? InkUi.Crimson : InkUi.Moss, TextAnchor.MiddleLeft, true);
                InkUi.Pin(value.gameObject, 0f, 1f, left + width + 18, y, 130, 32, 0f, 1f);
                y -= 36f;
            }

            void Row(string word, float at, int size)
            {
                Text name = InkUi.Label(detail, "Axis", word, size, InkUi.Black, TextAnchor.MiddleLeft, true);
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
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
            lines.Add(of.Kind == ArtKind.Attack ? (Glyph.Duel, "절초  필중의 강공", InkUi.Black) : of.Kind == ArtKind.Internal ? (Glyph.Guard, "절초  회복과 호신강기", InkUi.Black) : (Glyph.Dodge, "절초  한 번 더 움직임과 잔영", InkUi.Black));
            lines.Add((Glyph.Arts, Invention.IsOwn(of) ? art.Stage >= Invention.MasteryStage ? "몸에 밴 나의 무공" : (art.Stage >= Invention.InsightStage ? Invention.MasteryStage : Invention.InsightStage) + "성에 " + Growth.Names[(int)used] + " +" + Invention.OwnInsight
                : art.Stage >= Invention.InsightStage ? "습득 구결" : Invention.InsightStage + "성에 구결 습득", art.Stage >= Invention.InsightStage ? InkUi.Moss : InkUi.Ash));
            AffinityGrade fit = Affinity.Of(Mine, of);
            if (fit != AffinityGrade.Fit) lines.Add((Glyph.Sealed, Affinity.NameOf(fit) + "  " + Affinity.MaxStage(fit) + "성이 끝", InkUi.Crimson));
            float y = -362f;
            foreach ((Glyph glyph, string word, Color ink) in lines)
            {
                RawImage icon = y > -363f ? GrowthView.Icon(detail, used, who.Woman) : InkUi.Icon(detail, glyph);          // 첫 줄은 단전이다
                InkUi.Pin(icon.gameObject, 1f, 1f, -232, y, 38, 38, 1f, 1f);
                Text text = InkUi.Label(detail, "Trait", word, 22, ink, TextAnchor.MiddleLeft, true);
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(text.gameObject, 1f, 1f, -10, y, 214, 38, 1f, 1f);
                y -= 42f;
            }
        }

        /// <summary>절대비기만의 한 줄. 단추 바로 위에 금빛으로 선다.</summary>
        private void ShowSecret(MartialArt art)
        {
            Image bed = InkUi.Panel(detail, "Secret", 0.95f, Cut.Card);
            InkUi.Place(bed.gameObject, 0, 0, 1, 0, 36, 112, 30, -200);
            Text rule = InkUi.Label(bed.transform, "Words", art.Secret.Words, 26, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Place(rule.gameObject, 0, 0.46f, 1, 1, 28, 0, 20, 4);
            Text tale = InkUi.Label(bed.transform, "Tale", SecretArts.TaleOf(art), 20, InkUi.Paper);
            InkUi.Place(tale.gameObject, 0, 0, 1, 0.46f, 28, 8, 20, 0);
        }

        private bool training;

        private IEnumerator Meditate(LearnedArt art)
        {
            training = true;
            bool great = Mine.WillBeGreat();
            var trance = new MeditateScreen(App, who, art, great);
            yield return trance.Run();
            Mine.Train(art, great);
            Refresh();
            trance.Close();
            foreach (LearnedArt fresh in Mine.TakeInsights()) App.Announce(new[] { Invention.InsightLine(fresh) });
            training = false;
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
