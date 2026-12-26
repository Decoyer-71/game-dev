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

        /// <summary>표지판이 가리키는 일. 무엇을 띄우고 무엇을 앞세우는지는 규칙이 정한다(<see cref="StoryLibrary.Tracks"/>).</summary>
        public static Quest Tracked(GameApp app) => app.Library.Tracked(app.State);

        /// <param name="first">처음에 펼칠 일의 이름. 없으면 좇는 일이다.</param>
        public JournalScreen(GameApp app, string first = null) : base(app, "Diary")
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
            Track asked = first == null ? null : app.Library.Tracks(app.State).Find(t => t.Name == first);
            if (asked != null) { Folded.Remove("진행 중"); open = null; foreach (Quest quest in app.Library.Quests) if (quest.Name == first) open = quest; }
            Refresh();
            if (asked != null && open == null) foreach ((string title, string text, string placeName) in Working()) if (title == first) ShowJob(title, text, placeName, true);
        }

        private void Refresh()
        {
            JourneyState state = App.State;
            shownNames = App.Library.Tracks(state).ConvertAll(t => t.Name);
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
            List<(string, string, string)> taken = Working();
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
                    if (!Folded.Contains("진행 중")) Jobs("공고와 배움", taken, true);
                    var offers = new List<(string, string, string)>();
                    foreach (StoryLibrary.Notice job in App.Library.NoticesAt(state)) offers.Add((job.Name, job.Text + "\n\n게시판에서 수락   보상 " + job.Reward, job.PlaceName));
                    foreach ((Quest quest, string who, string where) in App.Library.OffersAt(state)) offers.Add((quest.Name, "찾는 이 " + who, where));
                    if (Section("수락 가능", "수락 가능   " + App.Library.TownOf(state.Place).Name, offers.Count, InkUi.Jade)) Jobs("", offers, false);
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
                        Button button = InkUi.Button(rows, "Quest " + quest.Name, quest.Name, 24, () => { open = quest; Refresh(); }, quest == open);
                        InkUi.Place(button.gameObject, 0, 1, 1, 1, 28, y - 52, 30, -y);
                        Slip(button, shownNames.Contains(quest.Name) && status == QuestStatus.Open, status == QuestStatus.Done);
                        y -= 60f;
                    }
                    y -= 10f;
                }
            }
            void Jobs(string label, List<(string title, string text, string placeName)> jobs, bool mine)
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
                    Button button = InkUi.Button(rows, "Job " + job.title, job.title.Replace("공고 · ", ""), 24, () => { open = null; Refresh(); ShowJob(job.title, job.text, job.placeName, mine); });
                    InkUi.Place(button.gameObject, 0, 1, 1, 1, 28, y - 52, 30, -y);
                    Slip(button, mine && shownNames.Contains(job.title), false);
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
            float low = Under(About(open.About, 134f));
            if (!going) { ShowRewards(state, low); return; }
            Quest.Step step = open.Now(state);
            if (step != null) Todo(step.TextFor(state), step.PlaceName, low);
            Pick(open.Name);
        }

        /// <summary>줄을 서찰이 달린 쪽지로 꾸민다. 마을 화면에 떠 있는 일은 오른쪽 끝에 표가 붙고, 끝낸 일은 서찰이 바랜다.</summary>
        private static void Slip(Button row, bool shown, bool over)
        {
            RawImage letter = Relics.Show(row.transform, "Letter", RelicKind.Letter, 0);
            InkUi.Pin(letter.gameObject, 0f, 0.5f, 34, 0, 40, 40, 0f, 0.5f);
            if (over) letter.color = new Color(0.55f, 0.53f, 0.50f, 0.8f);
            Text name = row.transform.Find("Text").GetComponent<Text>();
            name.alignment = TextAnchor.MiddleLeft;
            InkUi.Place(name.gameObject, 0, 0, 1, 1, 88, 5, 60, 3);
            if (!shown && !over) return;
            Text mark = InkUi.Label(row.transform, "Mark", over ? "✓" : "◆", 22, over ? InkUi.Faint : InkUi.Gold, TextAnchor.MiddleCenter);
            InkUi.Pin(mark.gameObject, 1f, 0.5f, -28, 0, 30, 36, 1f, 0.5f);
        }

        /// <summary>지금 마을 화면에 떠 있는 일들의 이름.</summary>
        private List<string> shownNames = new List<string>();

        /// <summary>맡은 공고와 배울 자리.</summary>
        private List<(string title, string text, string placeName)> Working()
        {
            List<(string, string, string)> jobs = App.Library.Taken(App.State).ConvertAll(n => (n.Name, n.Text, n.PlaceName));
            foreach (StoryScene lesson in App.Library.Unlearned(App.State)) jobs.Add((lesson.Title, "배울 자리", lesson.PlaceName));
            return jobs;
        }

        private Text About(string word, float y)
        {
            Text about = InkUi.Label(detail, "About", word, 26, InkUi.Black, TextAnchor.UpperLeft);
            InkUi.Place(about.gameObject, 0, 0, 1, 1, 44, 0, 40, y);
            Canvas.ForceUpdateCanvases();               // 줄을 몇 번 바꾸는지 알려면 너비가 먼저 서야 한다
            return about;
        }

        /// <summary>글이 길면 그 밑으로 밀려나고, 짧으면 언제나 같은 자리에 선다.</summary>
        private static float Under(Text about) => Mathf.Max(320f, -about.rectTransform.offsetMax.y + about.preferredHeight + 34f);

        private void Todo(string word, string placeName, float y)
        {
            Text now = InkUi.Label(detail, "Now", "◆ " + word + (placeName.Length > 0 ? "\n     " + placeName : ""), 28, InkUi.Moss, TextAnchor.UpperLeft, true);
            InkUi.Place(now.gameObject, 0, 0, 1, 1, 44, 0, 40, y);
        }

        /// <summary>마을 화면에 앞세우는 단추.</summary>
        private void Pick(string name)
        {
            bool shown = shownNames.Contains(name);
            Button follow = InkUi.Button(detail, "Follow", shown ? "표시 중" : "마을 화면에 표시", 26, () => { App.Library.Follow(App.State, name); if (open != null) Refresh(); else { Refresh(); foreach ((string title, string text, string placeName) in Working()) if (title == name) ShowJob(title, text, placeName, true); } }, true);
            InkUi.Pin(follow.gameObject, 1f, 0f, -36, 30, 270, 62, 1f, 0f);
            follow.interactable = !shown;
            Text rule = InkUi.Label(detail, "Rule", "마을 화면 표시   본줄기 1 · 의뢰 " + StoryLibrary.MostSides, 21, InkUi.Ash, TextAnchor.MiddleLeft);
            InkUi.Pin(rule.gameObject, 0f, 0f, 44, 30, 420, 62, 0f, 0f);
        }

        /// <summary>끝낸 의뢰에서 받은 것.</summary>
        private void ShowRewards(JourneyState state, float y)
        {
            Text head = InkUi.Label(detail, "RewardHead", "받은 보상", 28, InkUi.Moss, TextAnchor.UpperLeft, true);
            InkUi.Place(head.gameObject, 0, 0, 1, 1, 44, 0, 40, y);
            System.Collections.Generic.IReadOnlyList<string> got = App.Library.RewardsOf(state, open);
            Text list = InkUi.Label(detail, "Rewards", got.Count == 0 ? "이야기 진행" : string.Join("\n", got), 26, InkUi.Black, TextAnchor.UpperLeft);
            list.lineSpacing = 1.25f;
            InkUi.Place(list.gameObject, 0, 0, 1, 1, 64, 0, 40, y + 48f);
        }

        private void ShowJob(string title, string text, string placeName, bool mine)
        {
            UiFactory.Clear(detail);
            Text name = InkUi.Label(detail, "Name", title, 36, InkUi.Bronze, TextAnchor.UpperLeft, true);
            InkUi.Place(name.gameObject, 0, 0, 1, 1, 44, 0, 40, 30);
            Todo(placeName, "", Under(About(text, 104f)));
            if (mine) Pick(title);
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !Dismissed(KeyCode.J)) yield return null;
        }
    }
}
