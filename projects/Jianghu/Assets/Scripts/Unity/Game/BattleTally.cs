using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>싸움 위에 뜨는 셈 — 마지막으로 맞은 적의 큰 체력 막대(위)와 이어 맞힌 수(오른쪽).</summary>
    internal sealed class BattleTally : MonoBehaviour
    {
        /// <summary>이만큼 이어 맞히면 붙는 말. 맞으면 처음으로 돌아간다.</summary>
        private static readonly (int hits, string word)[] Praise = { (20, "입신"), (12, "신기"), (7, "절묘"), (3, "호쾌") };

        private const int MaxNotes = 4;
        private const float Linger = 3.2f;

        private Gauge gauge;
        private Text foeName, foeHealth, praise, count;
        private RawImage foeFace;
        private CanvasGroup foeGroup, chainGroup;
        private readonly List<(Text text, float born)> notes = new List<(Text, float)>();
        private int chain;
        private float since = 99f;

        public static BattleTally Build(Transform parent)
        {
            var made = InkUi.Group(parent, "Tally").AddComponent<BattleTally>();
            made.Compose();
            return made;
        }

        private void Compose()
        {
            GameObject foe = InkUi.Group(transform, "Foe");
            foeGroup = foe.AddComponent<CanvasGroup>();
            foeGroup.blocksRaycasts = false;
            foeGroup.alpha = 0f;
            InkUi.Pin(foe, 0.5f, 1f, 0, -18, 860, 84, 0.5f, 1f);
            Image frame = InkUi.Panel(foe.transform, "Frame", 0.88f, Cut.Slab);
            frame.raycastTarget = false;
            InkUi.Pin(frame.gameObject, 0f, 0.5f, 0, 0, 84, 84, 0f, 0.5f);
            var faceGo = new GameObject("Face", typeof(RectTransform));
            faceGo.transform.SetParent(frame.transform, false);
            foeFace = faceGo.AddComponent<RawImage>();
            foeFace.raycastTarget = false;
            InkUi.Place(faceGo, 0, 0, 1, 1, 6, 6, 6, 6);
            foeName = InkUi.Label(foe.transform, "Name", "", 27, InkUi.Paper, TextAnchor.LowerLeft, true).Outlined();
            InkUi.Pin(foeName.gameObject, 0f, 1f, 98, -4, 500, 38, 0f, 1f);
            foeHealth = InkUi.Label(foe.transform, "Rest", "", 24, InkUi.Paper, TextAnchor.LowerRight, true).Outlined();
            InkUi.Pin(foeHealth.gameObject, 1f, 1f, -6, -4, 220, 38, 1f, 1f);
            gauge = Relics.Vessel(foe.transform, "Long", VesselKind.Brush, InkUi.Blood, 772f, out _, 42f);
            InkUi.Pin(gauge.gameObject, 0f, 0f, 90, 0, 772, 42, 0f, 0f);

            GameObject right = InkUi.Group(transform, "Chain");
            chainGroup = right.AddComponent<CanvasGroup>();
            chainGroup.blocksRaycasts = false;
            chainGroup.alpha = 0f;
            InkUi.Pin(right, 1f, 0.5f, -34, 110, 320, 260, 1f, 0.5f);
            praise = InkUi.Label(right.transform, "Praise", "", 54, InkUi.Gold, TextAnchor.MiddleRight, true).Outlined();
            InkUi.Pin(praise.gameObject, 1f, 1f, 0, -66, 320, 66, 1f, 0f);           // 위로만 커진다 — 아래의 수를 덮지 않는다
            count = InkUi.Label(right.transform, "Count", "", 40, InkUi.Paper, TextAnchor.MiddleRight, true).Outlined();
            InkUi.Pin(count.gameObject, 1f, 1f, 0, -64, 320, 48, 1f, 1f);
        }

        /// <summary>적의 체력 막대를 띄운다. 다른 적이면 사람을 바꾼다.</summary>
        public void Foe(string who, string look, int health, int max, bool now = false)
        {
            bool fresh = foeName.text != who;
            if (fresh)
            {
                foeName.text = who;
                Texture2D bust = Resources.Load<Texture2D>("Portraits/" + look);
                foeFace.transform.parent.gameObject.SetActive(bust != null);
                foeFace.texture = bust;
                if (bust != null) foeFace.uvRect = FaceOf(bust);
            }
            gauge.Set(health / (float)max, fresh || now);
            foeHealth.text = Mathf.Max(0, health) + " / " + max;
            foeGroup.alpha = 1f;
        }

        private static Dictionary<string, Vector2> faces;

        /// <summary>흉상에서 얼굴이 있는 네모. 얼굴의 자리는 AgentScripts/dots/find_faces.py 가 재어 <c>Resources/Ui/faces.txt</c> 에 적는다.</summary>
        internal static Rect FaceOf(Texture2D bust)
        {
            if (faces == null)
            {
                faces = new Dictionary<string, Vector2>();
                foreach (string line in Resources.Load<TextAsset>("Ui/faces").text.Split('\n'))
                {
                    string[] f = line.Trim().Split(' ');
                    if (f.Length == 3) faces[f[0]] = new Vector2(float.Parse(f[1], CultureInfo.InvariantCulture), float.Parse(f[2], CultureInfo.InvariantCulture));
                }
            }
            Vector2 at = faces.TryGetValue(bust.name, out Vector2 found) ? found : new Vector2(0.6f, 0.61f);
            float tall = 0.46f, wide = tall * bust.height / bust.width;
            return new Rect(at.x - wide * 0.5f, at.y - tall * 0.5f, wide, tall);
        }

        /// <summary>한 대 맞혔다.</summary>
        public void Hit(string note = null)
        {
            chain++;
            since = 0f;
            string word = "";
            foreach (var step in Praise) if (chain >= step.hits) { word = step.word; break; }
            if (praise.text != word) { praise.text = word; praise.transform.localScale = Vector3.one * 2f; }
            count.text = chain + " 연격";
            count.transform.localScale = Vector3.one * 1.35f;
            if (!string.IsNullOrEmpty(note)) Note(note);
        }

        private void Note(string text)
        {
            Text line = InkUi.Label(chainGroup.transform, "Note", text, 25, new Color(0.93f, 0.9f, 0.82f), TextAnchor.MiddleRight, true).Outlined();
            notes.Add((line, Time.unscaledTime));
            if (notes.Count > MaxNotes) { Destroy(notes[0].text.gameObject); notes.RemoveAt(0); }
        }

        /// <summary>맞았다. 이어 맞히던 셈이 끊긴다.</summary>
        public void Break() { chain = 0; since = Mathf.Max(since, Linger); }

        /// <summary>살초를 읽는 동안과 싸움이 끝난 뒤에는 걷는다.</summary>
        public void Show(bool on) => gameObject.SetActive(on);

        private void Update()
        {
            float dt = Tick.Step;
            since += dt;
            chainGroup.alpha = chain >= 2 || since < Linger ? Mathf.Clamp01((Linger - since) * 3f) * (count.text.Length > 0 && !count.text.StartsWith("1 ") ? 1f : 0f) : 0f;
            praise.transform.localScale = Vector3.Lerp(praise.transform.localScale, Vector3.one, 1f - Mathf.Exp(-16f * dt));
            count.transform.localScale = Vector3.Lerp(count.transform.localScale, Vector3.one, 1f - Mathf.Exp(-18f * dt));
            for (int i = 0; i < notes.Count; i++)
            {
                float slide = Mathf.Max(0f, 1f - (Time.unscaledTime - notes[i].born) / 0.14f);
                InkUi.Pin(notes[i].text.gameObject, 1f, 1f, slide * 90f, -114 - i * 32, 320, 32, 1f, 1f);
            }
            if (since < Linger || notes.Count == 0) return;
            foreach (var note in notes) Destroy(note.text.gameObject);
            notes.Clear();
        }
    }
}
