using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Martial;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 문파의 연무장 — 왼쪽은 나와 문파의 사이와 대련 · 도장깨기, 오른쪽은 그 문파만의 무공.
    /// 무엇이 모자란지는 <see cref="Sect.BlockOf"/> 가 안다.
    /// </summary>
    internal sealed class SectScreen : GameScreen, IVisit
    {
        private readonly Sect sect;
        private readonly Transform about, arts;
        private readonly LoreMark lore;
        private Trainee who;
        private bool done;

        /// <summary>고른 대련이나 도장깨기. 없으면 null.</summary>
        public StoryScene Chosen { get; private set; }

        public SectScreen(GameApp app, Sect sect) : base(app, "SectHall")
        {
            this.sect = sect;
            who = Learners()[0];
            InkUi.Page(Root);
            InkUi.Heading(Root, sect.Name);
            Image left = InkUi.Panel(Root, "Standing", 1f, Cut.Paper);
            InkUi.Place(left.gameObject, 0, 0, 0.36f, 1, 60, 40, 10, 116);
            about = InkUi.Group(left.transform, "Body").transform;
            Image right = InkUi.Panel(Root, "Arts", 1f, Cut.Paper);
            InkUi.Place(right.gameObject, 0.36f, 0, 1, 1, 10, 40, 60, 116);
            arts = InkUi.Group(right.transform, "Body").transform;
            Button close = InkUi.Button(Root, "CloseSect", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            lore = LoreMark.Make(Root, -256);
            Refresh();
        }

        /// <summary>여기서 배울 사람들. 이 문파 사람인 동료와 나 — 내가 배울 수 없는 문파면 동료가 먼저 선다.</summary>
        private List<Trainee> Learners()
        {
            List<Trainee> all = Trainee.All(App).FindAll(t => t.Mate == null || t.Mate.School == sect.Name);
            if (all.Count > 1 && !App.State.BelongsTo(sect.Name) && !App.State.Growth.Roams) { all.Add(all[0]); all.RemoveAt(0); }
            return all;
        }

        private void Refresh()
        {
            lore.Show(who.Body.Lore);
            UiFactory.Clear(about);
            UiFactory.Clear(arts);
            ShowStanding();
            ShowArts();
        }

        // ─────────────── 문파와 나 ───────────────

        private void ShowStanding()
        {
            JourneyState state = App.State;
            bool grudge = sect.HoldsGrudge(state), member = sect.IsMember(state);
            Text words = InkUi.Label(about, "About", sect.About, 24, InkUi.Black, TextAnchor.UpperLeft);
            InkUi.Place(words.gameObject, 0, 1, 1, 1, 34, -150, 30, 28);

            Fact("사이", grudge ? "원한" : member ? "문하생" : "손님", grudge ? InkUi.Crimson : member ? InkUi.Moss : InkUi.Black, 0);
            Fact("공적", sect.MeritOf(state).ToString(), InkUi.Bronze, 1);
            List<string> friends = sect.FriendsOf(state);
            Fact("벗", friends.Count > 0 ? string.Join(" · ", friends) : "없음", friends.Count > 0 ? InkUi.Moss : InkUi.Ash, 2);

            string note = grudge ? "원한 관계. 전수 불가"
                : who.Mate != null ? who.Name + "의 사문. 공적은 내 것, 심득은 " + who.Name + "의 것을 사용"
                : state.Growth.Roams && !state.BelongsTo(sect.Name) ? "제천성의 은패로 열람. " + Affinity.StrangeStage + "성이 끝, 비전과 절대비기는 제외"
                : !state.BelongsTo(sect.Name) ? "해당 문파에 소속된 사람만 배울 수 있음. 이 문파의 동료가 있으면 전수 가능"
                : member ? "문하생은 필요 공적 절반"
                : sect.Friends.Count > 0 ? "공적은 부탁과 대련으로 획득. 벗이 있으면 필요 공적 감소" : "공적은 부탁과 대련으로 획득";
            Text line = InkUi.Label(about, "Note", note, 21, InkUi.Ash, TextAnchor.UpperLeft);
            InkUi.Place(line.gameObject, 0, 1, 1, 1, 34, -402, 30, 336);

            Challenge("Spar", "대련 · 하루 한 번", sect.SparScene, 104f, false, grudge);
            if (!member) Challenge("Storm", "도장깨기 · 연속 전투", sect.StormScene, 32f, true, grudge);
        }

        private void Fact(string label, string value, Color color, int index)
        {
            float y = -176f - index * 48f;
            Text name = InkUi.Label(about, label, label, 23, InkUi.Ash);
            InkUi.Pin(name.gameObject, 0f, 1f, 34, y, 90, 40, 0f, 1f);
            Text worth = InkUi.Label(about, label + "값", value, 27, color, TextAnchor.MiddleLeft, true);
            InkUi.Pin(worth.gameObject, 0f, 1f, 124, y, 340, 40, 0f, 1f);
            Image rule = InkUi.Fill(about, "Rule", new Color(0f, 0f, 0f, 0.22f));
            InkUi.Place(rule.gameObject, 0, 1, 1, 1, 34, y - 43f, 30, -y + 42f);
        }

        private void Challenge(string name, string label, string sceneName, float y, bool strong, bool grudge)
        {
            if (sceneName.Length == 0) return;
            StoryScene scene = App.Library.SceneOf(sceneName);
            Button button = InkUi.Button(about, name, label, 25, () => { Chosen = scene; done = true; }, strong);
            InkUi.Place(button.gameObject, 0, 0, 1, 0, 34, y, 30, -y - 60f);
            button.interactable = !grudge && App.Library.IsReady(scene, App.State);
        }

        // ─────────────── 문파의 무공 ───────────────

        private void ShowArts()
        {
            JourneyState state = App.State;
            Transform top = arts;
            List<Trainee> learners = Learners();
            if (learners.Count > 1)
            {
                Button turn = InkUi.Button(top, "Learner", "배우는 사람   " + who.Name, 23, () => App.StartCoroutine(Roster.Choose(App, "누가 배울까", learners, who, t => { who = t; Refresh(); })), true);
                InkUi.Pin(turn.gameObject, 0f, 1f, 30, -18, 420, 52, 0f, 1f);
                top = InkUi.Place(InkUi.Group(arts, "Below"), 0, 0, 1, 1, 0, 0, 0, 76);
            }
            RectTransform rows = InkUi.Scroll(top, "Lessons");
            float y = -10f;
            foreach (SectArt each in sect.Arts)
            {
                SectArt lesson = each;
                MartialArt art = lesson.Art;
                LessonBlock block = sect.BlockOf(state, who.Body, lesson);
                bool open = block == LessonBlock.None;
                if (lesson.Ultimate) { y = ShowUltimate(rows, lesson, block, y); continue; }
                Text name = InkUi.Label(rows, "Name", art.Name, 29, open || block == LessonBlock.Known ? InkUi.Black : InkUi.Ash, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, 34, y - 4, 190, 42, 0f, 1f);
                AffinityGrade fit = Affinity.Of(who.Body, art);
                Text kind = InkUi.Label(rows, "Kind", (lesson.Secret ? "비전 · " : "") + ArtLadder.NameOf(art) + " · " + Describe.Weapon(art.Discipline) + (art.Kind == ArtKind.Attack ? "법" : "") + " · " + (block == LessonBlock.Path ? "다른 문파" : Affinity.NameOf(fit)), 21,
                    fit == AffinityGrade.Fit ? InkUi.Moss : fit == AffinityGrade.Strange ? InkUi.Ash : InkUi.Crimson);
                InkUi.Pin(kind.gameObject, 0f, 1f, 226, y - 4, 370, 42, 0f, 1f);
                Text cost = InkUi.Label(rows, "Cost", block == LessonBlock.Known ? "이미 익힌 무공" : block == LessonBlock.Path ? "해당 문파 소속만 전수 가능"
                    : block == LessonBlock.Ladder ? "먼저 익힐 무공   " + LineageView.Wants(who.Body, art)
                    : "공적 " + sect.NeedOf(state, who.Body, lesson) + "   ·   심득 " + sect.LoreOf(who.Body, lesson) + "   ·   " + Sect.LessonDays + "일", 21, block == LessonBlock.Ladder ? InkUi.Crimson : InkUi.Ash);
                InkUi.Pin(cost.gameObject, 0f, 1f, 34, y - 42, 520, 34, 0f, 1f);
                Button learn = InkUi.Button(rows, "Learn " + art.Name, open ? "전수" : Wants(lesson, block), 23, () => Learn(lesson), open);
                InkUi.Pin(learn.gameObject, 1f, 1f, -40, y - 12, 190, 56, 1f, 1f);
                learn.interactable = open;
                Image rule = InkUi.Fill(rows, "Rule", new Color(0f, 0f, 0f, 0.16f));
                InkUi.Place(rule.gameObject, 0, 1, 1, 1, 34, y - 84f, 40, -y + 83f);
                y -= 90f;
            }
            rows.sizeDelta = new Vector2(0f, -y + 12f);
        }

        /// <summary>절대비기 한 자리. 먹빛 바탕에 금빛으로 서고, 무엇이 다른지 한 줄로 보인다.</summary>
        private float ShowUltimate(RectTransform rows, SectArt lesson, LessonBlock block, float y)
        {
            MartialArt art = lesson.Art;
            Image bed = InkUi.Panel(rows, "Ultimate", 0.95f, Cut.Card);
            InkUi.Place(bed.gameObject, 0, 1, 1, 1, 20, y - 152f, 24, -y);
            Text name = InkUi.Label(rows, "Name", art.Name, 38, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(name.gameObject, 0f, 1f, 46, y - 12, 330, 52, 0f, 1f);
            Text kind = InkUi.Label(rows, "Kind", "절대비기 · " + Describe.Weapon(art.Discipline) + (art.Kind == ArtKind.Attack ? "법" : ""), 21, InkUi.Paper);
            InkUi.Pin(kind.gameObject, 0f, 1f, 60 + name.preferredWidth, y - 18, 260, 42, 0f, 1f);
            Text rule = InkUi.Label(rows, "Words", art.Secret.Words, 23, InkUi.Paper);
            InkUi.Pin(rule.gameObject, 0f, 1f, 48, y - 64, 640, 34, 0f, 1f);
            bool barred = block == LessonBlock.Ladder;          // 무엇을 더 닦아야 하는지가 소개보다 먼저다
            Text tale = InkUi.Label(rows, "Tale", barred ? Succession.WhyNot(who.Body, art) : SecretArts.TaleOf(art), 20, barred ? new Color(0.96f, 0.62f, 0.50f) : InkUi.Faint);
            InkUi.Pin(tale.gameObject, 0f, 1f, 48, y - 100, 700, 34, 0f, 1f);
            StoryScene trial = App.Library.SceneOf(sect.TrialScene);
            bool ready = block == LessonBlock.Trial && App.Library.IsReady(trial, App.State);
            bool inherit = block == LessonBlock.None;          // 동료는 시험 대신 제 무공을 깊이 닦아 물려받는다
            string word = inherit ? "전수   심득 " + sect.LoreOf(who.Body, lesson) : block == LessonBlock.Trial ? ready ? "시험" : "며칠 뒤" : Wants(lesson, block);
            Button ask = InkUi.Button(rows, "Trial", word, 23, () => { if (inherit) Learn(lesson); else { Chosen = trial; done = true; } }, ready || inherit);
            InkUi.Pin(ask.gameObject, 1f, 1f, -46, y - 22, inherit ? 230 : 180, 56, 1f, 1f);
            ask.interactable = ready || inherit;
            return y - 168f;
        }

        /// <summary>단추에 적는 말. 얼마가 모자란지 숫자로 보인다.</summary>
        private string Wants(SectArt lesson, LessonBlock block)
        {
            if (block == LessonBlock.Merit) return "공적 " + sect.MeritOf(App.State) + " / " + sect.NeedOf(App.State, who.Body, lesson);
            if (block == LessonBlock.Lore) return "심득 " + who.Body.Lore + " / " + sect.LoreOf(who.Body, lesson);
            return Reason(block);
        }

        private static string Reason(LessonBlock block) => block == LessonBlock.Known ? "익힘" : block == LessonBlock.Grudge ? "원한" : block == LessonBlock.MembersOnly ? "문하생 전용" : block == LessonBlock.Path ? "소속 전용" : block == LessonBlock.Ladder ? "서열 미달" : block == LessonBlock.Merit ? "공적 부족" : "심득 부족";

        private void Learn(SectArt lesson)
        {
            LearnedArt art = sect.Teach(App.State, who.Body, lesson);
            Sound.Play("finisher", 0.5f, 1.2f);
            App.Announce(new[] { (who.Mate == null ? "" : who.Name + " · ") + "무공을 배웠다 — " + art.Art.Name });
            Refresh();
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !Dismissed()) yield return null;
        }
    }
}
