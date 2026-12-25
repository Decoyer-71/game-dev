using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>하룻밤. 누워 숨 쉬고, 창이 밝고, 몸을 일으켜 걸터앉았다가 기지개를 켠다. 누르면 바로 아침이다.</summary>
    internal sealed class SleepScene : GameScreen
    {
        /// <summary>일어나는 그림의 칸 — 일어나 앉음 · 걸터앉음 · 기지개. bake_people.py 의 rise 와 같은 값이다.</summary>
        private const int Risings = 3, Lyings = 2;
        private const float RiseWide = 200f, RiseTall = 232f, RiseSeat = 48f, NapWide = 172f, Length = 400f;          // 문보다 큰 사람이 되지 않게 방의 문 높이에 맞춘 몸 길이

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
            pillow = inn ? 0.416f : 0.448f;         // 머리가 베개에 놓이는 몸 가운데
            veil = Root.gameObject.AddComponent<CanvasGroup>();
            InkUi.Place(InkUi.Fill(Root, "Dark", Color.black, true).gameObject, 0, 0, 1, 1);
            Full(where + "_night");
            morning = Full(where + "_morning");
            morning.color = new Color(1f, 1f, 1f, 0f);
            lying = Resources.Load<Texture2D>("Rest/nap_" + app.HeroSelf);
            rising = Resources.Load<Texture2D>("Rest/rise_" + app.HeroSelf);
            body = InkUi.Picture(Root, "Body", lying);
            body.enabled = lying != null && rising != null;
            Pose(0);
            wink = InkUi.Fill(Root, "Wink", new Color(0f, 0f, 0f, 0f)).GetComponent<Image>();
            InkUi.Place(wink.gameObject, 0, 0, 1, 1);
        }

        private readonly Image wink;

        /// <summary>숨. 가슴이 오르내리듯 몸이 아주 조금 늘었다 준다.</summary>
        private void Breathe(float clock, float deep, float pace) => body.rectTransform.localScale = new Vector3(1f, 1f + deep * 0.5f * (1f - Mathf.Cos(clock * pace)), 1f);

        /// <summary>눈을 한 번 감았다 뜨는 사이에 자세가 바뀐다.</summary>
        private IEnumerator Blink(int pose)
        {
            const float Shut = 0.13f;
            for (float t = 0f; t < Shut; t += Tick.Step) { wink.color = new Color(0f, 0f, 0f, t / Shut); yield return null; }
            wink.color = Color.black;
            Pose(pose);
            yield return null;
            for (float t = 0f; t < Shut * 2f; t += Tick.Step) { wink.color = new Color(0f, 0f, 0f, 1f - t / (Shut * 2f)); yield return null; }
            wink.color = new Color(0f, 0f, 0f, 0f);
        }

        /// <summary>몸을 일으킨다. 움츠렸다가 조금 넘치게 펴고 제 키로 돌아온다.</summary>
        private IEnumerator Rise(int pose, float low, float seconds)
        {
            for (float t = 0f; t < 0.1f; t += Tick.Step) { body.rectTransform.localScale = new Vector3(1f, 1f - (1f - low) * 0.4f * (t / 0.1f), 1f); yield return null; }
            Pose(pose);
            for (float t = 0f; t < seconds; t += Tick.Step)
            {
                float k = t / seconds, spring = 1f - Mathf.Exp(-6f * k) * Mathf.Cos(k * 7.5f);
                body.rectTransform.localScale = new Vector3(1f, Mathf.LerpUnclamped(low, 1f, spring), 1f);
                yield return null;
            }
            body.rectTransform.localScale = Vector3.one;
        }

        /// <summary>그 자세로 숨 쉬며 머문다. 누르면 넘어간다.</summary>
        private IEnumerator Stay(float seconds, float deep)
        {
            yield return null;
            for (float t = 0f; t < seconds && !hurried; t += Tick.Step) { hurried = Hurried; Breathe(t, deep, 2.6f); yield return null; }
        }

        private bool hurried;

        private RawImage Full(string name)
        {
            RawImage picture = InkUi.Picture(Root, name, Resources.Load<Texture2D>("Rest/" + name));
            InkUi.Place(picture.gameObject, 0, 0, 1, 1);
            return picture;
        }

        /// <summary>누운 두 장과 일어나는 세 장. 잠자리(침상 620)에 몸 길이가 들어가고, 도트의 굵기가 같아 머리 크기도 이어진다.
        /// 일어나는 그림은 엉덩이가 잠자리에 닿게 놓는다. 일어나 앉은 발끝은 누운 발끝과 같은 자리다.</summary>
        private void Pose(int index)
        {
            if (!body.enabled) return;
            if (index < Lyings)
            {
                body.texture = lying;
                body.uvRect = new Rect(index / (float)Lyings, 0f, 1f / Lyings, 1f);
                RectTransform bed = InkUi.Pin(body.gameObject, pillow, mat, 0, 0, Length, Length * lying.height / NapWide);
                bed.pivot = new Vector2(0.5f, 0f);
                bed.anchoredPosition = Vector2.zero;
                return;
            }
            bool abed = index == Lyings;
            const float dot = Length / NapWide;
            body.texture = rising;
            body.uvRect = new Rect((index - Lyings) / (float)Risings, 0f, 1f / Risings, 1f);
            RectTransform at = InkUi.Pin(body.gameObject, abed ? pillow : 0.5f, mat, 0, 0, RiseWide * dot, RiseTall * dot);
            at.pivot = new Vector2(abed ? 1f : 0.5f, RiseSeat / RiseTall);
            at.anchoredPosition = new Vector2(abed ? Length * 0.5f : 0f, 0f);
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
                Pose((int)(t / 1.5f) % 2);
                Breathe(t, 0.035f, 2.1f);
                if (t > 0.2f && Hurried) break;
                yield return null;
            }
            wake();
            for (float t = 0f; t < 1.6f; t += Tick.Step)
            {
                morning.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, t / 1.6f));
                Breathe(t, 0.035f, 2.1f);
                if (t > 0.2f && Hurried) break;
                yield return null;
            }
            morning.color = Color.white;
            yield return Stay(0.6f, 0.035f);          // 볕이 든 뒤에도 잠깐 누워 있다
            Sound.Play("heal", 0.6f);
            if (!hurried) yield return Rise(Lyings, 0.72f, 0.45f);
            // 걸터앉는 그림은 다리가 아래로 드리운다. 땅에 깐 돗자리에서는 이불을 두른 채 앉아 있다가 일어난다.
            yield return Stay(inn ? 1.0f : 2.0f, 0.012f);
            if (inn && !hurried)
            {
                yield return Blink(Lyings + 1);
                yield return Stay(0.7f, 0.012f);
                if (!hurried) yield return Rise(Lyings + 2, 0.93f, 0.5f);
                yield return Stay(1.2f, 0.02f);           // 기지개를 켠 채로 막이 내린다. 도로 앉지 않는다
            }
            yield return App.Cover();
        }
    }
}
