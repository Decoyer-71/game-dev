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

        public static Glyph GlyphOf(Dantian which) => which == Dantian.Upper ? Glyph.Upper : which == Dantian.Middle ? Glyph.Middle : Glyph.Lower;

        public static Color ColorOf(Dantian which) =>
            which == Dantian.Upper ? new Color(0.24f, 0.34f, 0.60f) : which == Dantian.Middle ? new Color(0.68f, 0.24f, 0.16f) : new Color(0.62f, 0.44f, 0.10f);

        /// <summary>자라는 빠르기 셋을 한 줄에, 그 아래에 특성을 한 줄씩 적는다.</summary>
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
            Traits(parent, growth, width, -52f, 20);
        }

        /// <summary>특성은 금빛, 제약은 붉은빛 이름표에 뜻 한 줄.</summary>
        public static float Traits(Transform parent, Growth growth, float width, float y, int size)
        {
            foreach (Trait trait in growth.Traits)
            {
                Text name = InkUi.Label(parent, "Trait", trait.Name, size + 2, trait.Burden ? InkUi.Crimson : InkUi.Bronze, TextAnchor.UpperLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, 0, y, width, size + 8, 0f, 1f);
                y -= size + 8;
                Text about = InkUi.Label(parent, "Meaning", trait.About, size - 1, InkUi.Black, TextAnchor.UpperLeft);
                InkUi.Pin(about.gameObject, 0f, 1f, 0, y, width, size, 0f, 1f);
                float tall = about.cachedTextGeneratorForLayout.GetPreferredHeight(about.text, about.GetGenerationSettings(new Vector2(width, 0f))) / about.pixelsPerUnit;
                y -= tall + 8f;
            }
            return y;
        }
    }
}
