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
        private readonly Texture2D lying, rising;
        private readonly CanvasGroup veil;
        private readonly float mat, pillow;
        private readonly bool inn;

        public SleepScene(GameApp app, bool inn) : base(app, "Sleep")
        {
            string where = inn ? "room" : "camp";
            this.inn = inn;
            mat = inn ? 0.396f : 0.350f;            // 잠자리의 높이(아래에서)
            pillow = inn ? 0.446f : 0.478f;         // 머리가 베개에 놓이는 몸 가운데
            veil = Root.gameObject.AddComponent<CanvasGroup>();
            InkUi.Place(InkUi.Fill(Root, "Dark", Color.black, true).gameObject, 0, 0, 1, 1);
            Full(where + "_night");
            morning = Full(where + "_morning");
            morning.color = new Color(1f, 1f, 1f, 0f);
            lying = Resources.Load<Texture2D>("Rest/nap_" + app.HeroSelf);
            rising = Resources.Load<Texture2D>("Rest/sleep_" + app.HeroSelf);
            body = InkUi.Picture(Root, "Body", lying);
            body.enabled = lying != null && rising != null;
            Pose(0);
        }

        private RawImage Full(string name)
        {
            RawImage picture = InkUi.Picture(Root, name, Resources.Load<Texture2D>("Rest/" + name));
            InkUi.Place(picture.gameObject, 0, 0, 1, 1);
            return picture;
        }

        /// <summary>누운 두 장과 일어나는 세 장. 잠자리(침상 620)에 몸 길이가 들어가고, 앉은 키의 머리도 누운 머리와 같은 크기다.
        /// 일어나는 그림은 이불 밑줄(아래에서 24.7%)이 잠자리에 닿게 놓는다.</summary>
        private void Pose(int index)
        {
            if (!body.enabled) return;
            if (index < 2)
            {
                body.texture = lying;
                body.uvRect = new Rect(index * 0.5f, 0f, 0.5f, 1f);
                float length = 500f;
                RectTransform bed = InkUi.Pin(body.gameObject, pillow, mat, 0, 0, length, length * lying.height / (lying.width * 0.5f));
                bed.pivot = new Vector2(0.5f, 0f);
                bed.anchoredPosition = Vector2.zero;
                return;
            }
            const float tall = 500f, seat = 0.247f;
            body.texture = rising;
            body.uvRect = new Rect(index / (float)Poses, 0f, 1f / Poses, 1f);
            float wide = tall * body.texture.width / Poses / body.texture.height;
            RectTransform at = InkUi.Pin(body.gameObject, index < 3 ? pillow : 0.5f, mat, 0, 0, wide, tall);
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
            // 걸터앉는 그림은 다리가 아래로 드리운다. 땅에 깐 돗자리에서는 이불을 두른 채 앉아 있다가 일어난다.
            foreach ((int pose, float seconds) in inn ? new[] { (2, 0.8f), (3, 0.8f), (4, 1.3f), (3, 0.5f) } : new[] { (2, 2.0f) })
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
