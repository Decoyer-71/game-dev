using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 미리 짜 둔 순서가 적의 자세에 맞아떨어진 한 칼은 느리게 본다(2026-12-25 사용자).
    /// 닿기 직전에 느려지고, 닿는 순간 멎고, 터진 것이 퍼지는 동안 느리다가 제 걸음으로 돌아온다.
    /// </summary>
    internal sealed partial class BattleScreen
    {
        /// <summary>닿기까지와 터진 뒤를 눈으로 보는 시간(초). 배속이어도 조금만 짧다 — 보라고 늦추는 것이다.</summary>
        private const float SlowBefore = 0.42f, SlowDrawn = 0.4f, SlowAfter = 0.5f, SlowBack = 0.22f;

        private static float Long => BattleHud.Fast ? 0.7f : 1f;

        /// <summary>터진 뒤 시간이 흐르는 빠르기.</summary>
        private const float SlowRate = 0.2f;

        /// <summary>우리 편의 허점 공격인가. 절초는 제 연출이 따로 있다.</summary>
        private CombatLogEntry Telling(Side from, List<CombatLogEntry> strikes, string finisher) =>
            from.Ours && finisher == null ? strikes.Find(s => s.LandedHits > 0 && s.Note != null && s.Note.Contains("[허점]")) : null;

        /// <summary>닿기 전 <paramref name="lead"/> 초를 늘여 본다. 카메라가 맞을 사람에게 다가선다.</summary>
        private IEnumerator SlowIn(Side struck, float lead)
        {
            float look = SlowBefore * Long;
            ShowTags(false);
            App.Stage.Aim(StageShot.Lerp(StageShot.Battle, StageShot.CloseOn(struck.Actor.Home.x), 0.5f), look);
            Sound.Play("swish_heavy", 0.9f, 0.62f, 0f);
            Tick.Together = true;
            Time.timeScale = Mathf.Min(Pace, lead / look);
            yield return Wait(lead);
        }

        /// <summary>
        /// 던지는 사람의 것 — 날아가는 동안이 아니라 <b>던지기 직전</b>을 늘인다. 손끝에 날이 한 번 번득이고, 떠나는 순간 시간이 제 빠르기로 돌아온다.
        /// 카메라는 벌써 맞을 사람 쪽으로 가고 있어, 눈에는 번득임 다음에 곧바로 박힌 날이 보인다.
        /// </summary>
        private IEnumerator SlowDraw(DotActor thrower, Vector3 ahead, Side struck, Color tint, float lead)
        {
            float look = SlowDrawn * Long;
            ShowTags(false);
            App.Stage.Aim(StageShot.Lerp(StageShot.Battle, StageShot.CloseOn(thrower.Home.x), 0.45f), look * 0.6f);
            Sound.Play("blade_song", 0.5f, 1.7f, 0f);
            Tick.Together = true;
            Time.timeScale = Mathf.Min(Pace, lead / look);
            yield return Wait(lead * 0.55f);
            Vector3 hand = thrower.Chest + ahead * 0.4f + Vector3.up * 0.3f;
            Tick.Together = false;          // 번득임은 느려지지 않는다
            Slash.Line(hand, 90f, 0.9f, 0.035f, Color.white, 0.16f, 0.02f);
            Slash.Line(hand, 0f, 1.5f, 0.045f, Color.Lerp(tint, Color.white, 0.7f), 0.2f, 0.02f);
            yield return Wait(lead * 0.45f);
            Time.timeScale = Pace;
            App.Stage.Aim(StageShot.Lerp(StageShot.Battle, StageShot.CloseOn(struck.Actor.Home.x), 0.6f), 0.12f / Pace);
        }

        /// <summary>닿은 뒤 — 멎고, 느리게 퍼지고, 돌아온다.</summary>
        private IEnumerator SlowOut(float stop)
        {
            Tick.Together = true;
            yield return Hold(Mathf.Max(0.09f, stop));
            yield return Hold(SlowAfter * Long * Pace, SlowRate);           // Hold 가 배속으로 나눈다
            App.Stage.Aim(StageShot.Battle, 0.4f / Pace);
            ShowTags(true);
            for (float t = 0f, whole = SlowBack / Pace; t < whole; t += Tick.Step)
            {
                Time.timeScale = Mathf.Lerp(SlowRate, Pace, t / whole);
                yield return null;
            }
            Time.timeScale = Pace;
            Tick.Together = false;
        }

        /// <summary>무엇이 통했는가. 자세를 읽은 것이면 형과 자세를, 편성이 만든 틈이면 그 이름을 말한다.</summary>
        private static string Why(MartialArt art, FoeStance stance, string note)
        {
            if (StanceRule.Of(art, stance) != StanceMatch.Strong) return FormationRule.WordOf(note) == null ? null : "편성으로 만든 틈";
            string broke = stance == FoeStance.Guard ? "막기 격파" : stance == FoeStance.Flow ? "흘리기 간파" : "몰아치기 제압";
            return CrisisRule.FormOf(art).Meaning + " 초식으로 " + broke;
        }

        /// <summary>「허점 적중」 바로 위에 까닭 한 줄을 붙인다.</summary>
        private void Reason(Vector3 world, string text, float seconds)
        {
            if (!string.IsNullOrEmpty(text)) App.StartCoroutine(Tell(App.ToScreen(world) + Vector2.up * 74f, text, seconds));
        }

        private IEnumerator Tell(Vector2 at, string text, float seconds)
        {
            Text label = InkUi.Label(Root, "Reason", text, 32, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Pin(label.gameObject, 0.5f, 0.5f, at.x, Mathf.Min(at.y, 380f), 640, 50);
            Color color = label.color;
            for (float t = 0f; t < seconds; t += Tick.Step)
            {
                if (label == null) yield break;
                label.color = new Color(color.r, color.g, color.b, Mathf.Min(t / 0.12f, (seconds - t) / 0.2f));
                yield return null;
            }
            if (label != null) Object.Destroy(label.gameObject);
        }
    }
}
