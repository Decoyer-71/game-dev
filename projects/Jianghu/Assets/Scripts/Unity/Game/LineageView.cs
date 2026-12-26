using System;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 무공 계보 — 한 문파의 무공을 입문에서 절대비기까지 왼쪽에서 오른쪽으로 잇는다.
    /// 무엇을 익혔고, 다음에 무엇이 열리며, 남은 조건이 무엇인지를 보인다. 규칙은 <see cref="ArtLadder"/> 와 <see cref="Succession"/> 이 안다.
    /// </summary>
    internal sealed class LineageView
    {
        private const float Wide = 252f, Gap = 40f, Tall = 82f, Pitch = 92f, Top = 58f;

        private readonly GameApp app;
        private readonly Transform schools, tree;
        private readonly Action<LearnedArt> onPick;
        private string school;
        private Trainee who;

        public LineageView(GameApp app, Transform parent, Action<LearnedArt> onPick)
        {
            this.app = app;
            this.onPick = onPick;
            Image left = InkUi.Panel(parent, "Schools", 1f, Cut.Paper);
            InkUi.Place(left.gameObject, 0, 0, 0, 1, 70, 40, -290, 116);
            schools = InkUi.Group(left.transform, "Body").transform;
            Image right = InkUi.Panel(parent, "Tree", 1f, Cut.Paper);
            InkUi.Place(right.gameObject, 0, 0, 1, 1, 302, 40, 50, 116);
            tree = InkUi.Group(right.transform, "Body").transform;
        }

        /// <summary>다음에 펼칠 때 이 문파부터 보인다.</summary>
        public void Seek(string name) => sought = name;
        private string sought;

        public void Show(Trainee whom)
        {
            if (who == null || !who.Is(whom)) school = null;
            who = whom;
            List<string> all = SchoolsOf(who.Body);
            if (sought != null && all.Contains(sought)) school = sought;
            sought = null;
            if (school == null || !all.Contains(school)) school = all.Count > 0 ? all[0] : null;
            Draw(all);
        }

        /// <summary>펼쳐 볼 문파. 익힌 것이 많은 문파부터, 그다음은 연무장이 있는 문파다.</summary>
        private List<string> SchoolsOf(JourneyState body)
        {
            var known = new Dictionary<string, int>();
            var order = new List<string>();
            foreach (MartialArt art in MartialArtCatalog.All)
            {
                if (art.IsWandererArt) continue;
                bool mine = body.Find(art.Name) != null;
                if (!mine && !Affinity.CanLearn(body, art)) continue;
                if (!known.ContainsKey(art.School)) { known.Add(art.School, 0); order.Add(art.School); }
                if (mine) known[art.School]++;
            }
            var at = new Dictionary<string, int>();
            foreach (string each in order) at.Add(each, at.Count);
            int Rank(string each) => (body.BelongsTo(each) ? 1000 : 0) + known[each] * 10 + (HallOf(each) != null ? 5 : 0);
            order.Sort((a, b) => Rank(a) != Rank(b) ? Rank(b).CompareTo(Rank(a)) : at[a].CompareTo(at[b]));
            return order;
        }

        private void Draw(List<string> all)
        {
            UiFactory.Clear(schools);
            UiFactory.Clear(tree);
            RectTransform rows = InkUi.Scroll(schools, "Rows");
            float y = -8f;
            foreach (string each in all)
            {
                string pick = each;
                int have = 0, whole = 0;
                foreach (MartialArt art in ArtLadder.Of(each)) { whole++; if (who.Body.Find(art.Name) != null) have++; }
                Button row = InkUi.Button(rows, "School " + each, each, 23, () => { school = pick; Draw(all); }, each == school);
                InkUi.Place(row.gameObject, 0, 1, 1, 1, 14, y - 54, 20, -y);
                Text name = row.transform.Find("Text").GetComponent<Text>();
                name.alignment = TextAnchor.MiddleLeft;
                name.Fit(92f);
                InkUi.Place(name.gameObject, 0, 0, 1, 1, 20, 4, 50, 3);
                Text count = InkUi.Label(row.transform, "Count", have + " / " + whole, 18, have > 0 ? InkUi.Gold : InkUi.Faint, TextAnchor.MiddleRight, true);
                InkUi.Place(count.gameObject, 0, 0, 1, 1, 0, 4, 18, 3);
                y -= 60f;
            }
            rows.sizeDelta = new Vector2(0f, -y + 8f);
            if (school != null) DrawTree();
        }

        private void DrawTree()
        {
            List<MartialArt> arts = ArtLadder.Of(school);
            var at = new Dictionary<string, Vector2>();
            int next = 0;
            foreach (ArtKind kind in new[] { ArtKind.Attack, ArtKind.Internal, ArtKind.Movement })
                foreach (MartialArt art in arts)
                    if (art.Kind == kind && art.Secret == null && ArtLadder.NeedsOf(art).Count == 0) Seat(art, 0);

            void Seat(MartialArt art, int column)
            {
                at[art.Name] = new Vector2(column, next);
                bool any = false;
                foreach (MartialArt each in arts)
                {
                    if (each.Secret != null || at.ContainsKey(each.Name) || !Contains(ArtLadder.NeedsOf(each), art.Name)) continue;
                    // 두 무공을 모두 딛고 서는 무공은 둘째가 앉은 뒤에 그 옆에 앉는다.
                    float under = column;
                    bool ready = true;
                    foreach (string below in ArtLadder.NeedsOf(each)) if (at.TryGetValue(below, out Vector2 seat)) under = Mathf.Max(under, seat.x); else ready = false;
                    if (!ready) continue;
                    any = true;
                    Seat(each, (int)under + 1);
                }
                if (!any) next++;
            }

            for (int i = 0; i < 4; i++)
            {
                Text head = InkUi.Label(tree, "Rank" + i, ArtLadder.RankNames[i + 1], 22, i == 3 ? InkUi.Crimson : InkUi.Bronze, TextAnchor.MiddleLeft, true);
                InkUi.Pin(head.gameObject, 0f, 1f, 36 + i * (Wide + Gap), -20, Wide, 34, 0f, 1f);
            }
            RectTransform sheet = InkUi.Scroll(InkUi.Place(InkUi.Group(tree, "Sheet"), 0, 0, 1, 1, 0, 44, 0, Top), "Branches");
            foreach (MartialArt art in arts)
                if (art.Secret != null)
                {
                    float sum = 0f;
                    IReadOnlyList<string> needs = ArtLadder.NeedsOf(art);
                    foreach (string each in needs) sum += at[each].y;
                    at[art.Name] = new Vector2(3f, needs.Count == 0 ? next++ : sum / needs.Count);
                }
            // 꺼진 줄기를 먼저 깔고 붉은 줄기를 그 위에 긋는다.
            foreach (bool lit in new[] { false, true })
                foreach (MartialArt art in arts) foreach (string below in ArtLadder.NeedsOf(art))
                    if (Succession.IsDone(who.Body, below) == lit) Join(sheet, at[below], at[art.Name], art.Secret != null, lit);
            foreach (MartialArt art in arts) Card(sheet, art, at[art.Name]);
            sheet.sizeDelta = new Vector2(0f, next * Pitch + 16f);

            Sect hall = HallOf(school);
            Text foot = InkUi.Label(tree, "Foot", "전수  " + (hall != null ? hall.PlaceName : "사문 동료의 되살리기, 서책, 창안"), 20, InkUi.Ash).Fit(1100f);
            InkUi.Pin(foot.gameObject, 0f, 0f, 36, 12, 1100, 32, 0f, 0f);
        }

        private Sect HallOf(string name)
        {
            foreach (Sect each in app.Library.Sects) if (each.Name == name) return each;
            return null;
        }

        private static bool Contains(IReadOnlyList<string> names, string name)
        {
            foreach (string each in names) if (each == name) return true;
            return false;
        }

        private static Vector2 Corner(Vector2 seat) => new Vector2(36f + seat.x * (Wide + Gap), -6f - seat.y * Pitch);

        /// <summary>아래 무공에서 위의 무공으로 잇는 줄기. 다 닦았으면 붉게 물든다.</summary>
        private static void Join(Transform sheet, Vector2 from, Vector2 to, bool ultimate, bool lit)
        {
            Vector2 a = Corner(from) + new Vector2(Wide, -Tall * 0.5f), b = Corner(to) + new Vector2(0f, -Tall * 0.5f);
            Color ink = lit ? InkUi.Crimson : new Color(0.2f, 0.18f, 0.17f, 0.35f);
            float thick = lit ? 5f : 3f, turn = b.x - Gap * (ultimate ? 0.35f : 0.5f);
            float lane = a.y;
            if (to.x - from.x > 1.5f)          // 칸을 건너뛰는 줄기는 사이의 카드를 뚫지 않게 줄 틈으로 내려가서 간다
            {
                float bend = a.x + Gap * 0.35f;
                lane = a.y - Pitch * 0.5f;
                Bar(a.x, bend, a.y);
                Post(bend, a.y, lane);
                a.x = bend;
            }
            Bar(a.x, turn, lane);
            Bar(turn, b.x, b.y);
            if (Mathf.Abs(lane - b.y) > 1f) Post(turn, lane, b.y);

            void Post(float x, float y0, float y1) =>
                InkUi.Pin(InkUi.Fill(sheet, "Stem", ink).gameObject, 0f, 1f, x, Mathf.Max(y0, y1) + thick * 0.5f, thick, Mathf.Abs(y0 - y1) + thick, 0.5f, 1f);

            void Bar(float x0, float x1, float y) => InkUi.Pin(InkUi.Fill(sheet, "Stem", ink).gameObject, 0f, 1f, x0, y, x1 - x0, thick, 0f, 0.5f);
        }

        private void Card(Transform sheet, MartialArt art, Vector2 seat)
        {
            JourneyState body = who.Body;
            LearnedArt mine = body.Find(art.Name);
            bool reach = Affinity.CanLearn(body, art), open = reach && Succession.IsOpen(body, art);
            Vector2 corner = Corner(seat);
            // 익힌 것만 누를 수 있다. 나머지는 읽히되 물러나 보이게 옅은 먹으로 둔다.
            Component card = mine != null
                ? (Component)InkUi.Button(sheet, "Branch " + art.Name, "", 20, () => onPick(mine), true)
                : Shard.Make(sheet, "Branch " + art.Name, Cut.Blade, open ? 1f : reach ? 0.84f : 0.55f);
            InkUi.Pin(card.gameObject, 0f, 1f, corner.x, corner.y, Wide, Tall, 0f, 1f);
            Color ink = mine != null ? InkUi.Gold : InkUi.Paper;
            Text name = InkUi.Label(card.transform, "Name", art.Name, 26, ink, TextAnchor.MiddleLeft, true).Fit(160f);
            InkUi.Pin(name.gameObject, 0f, 1f, 22, -8, 170, 36, 0f, 1f);
            bool kept = false;                 // 서책을 이미 지녔다. 서열만 풀리면 저절로 익힌다
            if (mine == null) foreach ((MartialArt art, int stage) book in app.State.KeptBooks()) kept |= book.art.Name == art.Name;
            Text kind = InkUi.Label(card.transform, "Kind", kept ? "서책" : art.Kind == ArtKind.Attack ? Describe.Weapon(art.Discipline) + "법" : art.Kind == ArtKind.Internal ? "내공" : "경공", 18, kept ? InkUi.Gold : mine != null || reach ? InkUi.Faint : InkUi.Paper, TextAnchor.MiddleRight);
            InkUi.Pin(kind.gameObject, 1f, 1f, -20, -10, 80, 32, 1f, 1f);
            if (mine != null)
            {
                int goal = Succession.GoalOf(body, art);
                for (int i = 0; i < goal; i++)
                {
                    // 대나무 그림은 이 폭에서 뭉개진다. 같은 빛깔의 마디만 잇는다.
                    bool grown = i < mine.Stage;
                    InkUi.Pin(InkUi.Fill(card.transform, "Dot" + i, grown ? new Color(0.08f, 0.76f, 0.62f) : new Color(0.62f, 0.56f, 0.53f, 0.45f)).gameObject, 0f, 0f, 24 + i * 15, 18, 13, 10, 0f, 0f);
                    InkUi.Pin(InkUi.Fill(card.transform, "Joint" + i, grown ? InkUi.Gold : new Color(0.62f, 0.56f, 0.53f, 0.7f)).gameObject, 0f, 0f, 37 + i * 15, 16, 2, 14, 0f, 0f);
                }
                Text stage = InkUi.Label(card.transform, "Stage", Succession.IsDone(body, art.Name) ? "대성" : mine.Stage + "성", 20, Succession.IsDone(body, art.Name) ? InkUi.Gold : InkUi.Paper, TextAnchor.MiddleRight, true);
                InkUi.Pin(stage.gameObject, 1f, 0f, -20, 9, 70, 30, 1f, 0f);
                return;
            }
            string state = !reach ? "소속 전용" : open ? "습득 가능" : Wants(body, art);
            Text word = InkUi.Label(card.transform, "State", state, 18, !reach ? InkUi.Paper : open ? InkUi.Jade : new Color(0.96f, 0.62f, 0.50f), TextAnchor.MiddleLeft, true).Fit(212f);
            InkUi.Pin(word.gameObject, 0f, 0f, 22, 9, 200, 30, 0f, 0f);
        }

        /// <summary>남은 조건. 둘이 남았으면 이름만 늘어놓는다.</summary>
        internal static string Wants(JourneyState body, MartialArt art)
        {
            List<string> left = Succession.Missing(body, art);
            if (left.Count > 1) return string.Join(" · ", left);
            LearnedArt below = body.Find(left[0]);
            return left[0] + " " + (below == null ? 0 : below.Stage) + " / " + Succession.GoalOf(body, MartialArtCatalog.ByName(left[0])) + "성";
        }
    }
}
