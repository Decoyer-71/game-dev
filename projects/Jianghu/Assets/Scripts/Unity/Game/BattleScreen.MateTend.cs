using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 때리지 않는 절대비기 — 돌보는 사람의 영상. 큰 몸이 왼쪽에 서고, 그 앞에 우리 편이 선다. 손이 닿으면 온기가 가까운 사람부터 차례로 번진다. 2026-12-26.
    /// 고요하던 싸움터에 눈이 내리고, 온기가 닿은 자리부터 눈이 멎는다.
    /// </summary>
    internal sealed partial class BattleScreen
    {
        private IEnumerator MateTend(int index, MateFilm.Marks marks, string named, string under)
        {
            Side mate = mates[index];
            Color aura = marks.Aura;
            MateFilm.Cut hand = marks.Cuts[marks.Cuts.Count - 1];
            Unskip();
            hud.HideCallout();
            Bare(true);
            if (Root.Find(nameof(FormationBanner)) is Transform sets) Object.Destroy(sets.gameObject);
            tally.Show(false);
            Sound.Still(0.1f, 0.35f / Pace);          // 치지 않는 절초라 목소리를 받쳐 줄 타격음이 없다. 곡과 바람을 크게 남긴다
            App.StartCoroutine(App.Stage.Mute(0.55f, 0.3f));

            // 돌봄을 받을 사람들. 돌보는 사람 자신은 큰 몸이 대신한다.
            List<Side> tended = Ours();
            tended.Remove(mate);
            float near = 0f;
            foreach (Side one in tended) near += one.Actor.Home.x / tended.Count;
            if (tended.Count == 0) near = mate.Actor.Home.x;
            StageShot shot = StageShot.Shoulder(near);
            shot.X -= 0.6f;
            App.Stage.Aim(shot, 0.4f);
            yield return Beat(0.28f);

            MateFilm film = MateFilm.Open(Root, mate.Actor.Look, marks);
            mate.Actor.gameObject.SetActive(false);
            if (marks.Air.Length > 0) Sound.Lay(marks.Air, 0.9f, 0.5f);
            bool snows = marks.Leaves == "눈";
            if (snows) foreach (Side one in tended) Snow(one.Actor.Home, 2.4f / Pace);

            CanvasGroup title = null;
            film.Play(MateFilm.Hush, MateFilm.Hush / 1.2f * Pace);          // 눈 속의 두 손. 이름이 찍히는 동안 숨만 쉰다
            Sound.Voice(mate.Actor.Look, "breath");
            yield return Title(named, aura, 0.07f, made => title = made, true);
            if (title != null)
            {
                Text who = InkUi.Label(title.transform, "Who", under, 32, InkUi.Paper, TextAnchor.LowerRight, true).Outlined();
                InkUi.Pin(who.gameObject, 1f, 1f, -20, 4, 1100, 50, 1f, 0f);
            }
            yield return Till(() => film.At >= MateFilm.Hush - 0.01f);
            film.Play(hand.Moves, Pace);
            for (int i = 0; i < marks.Cuts.Count - 1; i++)
            {
                // 때리려던 주먹. 바람 소리가 나다 말고, 몸이 한 박 멎는다.
                MateFilm.Cut held = marks.Cuts[i];
                yield return Till(() => film.At >= held.Moves);
                film.Zoom(i + 1f, (held.Meets - held.Moves) / Pace);
                Ring("heft", 0.8f, 0.9f);
                Sound.Voice(mate.Actor.Look, held.Voice);
                yield return Till(() => film.At >= held.Meets);
                film.Play(hand.Moves, 0.12f * Pace);
                yield return Hold(skipping ? 0.02f : 0.4f);
                film.Play(hand.Moves, Pace);
            }
            yield return Till(() => film.At >= hand.Moves - 0.12f);
            if (title != null) App.StartCoroutine(Fade(title, 0.2f));
            yield return Till(() => film.At >= hand.Moves);

            film.Play(99f, 0.8f * Pace);
            film.Zoom(marks.Cuts.Count, (hand.Meets - hand.Moves) / Pace);
            Ring("mirage", 0.5f, 0.8f);
            yield return Till(() => film.At >= hand.Meets);
            film.Play(99f, 0.2f * Pace);          // 말하는 동안 붕대 끝만 날린다
            yield return App.Stage.Mute(0f, 0.25f);

            // 온기가 앞 사람부터 번진다. 회복한 수는 그 사람에게 닿을 때 뜬다.
            IReadOnlyList<CombatLogEntry> log = battle.UseAllyFinisher(index);
            var rest = new List<CombatLogEntry>(log);
            tended.Sort((a, b) => a.Actor.Home.x.CompareTo(b.Actor.Home.x));
            Sound.Play("heal", 0.9f, 1f, 0f);
            App.StartCoroutine(Blaze(0.35f, 0.2f));
            foreach (Side one in tended)
            {
                Vector3 chest = one.Actor.Chest;
                Impact.Embrace(one.Actor.Home, aura, 1.6f);
                Impact.Flood(one.Actor.Home + new Vector3(0f, 0.9f, -0.8f), aura, 34f, 6f, 1.1f);
                DotSpell.Cast(marks.Blow, chest, 3.6f, true, ArtLook.Glow, 1.1f);
                Slash.Halo(chest, 1.15f, 0.07f, aura, 0.9f);
                one.Actor.Flash(aura, 0.8f);
                foreach (CombatLogEntry entry in log)
                {
                    if (entry.Kind != CombatLogKind.StatusTick || entry.ActorName != one.Name) continue;
                    ShowTick(one, entry);
                    rest.Remove(entry);
                }
                yield return Beat(0.22f);
            }
            hud.Refresh(false);

            float said = Sound.Voice(mate.Actor.Look, "after") - 0.35f;
            for (float t = 0f; t < Mathf.Max(1f / Pace, said) && !skipping; t += Tick.Step) { Skipped(); yield return null; }
            film.Finish();
            if (marks.Air.Length > 0) Sound.Lay("", 0f, 1.2f);
            film.Leave(0.3f / Pace);
            mate.Actor.gameObject.SetActive(true);
            tally.Show(true);
            Sound.Still(0f, 1.2f);
            Bare(false);
            hud.Refresh(false);
            App.Stage.Aim(StageShot.Battle, 0.4f);
            Unskip();
            yield return Wait(0.3f);
            if (rest.Count > 0) yield return Play(rest, PlainSize);
        }

        /// <summary>한 사람의 둘레에 내리는 눈. 천천히 비껴 떨어진다.</summary>
        private static void Snow(Vector3 feet, float seconds)
        {
            var flake = new Color(0.9f, 0.95f, 1f, 0.9f);
            for (int i = 0; i < 34; i++)
            {
                Vector3 from = feet + new Vector3(Random.Range(-1.3f, 1.3f), Random.Range(0.5f, 2.8f), Random.Range(-0.5f, 0.3f));
                Slash.Line(from, 70f, Random.Range(0.06f, 0.12f), 0.07f, flake, 0.7f, Random.Range(0f, seconds));
            }
        }
    }
}
