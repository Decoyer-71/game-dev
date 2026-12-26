using System.Collections;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>휴식 — 객잔과 노숙. 무엇이 얼마나 나아지는지 고르기 전에 다 보인다.</summary>
    internal sealed class RestScreen : GameScreen, IVisit
    {
        private bool done, inBed;
        private System.Action slept;

        public RestScreen(GameApp app, Place place) : base(app, "Resting")
        {
            JourneyState state = app.State;
            Image dim = InkUi.Fill(Root, "Dim", new Color(0.03f, 0.028f, 0.027f, 0.55f), true);
            InkUi.Place(dim.gameObject, 0, 0, 1, 1);
            Text title = InkUi.Label(Root, "Title", "휴식", 46, InkUi.Gold, TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Pin(title.gameObject, 0.5f, 0.5f, 0, 322, 300, 60);

            bool inn = place.InnPrice > 0;
            int price = app.Library.InnPriceNow(state), care = app.Library.CareNow(state);          // 고을의 명성이 깎아 주고 더 돌봐 준다
            Card("Lodge", 0, "객잔 1박", "room_night", 0.30f, 100, state.Injury - JourneyState.InjuryHealedAtInn - care, inn ? price : -1, inn ? "충만한 기운" : "이 고을에 없음", inn && state.Silver >= price, () => Sleep(() => app.Library.Lodge(state), true));
            Card("Camp", 1, "노숙 1박", "camp_night", 0.44f, state.Vigor + JourneyState.VigorAtCamp, state.Injury - JourneyState.InjuryHealedPerDay - care, 0, "", true, () => Sleep(() => app.Library.Camp(state, 1), false));
            Card("Breather", 2, "숨 고르기", "camp_morning", 0.44f, state.Vigor + JourneyState.VigorPerBreather, state.Injury, 0, "두 시진", state.Vigor < 100, () =>
            {
                state.Breathe();
                Sound.Play("heal", 0.6f);
                App.Announce(new[] { state.HourName + ". 체력 " + state.Vigor + "%" });
                done = true;
            });

            Button close = InkUi.Button(Root, "CloseRest", "취소", 24, () => done = true);
            InkUi.Pin(close.gameObject, 0.5f, 0.5f, 0, -312, 220, 56);
        }

        private void Sleep(System.Action act, bool bed) { inBed = bed; slept = act; }

        /// <summary>쉬는 곳 한 장 — 그 자리의 그림, 차오를 체력(밝은 데까지), 아물 내상, 치를 값.</summary>
        /// <param name="from">그림에서 잘라 보일 왼쪽 끝(0~1).</param>
        /// <param name="price">0 이면 값이 없고, 0 보다 작으면 묵을 곳이 없다.</param>
        private void Card(string name, int index, string label, string picture, float from, int vigor, int injury, int price, string extra, bool open, UnityEngine.Events.UnityAction act)
        {
            const float wide = 396f, tall = 500f, view = 236f;
            JourneyState state = App.State;
            Button card = InkUi.Button(Root, name, "", 20, act, open);
            InkUi.Pin(card.gameObject, 0.5f, 0.5f, (index - 1) * 420f, 10, wide, tall);
            card.interactable = open;
            Transform at = card.transform;
            RawImage scene = InkUi.Picture(at, "Scene", Resources.Load<Texture2D>("Rest/" + picture));
            float across = view > 0f ? (wide - 44f) / view * scene.texture.height * 0.62f / scene.texture.width : 1f;
            scene.uvRect = new Rect(Mathf.Min(from, 1f - across), 0.16f, across, 0.62f);
            scene.color = open ? Color.white : new Color(0.42f, 0.42f, 0.46f);
            InkUi.Pin(scene.gameObject, 0.5f, 1f, 0, -20, wide - 44f, view, 0.5f, 1f);
            Text head = InkUi.Label(at, "Head", label, 32, open ? InkUi.Gold : InkUi.Faint, TextAnchor.MiddleLeft, true).Outlined();
            InkUi.Pin(head.gameObject, 0f, 1f, 34, -262, 210, 46, 0f, 1f);
            if (price > 0)
            {
                InkUi.Pin(Relics.Show(at, "Coin", RelicKind.Coin, 0).gameObject, 1f, 1f, -88, -268, 34, 34, 1f, 1f);
                Text cost = InkUi.Label(at, "Price", price.ToString(), 27, state.Silver >= price ? InkUi.Gold : InkUi.Blood, TextAnchor.MiddleLeft, true).Outlined();
                InkUi.Pin(cost.gameObject, 1f, 1f, -24, -264, 58, 42, 1f, 1f);
            }
            if (price < 0)
            {
                Text none = InkUi.Label(at, "None", extra, 24, InkUi.Faint, TextAnchor.MiddleLeft);
                InkUi.Pin(none.gameObject, 0f, 1f, 36, -320, 320, 40, 0f, 1f);
                return;
            }
            Gauge life = Relics.Vessel(at, "Vigor", VesselKind.Dragon, PlaceScreen.VigorGreen, 336f, out float high);
            InkUi.Pin(life.gameObject, 0f, 1f, 30, -318, 336, high, 0f, 1f);
            life.Preview(state.Vigor / 100f, vigor / 100f);
            // 지금의 옥패와 자고 난 옥패. 성한 몸이면 옥패를 내지 않는다.
            if (state.Injury > 0)
            {
                InkUi.Pin(Relics.Show(at, "Hurt", RelicKind.Jade, Relics.CrackOf(state.Injury)).gameObject, 0f, 0f, 34, 40, 64, 64, 0f, 0f);
                Text after = InkUi.Label(at, "Heal", injury < state.Injury ? "내상 " + Mathf.Max(0, injury) + "%" : "내상 그대로", 24, injury < state.Injury ? InkUi.Jade : InkUi.Faint, TextAnchor.MiddleLeft, true);
                InkUi.Pin(after.gameObject, 0f, 0f, 108, 52, 150, 40, 0f, 0f);
            }
            if (extra.Length == 0) return;
            Text more = InkUi.Label(at, "Extra", extra, 24, InkUi.Paper, TextAnchor.MiddleRight, true);
            InkUi.Pin(more.gameObject, 1f, 0f, -34, 52, 140, 40, 1f, 0f);
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && slept == null && !Dismissed(KeyCode.R)) yield return null;
            if (slept == null) yield break;
            var night = new SleepScene(App, inBed);
            yield return night.Run(slept);
            night.Close();
            JourneyState state = App.State;
            App.Stage.Daylight(state.Hour, true);          // 자는 동안 지난 하늘은 보이지 않는다
            App.StartCoroutine(App.Uncover());
            App.Announce(new[] { state.Day + "일째 아침. 체력 " + state.Vigor + "%" + (state.Injury > 0 ? "   내상 " + state.Injury + "%" : "") });
        }
    }
}
