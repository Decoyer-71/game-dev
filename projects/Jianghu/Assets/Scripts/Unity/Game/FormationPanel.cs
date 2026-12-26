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
    /// 사람을 누르면 줄이 바뀌고, 세트를 누르면 그 세트대로 선다. 이길지 질지는 여기서도 말해 주지 않는다.
    /// </summary>
    internal static class FormationPanel
    {
        private const float Wide = 740f, LaneTall = 124f;

        /// <param name="refresh">고친 뒤에 화면을 다시 그리는 법.</param>
        public static void Show(Transform parent, GameApp app, IReadOnlyList<LiveFoe> foes, System.Action refresh)
        {
            List<Companion> party = app.Library.Party(app.State), rest = app.Library.Following(app.State).FindAll(c => !party.Contains(c));
            Lane(parent, app, party, BattleRow.Front, -50f, refresh);
            Lane(parent, app, party, BattleRow.Rear, -50f - LaneTall - 8f, refresh);
            float y = -50f - 2f * (LaneTall + 8f) - 4f;
            foreach (Companion who in party) { Duty(parent, app, who, y); y -= 30f; }
            if (rest.Count > 0) { Bench(parent, app, rest, y - 6f, refresh); y -= 92f; }
            Sets(parent, app, party, foes, y - 6f, refresh);
        }

        // ─────────────── 두 줄 ───────────────

        private static void Lane(Transform parent, GameApp app, List<Companion> party, BattleRow row, float y, System.Action refresh)
        {
            bool front = row == BattleRow.Front;
            Shard lane = InkUi.Panel(parent, front ? "FrontLane" : "RearLane", 0.6f, Cut.Slab);
            InkUi.Pin(lane.gameObject, 0f, 1f, 0, y, Wide, LaneTall, 0f, 1f);
            Text name = InkUi.Label(lane.transform, "Lane", front ? "앞줄" : "뒷줄", 27, front ? InkUi.Gold : InkUi.Sky, TextAnchor.MiddleLeft, true);
            InkUi.Pin(name.gameObject, 0f, 1f, 18, -12, 110, 36, 0f, 1f);
            Text about = InkUi.Label(lane.transform, "About", front ? "뒷줄 엄호\n먼저 피격" : "피격 감소\n기세 절반", 19, InkUi.Faint, TextAnchor.UpperLeft);
            InkUi.Pin(about.gameObject, 0f, 1f, 18, -52, 110, 56, 0f, 1f);
            float x = 128f;
            if (Formations.HeroRow(app.State) == row) x = Stand(lane.transform, app, null, row, x, refresh);
            foreach (Companion who in party) if (Formations.RowOf(app.State, who) == row) x = Stand(lane.transform, app, who, row, x, refresh);
        }

        /// <param name="who">null 이면 나.</param>
        private static float Stand(Transform lane, GameApp app, Companion who, BattleRow row, float x, System.Action refresh)
        {
            const float wide = 197f;
            BattleRow other = row == BattleRow.Front ? BattleRow.Rear : BattleRow.Front;
            string name = who?.Name ?? app.Library.HeroOf(app.State).Name;
            Button card = InkUi.Button(lane, "Stand " + (who?.Name ?? "Me"), "", 24, () => { Formations.Place(app.State, who, other); refresh(); }, true);
            InkUi.Pin(card.gameObject, 0f, 1f, x, -8, wide, LaneTall - 16f, 0f, 1f);
            Gem.Set(card.transform, "Face", who?.Look ?? app.HeroFace, name, 78f, who == null ? InkUi.Paper : InkUi.Gold, 46f, 58f);
            Text label = InkUi.Label(card.transform, "Who", name, name.Length > 5 ? 19 : 23, InkUi.Paper, TextAnchor.MiddleLeft, true).Outlined();
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(label.gameObject, 0f, 0f, 88, 66, 108, 32, 0f, 0f);
            if (who == null) return x + wide + 6f;
            InkUi.Chip(card.transform, FormationRule.NameOf(who.Role), 86f, 36f, Serves(app.State, who) ? InkUi.Jade : InkUi.Faint, 27f);
            Button leave = InkUi.Button(card.transform, "Mate " + who.Name, "휴식", 18, () => { app.Library.TogglePick(app.State, who); refresh(); });
            InkUi.Pin(leave.gameObject, 0f, 0f, 86, 4, 76, 29, 0f, 0f);
            return x + wide + 6f;
        }

        private static bool Serves(JourneyState state, Companion who) => Formations.RowOf(state, who) == FormationRule.RowOf(who.Role);

        private static void Duty(Transform parent, GameApp app, Companion who, float y)
        {
            JourneyState state = app.State;
            bool on = Serves(state, who);
            string where = FormationRule.RowOf(who.Role) == BattleRow.Front ? "앞줄에서만 발동" : "뒷줄에서만 발동";
            Text role = InkUi.Label(parent, "Duty", FormationRule.NameOf(who.Role), 21, on ? InkUi.Jade : InkUi.Faint, TextAnchor.MiddleLeft, true);
            InkUi.Pin(role.gameObject, 0f, 1f, 18, y, 100, 28, 0f, 1f);
            Text about = InkUi.Label(parent, "DutyAbout", on ? FormationRule.AboutOf(who.Role) : where, 21, on ? InkUi.Paper : InkUi.Faint);
            InkUi.Pin(about.gameObject, 0f, 1f, 128, y, Wide - 128f, 28, 0f, 1f);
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

        private static void Sets(Transform parent, GameApp app, List<Companion> party, IReadOnlyList<LiveFoe> foes, float y, System.Action refresh)
        {
            Text head = InkUi.Label(parent, "SetHead", "편성 세트", 25, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 4, y, 200, 34, 0f, 1f);
            RectTransform rows = InkUi.Scroll(InkUi.Place(InkUi.Group(parent, "Sets"), 0, 0, 1, 1, 0, -14, 0, 24f - y), "Rows");
            const float tall = 66f;
            float at = 0f;
            List<LitSet> lit = Formations.Lit(app.Library, app.State, party);
            foreach (FormationSet set in app.Library.Sets)
                if (lit.Exists(l => l.Name == set.Name)) { Card(rows, set, foes, at, set.Why, true, null); at -= tall; }
            if (lit.Count == 0)
            {
                Text none = InkUi.Label(rows, "None", "켜진 세트 없음", 21, InkUi.Faint);
                InkUi.Pin(none.gameObject, 0f, 1f, 18, 0, 400, 34, 0f, 1f);
                at -= 38f;
            }
            foreach (Formations.Hint hint in Formations.Near(app.Library, app.State, party))
            {
                Formations.Hint mine = hint;
                Card(rows, hint.Set, foes, at, NeedOf(app, hint), false, () => { Formations.Follow(app.Library, app.State, mine); refresh(); });
                at -= tall;
            }
            rows.sizeDelta = new Vector2(rows.sizeDelta.x, -at);
        }

        private static void Card(Transform rows, FormationSet set, IReadOnlyList<LiveFoe> foes, float y, string below, bool lit, System.Action onClick)
        {
            Button card = InkUi.Button(rows, "Set " + set.Name, "", 22, () => onClick?.Invoke(), lit);
            card.enabled = onClick != null;
            InkUi.Pin(card.gameObject, 0f, 1f, 0, y, Wide - 22f, 62, 0f, 1f);
            bool useful = FormationRule.Suits(set.Rule, foes);
            InkUi.Pin(Relics.Show(card.transform, "Plaque", RelicKind.Plaque, lit ? 2 : 0).gameObject, 0f, 0.5f, 20, 2, 56, 56, 0f, 0.5f);          // 켜진 세트는 붉은 현판
            Text name = InkUi.Label(card.transform, "Name", set.Name, 21, lit ? InkUi.Gold : InkUi.Faint, TextAnchor.MiddleLeft, true);
            InkUi.Pin(name.gameObject, 0f, 0.5f, 86, 13, 158, 28, 0f, 0.5f);
            name.Fit(156f);
            Text rule = InkUi.Label(card.transform, "Rule", FormationRule.NameOf(set.Rule), 19, lit ? InkUi.Jade : InkUi.Faint, TextAnchor.MiddleLeft, true);
            InkUi.Pin(rule.gameObject, 0f, 0.5f, 86, -14, 158, 26, 0f, 0.5f);
            Text about = InkUi.Label(card.transform, "About", set.About, 19, lit ? InkUi.Paper : InkUi.Faint);
            InkUi.Pin(about.gameObject, 0f, 0.5f, 250, 13, 450, 28, 0f, 0.5f);
            about.Fit(448f);
            Text more = InkUi.Label(card.transform, "Below", below, 18, lit ? InkUi.Faint : InkUi.Sky);
            InkUi.Pin(more.gameObject, 0f, 0.5f, 250, -14, 380, 26, 0f, 0.5f);
            more.Fit(378f);
            if (useful) InkUi.Chip(card.transform, "적합", 640f, 5f, InkUi.Gold, 25f);
        }

        /// <summary>무엇을 고치면 켜지는가. 이미 맞는 사람은 적지 않는다.</summary>
        private static string NeedOf(GameApp app, Formations.Hint hint)
        {
            JourneyState state = app.State;
            var needs = new List<string>();
            if (hint.Missing != null) needs.Add(hint.Missing.Name + " 합류");
            foreach ((Companion who, BattleRow row) in hint.Posts)
                if (row != (who == null ? Formations.HeroRow(state) : Formations.RowOf(state, who))) needs.Add((who?.Name ?? app.Library.HeroOf(state).Name) + (row == BattleRow.Front ? " 앞줄" : " 뒷줄"));
            return string.Join(" · ", needs);
        }
    }
}
