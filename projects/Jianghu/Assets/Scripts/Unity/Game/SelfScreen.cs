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

            // 막대의 끝은 셋이 같다. 그래야 어느 단전이 깊은지 길이로 견준다.
            int top = 25;
            foreach (Dantian each in GrowthView.All) top = Mathf.Max(top, state.DantianOf(each));
            top = top <= 25 ? 25 : top <= 50 ? 50 : top <= 100 ? 100 : Mathf.CeilToInt(top / 100f) * 100;
            CharacterStats body2 = state.WholeStats;
            string[] gives = { "오성 " + state.Comprehension + "%   대성공 " + state.GreatChance + "%   민첩 " + body2.Agility, "공격 " + body2.Attack + "   기백 " + body2.Ardor + "%", "체력 " + body2.MaxHealth + "   방어 " + body2.Defense + "   기력 " + body2.MaxQi };
            for (int i = 0; i < GrowthView.All.Length; i++)
            {
                Dantian which = GrowthView.All[i];
                float y = -104f - i * 112f;
                RawImage icon = InkUi.Icon(sheet, GrowthView.GlyphOf(which));
                InkUi.Pin(icon.gameObject, 0f, 1f, 36, y + 4, 96, 96, 0f, 1f);
                Word(sheet, Growth.Names[i], 144, y - 4, 120, 28, InkUi.Black, true);
                Word(sheet, gives[i], 262, y - 4, 420, 24, InkUi.Slate, true);
                Stripe.Draw(sheet, "Depth" + i, 144, y - 48, 650, 22, state.ReleasedOf(which) / (float)top, state.DantianOf(which) / (float)top, GrowthView.ColorOf(which), new Color(0.3f, 0.27f, 0.25f, 0.42f));
                Word(sheet, "성장 " + state.Growth.RateOf(which) + "%", 686, y - 4, 120, 20, InkUi.Ash, false);
                Word(sheet, state.ReleasedOf(which).ToString(), 810, y - 40, 90, 30, GrowthView.ColorOf(which), true);
            }
            if (state.Growth.ReleaseIn(state) < 100)
            {
                RawImage seal = InkUi.Icon(sheet, Glyph.Sealed);
                InkUi.Pin(seal.gameObject, 0f, 1f, 660, -92, 52, 52, 0f, 1f);
                Word(sheet, "봉인된 몫", 716, -100, 140, 23, InkUi.Ash, true);
            }
            GrowthView.Traits(InkUi.Pin(InkUi.Group(sheet, "Traits"), 0f, 1f, 44, -456, 840, 260, 0f, 1f), state.Growth.TraitsIn(state), 840f);

            // 뜻풀이는 맨 나중에 얹는다. 먼저 얹으면 아래 줄에 가려진다.
            for (int i = 0; i < GrowthView.All.Length; i++)
            {
                Image spot = InkUi.Fill(sheet, "About " + Growth.Names[i], Color.clear, true);
                InkUi.Pin(spot.gameObject, 0f, 1f, 36, -100f - i * 112f, 860, 96, 0f, 1f);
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
