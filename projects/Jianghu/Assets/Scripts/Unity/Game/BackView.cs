using System.Collections;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 등 뒤에서 보는 구도. 화면 왼쪽 앞에 큰 뒷모습이 서고, 무대의 적은 오른쪽 안쪽에 작게 보인다(<see cref="StageShot.Shoulder"/>).
    /// 그림은 <c>Resources/Cutin/&lt;사람&gt;_back_ready</c>(마주 섬) · <c>_back_draw</c>(당김)다. 서 있는 동안 무대의 작은 주인공은 숨긴다.
    /// </summary>
    internal sealed class BackView : MonoBehaviour
    {
        // 아래에 단추가 깔리면 그 위에 서고, 화면이 비면 더 크게 땅끝까지 내려온다.
        private float tall = 700f, feetAt = 196f;
        private const float Side = 330f;

        private RawImage body;
        private Texture ready, drawn;
        private DotActor small;
        private float clock, pushed;
        private bool leaving;

        /// <summary>그림이 없는 사람이면 null.</summary>
        /// <param name="whole">판과 단추가 없어 화면을 다 쓸 수 있는가.</param>
        public static BackView Open(Transform root, string look, DotActor small, bool whole = false)
        {
            var ready = Resources.Load<Texture2D>("Cutin/" + look + "_back_ready");
            if (ready == null) return null;
            RawImage body = InkUi.Picture(root, "BackView", ready);
            body.raycastTarget = false;
            body.transform.SetAsFirstSibling();                 // 판과 단추가 그 위에 온다
            var made = body.gameObject.AddComponent<BackView>();
            made.body = body;
            if (whole) { made.tall = 850f; made.feetAt = 22f; }
            made.ready = ready;
            made.drawn = Resources.Load<Texture2D>("Cutin/" + look + "_back_draw");
            made.small = small;
            small.gameObject.SetActive(false);
            made.Update();
            return made;
        }

        /// <summary>몸을 낮추고 병기를 당긴다.</summary>
        public void Draw()
        {
            if (drawn != null) body.texture = drawn;
            pushed = 1f;
        }

        /// <summary>앞으로 튀어 나가며 사라지고, 작은 주인공이 돌아온다.</summary>
        public void Leave()
        {
            if (leaving) return;
            leaving = true;
            if (small != null) small.gameObject.SetActive(true);
            StartCoroutine(Out());
        }

        private IEnumerator Out()
        {
            Vector2 from = body.rectTransform.anchoredPosition;
            for (float t = 0f; t < 0.14f; t += Time.unscaledDeltaTime)
            {
                float p = t / 0.14f;
                body.rectTransform.anchoredPosition = from + new Vector2(260f, 60f) * (p * p);
                body.transform.localScale = Vector3.one * (1f - 0.35f * p);
                body.color = new Color(1f, 1f, 1f, 1f - p * p);
                yield return null;
            }
            Destroy(gameObject);
        }

        private void Update()
        {
            if (leaving) return;
            clock += Time.unscaledDeltaTime;
            pushed = Mathf.MoveTowards(pushed, 0f, Time.unscaledDeltaTime * 5f);
            float come = Mathf.Clamp01(clock / 0.28f), eased = 1f - Mathf.Pow(1f - come, 3f), breath = Mathf.Sin(clock * 2.1f);
            // 왼쪽 밖에서 미끄러져 들어와 숨을 쉰다. 발은 땅에 붙어 있다.
            InkUi.Pin(gameObject, 0f, 0f, Mathf.Lerp(-360f, Side, eased) - 14f * pushed, feetAt, tall * body.texture.width / body.texture.height, tall * (1f + 0.006f * breath), 0.5f, 0f);
            body.transform.localScale = Vector3.one * (1f + 0.05f * pushed);
            body.color = new Color(1f, 1f, 1f, come);
        }

        private void OnDestroy()
        {
            if (small != null) small.gameObject.SetActive(true);
        }
    }
}
