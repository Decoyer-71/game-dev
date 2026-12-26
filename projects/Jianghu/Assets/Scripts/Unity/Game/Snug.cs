using UnityEngine;
using UnityEngine.EventSystems;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 위쪽에 매달린 판. 속은 정해진 폭으로 짜 두고, 창이 좁거나 납작해 다 들어가지 않으면 통째로 줄인다.
    /// 창의 비율이 바뀌어도 글과 칸이 판 밖으로 나가지 않는다. 속의 높이를 주면(<see cref="Want"/>) 판도 그만큼만 내려온다.
    /// </summary>
    internal sealed class Snug : UIBehaviour
    {
        private RectTransform sheet, body;
        private float wide, least, top, bottom, side, pad, want;
        private bool fitting;

        /// <param name="wide">속을 짠 폭.</param>
        /// <param name="least">속이 다 들어가는 데 드는 높이.</param>
        public static Snug Hang(RectTransform sheet, float x0, float x1, float left, float right, float top, float bottom, float wide, float least, float side = 34f, float pad = 26f)
        {
            sheet.anchorMin = new Vector2(x0, 1f);
            sheet.anchorMax = new Vector2(x1, 1f);
            sheet.pivot = new Vector2(0.5f, 1f);
            sheet.offsetMin = new Vector2(left, -top - 100f);
            sheet.offsetMax = new Vector2(-right, -top);
            var snug = sheet.gameObject.AddComponent<Snug>();
            snug.sheet = sheet;
            snug.wide = wide;
            snug.least = least;
            snug.top = top;
            snug.bottom = bottom;
            snug.side = side;
            snug.pad = pad;
            snug.body = InkUi.Pin(InkUi.Group(sheet, "Body"), 0.5f, 1f, 0, -pad, wide, least, 0.5f, 1f);
            snug.Fit();
            return snug;
        }

        public Transform Body => body;

        /// <summary>속의 높이. 0 이면 판이 화면 아래까지 내려온다.</summary>
        public float Want { set { want = value; Fit(); } }

        protected override void OnRectTransformDimensionsChange() => Fit();

        private void Fit()
        {
            if (body == null || fitting) return;
            fitting = true;
            float full = ((RectTransform)sheet.parent).rect.height - top - bottom;
            float scale = Mathf.Clamp(Mathf.Min((sheet.rect.width - side * 2f) / wide, (full - pad * 2f) / least), 0.3f, 1f);
            float tall = want > 0f ? Mathf.Min(full, want * scale + pad * 2f) : full;
            sheet.sizeDelta = new Vector2(sheet.sizeDelta.x, tall);
            body.localScale = new Vector3(scale, scale, 1f);
            body.sizeDelta = new Vector2(wide, (tall - pad * 2f) / scale);
            fitting = false;
        }
    }
}
