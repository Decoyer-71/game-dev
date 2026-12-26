using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 동료의 절대비기 — 제 몸을 담은 큰 도트 영상(<see cref="MateFilm"/>). 고요 → 숨 한 번 → 한 동작 → 닿음 → 멎음. 2026-12-26.
    /// 영상의 한 수가 곧 그 비기의 피해다. 같은 수를 작은 도트로 되풀이하지 않는다. 여러 번 치는 비기도 몸이 움직인 뒤에만 맞는다 — 한 동작이 끝난 자리에서 친 수만큼 잇달아 터지고 마지막이 가장 크다(영상이 열릴 때 첫 수를 넣었더니 베기도 전에 맞은 것으로 보였다).
    /// </summary>
    internal sealed partial class BattleScreen
    {
        /// <summary>「막힘」 글자의 자리. 잇달아 터지는 동안에는 마지막에 한 번만, 숫자를 가리지 않게 옆에 찍는다.</summary>
        private Vector3 dullSpot = Vector3.up * 0.75f;
        private bool dullHushed;

        /// <summary>한 칼에 함께 맞은 적 가운데 몇 번째인가. 붙어 선 적들의 글씨가 겹치지 않게 글은 첫 사람에게만 띄우고 숫자는 옆으로 비킨다.</summary>
        private int among;
        /// <summary>여럿의 피해가 한꺼번에 터지는 동안. 타격음이 겹쳐 찢어지지 않게 하나하나를 낮춘다.</summary>
        private bool crowded;

        private IEnumerator MateStrike(int index, MateFilm.Marks marks, string named, string under)
        {
            Side mate = mates[index];
            Color aura = marks.Aura;
            MateFilm.Cut first = marks.Cuts[0];
            Unskip();
            hud.HideCallout();
            Bare(true);
            if (Root.Find(nameof(FormationBanner)) is Transform sets) Object.Destroy(sets.gameObject);
            tally.Show(false);
            Sound.Still(marks.Cuts[0].Thrown ? Murmur : 1f, 0.35f / Pace);          // 싸움의 소리가 먼저 꺼진다. 말을 하는 사람에게는 줄이기만 한다
            App.StartCoroutine(App.Stage.Mute(0.55f, 0.3f));

            IReadOnlyList<CombatLogEntry> log = battle.UseAllyFinisher(index);
            hud.Refresh(false);
            List<List<CombatLogEntry>> strokes = StrokesOf(BlowsOf(log, mate.Name, out List<CombatLogEntry> rest), battle.AllyAt(index).Secret.Strokes);
            float foe = strokes.Count > 0 ? sides[strokes[strokes.Count - 1][0].TargetName].Actor.Home.x : FrontFoeX();
            StageShot shot = StageShot.Shoulder(foe);
            shot.X -= 1.2f;          // 적을 조금 더 오른쪽에 둔다. 숫자와 이펙트가 병기를 덮지 않는다
            App.Stage.Aim(shot, 0.4f);
            yield return Beat(0.28f);

            MateFilm film = MateFilm.Open(Root, mate.Actor.Look, marks);
            var hidden = new List<DotActor>();
            foreach (Side side in sides.Values) if (side.Ours && side.Actor.gameObject.activeSelf) hidden.Add(side.Actor);
            foreach (DotActor one in hidden) one.gameObject.SetActive(false);          // 큰 몸 뒤에 작은 몸이 겹치지 않는다

            if (marks.Air.Length > 0) Sound.Lay(marks.Air, first.Thrown ? 0.7f : 0.38f, 0.5f);
            else if (first.Thrown) Sound.Lay(marks.Words, 0.7f, 0.4f);          // 말로 여는 사람은 그 말에도 바탕을 깐다. 목소리만 남으면 녹음실처럼 들린다

            // 숨 한 번. 이름은 몸이 움직이기 전에 걷힌다 — 한 수를 글자가 가리지 않는다.
            CanvasGroup title = null;
            if (first.Thrown) film.Play(MateFilm.Hush, MateFilm.Hush / 1.2f * Pace);          // 뛰기 전에는 웅크리고만 있다. 뛰는 몸은 늦추지 않는다
            else film.Play(first.Moves, Pace * Mathf.Min(1f, first.Moves / 1.42f));          // 고요가 짧은 영상은 천천히 넘긴다
            Sound.Voice(mate.Actor.Look, "breath");          // 베기 전에 하는 말. 목소리가 없는 사람은 조용히 넘어간다
            yield return Title(named, aura, 0.07f, made => title = made, true);
            if (title != null)
            {
                Text who = InkUi.Label(title.transform, "Who", under, 32, InkUi.Paper, TextAnchor.LowerRight, true).Outlined();
                InkUi.Pin(who.gameObject, 1f, 1f, -20, 4, 1100, 50, 1f, 0f);
            }
            if (first.Thrown)
            {
                yield return Till(() => film.At >= MateFilm.Hush - 0.01f);
                film.Play(first.Moves, Pace);
                Ring("heft", 0.9f, 1.2f);
            }
            yield return Till(() => film.At >= first.Moves - 0.12f);
            if (title != null) App.StartCoroutine(Fade(title, 0.12f));
            yield return Till(() => film.At >= first.Moves);

            // 첫 칼.
            film.Play(99f, 1.1f * Pace);
            film.Zoom(1f, (first.Meets - first.Moves) / Pace);
            Ring("swish_heavy", 1f, first.Way == "찌르기" ? 1.1f : 0.95f);
            Sound.Voice(mate.Actor.Look, first.Voice);
            yield return Till(() => film.At >= first.Meets);
            yield return App.Stage.Mute(0f, 0f);

            // 친 수만큼 잇달아 터진다. 앞의 것도 제대로 터지고, 마지막이 가장 크다. 영상의 칼이 그보다 적으면 남은 것은 마지막 칼의 자리에서 터지고,
            // 적이 먼저 다 쓰러져 칼이 남으면 몸만 마저 움직인다.
            bool glass = marks.Leaves.Contains("유리");
            var glazed = new Dictionary<DotActor, Glass>();
            var pending = new List<List<CombatLogEntry>>();
            int feints = marks.Cuts.FindAll(one => one.Feint).Count, shown = 0, blows = Mathf.Max(strokes.Count + feints, marks.Cuts.Count);
            for (int i = 0; i < blows; i++)
            {
                bool last = i == blows - 1;
                MateFilm.Cut cut = marks.Cuts[Mathf.Min(i, marks.Cuts.Count - 1)];
                float size = last ? 1f : 0.8f, turn = last || i % 2 == 0 ? 1f : -1f;          // 앞뒤의 칼자국은 서로 엇갈린다
                int stroke = i - shown;
                bool lands = !cut.Feint && stroke < strokes.Count;
                if (cut.Feint)
                {
                    // 보여 준 칼은 적의 눈앞에서 흩어진다. 화면이 흔들리지 않아야 다음 칼이 진짜로 보인다.
                    shown++;
                    if (cut.Way == "여섯") Ringed(strokes, aura);
                    else if (cut.Thrown)
                    {
                        // 손을 떠난 병기가 먼저 가서 박힌다. 피해는 몸소 내리꽂을 때 터진다.
                        if (strokes.Count > 0)
                        {
                            DotActor pinned = sides[strokes[0][0].TargetName].Actor;
                            Missile.Throw(Missile.Kind.Knife, pinned.Chest + new Vector3(-3.6f, 2.4f, -0.3f), pinned.Chest, 0.12f, Missile.Fate.Stick, aura, pinned.transform);
                            App.StartCoroutine(Pinned(pinned, aura));
                        }
                        Ring("swish_quick", 1f, 1.15f);
                    }
                    else if (strokes.Count > 0) DotSpell.Cast("mirage_break", sides[strokes[0][0].TargetName].Actor.Chest + new Vector3(-0.8f, 0.3f, 0f), 2.6f, true, Glowing(aura, 0.6f), 0.6f);
                    if (!cut.Thrown) Ring("mirage", 0.7f, 1.2f);
                }
                else
                {
                    App.StartCoroutine(Blaze(last ? 0.75f : 0.4f, last ? 0.16f : 0.1f));
                    App.Stage.Punch(last ? 3.5f : 2f);
                }
                if (marks.Air.Length > 0 && i == blows - 2) Sound.Lay("", 0f, 0.03f);          // 깔리던 소리가 칼 하나에 끊긴다
                if (marks.Air.Length > 0 && last && blows > 1) Sound.Lay(marks.Air, glass ? 0.6f : 1f, 0.05f);          // 그리고 한꺼번에 돌아온다
                if (glass && !last)
                {
                    // 칼이 닿은 자리에서 금이 번지고 적은 굳는다. 피해는 마지막 칼에 한꺼번에 터진다.
                    if (lands)
                    {
                        pending.Add(strokes[stroke]);
                        foreach (CombatLogEntry strike in strokes[stroke])
                        {
                            DotActor body = sides[strike.TargetName].Actor;
                            if (!glazed.TryGetValue(body, out Glass shell)) glazed.Add(body, shell = Glass.Over(body, body.Chest, glazed.Count == 0));
                            Trace(cut.Way, body.Chest, 0.62f, 1f, Color.Lerp(aura, Color.white, 0.35f));
                            Impact.Flood(body.Home + new Vector3(0f, 0.9f, -0.8f), new Color(0.6f, 0.8f, 1f), 30f, 7f, 0.25f);
                        }
                    }
                    foreach (Glass shell in glazed.Values) shell.Crack(i == 0 ? 0.42f : 1f);
                    Ring("glass_crack", 0.8f, i == 0 ? 1.12f : 0.9f);
                    lands = false;
                }
                else if (glass)
                {
                    foreach (KeyValuePair<DotActor, Glass> one in glazed)
                    {
                        one.Value.Burst();
                        Vector3 heart = one.Key.Chest;
                        Trace(cut.Way, heart, 1f, 1f, aura);
                        Impact.Cloud(heart + Vector3.forward * 0.4f, aura, 4.2f, 0.6f);
                        Impact.Flood(one.Key.Home + new Vector3(0f, 0.7f, -0.7f), Color.Lerp(aura, Color.white, 0.4f), 120f, 14f, 0.6f);
                        Slash.Halo(heart, 2.6f, 0.06f, Color.white, 0.8f);
                        Impact.Embers(heart, new Color(0.7f, 0.88f, 1.2f), 40, 11f);
                    }
                    Ring("glass_burst", 0.72f, 1f);          // 여럿의 타격음과 겹치는 자리다. 더 키우면 소리가 찢어진다
                    App.Stage.Punch(6f);
                    App.Stage.Shake(0.16f);
                    App.Stage.Split(1f);
                    dullHushed = crowded = true;
                    foreach (List<CombatLogEntry> held in pending)
                    {
                        foreach (CombatLogEntry strike in held) Land(sides[strike.TargetName], strike, 0, 1, Tempo.Quick, true);
                        yield return Hold(skipping ? 0.02f : 0.07f);
                    }
                }
                if (lands)
                {
                    Ring("clang_2", last ? 0.5f : 0.35f, last ? 0.9f : 1.05f);          // 타격음과 겹쳐 소리가 찢어지지 않게 낮춘다
                    Sound.Play("hit_true", last ? 0.55f : 0.4f, last ? 0.85f : 1f);
                }
                dullHushed = !last;
                dullSpot = new Vector3(2.1f, 0.35f, 0f);
                if (lands) foreach (CombatLogEntry strike in strokes[stroke])
                {
                    Side struck = sides[strike.TargetName];
                    Vector3 body = struck.Actor.Chest + new Vector3(last ? 0f : -0.5f, last ? 0f : 0.25f, 0f);
                    Trace(cut.Way, body, size, turn, aura);
                    if (!glass) DotSpell.Cast(marks.Blow, body, GrandSize * 0.8f * size, last, ArtLook.Glow, 0.7f);          // 유리는 깨지는 조각이 곧 이펙트다
                    Slash.Spray(body, 6, 5f, 0.07f, aura, 0.4f);
                    Land(struck, strike, 0, 1, Tempo.Grand, true);
                    among++;
                }
                among = 0;
                dullHushed = crowded = false;
                dullSpot = Vector3.up * 0.75f;
                if (last)
                {
                    if (marks.Back != null) App.StartCoroutine(Return(film, marks.Cuts.Count));
                    break;
                }
                yield return Hold(skipping ? 0.03f : 0.07f);
                if (i + 1 < marks.Cuts.Count)
                {
                    // 몸이 한 번 더 움직인다. 다음 칼이 닿을 때 다음 것이 터진다.
                    MateFilm.Cut next = marks.Cuts[i + 1];
                    if (!cut.Feint) film.Zoom(i + 2f, (next.Meets - film.At) / Pace);
                    yield return Till(() => film.At >= next.Moves);
                    if (next.Swift)
                    {
                        // 웅크린 사람이 사라지고, 적의 뒤에 칼을 다 휘두른 채 서 있다. 적은 한참 뒤에야 베인 줄 안다.
                        Ring("swish_quick", 1f, 1.3f);
                        App.StartCoroutine(Shout(mate.Actor.Look, next.Voice));
                        film.Leap(i + 2f, next.Moves + 0.3f, next.Meets, 0.07f / Pace);
                        yield return Beat(0.07f);
                        film.Play(next.Meets + 0.16f, 1.1f * Pace);
                        yield return Beat(0.16f);
                        film.Play(99f, 0.28f * Pace);          // 다 벤 사람만 내려앉고, 적은 아직 멀쩡히 서 있다
                        yield return Beat(0.6f);
                        film.Play(99f, 0.5f * Pace);
                        continue;
                    }
                    if (next.Way == "섬광")
                    {
                        // 칼자루를 쥔 채 멎는다. 딱 한 번 짤깍 하고, 반 뼘의 빛이 샌다.
                        film.Play(film.At, Pace);
                        yield return Beat(0.45f);
                        Ring("blade_click", 1f, 1.25f);
                        film.Play(99f, Pace);
                    }
                    else Ring("swish_heavy", 0.9f, i + 2 == marks.Cuts.Count ? 0.95f : 1.12f);
                    if (cut.Feint) film.Zoom(i + 2f, (next.Meets - film.At) / Pace);          // 웅크린 동안에는 땅에 붙어 있다가 한 번에 적을 지나친다
                    App.StartCoroutine(Shout(mate.Actor.Look, next.Voice));
                    yield return Till(() => film.At >= next.Meets);
                    if (i + 2 == marks.Cuts.Count) film.Play(marks.Rest > 0f ? marks.Rest : 99f, (first.Thrown ? 0.85f : 0.5f) * Pace);          // 다 벤 뒤는 천천히 — 옷자락이 내려앉고 표정이 번진다
                    continue;
                }
                yield return Beat(0.2f);
                Ring("swish_quick", 0.7f, 1.1f);
                yield return Beat(0.06f);
            }
            yield return Hold(skipping ? 0.04f : 0.16f);

            // 멎음. 옷자락만 뒤늦게 내려앉고, 한 수가 남긴 것이 싸움터에 보인다.
            foreach (List<CombatLogEntry> stroke in strokes)
            {
                Side struck = sides[stroke[0].TargetName];
                if (marks.Leaves == "금") Slash.Line(struck.Actor.Home + new Vector3(-0.4f, 0.05f, -0.2f), 0f, 3.4f, 0.09f, aura, 2.2f);
                else if (marks.Leaves == "발자국")
                {
                    // 소리 없던 사람이 남긴 단 하나의 발소리와 발자국.
                    if (stroke != strokes[strokes.Count - 1]) continue;
                    Vector3 step = struck.Actor.Home + new Vector3(0.9f, 0.04f, -0.25f);
                    Ring("step_hall", 1f, 0.85f);
                    Slash.Ring(step, 1.3f, 0.07f, aura, 0.8f);
                    Slash.Line(step, 0f, 0.42f, 0.16f, aura, 2.4f);
                    Slash.Line(step + new Vector3(-0.34f, 0f, 0f), 0f, 0.14f, 0.13f, aura, 2.4f);
                }
                else if (marks.Leaves == "그림자")
                {
                    foreach (CombatLogEntry strike in stroke) Slash.Line(sides[strike.TargetName].Actor.Home + new Vector3(0f, 0.05f, -0.2f), 0f, 2.2f, 0.05f, aura, 1.4f);
                }
                else if (marks.Leaves == "물")
                {
                    if (stroke == strokes[strokes.Count - 1]) Splash(struck.Actor.Home, aura);
                }
                else if (marks.Leaves.EndsWith("비", System.StringComparison.Ordinal))
                {
                    // 맞은 적의 머리 위에만 비가 내린다. 마지막 칼 뒤에 한 번이면 된다.
                    if (stroke == strokes[strokes.Count - 1])
                        foreach (CombatLogEntry strike in stroke) Pour(sides[strike.TargetName].Actor.Home);
                }
                else DotSpell.Cast(marks.Leaves, struck.Actor.Chest + new Vector3(strokes.Count > 1 && stroke == strokes[0] ? -0.9f : 0.2f, 0.2f, 0f), 3.4f, true, ArtLook.Glow, 1.4f);
                yield return Beat(0.12f);
            }
            if (marks.Cuts.Count > 1) yield return Beat(0.5f);          // 여러 칼을 벤 사람은 기합이 그치고 표정이 번질 틈을 둔다
            if (marks.Rest > 0f)
            {
                yield return Till(() => shouting <= 0.35f);          // 기합의 울림이 가시는 동안 웅크려 숨을 고르고
                film.Play(99f, 0.85f * Pace);
                if (marks.Leaves == "그림자") Ring("blade_click", 0.9f, 1f);          // 뽑다 만 칼을 도로 넣고 일어선다
            }
            if (first.Thrown) yield return Till(() => film.Settled);          // 제자리에 선 뒤에 부른다
            yield return Till(() => shouting <= 0.2f);          // 두 목소리가 겹치지 않게
            if (marks.Words.Length > 0)
            {
                // 칼과 발소리는 고요 속에 두고, 말에는 곡과 밤소리를 깔아 준다. 목소리만 남으면 녹음실처럼 들린다.
                Sound.Still(Murmur, 0.5f / Pace);
                Sound.Lay(marks.Words, 0.7f, 0.4f);
                yield return Beat(0.35f);
            }
            float said = Sound.Voice(mate.Actor.Look, "after") - 0.35f;          // 뒤의 울림은 기다리지 않는다
            float least = (marks.Cuts.Count > 1 ? 0.9f : 0.6f) / Pace;
            for (float t = 0f; t < Mathf.Max(least, said) && !skipping; t += Tick.Step) { Skipped(); yield return null; }          // 말이 끝나기 전에 다음 싸움 소리가 덮지 않게
            film.Finish();
            if (marks.Air.Length + marks.Words.Length > 0) Sound.Lay("", 0f, 1.2f);
            film.Leave(0.25f / Pace);
            tally.Show(true);          // 연격 글자는 창끝이 비켜난 뒤에
            foreach (DotActor one in hidden) if (one != null) one.gameObject.SetActive(true);
            Sound.Still(0f, 1.2f);
            Bare(false);
            hud.Refresh(false);
            App.Stage.Aim(StageShot.Battle, 0.4f);
            Unskip();
            yield return Wait(0.3f);

            if (battle.AllyAt(index).Secret.Rushes) yield return Hastened();          // 먼저 뛴 사람이 부르면 우리 편이 따라 나선다
            if (rest.Count > 0) yield return Play(rest, PlainSize);
        }

        /// <summary>지금 외치는 기합이 끝나기까지 남은 때. 소리는 싸움의 빠르기와 상관없이 흐른다.</summary>
        private float shouting;

        /// <summary>말하는 절초에서 곡과 바탕을 줄이는 깊이. 다 끄면 목소리만 허공에 남는다.</summary>
        private const float Murmur = 0.03f;

        private IEnumerator Shout(string who, string what)
        {
            for (shouting = Sound.Voice(who, what); shouting > 0f; shouting -= Tick.Step) yield return null;
        }

        /// <summary>적에게 몸을 던졌던 사람이 재주를 넘어 제자리로 돌아온다.</summary>
        private IEnumerator Return(MateFilm film, int cuts)
        {
            yield return Beat(0.22f);
            film.Zoom(cuts + 1f, 0.42f / Pace);
            Ring("swish_quick", 0.8f, 0.9f);
        }

        /// <summary>여섯 자루가 하나씩 날아가 적들의 발 둘레에 박히고, 그 안의 그림자를 묶는다. 싸움이 이어질 때까지 박혀 있다.</summary>
        private void Ringed(List<List<CombatLogEntry>> strokes, Color aura)
        {
            var bodies = new List<DotActor>();
            foreach (List<CombatLogEntry> stroke in strokes)
                foreach (CombatLogEntry strike in stroke)
                    if (!bodies.Contains(sides[strike.TargetName].Actor)) bodies.Add(sides[strike.TargetName].Actor);
            if (bodies.Count == 0) return;
            for (int i = 0; i < 6; i++)
            {
                DotActor body = bodies[i % bodies.Count];
                int around = i / bodies.Count, each = Mathf.CeilToInt(6f / bodies.Count);
                float turn = (around + 0.5f) / each * Mathf.PI * 2f;
                Vector3 spot = body.Home + new Vector3(Mathf.Cos(turn) * 1.15f, 0.22f, Mathf.Sin(turn) * 0.45f - 0.15f);
                Missile.Throw(Missile.Kind.Knife, spot + new Vector3(-4.6f, 1.7f, -0.4f), spot, 0.11f, Missile.Fate.Stick, aura, null, i * 0.055f, 0f, 5f);
                App.StartCoroutine(Nailed(spot, aura, 0.11f + i * 0.055f, 1f + 0.05f * i));
            }
            foreach (DotActor body in bodies)
            {
                Slash.Ring(body.Home + new Vector3(0f, 0.04f, -0.2f), 1.25f, 0.05f, aura, 2.6f, 0.42f);
                body.Flash(aura, 0.4f);
            }
        }

        private IEnumerator Nailed(Vector3 spot, Color aura, float when, float pitch)
        {
            yield return Beat(when - 0.08f);
            Ring("swish_quick", 0.6f, 1.2f * pitch);
            yield return Beat(0.08f);
            Ring("clang_2", 0.22f, 1.5f * pitch);
            Slash.Spray(spot, 3, 3f, 0.04f, aura, 0.25f);
        }

        /// <summary>날아온 병기가 박히는 순간의 작은 튐.</summary>
        private IEnumerator Pinned(DotActor body, Color aura)
        {
            yield return Beat(0.12f);
            Ring("clang_2", 0.4f, 1.25f);
            Slash.Spray(body.Chest, 5, 4f, 0.05f, aura, 0.3f);
            body.Flash(aura, 0.5f);
        }

        /// <summary>높은 데서 물로 내리꽂힌 자리 — 물기둥이 솟고, 둥근 물결이 번지고, 물방울이 늦게 떨어진다.</summary>
        private void Splash(Vector3 feet, Color aura)
        {
            var foam = new Color(0.78f, 0.93f, 1f, 0.9f);
            Ring("element_water", 0.8f, 0.9f);
            DotSpell.Cast("water", feet + new Vector3(0f, 1.1f, -0.2f), 4.2f, true, ArtLook.Glow, 1f);
            for (int i = 0; i < 3; i++) Slash.Ring(feet + new Vector3(0f, 0.04f, -0.2f), 1.1f + i * 0.8f, 0.07f, i == 0 ? foam : aura, 0.6f, i * 0.12f);
            for (int i = 0; i < 16; i++)
            {
                float across = Random.Range(-1f, 1f);
                Slash.Line(feet + new Vector3(across, Random.Range(0.6f, 2.4f), -0.25f), 90f - across * 24f, Random.Range(0.5f, 1.3f), 0.05f, foam, 0.35f, i * 0.02f);
            }
        }

        /// <summary>한 사람에게만 쏟아지는 비. 가는 줄이 비스듬히 떨어지고 발밑에 고리가 번진다.</summary>
        private static void Pour(Vector3 feet)
        {
            var rain = new Color(0.72f, 0.82f, 0.95f, 0.75f);
            for (int i = 0; i < 26; i++)
            {
                float across = Random.Range(-1f, 1f), wait = i * 0.045f;
                Slash.Line(feet + new Vector3(across, Random.Range(0.9f, 2.6f), -0.25f), 80f, Random.Range(0.7f, 1.3f), 0.035f, rain, 0.24f, wait);
                if (i % 4 == 0) Slash.Ring(feet + new Vector3(across, 0.04f, -0.2f), Random.Range(0.18f, 0.34f), 0.03f, rain, 0.35f, wait + 0.08f);
            }
        }

        /// <summary>칼이 지나간 자국. 영상의 칼이 가는 길과 같은 쪽으로 난다.</summary>
        private static void Trace(string way, Vector3 body, float size, float turn, Color aura)
        {
            Vector3 beside = body + new Vector3(-2.2f, -0.2f, 0f);
            Vector2 wide = new Vector2(4.2f, 3.4f) * size;
            switch (way)
            {
                case "찌르기":
                    Slash.Line(body, 15f * turn, 11f * size, 0.34f * size, aura, 0.5f);
                    Slash.Line(body, 15f * turn, 11f * size, 0.09f, Color.white, 0.38f);
                    Slash.Ring(body, 1.5f * size, 0.12f, aura, 0.45f);
                    return;
                case "섬광":
                    // 반 뼘에서 샌 빛은 호를 그리지 않는다. 곧은 흰 줄 하나가 끝에서 끝까지 지나간다.
                    Slash.Line(body, 0f, 26f * size, 0.16f, aura, 0.6f);
                    Slash.Line(body, 0f, 26f * size, 0.06f, Color.white, 0.75f);
                    return;
                case "가로":
                    Slash.Arc(body + new Vector3(0f, 0.5f, 0f), new Vector2(5f, 1.1f) * size, -20f, -150f, 0f, 0.44f * size, aura, 0.5f);          // 앞을 오른쪽에서 왼쪽으로 납작하게 훑는다
                    Slash.Line(body, 0f, 10f * size, 0.08f, Color.white, 0.38f);
                    return;
                case "내려":
                    Slash.Arc(beside, new Vector2(4.2f, 4.6f) * size, 100f, -120f, 0f, 0.56f * size, aura, 0.6f);
                    Slash.Line(body, 82f, 10f * size, 0.1f, Color.white, 0.42f);
                    return;
                case "올려":          // 옆에서 위로 솟는다(아래에서 시작하면 땅에 잘린다)
                    Slash.Arc(beside, wide, -15f, 125f, 0f, 0.46f * size, aura, 0.5f);
                    break;
                default:
                    Slash.Arc(beside, wide, 110f * turn, -125f * turn, 0f, 0.46f * size, aura, 0.5f);
                    break;
            }
            Slash.Line(body, 30f * turn, 8f * size, 0.08f, Color.white, 0.38f);
        }

        /// <summary>절초가 친 것만 차례대로 골라낸다. 사이에 끼는 것(출혈 · 중독이 걸렸다는 기록)은 친 뒤에 보일 것으로 돌리고, 같은 사람에게 거듭 걸린 것은 한 번만 남긴다.
        /// ⚠ 앞머리에 잇달아 나온 공격만 읽었더니, 칠 때마다 출혈이 걸리는 절초는 첫 수 뒤가 모두 연출 밖으로 떨어졌다(2026-12-26).</summary>
        private static List<CombatLogEntry> BlowsOf(IReadOnlyList<CombatLogEntry> log, string who, out List<CombatLogEntry> rest)
        {
            var blows = new List<CombatLogEntry>();
            rest = new List<CombatLogEntry>();
            foreach (CombatLogEntry entry in log)
            {
                if (entry.Kind == CombatLogKind.Action && entry.ActorName == who && entry.TargetName != who && entry.Note != null && entry.Note.StartsWith("[절초]", System.StringComparison.Ordinal)) { blows.Add(entry); continue; }
                if (entry.Kind == CombatLogKind.StatusTick && entry.Damage == 0) rest.RemoveAll(before => before.Kind == entry.Kind && before.Damage == 0 && before.ActorName == entry.ActorName && before.TargetName == entry.TargetName && before.ArtName == entry.ArtName && before.Note == entry.Note);
                rest.Add(entry);
            }
            return blows;
        }

        /// <summary>친 것을 한 수씩 묶는다. 같은 사람이 다시 맞거나, 한 수가 칠 만큼 쳤으면(앞 수에 쓰러져 다음 적에게 갔을 때) 다음 수다.</summary>
        private static List<List<CombatLogEntry>> StrokesOf(List<CombatLogEntry> blows, int count)
        {
            var strokes = new List<List<CombatLogEntry>>();
            int each = Mathf.Max(1, Mathf.CeilToInt(blows.Count / (float)count));
            foreach (CombatLogEntry entry in blows)
            {
                if (strokes.Count == 0 || strokes[strokes.Count - 1].Count >= each || strokes[strokes.Count - 1].Exists(before => before.TargetName == entry.TargetName)) strokes.Add(new List<CombatLogEntry>());
                strokes[strokes.Count - 1].Add(entry);
            }
            return strokes;
        }
    }
}
