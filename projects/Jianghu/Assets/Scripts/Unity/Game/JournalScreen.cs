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

        private const string Main = "본줄기", Finished = "완료";

        /// <summary>접어 둔 묶음. 끝난 일은 쌓이기만 하므로 처음에는 접혀 있다. 일지를 닫았다 열어도 그대로다.</summary>
        private static readonly HashSet<string> Folded = new HashSet<string> { Finished };

        private static string FollowMark(Quest quest) => "좇는일:" + quest.Name;

        /// <summary>화면 구석에 띄울 일. 고른 것이 없거나 끝났으면 열린 본줄기, 그것도 없으면 맨 앞의 열린 일이다.</summary>
        public static Quest Tracked(GameApp app)
        {
            Quest first = null;
            foreach (Quest quest in app.Library.Quests)
            {
                if (quest.StatusOf(app.State) != QuestStatus.Open) continue;
                if (app.State.MarkOf(FollowMark(quest)) != 0) return quest;
                if (first == null || first.Kind != Main && quest.Kind == Main) first = quest;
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
            InkUi.Page(Root);
            InkUi.Heading(Root, "일지");
            Button close = InkUi.Button(Root, "CloseDiary", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            Image left = InkUi.Panel(Root, "Quests", 1f, Cut.Paper);
            InkUi.Place(left.gameObject, 0, 0, 0.42f, 1, 60, 40, 10, 116);
            list = left.transform;
            Image right = InkUi.Panel(Root, "Detail", 1f, Cut.Paper);
            InkUi.Place(right.gameObject, 0.42f, 0, 1, 1, 10, 40, 60, 116);
            detail = InkUi.Group(right.transform, "Body").transform;
            open = Tracked(app);
            foreach (Quest quest in app.Library.Quests) if (open == null && quest.StatusOf(app.State) == QuestStatus.Open) open = quest;
            Refresh();
        }

        private void Refresh()
        {
            JourneyState state = App.State;
            Quest tracked = Tracked(App);
            UiFactory.Clear(list);
            RectTransform rows = InkUi.Scroll(list, "Rows");
            float y = -10f;
            // 머리띠를 누르면 그 묶음이 접히고 펴진다. 펴져 있으면 참을 돌려준다.
            bool Section(string key, string word, int count, Color ink)
            {
                Image bar = InkUi.Panel(rows, "Fold " + key, 0.95f, Cut.Slab);
                bool shut = Folded.Contains(key);
                var fold = bar.gameObject.AddComponent<InkButton>();
                fold.targetGraphic = bar;
                fold.transition = Selectable.Transition.None;
                fold.onClick.AddListener(() => { if (!Folded.Remove(key)) Folded.Add(key); Sound.Play("page", 0.8f); Refresh(); });
                InkUi.Pin(InkMark.Make(bar.transform, shut ? Mark.Folded : Mark.Open, ink).gameObject, 0f, 0.5f, 34f, 0f, 20f, 20f);
                InkUi.Place(bar.gameObject, 0, 1, 1, 1, 22, y - 46, 26, -y);
                Text title = InkUi.Label(bar.transform, "Word", word, 25, ink, TextAnchor.MiddleLeft, true);
                InkUi.Place(title.gameObject, 0, 0, 1, 1, 56, 2, 80, 2);
                Text many = InkUi.Label(bar.transform, "Many", count.ToString(), 25, InkUi.Paper, TextAnchor.MiddleRight, true);
                InkUi.Place(many.gameObject, 0, 0, 1, 1, 80, 2, 26, 2);
                y -= 58f;
                return !shut;
            }
            bool shown;
            var taken = App.Library.Taken(state).ConvertAll(n => (n.Name, n.Text, n.PlaceName));
            foreach (StoryScene lesson in App.Library.Unlearned(state)) taken.Add((lesson.Title, "배울 자리", lesson.PlaceName));
            int Count(QuestStatus status)
            {
                int n = 0;
                foreach (Quest quest in App.Library.Quests) if (quest.StatusOf(state) == status) n++;
                return n;
            }
            foreach (QuestStatus status in new[] { QuestStatus.Open, QuestStatus.Done })
            {
                if (status == QuestStatus.Open) shown = Section("진행 중", "진행 중", Count(status) + taken.Count, InkUi.Gold);
                else
                {
                    if (!Folded.Contains("진행 중")) Jobs("공고와 배움", taken);
                    var offers = new List<(string, string, string)>();
                    foreach (StoryLibrary.Notice job in App.Library.NoticesAt(state)) offers.Add((job.Name, job.Text + "\n\n게시판에서 수락   보상 " + job.Reward, job.PlaceName));
                    foreach ((Quest quest, string who, string where) in App.Library.OffersAt(state)) offers.Add((quest.Name, "찾는 이 " + who, where));
                    if (Section("수락 가능", "수락 가능   " + App.Library.TownOf(state.Place).Name, offers.Count, InkUi.Jade)) Jobs("", offers);
                    shown = Section(Finished, Finished, Count(status), InkUi.Faint);
                }
                if (!shown) continue;
                var kinds = new List<string>();
                foreach (Quest quest in App.Library.Quests) if (quest.StatusOf(state) == status && !kinds.Contains(quest.Kind)) kinds.Add(quest.Kind);
                kinds.Sort((a, b) => (a == Main ? 0 : 1).CompareTo(b == Main ? 0 : 1));
                foreach (string kind in status == QuestStatus.Open ? kinds : kinds.Count > 0 ? new List<string> { "" } : kinds)
                {
                    if (kind.Length > 0)
                    {
                        Text head = InkUi.Label(rows, "Head", kind, 24, InkUi.Bronze, TextAnchor.MiddleLeft, true);
                        InkUi.Pin(head.gameObject, 0f, 1f, 32, y, 300, 40, 0f, 1f);
                        y -= 44f;
                    }
                    foreach (Quest each in App.Library.Quests)
                    {
                        if (each.StatusOf(state) != status || status == QuestStatus.Open && each.Kind != kind) continue;
                        Quest quest = each;
                        Button button = InkUi.Button(rows, "Quest " + quest.Name, (quest == tracked ? "◆ " : status == QuestStatus.Done ? "✓ " : "") + quest.Name, 24, () => { open = quest; Refresh(); }, quest == open);
                        InkUi.Place(button.gameObject, 0, 1, 1, 1, 28, y - 52, 30, -y);
                        y -= 60f;
                    }
                    y -= 10f;
                }
            }
            void Jobs(string label, List<(string title, string text, string placeName)> jobs)
            {
                if (jobs.Count == 0) return;
                if (label.Length > 0)
                {
                    Text head = InkUi.Label(rows, "Head", label, 24, InkUi.Bronze, TextAnchor.MiddleLeft, true);
                    InkUi.Pin(head.gameObject, 0f, 1f, 32, y, 300, 40, 0f, 1f);
                    y -= 44f;
                }
                foreach ((string title, string text, string placeName) each in jobs)
                {
                    (string title, string text, string placeName) job = each;
                    Button button = InkUi.Button(rows, "Job " + job.title, job.title, 24, () => { open = null; ShowJob(job.title, job.text, job.placeName); });
                    InkUi.Place(button.gameObject, 0, 1, 1, 1, 28, y - 52, 30, -y);
                    y -= 60f;
                }
                y -= 10f;
            }
            rows.sizeDelta = new Vector2(0f, -y + 12f);

            UiFactory.Clear(detail);
            if (open == null)
            {
                Text none = InkUi.Label(detail, "None", "왼쪽 목록에서 의뢰를 선택", 26, InkUi.Ash, TextAnchor.MiddleCenter);
                InkUi.Place(none.gameObject, 0, 0, 1, 1);
                return;
            }
            bool going = open.StatusOf(state) == QuestStatus.Open;
            Text name = InkUi.Label(detail, "Name", open.Name, 36, InkUi.Bronze, TextAnchor.UpperLeft, true);
            InkUi.Place(name.gameObject, 0, 0, 1, 1, 44, 0, 40, 30);
            Text kindLine = InkUi.Label(detail, "Kind", going ? open.Kind : open.Kind + " · 마침", 22, InkUi.Ash, TextAnchor.UpperLeft);
            InkUi.Place(kindLine.gameObject, 0, 0, 1, 1, 44, 0, 40, 84);
            Text about = InkUi.Label(detail, "About", open.About, 26, InkUi.Black, TextAnchor.UpperLeft);
            InkUi.Place(about.gameObject, 0, 0, 1, 1, 44, 0, 40, 134);
            if (!going) { ShowRewards(state); return; }
            Quest.Step step = open.Now(state);
            if (step != null)
            {
                Text now = InkUi.Label(detail, "Now", "◆ " + step.TextFor(state) + (step.PlaceName.Length > 0 ? "\n     " + step.PlaceName : ""), 28, InkUi.Moss, TextAnchor.UpperLeft, true);
                InkUi.Place(now.gameObject, 0, 0, 1, 1, 44, 0, 40, 320);
            }
            Button follow = InkUi.Button(detail, "Follow", open == tracked ? "추적 중" : "추적", 26, () => { Follow(App, open); Refresh(); }, true);
            InkUi.Pin(follow.gameObject, 1f, 0f, -36, 30, 270, 62, 1f, 0f);
            follow.interactable = open != tracked;
        }

        /// <summary>끝낸 의뢰에서 받은 것.</summary>
        private void ShowRewards(JourneyState state)
        {
            Text head = InkUi.Label(detail, "RewardHead", "받은 보상", 28, InkUi.Moss, TextAnchor.UpperLeft, true);
            InkUi.Place(head.gameObject, 0, 0, 1, 1, 44, 0, 40, 320);
            System.Collections.Generic.IReadOnlyList<string> got = App.Library.RewardsOf(state, open);
            Text list = InkUi.Label(detail, "Rewards", got.Count == 0 ? "이야기 진행" : string.Join("\n", got), 26, InkUi.Black, TextAnchor.UpperLeft);
            list.lineSpacing = 1.25f;
            InkUi.Place(list.gameObject, 0, 0, 1, 1, 64, 0, 40, 368);
        }

        private void ShowJob(string title, string text, string placeName)
        {
            UiFactory.Clear(detail);
            Text name = InkUi.Label(detail, "Name", title, 36, InkUi.Bronze, TextAnchor.UpperLeft, true);
            InkUi.Place(name.gameObject, 0, 0, 1, 1, 44, 0, 40, 30);
            Text about = InkUi.Label(detail, "About", text, 26, InkUi.Black, TextAnchor.UpperLeft);
            InkUi.Place(about.gameObject, 0, 0, 1, 1, 44, 0, 40, 104);
            Text where = InkUi.Label(detail, "Now", "◆ " + placeName, 28, InkUi.Moss, TextAnchor.UpperLeft, true);
            InkUi.Place(where.gameObject, 0, 0, 1, 1, 44, 0, 40, 320);
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !Dismissed(KeyCode.J)) yield return null;
        }
    }
}
