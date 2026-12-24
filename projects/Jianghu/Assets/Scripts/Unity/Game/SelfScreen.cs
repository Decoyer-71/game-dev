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
        private bool done;

        public SelfScreen(GameApp app) : base(app, "Self") => Look(Trainee.Me(app));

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
            Roster.Switch(App, Root, who, 600f, Look);
            Button close = InkUi.Button(Root, "CloseSelf", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            if (who.Mate == null) Wardrobe();
            Image back = InkUi.Panel(Root, "Sheet", 1f, Cut.Paper);
            InkUi.Place(back.gameObject, 0, 0, 1, 1, 600, 40, 60, 116);
            Transform sheet = back.transform;

            bool peak = state.Level >= JourneyState.MaxLevel;
            Word(sheet, "레벨", 44, -30, 70, 26, InkUi.Bronze, true);
            Word(sheet, state.Level.ToString(), 112, -20, 90, 44, InkUi.Black, true);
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
            InkUi.Place(bed.gameObject, 0, 1, 1, 1, 26, -442, 26, 82);
            QiFlow.Draw(bed, 96f, 96f + 2f * GrowthView.Step, -92f);
            for (int i = 0; i < GrowthView.All.Length; i++)
            {
                Dantian which = GrowthView.All[i];
                GrowthView.Gate(bed, which, who.Woman, 24f + i * GrowthView.Step, state.ReleasedOf(which), state.DantianOf(which), top, state.Growth.RateOf(which), gives[i]);
            }
            GrowthView.Traits(InkUi.Pin(InkUi.Group(sheet, "Traits"), 0f, 1f, 44, -456, 840, 260, 0f, 1f), state.Growth.TraitsIn(state), 840f);

            // 뜻풀이는 맨 나중에 얹는다. 먼저 얹으면 아래 줄에 가려진다.
            for (int i = 0; i < GrowthView.All.Length; i++)
            {
                Image spot = InkUi.Fill(bed, "About " + Growth.Names[i], Color.clear, true);
                InkUi.Pin(spot.gameObject, 0f, 1f, 16f + i * GrowthView.Step, -14f, GrowthView.Step - 12f, 320, 0f, 1f);
                Tooltip.Under(spot.gameObject, GrowthView.MeaningOf(GrowthView.All[i]));
            }
        }

        /// <summary>얻은 차림을 차례로 갈아입는 단추. 처음 옷밖에 없으면 없다.</summary>
        private void Wardrobe()
        {
            Protagonist hero = App.Library.HeroOf(App.State.Alignment);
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
            while (!done && !Dismissed(KeyCode.P)) yield return null;
        }
    }
}
