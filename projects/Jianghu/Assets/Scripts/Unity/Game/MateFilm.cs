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
            /// <summary>찌르기 · 베기(위에서 비스듬히) · 올려(아래에서 위로) · 가로 · 내려(머리 위에서 곧게) · 헛칼(보여 주기만 하고 맞지 않는다) · 던짐(병기 하나가 먼저 날아가 박힌다) · 여섯(여섯 자루가 적들의 둘레에 박혀 발을 묶는다) · 섬광(칼을 반 뼘만 뽑은 흰빛이 싸움터를 가로지른다) · 멈춤(때리려다 그친다. 돌보는 사람의 것이다).</summary>
            public string Way;
            public Vector2 Seat;
            /// <summary>땅에서 들린 높이. 적이 선 데까지 몸을 던지는 칼만 적는다.</summary>
            public float Lift;
            public string Voice;
            public bool Thrown => Way == "던짐" || Way == "여섯";
            /// <summary>몸은 움직이지만 피해가 터지지 않는 칼.</summary>
            public bool Feint => Way == "헛칼" || Thrown;
            /// <summary>눈에 안 보이게 지나친다. 닿는 초에는 이미 적의 뒤에 있고, 상처는 한 박자 늦게 터진다.</summary>
            public bool Swift;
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
            /// <summary>고요하게 벤 사람이 입을 열 때 곡과 함께 돌아오는 소리. 없으면 빈 글이다.</summary>
            public string Words;
            /// <summary>칼이 끝난 뒤 돌아와 서는 높이와 왼쪽 자리. 없으면 마지막 칼의 자리에 머문다.</summary>
            public Vector2? Back;
            /// <summary>내려앉은 채 숨을 고르는 자리. 앞의 기합이 다 가신 뒤에 일어선다.</summary>
            public float Rest;
            public readonly List<Cut> Cuts = new List<Cut>();
        }

        /// <summary>던짐 · 멈춤으로 시작하는 영상의 앞머리(초). 이름이 찍히는 동안 아주 느리게 넘긴다.</summary>
        public const float Hush = 0.25f;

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
                var marks = new Marks { Aura = aura, Blow = said[1], Leaves = said[2], Air = said[3].StartsWith("고요") ? "" : said[3], Words = said[3].StartsWith("고요 ") ? said[3].Substring(3) : "", Near = Pair(said[4]) };
                for (int i = 5; i < said.Length; i++)
                {
                    string[] word = said[i].Split(' ');
                    if (word[0] == "섬") { marks.Back = new Vector2(Number(word[1]), Number(word[2])); if (word.Length > 3) marks.Rest = Number(word[3]); continue; }
                    marks.Cuts.Add(new Cut { Moves = Number(word[0]), Meets = Number(word[1]), Way = word[2], Seat = new Vector2(Number(word[3]), Number(word[4])), Voice = word[5], Swift = word[word.Length - 1] == "순간", Lift = word.Length > 6 && word[6] != "순간" ? Number(word[6]) : 0f });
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

        /// <summary>마지막 자세에 닿았는가.</summary>
        public bool Settled => at >= film.Length - 0.42f;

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

        /// <summary>제자리에서 사라져 그 번째 칼의 자리에 나타난다. 지나간 길에 잔상만 남는다.</summary>
        /// <param name="pose">잔상의 자세(초).</param>
        /// <param name="arrive">나타날 때의 자세(초).</param>
        public void Leap(float number, float pose, float arrive, float seconds)
        {
            Vector3 from = SeatAt(zoom), until = SeatAt(number);
            Rect window = film.Seek(pose).Window;
            for (int i = 0; i < Ghosts; i++)
            {
                float along = (i + 0.5f) / Ghosts;
                RawImage ghost = InkUi.Picture(transform.parent, "Ghost", film.Sheet);
                ghost.raycastTarget = false;
                ghost.transform.SetSiblingIndex(transform.GetSiblingIndex());
                ghost.uvRect = window;
                ghost.color = Color.clear;
                Seat(ghost.gameObject, Vector3.Lerp(from, until, along), 0f);
                ghosts.Add((ghost, along * seconds, along));
            }
            passing = 0f;
            passes = Mathf.Max(0.01f, seconds);
            zoom = zoomTo = number;
            at = to = arrive;
        }

        private const int Ghosts = 6;
        private const float GhostStays = 0.26f;
        private readonly List<(RawImage image, float born, float along)> ghosts = new List<(RawImage, float, float)>();
        private float passing = -1f, passes;

        /// <summary>잔상은 지나간 차례로 떠올라 차례로 스러진다. 다 지나가기 전에는 몸이 보이지 않는다.</summary>
        private bool Passing(float step)
        {
            if (passing < 0f) return false;
            passing += step;
            foreach ((RawImage image, float born, float along) in ghosts)
            {
                float left = passing < born ? 0f : 1f - Mathf.Clamp01((passing - born) / GhostStays);
                Color tint = Color.Lerp(marks.Aura, Color.white, 0.45f * along);
                image.color = new Color(tint.r, tint.g, tint.b, (0.3f + 0.4f * along) * left * left);
            }
            return passing < passes;
        }

        private void OnDestroy()
        {
            foreach ((RawImage image, float _, float _) in ghosts) if (image != null) Destroy(image.gameObject);
        }

        private void Update()
        {
            float step = Tick.Step;
            clock += step;
            at = Mathf.MoveTowards(at, to, step * speed);
            zoom = Mathf.MoveTowards(zoom, zoomTo, step * zoomSpeed);
            Lay();
            float seen = Mathf.Clamp01(clock / 0.25f);
            if (leaving >= 0f) { leaving += step; seen *= 1f - Mathf.Clamp01(leaving / leaveSeconds); }
            body.color = new Color(1f, 1f, 1f, Passing(step) ? 0f : seen);
            if (leaving >= leaveSeconds) Destroy(gameObject);
        }

        private void Lay()
        {
            // 들어올 때 왼쪽에서 조금 미끄러진다.
            Seat(gameObject, SeatAt(zoom), -110f * Mathf.Pow(1f - Mathf.Clamp01(clock / 0.3f), 3f));
            body.uvRect = film.Seek(at).Window;
        }

        private void Seat(GameObject who, Vector3 seat, float slide) => InkUi.Pin(who, 0f, 0f, seat.y + slide, seat.z - 14f, seat.x * film.Aspect, seat.x, 0f, 0f);

        /// <summary>높이 · 왼쪽 · 들린 높이.</summary>
        private Vector3 SeatAt(float zoom)
        {
            Vector3 seat = marks.Near;
            for (int i = 0; i < marks.Cuts.Count; i++) seat = Vector3.Lerp(seat, new Vector3(marks.Cuts[i].Seat.x, marks.Cuts[i].Seat.y, marks.Cuts[i].Lift), Mathf.SmoothStep(0f, 1f, zoom - i));
            if (marks.Back is Vector2 back) seat = Vector3.Lerp(seat, back, Mathf.SmoothStep(0f, 1f, zoom - marks.Cuts.Count));
            return seat;
        }
    }
}
