using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 고을의 공고 게시판. 판자에 붙은 종이를 고르면 크게 펼쳐 읽고, 거기서 일감을 맡는다.
    /// 일감 말고도 사람을 찾는 쪽지가 붙는다 — 의뢰를 할 사람이 어디 있는지 알려 준다.
    /// </summary>
    internal sealed class BoardScreen : GameScreen, IVisit
    {
        private const int PerPage = 6;

        private sealed class Paper
        {
            public string Head, Body, Where, Reward = "";
            public int Look;
            public StoryLibrary.Notice Job;
        }

        private readonly List<Paper> papers = new List<Paper>();
        private readonly Transform wall, front;
        private int page;
        private Paper open;
        private bool done;

        public BoardScreen(GameApp app) : base(app, "Board")
        {
            Image dim = InkUi.Fill(Root, "Dim", new Color(0.03f, 0.028f, 0.027f, 0.72f), true);
            InkUi.Place(dim.gameObject, 0, 0, 1, 1);
            RawImage wood = InkUi.Picture(Root, "Wood", Resources.Load<Texture2D>("Ui/notice_board"));
            InkUi.Pin(wood.gameObject, 0.5f, 0.5f, 0, -8, 1290, 860);
            Text title = InkUi.Label(Root, "Title", app.Library.TownOf(app.State.Place).Name + " 게시판", 34, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined(3f);
            InkUi.Pin(title.gameObject, 0.5f, 0.5f, 0, 354, 600, 60);
            wall = InkUi.Pin(InkUi.Group(Root, "Wall"), 0.5f, 0.5f, 0, -54, 1040, 640);
            front = InkUi.Place(InkUi.Group(Root, "Front"), 0, 0, 1, 1);
            Button close = InkUi.Button(Root, "CloseBoard", "닫기", 24, () => { if (open != null) Read(null); else done = true; });
            InkUi.Pin(close.gameObject, 1f, 1f, -40, -30, 180, 56, 1f, 1f);
            Fill();
            Pinned();
        }

        private void Fill()
        {
            papers.Clear();
            foreach (StoryLibrary.Notice job in App.Library.NoticesAt(App.State))
                papers.Add(new Paper { Head = job.Name, Body = job.Text, Where = job.PlaceName, Reward = job.Reward + (App.Library.HidesKey(App.State, job) ? ", " + StoryLibrary.EchoKeyName + " 1" : "") + (App.Library.ExtraFor(App.State, job) is int more && more > 0 ? ", 명성 은전 +" + more : ""), Look = job.Hunt ? 4 : 1 + job.Name.Length % 2, Job = job });
            foreach ((Quest quest, string who, string place) in App.Library.OffersAt(App.State))
                papers.Add(new Paper { Head = quest.Name, Body = "일손을 구함.\n자세한 말은 만나서.", Where = place, Reward = "찾는 이 " + who, Look = 3 });
            page = Mathf.Clamp(page, 0, Mathf.Max(0, (papers.Count - 1) / PerPage));
        }

        /// <summary>판자에 붙은 종이들.</summary>
        private void Pinned()
        {
            UiFactory.Clear(wall);
            UiFactory.Clear(front);
            if (papers.Count == 0)
            {
                Text none = InkUi.Label(wall, "None", "새로 붙은 종이 없음", 30, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
                InkUi.Place(none.gameObject, 0, 0, 1, 1);
            }
            for (int i = 0; i < PerPage && page * PerPage + i < papers.Count; i++)
            {
                Paper paper = papers[page * PerPage + i];
                RectTransform sheet = Sheet(wall, paper, 0.76f, () => Read(paper));
                sheet.anchoredPosition = new Vector2((i % 3 - 1) * 330f, i < 3 ? 132f : -212f);
                sheet.localRotation = Quaternion.Euler(0f, 0f, (paper.Head.Length * 7 + i * 5) % 5 - 2);       // 사람이 붙인 것이라 조금씩 기운다
            }
            if (papers.Count <= PerPage) return;
            Button next = InkUi.Button(front, "NextPage", "뒷장", 24, () => { page = (page + 1) * PerPage < papers.Count ? page + 1 : 0; Pinned(); });
            InkUi.Pin(next.gameObject, 1f, 0f, -40, 30, 180, 56, 1f, 0f);
        }

        private static RectTransform Sheet(Transform parent, Paper paper, float size, UnityEngine.Events.UnityAction act)
        {
            float wide = 306f * size, tall = 432f * size;
            RawImage back = InkUi.Picture(parent, "Paper " + paper.Head, Resources.Load<Texture2D>("Ui/notice_" + paper.Look));
            RectTransform rect = InkUi.Pin(back.gameObject, 0.5f, 0.5f, 0, 0, wide, tall);
            if (act != null)
            {
                back.raycastTarget = true;
                var button = back.gameObject.AddComponent<Button>();
                button.targetGraphic = back;
                ColorBlock tones = button.colors;
                tones.normalColor = new Color(0.90f, 0.89f, 0.87f);
                tones.highlightedColor = tones.selectedColor = Color.white;
                button.colors = tones;
                button.onClick.AddListener(() => Sound.Play("page", 0.8f));
                button.onClick.AddListener(act);
            }
            Text head = InkUi.Label(back.transform, "Head", paper.Head.Replace("공고 · ", ""), Mathf.RoundToInt(32 * size), paper.Look == 4 ? InkUi.Crimson : InkUi.Black, TextAnchor.UpperCenter, true);
            InkUi.Place(head.gameObject, 0, 0, 1, 1, 40 * size, 0, 40 * size, 60 * size);
            Image rule = InkUi.Fill(back.transform, "Rule", new Color(0.2f, 0.12f, 0.06f, 0.55f));
            InkUi.Place(rule.gameObject, 0, 1, 1, 1, 46 * size, -(head.preferredWidth > wide - 80 * size ? 150 : 112) * size, 46 * size, (head.preferredWidth > wide - 80 * size ? 148 : 110) * size);
            if (act == null) return rect;
            Text foot = InkUi.Label(back.transform, "Foot", paper.Where, 21, InkUi.Slate, TextAnchor.LowerCenter, true);
            InkUi.Place(foot.gameObject, 0, 0, 1, 1, 20, 44, 20, 0);
            Text gist = InkUi.Label(back.transform, "Gist", paper.Body, 18, new Color(0.25f, 0.2f, 0.17f), TextAnchor.UpperLeft);
            gist.verticalOverflow = VerticalWrapMode.Truncate;
            InkUi.Place(gist.gameObject, 0, 0, 1, 1, 34, 84, 34, 126);
            return rect;
        }

        /// <summary>한 장을 크게 펼친다. null 이면 도로 붙인다.</summary>
        private void Read(Paper paper)
        {
            open = paper;
            wall.gameObject.SetActive(paper == null);
            if (paper == null) { Pinned(); return; }
            UiFactory.Clear(front);
            const float size = 1.62f;
            RectTransform sheet = Sheet(front, paper, size, null);
            sheet.anchoredPosition = new Vector2(0f, -22f);
            Text body = InkUi.Label(sheet, "Body", paper.Body, 27, InkUi.Black, TextAnchor.UpperLeft);
            body.lineSpacing = 1.15f;
            InkUi.Place(body.gameObject, 0, 0, 1, 1, 64, 0, 64, sheet.Find("Head").GetComponent<Text>().preferredWidth > 306f * size - 80f * size ? 268 : 206);
            Text where = InkUi.Label(sheet, "Where", paper.Where, 26, InkUi.Slate, TextAnchor.MiddleLeft, true);
            InkUi.Pin(where.gameObject, 0f, 0f, 64, 216, 370, 38, 0f, 0f);
            Text reward = InkUi.Label(sheet, "Reward", paper.Reward.Replace(", ", "   "), 25, InkUi.Bronze, TextAnchor.UpperLeft, true);
            InkUi.Pin(reward.gameObject, 0f, 0f, 64, 140, 372, 70, 0f, 0f);
            if (paper.Job == null) return;
            Button take = InkUi.Button(sheet, "TakeJob", "일감 맡기", 27, () =>
            {
                App.Library.Take(App.State, paper.Job);
                App.Announce(new[] { "맡은 일감   " + paper.Head.Replace("공고 · ", "") });
                Fill();
                Read(null);
            }, true);
            InkUi.Pin(take.gameObject, 0.5f, 0f, 0, 56, 300, 68, 0.5f, 0f);
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done)
            {
                if (Dismissed()) { if (open != null) Read(null); else break; }
                yield return null;
            }
        }
    }
}
