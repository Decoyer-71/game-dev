using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 새 차림을 입는 순간. 옛 모습이 먹에 삼켜지고 그 먹이 터지며 새 모습이 선다.
    /// 이 일로 봉인이 풀렸으면 짐이던 특성이 깨지고 새 특성이 그 자리에 선다.
    /// </summary>
    internal sealed class OutfitScreen : GameScreen
    {
        /// <summary>옛 모습을 보이는 시간, 먹이 덮는 시간, 새 모습이 다 서는 시간(초).</summary>
        private const float Hold = 0.7f, Swallow = 0.45f, Rise = 0.8f;
        private const float Tall = 900f;
        /// <summary>글이 서는 자리의 왼쪽 끝과 폭(기준 화면 1600).</summary>
        private const float Edge = 910f, Wide = 630f;

        private readonly Outfit outfit;
        private readonly Texture2D before, after;
        private readonly RawImage body, shadow, ink;
        private readonly Image flash;
        private readonly Text about, hint;
        private readonly CanvasGroup words;
        private readonly Trait burden, freed;
        private bool clicked;

        public OutfitScreen(GameApp app, Outfit outfit, string was) : base(app, "Outfit")
        {
            this.outfit = outfit;
            before = DotSheet.LoadPortrait(was);
            after = DotSheet.LoadPortrait(outfit.Look);
            Image night = InkUi.Fill(Root, "Night", new Color(0.025f, 0.023f, 0.022f, 1f), true);
            InkUi.Place(night.gameObject, 0, 0, 1, 1);
            var button = night.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => clicked = true);
            Image slash = Skew.On(InkUi.Fill(Root, "Slash", new Color(InkUi.Accent.r, InkUi.Accent.g, InkUi.Accent.b, 0.55f)), 0.35f);
            InkUi.Pin(slash.gameObject, 0f, 0.5f, 520, 0, 560, 1300);

            shadow = Bust("Shadow", before, new Color(0f, 0f, 0f, 0.6f), 18f);
            body = Bust("Body", before, Color.white, 0f);
            ink = InkUi.Picture(Root, "Ink", Resources.Load<Texture2D>("Ui/brush_burst"));
            ink.color = new Color(0.03f, 0.028f, 0.03f, 1f);
            ink.enabled = false;
            InkUi.Pin(ink.gameObject, 0f, 0f, 520, 420, 1500, 1500);
            flash = InkUi.Fill(Root, "Flash", Color.clear);
            InkUi.Place(flash.gameObject, 0, 0, 1, 1);

            GameObject side = InkUi.Group(Root, "Words");
            words = side.AddComponent<CanvasGroup>();
            words.blocksRaycasts = false;
            words.alpha = 0f;
            about = InkUi.Label(side.transform, "About", outfit.About, 32, InkUi.Paper, TextAnchor.UpperLeft);
            InkUi.Pin(about.gameObject, 0f, 0.5f, Edge, 10, Wide, 130, 0f, 1f);
            hint = InkUi.Label(side.transform, "Hint", "차림 변경 · 인물 화면", 21, InkUi.Faint, TextAnchor.LowerRight);
            InkUi.Pin(hint.gameObject, 1f, 0f, -60, 40, 500, 34, 1f, 0f);

            Growth growth = app.State.Growth;
            if (!outfit.Frees(growth)) return;
            foreach (Trait each in growth.Traits) if (each.Burden) burden = each;
            IReadOnlyList<Trait> now = growth.TraitsIn(app.State);
            freed = now[now.Count - 1];
        }

        private RawImage Bust(string name, Texture2D bust, Color tint, float aside)
        {
            RawImage made = InkUi.Picture(Root, name, bust);
            made.color = tint;
            made.enabled = bust != null;
            InkUi.Pin(made.gameObject, 0f, 0f, 520 + aside, 0, bust == null ? Tall : Tall * bust.width / bust.height, Tall, 0.5f, 0f);
            return made;
        }

        private bool Skip() => clicked || Press.Go();

        public IEnumerator Run()
        {
            clicked = false;
            for (float t = 0f; t < Hold && !Skip(); t += Tick.Step) yield return null;

            // 먹이 발밑에서 올라와 옛 옷을 삼킨다
            Sound.Play("surge", 0.8f);
            for (float t = 0f; t < Swallow; t += Tick.Step)
            {
                float dark = 1f - t / Swallow;
                body.color = new Color(dark, dark, dark, 1f);
                yield return null;
            }
            Wear(body);
            Wear(shadow);
            Sound.Play("finisher", 0.8f);
            BrushWord name = BrushWord.Write(Root, outfit.Name, Mathf.Min(150f, (Wide - 40f) / (0.86f * outfit.Name.Length)), InkUi.Paper, InkUi.Accent, 0.06f, 1.5f);
            InkUi.Pin(name.gameObject, 0f, 0.5f, Edge + Wide * 0.5f, 130, 10, 10);
            for (float t = 0f; t < Rise; t += Tick.Step)
            {
                float share = t / Rise, ease = 1f - Mathf.Pow(1f - share, 3f);
                body.color = Color.Lerp(Color.black, Color.white, Mathf.Clamp01(share * 2.2f));
                body.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.09f, 1f, ease);
                flash.color = new Color(1f, 0.97f, 0.9f, Mathf.Max(0f, 0.75f - share * 3f));
                ink.enabled = share < 0.75f;
                int frame = Mathf.Min(5, (int)(share / 0.75f * 6f));
                ink.uvRect = new Rect(frame % 3 / 3f, (1 - frame / 3) / 2f, 1f / 3f, 0.5f);
                words.alpha = Mathf.Clamp01(share * 2f - 1f);
                yield return null;
            }
            body.color = Color.white;
            body.rectTransform.localScale = Vector3.one;
            flash.color = Color.clear;
            ink.enabled = false;
            words.alpha = 1f;
            if (freed != null) yield return Unseal();

            clicked = false;
            yield return null;
            while (!Skip()) yield return null;
        }

        private void Wear(RawImage picture)
        {
            if (after == null) return;
            picture.texture = after;
            picture.enabled = true;
            picture.rectTransform.sizeDelta = new Vector2(Tall * after.width / after.height, Tall);
        }

        /// <summary>핏빛 특성이 떨다가 깨지고, 그 자리에 금빛 특성이 선다.</summary>
        private IEnumerator Unseal()
        {
            Transform old = CardOf(burden);
            clicked = false;
            for (float t = 0f; t < 1.1f && !Skip(); t += Tick.Step)
            {
                float shake = t < 0.5f ? 0f : (t - 0.5f) * 14f;
                old.localPosition += new Vector3(Mathf.Sin(t * 95f) * shake, 0f, 0f);
                yield return null;
            }
            Object.Destroy(old.gameObject);
            Sound.Play("mirage", 0.9f);
            Transform now = CardOf(freed);
            for (float t = 0f; t < 0.5f; t += Tick.Step)
            {
                float share = t / 0.5f;
                now.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, 1f - Mathf.Pow(1f - share, 3f));
                flash.color = new Color(1f, 0.9f, 0.7f, Mathf.Max(0f, 0.6f - share * 1.4f));
                yield return null;
            }
            now.localScale = Vector3.one;
            flash.color = Color.clear;
        }

        private Transform CardOf(Trait trait)
        {
            Transform box = InkUi.Pin(InkUi.Group(Root, "Card"), 0f, 0.5f, Edge, -150, Wide, 122, 0f, 1f);
            GrowthView.Traits(box, new[] { trait }, 1260f);
            return box;
        }
    }
}
