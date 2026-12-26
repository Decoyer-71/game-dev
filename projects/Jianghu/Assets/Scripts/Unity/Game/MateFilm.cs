using System;
using System.Collections.Generic;
using System.Globalization;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 동료 한 사람의 절대비기 — 싸움터 왼쪽 앞에 큰 도트로 서서 멎었다가 한 번 움직인다. 적은 뒤의 싸움터에 그대로 서 있고, 병기가 그 위를 지난다.
    /// 사람마다 다른 것(때 · 빛깔 · 남는 것)은 <c>Cutin/동료.txt</c> 한 줄이다. 사람을 늘릴 때 코드를 고치지 않는다.
    /// </summary>
    internal sealed class MateFilm : MonoBehaviour
    {
        /// <summary>영상 속의 한 칼 — 움직이는 초, 닿는 초, 칼이 가는 길, 그때의 높이와 왼쪽 자리, 그때 내는 목소리.</summary>
        internal sealed class Cut
        {
            public float Moves, Meets;
            /// <summary>찌르기 · 베기(위에서 비스듬히) · 올려(아래에서 위로) · 가로 · 내려(머리 위에서 곧게) · 헛칼(보여 주기만 하고 맞지 않는다) · 던짐(병기 하나가 먼저 날아가 박힌다) · 멈춤(때리려다 그친다. 돌보는 사람의 것이다).</summary>
            public string Way;
            public Vector2 Seat;
            public string Voice;
            public bool Thrown => Way == "던짐";
            /// <summary>몸은 움직이지만 피해가 터지지 않는 칼.</summary>
            public bool Feint => Way == "헛칼" || Thrown;
        }

        /// <summary>표의 한 줄.</summary>
        internal sealed class Marks
        {
            public Color Aura;
            public string Blow, Leaves;
            /// <summary>처음에 선 높이와 왼쪽 자리.</summary>
            public Vector2 Near;
            /// <summary>끊임없이 깔리는 소리. 마지막 칼의 바로 앞 칼에서 뚝 끊겼다가 마지막 칼에서 돌아온다. 없으면 빈 글이다.</summary>
            public string Air;
            public readonly List<Cut> Cuts = new List<Cut>();
        }

        private RawImage body;
        private Marks marks;
        private Reel film;
        private float at, to, speed = 1f, clock, zoom, zoomTo, zoomSpeed, leaving = -1f, leaveSeconds;

        public static Marks MarksOf(string look)
        {
            TextAsset list = Resources.Load<TextAsset>("Cutin/동료");
            if (list == null) return null;
            foreach (string line in list.text.Split('\n'))
            {
                int cut = line.IndexOf(':');
                if (cut < 0 || line.StartsWith("//", StringComparison.Ordinal) || line.Substring(0, cut).Trim() != look) continue;
                string[] said = Array.ConvertAll(line.Substring(cut + 1).Split('/'), word => word.Trim());
                ColorUtility.TryParseHtmlString("#" + said[0], out Color aura);
                var marks = new Marks { Aura = aura, Blow = said[1], Leaves = said[2], Air = said[3] == "고요" ? "" : said[3], Near = Pair(said[4]) };
                for (int i = 5; i < said.Length; i++)
                {
                    string[] word = said[i].Split(' ');
                    marks.Cuts.Add(new Cut { Moves = Number(word[0]), Meets = Number(word[1]), Way = word[2], Seat = new Vector2(Number(word[3]), Number(word[4])), Voice = word[5] });
                }
                return marks;
            }
            return null;
        }

        private static Vector2 Pair(string word)
        {
            string[] two = word.Split(' ');
            return new Vector2(Number(two[0]), Number(two[1]));
        }

        private static float Number(string word) => float.Parse(word, CultureInfo.InvariantCulture);

        public static string SheetOf(string look) => look + "_mate_film";

        public static MateFilm Open(Transform root, string look, Marks marks)
        {
            Reel film = Reel.Load(SheetOf(look), marks.Cuts.Count > 1 ? Reel.TallCell : Reel.ArcCell);          // 여러 번 베는 영상은 칸이 높다
            if (film == null) return null;
            RawImage body = InkUi.Picture(root, nameof(MateFilm), film.Sheet);
            body.raycastTarget = false;
            body.transform.SetAsFirstSibling();          // 글씨와 숫자가 그 위에 온다
            var made = body.gameObject.AddComponent<MateFilm>();
            made.body = body;
            made.film = film;
            made.marks = marks;
            made.Update();
            return made;
        }

        public float At => at;

        /// <summary>이 자리까지 튼다.</summary>
        public void Play(float end, float pace)
        {
            to = Mathf.Min(end, film.Length - 0.5f / Reel.Rate);
            speed = pace;
        }

        /// <summary>건너뛸 때 — 끝 장으로 간다.</summary>
        public void Finish() { at = to = film.Length - 0.5f / Reel.Rate; Lay(); }

        /// <summary>0 은 가까이, 1 부터는 그 번째 칼의 자리다. 병기 끝까지 다 보이게 물러난다.</summary>
        public void Zoom(float amount, float seconds)
        {
            zoomTo = amount;
            zoomSpeed = Mathf.Abs(zoomTo - zoom) / Mathf.Max(0.01f, seconds);
        }

        public void Leave(float seconds) { leaving = 0f; leaveSeconds = Mathf.Max(0.01f, seconds); }

        private void Update()
        {
            float step = Tick.Step;
            clock += step;
            at = Mathf.MoveTowards(at, to, step * speed);
            zoom = Mathf.MoveTowards(zoom, zoomTo, step * zoomSpeed);
            Lay();
            float seen = Mathf.Clamp01(clock / 0.25f);
            if (leaving >= 0f) { leaving += step; seen *= 1f - Mathf.Clamp01(leaving / leaveSeconds); }
            body.color = new Color(1f, 1f, 1f, seen);
            if (leaving >= leaveSeconds) Destroy(gameObject);
        }

        private void Lay()
        {
            Vector2 seat = marks.Near;
            for (int i = 0; i < marks.Cuts.Count; i++) seat = Vector2.Lerp(seat, marks.Cuts[i].Seat, Mathf.SmoothStep(0f, 1f, zoom - i));
            float high = seat.x;
            // 들어올 때 왼쪽에서 조금 미끄러진다.
            float x = seat.y - 110f * Mathf.Pow(1f - Mathf.Clamp01(clock / 0.3f), 3f);
            InkUi.Pin(gameObject, 0f, 0f, x, -14f, high * film.Aspect, high, 0f, 0f);
            body.uvRect = film.Seek(at).Window;
        }
    }
}
