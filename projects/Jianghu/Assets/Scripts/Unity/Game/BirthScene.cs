using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Display;
using Jianghu.Core.Martial.Morphemes;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 무공이나 구결이 태어나는 장면. 고른 글자가 하나씩 먹으로 떨어지고, 주인공의 기운이 글자들을 한데 끌어모아 터지면 새 이름이 찍힌다.
    /// 누르면 이름이 찍히는 데로 건너뛴다.
    /// </summary>
    internal sealed class BirthScene : GameScreen
    {
        private const int Motes = 40, Frames = 6;

        private readonly IReadOnlyList<Morpheme> letters;
        private readonly string title, under, gains;
        private readonly Color aura;
        private readonly RawImage halo, ring, rays, body;
        private readonly RectTransform[] motes = new RectTransform[Motes];
        private readonly Image flash;
        private readonly Transform words;
        private bool hurry;

        public BirthScene(GameApp app, MartialArt art) : this(app, Invention.LettersOf(art), art.Name, Invention.IsOwn(art) ? "새 무공 창안" : "옛 무공 복원", GainsOf(art)) { }

        private static string GainsOf(MartialArt art)
        {
            var words = new List<string>();
            foreach (StatAxisValue axis in ArtScale.Of(art)) if (words.Count < 4) words.Add(axis.Name + " " + axis.Text);
            return string.Join("     ", words);
        }

        /// <param name="letters">떨어져 한데 모이는 글자들.</param>
        /// <param name="title">터지며 찍히는 이름.</param>
        /// <param name="under">이름 위에 뜨는 말.</param>
        /// <param name="gains">이름 아래에 뜨는 말.</param>
        public BirthScene(GameApp app, IReadOnlyList<Morpheme> letters, string title, string under, string gains) : base(app, "Birth")
        {
            this.letters = letters;
            this.title = title;
            this.under = under;
            this.gains = gains;
            aura = HeroTone.Of(app.State.Background).Birth;
            InkUi.Place(InkUi.Fill(Root, "Night", new Color(0.015f, 0.014f, 0.022f), true).gameObject, 0, 0, 1, 1);
            rays = InkUi.Picture(Root, "Rays", Resources.Load<Texture2D>("Cutin/rays"));
            InkUi.Place(rays.gameObject, 0, 0, 1, 1);
            rays.color = Color.clear;
            halo = InkUi.Picture(Root, "Halo", MeditateScreen.Soft);
            InkUi.Pin(halo.gameObject, 0.5f, 0.5f, 0, -120, 900, 900);
            ring = InkUi.Picture(Root, "Ring", Resources.Load<Texture2D>("Fishing/ring"));
            InkUi.Pin(ring.gameObject, 0.5f, 0.5f, 0, 40, 10, 10);
            ring.color = Color.clear;
            Texture2D strip = Resources.Load<Texture2D>("Dots/Lotus/" + app.HeroLook);
            body = InkUi.Picture(Root, "Body", strip);
            body.enabled = strip != null;
            if (strip != null) InkUi.Pin(body.gameObject, 0.5f, 0f, 0, 6, 460f * strip.width / Frames / strip.height, 460, 0.5f, 0f);
            for (int i = 0; i < Motes; i++)
            {
                RawImage mote = InkUi.Picture(Root, "Mote", MeditateScreen.Soft);
                mote.color = new Color(aura.r, aura.g, aura.b, 0f);
                motes[i] = InkUi.Pin(mote.gameObject, 0.5f, 0.5f, 0, 0, 16, 16);
            }
            words = InkUi.Place(InkUi.Group(Root, "Words"), 0, 0, 1, 1);
            flash = InkUi.Fill(Root, "Flash", new Color(1f, 1f, 1f, 0f));
            InkUi.Place(flash.gameObject, 0, 0, 1, 1);
        }

        private bool Hurried => hurry |= Press.Go() || Press.Back() || Input.GetMouseButtonDown(0);

        /// <summary>기운이 몸 둘레를 돈다. pull 이 1 에 가까울수록 가운데로 말려든다.</summary>
        private void Swirl(float clock, float strength, float pull)
        {
            for (int i = 0; i < Motes; i++)
            {
                float a = i * 2.399f + clock * (1.6f + i % 5 * 0.2f + pull * 6f), far = Mathf.Lerp(230f + i % 9 * 48f, 12f, pull);
                motes[i].anchoredPosition = new Vector2(Mathf.Cos(a) * far * 1.5f, 40f + Mathf.Sin(a) * far * 0.62f);
                motes[i].localScale = Vector3.one * (0.6f + i % 4 * 0.5f + pull);
                motes[i].GetComponent<RawImage>().color = new Color(aura.r, aura.g, aura.b, strength * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(clock * 2f + i))));
            }
            halo.color = new Color(aura.r, aura.g, aura.b, strength * (0.26f + 0.06f * Mathf.Sin(clock * 3f)));
            body.uvRect = new Rect((int)(clock * 4f) % Frames / (float)Frames, 0f, 1f / Frames, 1f);
        }

        public IEnumerator Run()
        {
            yield return null;
            Sound.Play("surge", 0.6f, 0.9f);
            float clock = 0f;
            var marks = new List<(Text letter, float x)>();
            const float step = 300f;
            for (int i = 0; i < letters.Count && !hurry; i++)
            {
                float x = (i - (letters.Count - 1) * 0.5f) * step;
                Text letter = InkUi.Label(words, "Letter", letters[i].Hanja.ToString(), 210, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined(6f);
                InkUi.Pin(letter.gameObject, 0.5f, 0.5f, x, 90, 320, 320);
                Text read = InkUi.Label(letter.transform, "Read", letters[i].Korean + "   " + letters[i].Meaning, 27, InkUi.Gold, TextAnchor.MiddleCenter, true).Outlined();
                InkUi.Pin(read.gameObject, 0.5f, 0f, 0, 2, 300, 40);
                marks.Add((letter, x));
                Sound.Play("swish_heavy", 0.9f, 0.85f + i * 0.08f);
                for (float t = 0f; t < 0.62f && !Hurried; t += Tick.Step, clock += Tick.Step)
                {
                    float p = Mathf.Clamp01(t / 0.12f);
                    letter.transform.localScale = Vector3.one * Mathf.Lerp(2.6f, 1f, p * p);
                    letter.color = new Color(InkUi.Paper.r, InkUi.Paper.g, InkUi.Paper.b, p);
                    if (t - Tick.Step < 0.12f && t >= 0.12f) Sound.Play("hit_heavy", 0.55f, 0.8f);
                    words.localPosition = t > 0.12f && t < 0.3f ? (Vector3)(Random.insideUnitCircle * 9f * (0.3f - t) / 0.18f) : Vector3.zero;
                    Swirl(clock, 0.5f + 0.2f * i, 0f);
                    yield return null;
                }
            }
            words.localPosition = Vector3.zero;

            // 글자들이 기운에 말려 한 점으로 모인다.
            if (!hurry) Sound.Play("finisher", 0.9f, 0.8f);
            for (float t = 0f; t < 0.85f && !Hurried; t += Tick.Step, clock += Tick.Step)
            {
                float p = t / 0.85f, k = p * p * p;
                foreach ((Text letter, float x) in marks)
                {
                    letter.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(x, 0f, k), 90f + Mathf.Sin(p * Mathf.PI) * 26f);
                    letter.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.25f, k);
                    letter.color = Color.Lerp(InkUi.Paper, aura, p);
                }
                Swirl(clock, 1f, k);
                yield return null;
            }
            UiFactory.Clear(words);

            // 터진다. 새 이름이 찍힌다.
            Sound.Play("quake", 0.8f, 1.1f);
            Sound.Play("win", 0.6f);
            BrushWord name = BrushWord.Write(words, title, title.Length > 4 ? 190f : 230f, InkUi.Paper, aura, 0.09f);
            ((RectTransform)name.transform).anchoredPosition = new Vector2(0f, 110f);
            Text sub = InkUi.Label(words, "Sub", under, 34, InkUi.Gold, TextAnchor.MiddleCenter, true).Outlined(3f);
            InkUi.Pin(sub.gameObject, 0.5f, 0.5f, 0, 262, 600, 56);
            Text power = InkUi.Label(words, "Power", gains, 27, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Pin(power.gameObject, 0.5f, 0.5f, 0, -40, 1300, 46);
            hurry = false;
            yield return null;
            for (float t = 0f; t < 3.2f; t += Tick.Step, clock += Tick.Step)
            {
                flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - t / 0.45f) * 0.95f);
                float open = Mathf.Clamp01(t / 0.7f);
                ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(100f, 2300f, 1f - (1f - open) * (1f - open));
                ring.color = new Color(aura.r, aura.g, aura.b, 1f - open);
                rays.color = new Color(aura.r, aura.g, aura.b, 0.30f * Mathf.Clamp01(1.4f - t * 0.35f));
                float spread = Mathf.Clamp01(t / 0.6f);
                Swirl(clock * 0.6f, 1f, 1f - spread);
                sub.color = new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, Mathf.Clamp01((t - 0.35f) / 0.3f));
                power.color = new Color(InkUi.Paper.r, InkUi.Paper.g, InkUi.Paper.b, Mathf.Clamp01((t - 0.6f) / 0.3f));
                if (t > 0.5f && Hurried) break;
                yield return null;
            }
        }
    }
}
