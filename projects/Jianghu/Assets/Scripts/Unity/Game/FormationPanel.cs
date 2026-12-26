using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 전투 준비의 편성 — 앞줄과 뒷줄에 사람을 세우고, 켜진 세트와 조금만 고치면 켜질 세트를 본다.
    /// 세트로 묶인 사람은 얼굴과 얼굴이 같은 빛깔의 실로 이어진다. 두 줄 위에서도, 아래 세트의 칸에서도 그렇다.
    /// 사람을 누르면 줄이 바뀌고, 세트를 누르면 그 세트대로 선다. 이길지 질지는 여기서도 말해 주지 않는다.
    /// </summary>
    internal static class FormationPanel
    {
        private const float Wide = 740f, LaneTall = 116f, LaneGap = 16f, LaneTop = -56f, Face = 76f;

        /// <summary>세트마다 다른 실의 빛깔. 위의 실과 아래의 칸이 같은 빛깔로 짝을 이룬다.</summary>
        private static readonly Color[] Threads = { new Color(0.93f, 0.17f, 0.12f), new Color(0.95f, 0.75f, 0.30f), new Color(0.42f, 0.70f, 0.95f), new Color(0.50f, 0.84f, 0.62f) };

        /// <param name="refresh">고친 뒤에 화면을 다시 그리는 법.</param>
        public static void Show(Transform parent, GameApp app, IReadOnlyList<LiveFoe> foes, System.Action refresh)
        {
            List<Companion> party = app.Library.Party(app.State), rest = app.Library.Following(app.State).FindAll(c => !party.Contains(c));
            List<LitSet> lit = Formations.Lit(app.Library, app.State, party);
            var faces = new Dictionary<int, Vector2>();
            Lane(parent, BattleRow.Front, LaneTop);
            Lane(parent, BattleRow.Rear, LaneTop - LaneTall - LaneGap);
            Post(parent, app, party, BattleRow.Front, LaneTop, faces, refresh);
            Post(parent, app, party, BattleRow.Rear, LaneTop - LaneTall - LaneGap, faces, refresh);
            var bound = new List<List<Cord>>();
            for (int i = 0; i < lit.Count; i++) bound.Add(Tie(parent, lit[i], i, lit.Count, faces));

            float y = LaneTop - 2f * LaneTall - LaneGap - 12f;
            foreach (Companion who in party) { Duty(parent, app, who, y); y -= 32f; }
            if (rest.Count > 0) { Bench(parent, app, rest, y - 6f, refresh); y -= 94f; }
            Sets(parent, app, party, lit, bound, foes, y - 4f, refresh);
        }

        // ─────────────── 두 줄 ───────────────

        private static void Lane(Transform parent, BattleRow row, float y)
        {
            bool front = row == BattleRow.Front;
            Shard lane = InkUi.Panel(parent, front ? "FrontLane" : "RearLane", 0.6f, Cut.Slab);
            InkUi.Pin(lane.gameObject, 0f, 1f, 0, y, Wide, LaneTall, 0f, 1f);
            Text name = InkUi.Label(lane.transform, "Lane", front ? "앞줄" : "뒷줄", 26, front ? InkUi.Gold : InkUi.Sky, TextAnchor.MiddleLeft, true);
            InkUi.Pin(name.gameObject, 0f, 1f, 20, -12, 104, 34, 0f, 1f);
            Text about = InkUi.Label(lane.transform, "About", front ? "뒷줄 엄호\n먼저 피격" : "피격 감소\n기세 절반", 18, InkUi.Faint, TextAnchor.UpperLeft);
            InkUi.Pin(about.gameObject, 0f, 1f, 20, -49, 104, 54, 0f, 1f);
        }

        /// <summary>그 줄에 선 사람들. 얼굴의 자리를 적어 두어 실로 잇는다. 0 은 나, 그 뒤는 동료의 차례다.</summary>
        private static void Post(Transform parent, GameApp app, List<Companion> party, BattleRow row, float y, Dictionary<int, Vector2> faces, System.Action refresh)
        {
            float x = 130f;
            if (Formations.HeroRow(app.State) == row) { faces[0] = Stand(parent, app, null, row, x, y - 8f, refresh); x += 204f; }
            for (int i = 0; i < party.Count; i++)
            {
                if (Formations.RowOf(app.State, party[i]) != row) continue;
                faces[i + 1] = Stand(parent, app, party[i], row, x, y - 8f, refresh);
                x += 204f;
            }
        }

        /// <param name="who">null 이면 나.</param>
        /// <returns>얼굴의 한가운데(부모의 왼쪽 위에서).</returns>
        private static Vector2 Stand(Transform parent, GameApp app, Companion who, BattleRow row, float x, float y, System.Action refresh)
        {
            const float wide = 190f, tall = LaneTall - 16f, left = 48f, high = 50f;
            BattleRow other = row == BattleRow.Front ? BattleRow.Rear : BattleRow.Front;
            string name = who?.Name ?? app.Library.HeroOf(app.State).Name;
            Button card = InkUi.Button(parent, "Stand " + (who?.Name ?? "Me"), "", 24, () => { Formations.Place(app.State, who, other); refresh(); }, true);
            ((Shard)card.targetGraphic).OnDark();
            InkUi.Pin(card.gameObject, 0f, 1f, x, y, wide, tall, 0f, 1f);
            Gem.Set(card.transform, "Face", who?.Look ?? app.HeroFace, name, Face, who == null ? InkUi.Paper : InkUi.Gold, left, high);
            Text label = InkUi.Label(card.transform, "Who", name, 22, InkUi.Paper, TextAnchor.MiddleLeft, true).Outlined().Fit(wide - 104f, 16);
            InkUi.Pin(label.gameObject, 0f, 0f, 91, who == null ? high - 15f : 63, wide - 100f, 30, 0f, 0f);
            if (who != null)
            {
                InkUi.Chip(card.transform, FormationRule.NameOf(who.Role), 89f, 36f, Serves(app.State, who) ? InkUi.Jade : InkUi.Faint, 25f);
                Button leave = InkUi.Button(card.transform, "Mate " + who.Name, "휴식", 17, () => { app.Library.TogglePick(app.State, who); refresh(); });
                InkUi.Pin(leave.gameObject, 0f, 0f, 88, 6, 72, 26, 0f, 0f);
            }
            return new Vector2(x + left, y - tall + high);
        }

        // ─────────────── 실 ───────────────

        /// <summary>한 세트의 사람들을 얼굴에서 얼굴로 잇는다. 같은 줄이면 머리 위로 넘어가고, 앞뒤로 섰으면 두 줄 사이를 지난다. 이름과 구실을 가리지 않는다.</summary>
        private static List<Cord> Tie(Transform parent, LitSet set, int index, int all, Dictionary<int, Vector2> faces)
        {
            var spots = new List<Vector2>();
            foreach (int member in set.Members) spots.Add(faces[member]);
            spots.Sort((a, b) => Mathf.Approximately(a.y, b.y) ? a.x.CompareTo(b.x) : b.y.CompareTo(a.y));
            float shift = (index - (all - 1) * 0.5f) * 8f, half = Face * 0.5f - 3f - Mathf.Abs(shift);
            var made = new List<Cord>();
            for (int i = 1; i < spots.Count; i++)
            {
                Vector2 a = spots[i - 1], b = spots[i];
                bool level = Mathf.Approximately(a.y, b.y);
                // 셋이 한 줄이면 이웃끼리, 앞에 둘이 섰으면 뒷사람은 가까운 쪽과 잇는다
                if (!level) for (int k = 0; k < i; k++) if (!Mathf.Approximately(spots[k].y, b.y) && Mathf.Abs(spots[k].x - b.x) < Mathf.Abs(a.x - b.x)) a = spots[k];
                float over = level ? a.y + Face * 0.5f + 9f + shift * 0.5f : (a.y + b.y) * 0.5f + shift;
                float leaving = level ? a.y + half : a.y - half;
                made.Add(Cord.Draw(parent, "Tie " + set.Name + i, ColorOf(index), 5f, 14f, false,
                    new Vector2(a.x + shift, leaving), new Vector2(a.x + shift, over), new Vector2(b.x + shift, over), new Vector2(b.x + shift, b.y + half)));
            }
            return made;
        }

        private static Color ColorOf(int index) => Threads[index % Threads.Length];

        private static bool Serves(JourneyState state, Companion who) => Formations.RowOf(state, who) == FormationRule.RowOf(who.Role);

        private static void Duty(Transform parent, GameApp app, Companion who, float y)
        {
            JourneyState state = app.State;
            bool on = Serves(state, who);
            string where = FormationRule.RowOf(who.Role) == BattleRow.Front ? "앞줄에서만 발동" : "뒷줄에서만 발동";
            Text role = InkUi.Label(parent, "Duty", FormationRule.NameOf(who.Role), 20, on ? InkUi.Jade : InkUi.Faint, TextAnchor.MiddleLeft, true);
            InkUi.Pin(role.gameObject, 0f, 1f, 20, y, 100, 28, 0f, 1f);
            Text about = InkUi.Label(parent, "DutyAbout", on ? FormationRule.AboutOf(who.Role) : where, 20, on ? InkUi.Paper : InkUi.Faint);
            InkUi.Pin(about.gameObject, 0f, 1f, 130, y, Wide - 130f, 28, 0f, 1f);
            Books(parent, Trainee.Of(app, who).Body, about, y);
            // 살초를 맡겼을 때의 버릇
            Text habit = InkUi.Label(parent, "Habit", "살초 " + (who.Knack == CrisisAnswer.Block ? "방어" : who.Knack == CrisisAnswer.Dodge ? "회피" : "반격"), 19, InkUi.Sky, TextAnchor.MiddleRight, true);
            InkUi.Pin(habit.gameObject, 0f, 1f, Wide - 116f, y, 100, 28, 0f, 1f);
        }

        /// <summary>그 사람의 초식 순서. 왼쪽부터 쓰는 비급이 놓이고, 커서를 올리면 때와 초식의 이름이 옆줄에 뜬다.</summary>
        private static void Books(Transform parent, JourneyState body, Text line, float y)
        {
            var order = new List<(string when, LearnedArt art)>();
            foreach (Tactic each in body.Tactics) order.Add((TacticRule.NameOf(each.Whens).Replace("\n", ", "), each.Art));
            if (body.EquippedIn(ArtKind.Attack) is LearnedArt plain) order.Add(("그 밖의 모든 때", plain));
            const float size = 30f;
            float x = Wide - 122f - order.Count * size;
            line.Fit(x - 136f);
            foreach ((string when, LearnedArt art) in order)
            {
                RawImage book = Relics.Show(parent, "Book " + art.Art.Name, RelicKind.Book, art.Art.Secret != null ? 3 : (int)art.Art.Kind);
                InkUi.Pin(book.gameObject, 0f, 1f, x, y + 1f, size, size, 0f, 1f);
                book.raycastTarget = true;
                Caption.On(book.gameObject, line, when + " " + art.Art.Name, InkUi.Gold);
                x += size;
            }
        }

        // ─────────────── 쉬는 사람 ───────────────

        private static void Bench(Transform parent, GameApp app, List<Companion> rest, float y, System.Action refresh)
        {
            Text head = InkUi.Label(parent, "BenchHead", "휴식 중", 22, InkUi.Faint, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 18, y - 22, 100, 34, 0f, 1f);
            const int columns = 5;
            const float wide = 119f, tall = 84f;
            Transform row = InkUi.Pin(InkUi.Group(parent, "Bench"), 0f, 1f, 118, y, Wide - 118f, tall, 0f, 1f);
            if (rest.Count > columns)
            {
                row = InkUi.Scroll(InkUi.Pin(InkUi.Group(row, "Many"), 0f, 0f, 0, -14, Wide - 118f, tall + 28f, 0f, 0f), "Rows");
                ((RectTransform)row).sizeDelta = new Vector2(0f, (rest.Count + columns - 1) / columns * tall);
            }
            for (int i = 0; i < rest.Count; i++)
            {
                Companion who = rest[i];
                Button card = InkUi.Button(row, "Mate " + who.Name, "", 20, () => { app.Library.TogglePick(app.State, who); refresh(); });
                InkUi.Pin(card.gameObject, 0f, 1f, i % columns * wide, -(i / columns) * tall, wide - 6f, tall - 6f, 0f, 1f);
                Gem.Set(card.transform, "Face", who.Look, who.Name, 50f, InkUi.Faint, wide * 0.5f - 3f, 50f);
                Text name = InkUi.Label(card.transform, "Who", who.Name, who.Name.Length > 6 ? 15 : 17, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
                InkUi.Pin(name.gameObject, 0.5f, 0f, 0, 2, wide, 24, 0.5f, 0f);
            }
        }

        // ─────────────── 세트 ───────────────

        /// <summary>세트의 한 자리 — 그 자리를 채운 얼굴과, 아직이면 무엇이 모자란가.</summary>
        private struct Seat
        {
            public string Name, Look, Under;
            public bool Here, Ready;
        }

        private const float CardTall = 84f, Pitch = 94f;

        private static void Sets(Transform parent, GameApp app, List<Companion> party, List<LitSet> lit, List<List<Cord>> bound, IReadOnlyList<LiveFoe> foes, float y, System.Action refresh)
        {
            Text head = InkUi.Label(parent, "SetHead", "편성 세트", 24, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 4, y, 200, 34, 0f, 1f);
            if (lit.Count == 0)
            {
                Text none = InkUi.Label(parent, "None", "켜진 세트 없음", 19, InkUi.Faint);
                InkUi.Pin(none.gameObject, 0f, 1f, 122, y, 300, 34, 0f, 1f);
            }
            RectTransform rows = InkUi.Scroll(InkUi.Place(InkUi.Group(parent, "Sets"), 0, 0, 1, 1, 0, -14, 0, 24f - y), "Rows");
            float at = 0f;
            for (int i = 0; i < lit.Count; i++)
            {
                FormationSet set = null;
                foreach (FormationSet each in app.Library.Sets) if (each.Name == lit[i].Name) set = each;
                var seats = new List<Seat>();
                for (int s = 0; s < lit[i].Members.Count; s++)
                    seats.Add(SeatOf(app, lit[i].Members[s] == 0 ? null : party[lit[i].Members[s] - 1], set.Seats[s], true, true, lit[i].Members[s] == 0 ? Formations.HeroRow(app.State) : Formations.RowOf(app.State, party[lit[i].Members[s] - 1])));
                Button card = Card(rows, set, seats, foes, at, ColorOf(i), null);
                int mine = i;
                card.gameObject.AddComponent<Hovering>().Bind(() => Dim(bound, mine), () => Dim(bound, -1));
                at -= Pitch;
            }
            foreach (Formations.Hint hint in Formations.Near(app.Library, app.State, party))
            {
                Formations.Hint mine = hint;
                var seats = new List<Seat>();
                for (int s = 0; s < hint.Posts.Count; s++)
                {
                    (Companion who, BattleRow row) = hint.Posts[s];
                    bool here = who == null || who != hint.Missing;
                    seats.Add(SeatOf(app, who, hint.Set.Seats[s], here, here && row == (who == null ? Formations.HeroRow(app.State) : Formations.RowOf(app.State, who)), row));
                }
                Card(rows, hint.Set, seats, foes, at, new Color(0.78f, 0.34f, 0.28f), () => { Formations.Follow(app.Library, app.State, mine); refresh(); });
                at -= Pitch;
            }
            rows.sizeDelta = new Vector2(rows.sizeDelta.x, -at);
        }

        /// <summary>커서를 올린 세트의 실만 남기고 나머지는 흐린다. -1 이면 모두 밝다.</summary>
        private static void Dim(List<List<Cord>> bound, int kept)
        {
            for (int i = 0; i < bound.Count; i++)
                foreach (Cord cord in bound[i]) if (cord != null) cord.canvasRenderer.SetAlpha(kept < 0 || kept == i ? 1f : 0.15f);
        }

        /// <param name="here">나설 사람 가운데 있는가.</param>
        /// <param name="ready">설 줄에 섰는가.</param>
        private static Seat SeatOf(GameApp app, Companion who, FormationSet.Seat seat, bool here, bool ready, BattleRow row)
        {
            string lane = row == BattleRow.Front ? "앞줄" : "뒷줄", side = seat.Side == Alignment.Orthodox ? "정" : seat.Side == Alignment.Unorthodox ? "사" : seat.Side == null ? "" : "마";
            return new Seat
            {
                Name = who?.Name ?? app.Library.HeroOf(app.State).Name, Look = who?.Look ?? app.HeroFace, Here = here, Ready = ready,
                Under = (side.Length > 0 ? side + " · " : "") + (here && ready ? seat.Row == null ? "어느 줄" : lane : lane + (here ? "로" : "")),
            };
        }

        /// <summary>세트 한 칸 — 왼쪽은 실로 이은 얼굴들, 오른쪽은 이름과 하는 일. 켜지지 않았으면 실이 끊겨 있고 모자란 사람은 그림자로 선다.</summary>
        private static Button Card(Transform rows, FormationSet set, List<Seat> seats, IReadOnlyList<LiveFoe> foes, float y, Color thread, System.Action onClick)
        {
            const float size = 54f, step = 80f, middle = 50f;
            bool lit = onClick == null;
            Button card = InkUi.Button(rows, "Set " + set.Name, "", 22, () => onClick?.Invoke(), lit);
            card.enabled = !lit;
            InkUi.Pin(card.gameObject, 0f, 1f, 2, y - 2f, Wide - 26f, CardTall, 0f, 1f);
            Transform root = card.transform;
            float first = 58f + (3 - seats.Count) * step * 0.5f;
            Cord.Draw(root, "Tie", thread, lit ? 5f : 3.5f, 0f, !lit, new Vector2(first, middle - CardTall), new Vector2(first + (seats.Count - 1) * step, middle - CardTall));
            for (int i = 0; i < seats.Count; i++)
            {
                Seat seat = seats[i];
                float x = first + i * step;
                RectTransform gem = Gem.Set(root, "Seat " + seat.Name, seat.Look, seat.Name, size, lit ? thread : seat.Ready ? InkUi.Paper : seat.Here ? InkUi.Sky : new Color(0.45f, 0.44f, 0.46f), x, middle);
                Transform hole = gem.Find("Hole"), face = hole.Find("Face");
                if (!seat.Here)
                {
                    hole.GetComponent<Image>().color = new Color(0.40f, 0.39f, 0.42f);
                    if (face != null) face.GetComponent<RawImage>().color = new Color(0.05f, 0.05f, 0.06f);
                }
                Text under = InkUi.Label(root, "Under", seat.Under, 15, lit || seat.Ready ? InkUi.Faint : seat.Here ? InkUi.Sky : InkUi.Gold, TextAnchor.MiddleCenter, !seat.Ready).Outlined(1f);
                under.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(under.gameObject, 0f, 0f, x, 12f, step, 20, 0.5f, 0.5f);
            }
            const float left = 256f, room = Wide - 26f - left - 34f;
            Text name = InkUi.Label(root, "Name", set.Name, 22, lit ? thread : InkUi.Paper, TextAnchor.MiddleLeft, true).Fit(200f);
            InkUi.Pin(name.gameObject, 0f, 0.5f, left, 17, 210, 30, 0f, 0.5f);
            float next = InkUi.Chip(root, FormationRule.NameOf(set.Rule), left + name.preferredWidth + 16f, CardTall * 0.5f + 5f, lit ? InkUi.Jade : InkUi.Faint, 25f);
            if (FormationRule.Suits(set.Rule, foes)) InkUi.Chip(root, "이 상대에 적합", next, CardTall * 0.5f + 5f, InkUi.Gold, 25f);
            Text about = InkUi.Label(root, "About", set.About, 19, lit ? InkUi.Paper : InkUi.Faint).Fit(room);
            InkUi.Pin(about.gameObject, 0f, 0.5f, left, -17, room, 28, 0f, 0.5f);
            return card;
        }
    }
}
