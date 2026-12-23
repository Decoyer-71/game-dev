using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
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
        private LearnedArt picked;
        private bool done;

        public ArtsScreen(GameApp app) : base(app, "Arts")
        {
            InkUi.Page(Root);
            InkUi.Heading(Root, "무공");

            Image left = InkUi.Panel(Root, "List", Color.white, "Sheet");
            InkUi.Place(left.gameObject, 0, 0, 0.38f, 1, 60, 40, 10, 116);
            list = InkUi.Scroll(left.transform, "Scroll");
            Image right = InkUi.Panel(Root, "Detail", Color.white, "Sheet");
            InkUi.Place(right.gameObject, 0.38f, 0, 1, 1, 10, 40, 60, 116);
            detail = InkUi.Group(right.transform, "Body").transform;

            Button invent = InkUi.Button(Root, "Invent", "무공 창안", 24, () => app.StartCoroutine(OpenInvent()), true);
            InkUi.Pin(invent.gameObject, 1f, 1f, -256, -34, 280, 56, 1f, 1f);
            Button close = InkUi.Button(Root, "Close", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            Button order = InkUi.Button(Root, "OpenOrder", "초식 순서", 24, () => app.StartCoroutine(OpenOrder()), true);
            InkUi.Pin(order.gameObject, 1f, 1f, -552, -34, 220, 56, 1f, 1f);

            lore = InkUi.Label(Root, "LoreLeft", "", 28, InkUi.Slate, TextAnchor.MiddleRight, true);
            InkUi.Pin(lore.gameObject, 1f, 1f, -796, -34, 260, 56, 1f, 1f);
            picked = app.State.Arts.Count > 0 ? app.State.Arts[0] : null;
            Refresh();
        }

        private void Refresh()
        {
            lore.text = "심득 " + App.State.Lore;
            UiFactory.Clear(list);
            UiFactory.Clear(detail);
            float y = -12f;
            foreach ((ArtKind kind, string label) in Kinds)
            {
                Text head = InkUi.Label(list, label, label, 24, InkUi.Bronze, TextAnchor.MiddleLeft, true);
                InkUi.Pin(head.gameObject, 0f, 1f, 30, y, 300, 34, 0f, 1f);
                y -= 44f;
                int count = 0;
                foreach (LearnedArt art in App.State.Arts)
                {
                    if (art.Art.Kind != kind) continue;
                    LearnedArt mine = art;
                    bool worn = App.State.EquippedIn(kind) == art;
                    Button row = InkUi.Button(list, "Art " + art.Art.Name, art.Art.Name, 26,
                        () => { picked = mine; Refresh(); }, art == picked);
                    InkUi.Place(row.gameObject, 0, 1, 1, 1, 26, y - 56, 26, -y);
                    Text title = row.transform.Find("Text").GetComponent<Text>();
                    title.alignment = TextAnchor.MiddleLeft;
                    InkUi.Place(title.gameObject, 0, 0, 1, 1, 46, 4, 90, 3);
                    Text stage = InkUi.Label(row.transform, "Stage", art.Stage + "성", 24, InkUi.Paper, TextAnchor.MiddleRight, true);
                    InkUi.Place(stage.gameObject, 0, 0, 1, 1, 0, 4, 20, 3);
                    if (!worn && App.State.IsWorn(art)) InkUi.Chip(row.transform, "순서", 46f + title.preferredWidth + 16f, 15f, InkUi.Jade, 26f);
                    else if (worn) InkUi.Chip(row.transform, "장착", 46f + title.preferredWidth + 16f, 15f, InkUi.Gold, 26f);
                    else if (!App.State.CanWield(art.Art)) InkUi.Chip(row.transform, "병기 없음", 46f + title.preferredWidth + 16f, 15f, InkUi.Faint, 26f);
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
            list.sizeDelta = new Vector2(list.sizeDelta.x, -y);
            if (picked != null) ShowDetail(picked);
        }

        private void ShowDetail(LearnedArt art)
        {
            Text name = InkUi.Label(detail, "Name", art.Art.Name, 48, InkUi.Black, TextAnchor.MiddleLeft, true);
            InkUi.Pin(name.gameObject, 0f, 1f, 40, -28, 560, 66, 0f, 1f);
            Text kind = InkUi.Label(detail, "Kind", Describe.Weapon(art.Art.Discipline) + (art.Art.Kind == ArtKind.Attack ? "법   " + Held(art.Art) : "")
                + (art.Art.QiCost > 0 ? "   기력 " + art.Art.QiCost : ""), 24, InkUi.Ash);
            InkUi.Pin(kind.gameObject, 0f, 1f, 42, -98, 420, 34, 0f, 1f);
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
                Image card = InkUi.Panel(detail, "Letter" + i, InkUi.Ink, "Glyph");
                InkUi.Pin(card.gameObject, 0f, 1f, 42 + i * 180, -146, 164, 198, 0f, 1f);
                Text hanja = InkUi.Label(card.transform, "Hanja", letters[i].Hanja.ToString(), 74, InkUi.Gold, TextAnchor.MiddleCenter);
                InkUi.Place(hanja.gameObject, 0, 0.42f, 1, 1);
                Text read = InkUi.Label(card.transform, "Read", letters[i].Korean + "\n" + letters[i].Meaning, 24, InkUi.Paper, TextAnchor.MiddleCenter);
                InkUi.Place(read.gameObject, 0, 0, 1, 0.42f, 4, 8, 4, 0);
            }

            var notes = new List<(string head, string body)>
            {
                ("글자", art.Stage >= Invention.InsightStage ? "모두 깨쳤다. 무공 창안에 쓸 수 있다."
                    : Invention.InsightStage + "성에 이르면 깨친다. 깨친 글자는 무공 창안에 쓴다."),
            };
            if (art.Art.Kind == ArtKind.Attack)
            {
                Morpheme form = CrisisRule.FormOf(art.Art);
                if (form != null) notes.Add(("형", form.Hanja + "   " + form.Meaning));
                notes.Add(("절초", "반드시 명중하는 강공. 적의 살초를 받아친다."));
            }
            else if (art.Art.Kind == ArtKind.Internal) notes.Add(("절초", "체력과 기력을 되찾고 상태이상을 푼다. 적의 살초를 막아 낸다."));
            else notes.Add(("절초", "모든 적을 베고 잔영을 남긴다. 잔영은 다음 살초를 한 번 흘려보낸다."));
            AffinityGrade fit = Affinity.Of(App.State.Alignment, art.Art);
            if (fit != AffinityGrade.Fit) notes.Add((Affinity.NameOf(fit), "몸에 맞지 않는다. 심득이 더 들고 " + Affinity.MaxStage(fit) + "성에서 막힌다."));
            if (App.State.IsAtPeak(art)) notes.Add(("수련", art.IsMastered ? "완숙의 경지다." : "이 몸으로는 여기까지다."));
            else
            {
                int next = Mathf.Min(MartialStage.MaxStage, art.Stage + 1), cost = App.State.TrainCost(art);
                double after = AlignmentCurve.PowerMultiplier(art.EffectiveAlignment, MartialStage.ProficiencyForStage(next));
                notes.Add(("수련", next + "성이 되면 위력이 " + Mathf.Max(1, Mathf.RoundToInt((float)(after / art.PowerMultiplier - 1.0) * 100f)) + "% 오른다."
                    + (App.State.Lore < cost ? " 심득이 " + (cost - App.State.Lore) + " 모자란다." : "")));
            }
            float at = -372f;
            foreach ((string head, string body) in notes)
            {
                Text label = InkUi.Label(detail, "Head", head, 24, InkUi.Bronze, TextAnchor.UpperLeft, true);
                InkUi.Pin(label.gameObject, 0f, 1f, 42, at, 70, 34, 0f, 1f);
                Text line = InkUi.Label(detail, "Note", body, 24, InkUi.Black, TextAnchor.UpperLeft);
                RectTransform box = InkUi.Place(line.gameObject, 0, 1, 1, 1, 122, at - 34, 42, -at);
                float tall = line.cachedTextGeneratorForLayout.GetPreferredHeight(line.text, line.GetGenerationSettings(new Vector2(box.rect.width, 0f))) / line.pixelsPerUnit;
                box.offsetMin = new Vector2(box.offsetMin.x, at - tall);
                at -= Mathf.Max(34f, tall) + 14f;
            }

            bool worn = App.State.EquippedIn(art.Art.Kind) == art, wield = App.State.CanWield(art.Art);
            Button equip = InkUi.Button(detail, "Equip", worn ? "장착 중" : wield ? "장착" : ShopScreen.KindOf(art.Art.Discipline) + " 필요", 25, () => { App.State.Equip(art); Refresh(); }, true);
            InkUi.Pin(equip.gameObject, 0f, 0f, 40, 36, 260, 64, 0f, 0f);
            equip.interactable = !worn && wield;
            Button train = InkUi.Button(detail, "Train", App.State.IsAtPeak(art) ? "더 오를 데 없음" : "수련   심득 " + App.State.TrainCost(art) + "   " + JourneyState.TrainDays + "일", 25, () =>
            {
                App.State.Train(art);
                Sound.Play("finisher", 0.5f, 1.2f);
                App.Announce(new[] { art.Art.Name + " " + art.Stage + "성" });
                foreach (LearnedArt fresh in App.State.TakeInsights()) App.Announce(new[] { Invention.InsightLine(fresh) });
                Refresh();
            });
            InkUi.Pin(train.gameObject, 0f, 0f, 316, 36, 320, 64, 0f, 0f);
            train.interactable = App.State.CanTrain(art);
        }

        /// <summary>이 무공을 쓸 때 손에 드는 것.</summary>
        private string Held(MartialArt art)
        {
            Weapon weapon = Weapon.Needed(art) ? App.State.WeaponOf(art.Discipline) : null;
            return weapon != null ? weapon.Name : Weapon.Needed(art) ? ShopScreen.KindOf(art.Discipline) + " 없음" : "맨손";
        }

        private IEnumerator OpenOrder()
        {
            Root.gameObject.SetActive(false);
            var order = new OrderScreen(App);
            yield return order.Run();
            order.Close();
            Root.gameObject.SetActive(true);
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
            while (!done && !(Root.gameObject.activeSelf && Dismissed(KeyCode.C))) yield return null;
        }
    }
}
