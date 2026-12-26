using System.Collections;
using System.Collections.Generic;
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

        /// <summary>새로 핀 단전. 이 화면을 보이기 전에 하나씩 맞이한다.</summary>
        private readonly List<Dantian> waiting = new List<Dantian>();

        public SelfScreen(GameApp app, Trainee of = null) : base(app, "Self")
        {
            if (of == null) waiting = app.State.WaitingBlooms();
            Look(of ?? Trainee.Me(app));
            if (waiting.Count > 0) Root.gameObject.SetActive(false);
        }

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
            if (state.Growth.HasWebs)
            {
                Button guide = InkUi.Button(Root, "Guide", "개화 안내", 24, () => App.StartCoroutine(Away(Help(who))));
                InkUi.Pin(guide.gameObject, 1f, 1f, -262, -34, 190, 56, 1f, 1f);
            }
            if (who.Mate == null) Wardrobe();
            Image back = InkUi.Panel(Root, "Sheet", 1f, Cut.Paper);
            InkUi.Place(back.gameObject, 0, 0, 1, 1, 600, 40, 60, 116);
            Transform sheet = back.transform;

            bool peak = state.Level >= JourneyState.MaxLevel;
            Word(sheet, "레벨", 44, -26, 70, 26, InkUi.Bronze, true);
            Word(sheet, state.Level.ToString(), 112, -14, 90, 44, InkUi.Black, true);
            Stripe.Draw(sheet, "Exp", 210, -40, 450, 18, peak ? 1f : state.Exp / (float)state.ExpNeeded, 0f, InkUi.Moss, Color.clear);
            Word(sheet, peak ? "최고 레벨" : "경험 " + state.Exp + " / " + state.ExpNeeded, 676, -30, 240, 23, InkUi.Ash, false);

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
            Text caption = InkUi.Label(bed, "Caption", state.Growth.HasWebs ? "단전 선택으로 특성망 열람" : "", 22, InkUi.Faint, TextAnchor.MiddleCenter, true);
            InkUi.Place(caption.gameObject, 0, 1, 1, 1, 16, -46, 16, 6);
            Image rule = InkUi.Fill(bed, "CaptionRule", new Color(1f, 1f, 1f, 0.16f));
            InkUi.Place(rule.gameObject, 0, 1, 1, 1, 24, -49, 24, 47.5f);
            Transform gates = InkUi.Place(InkUi.Group(bed, "Gates"), 0, 0, 1, 1, 0, 0, 0, 42).transform;
            // 기운의 줄은 숫자를 지나지 않게, 숫자 끝에서 다음 단전까지만 긋는다.
            for (int i = 0; i + 1 < GrowthView.All.Length; i++)
                QiFlow.Draw(gates, 194f + i * GrowthView.Step + GrowthView.DepthEnd(state, GrowthView.All[i]), 18f + (i + 1) * GrowthView.Step, -92f);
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
            button.onClick.AddListener(() => { Sound.Play("page", 0.8f); App.StartCoroutine(Away(OpenWeb(who, which))); });
        }

        /// <summary>이 화면을 감추고 딸린 화면에 다녀온다.</summary>
        private IEnumerator Away(IEnumerator visit)
        {
            if (away) yield break;
            away = true;
            Root.gameObject.SetActive(false);
            yield return visit;
            Root.gameObject.SetActive(true);
            away = false;
        }

        private IEnumerator OpenWeb(Trainee who, Dantian which)
        {
            var web = new BloomScreen(App, who, which);
            yield return web.Run();
            web.Close();
            Look(web.Who);
        }

        /// <summary>안내의 가운데에는 가장 깊은 단전이 핀다.</summary>
        private IEnumerator Help(Trainee who)
        {
            Dantian deep = Dantian.Upper;
            foreach (Dantian each in GrowthView.All) if (who.Body.ReleasedOf(each) > who.Body.ReleasedOf(deep)) deep = each;
            return BloomGuide.Show(App, who, deep, false);
        }

        /// <summary>새로 핀 단전을 하나씩 알린다. 특성망을 열어 보았으면 이 화면으로 돌아와 다시 볼 자리를 알게 하고, 미루었으면 바로 닫는다.</summary>
        private IEnumerator Greet()
        {
            Trainee me = Trainee.Me(App);
            bool opened = false;
            foreach (Dantian which in waiting)
            {
                App.State.GreetBloom(which);
                bool go = false;
                yield return BloomGuide.Show(App, me, which, true, () => go = true);
                if (!go) continue;
                opened = true;
                yield return OpenWeb(me, which);
            }
            Trait crown = App.State.TakeTriune();
            if (crown != null) yield return TraitTale.Play(App, me, new[] { crown });
            if (!opened) done = true;
        }

        /// <summary>차림 화면으로 가는 문. 흉상의 발치에 지금 입은 옷의 이름과 모은 수가 선다.</summary>
        private void Wardrobe()
        {
            Protagonist hero = App.Library.HeroOf(App.State);
            if (hero == null || hero.Outfits.Count == 0) return;
            int owned = 1;
            foreach (Outfit each in hero.Outfits) if (each.IsEarned(App.State)) owned++;
            Button open = InkUi.Button(Root, "Wardrobe", "", 24, () => App.StartCoroutine(Away(Change())), true);
            InkUi.Pin(open.gameObject, 0f, 0f, 296, 30, 420, 84, 0.5f, 0f);
            Transform face = open.transform;
            // 옷을 고르는 곳임을 그림이 먼저 말한다 — 지금 옷을 입고 선 작은 몸
            Texture2D sheet = DotSheet.Load(App.HeroLook);
            Image light = Skew.On(InkUi.Fill(face, "Light", new Color(InkUi.Accent.r, InkUi.Accent.g, InkUi.Accent.b, 0.75f)), 0.3f);
            InkUi.Pin(light.gameObject, 0f, 0.5f, 64, 0, 72, 66);
            RawImage dot = InkUi.Picture(face, "Dot", sheet);
            dot.uvRect = DotSheet.CellUv(sheet, DotSheet.Has(sheet, DotMotion.Stand) ? DotMotion.Stand : DotMotion.Guard, 0);
            InkUi.Pin(dot.gameObject, 0f, 0f, 66, -6, DotSheet.CellWidth * 5f / 3f, DotSheet.CellHeight * 5f / 3f, 0.5f, 0f);
            Text what = InkUi.Label(face, "What", "차림 바꾸기", 29, InkUi.Paper, TextAnchor.MiddleLeft, true);
            InkUi.Pin(what.gameObject, 0f, 0.5f, 118, 15, 200, 38, 0f, 0.5f);
            Text worn = InkUi.Label(face, "Worn", hero.WornBy(App.State)?.Name ?? "처음 옷", 20, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(worn.gameObject, 0f, 0.5f, 118, -19, 200, 28, 0f, 0.5f);
            Text count = InkUi.Label(face, "Count", owned + " / " + (hero.Outfits.Count + 1), 26, InkUi.Paper, TextAnchor.MiddleRight, true);
            InkUi.Pin(count.gameObject, 1f, 0.5f, -30, 0, 90, 40, 1f, 0.5f);
        }

        private IEnumerator Change()
        {
            var room = new WardrobeScreen(App);
            yield return room.Run();
            room.Close();
            Look(Trainee.Me(App));
        }

        private static void Word(Transform parent, string word, float x, float y, float width, int size, Color color, bool bold)
        {
            Text text = InkUi.Label(parent, "Word", word, size, color, TextAnchor.UpperLeft, bold);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(text.gameObject, 0f, 1f, x, y, width, size + 8, 0f, 1f);
        }

        public IEnumerator Run()
        {
            if (waiting.Count > 0) yield return Away(Greet());
            if (done) yield break;
            yield return null;
            while (!done && !(!away && Dismissed(KeyCode.P))) yield return null;
        }
    }
}
