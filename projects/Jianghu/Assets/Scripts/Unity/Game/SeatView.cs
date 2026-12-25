using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 은휴 — 화면 왼쪽 앞에 크게 주저앉아 있다. 졸고, 눈을 뜨고, 앉은 채 베어 올리고, 넣고, 다시 존다.
    /// 그림책은 셋이다. 앉은 것(<c>seat</c>)은 앞으로 넘기면 깨어나고 거꾸로 넘기면 잠든다. 베어 올리는 것(<c>arc</c>)과 넣는 것(<c>sheathe</c>)은
    /// 머리 위의 칼까지 담느라 칸이 넓다. 셋의 원화가 같은 자리에 앉아 있어, 갈아 끼워도 몸이 움직이지 않는다.
    /// </summary>
    internal sealed class SeatView : MonoBehaviour
    {
        /// <summary>넓은 원화의 크기와, 그 안에서 좁은 원화가 놓이는 자리(칸 = 원화의 점).</summary>
        private const float Wide = 2528f, High = 1422f, NarrowWide = 1820f, NarrowHigh = 1024f, NarrowX = 354f, NarrowY = -87f;

        private RawImage body;
        private Reel seat, arc, sheathe, film;
        private DotActor small;
        private float at, to, speed, clock, zoom, zoomTo, zoomSpeed, leaving = -1f, leaveSeconds;

        public static SeatView Open(Transform root, string look, DotActor small)
        {
            Reel seat = Reel.Load(look + "_seat_film", Reel.SeatCell), arc = Reel.Load(look + "_arc_film", Reel.ArcCell), sheathe = Reel.Load(look + "_sheathe_film", Reel.ArcCell);
            if (seat == null || arc == null || sheathe == null) return null;
            RawImage body = InkUi.Picture(root, nameof(SeatView), seat.Sheet);
            body.raycastTarget = false;
            body.transform.SetAsFirstSibling();                 // 글씨와 숫자가 그 위에 온다
            var made = body.gameObject.AddComponent<SeatView>();
            made.body = body; made.seat = seat; made.arc = arc; made.sheathe = sheathe; made.small = small;
            small.gameObject.SetActive(false);
            made.Seat(0f, 0f, 1f);
            made.Update();
            return made;
        }

        /// <summary>앉은 것을 넘긴다. <paramref name="end"/> 가 앞이면 거꾸로 간다.</summary>
        public void Seat(float from, float end, float pace) => Turn(seat, from, end, pace);
        public void Arc(float from, float end, float pace) => Turn(arc, from, end, pace);
        public void Sheathe(float from, float end, float pace) => Turn(sheathe, from, end, pace);

        private void Turn(Reel reel, float from, float end, float pace)
        {
            film = reel; at = from; to = Mathf.Min(end, reel.Length - 0.5f / Reel.Rate); speed = pace;
            body.texture = reel.Sheet;
            Lay();
        }

        public float At => at;
        public bool Done => Mathf.Approximately(at, to);

        /// <summary>건너뛸 때 — 끝 장으로 간다.</summary>
        public void Finish() { at = to; Lay(); }

        /// <summary>0 은 가까이, 1 은 물러나 머리 위의 칼까지 다 보인다.</summary>
        public void Zoom(float amount, float seconds)
        {
            zoomTo = amount;
            zoomSpeed = Mathf.Abs(zoomTo - zoom) / Mathf.Max(0.01f, seconds);
        }

        public void Leave(float seconds)
        {
            leaving = 0f; leaveSeconds = Mathf.Max(0.01f, seconds);
            Restore();
        }

        private void Update()
        {
            float step = Tick.Step;
            clock += step;
            at = Mathf.MoveTowards(at, to, step * speed);
            zoom = Mathf.MoveTowards(zoom, zoomTo, step * zoomSpeed);
            Lay();
            float seen = Mathf.Clamp01(clock / 0.35f);
            if (leaving >= 0f) { leaving += step; seen *= 1f - Mathf.Clamp01(leaving / leaveSeconds); }
            body.color = new Color(1f, 1f, 1f, seen);
            if (leaving >= leaveSeconds) Destroy(gameObject);
        }

        private void Lay()
        {
            float back = Mathf.SmoothStep(0f, 1f, zoom), high = Mathf.Lerp(1290f, 930f, back), dot = high / High;
            // 들어올 때 왼쪽에서 조금 미끄러지고, 그 뒤로는 자리에 붙어 있다.
            float x = Mathf.Lerp(-500f, -200f, back) - 90f * Mathf.Pow(1f - Mathf.Clamp01(clock / 0.35f), 3f), y = -14f;
            if (film == seat) InkUi.Pin(gameObject, 0f, 0f, x + NarrowX * dot, y + NarrowY * dot, NarrowWide * dot, NarrowHigh * dot, 0f, 0f);
            else InkUi.Pin(gameObject, 0f, 0f, x, y, Wide * dot, high, 0f, 0f);
            body.uvRect = film.Seek(at).Window;
        }

        private void Restore() { if (small != null) small.gameObject.SetActive(true); }

        private void OnDestroy() => Restore();
    }
}
