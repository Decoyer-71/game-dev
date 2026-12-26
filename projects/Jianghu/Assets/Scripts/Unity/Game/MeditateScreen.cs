using System.Collections;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 수련의 장면. 나와, 내공을 닦는 동료는 운기조식이다 — 가부좌를 틀고 기운을 하단전에서 정수리까지 한 바퀴 돌린다. 끝에 성공과 대성공이 갈린다.
    /// 무엇이 될지는 <see cref="JourneyState.WillBeGreat"/> 가 정하고 여기서는 보여 주기만 한다. 아무 데나 누르면 끝으로 건너뛴다.
    /// 동료의 초식과 경공은 몸으로 닦는다(<see cref="DrillScene"/>).
    /// </summary>
    internal sealed class MeditateScreen : GameScreen
    {
        private const int Motes = 26;
        private const float Tall = 520f;
        private static readonly Vector2[] Gates = { new Vector2(0f, -70f), new Vector2(0f, 26f), new Vector2(0f, 128f) };       // 하 · 중 · 상

        private readonly RawImage body;
        private readonly Image veil;
        private readonly RawImage[] halo = new RawImage[3], gates = new RawImage[3];
        private readonly RectTransform[] motes = new RectTransform[Motes];
        private readonly Text word, stage;
        private readonly string next, shout;
        private readonly Color tint;
        private readonly bool great;
        private readonly Texture2D still;
        private readonly DrillScene drill;
        private readonly Rect seat;
        private bool hurry;

        /// <param name="deed">수련이 아닌 자리에서 크게 적을 말과 그 아래 한 줄. 비기를 깨칠 때 쓴다.</param>
        public MeditateScreen(GameApp app, Trainee who, LearnedArt art, bool great, (string word, string line)? deed = null) : base(app, "Meditate")
        {
            this.great = great;
            shout = deed?.word ?? (great ? "대성공" : "성공");
            tint = who.Mate != null ? ArtLook.OfSchool(who.Mate.School) : HeroTone.Of(who.Body.Background).Breath;
            InkUi.Place(InkUi.Fill(Root, "Night", new Color(0.02f, 0.02f, 0.035f, 1f), true).gameObject, 0, 0, 1, 1);
            if (who.Mate != null && art.Art.Kind != ArtKind.Internal) drill = new DrillScene(Root, who, art, great);
            for (int i = 0; i < halo.Length && drill == null; i++)
            {
                halo[i] = InkUi.Picture(Root, "Halo", Soft);
                InkUi.Pin(halo[i].gameObject, 0.5f, 0.5f, 0, 10, 100, 100);
            }
            Texture2D strip = drill != null ? null : Resources.Load<Texture2D>("Dots/Lotus/" + (who.Mate != null ? who.Look : app.HeroLook));
            int cells = strip == null ? 1 : Mathf.RoundToInt(strip.width * (float)DotSheet.CellHeight / (strip.height * DotSheet.CellWidth));
            seat = new Rect(cells > 1 ? 1f / cells : 0f, 0f, 1f / cells, 1f);          // 주인공의 띠는 둘째 칸, 동료는 한 칸뿐이다
            still = strip == null && drill == null ? DotSheet.LoadPortrait(who.Look) : null;          // 가부좌 그림이 없는 사람은 흉상으로 앉는다
            body = InkUi.Picture(Root, "Body", strip != null ? strip : still);
            body.enabled = body.texture != null && drill == null;
            if (still != null) InkUi.Pin(body.gameObject, 0.5f, 0.5f, 0, 0, Tall * still.width / still.height, Tall);
            if (strip != null) InkUi.Pin(body.gameObject, 0.5f, 0.5f, 0, -Tall * 0.8f, Tall * strip.width / cells / strip.height * 1.6f, Tall * 1.6f, 0.5f, 0f);
            for (int i = 0; i < Motes && drill == null; i++)
            {
                RawImage mote = InkUi.Picture(Root, "Mote", Soft);
                mote.color = new Color(tint.r, tint.g, tint.b, 0f);
                motes[i] = InkUi.Pin(mote.gameObject, 0.5f, 0.5f, 0, 0, 14, 14);
            }
            for (int i = 0; i < gates.Length && drill == null; i++)
            {
                gates[i] = GrowthView.Icon(Root, (Dantian)(2 - i), who.Look, who.Woman);
                InkUi.Pin(gates[i].gameObject, 0.5f, 0.5f, 330, -150 + i * 150, 110, 110);
            }
            word = InkUi.Label(Root, "Art", art.Art.Name, 34, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Pin(word.gameObject, 0.5f, 1f, 0, -60, 700, 60, 0.5f, 1f);
            stage = InkUi.Label(Root, "Stage", "", 30, InkUi.Gold, TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Pin(stage.gameObject, 0.5f, 1f, 0, -112, 700, 96, 0.5f, 1f);
            int after = who.Body.StageAfterTraining(art, great);
            string gate = Growth.Names[(int)JourneyState.DantianUsedBy(art.Art.Kind)];
            next = deed?.line ?? after + "성 달성" + (!great ? "" : after - art.Stage >= 2 ? "\n한 번에 두 성 · " + gate + " +1" : "\n심득 절반 환급 · " + gate + " +1");
            veil = InkUi.Fill(Root, "Flash", new Color(1f, 1f, 1f, 0f));
            InkUi.Place(veil.gameObject, 0, 0, 1, 1);
        }

        private static Texture2D soft;

        /// <summary>가장자리로 갈수록 스러지는 빛 한 점.</summary>
        internal static Texture2D Soft
        {
            get
            {
                if (soft != null) return soft;
                const int size = 64;
                soft = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Soft", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                var dots = new Color[size * size];
                for (int i = 0; i < dots.Length; i++)
                {
                    float x = (i % size + 0.5f) / size * 2f - 1f, y = (i / size + 0.5f) / size * 2f - 1f, a = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
                    dots[i] = new Color(1f, 1f, 1f, a * a);
                }
                soft.SetPixels(dots);
                soft.Apply();
                return soft;
            }
        }

        public IEnumerator Run()
        {
            const float circle = 3.4f;
            if (drill != null) yield return drill.Run(Skips);
            else Sound.Play("heal", 0.7f, 0.8f);
            int lit = 0;
            for (float t = 0f; t < circle && !hurry && drill == null; t += Tick.Step)
            {
                float p = t / circle;
                Draw(t, Mathf.Lerp(0.35f, 1f, p));
                while (lit < 3 && p > 0.12f + lit * 0.28f) { Sound.Play("cursor", 0.8f, 0.7f + lit * 0.2f); lit++; }
                for (int i = 0; i < 3; i++) Gate(i, Mathf.Clamp01((p - 0.12f - i * 0.28f) * 5f), t);
                if (t > 0.25f && Skips()) hurry = true;
                yield return null;
            }
            for (int i = 0; i < 3 && drill == null; i++) Gate(i, 1f, 0f);
            Sound.Play("finisher", great ? 0.9f : 0.5f, great ? 1f : 1.25f);
            stage.text = next;
            Color ink = great ? InkUi.Gold : InkUi.Paper;
            BrushWord stamp = BrushWord.Write(Root, shout, great ? 220f : 170f, ink, great ? new Color(0.9f, 0.5f, 0.1f) : tint, 0.09f);
            ((RectTransform)stamp.transform).anchoredPosition = new Vector2(-420f, -20f);
            float hold = great ? 2.1f : 1.4f;
            yield return null;
            for (float t = 0f; t < hold; t += Tick.Step)
            {
                veil.color = new Color(great ? 1f : tint.r, great ? 0.9f : tint.g, great ? 0.6f : tint.b, Mathf.Clamp01(1f - t / 0.5f) * (great ? 0.85f : 0.4f));
                if (drill != null) drill.Idle(t);
                else Draw(circle + t * (great ? 2.2f : 1f), great ? 1.7f : 1.1f);
                if (t > 0.5f && Skips()) break;
                yield return null;
            }
        }

        private static bool Skips() => Press.Go() || Press.Back() || Input.GetMouseButtonDown(0);

        private void Gate(int index, float on, float clock)
        {
            gates[index].color = Color.Lerp(new Color(0.35f, 0.35f, 0.4f, 0.5f), Color.white, on);
            gates[index].transform.localScale = Vector3.one * (0.85f + 0.2f * on + 0.03f * Mathf.Sin(clock * 6f) * on);
        }

        private void Draw(float clock, float force)
        {
            // 두 손을 모으고 앉은 채 숨만 고른다. 들이쉬면 가슴이 차오르고 내쉬면 가라앉는다. 손을 휘젓지 않는다.
            float breath = Mathf.Sin(clock * Mathf.PI * 2f / 1.7f - 0.9f);
            if (still == null) body.uvRect = seat;
            body.transform.localScale = new Vector3(1f - 0.007f * breath, 1f + 0.014f * breath, 1f);
            for (int i = 0; i < halo.Length; i++)
            {
                float beat = (clock * 0.5f + i / (float)halo.Length) % 1f;
                float size = Mathf.Lerp(360f, 1150f, beat) * Mathf.Lerp(0.7f, 1.2f, force - 0.35f) * (1f + 0.08f * breath);
                halo[i].rectTransform.sizeDelta = new Vector2(size, size);
                halo[i].color = new Color(tint.r, tint.g, tint.b, 0.42f * Mathf.Sin(beat * Mathf.PI) * Mathf.Min(1.3f, force));
            }
            // 기운의 알갱이가 몸으로 빨려 들어 단전을 타고 오른다
            for (int i = 0; i < motes.Length; i++)
            {
                float life = (clock * 0.55f + i * 0.618f) % 1f, turn = i * 2.399f + clock * 0.7f;
                Vector2 far = new Vector2(Mathf.Cos(turn) * 520f, Mathf.Sin(turn) * 330f);
                Vector2 near = Vector2.Lerp(Gates[0], Gates[2], (life - 0.55f) / 0.45f);
                motes[i].anchoredPosition = life < 0.55f ? Vector2.Lerp(far, Gates[0], Mathf.SmoothStep(0f, 1f, life / 0.55f)) : near;
                motes[i].GetComponent<RawImage>().color = new Color(Mathf.Lerp(tint.r, 1f, 0.4f), Mathf.Lerp(tint.g, 1f, 0.4f), Mathf.Lerp(tint.b, 1f, 0.4f), Mathf.Sin(life * Mathf.PI) * Mathf.Min(1f, force));
            }
        }
    }
}
