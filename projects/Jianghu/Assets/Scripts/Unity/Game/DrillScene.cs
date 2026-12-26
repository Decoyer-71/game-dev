using System;
using System.Collections;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 동료가 몸으로 하는 수련 — 초식은 목인장을 세 번 치고, 경공은 세 번 내달리다 뛰어오른다. 내공은 <see cref="MeditateScreen"/> 의 가부좌다.
    /// 몸은 그 사람의 싸움 시트와 달리는 띠를 쓰고, 자국은 병기가, 빛깔과 무늬는 문파가 정한다(<see cref="ArtLook"/>). 새 동료가 와도 여기는 고치지 않는다.
    /// </summary>
    internal sealed class DrillScene
    {
        private const float Dot = 4f, Floor = -230f, BodyX = -70f, PostX = 176f;
        private const int HitFrame = 5, Ghosts = 4, FxColumns = 4, FxRows = 2;
        private static readonly float[] Paces = { 0.92f, 0.70f, 0.56f };

        private readonly RawImage body;
        private readonly RawImage[] ghosts = new RawImage[Ghosts], post = new RawImage[2], winds = new RawImage[7];
        private readonly RawImage glow, pool;
        private readonly (RawImage at, float born, float span)[] sparks = new (RawImage, float, float)[6];
        private readonly Texture2D sheet, run;
        private readonly Color tint;
        private readonly ArtLook look;
        private readonly LearnedArt art;
        private readonly bool great, flies;
        private float clock, x = BodyX, y = Floor, jolt, force = 0.4f, split;
        private int nextGhost, nextSpark;
        private float ghostAt;

        public DrillScene(Transform root, Trainee who, LearnedArt art, bool great)
        {
            this.art = art;
            this.great = great;
            flies = art.Art.Kind == ArtKind.Movement;
            look = ArtLook.Of(art.Art);
            tint = ArtLook.OfSchool(who.Mate.School);
            sheet = DotSheet.Load(who.Look);
            run = DotSheet.Run(who.Look);

            glow = Picture(root, "Glow", MeditateScreen.Soft, 0f, 20f, 1500f, 900f);
            pool = Picture(root, "Pool", MeditateScreen.Soft, 40f, Floor + 8f, 1100f, 120f);
            Image line = InkUi.Fill(root, "Floor", new Color(tint.r, tint.g, tint.b, 0.35f));
            InkUi.Pin(line.gameObject, 0.5f, 0.5f, 0, Floor, 1240, 3, 0.5f, 0.5f);
            for (int i = 0; i < winds.Length; i++) winds[i] = Picture(root, "Wind", null, 0f, Floor + 60f + i * 62f, 180f + i % 3 * 90f, 3f + i % 2 * 2f);
            Texture2D wood = Resources.Load<Texture2D>("Stage/Fields/dummy");
            for (int i = 0; i < post.Length && !flies && wood != null; i++)
            {
                // 위 토막과 아래 토막. 대성공이면 갈라진다
                post[i] = Picture(root, "Post", wood, PostX, Floor, wood.width * Dot, wood.height * Dot * 0.5f);
                post[i].uvRect = new Rect(0f, i == 0 ? 0f : 0.5f, 1f, 0.5f);
                post[i].rectTransform.pivot = new Vector2(0.5f, 0f);
            }
            for (int i = 0; i < Ghosts; i++) ghosts[i] = Person(root, "Ghost", 0f);
            body = Person(root, "Body", 1f);
            for (int i = 0; i < sparks.Length; i++) sparks[i].at = Picture(root, "Spark", null, 0f, 0f, 1f, 1f);
            Pose(DotMotion.Guard, 0);
            Flow();
        }

        private static RawImage Picture(Transform root, string name, Texture2D texture, float x, float y, float wide, float tall)
        {
            RawImage made = InkUi.Picture(root, name, texture);
            made.raycastTarget = false;
            made.color = Color.clear;
            InkUi.Pin(made.gameObject, 0.5f, 0.5f, x, y, wide, tall);
            return made;
        }

        private RawImage Person(Transform root, string name, float alpha)
        {
            RawImage made = Picture(root, name, sheet, x, y, DotSheet.CellWidth * 2f * Dot, DotSheet.CellHeight * 2f * Dot);
            made.rectTransform.pivot = new Vector2(0.5f, DotSheet.FootMargin / DotSheet.CellHeight);
            made.color = new Color(1f, 1f, 1f, alpha);
            return made;
        }

        // ─────────────── 흐름 ───────────────

        public IEnumerator Run(Func<bool> skip)
        {
            Sound.Play("gather", 0.5f, 1.1f);
            bool Enough() => clock > 0.25f && skip();          // 수련을 누른 그 글쇠에 바로 건너뛰지 않는다
            IEnumerator told = flies ? Dash(Enough) : Strikes(Enough);
            while (told.MoveNext()) yield return told.Current;
        }

        private IEnumerator Strikes(Func<bool> skip)
        {
            for (float t = 0f; t < 0.4f; t += Tick.Step) { Pose(DotMotion.Guard, (int)(t * 12f)); Flow(); if (skip()) yield break; yield return null; }
            for (int blow = 0; blow < Paces.Length; blow++)
            {
                bool last = blow == Paces.Length - 1;
                DotMotion motion = art.Art.Discipline == Discipline.Spear ? blow == 1 ? DotMotion.Slash : DotMotion.Thrust : blow == 1 ? DotMotion.Thrust : DotMotion.Slash;
                int frames = DotSheet.FramesOf(motion), shown = -1;
                for (float t = 0f; t < Paces[blow]; t += Tick.Step)
                {
                    int frame = Mathf.Min(frames - 1, (int)(t / Paces[blow] * frames));
                    if (frame != shown && frame >= HitFrame && shown < HitFrame) { shown = frame; Pose(motion, frame); Hit(motion, last); for (float hold = 0f; hold < (last ? 0.16f : 0.07f); hold += Tick.Step) { Flow(); yield return null; } }
                    shown = frame;
                    x = BodyX + (frame >= HitFrame - 1 && frame < HitFrame + 5 ? 34f : 0f);
                    Pose(motion, frame);
                    if (frame >= HitFrame - 1 && frame <= HitFrame + 2) Trail();
                    Flow();
                    if (skip()) yield break;
                    yield return null;
                }
            }
        }

        private void Hit(DotMotion motion, bool last)
        {
            force = last ? 1.3f : force + 0.25f;
            jolt = last ? 1.6f : 1f;
            Sound.Play(last ? "hit_heavy" : "hit", last ? 0.9f : 0.7f, last ? 0.95f : 1.05f);
            float chest = Floor + 210f;
            Spark("Stage/Fx/" + (motion == DotMotion.Thrust ? look.Thrust : look.Slash), PostX - 40f, chest, last ? 560f : 400f, Color.Lerp(tint, Color.white, 0.45f), 0.45f);
            if (look.Energy != null) Spark("Stage/Fx/" + look.Energy, PostX - 10f, chest, last ? 420f : 300f, Color.white, 0.6f);
            if (look.Edge != null && !last) Spark("Stage/Fx/" + look.Edge, PostX, chest, 320f, Color.white, 0.55f);
            if (last && look.Bloom != null) Spark("Stage/Fx/" + look.Bloom, PostX - 20f, chest + 20f, great ? 720f : 520f, Color.white, great ? 1.1f : 0.8f);
            if (last && great) split = 0.0001f;
        }

        /// <summary>왼쪽에서 오른쪽으로 두 번 스쳐 지나가고, 세 번째에 가운데서 솟구쳤다 내려선다. 갈수록 빠르다.</summary>
        private IEnumerator Dash(Func<bool> skip)
        {
            const float far = 1000f;
            for (int pass = 0; pass < 3; pass++)
            {
                bool last = pass == 2;
                float speed = 1150f + pass * 520f, to = last ? -150f : far;
                x = -far;
                force += 0.2f;
                Sound.Play("dash", 0.6f, 0.95f + pass * 0.12f);
                while (x < to)
                {
                    x += speed * Tick.Step;
                    Stride(pass);
                    Trail();
                    Flow();
                    if (skip()) { x = 0f; yield break; }
                    yield return null;
                }
            }
            Spark("Stage/Fx/dust", x, Floor + 60f, 300f, Color.Lerp(tint, Color.white, 0.6f), 0.5f);
            if (look.Edge != null) Spark("Stage/Fx/" + look.Edge, x, Floor + 160f, 360f, Color.white, 0.55f);
            Sound.Play("swish_heavy", 0.7f, 1.1f);
            const float air = 0.86f;
            for (float t = 0f; t < air; t += Tick.Step)
            {
                float p = t / air;
                x = Mathf.Lerp(-150f, 0f, p);
                y = Floor + 250f * 4f * p * (1f - p);
                Pose(DotMotion.Leap, 2 + Mathf.Min(3, (int)(p * 4f)));
                Trail();
                Flow();
                if (skip()) break;
                yield return null;
            }
            x = 0f; y = Floor;
            force = 1.3f;
            Sound.Play("step", 0.9f, 0.9f);
            Pose(DotMotion.Leap, 6);
            Spark("Stage/Fx/dust", 0f, Floor + 60f, 380f, Color.white, 0.6f);
            if (look.Bloom != null) Spark("Stage/Fx/" + look.Bloom, 0f, Floor + 230f, great ? 760f : 540f, Color.white, great ? 1.1f : 0.8f);
        }

        /// <summary>성공이라는 글자가 뜬 뒤의 숨 고르기.</summary>
        public void Idle(float since)
        {
            x = Mathf.MoveTowards(x, flies ? 0f : BodyX, 240f * Tick.Step);
            y = Floor;
            if (flies && since < 0.35f) Pose(DotMotion.Leap, 7);
            else Pose(DotMotion.Guard, (int)(since * 9f));
            Flow();
        }

        // ─────────────── 그리기 ───────────────

        private void Pose(DotMotion motion, int frame)
        {
            body.texture = sheet;
            body.uvRect = DotSheet.CellUv(sheet, motion, frame % DotSheet.FramesOf(motion));
        }

        private void Stride(int pass)
        {
            if (run == null) { Pose(DotMotion.Walk, (int)(clock * 16f)); return; }
            body.texture = run;
            body.uvRect = DotSheet.RunUv(run, DotMotion.Walk, (int)(Mathf.Repeat(clock * (1f + pass * 0.25f) / DotActor.RunSeconds, 1f) * DotSheet.LifeFrames));
        }

        private void Trail()
        {
            if (clock < ghostAt) return;
            ghostAt = clock + 0.045f;
            RawImage ghost = ghosts[nextGhost++ % Ghosts];
            ghost.texture = body.texture;
            ghost.uvRect = body.uvRect;
            ghost.rectTransform.anchoredPosition = new Vector2(x, y);
            ghost.color = new Color(tint.r, tint.g, tint.b, 0.55f);
        }

        private void Spark(string file, float at, float high, float tall, Color ink, float span)
        {
            Texture2D strip = Resources.Load<Texture2D>(file);
            if (strip == null) return;
            int slot = nextSpark++ % sparks.Length;
            RawImage made = sparks[slot].at;
            made.texture = strip;
            made.color = ink;
            made.rectTransform.sizeDelta = new Vector2(tall * strip.width * FxRows / (strip.height * (float)FxColumns), tall);
            made.rectTransform.anchoredPosition = new Vector2(at, high);
            sparks[slot] = (made, clock, span);
        }

        private void Flow()
        {
            clock += Tick.Step;
            body.rectTransform.anchoredPosition = new Vector2(x, y);
            foreach (RawImage ghost in ghosts) ghost.color = new Color(tint.r, tint.g, tint.b, Mathf.Max(0f, ghost.color.a - Tick.Step * 2.4f));
            foreach ((RawImage at, float born, float span) in sparks)
            {
                float p = span <= 0f ? 1f : (clock - born) / span;
                at.enabled = p < 1f;
                if (p >= 1f) continue;
                int frame = (int)(p * FxColumns * FxRows);
                at.uvRect = new Rect(frame % FxColumns / (float)FxColumns, 1f - (frame / FxColumns + 1f) / FxRows, 1f / FxColumns, 1f / FxRows);
            }
            float breath = 0.5f + 0.5f * Mathf.Sin(clock * 2.4f);
            glow.color = new Color(tint.r, tint.g, tint.b, (0.12f + 0.05f * breath) * Mathf.Min(1.5f, 0.6f + force));
            pool.color = new Color(tint.r, tint.g, tint.b, 0.30f * Mathf.Min(1.4f, 0.5f + force));
            for (int i = 0; i < winds.Length; i++)
            {
                winds[i].rectTransform.anchoredPosition = new Vector2(900f - Mathf.Repeat(clock * (flies ? 1500f : 300f) * (1f + i * 0.13f) + i * 397f, 1800f), winds[i].rectTransform.anchoredPosition.y);
                winds[i].color = new Color(1f, 1f, 1f, flies ? 0.22f : 0.06f);
            }
            jolt = Mathf.Max(0f, jolt - Tick.Step * 3.2f);
            if (post[0] == null) return;
            if (split > 0f) split = Mathf.Min(1f, split + Tick.Step * 1.7f);
            float shake = Mathf.Sin(clock * 62f) * jolt, half = post[0].rectTransform.sizeDelta.y;
            post[0].color = post[1].color = new Color(0.92f, 0.9f, 0.9f, 1f);
            post[0].rectTransform.anchoredPosition = new Vector2(PostX + shake * 5f, Floor);
            // 갈라진 윗토막은 뒤로 넘어가 바닥에 눕는다
            float fall = split * split;
            post[1].rectTransform.anchoredPosition = new Vector2(PostX + shake * 9f + split * 190f, Mathf.Lerp(Floor + half, Floor + 34f, fall) + Mathf.Sin(split * Mathf.PI) * 70f);
            post[1].rectTransform.localRotation = Quaternion.Euler(0f, 0f, -shake * 1.4f - split * 90f);
        }
    }
}
