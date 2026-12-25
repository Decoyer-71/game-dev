using System.Collections;
using Jianghu.Core.Characters;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>인물 화면 — 레벨과 경험, 단전 셋이 얼마나 깊은지, 그래서 몸이 어떤지, 타고난 특성이 무엇인지.</summary>
    internal sealed class SelfScreen : GameScreen, IVisit
    {
        private bool done, away;

        public SelfScreen(GameApp app, Trainee of = null) : base(app, "Self") => Look(of ?? Trainee.Me(app));

        private void Look(Trainee who)
        {
            UiFactory.Clear(Root);
            JourneyState state = who.Body;
            InkUi.Page(Root);
            Texture2D bust = DotSheet.LoadPortrait(who.Look);
            if (bust != null)
            {
                RawImage body = InkUi.Picture(Root, "Body", bust);
                InkUi.Pin(body.gameObject, 0f, 0f, 270, 0, 720f * bust.width / bust.height, 720, 0.5f, 0f);
            }
            InkUi.Heading(Root, who.Name);
            Roster.Switch(App, Root, who, Look);
            Button close = InkUi.Button(Root, "CloseSelf", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            if (who.Mate == null) Wardrobe();
            Image back = InkUi.Panel(Root, "Sheet", 1f, Cut.Paper);
            InkUi.Place(back.gameObject, 0, 0, 1, 1, 600, 40, 60, 116);
            Transform sheet = back.transform;

            bool peak = state.Level >= JourneyState.MaxLevel;
            Word(sheet, "레벨", 44, -26, 70, 26, InkUi.Bronze, true);
            Word(sheet, state.Level.ToString(), 112, -14, 90, 44, InkUi.Black, true);
            Stripe.Draw(sheet, "Exp", 210, -40, 450, 18, peak ? 1f : state.Exp / (float)state.ExpNeeded, 0f, InkUi.Moss, Color.clear);
            Word(sheet, peak ? "더 오를 데 없음" : "경험 " + state.Exp + " / " + state.ExpNeeded, 676, -30, 240, 23, InkUi.Ash, false);

            // 고리의 끝은 셋이 같다. 그래야 어느 단전이 깊은지 눈으로 견준다.
            int top = 25;
            foreach (Dantian each in GrowthView.All) top = Mathf.Max(top, state.DantianOf(each));
            top = top <= 25 ? 25 : top <= 50 ? 50 : top <= 100 ? 100 : Mathf.CeilToInt(top / 100f) * 100;
            CharacterStats body2 = state.WholeStats;
            (string, string)[][] gives =
            {
                new[] { ("오성", state.Comprehension + "%"), ("대성공", state.GreatChance + "%"), ("민첩", body2.Agility.ToString()) },
                new[] { ("공격", body2.Attack.ToString()), ("기백", body2.Ardor + "%") },
                new[] { ("체력", body2.MaxHealth.ToString()), ("방어", body2.Defense.ToString()), ("기력", body2.MaxQi.ToString()) },
            };
            Transform bed = InkUi.Panel(sheet, "Meridian", 1f, Cut.Slab).transform;
            InkUi.Place(bed.gameObject, 0, 1, 1, 1, 26, -446, 26, 72);

            // 뜻풀이의 자리는 판의 맨 윗줄에 늘 비워 둔다. 띄우는 창이 없으니 아무것도 가리지 않는다.
            Text caption = InkUi.Label(bed, "Caption", state.Growth.HasWebs ? "단전을 누르면 특성망" : "", 22, InkUi.Faint, TextAnchor.MiddleCenter, true);
            InkUi.Place(caption.gameObject, 0, 1, 1, 1, 16, -46, 16, 6);
            Image rule = InkUi.Fill(bed, "CaptionRule", new Color(1f, 1f, 1f, 0.16f));
            InkUi.Place(rule.gameObject, 0, 1, 1, 1, 24, -49, 24, 47.5f);
            Transform gates = InkUi.Place(InkUi.Group(bed, "Gates"), 0, 0, 1, 1, 0, 0, 0, 42).transform;
            // 기운의 줄은 숫자를 지나지 않게, 숫자 끝에서 다음 단전까지만 긋는다.
            for (int i = 0; i + 1 < GrowthView.All.Length; i++)
                QiFlow.Draw(gates, 194f + i * GrowthView.Step + 29f * state.ReleasedOf(GrowthView.All[i]).ToString().Length, 18f + (i + 1) * GrowthView.Step, -92f);
            for (int i = 0; i < GrowthView.All.Length; i++)
            {
                Dantian which = GrowthView.All[i];
                GrowthView.Gate(gates, which, who, 24f + i * GrowthView.Step, top, gives[i]);
                Spot(gates, which, who, caption);
            }
            GrowthView.Traits(InkUi.Pin(InkUi.Group(sheet, "Traits"), 0f, 1f, 44, -462, 840, GrowthView.Tall, 0f, 1f), state.Traits, 840f);
        }

        /// <summary>단전 하나를 덮는 자리. 올리면 뜻풀이가 윗줄에 뜨고, 누르면 그 단전의 특성망이 열린다.</summary>
        private void Spot(Transform gates, Dantian which, Trainee who, Text caption)
        {
            Image spot = InkUi.Fill(gates, "Web" + (int)which, Color.clear, true);
            InkUi.Pin(spot.gameObject, 0f, 1f, 16f + (int)which * GrowthView.Step, -8f, GrowthView.Step - 12f, 318, 0f, 1f);
            Caption.On(spot.gameObject, caption, GrowthView.MeaningOf(which), InkUi.Gold);
            if (who.Body.WebOf(which) == null) return;
            var button = spot.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { Sound.Play("page", 0.8f); App.StartCoroutine(OpenWeb(who, which)); });
        }

        private IEnumerator OpenWeb(Trainee who, Dantian which)
        {
            if (away) yield break;
            away = true;
            Root.gameObject.SetActive(false);
            var web = new BloomScreen(App, who, which);
            yield return web.Run();
            web.Close();
            Root.gameObject.SetActive(true);
            Look(web.Who);
            away = false;
        }

        /// <summary>얻은 차림을 차례로 갈아입는 단추. 처음 옷밖에 없으면 없다.</summary>
        private void Wardrobe()
        {
            Protagonist hero = App.Library.HeroOf(App.State);
            var owned = new System.Collections.Generic.List<Outfit> { null };
            foreach (Outfit each in hero.Outfits) if (each.IsEarned(App.State)) owned.Add(each);
            if (owned.Count < 2) return;
            Outfit worn = hero.WornBy(App.State), next = owned[(owned.IndexOf(worn) + 1) % owned.Count];
            Button change = InkUi.Button(Root, "Wardrobe", worn == null ? "처음 옷" : worn.Name, 24, () =>
            {
                hero.Wear(App.State, next);
                Look(Trainee.Me(App));
            });
            InkUi.Pin(change.gameObject, 0f, 0f, 270, 34, 300, 56, 0.5f, 0f);
        }

        private static void Word(Transform parent, string word, float x, float y, float width, int size, Color color, bool bold)
        {
            Text text = InkUi.Label(parent, "Word", word, size, color, TextAnchor.UpperLeft, bold);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(text.gameObject, 0f, 1f, x, y, width, size + 8, 0f, 1f);
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !(!away && Dismissed(KeyCode.P))) yield return null;
        }
    }
}
