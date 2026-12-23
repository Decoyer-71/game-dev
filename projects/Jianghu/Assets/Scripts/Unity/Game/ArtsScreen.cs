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
            Image dim = InkUi.Fill(Root, "Dim", new Color(0.025f, 0.04f, 0.09f, 0.62f), true);
            InkUi.Place(dim.gameObject, 0, 0, 1, 1);
            Text title = InkUi.Label(Root, "Title", "무공", 46, InkUi.Gold, TextAnchor.MiddleLeft, true).Outlined();
            InkUi.Pin(title.gameObject, 0f, 1f, 78, -22, 400, 64, 0f, 1f);

            Image left = InkUi.Panel(Root, "List", InkUi.InkSoft, "Jade");
            InkUi.Place(left.gameObject, 0, 0, 0.38f, 1, 60, 40, 10, 116);
            list = InkUi.Scroll(left.transform, "Scroll");
            Image right = InkUi.Panel(Root, "Detail", InkUi.Ink);
            InkUi.Place(right.gameObject, 0.38f, 0, 1, 1, 10, 40, 60, 116);
            detail = InkUi.Group(right.transform, "Body").transform;

            Button invent = InkUi.Button(Root, "Invent", "무공 창안", 24, () => app.StartCoroutine(OpenInvent()), true);
            InkUi.Pin(invent.gameObject, 1f, 1f, -256, -34, 280, 56, 1f, 1f);
            Button close = InkUi.Button(Root, "Close", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);

            lore = InkUi.Label(Root, "LoreLeft", "", 28, InkUi.Sky, TextAnchor.MiddleRight, true).Outlined();
            InkUi.Pin(lore.gameObject, 1f, 1f, -560, -34, 300, 56, 1f, 1f);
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
                Text head = InkUi.Label(list, label, label, 24, InkUi.Gold, TextAnchor.MiddleLeft, true);
                InkUi.Pin(head.gameObject, 0f, 1f, 30, y, 300, 34, 0f, 1f);
                y -= 44f;
                int count = 0;
                foreach (LearnedArt art in App.State.Arts)
                {
                    if (art.Art.Kind != kind) continue;
                    LearnedArt mine = art;
                    bool worn = App.State.EquippedIn(kind) == art;
                    Button row = InkUi.Button(list, "Art " + art.Art.Name, art.Art.Name + "   " + art.Stage + "성" + (worn ? "   · 장착 중" : App.State.CanWield(art.Art) ? "" : "   · 병기 없음"), 24,
                        () => { picked = mine; Refresh(); }, art == picked);
                    InkUi.Place(row.gameObject, 0, 1, 1, 1, 26, y - 56, 26, -y);
                    y -= 64f;
                    count++;
                }
                if (count == 0)
                {
                    Text none = InkUi.Label(list, label + " 없음", "없음", 24, InkUi.Faint);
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
            Text name = InkUi.Label(detail, "Name", art.Art.Name, 48, InkUi.Paper, TextAnchor.MiddleLeft, true);
            InkUi.Pin(name.gameObject, 0f, 1f, 40, -28, 560, 66, 0f, 1f);
            Text kind = InkUi.Label(detail, "Kind", Describe.Weapon(art.Art.Discipline) + (art.Art.Kind == ArtKind.Attack ? "법 (" + Held(art.Art) + ")" : "") + " · " + art.Stage + "성 / " + MartialStage.MaxStage + "성"
                + (art.Art.QiCost > 0 ? " · 기력 " + art.Art.QiCost : ""), 24, InkUi.Faint);
            InkUi.Pin(kind.gameObject, 0f, 1f, 42, -98, 700, 34, 0f, 1f);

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

            var notes = new List<string>
            {
                art.Stage >= Invention.InsightStage ? "글자 - 깨침. 무공 창안에 쓸 수 있다."
                    : "글자 - " + Invention.InsightStage + "성에 이르면 깨친다. 깨친 글자는 무공 창안에 쓴다.",
            };
            if (art.Art.Kind == ArtKind.Attack)
            {
                Morpheme form = CrisisRule.FormOf(art.Art);
                if (form != null) notes.Add("형 - " + form.Hanja + "(" + form.Meaning + ").");
                notes.Add("절초 - 반드시 명중하는 강공. 적의 살초를 받아칠 수 있다.");
            }
            else if (art.Art.Kind == ArtKind.Internal) notes.Add("절초 - 체력과 기력을 회복하고 상태이상을 해소한다. 적의 살초를 막아낼 수 있다.");
            else notes.Add("절초 - 모든 적을 공격하고 잔영을 남긴다. 잔영은 다음 살초를 한 번 흘려보낸다. 적의 살초를 피할 수 있다.");
            notes.Add("");
            if (art.IsMastered) notes.Add("수련 - 완숙.");
            else
            {
                int next = Mathf.Min(MartialStage.MaxStage, art.Stage + 1), cost = JourneyState.TrainCost(art);
                double after = AlignmentCurve.PowerMultiplier(art.EffectiveAlignment, MartialStage.ProficiencyForStage(next));
                notes.Add("수련 - " + art.Stage + "성 → " + next + "성. 위력 " + art.PowerMultiplier.ToString("0.00") + "배 → " + after.ToString("0.00") + "배.");
                if (App.State.Lore < cost) notes.Add("심득이 " + (cost - App.State.Lore) + " 모자란다. 심득은 싸움에서 얻는다.");
            }
            Text about = InkUi.Label(detail, "About", string.Join("\n", notes), 24, InkUi.Paper, TextAnchor.UpperLeft);
            InkUi.Place(about.gameObject, 0, 0, 1, 1, 42, 118, 42, 366);

            bool worn = App.State.EquippedIn(art.Art.Kind) == art, wield = App.State.CanWield(art.Art);
            Button equip = InkUi.Button(detail, "Equip", worn ? "장착 중" : wield ? "장착" : ShopScreen.KindOf(art.Art.Discipline) + " 필요", 25, () => { App.State.Equip(art); Refresh(); }, true);
            InkUi.Pin(equip.gameObject, 0f, 0f, 40, 36, 260, 64, 0f, 0f);
            equip.interactable = !worn && wield;
            Button train = InkUi.Button(detail, "Train", art.IsMastered ? "완숙" : "수련 · 심득 " + JourneyState.TrainCost(art) + " · " + JourneyState.TrainDays + "일", 25, () =>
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
            while (!done && !(Root.gameObject.activeSelf && Input.GetKeyDown(KeyCode.Escape))) yield return null;
        }
    }
}
