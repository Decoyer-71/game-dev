using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 새 사람이 동료가 되는 순간. 벤 조각이 화면을 덮고, 그 사람이 크게 들어서며 이름과 한마디를 남긴다.
    /// 아래에서는 먼저 걷던 일행을 그 사람이 뛰어 따라잡아 나란히 걷는다. 화면은 끝날 때까지 한순간도 멎어 있지 않다.
    /// </summary>
    internal sealed class JoinScreen : GameScreen
    {
        private const float Tall = 960f, BustX = 440f, Edge = 800f, Wide = 740f;
        private const float DotScale = 2f;

        /// <summary>발밑 길의 높이와, 앞장선 주인공이 걷는 자리.</summary>
        private const float Road = 96f, Lead = 1450f, Gap = 168f;

        private sealed class Walker
        {
            public string Look;
            public RawImage Body;
            public float X, To;
        }

        private readonly Companion mate;
        private readonly Color school;
        private readonly RawImage body, echo;
        private readonly RectTransform[] bands = new RectTransform[5], streaks = new RectTransform[9], stones = new RectTransform[14];
        private readonly List<Walker> walkers = new List<Walker>();
        private readonly CanvasGroup inside;
        private readonly RectTransform badge, note, skill;
        private readonly CanvasGroup badgeFade, noteFade, skillFade;
        private bool clicked;
        private float clock, entered = -1f;

        public JoinScreen(GameApp app, Companion mate) : base(app, "Join")
        {
            this.mate = mate;
            school = ArtLook.OfSchool(mate.School);
            GameObject whole = InkUi.Group(Root, "Inside");
            InkUi.Place(whole, 0, 0, 1, 1);
            inside = whole.AddComponent<CanvasGroup>();
            inside.alpha = 0f;
            Transform at = whole.transform;
            Image night = InkUi.Fill(at, "Night", new Color(0.03f, 0.027f, 0.03f), true);
            InkUi.Place(night.gameObject, 0, 0, 1, 1);
            var button = night.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => clicked = true);

            Color deep = Color.Lerp(school, Color.black, 0.62f);
            Slash(at, "Wash", deep, 430f, 760f);
            Slash(at, "Slash", school, 380f, 430f);
            Slash(at, "Edge", InkUi.Paper, 612f, 14f);
            for (int i = 0; i < streaks.Length; i++)
            {
                streaks[i] = InkUi.Pin(Skew.On(InkUi.Fill(at, "Streak", new Color(school.r, school.g, school.b, 0.10f + 0.05f * (i % 3))), 1.4f).gameObject, 0f, 0f, 0, 150 + i * 88, 240 + i % 4 * 130, 3 + i % 3 * 3, 0f, 0.5f);
            }

            Walk(at);          // 흉상보다 먼저 깐다. 새 사람은 제 흉상 뒤에서 뛰어나온다
            Texture2D bust = DotSheet.LoadPortrait(mate.Look) ?? DotSheet.LoadFace(mate.Look);
            echo = Bust(at, "Echo", bust, Color.Lerp(school, Color.black, 0.25f));
            body = Bust(at, "Body", bust, Color.white);

            Shard tag = InkUi.Panel(at, "Tag", 1f, Cut.Name);
            string role = FormationRule.NameOf(mate.Role), line = mate.School + (role.Length > 0 ? "  ·  " + role : "");
            Text who = InkUi.Label(tag.transform, "School", line, 30, InkUi.Black, TextAnchor.MiddleCenter, true);
            InkUi.Place(who.gameObject, 0, 0, 1, 1);
            badge = InkUi.Pin(tag.gameObject, 0f, 1f, Edge, -96, Mathf.Max(260f, who.preferredWidth + 90f), 54, 0f, 1f);
            badgeFade = tag.gameObject.AddComponent<CanvasGroup>();
            badgeFade.alpha = 0f;

            Shard paper = InkUi.Panel(at, "Word", 1f, Cut.Paper);
            Text said = InkUi.Label(paper.transform, "Said", mate.Word, 34, InkUi.Black, TextAnchor.MiddleLeft, true);
            InkUi.Place(said.gameObject, 0, 0, 1, 1, 44, 14, 44, 14);
            note = InkUi.Pin(paper.gameObject, 0f, 1f, Edge, -390, Wide, 132, 0f, 1f);
            noteFade = paper.gameObject.AddComponent<CanvasGroup>();
            noteFade.alpha = 0f;

            GameObject art = InkUi.Group(at, "Skill");
            skill = InkUi.Pin(art, 0f, 1f, Edge, -540, Wide, 44, 0f, 1f);
            skillFade = art.AddComponent<CanvasGroup>();
            skillFade.alpha = 0f;
            Text called = InkUi.Label(art.transform, "Called", mate.Secret.Name, 32, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(called.gameObject, 0f, 0.5f, 4, 0, called.preferredWidth + 8f, 44, 0f, 0.5f);
            float after = called.preferredWidth + 34f;
            bool open = MateUltimate.IsOpen(mate, mate.BodyIn(app.State));
            if (!open)
            {
                Text later = InkUi.Label(art.transform, "Later", "비기 습득 후", 19, InkUi.Faint, TextAnchor.MiddleLeft, true);
                InkUi.Pin(later.gameObject, 0f, 0.5f, after, 0, later.preferredWidth + 4f, 44, 0f, 0.5f);
                after += later.preferredWidth + 22f;
            }
            Text does = InkUi.Label(art.transform, "Does", mate.Secret.Words, open ? 25 : 22, InkUi.Paper, TextAnchor.MiddleLeft);
            InkUi.Pin(does.gameObject, 0f, 0.5f, after, 0, Wide - after, 44, 0f, 0.5f);

            for (int i = 0; i < bands.Length; i++)
            {
                Color ink = i == 0 ? InkUi.Paper : i == 1 ? school : i == 2 ? InkUi.Accent : new Color(0.03f, 0.027f, 0.03f);
                bands[i] = InkUi.Pin(Skew.On(InkUi.Fill(Root, "Band", ink), 0.42f).gameObject, 0f, 0.5f, 3600, 0, 2500, 1100, 0.5f, 0.5f);
            }
        }

        private static void Slash(Transform at, string name, Color ink, float x, float wide) =>
            InkUi.Pin(Skew.On(InkUi.Fill(at, name, ink), 0.35f).gameObject, 0f, 0.5f, x, 0, wide, 1300);

        private static RawImage Bust(Transform at, string name, Texture2D bust, Color tint)
        {
            RawImage made = InkUi.Picture(at, name, bust);
            made.color = tint;
            made.enabled = bust != null;
            InkUi.Pin(made.gameObject, 0f, 0f, -700, -30, bust == null ? Tall : Tall * bust.width / bust.height, Tall, 0.5f, 0f);
            return made;
        }

        // ─────────────── 아래의 길 ───────────────

        private void Walk(Transform at)
        {
            Image road = Skew.On(InkUi.Fill(at, "Road", new Color(0.07f, 0.063f, 0.068f)), 0.42f);
            InkUi.Pin(road.gameObject, 0f, 0f, Edge - 130f, 0, 1300, Road + 18f, 0f, 0f);
            Image line = InkUi.Fill(at, "Line", InkUi.Paper);
            InkUi.Pin(line.gameObject, 0f, 0f, Edge - 84f, Road, 1200, 4, 0f, 0f);
            for (int i = 0; i < stones.Length; i++)
                stones[i] = InkUi.Pin(Skew.On(InkUi.Fill(at, "Stone", new Color(1f, 1f, 1f, 0.16f)), 1.2f).gameObject, 0f, 0f, 0, 26 + i % 3 * 22, 34 + i % 4 * 26, 5, 0f, 0.5f);

            var looks = new List<string> { App.HeroSelf };
            foreach (Companion each in App.Library.Party(App.State)) if (each != mate) looks.Add(each.Look);
            looks.Add(mate.Look);
            for (int i = 0; i < looks.Count; i++)
            {
                RawImage dot = InkUi.Picture(at, "Walker", DotSheet.Load(looks[i]));
                float to = Lead - i * Gap;
                InkUi.Pin(dot.gameObject, 0f, 0f, to, Road - DotSheet.FootMargin * 2f * DotScale, DotSheet.CellWidth * 2f * DotScale, DotSheet.CellHeight * 2f * DotScale, 0.5f, 0f);
                walkers.Add(new Walker { Look = looks[i], Body = dot, X = i == looks.Count - 1 ? Edge - 260f : to, To = to });
            }
        }

        private void Step(Walker who, float shift)
        {
            bool late = who.To - who.X > 4f;
            Texture2D run = late ? DotSheet.Run(who.Look) : null, stroll = DotSheet.Stroll(who.Look);
            float beat = Mathf.Repeat(clock / (late ? DotActor.RunSeconds : DotActor.WalkSeconds), 1f);
            if (run != null) { who.Body.texture = run; who.Body.uvRect = DotSheet.RunUv(run, DotMotion.Walk, (int)(beat * DotSheet.LifeFrames)); }
            else if (stroll != null) { who.Body.texture = stroll; who.Body.uvRect = DotSheet.StrollUv(stroll, (int)(beat * DotSheet.LifeFrames)); }
            else
            {
                Texture2D sheet = DotSheet.Load(who.Look);
                who.Body.texture = sheet;
                who.Body.uvRect = DotSheet.CellUv(sheet, DotMotion.Walk, (int)(beat * DotSheet.FramesOf(DotMotion.Walk)));
            }
            RectTransform at = who.Body.rectTransform;
            at.anchoredPosition = new Vector2(who.X + shift, at.anchoredPosition.y);
        }

        // ─────────────── 흐름 ───────────────

        /// <summary>끝까지 멎지 않는 것들 — 빗금과 돌이 흐르고, 흉상이 느리게 떠밀리고, 일행이 걷는다.</summary>
        private void Flow()
        {
            clock += Tick.Step;
            for (int i = 0; i < streaks.Length; i++) streaks[i].anchoredPosition = new Vector2(1900f - Mathf.Repeat(clock * (260f + i * 47f) + i * 311f, 2500f), streaks[i].anchoredPosition.y);
            for (int i = 0; i < stones.Length; i++) stones[i].anchoredPosition = new Vector2(1700f - Mathf.Repeat(clock * 210f + i * 73f, 1010f), stones[i].anchoredPosition.y);
            if (entered < 0f) return;
            float t = clock - entered, slide = Mathf.Clamp01(t / 0.42f), ease = 1f - Mathf.Pow(1f - slide, 4f), drift = Mathf.Min(t, 12f) * 3.2f;
            float x = Mathf.LerpUnclamped(-560f, BustX, ease) + drift;
            body.rectTransform.anchoredPosition = new Vector2(x, -30f);
            echo.rectTransform.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-900f, BustX - 34f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.6f), 4f)) + drift * 0.4f, -18f);
            foreach (Walker who in walkers)
            {
                if (t > 1.0f) who.X = Mathf.MoveTowards(who.X, who.To, 430f * Tick.Step);
                Step(who, 0f);
            }
        }

        private bool Skip() => clicked || Press.Go();

        private IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Tick.Step) { Flow(); yield return null; }
        }

        /// <summary>벤 조각이 잇달아 지나간다. <paramref name="from"/> 에서 <paramref name="to"/> 로.</summary>
        private IEnumerator Sweep(float from, float to, float seconds, bool covers)
        {
            const float Lag = 0.055f;
            for (float t = 0f; t < seconds + Lag * bands.Length; t += Tick.Step)
            {
                Flow();
                for (int i = 0; i < bands.Length; i++)
                {
                    float share = Mathf.Clamp01((t - Lag * (covers ? i : bands.Length - 1 - i)) / seconds);
                    bands[i].anchoredPosition = new Vector2(Mathf.Lerp(from, to, share * share * (3f - 2f * share)), 0f);
                }
                yield return null;
            }
            foreach (RectTransform band in bands) band.anchoredPosition = new Vector2(to, 0f);
        }

        private IEnumerator Slip(RectTransform what, CanvasGroup fade, float from)
        {
            float home = what.anchoredPosition.x;
            for (float t = 0f; t < 0.28f; t += Tick.Step)
            {
                Flow();
                float share = t / 0.28f, ease = 1f - Mathf.Pow(1f - share, 3f);
                what.anchoredPosition = new Vector2(Mathf.Lerp(home + from, home, ease), what.anchoredPosition.y);
                fade.alpha = Mathf.Clamp01(share * 2f);
                yield return null;
            }
            what.anchoredPosition = new Vector2(home, what.anchoredPosition.y);
            fade.alpha = 1f;
        }

        public IEnumerator Run()
        {
            Sound.Play("swish_heavy", 0.9f);
            yield return Sweep(3600f, 800f, 0.3f, true);
            inside.alpha = 1f;
            Sound.Play("surge", 0.7f);
            entered = clock;
            yield return Sweep(800f, -2200f, 0.34f, false);
            yield return Slip(badge, badgeFade, 160f);
            Sound.Play("finisher", 0.75f);
            float size = Mathf.Min(190f, (Wide - 60f) / (0.86f * mate.Name.Replace(" ", "").Length));
            BrushWord name = BrushWord.Write(inside.transform, mate.Name, size, InkUi.Paper, school, 0.09f, 1.5f);
            InkUi.Pin(name.gameObject, 0f, 1f, Edge + Wide * 0.46f, -266, 10, 10);
            yield return Wait(name.Seconds + 0.25f);
            Sound.Play("page", 0.8f);
            yield return Slip(note, noteFade, 220f);
            yield return Slip(skill, skillFade, 120f);

            string after = mate.IsPicked(App.State) ? "함께 걷는 중" : "자리가 비면 합류 · 동료 화면";
            Shard foot = InkUi.Panel(inside.transform, "Hint", 1f, Cut.Name);
            Text hint = InkUi.Label(foot.transform, "Text", after, 25, InkUi.Black, TextAnchor.MiddleCenter, true);
            InkUi.Place(hint.gameObject, 0, 0, 1, 1);
            InkUi.Pin(foot.gameObject, 1f, 0f, -44, 44, hint.preferredWidth + 80f, 48, 1f, 0.5f);

            clicked = false;
            Press.Go();
            for (float t = 0f; t < 0.5f; t += Tick.Step) { Flow(); yield return null; }
            clicked = false;
            while (!Skip()) { Flow(); yield return null; }

            Sound.Play("swish", 0.8f);
            yield return Sweep(3600f, 800f, 0.24f, true);
            inside.alpha = 0f;
            inside.blocksRaycasts = false;
            yield return Sweep(800f, -2200f, 0.3f, false);
        }
    }
}
