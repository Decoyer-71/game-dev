using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>표지판. 길목마다 팔 하나가 그쪽을 가리키고, 며칠 길인지와 그 너머의 고을이 적힌다. 좇는 일이 있는 쪽은 금빛이다. 팔을 누르면 그 길목으로 걸어간다.</summary>
    internal sealed class SignScreen : GameScreen, IVisit
    {
        private bool done;

        /// <summary>고른 길목. 그냥 닫았으면 null.</summary>
        public FieldGate Toward { get; private set; }

        public SignScreen(GameApp app, Place here, FieldPoint at) : base(app, "Signpost")
        {
            Image dim = InkUi.Fill(Root, "Dim", new Color(0.03f, 0.028f, 0.027f, 0.6f), true);
            InkUi.Place(dim.gameObject, 0, 0, 1, 1);

            Quest quest = JournalScreen.Tracked(app);
            Quest.Step step = quest?.Now(app.State);
            FieldGate goal = step != null && step.PlaceName.Length > 0 && step.PlaceName != here.Name ? app.Library.WayTo(here.Name, step.PlaceName, app.State)?.Gate : null;

            List<FieldGate> gates = new List<FieldGate>(here.Field.Gates).FindAll(g => !app.Library.IsSealed(app.State, g.To));
            gates.Sort((a, b) => b.At.Z.CompareTo(a.At.Z));
            const float arm = 126f;
            float tall = gates.Count * arm;
            Image post = InkUi.Fill(Root, "Post", new Color(0.23f, 0.15f, 0.10f));
            InkUi.Pin(post.gameObject, 0.5f, 0.5f, 0, -40, 34, tall + 190);
            Image grain = InkUi.Fill(post.transform, "Grain", new Color(0.36f, 0.25f, 0.17f));
            InkUi.Place(grain.gameObject, 0, 0, 0.3f, 1);
            Text title = InkUi.Label(Root, "Title", here.Name, 40, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined(3f);
            InkUi.Pin(title.gameObject, 0.5f, 0.5f, 0, tall * 0.5f + 92f, 700, 60);

            for (int i = 0; i < gates.Count; i++)
            {
                FieldGate gate = gates[i];
                bool left = gate.At.X < at.X, mine = gate == goal;
                float up = (float)(gate.At.Z - at.Z), aside = Mathf.Abs((float)(gate.At.X - at.X));
                string arrow = Mathf.Abs(up) > aside ? up > 0f ? "▲" : "▼" : left ? "◀" : "▶";
                Button board = InkUi.Button(Root, "To " + gate.To, "", 24, () => { Toward = gate; done = true; }, mine);
                RectTransform rect = InkUi.Pin(board.gameObject, 0.5f, 0.5f, left ? 56 : -56, tall * 0.5f - (i + 0.5f) * arm, 660, arm - 16f, left ? 1f : 0f, 0.5f);
                rect.localRotation = Quaternion.Euler(0f, 0f, (gate.To.Length * 5 + i * 3) % 4 - 1.5f);

                int days = app.Library.DaysTo(here.Name, gate.To);
                Text point = InkUi.Label(board.transform, "Arrow", arrow, 34, mine ? InkUi.Gold : InkUi.Bronze, TextAnchor.MiddleCenter, true);
                InkUi.Pin(point.gameObject, left ? 0f : 1f, 0.5f, left ? 24 : -24, 0, 54, 60, left ? 0f : 1f, 0.5f);
                Text name = InkUi.Label(board.transform, "Name", gate.To, 31, InkUi.Paper, TextAnchor.MiddleLeft, true);
                InkUi.Place(name.gameObject, 0, 0.5f, 1, 1, left ? 92 : 74, -6, 190, 8);
                Text far = InkUi.Label(board.transform, "Days", days > 0 ? days + "일 길" : "바로 앞", 24, InkUi.Gold, TextAnchor.MiddleRight, true);
                InkUi.Place(far.gameObject, 0, 0.5f, 1, 1, 380, -6, left ? 60 : 92, 8);

                var words = new List<string>();
                foreach ((string town, int more) in app.Library.Beyond(here.Name, gate)) if (words.Count < 3) words.Add(town + " " + more + "일");
                string below = mine ? step.Text + "   " + step.PlaceName : words.Count > 0 ? "너머   " + string.Join("  ·  ", words) : What(app.Library.Places[gate.To]);
                Text about = InkUi.Label(board.transform, "Beyond", below, 21, mine ? InkUi.Gold : InkUi.Faint, TextAnchor.MiddleLeft);
                InkUi.Place(about.gameObject, 0, 0, 1, 0.5f, left ? 92 : 74, 8, left ? 60 : 92, -8);
            }
            Button close = InkUi.Button(Root, "CloseSign", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -40, -30, 180, 56, 1f, 1f);
        }

        /// <summary>막다른 곳이면 거기 무엇이 있는지.</summary>
        private static string What(Place place)
        {
            var has = new List<string>();
            if (place.InnPrice > 0) has.Add("객잔");
            if (place.HasShop) has.Add(place.ShopName);
            return has.Count > 0 ? string.Join("  ·  ", has) : place.Description.Split('.')[0];
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !Dismissed()) yield return null;
        }
    }
}
