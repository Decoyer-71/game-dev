using System.Collections;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 특성 하나를 얻는 순간. 벤 조각이 덮고, 그 사람이 들어서며 문양 · 이름 · 효과 · 풀이가 크게 찍힌다.
    /// 특성망의 마디가 아니어도(동료의 길 · 봉인 해제) 이름과 효과만 있으면 뜬다. 문양은 <c>Traits/이름</c> 이고, 없으면 연꽃이 대신한다.
    /// 앞의 장면은 <see cref="TraitTale"/> 이 맡는다. 여기서는 공개만 한다.
    /// </summary>
    internal sealed class TraitReveal : GameScreen
    {
        private const float Tall = 960f, BustX = 430f, Edge = 790f, Wide = 750f, Dot = 4f;

        /// <summary>이만큼(초) 두면 저절로 넘어간다. 여럿을 이을 때 하나하나 누르지 않아도 된다.</summary>
        private const float Linger = 9f;

        private readonly Trainee who;
        private readonly Trait trait;
        private readonly Color tint;
        private readonly RawImage body, echo, seal, halo, rays, dot;
        private readonly RectTransform[] bands = new RectTransform[4], streaks = new RectTransform[8];
        private readonly CanvasGroup inside;
        private readonly RectTransform badge, gain, about;
        private readonly CanvasGroup badgeFade, gainFade, aboutFade;
        private readonly Texture2D sheet;
        private bool clicked, hurry;
        private float clock, entered = -1f, stamped = -1f;

        /// <summary>물러나는 자판으로 닫았다. 남은 특성의 공개까지 모두 넘긴다.</summary>
        public bool Skipped { get; private set; }

        /// <summary>특성 하나를 공개한다. 막이 내려 있으면 걷고 시작하고, 걷힌 채 끝난다.</summary>
        public static IEnumerator Show(GameApp app, Trainee who, Trait trait)
        {
            var screen = new TraitReveal(app, who, trait);
            yield return screen.Run();
            screen.Close();
        }

        public TraitReveal(GameApp app, Trainee who, Trait trait) : base(app, "TraitReveal")
        {
            this.who = who;
            this.trait = trait;
            tint = who.Mate != null ? ArtLook.OfSchool(who.Mate.School) : HeroTone.Of(app.State.Background).Tint;
            Color light = Color.Lerp(tint, Color.white, 0.45f);
            GameObject whole = InkUi.Group(Root, "Inside");
            InkUi.Place(whole, 0, 0, 1, 1);
            inside = whole.AddComponent<CanvasGroup>();
            inside.alpha = 0f;
            Transform at = whole.transform;
            Image night = InkUi.Fill(at, "Night", new Color(0.03f, 0.027f, 0.03f), true);
            InkUi.Place(night.gameObject, 0, 0, 1, 1);
            var button = night.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => clicked = true);

            Slash(at, "Wash", Color.Lerp(tint, Color.black, 0.6f), 410f, 740f);
            Slash(at, "Slash", tint, 350f, 380f);
            Slash(at, "Edge", InkUi.Paper, 590f, 12f);
            for (int i = 0; i < streaks.Length; i++)
                streaks[i] = InkUi.Pin(Skew.On(InkUi.Fill(at, "Streak", new Color(light.r, light.g, light.b, 0.08f + 0.04f * (i % 3))), 1.4f).gameObject, 0f, 0f, 0, 120 + i * 104, 260 + i % 4 * 140, 3 + i % 3 * 3, 0f, 0.5f);

            Texture2D bust = DotSheet.LoadPortrait(who.Look) ?? DotSheet.LoadFace(who.Look);
            echo = Bust(at, "Echo", bust, Color.Lerp(tint, Color.black, 0.25f));
            body = Bust(at, "Body", bust, Color.white);

            // 문양 — 뒤에서 살이 돌고 빛이 숨 쉰다
            float middle = Edge + Wide * 0.5f;
            rays = InkUi.Picture(at, "Rays", Resources.Load<Texture2D>("Cutin/rays"));
            rays.color = Color.clear;
            InkUi.Pin(rays.gameObject, 0f, 1f, middle, -232, 620, 620, 0.5f, 0.5f);
            halo = InkUi.Picture(at, "Halo", MeditateScreen.Soft);
            halo.color = Color.clear;
            InkUi.Pin(halo.gameObject, 0f, 1f, middle, -232, 460, 460, 0.5f, 0.5f);
            seal = InkUi.Picture(at, "Seal", Resources.Load<Texture2D>("Traits/" + trait.Name) ?? Resources.Load<Texture2D>("Ui/bloom_lotus"));
            seal.color = new Color(1f, 1f, 1f, 0f);
            InkUi.Pin(seal.gameObject, 0f, 1f, middle, -232, 236, 236, 0.5f, 0.5f);

            Shard tag = InkUi.Panel(at, "Tag", 1f, Cut.Name);
            Text from = InkUi.Label(tag.transform, "Who", who.Name + "  ·  새 특성", 28, InkUi.Black, TextAnchor.MiddleCenter, true);
            InkUi.Place(from.gameObject, 0, 0, 1, 1);
            badge = InkUi.Pin(tag.gameObject, 0f, 1f, Edge, -52, from.preferredWidth + 90f, 50, 0f, 1f);
            badgeFade = Hidden(tag.gameObject);

            Shard paper = InkUi.Panel(at, "Gain", 1f, Cut.Paper);
            Text does = InkUi.Label(paper.transform, "Effect", trait.Effect, 34, InkUi.Black, TextAnchor.MiddleCenter, true);
            does.resizeTextForBestFit = true;
            does.resizeTextMinSize = 24;
            does.resizeTextMaxSize = 38;
            InkUi.Place(does.gameObject, 0, 0, 1, 1, 40, 10, 40, 10);
            gain = InkUi.Pin(paper.gameObject, 0f, 1f, Edge, -520, Wide, 104, 0f, 1f);
            gainFade = Hidden(paper.gameObject);

            Text told = InkUi.Label(at, "About", trait.About ?? "", 27, InkUi.Paper, TextAnchor.MiddleCenter);
            about = InkUi.Pin(told.gameObject, 0f, 1f, Edge, -640, Wide, 72, 0f, 1f);
            aboutFade = Hidden(told.gameObject);

            // 발밑에서는 그 사람이 직접 한 수를 보인다
            Image line = InkUi.Fill(at, "Line", InkUi.Paper);
            InkUi.Pin(line.gameObject, 0f, 0f, Edge - 60f, 52, 1200, 4, 0f, 0f);
            string look = who.Mate == null ? app.HeroLook : who.Look;
            sheet = DotSheet.Load(look);
            dot = InkUi.Picture(at, "Dot", sheet);
            dot.enabled = sheet != null;
            InkUi.Pin(dot.gameObject, 0f, 0f, middle, 52 - DotSheet.FootMargin * Dot * 0.5f, DotSheet.CellWidth * Dot * 0.5f, DotSheet.CellHeight * Dot * 0.5f, 0.5f, 0f);

            for (int i = 0; i < bands.Length; i++)
            {
                Color ink = i == 0 ? InkUi.Paper : i == 1 ? tint : i == 2 ? InkUi.Accent : new Color(0.03f, 0.027f, 0.03f);
                bands[i] = InkUi.Pin(Skew.On(InkUi.Fill(Root, "Band", ink), 0.42f).gameObject, 0f, 0.5f, 3600, 0, 2500, 1100, 0.5f, 0.5f);
            }
        }

        private static CanvasGroup Hidden(GameObject what)
        {
            var fade = what.AddComponent<CanvasGroup>();
            fade.alpha = 0f;
            return fade;
        }

        private static void Slash(Transform at, string name, Color ink, float x, float wide) =>
            InkUi.Pin(Skew.On(InkUi.Fill(at, name, ink), 0.35f).gameObject, 0f, 0.5f, x, 0, wide, 1300);

        private static RawImage Bust(Transform at, string name, Texture2D bust, Color tone)
        {
            RawImage made = InkUi.Picture(at, name, bust);
            made.color = tone;
            made.enabled = bust != null;
            InkUi.Pin(made.gameObject, 0f, 0f, -700, -30, bust == null ? Tall : Tall * bust.width / bust.height, Tall, 0.5f, 0f);
            return made;
        }

        // ─────────────── 흐름 ───────────────

        /// <summary>끝까지 멎지 않는 것들 — 빗금, 느리게 떠밀리는 흉상, 도는 살, 발밑의 한 수.</summary>
        private void Flow()
        {
            clock += Tick.Step;
            for (int i = 0; i < streaks.Length; i++) streaks[i].anchoredPosition = new Vector2(1900f - Mathf.Repeat(clock * (240f + i * 47f) + i * 311f, 2500f), streaks[i].anchoredPosition.y);
            if (entered < 0f) return;
            float t = clock - entered, ease = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.42f), 4f), drift = Mathf.Min(t, 12f) * 3f;
            body.rectTransform.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-560f, BustX, ease) + drift, -30f);
            echo.rectTransform.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-900f, BustX - 34f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.6f), 4f)) + drift * 0.4f, -18f);

            float struck = stamped < 0f ? -1f : clock - stamped;
            if (struck >= 0f)
            {
                // 문양은 크게 떨어져 제자리에 박힌 뒤로 숨 쉰다
                float drop = Mathf.Clamp01(struck / 0.2f), size = Mathf.Lerp(2.3f, 1f, drop * drop) + (drop < 1f ? 0f : 0.05f * Mathf.Exp(-(struck - 0.2f) * 7f) * Mathf.Cos((struck - 0.2f) * 26f) + 0.012f * Mathf.Sin(struck * 2.2f));
                seal.rectTransform.localScale = Vector3.one * size;
                seal.color = new Color(1f, 1f, 1f, Mathf.Clamp01(drop * 1.6f));
                float glow = drop < 1f ? 0f : 0.34f + 0.5f * Mathf.Exp(-(struck - 0.2f) * 3f) + 0.05f * Mathf.Sin(struck * 2.2f);
                Color light = Color.Lerp(tint, Color.white, 0.5f);
                halo.color = new Color(light.r, light.g, light.b, glow);
                rays.color = new Color(light.r, light.g, light.b, glow * 0.55f);
                rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, struck * 9f);
            }
            if (sheet == null) return;
            // 문양이 박히는 때에 맞춰 한 번 베고, 거두어 선다
            float blow = struck - 0.05f;
            const float Span = 0.5f;
            bool cutting = blow >= 0f && blow < Span;
            DotMotion motion = cutting ? DotMotion.Slash : struck > 1.4f || struck < 0f ? DotMotion.Stand : DotMotion.Guard;
            if (!DotSheet.Has(sheet, motion)) motion = DotMotion.Guard;
            int frames = DotSheet.FramesOf(motion);
            int frame = cutting ? Mathf.Min(frames - 1, (int)(blow / Span * frames)) : (int)(clock * 5f) % frames;
            dot.uvRect = DotSheet.CellUv(sheet, motion, frame);
        }

        /// <summary>[Space] 와 마우스는 하나를 앞당기고, 물러나는 자판은 모두 넘긴다.</summary>
        private bool Pushed()
        {
            if (Press.Back()) Skipped = hurry = true;
            if (clicked || Press.Go()) hurry = true;
            clicked = false;
            return hurry;
        }

        private IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds && !Pushed(); t += Tick.Step) { Flow(); yield return null; }
        }

        private IEnumerator Sweep(float from, float to, float seconds, bool covers)
        {
            const float Lag = 0.05f;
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
            for (float t = 0f; t < 0.26f && !Pushed(); t += Tick.Step)
            {
                Flow();
                float share = t / 0.26f;
                what.anchoredPosition = new Vector2(Mathf.Lerp(home + from, home, 1f - Mathf.Pow(1f - share, 3f)), what.anchoredPosition.y);
                fade.alpha = Mathf.Clamp01(share * 2f);
                yield return null;
            }
            what.anchoredPosition = new Vector2(home, what.anchoredPosition.y);
            fade.alpha = 1f;
        }

        public IEnumerator Run()
        {
            ToastLine toasts = Object.FindFirstObjectByType<ToastLine>();
            if (toasts != null) toasts.Hush(true);              // 알림은 이름표를 가리므로 공개가 끝난 뒤에 이어서 보인다
            Sound.Play("swish_heavy", 0.9f);
            if (App.Dark)
            {
                foreach (RectTransform band in bands) band.anchoredPosition = new Vector2(800f, 0f);        // 막 뒤에서 이미 덮고 있다
                yield return App.Uncover(0.12f);
            }
            else yield return Sweep(3600f, 800f, 0.26f, true);
            inside.alpha = 1f;
            Sound.Play("surge", 0.7f);
            entered = clock;
            yield return Sweep(800f, -2200f, 0.32f, false);
            yield return Slip(badge, badgeFade, 160f);
            stamped = clock;
            yield return Wait(0.2f);
            Sound.Play("finisher", 0.75f);
            float size = Mathf.Min(150f, (Wide - 40f) / (0.86f * trait.Name.Length));
            BrushWord name = BrushWord.Write(inside.transform, trait.Name, size, InkUi.Paper, tint, 0.07f, 1.4f);
            InkUi.Pin(name.gameObject, 0f, 1f, Edge + Wide * 0.5f, -436, 10, 10);
            yield return Wait(name.Seconds + 0.2f);
            Sound.Play("page", 0.8f);
            yield return Slip(gain, gainFade, 200f);
            yield return Slip(about, aboutFade, 90f);

            if (!Skipped)
            {
                hurry = false;                                       // 앞당긴 누름이 닫는 누름까지 되지 않게
                for (float t = 0f; t < 0.35f; t += Tick.Step) { Flow(); yield return null; }
                Pushed();
                hurry = Skipped;
                yield return Wait(Linger);
            }
            Sound.Play("swish", 0.8f);
            yield return Sweep(3600f, 800f, 0.22f, true);
            inside.alpha = 0f;
            inside.blocksRaycasts = false;
            Uncovering?.Invoke();
            yield return Sweep(800f, -2200f, 0.28f, false);
            if (toasts != null) toasts.Hush(false);
        }

        /// <summary>조각이 화면을 다 덮은 순간. 뒤의 화면을 바꿔 둘 때다.</summary>
        public System.Action Uncovering { get; set; }
    }
}
