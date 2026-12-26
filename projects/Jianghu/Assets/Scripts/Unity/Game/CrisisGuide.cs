using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 처음 맞는 살초의 안내. 눈앞의 그 초식을 놓고 읽는 길 둘을 보인다 — 글자의 뜻을 알 때와, 몰라서 기색을 적은 문장으로 짐작할 때.
    /// 답은 <see cref="CrisisRule"/> 에서 읽는다.
    /// </summary>
    internal sealed class CrisisGuide : GameScreen
    {
        private const string Seen = "도움말:살초";
        private const float Wide = 1360f, Tall = 800f, Half = 610f;
        private bool done;

        private CrisisGuide(GameApp app, MartialArt art) : base(app, "Guide")
        {
            Image dim = InkUi.Fill(Root, "Dim", new Color(0.02f, 0.02f, 0.025f, 0.86f), true);
            InkUi.Place(dim.gameObject, 0, 0, 1, 1);
            Transform card = InkUi.Panel(Root, "Card", 0.95f, Cut.Slab).transform;
            InkUi.Pin(card.gameObject, 0.5f, 0.5f, 0, 0, Wide, Tall);
            Put(card, "살초 읽는 법", 56, -24, 400, 56, 40, InkUi.Gold);
            Put(card, "적의 큰 기술. 이름이나 기색을 읽고 대응 선택", 330, -28, 900, 50, 25, InkUi.Paper);

            Morpheme form = CrisisRule.FormOf(art);
            CrisisAnswer best = CrisisRule.BestAnswer(art).Value;

            // ── 뜻을 알 때 ──
            Transform know = Leaf(card, 56f, InkUi.Gold, "글자의 뜻을 알 때");
            (Image mark, float from) = Scene(know, art, form);
            Explain(know, InkUi.Gold, "금빛 글자의 뜻은 「" + form.Meaning + "」", CrisisRule.WhyOf(art));
            Answer(know, best, "정답");

            // ── 뜻을 모를 때 ──
            Transform guess = Leaf(card, Wide - 56f - Half, InkUi.Sky, "글자의 뜻을 모를 때");
            Scene(guess, art, null);
            Explain(guess, InkUi.Sky, "모르는 글자는 회색. 푸른 칸의 문장에서 짐작", Hunch(best));
            Answer(guess, best, "짐작");

            // ── 답 셋 ──
            var answers = new[] { CrisisAnswer.Block, CrisisAnswer.Dodge, CrisisAnswer.Clash };
            string[] needs = { "내공 필요", "경공 필요", "초식 필요" };
            for (int i = 0; i < answers.Length; i++)
            {
                Transform cell = InkUi.Fill(card, "Cell" + i, new Color(1f, 1f, 1f, answers[i] == best ? 0.10f : 0.035f)).transform;
                InkUi.Pin(cell.gameObject, 0f, 0f, 56 + i * 420, 118, 408, 128, 0f, 0f);
                RawImage icon = InkUi.Icon(cell, GlyphOf(answers[i]));
                InkUi.Pin(icon.gameObject, 0f, 0.5f, 14, 0, 88, 88, 0f, 0.5f);
                Put(cell, NameOf(answers[i]), 116, -14, 100, 50, 32, answers[i] == best ? InkUi.Gold : InkUi.Paper);
                Put(cell, needs[i], 220, -18, 170, 44, 22, InkUi.Faint, TextAnchor.MiddleRight);
                float at = 116f;
                foreach (string kind in CrisisRule.StrongForms(answers[i]))
                {
                    // 위의 보기에서 읽은 뜻이 이 답의 어느 말인지 금빛 점선으로 잇는다(2026-12-26 사용자).
                    bool same = answers[i] == best && kind == form.Meaning;
                    float left = at;
                    at = InkUi.Chip(cell, kind, at, 18f, same ? InkUi.Gold : InkUi.Jade, 36f);
                    if (!same) continue;
                    const float gutter = 64f, seam = -548f, chip = -(Tall - 118f - 36f);
                    float x = 56f + i * 420f + left, turn = x - 9f;
                    DottedTrail.Draw(card, InkUi.Gold, new Vector2(56f + from, -231f), new Vector2(gutter, -231f), new Vector2(gutter, seam), new Vector2(turn, seam), new Vector2(turn, chip), new Vector2(x, chip))
                        .Glint(mark, 0.14f, 0.55f, false).Glint(cell.Find("Chip " + kind).GetComponent<Image>(), 0.22f, 0.75f, true);
                }
            }
            Put(card, "한 번 겪은 글자는 다음부터 금빛으로 뜻 표시 · 제한 시간 " + CrisisPanel.Limit.ToString("0") + "초", 56, -(Tall - 92f), 900, 62, 24, InkUi.Faint);
            Button go = InkUi.Button(card, "CloseGuide", "확인", 26, () => done = true, true);
            InkUi.Pin(go.gameObject, 1f, 0f, -52, 30, 240, 62, 1f, 0f);
        }

        private static Transform Leaf(Transform card, float x, Color tone, string title)
        {
            Transform leaf = InkUi.Fill(card, "Leaf", new Color(0f, 0f, 0f, 0.4f)).transform;
            InkUi.Pin(leaf.gameObject, 0f, 1f, x, -96, Half, 446, 0f, 1f);
            Image edge = InkUi.Fill(leaf, "Edge", tone);
            InkUi.Pin(edge.gameObject, 0f, 1f, 0, 0, Half, 4, 0f, 1f);
            Put(leaf, title, 24, -14, Half - 48, 42, 28, tone);
            return leaf;
        }

        /// <summary>
        /// 싸움에서 살초가 뜨는 모양 그대로다(<see cref="CrisisPanel"/>). 붓글씨 이름, 한자, 기색 문장.
        /// 두 쪽의 다른 점은 아는 글자가 있느냐뿐이고, 볼 자리에만 빛깔을 깐다.
        /// </summary>
        /// <returns>아는 글자에 깐 빛깔과 그 왼쪽 끝(잎의 왼쪽에서 잰 x).</returns>
        private static (Image Mark, float Left) Scene(Transform leaf, MartialArt art, Morpheme known)
        {
            const float size = 104f, step = size * 0.86f;
            Image night = InkUi.Fill(leaf, "Scene", new Color(0.10f, 0.13f, 0.20f, 1f));
            InkUi.Pin(night.gameObject, 0.5f, 1f, 0, -60, Half - 32, 214, 0.5f, 1f);
            night.gameObject.AddComponent<RectMask2D>();
            float mid = (art.Name.Length - 1) * 0.5f;
            IReadOnlyList<Morpheme> letters = MartialArtFactory.Decompose(art).Body;

            BrushWord name = BrushWord.Write(night.transform, art.Name, size, InkUi.Paper, new Color(0.9f, 0.16f, 0.12f), 0f, 1.5f);
            InkUi.Pin(name.gameObject, 0.5f, 1f, 0, -58, art.Name.Length * step, size);
            Image mark = InkUi.Fill(night.transform, "Mark", known != null ? new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, 0.13f) : new Color(InkUi.Sky.r, InkUi.Sky.g, InkUi.Sky.b, 0.42f));
            if (known == null) InkUi.Pin(mark.gameObject, 0.5f, 0f, 0, 6, Half - 48, 62, 0.5f, 0f);
            foreach (Morpheme letter in letters)
            {
                int at = art.Name.IndexOf(letter.Korean);
                if (at < 0) continue;
                bool key = letter == known;
                if (key)
                {
                    name.Tint(at, InkUi.Gold);
                    InkUi.Pin(mark.gameObject, 0.5f, 1f, (at - mid) * step, -6, step + 8f, 138, 0.5f, 1f);
                }
                Text small = InkUi.Label(night.transform, "Hanja", letter.Hanja + (key ? " " + letter.Meaning : ""), 23, key ? InkUi.Gold : InkUi.Faint, TextAnchor.MiddleCenter, true).Outlined();
                InkUi.Pin(small.gameObject, 0.5f, 1f, (at - mid) * step, -110, 140, 34, 0.5f, 1f);
            }
            Text tell = InkUi.Label(night.transform, "Tell", CrisisRule.TellOf(art), 25, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Pin(tell.gameObject, 0.5f, 0f, 0, 6, Half - 60, 62, 0.5f, 0f);
            return (mark, Half * 0.5f + (known == null ? 0f : art.Name.IndexOf(known.Korean) - mid) * step - (step + 8f) * 0.5f);
        }

        /// <summary>보기를 풀어 주는 글. 게임의 말과 헷갈리지 않도록 상자 밖에 명조로 쓰고 낙관을 단다.</summary>
        private static void Explain(Transform leaf, Color tone, string look, string why)
        {
            Image seal = InkUi.Fill(leaf, "Seal", InkUi.Crimson);
            InkUi.Pin(seal.gameObject, 0f, 1f, 24, -286, 50, 62, 0f, 1f);
            Text word = InkUi.Label(seal.transform, "Word", "풀이", 21, InkUi.Paper, TextAnchor.MiddleCenter);
            word.font = InkUi.Serif;
            InkUi.Place(word.gameObject, 0, 0, 1, 1);
            Put(leaf, look, 90, -282, Half - 106, 36, 24, tone).font = InkUi.Serif;
            Put(leaf, why, 90, -316, Half - 106, 36, 24, InkUi.Paper).font = InkUi.Serif;
        }

        /// <summary>읽은 끝에 고를 답.</summary>
        private static void Answer(Transform leaf, CrisisAnswer best, string how)
        {
            Transform slab = InkUi.Fill(leaf, "Answer", new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, 0.16f)).transform;
            InkUi.Pin(slab.gameObject, 0.5f, 0f, 0, 8, 320, 80, 0.5f, 0f);
            Put(slab, how, 22, -20, 80, 40, 23, InkUi.Faint);
            RawImage icon = InkUi.Icon(slab, GlyphOf(best));
            InkUi.Pin(icon.gameObject, 0f, 0.5f, 98, 0, 70, 70, 0f, 0.5f);
            Put(slab, NameOf(best), 196, -10, 110, 60, 40, InkUi.Gold);
        }

        private static string Hunch(CrisisAnswer best) =>
            best == CrisisAnswer.Dodge ? "힘이 실려 정면으로 오니 비키면 된다는 짐작" : best == CrisisAnswer.Block ? "비킬 틈이 없으니 막아야 한다는 짐작" : "끝까지 보면 말려드니 먼저 끊어야 한다는 짐작";

        private static string NameOf(CrisisAnswer answer) => answer == CrisisAnswer.Block ? "방어" : answer == CrisisAnswer.Dodge ? "회피" : "반격";
        private static Glyph GlyphOf(CrisisAnswer answer) => answer == CrisisAnswer.Block ? Glyph.Guard : answer == CrisisAnswer.Dodge ? Glyph.Dodge : Glyph.Parry;

        private static Text Put(Transform parent, string words, float x, float y, float w, float h, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, float pivot = 0f)
        {
            Text text = InkUi.Label(parent, "Line", words, size, color, anchor, true);
            InkUi.Pin(text.gameObject, 0f, 1f, x, y, w, h, pivot, 1f);
            return text;
        }

        /// <summary>이름에서 읽을 글자가 없는 초식이면 읽히는 다른 초식으로 보여 준다.</summary>
        private static MartialArt Readable(MartialArt art)
        {
            if (art.Secret == null && CrisisRule.FormOf(art) != null) return art;
            foreach (MartialArt each in MartialArtCatalog.All) if (each.Kind == ArtKind.Attack && each.Secret == null && CrisisRule.FormOf(each) != null) return each;
            return null;
        }

        public static IEnumerator Once(GameApp app, MartialArt art)
        {
            art = Readable(art);
            if (art == null || app.State.MarkOf(Seen) > 0) yield break;
            app.State.SetMark(Seen, 1);
            var card = new CrisisGuide(app, art);
            float pace = Time.timeScale;
            Time.timeScale = 0f;
            yield return null;
            while (!card.done && !card.Dismissed() && !Press.Go()) yield return null;
            Time.timeScale = pace;
            card.Close();
            yield return null;
        }
    }
}
