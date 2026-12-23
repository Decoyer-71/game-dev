using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>일지 — 본줄기 · 의뢰 · 소문. 하나를 골라 화면 구석에 띄워 두고 좇는다. 무엇을 먼저 할지는 사람이 정한다.</summary>
    internal sealed class JournalScreen : GameScreen, IVisit
    {
        private readonly Transform list, detail;
        private Quest open;
        private bool done;

        private static string FollowMark(Quest quest) => "좇는일:" + quest.Name;

        /// <summary>화면 구석에 띄울 일. 고른 것이 없거나 끝났으면 맨 앞의 열린 일이다.</summary>
        public static Quest Tracked(GameApp app)
        {
            Quest first = null;
            foreach (Quest quest in app.Library.Quests)
            {
                if (quest.StatusOf(app.State) != QuestStatus.Open) continue;
                if (app.State.MarkOf(FollowMark(quest)) != 0) return quest;
                first ??= quest;
            }
            return first;
        }

        private static void Follow(GameApp app, Quest chosen)
        {
            foreach (Quest quest in app.Library.Quests)
                if (quest == chosen || app.State.MarkOf(FollowMark(quest)) != 0) app.State.SetMark(FollowMark(quest), quest == chosen ? 1 : 0);
        }

        public JournalScreen(GameApp app) : base(app, "Diary")
        {
            Image dim = InkUi.Fill(Root, "Dim", new Color(0.025f, 0.04f, 0.09f, 0.62f), true);
            InkUi.Place(dim.gameObject, 0, 0, 1, 1);
            Text title = InkUi.Label(Root, "Title", "일지", 46, InkUi.Gold, TextAnchor.MiddleLeft, true).Outlined();
            InkUi.Pin(title.gameObject, 0f, 1f, 78, -22, 400, 64, 0f, 1f);
            Button close = InkUi.Button(Root, "CloseDiary", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            Image left = InkUi.Panel(Root, "Quests", InkUi.InkSoft, "Jade");
            InkUi.Place(left.gameObject, 0, 0, 0.42f, 1, 60, 40, 10, 116);
            list = left.transform;
            Image right = InkUi.Panel(Root, "Detail", InkUi.Ink);
            InkUi.Place(right.gameObject, 0.42f, 0, 1, 1, 10, 40, 60, 116);
            detail = InkUi.Group(right.transform, "Body").transform;
            open = Tracked(app);
            Refresh();
        }

        private void Refresh()
        {
            JourneyState state = App.State;
            Quest tracked = Tracked(App);
            UiFactory.Clear(list);
            RectTransform rows = InkUi.Scroll(list, "Rows");
            float y = -10f;
            foreach (QuestStatus status in new[] { QuestStatus.Open, QuestStatus.Done })
            {
                var kinds = new List<string>();
                foreach (Quest quest in App.Library.Quests) if (quest.StatusOf(state) == status && !kinds.Contains(quest.Kind)) kinds.Add(quest.Kind);
                foreach (string kind in status == QuestStatus.Open ? kinds : kinds.Count > 0 ? new List<string> { "마친 일" } : kinds)
                {
                    Text head = InkUi.Label(rows, "Head", kind, 24, InkUi.Gold, TextAnchor.MiddleLeft, true);
                    InkUi.Pin(head.gameObject, 0f, 1f, 32, y, 300, 40, 0f, 1f);
                    y -= 44f;
                    foreach (Quest each in App.Library.Quests)
                    {
                        if (each.StatusOf(state) != status || status == QuestStatus.Open && each.Kind != kind) continue;
                        Quest quest = each;
                        Button button = InkUi.Button(rows, "Quest " + quest.Name, (quest == tracked ? "◆ " : "") + quest.Name, 24, () => { open = quest; Refresh(); }, quest == open);
                        InkUi.Place(button.gameObject, 0, 1, 1, 1, 28, y - 52, 30, -y);
                        y -= 60f;
                    }
                    y -= 10f;
                }
            }
            rows.sizeDelta = new Vector2(0f, -y + 12f);

            UiFactory.Clear(detail);
            if (open == null) return;
            bool going = open.StatusOf(state) == QuestStatus.Open;
            Text name = InkUi.Label(detail, "Name", open.Name, 36, InkUi.Gold, TextAnchor.UpperLeft, true);
            InkUi.Place(name.gameObject, 0, 0, 1, 1, 44, 0, 40, 30);
            Text kindLine = InkUi.Label(detail, "Kind", going ? open.Kind : open.Kind + " · 마침", 22, InkUi.Faint, TextAnchor.UpperLeft);
            InkUi.Place(kindLine.gameObject, 0, 0, 1, 1, 44, 0, 40, 84);
            Text about = InkUi.Label(detail, "About", open.About, 26, InkUi.Paper, TextAnchor.UpperLeft);
            InkUi.Place(about.gameObject, 0, 0, 1, 1, 44, 0, 40, 134);
            if (!going) return;
            Quest.Step step = open.Now(state);
            if (step != null)
            {
                Text now = InkUi.Label(detail, "Now", "◆ " + step.Text + (step.PlaceName.Length > 0 ? "\n     장소 — " + step.PlaceName : ""), 28, InkUi.Jade, TextAnchor.UpperLeft, true);
                InkUi.Place(now.gameObject, 0, 0, 1, 1, 44, 0, 40, 320);
            }
            Button follow = InkUi.Button(detail, "Follow", open == tracked ? "화면에 표시 중" : "화면에 표시", 26, () => { Follow(App, open); Refresh(); }, true);
            InkUi.Pin(follow.gameObject, 1f, 0f, -36, 30, 270, 62, 1f, 0f);
            follow.interactable = open != tracked;
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !Input.GetKeyDown(KeyCode.Escape) && !Input.GetKeyDown(KeyCode.J)) yield return null;
        }
    }
}
