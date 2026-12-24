using System;
using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>수련하고 채비할 사람 — 나이거나 함께 걷는 동료다. 무공 · 장비 · 인물 화면이 누구의 것이든 같은 꼴로 그린다.</summary>
    internal sealed class Trainee
    {
        public string Name { get; private set; }
        public string Look { get; private set; }
        public JourneyState Body { get; private set; }

        /// <summary>동료. 나면 null.</summary>
        public Companion Mate { get; private set; }

        public bool Woman => Mate != null && Mate.Woman;

        public static Trainee Me(GameApp app) => new Trainee { Name = app.State.HeroName, Look = app.HeroFace, Body = app.State };

        public static Trainee Of(GameApp app, Companion who) => new Trainee { Name = who.Name, Look = who.Look, Body = who.BodyIn(app.State), Mate = who };

        /// <summary>나와, 나설 차례인 동료, 쉬는 동료.</summary>
        public static List<Trainee> All(GameApp app)
        {
            var all = new List<Trainee> { Me(app) };
            List<Companion> party = app.Library.Party(app.State);
            foreach (Companion who in party) all.Add(Of(app, who));
            foreach (Companion who in app.Library.Following(app.State)) if (!party.Contains(who)) all.Add(Of(app, who));
            return all;
        }

        /// <summary>몸담은 문파. 없으면 강호.</summary>
        public string SchoolName()
        {
            var mine = new List<string>();
            foreach (string school in Affinity.Schools) if (Body.BelongsTo(school)) mine.Add(school);
            return mine.Count > 0 ? string.Join(" · ", mine) : "강호";
        }
    }

    /// <summary>누구를 볼지 고르는 판. 단추에는 지금 보는 사람의 얼굴이 있고, 누르면 모두가 펼쳐진다.</summary>
    internal static class Roster
    {
        /// <summary>지금 보는 사람의 단추. 혼자면 놓지 않는다.</summary>
        public static void Switch(GameApp app, Transform root, Trainee now, float x, Action<Trainee> onPick)
        {
            Transform old = root.Find("Roster");
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            List<Trainee> all = Trainee.All(app);
            if (all.Count < 2) return;
            Button button = InkUi.Button(root, "Roster", now.Name, 25, () => app.StartCoroutine(Choose(app, "누구를 볼까", all, now, onPick)));
            InkUi.Pin(button.gameObject, 0f, 1f, x, -34, 250, 56, 0f, 1f);
            InkUi.Place(button.transform.Find("Text").gameObject, 0, 0, 1, 1, 56, 4, 12, 3);
            Gem.Set(button.transform, "Face", now.Look, now.Name, 52f, InkUi.Gold, 34f, 28f);
        }

        /// <summary>사람을 늘어놓고 하나를 고르게 한다.</summary>
        public static IEnumerator Choose(GameApp app, string title, List<Trainee> all, Trainee now, Action<Trainee> onPick)
        {
            const int across = 3;
            const float wide = 372f, tall = 164f;
            var board = new RosterBoard(app, title);
            Trainee picked = null;
            for (int i = 0; i < all.Count; i++)
            {
                Trainee each = all[i];
                Button card = InkUi.Button(board.Rows, "Who " + each.Name, "", 24, () => { picked = each; board.Done = true; }, now != null && each.Name == now.Name);
                InkUi.Pin(card.gameObject, 0f, 1f, 10 + i % across * (wide + 14f), -10 - i / across * (tall + 14f), wide, tall, 0f, 1f);
                Gem.Set(card.transform, "Face", each.Look, each.Name, 104f, InkUi.Gold, 78f, tall * 0.5f);
                Line(card.transform, "Name", each.Name, 28, InkUi.Paper, 92f);
                Line(card.transform, "School", each.SchoolName(), 21, InkUi.Faint, 56f);
                Line(card.transform, "Depth", "레벨 " + each.Body.Level + "   심득 " + each.Body.Lore, 21, InkUi.Gold, 24f);
            }
            board.Rows.sizeDelta = new Vector2(0f, (all.Count + across - 1) / across * (tall + 14f) + 20f);
            yield return board.Run();
            board.Close();
            if (picked != null) onPick(picked);
        }

        private static void Line(Transform card, string name, string word, int size, Color color, float y)
        {
            Text text = InkUi.Label(card, name, word, size, color, TextAnchor.MiddleLeft, name == "Name");
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(text.gameObject, 0f, 0f, 144, y, 210, size + 12, 0f, 0f);
        }

        private sealed class RosterBoard : GameScreen
        {
            public readonly RectTransform Rows;
            public bool Done;

            public RosterBoard(GameApp app, string title) : base(app, "RosterBoard")
            {
                InkUi.Place(InkUi.Fill(Root, "Dim", new Color(0.02f, 0.02f, 0.025f, 0.93f), true).gameObject, 0, 0, 1, 1);
                InkUi.Heading(Root, title);
                Button close = InkUi.Button(Root, "CloseRoster", "닫기", 24, () => Done = true);
                InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
                Rows = InkUi.Scroll(InkUi.Place(InkUi.Group(Root, "People"), 0, 0, 1, 1, 170, 60, 170, 170), "Rows");
            }

            public IEnumerator Run()
            {
                yield return null;
                while (!Done && !Dismissed()) yield return null;
            }
        }
    }
}
