using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>속이 차오르는 그릇. 폭이 200 아래면 짧은 용머리를 쓴다 — 긴 것은 대롱이 실처럼 가늘어진다.</summary>
    internal enum VesselKind { Dragon, DragonShort, Gourd, Brush }

    /// <summary>한 칸에 한 상태씩 그려 둔 물건. 이름이 곧 그림 파일이다(Resources/Ui/Relic).</summary>
    internal enum RelicKind { Lamp, Jade, Incense, Plaque, Type, Coin, String, Book, Letter }

    /// <summary>
    /// 막대와 숫자 대신 쓰는 강호의 물건들. 얇은 막대는 어느 게임에나 있어서 우리 것으로 보이지 않는다(2026-12-26 사용자 참고 영상).
    ///   체력 — 용머리 대롱에 담긴 기운(적은 핏빛 붓자국) · 기력 — 호리병 · 기세 — 등잔불 · 내상 — 금 가는 옥패 · 성취 — 대나무 열 마디 · 인연 — 붉은 실의 매듭 · 날 — 향 한 자루 · 명성 — 고을 명패 · 구결 — 목활자
    /// 새 화면에 양이나 단계를 보일 일이 생기면 먼저 여기에서 고른다. 그림은 AgentScripts/dots/cut_relics.py 가 자른다.
    /// </summary>
    internal static class Relics
    {
        private static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        private static Shader liquid;

        private static Texture2D Of(string name) => pictures.TryGetValue(name, out Texture2D held) && held != null ? held : pictures[name] = Resources.Load<Texture2D>("Ui/Relic/" + name);

        // ─────────────── 그릇 ───────────────

        /// <summary>기운이 담긴 그릇. <paramref name="width"/> 를 주면 높이는 그림을 따른다. 붓자국(Brush)만은 <paramref name="tall"/> 로 높이를 정한다. 값은 여느 막대처럼 <see cref="Gauge.Set"/> 으로 준다.</summary>
        public static Gauge Vessel(Transform parent, string name, VesselKind kind, Color color, float width, out float height, float tall = 0f)
        {
            Texture2D frame = Of(kind.ToString()), hole = Of(kind + "Hole");
            height = tall > 0f ? tall : width * frame.height / frame.width;
            GameObject root = InkUi.Group(parent, name);
            RawImage inside = InkUi.Picture(root.transform, "Inside", hole);
            InkUi.Place(inside.gameObject, 0, 0, 1, 1);
            if (liquid == null) liquid = Resources.Load<Shader>("Ui/Vessel");
            var stuff = new Material(liquid);
            Vector4 span = SpanOf(kind);
            stuff.SetVector("_Span", span);
            // 화면의 두 점이 한 칸이다. 작은 대롱에서도 물결이 뭉개지지 않는다.
            stuff.SetVector("_Cells", new Vector4(Mathf.Round(width * (span.y - span.x) / 2f), Mathf.Max(5f, Mathf.Round(height * (span.w - span.z) / 2f))));
            inside.material = stuff;
            inside.color = color;
            RawImage rim = InkUi.Picture(root.transform, "Rim", frame);
            InkUi.Place(rim.gameObject, 0, 0, 1, 1);
            var gauge = root.AddComponent<Gauge>();
            gauge.Bind(inside, stuff);
            return gauge;
        }

        /// <summary>그림에서 속이 비어 있는 자리(왼쪽, 오른쪽, 아래, 위). cut_relics.py 가 재어 적는다.</summary>
        private static Vector4 SpanOf(VesselKind kind)
        {
            if (spans == null)
            {
                spans = new Dictionary<string, Vector4>();
                foreach (string line in Resources.Load<TextAsset>("Ui/Relic/spans").text.Split('\n'))
                {
                    string[] part = line.Trim().Split(' ');
                    if (part.Length != 5) continue;
                    float Num(int i) => float.Parse(part[i], System.Globalization.CultureInfo.InvariantCulture);
                    spans[part[0]] = new Vector4(Num(1), Num(2), Num(3), Num(4));
                }
            }
            return spans[kind.ToString()];
        }
        private static Dictionary<string, Vector4> spans;

        // ─────────────── 단계가 그려진 물건 ───────────────

        /// <summary>네 칸 가운데 하나를 보인다. 칸이 하나뿐인 물건은 0 을 준다.</summary>
        public static RawImage Show(Transform parent, string name, RelicKind kind, int state)
        {
            RawImage made = InkUi.Picture(parent, name, Of(kind.ToString()));
            Turn(made, state);
            return made;
        }

        public static void Turn(RawImage relic, int state)
        {
            int all = Mathf.Max(1, relic.texture.width / relic.texture.height);
            relic.uvRect = new Rect(Mathf.Clamp(state, 0, all - 1) / (float)all, 0f, 1f / all, 1f);
        }

        /// <summary>기세(0~1)를 태우는 등잔. 가득 차면 불이 치솟고 흔들린다.</summary>
        public static Lamp Lamp(Transform parent, string name) => Show(parent, name, RelicKind.Lamp, 0).gameObject.AddComponent<Lamp>();

        /// <summary>내상(%)만큼 금이 간 옥패의 칸. 성하면 0 이다.</summary>
        public static int CrackOf(int injury) => injury <= 0 ? 0 : injury < 25 ? 1 : injury < 60 ? 2 : 3;

        /// <summary>값을 치르는 단추 — 글 앞에 엽전 한 닢을 놓는다.</summary>
        public static Button Coined(this Button button, float size = 32f)
        {
            RawImage coin = Show(button.transform, "Coin", RelicKind.Coin, 0);
            InkUi.Pin(coin.gameObject, 0f, 0.5f, 18, 0, size, size, 0f, 0.5f);
            if (!button.interactable) coin.color = new Color(1f, 1f, 1f, 0.45f);
            InkUi.Place(button.transform.Find("Text").gameObject, 0, 0, 1, 1, size + 16f, 5, 10, 3);
            return button;
        }

        /// <summary>붓으로 그은 한 획을 왼쪽부터 <paramref name="part"/>(0~1)만큼만. 종이 위에서 막대를 대신한다.</summary>
        public static RawImage Stroke(Transform parent, string name, Color ink, float part)
        {
            float upto = Mathf.Clamp01(part);
            RawImage made = InkUi.Picture(parent, name, Of("BrushHole"));
            made.color = ink;
            made.uvRect = new Rect(0f, 0f, upto, 1f);
            made.enabled = upto > 0f;
            InkUi.Place(made.gameObject, 0, 0, upto, 1);
            return made;
        }

        // ─────────────── 마디와 매듭 ───────────────

        /// <summary>대나무 열 마디. 이룬 만큼 푸르고 나머지는 말라 있다. 높이는 그림을 따른다.</summary>
        public static RectTransform Bamboo(Transform parent, string name, int stage, float width, out float height) => Partial(parent, name, "BambooDry", "Bamboo", stage / 10f, width, out height);

        /// <summary>붉은 실. 가까워진 만큼 실에 물이 들고 닿은 매듭이 맺힌다. 매듭은 안면 · 벗 · 지기의 자리에 있다.</summary>
        public static RectTransform Thread(Transform parent, string name, float ratio, float width, out float height) => Partial(parent, name, "ThreadPale", "Thread", ratio, width, out height);

        private static RectTransform Partial(Transform parent, string name, string dry, string ripe, float ratio, float width, out float height)
        {
            Texture2D under = Of(dry), over = Of(ripe);
            height = width * under.height / under.width;
            GameObject root = InkUi.Group(parent, name);
            InkUi.Place(InkUi.Picture(root.transform, "Dry", under).gameObject, 0, 0, 1, 1);
            float upto = Mathf.Clamp01(ratio);
            RawImage done = InkUi.Picture(root.transform, "Ripe", over);
            done.uvRect = new Rect(0f, 0f, upto, 1f);
            InkUi.Place(done.gameObject, 0, 0, upto, 1);
            done.enabled = upto > 0f;
            return (RectTransform)root.transform;
        }

        /// <summary>한 글자가 새겨진 목활자. 먹이 묻으면 골라 둔 글자다.</summary>
        public static RawImage Type(Transform parent, string name, string letter, bool inked, int size)
        {
            RawImage block = Show(parent, name, RelicKind.Type, letter.Length == 0 ? 2 : inked ? 1 : 0);
            if (letter.Length == 0) return block;
            Text face = InkUi.Label(block.transform, "Letter", letter, size, inked ? InkUi.Gold : new Color(0.24f, 0.13f, 0.06f), TextAnchor.MiddleCenter, true);
            InkUi.Place(face.gameObject, 0, 0, 1, 1, 0, size * 0.18f, 0, 0);
            return block;
        }
    }

    /// <summary>기세의 등잔.</summary>
    internal sealed class Lamp : MonoBehaviour
    {
        private RawImage picture;
        private int state = -1;

        public void Set(float ratio)
        {
            int now = ratio >= 0.999f ? 3 : ratio >= 0.5f ? 2 : ratio > 0.01f ? 1 : 0;
            if (now == state) return;
            state = now;
            if (picture == null) picture = GetComponent<RawImage>();
            Relics.Turn(picture, now);
        }

        private void Update()
        {
            if (state < 2) { transform.localScale = Vector3.one; return; }
            float beat = Mathf.Floor(Time.unscaledTime * 8f);          // 여덟 번에 한 번씩 끊어 흔들린다
            float tall = 1f + (state == 3 ? 0.06f : 0.03f) * Mathf.Sin(beat * 2.4f);
            transform.localScale = new Vector3(2f - tall, tall, 1f);
        }
    }
}
