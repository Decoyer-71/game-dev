using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>종이 위에 긋는 한 획. 옅은 먹으로 길이를 잡고, 지금의 몫과 더 늘어날(또는 갇혀 있는) 몫을 그 위에 덧긋는다.</summary>
    internal static class Stripe
    {
        public static RawImage Draw(Transform parent, string name, float x, float y, float width, float height, float now, float then, Color ink, Color more)
        {
            // 붓자국은 가장자리가 성기므로 준 높이보다 조금 두껍게 긋는다.
            RawImage track = Relics.Stroke(parent, name, new Color(0.16f, 0.13f, 0.11f, 0.20f), 1f);
            InkUi.Pin(track.gameObject, 0f, 1f, x, y + height * 0.2f, width, height * 1.4f, 0f, 1f);
            if (then > now) Relics.Stroke(track.transform, "Then", more, then);
            Relics.Stroke(track.transform, "Now", ink, now);
            return track;
        }
    }

    /// <summary>타고난 단전 셋과 특성. 주인공을 고를 때와 인물 화면이 함께 쓴다.</summary>
    internal static class GrowthView
    {
        public static readonly Dantian[] All = { Dantian.Upper, Dantian.Middle, Dantian.Lower };

        /// <summary>'하단전' 처럼 이름으로 적힌 단전.</summary>
        public static Dantian Named(string name) => (Dantian)Mathf.Max(0, System.Array.IndexOf(Growth.Names, name));

        /// <summary>단전에 마우스를 올리면 뜨는 말.</summary>
        public static string MeaningOf(Dantian which) =>
            which == Dantian.Upper ? "무공을 깨치는 머리. 심득 절약, 실전 성취, 몸놀림" : which == Dantian.Middle ? "기를 돌리는 심장. 공격, 기세가 차는 빠르기" : "내공을 담는 그릇. 체력, 방어, 최대 기력";

        /// <summary>단전의 깊이를 숫자로만. 피기 전에는 81 / 100, 핀 뒤에는 깊이만 적는다.</summary>
        public static string DepthWord(JourneyState body, Dantian which) =>
            body.ReleasedOf(which) + (body.WebOf(which) == null || body.HasBloomed(which) ? "" : " / " + Blossom.Depth);

        /// <summary>인물 화면에서 깊이 숫자가 끝나는 자리. 기운의 줄이 여기서부터 흐른다.</summary>
        public static float DepthEnd(JourneyState body, Dantian which) =>
            26f * body.ReleasedOf(which).ToString().Length + (body.WebOf(which) == null || body.HasBloomed(which) ? 0f : 50f);

        /// <summary>
        /// 단전의 문양. 남자와 여자의 몸이 다르다(<c>Ui/dantian.png</c> — 위가 남자, 왼쪽부터 상 · 중 · 하).
        /// 제 그림이 따로 있는 사람은 그것을 쓴다(<c>Ui/dantian_모습.png</c> — 한 줄). 차림을 갈아입어도 같다.
        /// </summary>
        public static RawImage Icon(Transform parent, Dantian which, string look, bool woman)
        {
            Texture2D own = Resources.Load<Texture2D>("Ui/dantian_" + look.Split('_')[0]);
            RawImage icon = InkUi.Picture(parent, "Dantian" + (int)which, own != null ? own : Resources.Load<Texture2D>("Ui/dantian"));
            icon.uvRect = new Rect((int)which / 3f, own != null || woman ? 0f : 0.5f, 1f / 3f, own != null ? 1f : 0.5f);
            return icon;
        }

        public static Color ColorOf(Dantian which) =>
            which == Dantian.Upper ? new Color(0.24f, 0.34f, 0.60f) : which == Dantian.Middle ? new Color(0.68f, 0.24f, 0.16f) : new Color(0.62f, 0.44f, 0.10f);

        /// <summary>인물 화면에서 단전 하나가 차지하는 폭.</summary>
        public const float Step = 292f;

        public static Color BrightOf(Dantian which) =>
            which == Dantian.Upper ? new Color(0.50f, 0.68f, 1f) : which == Dantian.Middle ? new Color(1f, 0.47f, 0.34f) : new Color(1f, 0.78f, 0.36f);

        /// <summary>단전 하나 — 고리가 깊이만큼 차오르고, 그 아래에 그 단전이 주는 능력이 선다. 봉인된 몫은 고리에 흐리게 남는다.</summary>
        public static void Gate(Transform parent, Dantian which, Trainee who, float x, int top, (string word, string value)[] gives)
        {
            JourneyState body = who.Body;
            int now = body.ReleasedOf(which), whole = body.DantianOf(which), free = body.FreePoints(which);
            bool bloomed = body.HasBloomed(which);
            Color ink = BrightOf(which);
            const float size = 144f;
            Transform dial = InkUi.Pin(InkUi.Group(parent, "Gate" + (int)which), 0f, 1f, x, -20, size, size, 0f, 1f);
            if (bloomed)
            {
                Ring(dial, "Bloom", InkUi.Gold, 1f);          // 핀 단전은 금테를 한 겹 두른다
                InkUi.Place(dial.Find("Bloom").gameObject, 0, 0, 1, 1, -5, -5, -5, -5);
                Ring(dial, "Gap", new Color(0.05f, 0.045f, 0.05f), 1f);
            }
            Ring(dial, "Track", new Color(1f, 1f, 1f, 0.10f), 1f);
            if (whole > now) Ring(dial, "Sealed", new Color(ink.r, ink.g, ink.b, 0.30f), whole / (float)top);
            Ring(dial, "Depth", ink, now / (float)top);
            Image core = InkUi.Fill(dial, "Core", new Color(0.05f, 0.045f, 0.05f, 1f));
            core.sprite = InkUi.Frame("disc");
            InkUi.Place(core.gameObject, 0, 0, 1, 1, 10, 10, 10, 10);
            InkUi.Place(Icon(dial, which, who.Look, who.Woman).gameObject, 0, 0, 1, 1, 13, 13, 13, 13);

            float left = x + size + 14f;
            Line2(parent, "Name", Growth.Names[(int)which], left, -26f, 24, InkUi.Paper);
            Line2(parent, "Depth", now.ToString(), left, -56f, 45, ink);
            if (body.WebOf(which) != null && !bloomed) Line2(parent, "Goal", "/" + Blossom.Depth, left + 26f * now.ToString().Length + 5f, -80f, 21, InkUi.Faint);
            Line2(parent, "Rate", "성장 " + body.PaceOf(which) + "%", left, -114f, 19, InkUi.Faint);
            if (bloomed) Line2(parent, "Bloomed", "개화", left, whole > now ? -162f : -138f, 19, InkUi.Gold);
            if (free > 0)
            {
                GameObject points = InkUi.Alarm(parent, "Points", "점수 " + free, InkUi.Crimson);
                InkUi.Pin(points, 0f, 1f, x + size * 0.5f, -140f, 92, 32, 0.5f, 1f);
                points.SetActive(true);
            }
            if (whole > now)
            {
                RawImage seal = InkUi.Icon(parent, Glyph.Sealed);
                InkUi.Pin(seal.gameObject, 0f, 1f, left - 6f, -136, 30, 30, 0f, 1f);
                Line2(parent, "Held", "봉인 " + (whole - now), left + 26f, -138f, 19, new Color(0.94f, 0.55f, 0.45f));
            }
            for (int i = 0; i < gives.Length; i++)
            {
                float y = -190f - i * 46f;
                Image rule = InkUi.Fill(parent, "Rule", new Color(ink.r, ink.g, ink.b, 0.28f));
                InkUi.Pin(rule.gameObject, 0f, 1f, x + 4f, y - 40f, Step - 42f, 1.5f, 0f, 1f);
                Line2(parent, "Give", gives[i].word, x + 8f, y - 4f, 22, InkUi.Faint);
                Text value = InkUi.Label(parent, "Value", gives[i].value, 27, InkUi.Paper, TextAnchor.MiddleRight, true);
                InkUi.Pin(value.gameObject, 0f, 1f, x + Step - 44f, y, 140, 38, 1f, 1f);
            }
        }

        private static void Ring(Transform dial, string name, Color color, float amount)
        {
            Image ring = InkUi.Fill(dial, name, color);
            ring.sprite = InkUi.Frame("disc");
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillAmount = Mathf.Clamp01(amount);
            InkUi.Place(ring.gameObject, 0, 0, 1, 1);
        }

        private static void Line2(Transform parent, string name, string word, float x, float y, int size, Color color)
        {
            Text text = InkUi.Label(parent, name, word, size, color, TextAnchor.UpperLeft, true);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(text.gameObject, 0f, 1f, x, y, 120, size + 10, 0f, 1f);
        }

        /// <summary>자라는 빠르기 셋을 한 줄에, 그 아래에 특성을 한 장씩 놓는다.</summary>
        public static void Draw(Transform parent, Growth growth, string look, bool woman, float width)
        {
            float each = width / All.Length;
            for (int i = 0; i < All.Length; i++)
            {
                RawImage icon = Icon(parent, All[i], look, woman);
                InkUi.Pin(icon.gameObject, 0f, 1f, i * each - 4, 4, 44, 44, 0f, 1f);
                Text name = InkUi.Label(parent, "Name", Growth.Names[(int)All[i]], 19, InkUi.Ash, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, i * each + 42, 2, 90, 24, 0f, 1f);
                Stripe.Draw(parent, "Rate", i * each + 42, -26, each - 54, 10, growth.RateOf(All[i]) / 200f, 0f, ColorOf(All[i]), Color.clear);
            }
            for (int i = 0; i < growth.Traits.Count; i++) Card(parent, growth.Traits[i], 0f, -56f - i * 66f, width, 60f);
        }

        /// <summary>특성이 다 들어가야 하는 높이. 많아지면 한 장씩 낮아진다.</summary>
        public const float Tall = 248f;

        /// <summary>특성을 두 줄로 늘어놓는다. 오른쪽 줄은 반 걸음 내려 앉힌다.</summary>
        public static void Traits(Transform parent, System.Collections.Generic.IReadOnlyList<Trait> traits, float width)
        {
            const float gap = 20f;
            int rows = (traits.Count + 1) / 2;
            float tall = rows < 2 ? 122f : rows == 2 ? 112f : (Tall - (rows - 1) * 6f) / rows, step = rows > 2 ? 0f : 12f;
            float wide = (width - gap) * 0.5f;
            for (int i = 0; i < traits.Count; i++) Card(parent, traits[i], i % 2 * (wide + gap), -(i / 2) * (tall + (rows > 2 ? 6f : 8f)) - i % 2 * step, wide, Mathf.Min(tall, 76f + (rows > 2 ? 0f : 46f)));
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

            float mark = roomy ? Mathf.Min(104f, tall - 14f) : Mathf.Min(58f, tall - 4f), left = mark + (roomy ? 30f : 24f);
            Texture2D picture = Resources.Load<Texture2D>("Traits/" + trait.Name);
            if (picture != null)
            {
                RawImage seal = InkUi.Picture(card.transform, "Seal", picture);
                InkUi.Pin(seal.gameObject, 0f, 0.5f, 18, roomy ? 4 : 0, mark, mark, 0f, 0.5f);
            }
            float line = roomy ? tall * 0.5f + 32f : tall * 0.5f + 12f;
            Text name = Line(card.transform, "Name", trait.Name, roomy ? 27 : 21, ink, left, line, true);
            Line(card.transform, "Effect", trait.Effect, roomy ? 22 : 17, InkUi.Paper, left, roomy ? tall * 0.5f : tall * 0.5f - 12f, true, width - left - 34f);
            if (roomy) Line(card.transform, "About", trait.Deeper.Length > 0 ? trait.Deeper : trait.About, 18, trait.Deeper.Length > 0 ? InkUi.Jade : InkUi.Faint, left, tall * 0.5f - 29f, trait.Deeper.Length > 0, width - left - 34f);
            else if (trait.Deeper.Length > 0)
            {
                Text deeper = InkUi.Label(card.transform, "Deeper", trait.Deeper, 17, InkUi.Jade, TextAnchor.MiddleRight, true);
                deeper.horizontalOverflow = HorizontalWrapMode.Overflow;
                Shrink(deeper, width - left - name.preferredWidth - 30f);      // 이름과 한 줄을 나눠 쓴다
                InkUi.Pin(deeper.gameObject, 1f, 0f, -16, tall * 0.5f + 12f, 200, 27, 1f, 0.5f);
            }
        }

        private static Text Line(Transform card, string name, string word, int size, Color color, float x, float y, bool bold, float room = 0f)
        {
            Text text = InkUi.Label(card, name, word, size, color, TextAnchor.MiddleLeft, bold);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            // 벤 귀퉁이에 닿을 만큼 긴 말은 그만큼 작게 쓴다.
            if (room > 0f) Shrink(text, room);
            InkUi.Pin(text.gameObject, 0f, 0f, x, y, 240, size + 10, 0f, 0.5f);
            return text;
        }

        private static void Shrink(Text text, float room)
        {
            while (text.fontSize > 13 && text.preferredWidth > room) text.fontSize--;
        }
    }

    /// <summary>세 단전을 잇는 금빛 길과, 그 길을 따라 쉬지 않고 도는 기운.</summary>
    internal sealed class QiFlow : MonoBehaviour
    {
        private const int Beads = 2;
        private readonly RectTransform[] beads = new RectTransform[Beads];
        private readonly RawImage[] looks = new RawImage[Beads];
        private float from, to, clock;

        public static void Draw(Transform parent, float from, float to, float y)
        {
            var made = InkUi.Group(parent, "Flow").AddComponent<QiFlow>();
            InkUi.Pin(made.gameObject, 0f, 1f, 0, y, 10, 10, 0f, 0.5f);
            made.from = from;
            made.to = to;
            Image line = InkUi.Fill(made.transform, "Line", new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, 0.45f));
            InkUi.Pin(line.gameObject, 0f, 0.5f, from, 0, to - from, 2f, 0f, 0.5f);
            for (int i = 0; i < Beads; i++)
            {
                made.looks[i] = InkUi.Picture(made.transform, "Bead", MeditateScreen.Soft);
                made.beads[i] = InkUi.Pin(made.looks[i].gameObject, 0f, 0.5f, from, 0, 22, 22);
            }
            made.Update();
        }

        private void Update()
        {
            clock += Tick.Step;
            for (int i = 0; i < Beads; i++)
            {
                float p = (clock * 0.4f + i / (float)Beads) % 1f;
                beads[i].anchoredPosition = new Vector2(Mathf.Lerp(from, to, p), 0f);
                looks[i].color = new Color(1f, 0.86f, 0.5f, Mathf.Sin(p * Mathf.PI));
            }
        }
    }
}
