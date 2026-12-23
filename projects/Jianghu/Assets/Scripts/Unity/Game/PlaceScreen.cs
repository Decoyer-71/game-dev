using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>머무는 곳. 여기서 사람을 만나고, 쉬고, 갈고닦고, 길을 떠난다.</summary>
    internal sealed class PlaceScreen : GameScreen
    {
        private readonly Text day, injury;
        private readonly Transform menu;
        private bool done;

        /// <summary>고른 이야기. 길을 떠났거나 나갔으면 null.</summary>
        public StoryScene Chosen { get; private set; }

        /// <summary>표지로 돌아간다.</summary>
        public bool Leaving { get; private set; }

        public PlaceScreen(GameApp app) : base(app, "Place")
        {
            Place place = app.Library.Places[app.State.Place];
            app.Stage.ClearActors();
            app.Stage.Show(place.Stage);
            app.Stage.Enter("주인공", -1.4f, true).Rest = DotMotion.Stand;
            app.Stage.Aim(StageShot.Wide, 0f);

            Image sign = InkUi.Panel(Root, "Sign", InkUi.Ink);
            InkUi.Pin(sign.gameObject, 0f, 1f, 32, -28, 508, 206, 0f, 1f);
            Text name = InkUi.Label(sign.transform, "Name", place.Name, 42, InkUi.Gold, TextAnchor.UpperLeft, true);
            InkUi.Place(name.gameObject, 0, 0, 1, 1, 36, 0, 32, 18);
            Text about = InkUi.Label(sign.transform, "About", place.Description, 24, InkUi.Paper, TextAnchor.UpperLeft);
            InkUi.Place(about.gameObject, 0, 0, 1, 1, 36, 12, 32, 88);

            Image status = InkUi.Panel(Root, "Status", InkUi.Ink, "Jade");
            InkUi.Pin(status.gameObject, 1f, 1f, -32, -28, 460, 66, 1f, 1f);
            day = InkUi.Label(status.transform, "Day", "", 24, InkUi.Paper, TextAnchor.MiddleLeft);
            InkUi.Place(day.gameObject, 0, 0, 0.42f, 1, 24, 0, 0, 0);
            injury = InkUi.Label(status.transform, "Injury", "", 24, InkUi.Faint, TextAnchor.MiddleRight);
            InkUi.Place(injury.gameObject, 0.42f, 0, 1, 1, 0, 0, 24, 0);

            menu = InkUi.Group(Root, "Menu").transform;
            Refresh();
        }

        private void Refresh()
        {
            JourneyState state = App.State;
            day.text = "강호 " + state.Day + "일째";
            injury.text = state.Injury > 0 ? "내상 " + state.Injury + "%" : "몸이 성하다";
            injury.color = state.Injury > 0 ? InkUi.Blood : InkUi.Jade;

            UiFactory.Clear(menu);
            var rows = new List<(string name, string label, UnityEngine.Events.UnityAction act, bool strong)>();
            foreach (StoryScene scene in App.Library.OpenScenes(state))
            {
                StoryScene picked = scene;
                rows.Add(("Scene " + scene.Name, scene.Title, () => { Chosen = picked; done = true; }, true));
            }
            rows.Add(("Arts", "무공을 살핀다", () => App.StartCoroutine(OpenArts()), false));
            rows.Add(("Rest", state.Injury > 0 ? "하루 쉰다 — 내상이 아문다" : "하루 쉰다", () => { state.Rest(1); After(); }, false));
            rows.Add(("Road", "길을 떠난다", () => App.StartCoroutine(OpenMap()), false));
            rows.Add(("Quit", "표지로", () => { Leaving = true; done = true; }, false));

            for (int i = 0; i < rows.Count; i++)
            {
                Button button = InkUi.Button(menu, rows[i].name, rows[i].label, 25, rows[i].act, rows[i].strong);
                InkUi.Pin(button.gameObject, 1f, 0f, -32, 32 + (rows.Count - 1 - i) * 76, 460, 64, 1f, 0f);
            }
        }

        /// <summary>날이 지났다. 그 사이 저절로 시작되는 이야기가 있으면 화면을 내준다.</summary>
        private void After()
        {
            App.Save();
            if (App.Library.AutomaticScene(App.State) != null) done = true;
            else Refresh();
        }

        private IEnumerator OpenArts()
        {
            Root.gameObject.SetActive(false);
            var arts = new ArtsScreen(App);
            yield return arts.Run();
            Root.gameObject.SetActive(true);
            arts.Close();
            After();
        }

        private IEnumerator OpenMap()
        {
            Root.gameObject.SetActive(false);
            var map = new MapScreen(App);
            yield return map.Run();
            Root.gameObject.SetActive(true);
            map.Close();
            if (map.Travelled) done = true;
        }

        public IEnumerator Run()
        {
            while (!done) yield return null;
        }
    }
}
