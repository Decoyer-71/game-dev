using System.Collections;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 싸움 화면 앞에 크게 서는 주인공. 숨 쉬며 마주 서 있다가(<see cref="Reel"/> 의 앞 토막) 병기를 뽑는 데까지 끊기지 않고 이어진다.
    /// 서 있는 동안 무대의 작은 주인공은 숨긴다.
    /// </summary>
    internal abstract class HeroView : MonoBehaviour
    {
        protected RawImage Body;
        protected float Clock, Pushed;
        protected Reel Film;
        private float drawn;
        private DotActor small;
        private bool leaving;

        /// <param name="shot">영상의 이름 — <c>Resources/Cutin/&lt;사람&gt;_&lt;shot&gt;_film</c>. 없으면 null.</param>
        /// <param name="ready">마주 서 있는 토막의 끝, <paramref name="drawn"/> 은 병기를 다 뽑은 자리(영상의 초).</param>
        protected static T Raise<T>(Transform root, string look, string shot, Vector2Int cell, float ready, float drawn, DotActor small) where T : HeroView
        {
            Reel film = Reel.Load(look + "_" + shot + "_film", cell);
            if (film == null) return null;
            RawImage body = InkUi.Picture(root, typeof(T).Name, film.Sheet);
            body.uvRect = film.Play(ready, 1f, ready).Window;
            body.raycastTarget = false;
            body.transform.SetAsFirstSibling();                 // 판과 단추가 그 위에 온다
            T made = body.gameObject.AddComponent<T>();
            made.Body = body;
            made.Film = film;
            made.drawn = drawn;
            made.small = small;
            small.gameObject.SetActive(false);
            return made;
        }

        /// <summary>병기를 뽑는다. 다 뽑은 뒤에는 기운이 일렁이는 채로 버틴다.</summary>
        /// <param name="seconds">뽑는 데 걸리는 시간.</param>
        public void Draw(float seconds)
        {
            Film.Play(drawn, (drawn - Film.At) / seconds, 0.5f);
        }

        /// <summary>영상의 이 자리에 이르렀는가.</summary>
        public bool Reached(float second) => Film.At >= second;

        /// <summary>칼이 터져 나오는 순간 앞으로 밀린다.</summary>
        public void Push() => Pushed = 1f;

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
            Vector2 from = Body.rectTransform.anchoredPosition;
            for (float t = 0f; t < 0.14f; t += Time.unscaledDeltaTime)
            {
                float p = t / 0.14f;
                Go(from, p);
                Body.color = new Color(1f, 1f, 1f, 1f - p * p);
                yield return null;
            }
            Destroy(gameObject);
        }

        private void Update()
        {
            if (leaving) return;
            Clock += Time.unscaledDeltaTime;
            Film.Advance(Time.unscaledDeltaTime);
            Body.uvRect = Film.Window;
            Pushed = Mathf.MoveTowards(Pushed, 0f, Time.unscaledDeltaTime * 5f);
            float come = Mathf.Clamp01(Clock / 0.28f);
            Stand(1f - Mathf.Pow(1f - come, 3f));
            Body.color = new Color(1f, 1f, 1f, come);
        }

        /// <param name="come">들어온 정도(0~1).</param>
        protected abstract void Stand(float come);

        protected abstract void Go(Vector2 from, float share);

        private void OnDestroy()
        {
            if (small != null) small.gameObject.SetActive(true);
        }
    }

    /// <summary>도경 — 등 뒤에서 본다. 화면 왼쪽 앞에 큰 뒷모습이 서고, 적은 오른쪽 안쪽에 작게 보인다(<see cref="StageShot.Shoulder"/>).</summary>
    internal sealed class BackView : HeroView
    {
        // 아래에 단추가 깔리면 그 위에 서고, 화면이 비면 더 크게 땅끝까지 내려온다.
        private float tall = 700f, feetAt = 196f;
        private const float Side = 330f;

        /// <param name="whole">판과 단추가 없어 화면을 다 쓸 수 있는가.</param>
        public static BackView Open(Transform root, string look, DotActor small, bool whole = false)
        {
            BackView made = Raise<BackView>(root, look, "back", Reel.BackCell, 0.55f, 2.6f, small);
            if (made == null) return null;
            if (whole) { made.tall = 850f; made.feetAt = 22f; }
            made.Stand(0f);
            return made;
        }

        protected override void Stand(float come)
        {
            // 왼쪽 밖에서 미끄러져 들어와 숨을 쉰다. 발은 땅에 붙어 있다.
            InkUi.Pin(gameObject, 0f, 0f, Mathf.Lerp(-360f, Side, come) - 14f * Pushed, feetAt, tall * Film.Aspect, tall * (1f + 0.006f * Mathf.Sin(Clock * 2.1f)), 0.5f, 0f);
            Body.transform.localScale = Vector3.one * (1f + 0.05f * Pushed);
        }

        protected override void Go(Vector2 from, float share)
        {
            Body.rectTransform.anchoredPosition = from + new Vector2(260f, 60f) * (share * share);
            Body.transform.localScale = Vector3.one * (1f - 0.35f * share);
        }
    }

    /// <summary>강운 — 제 눈으로 본다. 아래쪽 앞에 칼집을 쥔 두 손이 놓이고, 뽑힌 날에 두 눈이 비친다(<see cref="StageShot.Eyes"/>).</summary>
    internal sealed class DrawView : HeroView
    {
        public static DrawView Open(Transform root, string look, DotActor small)
        {
            DrawView made = Raise<DrawView>(root, look, "draw", Reel.DrawCell, 0.6f, 2.9f, small);
            if (made != null) made.Stand(0f);
            return made;
        }

        protected override void Stand(float come)
        {
            // 아래에서 떠올라 숨결만큼 오르내린다. 화면보다 조금 크게 깔아 소매의 끝이 보이지 않는다.
            InkUi.Pin(gameObject, 0.5f, 0f, 0f, Mathf.Lerp(-420f, -26f, come) + 5f * Mathf.Sin(Clock * 1.9f) + 16f * Pushed, 1680f, 1680f / Film.Aspect, 0.5f, 0f);
            Body.transform.localScale = Vector3.one * (1f + 0.06f * Pushed);
        }

        protected override void Go(Vector2 from, float share)
        {
            // 칼집을 뒤로 젖히며 앞으로 뛰쳐나간다.
            Body.rectTransform.anchoredPosition = from + new Vector2(0f, -240f) * (share * share);
            Body.transform.localScale = Vector3.one * (1f + 0.5f * share);
        }
    }
}
