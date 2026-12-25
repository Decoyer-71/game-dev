using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 지금 지닌 심득. 심득을 쓰는 화면마다 같은 모양으로 선다 — 먹 조각 위에 책 그림과 큰 숫자 하나.
    /// 늘거나 줄면 숫자가 굴러가고 잠깐 부푼다. 늘면 푸르게, 줄면 붉게 물든다.
    /// </summary>
    internal sealed class LoreMark : MonoBehaviour
    {
        public const float Wide = 224f, Tall = 60f;
        private const float Roll = 0.45f;

        private Text number;
        private RawImage icon;
        private float from, clock = Roll;
        private int now = -1;

        /// <summary>화면 오른쪽 위에서 x 만큼 들어온 자리에 세운다.</summary>
        public static LoreMark Make(Transform parent, float x)
        {
            Shard back = InkUi.Panel(parent, "LoreMark", 1f, Cut.TileDark);
            back.raycastTarget = false;
            InkUi.Pin(back.gameObject, 1f, 1f, x, -32, Wide, Tall, 1f, 1f);
            var mark = back.gameObject.AddComponent<LoreMark>();
            mark.icon = InkUi.Icon(back.transform, Glyph.Lore);
            mark.icon.color = InkUi.Sky;
            InkUi.Pin(mark.icon.gameObject, 0f, 0.5f, 16, 0, 46, 46, 0f, 0.5f);
            Text word = InkUi.Label(back.transform, "Word", "심득", 23, InkUi.Faint, TextAnchor.MiddleLeft, true);
            InkUi.Pin(word.gameObject, 0f, 0.5f, 68, 0, 60, 40, 0f, 0.5f);
            mark.number = InkUi.Label(back.transform, "Number", "0", 38, InkUi.Paper, TextAnchor.MiddleRight, true);
            mark.number.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(mark.number.gameObject, 1f, 0.5f, -20, 1, 90, 50, 1f, 0.5f);
            return mark;
        }

        /// <param name="still">굴리지 않고 바로 적는다. 다른 사람의 것을 볼 때 쓴다.</param>
        public void Show(int lore, bool still = false)
        {
            if (lore == now) return;
            from = now < 0 || still ? lore : now;
            now = lore;
            clock = from == lore ? Roll : 0f;
            Draw();
        }

        private void Update()
        {
            if (clock >= Roll) return;
            clock += Time.unscaledDeltaTime;
            Draw();
        }

        private void Draw()
        {
            float p = Mathf.Clamp01(clock / Roll), swell = Mathf.Sin(p * Mathf.PI);
            number.text = Mathf.RoundToInt(Mathf.Lerp(from, now, p * (2f - p))).ToString();
            number.color = Color.Lerp(InkUi.Paper, now > from ? InkUi.Sky : new Color(1f, 0.45f, 0.36f), swell);
            number.transform.localScale = Vector3.one * (1f + 0.22f * swell);
        }
    }
}
