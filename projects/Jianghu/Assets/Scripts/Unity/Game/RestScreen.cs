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
            Image panel = InkUi.Panel(Root, "Panel", 0.94f, Cut.Slab);
            InkUi.Pin(panel.gameObject, 0.5f, 0.5f, 0, 0, 900, 584);
            Text title = InkUi.Label(panel.transform, "Title", "휴식", 40, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(title.gameObject, 0f, 1f, 44, -26, 300, 56, 0f, 1f);
            Text now = InkUi.Label(panel.transform, "Now", "체력 " + state.Vigor + "%   ·   내상 " + state.Injury + "%   ·   은전 " + state.Silver, 24, InkUi.Paper, TextAnchor.MiddleRight);
            InkUi.Pin(now.gameObject, 1f, 1f, -44, -30, 560, 50, 1f, 1f);

            bool inn = place.InnPrice > 0;
            int price = app.Library.InnPriceNow(state), care = app.Library.CareNow(state);          // 고을의 명성이 깎아 주고 더 돌봐 준다
            Row(panel.transform, "Lodge", 0, inn ? "객잔 1박   은전 " + price : "객잔   이곳에는 없음",
                "체력 100%   ·   내상 -" + (JourneyState.InjuryHealedAtInn + care) + "%   ·   다음 전투를 기세 " + JourneyState.FreshMomentum + "으로 시작",
                inn && state.Silver >= price, () => slept = () => app.Library.Lodge(state), true);
            Row(panel.transform, "Camp", 1, "노숙 1박 — 무료", "체력 +" + JourneyState.VigorAtCamp + "%   ·   내상 -" + (JourneyState.InjuryHealedPerDay + care) + "%", true, () => slept = () => app.Library.Camp(state, 1), false);
            Row(panel.transform, "Breather", 2, "숨 고르기 — 두 시진", "체력 +" + JourneyState.VigorPerBreather + "%", state.Vigor < 100, () =>
            {
                state.Breathe();
                Sound.Play("heal", 0.6f);
                App.Announce(new[] { state.HourName + ". 체력 " + state.Vigor + "%" });
                done = true;
            }, false);

            Button close = InkUi.Button(panel.transform, "CloseRest", "취소", 24, () => done = true);
            InkUi.Pin(close.gameObject, 0.5f, 0f, 0, 26, 220, 56, 0.5f, 0f);
        }

        private void Row(Transform parent, string name, int index, string label, string effect, bool open, System.Action act, bool bed)
        {
            Button button = InkUi.Button(parent, name, label, 27, () => { inBed = bed; act(); }, true);
            InkUi.Pin(button.gameObject, 0.5f, 1f, 0, -100 - index * 124, 812, 62, 0.5f, 1f);
            button.interactable = open;
            Text about = InkUi.Label(parent, name + " 효과", effect, 23, open ? InkUi.Jade : InkUi.Faint, TextAnchor.MiddleCenter);
            InkUi.Pin(about.gameObject, 0.5f, 1f, 0, -166 - index * 124, 812, 36, 0.5f, 1f);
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
