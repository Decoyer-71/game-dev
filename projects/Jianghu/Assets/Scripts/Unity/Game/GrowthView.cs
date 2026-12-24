using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>종이 위에 긋는 가로 막대. 지금의 몫과, 더 늘어날(또는 갇혀 있는) 몫을 한 줄에 보인다.</summary>
    internal static class Stripe
    {
        public static Image Draw(Transform parent, string name, float x, float y, float width, float height, float now, float then, Color ink, Color more)
        {
            Image track = Skew.On(InkUi.Fill(parent, name, new Color(0.16f, 0.13f, 0.11f, 0.18f)));
            InkUi.Pin(track.gameObject, 0f, 1f, x, y, width, height, 0f, 1f);
            if (then > now) InkUi.Place(Skew.On(InkUi.Fill(track.transform, "Then", more)).gameObject, 0, 0, Mathf.Clamp01(then), 1);
            Image fill = Skew.On(InkUi.Fill(track.transform, "Now", ink));
            InkUi.Place(fill.gameObject, 0, 0, Mathf.Clamp01(now), 1);
            return track;
        }
    }

    /// <summary>타고난 단전 셋과 특성. 주인공을 고를 때와 인물 화면이 함께 쓴다.</summary>
    internal static class GrowthView
    {
        public static readonly Dantian[] All = { Dantian.Upper, Dantian.Middle, Dantian.Lower };

        /// <summary>단전에 마우스를 올리면 뜨는 말.</summary>
        public static string MeaningOf(Dantian which) =>
            which == Dantian.Upper ? "무공을 이해하는 힘. 수련과 전수의 심득 절약, 실전 성취" : which == Dantian.Middle ? "기를 돌리는 심장. 공격, 기백만큼 기세가 빨리 참" : "내공을 담는 그릇. 체력과 방어, 최대 기력";

        public static Glyph GlyphOf(Dantian which) => which == Dantian.Upper ? Glyph.Upper : which == Dantian.Middle ? Glyph.Middle : Glyph.Lower;

        public static Color ColorOf(Dantian which) =>
            which == Dantian.Upper ? new Color(0.24f, 0.34f, 0.60f) : which == Dantian.Middle ? new Color(0.68f, 0.24f, 0.16f) : new Color(0.62f, 0.44f, 0.10f);

        /// <summary>자라는 빠르기 셋을 한 줄에, 그 아래에 특성을 한 장씩 놓는다.</summary>
        public static void Draw(Transform parent, Growth growth, float width)
        {
            float each = width / All.Length;
            for (int i = 0; i < All.Length; i++)
            {
                RawImage icon = InkUi.Icon(parent, GlyphOf(All[i]));
                InkUi.Pin(icon.gameObject, 0f, 1f, i * each - 4, 4, 44, 44, 0f, 1f);
                Text name = InkUi.Label(parent, "Name", Growth.Names[(int)All[i]], 19, InkUi.Ash, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, i * each + 42, 2, 90, 24, 0f, 1f);
                Stripe.Draw(parent, "Rate", i * each + 42, -26, each - 54, 10, growth.RateOf(All[i]) / 200f, 0f, ColorOf(All[i]), Color.clear);
            }
            for (int i = 0; i < growth.Traits.Count; i++) Card(parent, growth.Traits[i], 0f, -56f - i * 66f, width, 60f);
        }

        /// <summary>특성을 두 줄로 늘어놓는다. 오른쪽 줄은 반 걸음 내려 앉힌다.</summary>
        public static void Traits(Transform parent, System.Collections.Generic.IReadOnlyList<Trait> traits, float width)
        {
            const float gap = 20f, tall = 122f;
            float wide = (width - gap) * 0.5f;
            for (int i = 0; i < traits.Count; i++) Card(parent, traits[i], i % 2 * (wide + gap), -(i / 2) * (tall + 12f) - i % 2 * 12f, wide, tall);
        }

        /// <summary>특성 하나 — 먹 조각 위에 문양, 이름, 하는 일. 자리가 넉넉하면 풀이까지. 짐이 되는 것은 핏빛이다.</summary>
        private static void Card(Transform parent, Trait trait, float x, float y, float width, float tall)
        {
            bool roomy = tall > 100f;
            Color ink = trait.Burden ? new Color(0.94f, 0.42f, 0.34f) : InkUi.Gold;
            Shard card = InkUi.Panel(parent, "Trait " + trait.Name, 1f, Cut.Slab);
            InkUi.Pin(card.gameObject, 0f, 1f, x, y, width, tall, 0f, 1f);
            Image edge = Skew.On(InkUi.Fill(card.transform, "Edge", ink), 0.1f);
            InkUi.Pin(edge.gameObject, 0f, 0.5f, 7, 0, roomy ? 6 : 4, tall - 26f, 0f, 0.5f);

            float mark = roomy ? 104f : 58f, left = mark + (roomy ? 30f : 24f);
            Texture2D picture = Resources.Load<Texture2D>("Traits/" + trait.Name);
            if (picture != null)
            {
                RawImage seal = InkUi.Picture(card.transform, "Seal", picture);
                InkUi.Pin(seal.gameObject, 0f, 0.5f, 18, roomy ? 4 : 0, mark, mark, 0f, 0.5f);
            }
            float line = roomy ? tall * 0.5f + 32f : tall * 0.5f + 12f;
            Line(card.transform, "Name", trait.Name, roomy ? 27 : 21, ink, left, line, true);
            Line(card.transform, "Effect", trait.Effect, roomy ? 22 : 17, InkUi.Paper, left, roomy ? tall * 0.5f : tall * 0.5f - 12f, true);
            if (roomy) Line(card.transform, "About", trait.About, 18, InkUi.Faint, left, tall * 0.5f - 29f, false);
        }

        private static void Line(Transform card, string name, string word, int size, Color color, float x, float y, bool bold)
        {
            Text text = InkUi.Label(card, name, word, size, color, TextAnchor.MiddleLeft, bold);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(text.gameObject, 0f, 0f, x, y, 240, size + 10, 0f, 0.5f);
        }
    }
}
