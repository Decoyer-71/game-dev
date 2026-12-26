using System;
using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 개화 화면. 단전이 피면 연꽃이 벌어지며 이름을 알리고, 특성을 찍는 법을 그림으로 보인다. 인물 화면과 특성망에서 언제든 다시 편다.
    /// </summary>
    internal sealed class BloomGuide : GameScreen, IVisit
    {
        private const float Wide = 832f;
        private bool done;

        /// <summary>바로 특성망으로 가겠다고 골랐는가.</summary>
        public bool Opening { get; private set; }

        private readonly bool fresh;

        public BloomGuide(GameApp app, Trainee who, Dantian gate, bool greeting) : base(app, "BloomGuide")
        {
            fresh = greeting;
            JourneyState body = who.Body;
            Color ink = GrowthView.BrightOf(gate);
            InkUi.Page(Root);

            // ── 왼쪽 — 피어나는 단전 ──
            Transform seat = InkUi.Pin(InkUi.Group(Root, "Seat"), 0f, 0.5f, 352, -34, 620, 620).transform;
            RawImage lotus = InkUi.Picture(seat, "Lotus", Resources.Load<Texture2D>("Ui/bloom_lotus"));
            lotus.color = Color.Lerp(ink, Color.white, 0.12f);
            InkUi.Place(lotus.gameObject, 0, 0, 1, 1);
            Image core = InkUi.Fill(seat, "Core", InkUi.Gold);
            core.sprite = InkUi.Frame("disc");
            InkUi.Pin(core.gameObject, 0.5f, 0.5f, 0, 0, 270, 270);
            Image face = InkUi.Fill(core.transform, "Face", new Color(0.05f, 0.045f, 0.05f));
            face.sprite = InkUi.Frame("disc");
            InkUi.Place(face.gameObject, 0, 0, 1, 1, 6, 6, 6, 6);
            InkUi.Place(GrowthView.Icon(core.transform, gate, who.Look, who.Woman).gameObject, 0, 0, 1, 1, 12, 12, 12, 12);
            seat.gameObject.AddComponent<Unfolding>().Bind(lotus.rectTransform, core.rectTransform, greeting);
            InkUi.Tiles(InkUi.Pin(InkUi.Group(Root, "Heading"), 0f, 1f, 34, -10, 10, 140, 0f, 1f), greeting ? Growth.Names[(int)gate] + " 개화" : "개화 안내", 112f);

            // ── 오른쪽 — 개화가 무엇이고, 무엇을 얻어 어떻게 찍고, 그 뒤로 어떻게 자라는가. 차례대로 들어온다 ──
            float y = -66f;
            Transform what = Leaf("What", ref y, 118f, 0f, "一", "개화", greeting
                ? "깊이 " + Blossom.Depth + " 도달. 꽃이 피고 특성망 열림"
                : "단전 깊이 " + Blossom.Depth + " 도달 시 꽃이 피고 특성망 열림");
            Bloomed(what, ink);

            Transform points = Leaf("Points", ref y, 248f, 14f, "二", "특성 점수와 마디", "");
            Text sum = InkUi.Label(points, "Sum", "+" + (greeting ? body.FreePoints(gate) : Blossom.First), 58, InkUi.Gold, TextAnchor.MiddleCenter, true);
            InkUi.Pin(sum.gameObject, 0f, 0.5f, Third(0), 22, 200, 80);
            Under(points, 0, "점수", "개화 " + Blossom.First + "점\n이후 깊이 " + Blossom.Step + "마다 1점");
            Sketch(points, Third(1), ink, false);
            Under(points, 1, "개방", "빛나는 마디 선택\n가운데에서 바깥으로");
            Sketch(points, Third(2), ink, true);
            Under(points, 2, "반환", "찍은 마디 재선택\n점수 전액, 횟수 무제한");

            Transform pace = Leaf("Pace", ref y, 118f, 28f, "三", "성장 제한", "깊이 " + Blossom.Depth + " 이후 능력치 성장 " + Blossom.Slowed + "%. 나머지는 특성 점수");
            Stripe.Draw(pace, "Whole", 56, -36, 110, 16, 1f, 0f, new Color(0.62f, 0.60f, 0.56f), Color.clear);
            Stripe.Draw(pace, "Rest", 56, -66, 110, 16, Blossom.Slowed / 100f, 1f, ink, new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, 0.55f));
            Three(who, body, y);
            Root.gameObject.AddComponent<Dealing>().Bind(leaves, greeting ? 0.85f : 0f, greeting ? 0.38f : 0.09f);

            Button go = InkUi.Button(Root, "OpenWeb", greeting ? "특성망 열기" : "확인", 27, () => { Opening = greeting; done = true; }, true);
            InkUi.Pin(go.gameObject, 1f, 0f, -72, 42, 300, 66, 1f, 0f);
            if (!greeting) return;
            Button later = InkUi.Button(Root, "Later", "나중에", 24, () => done = true);
            InkUi.Pin(later.gameObject, 1f, 0f, -396, 42, 190, 66, 1f, 0f);
            InkUi.PinKey(Root, "P", 30f, 0f, 0f, 84, 74, 0f, 0.5f);
            Text again = InkUi.Label(Root, "Again", "인물 화면에서 재확인", 22, InkUi.Paper, TextAnchor.MiddleLeft, true).Outlined();
            again.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(again.gameObject, 0f, 0f, 124, 74, 260, 40, 0f, 0.5f);
        }

        /// <summary>안내 한 조각. 왼쪽 귀퉁이에 차례를 붙이고, 그 옆 칸은 그림의 자리다. 글이 없으면 이름만 위에 선다.</summary>
        private Transform Leaf(string name, ref float y, float tall, float shift, string turn, string word, string line)
        {
            Shard leaf = InkUi.Panel(Root, name, 1f, Cut.Slab);
            InkUi.Pin(leaf.gameObject, 0f, 1f, 690 + shift, y, Wide, tall, 0f, 1f);
            Number(leaf, turn);
            bool alone = line.Length == 0;
            Text title = InkUi.Label(leaf.transform, "Word", word, 30, InkUi.Paper, TextAnchor.MiddleLeft, true);
            InkUi.Pin(title.gameObject, 0f, alone ? 1f : 0.5f, alone ? 56 : 196, alone ? -36 : 22, 500, 44, 0f, 0.5f);
            if (!alone)
            {
                Text say = InkUi.Label(leaf.transform, "Line", line, 23, InkUi.Faint);
                say.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(say.gameObject, 0f, 0.5f, 196, -22, Wide - 230f, 40, 0f, 0.5f);
            }
            y -= tall + 12f;
            return leaf.transform;
        }

        private readonly List<Shard> leaves = new List<Shard>();

        /// <summary>읽는 차례. 오려 붙인 활자 하나가 조각의 귀퉁이를 문다.</summary>
        private void Number(Shard leaf, string turn)
        {
            leaves.Add(leaf);
            InkUi.Tiles(InkUi.Pin(InkUi.Group(leaf.transform, "Turn"), 0f, 1f, -24, 14, 10, 52, 0f, 1f), turn, 52f);
        }

        /// <summary>둘째 조각을 셋으로 나눈 칸의 가운데.</summary>
        private static float Third(int which) => 150f + which * 264f;

        private static void Under(Transform leaf, int which, string word, string line)
        {
            Text title = InkUi.Label(leaf, "Name" + which, word, 25, InkUi.Paper, TextAnchor.MiddleCenter, true);
            InkUi.Pin(title.gameObject, 0f, 0f, Third(which), 94, 240, 36);
            Text say = InkUi.Label(leaf, "Say" + which, line, 20, InkUi.Faint, TextAnchor.UpperCenter);
            say.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(say.gameObject, 0f, 0f, Third(which), 77, 250, 60, 0.5f, 1f);
        }

        /// <summary>깊이가 다 찬 단전이 꽃잎을 두른 모습.</summary>
        private static void Bloomed(Transform leaf, Color ink)
        {
            Transform bed = InkUi.Pin(InkUi.Group(leaf, "Bloomed"), 0f, 0.5f, 112, 0, 104, 104).transform;
            RawImage lotus = InkUi.Picture(bed, "Lotus", Resources.Load<Texture2D>("Ui/bloom_lotus"));
            lotus.color = Color.Lerp(ink, Color.white, 0.12f);
            InkUi.Place(lotus.gameObject, 0, 0, 1, 1);
            Image disc = BloomScreen.Disc(bed, "Core", InkUi.Gold, 54f);
            Text depth = InkUi.Label(disc.transform, "Depth", Blossom.Depth.ToString(), 24, InkUi.Gold, TextAnchor.MiddleCenter, true);
            depth.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Place(depth.gameObject, 0, 0, 1, 1);
        }

        /// <summary>망의 한 자락. 찍은 마디 하나에서 빛나는 마디로 뻗거나, 찍은 마디가 점수로 돌아온다.</summary>
        private static void Sketch(Transform leaf, float x, Color ink, bool back)
        {
            Transform bed = InkUi.Pin(InkUi.Group(leaf, "Sketch"), 0f, 0.5f, x, 22, 10, 10).transform;
            Vector2 from = new Vector2(-34f, -12f), to = new Vector2(32f, 12f);
            WebThreads.Make(bed).Add(from, to, back ? InkUi.Gold : new Color(ink.r, ink.g, ink.b, 0.8f), 4f);
            Dot(bed, from, InkUi.Gold, 46f, false, BloomStat.Health);
            Dot(bed, to, back ? InkUi.Gold : ink, 46f, !back, back ? (BloomStat?)null : BloomStat.Power);
            if (!back) return;
            Text gain = InkUi.Label(bed, "Gain", "+1", 24, InkUi.Gold, TextAnchor.MiddleCenter, true);
            InkUi.Pin(gain.gameObject, 0.5f, 0.5f, to.x, to.y, 46, 40);
        }

        private static void Dot(Transform bed, Vector2 at, Color rim, float size, bool glowing, BloomStat? stat)
        {
            if (glowing) BloomScreen.Glow(bed, at, rim, size + 14f);
            Image dot = BloomScreen.Disc(bed, "Dot", rim, size);
            dot.rectTransform.anchoredPosition = at;
            if (stat != null) InkUi.Place(BloomScreen.StatMark(dot.transform, stat.Value).gameObject, 0, 0, 1, 1, 9, 9, 9, 9);
        }

        /// <summary>세 단전이 저마다 어디까지 왔는가. 다 피면 삼화취정이다.</summary>
        private void Three(Trainee who, JourneyState body, float y)
        {
            Shard strip = InkUi.Panel(Root, "Three", 1f, Cut.Paper);
            InkUi.Pin(strip.gameObject, 0f, 1f, 746, y, Wide - 56f, 146, 0f, 1f);
            Number(strip, "四");
            RawImage flower = InkUi.Picture(strip.transform, "Flower", Resources.Load<Texture2D>("Traits/" + Blossom.Triune));
            flower.color = body.IsTriune ? Color.white : new Color(0.55f, 0.53f, 0.5f);
            InkUi.Pin(flower.gameObject, 0f, 0.5f, 32, 0, 96, 96, 0f, 0.5f);
            Put(strip.transform, Blossom.Triune, 142, 24, 29, InkUi.Black);
            Put(strip.transform, "세 단전 모두 개화 시", 142, -12, 20, InkUi.Ash);
            Put(strip.transform, "무공 이득 +" + Blossom.TriuneLift + "%", 142, -38, 20, InkUi.Bronze);
            for (int i = 0; i < GrowthView.All.Length; i++)
            {
                Dantian each = GrowthView.All[i];
                bool bloomed = body.HasBloomed(each);
                float x = 420f + i * 122f;
                Image disc = BloomScreen.Disc(strip.transform, "Gate" + i, bloomed ? InkUi.Gold : InkUi.Ash, 78f);
                InkUi.Pin(disc.gameObject, 0f, 0.5f, x, 18, 78, 78);
                RawImage icon = GrowthView.Icon(disc.transform, each, who.Look, who.Woman);
                icon.color = bloomed ? Color.white : new Color(0.5f, 0.5f, 0.5f);
                InkUi.Place(icon.gameObject, 0, 0, 1, 1, 5, 5, 5, 5);
                Text state = InkUi.Label(strip.transform, "Depth", GrowthView.DepthWord(body, each), 21, bloomed ? InkUi.Bronze : InkUi.Ash, TextAnchor.MiddleCenter, true);
                state.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(state.gameObject, 0f, 0.5f, x, -44, 116, 32);
            }
        }

        private static void Put(Transform parent, string word, float x, float y, int size, Color color)
        {
            Text text = InkUi.Label(parent, "Word", word, size, color, TextAnchor.MiddleLeft, true);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(text.gameObject, 0f, 0.5f, x, y, 220, size + 10, 0f, 0.5f);
        }

        public IEnumerator Run()
        {
            if (fresh) { Sound.Play("finisher", 0.45f); Sound.Play("notice", 0.8f); }
            yield return null;
            while (!done && !Dismissed()) yield return null;
        }

        /// <summary>펴 놓고 닫을 때까지 기다린다. 부르는 화면은 그동안 감춰 둔다.</summary>
        public static IEnumerator Show(GameApp app, Trainee who, Dantian gate, bool greeting, Action opening = null)
        {
            var guide = new BloomGuide(app, who, gate, greeting);
            ToastLine toasts = UnityEngine.Object.FindFirstObjectByType<ToastLine>();
            if (toasts != null) toasts.Hush(true);              // 알림은 첫 조각을 가리므로 안내를 닫은 뒤에 이어서 보인다
            yield return guide.Run();
            if (toasts != null) toasts.Hush(false);
            guide.Close();
            if (guide.Opening) opening?.Invoke();
        }

        /// <summary>조각들이 읽을 차례대로 오른쪽에서 미끄러져 들어온다.</summary>
        private sealed class Dealing : MonoBehaviour
        {
            private const float Seconds = 0.26f;
            private List<Shard> leaves;
            private readonly List<(CanvasGroup veil, Vector2 home)> cards = new List<(CanvasGroup, Vector2)>();
            private float clock, first, gap;

            public void Bind(List<Shard> dealt, float wait, float apart)
            {
                leaves = dealt;
                first = wait;
                gap = apart;
                foreach (Shard leaf in leaves) cards.Add((leaf.gameObject.AddComponent<CanvasGroup>(), leaf.rectTransform.anchoredPosition));
                Update();
            }

            private void Update()
            {
                float before = clock;
                clock += Tick.Step;
                for (int i = 0; i < cards.Count; i++)
                {
                    float start = first + i * gap, share = Mathf.Clamp01((clock - start) / Seconds);
                    if (first > 0f && before < start && clock >= start) Sound.Play("page", 0.7f);
                    cards[i].veil.alpha = share;
                    leaves[i].rectTransform.anchoredPosition = cards[i].home + new Vector2(120f * Mathf.Pow(1f - share, 3f), 0f);
                }
            }
        }

        /// <summary>꽃잎이 접혔다 벌어지고, 그 뒤로는 아주 천천히 돈다.</summary>
        private sealed class Unfolding : MonoBehaviour
        {
            private const float Seconds = 0.9f;
            private RectTransform petals, core;
            private float clock;

            public void Bind(RectTransform lotus, RectTransform heart, bool folded)
            {
                petals = lotus;
                core = heart;
                clock = folded ? 0f : Seconds;
                Update();
            }

            private void Update()
            {
                clock += Tick.Step;
                float t = Mathf.Clamp01(clock / Seconds), u = t - 1f;
                float open = 1f + 2.4f * u * u * u + 1.4f * u * u;      // 살짝 지나쳤다 제자리로
                petals.localScale = Vector3.one * Mathf.Max(0.01f, open);
                petals.localRotation = Quaternion.Euler(0f, 0f, (1f - open) * 80f - Mathf.Max(0f, clock - Seconds) * 2.2f);
                core.localScale = Vector3.one * Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(t * 1.6f));
            }
        }
    }
}
