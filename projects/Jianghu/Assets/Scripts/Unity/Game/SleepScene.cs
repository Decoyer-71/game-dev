using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>하룻밤. 누워 숨 쉬고, 창이 밝고, 일어나 기지개를 켠다. 누르면 바로 아침이다.</summary>
    internal sealed class SleepScene : GameScreen
    {
        private const int Poses = 5;

        private readonly RawImage morning, body;
        private readonly CanvasGroup veil;
        private readonly float mat;

        public SleepScene(GameApp app, bool inn) : base(app, "Sleep")
        {
            string where = inn ? "room" : "camp";
            mat = inn ? 0.396f : 0.350f;            // 잠자리의 높이(아래에서)
            veil = Root.gameObject.AddComponent<CanvasGroup>();
            InkUi.Place(InkUi.Fill(Root, "Dark", Color.black, true).gameObject, 0, 0, 1, 1);
            Full(where + "_night");
            morning = Full(where + "_morning");
            morning.color = new Color(1f, 1f, 1f, 0f);
            Texture2D strip = Resources.Load<Texture2D>("Rest/sleep_" + app.HeroSelf);
            body = InkUi.Picture(Root, "Body", strip);
            body.enabled = strip != null;
            Pose(0);
        }

        private RawImage Full(string name)
        {
            RawImage picture = InkUi.Picture(Root, name, Resources.Load<Texture2D>("Rest/" + name));
            InkUi.Place(picture.gameObject, 0, 0, 1, 1);
            return picture;
        }

        /// <summary>한 칸의 이불 밑줄(아래에서 24.7%)이 잠자리에 닿게 놓는다.</summary>
        private void Pose(int index)
        {
            const float tall = 800f, seat = 0.247f;
            if (body.texture == null) return;
            body.uvRect = new Rect(index / (float)Poses, 0f, 1f / Poses, 1f);
            float wide = tall * body.texture.width / Poses / body.texture.height;
            RectTransform at = InkUi.Pin(body.gameObject, index < 3 ? 0.475f : 0.5f, mat, 0, 0, wide, tall);
            at.pivot = new Vector2(0.5f, seat);
            at.anchoredPosition = Vector2.zero;
        }

        private static bool Hurried => Press.Go() || Press.Back() || Input.GetMouseButtonDown(0);

        /// <param name="wake">창이 밝는 순간에 하는 일 — 실제로 하루가 지난다.</param>
        public IEnumerator Run(System.Action wake)
        {
            Sound.Ambience("night");
            for (float t = 0f; t < 0.7f; t += Tick.Step) { veil.alpha = t / 0.7f; yield return null; }
            veil.alpha = 1f;
            for (float t = 0f; t < 3.0f; t += Tick.Step)
            {
                Pose((int)(t / 1.0f) % 2);
                if (t > 0.2f && Hurried) break;
                yield return null;
            }
            wake();
            for (float t = 0f; t < 1.6f; t += Tick.Step)
            {
                morning.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, t / 1.6f));
                if (t > 0.2f && Hurried) break;
                yield return null;
            }
            morning.color = Color.white;
            Sound.Play("heal", 0.6f);
            foreach ((int pose, float seconds) in new[] { (2, 0.8f), (3, 0.8f), (4, 1.3f), (3, 0.5f) })
            {
                Pose(pose);
                bool skip = false;
                yield return null;
                for (float t = 0f; t < seconds && !skip; t += Tick.Step) { skip = Hurried; yield return null; }
                if (skip) break;
            }
            yield return App.Cover();
        }
    }
}
