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
            Letters(know, art, form);
            Put(know, CrisisRule.WhyOf(art), 24, -212, Half - 48, 66, 26, InkUi.Paper, TextAnchor.MiddleCenter);
            Answer(know, best, "정답");

            // ── 뜻을 모를 때 ──
            Transform guess = Leaf(card, Wide - 56f - Half, InkUi.Sky, "글자의 뜻을 모를 때");
            Letters(guess, art, null);          // 같은 초식을 나란히 놓는다. 다른 것은 뜻이 안 보인다는 것뿐이다
            Put(guess, "회색은 모르는 글자. 아래 문장의 뜻을 잘 볼 것", 24, -198, Half - 48, 34, 23, InkUi.Sky, TextAnchor.MiddleCenter);
            Image quote = InkUi.Fill(guess, "Quote", new Color(InkUi.Sky.r, InkUi.Sky.g, InkUi.Sky.b, 0.24f));
            InkUi.Pin(quote.gameObject, 0f, 1f, 24, -234, Half - 48, 50, 0f, 1f);
            Text tell = InkUi.Label(quote.transform, "Tell", CrisisRule.TellOf(art), 27, InkUi.Paper, TextAnchor.MiddleCenter, true);
            InkUi.Place(tell.gameObject, 0, 0, 1, 1, 12, 2, 12, 2);
            Put(guess, Hunch(best), 24, -286, Half - 48, 34, 23, InkUi.Faint, TextAnchor.MiddleCenter);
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
                foreach (string kind in CrisisRule.StrongForms(answers[i])) at = InkUi.Chip(cell, kind, at, 18f, InkUi.Jade, 36f);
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

        /// <summary>초식의 이름을 한 글자씩 놓고 그 아래에 한자를 단다. 아는 글자만 금빛으로 뜻까지 밝히고, 모르면 모두 회색이다.</summary>
        private static void Letters(Transform leaf, MartialArt art, Morpheme known)
        {
            IReadOnlyList<Morpheme> letters = MartialArtFactory.Decompose(art).Body;
            float step = Mathf.Min(120f, 520f / art.Name.Length), left = Half * 0.5f - (art.Name.Length - 1) * step * 0.5f;
            for (int i = 0; i < art.Name.Length; i++)
            {
                Morpheme letter = null;
                foreach (Morpheme each in letters) if (art.Name.IndexOf(each.Korean) == i) letter = each;
                bool key = letter != null && letter == known;
                if (key)
                {
                    Image glow = InkUi.Fill(leaf, "Key", new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, 0.2f));
                    InkUi.Pin(glow.gameObject, 0f, 1f, left + i * step, -62, step - 6f, 134, 0.5f, 1f);
                }
                Text big = Put(leaf, art.Name[i].ToString(), left + i * step, -56, step, 92, 74, key ? InkUi.Gold : InkUi.Faint, TextAnchor.MiddleCenter, 0.5f);
                big.font = InkUi.Heavy;
                if (letter != null) Put(leaf, letter.Hanja + (key ? " " + letter.Meaning : ""), left + i * step, -148, 170, 44, 25, key ? InkUi.Gold : InkUi.Faint, TextAnchor.MiddleCenter, 0.5f);
            }
        }

        /// <summary>읽은 끝에 고를 답.</summary>
        private static void Answer(Transform leaf, CrisisAnswer best, string how)
        {
            Transform slab = InkUi.Fill(leaf, "Answer", new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, 0.16f)).transform;
            InkUi.Pin(slab.gameObject, 0.5f, 0f, 0, 22, 320, 100, 0.5f, 0f);
            Put(slab, how, 22, -30, 80, 40, 23, InkUi.Faint);
            RawImage icon = InkUi.Icon(slab, GlyphOf(best));
            InkUi.Pin(icon.gameObject, 0f, 0.5f, 98, 0, 84, 84, 0f, 0.5f);
            Put(slab, NameOf(best), 196, -20, 110, 60, 40, InkUi.Gold);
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
