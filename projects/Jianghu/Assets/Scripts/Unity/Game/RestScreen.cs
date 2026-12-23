using System.Collections;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>휴식 — 객잔과 노숙. 무엇이 얼마나 나아지는지 고르기 전에 다 보인다.</summary>
    internal sealed class RestScreen : GameScreen, IVisit
    {
        private bool done;

        public RestScreen(GameApp app, Place place) : base(app, "Resting")
        {
            JourneyState state = app.State;
            Image dim = InkUi.Fill(Root, "Dim", new Color(0.025f, 0.04f, 0.09f, 0.55f), true);
            InkUi.Place(dim.gameObject, 0, 0, 1, 1);
            Image panel = InkUi.Panel(Root, "Panel", InkUi.Ink);
            InkUi.Pin(panel.gameObject, 0.5f, 0.5f, 0, 0, 900, 460);
            Text title = InkUi.Label(panel.transform, "Title", "휴식", 40, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(title.gameObject, 0f, 1f, 44, -26, 300, 56, 0f, 1f);
            Text now = InkUi.Label(panel.transform, "Now", "내상 " + state.Injury + "%   ·   은전 " + state.Silver, 24, InkUi.Paper, TextAnchor.MiddleRight);
            InkUi.Pin(now.gameObject, 1f, 1f, -44, -30, 460, 50, 1f, 1f);

            bool inn = place.InnPrice > 0;
            Row(panel.transform, "Lodge", 0, inn ? "객잔 1박 — 은전 " + place.InnPrice : "객잔 — 이곳에는 없음",
                "내상 -" + JourneyState.InjuryHealedAtInn + "%   ·   다음 전투를 기세 " + JourneyState.FreshMomentum + "으로 시작",
                inn && state.Silver >= place.InnPrice && (state.Injury > 0 || !state.Fresh), () => state.Lodge(place.InnPrice));
            Row(panel.transform, "Camp", 1, "노숙 1박 — 무료", "내상 -" + JourneyState.InjuryHealedPerDay + "%", state.Injury > 0, () => state.Rest(1));

            Button close = InkUi.Button(panel.transform, "CloseRest", "취소", 24, () => done = true);
            InkUi.Pin(close.gameObject, 0.5f, 0f, 0, 26, 220, 56, 0.5f, 0f);
        }

        private void Row(Transform parent, string name, int index, string label, string effect, bool open, System.Action act)
        {
            Button button = InkUi.Button(parent, name, label, 27, () =>
            {
                act();
                Sound.Play("heal", 0.6f);
                App.Announce(new[] { App.State.Injury > 0 ? "하루가 지났다. 내상 " + App.State.Injury + "%" : App.State.Fresh ? "하루가 지났다. 기운이 충만하다." : "하루가 지났다. 내상이 다 나았다." });
                done = true;
            }, true);
            InkUi.Pin(button.gameObject, 0.5f, 1f, 0, -100 - index * 124, 812, 62, 0.5f, 1f);
            button.interactable = open;
            Text about = InkUi.Label(parent, name + " 효과", effect, 23, open ? InkUi.Jade : InkUi.Faint, TextAnchor.MiddleCenter);
            InkUi.Pin(about.gameObject, 0.5f, 1f, 0, -166 - index * 124, 812, 36, 0.5f, 1f);
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !Input.GetKeyDown(KeyCode.Escape)) yield return null;
        }
    }
}
