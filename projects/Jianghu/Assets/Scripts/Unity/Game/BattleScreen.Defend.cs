using System.Collections;
using Jianghu.Core.Combat;
using Jianghu.Unity.Stage;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 맞는 쪽의 몸짓 — 막고, 피하고, 크게 맞으면 날려 간다. 규칙은 결과만 내고 어떻게 움직이는지는 여기서 고른다.
    /// 막기와 회피의 그림(<c>Dots/Defend</c>)이 없는 사람은 몸을 기울여 대신한다.
    /// </summary>
    internal sealed partial class BattleScreen
    {
        /// <summary>막아 선 몸짓과 비켜서는 몸짓의 길이(초).</summary>
        private const float BlockSeconds = 0.72f, EvadeSeconds = 0.6f;

        private static bool IsDull(CombatLogEntry strike) => strike.Note != null && strike.Note.Contains("[막힘]");

        private bool Blocks(Side target, CombatLogEntry strike) => strike.LandedHits > 0 && strike.TargetHealthAfter > 0 && (target == guarding || IsDull(strike));

        /// <summary>칼이 닿기 <paramref name="lead"/> 초 전. 피할 사람은 여기서 몸을 빼고, 막을 사람은 병기를 세운다.</summary>
        private void Defend(Side target, CombatLogEntry strike, Move move, float lead, bool first, bool last)
        {
            if (FormationRule.IsGuarded(strike)) { if (first) App.StartCoroutine(StepIn(target, lead)); }
            else if (strike.LandedHits == 0) { if (first) App.StartCoroutine(Evade(target, strike, move, lead)); }
            else if (Blocks(target, strike) && (last || first))
            {
                target.Actor.Perform(DotAct.Block, BlockSeconds, Mathf.Clamp01(0.36f - lead / BlockSeconds));      // 셋째 장이 닿는 순간에 온다
                if (!target.Actor.Can(DotAct.Block)) target.Actor.Lean(9f);
            }
        }

        /// <summary>쓰러질 사람의 앞을 막아선다. 나와 정인 가운데 다른 한 사람이다.</summary>
        private IEnumerator StepIn(Side target, float lead)
        {
            Side guardian = target == hero ? mates.Find(m => IsBeloved(m)) : hero;
            DotActor actor = guardian.Actor;
            Vector3 home = actor.Home, front = target.Actor.Home + new Vector3(0.75f, 0f, -0.12f);
            guardian.FreeAt = Time.time + 1.3f;
            target.FreeAt = Time.time + 0.9f;
            Sound.Play("dash", 0.9f);
            actor.Trail(Glowing(InkUi.Gold, 0.4f), 0.05f);
            actor.Play(DotMotion.Leap, lead + 0.06f);
            yield return actor.MoveTo(front, Mathf.Max(0.05f, lead * 0.8f), 0.2f);
            actor.Perform(DotAct.Block, 1f, 0.3f);
            yield return Wait(lead * 0.2f + 0.75f);
            actor.Trail(Color.clear, 0f);
            actor.Play(DotMotion.Leap, 0.3f);
            yield return actor.MoveTo(home, 0.28f, 0.3f);
            actor.Ease();
        }

        private bool IsBeloved(Side mate)
        {
            int i = mates.IndexOf(mate);
            return i >= 0 && battle.AllyAt(i).Tie == TieRule.Guard;
        }

        /// <summary>대신 막은 순간 — 금빛이 갈라지고 화면이 느려진다.</summary>
        private void Warded(Side target, bool right)
        {
            Vector3 at = target.Actor.Home + (target.Actor.Chest - target.Actor.transform.position) + new Vector3(1.1f, 0f, -0.3f);
            var gold = new Color(1.6f, 1.15f, 0.4f);
            Splash(target.Actor.OverHead + Vector3.up * 0.75f, FormationRule.NameOf(TieRule.Guard), InkUi.Gold, 92f, 1.1f);
            Slash.Spray(at, 10, 7.5f, 0.05f, gold, 0.45f);
            Slash.Halo(at, 2.1f, 0.06f, gold, 0.5f);
            Impact.Flood(at, gold, 34f, 7f, 0.5f);
            DotSpell.Cast("hit", at, 3f, right, gold, 0.45f);
            Sound.Play("parry", 1f);
            Sound.Play("clang", 0.8f, 1f, 0f);
            App.Stage.Shake(0.16f);
            App.Stage.Punch(3f);
        }

        /// <summary>내려오는 칼은 옆으로 비키고, 쓸어 오는 칼은 뒤로 뛰고, 스쳐 가는 칼은 몸을 젖혀 흘린다.</summary>
        private IEnumerator Evade(Side target, CombatLogEntry strike, Move move, float lead)
        {
            DotActor actor = target.Actor;
            Vector3 home = actor.Home, back = home.x < 0f ? Vector3.left : Vector3.right;
            target.FreeAt = Time.time + EvadeSeconds + 0.1f;
            if (strike.Note != null && strike.Note.Contains("잔영"))
            {
                // 베인 것은 허상이다. 몸은 한 걸음 뒤에서 나타난다.
                yield return Wait(lead * 0.8f);
                actor.Phantom(InkUi.Jade, 0.55f);
                DotSpell.Cast("mirage_break", actor.Chest, 2.6f, target.Ours, Glowing(InkUi.Jade, 0.6f), 0.6f);
                Sound.Play("mirage", 0.9f, 1.2f, 0f);
                actor.gameObject.SetActive(false);
                yield return Wait(0.2f);
                actor.gameObject.SetActive(true);
                actor.transform.position = home + back * 1.5f;
                actor.Flash(InkUi.Jade, 0.6f);
                actor.Play(DotMotion.Leap, 0.3f);
                yield return actor.MoveTo(home, 0.3f, 0.2f);
                yield break;
            }

            bool drawn = actor.Can(DotAct.Evade), leap = move == Move.Rise || move == Move.Spin, sway = move == Move.Pass || move == Move.Thrust;
            Vector3 away = leap ? back * 1.35f : sway ? back * 0.45f : back * 0.35f + Vector3.back * 0.75f;
            yield return Wait(Mathf.Max(0f, lead - 0.16f));
            Sound.Play("dodge", 1f);
            Sound.Play("step", 0.8f, 1.15f);
            actor.Perform(DotAct.Evade, EvadeSeconds);
            actor.Trail(Glowing(InkUi.Jade, 0.35f), 0.045f);
            if (!drawn) actor.Lean(sway ? -20f : -12f);
            DotSpell.Cast("dust", home + Vector3.up * 0.8f, 1.9f, target.Ours, new Color(0.9f, 0.86f, 0.8f), 0.4f);
            yield return actor.MoveTo(home + away, 0.18f, leap ? 0.5f : 0.06f);
            actor.Trail(Color.clear, 0f);
            yield return Wait(EvadeSeconds - 0.18f - 0.14f);
            if (leap) { Sound.Play("step", 0.7f); DotSpell.Cast("dust", home + away + Vector3.up * 0.8f, 1.7f, target.Ours, new Color(0.9f, 0.86f, 0.8f), 0.35f); }
            actor.Lean(0f);
            yield return actor.MoveTo(home, 0.2f);
            actor.Ease();
        }

        /// <summary>병기로 받아 낸 순간. 쇠가 부딪쳐 불꽃이 튀고, 발이 땅을 긁으며 밀린다.</summary>
        private void Parry(Side target, float slide, bool right)
        {
            Vector3 face = target.Actor.Chest + (right ? Vector3.left : Vector3.right) * 0.55f;
            var spark = new Color(1.6f, 1.25f, 0.6f);
            Slash.Spray(face, 7, 5.5f, 0.035f, spark, 0.3f);
            DotSpell.Cast("hit", face, 1.8f, right, spark, 0.32f);
            Impact.Flood(face, spark, 14f, 4f, 0.3f);
            Sound.Play("parry", 0.55f, 1.1f);
            App.StartCoroutine(Skid(target, slide, right));
        }

        private IEnumerator Skid(Side target, float slide, bool right)
        {
            DotActor actor = target.Actor;
            Vector3 home = actor.Home, pushed = home + (right ? Vector3.right : Vector3.left) * slide;
            target.FreeAt = Time.time + 0.56f;
            DotSpell.Cast("dust", home + Vector3.up * 0.8f, 2.2f, right, new Color(0.9f, 0.86f, 0.8f), 0.45f);
            yield return actor.MoveTo(pushed, 0.14f);
            yield return Wait(0.2f);
            actor.Lean(0f);
            yield return actor.MoveTo(home, 0.2f);
            actor.Ease();
        }

        /// <summary>크게 맞았다. 뒤로 떠서 떨어지고, 한 박자 웅크렸다가 제자리로 뛰어 돌아온다.</summary>
        private IEnumerator Thrown(Side target, bool right)
        {
            DotActor actor = target.Actor;
            Vector3 home = actor.Home, far = home + (right ? Vector3.right : Vector3.left) * 1.15f;
            target.FreeAt = Time.time + 0.78f;
            actor.Play(DotMotion.Hurt, 0.5f);
            actor.Lean(-16f);
            yield return actor.MoveTo(far, 0.22f, 0.45f);
            actor.Lean(0f);
            Sound.Play("step", 0.9f, 0.8f);
            DotSpell.Cast("dust", far + Vector3.up * 0.8f, 2.3f, right, new Color(0.9f, 0.86f, 0.8f), 0.45f);
            yield return Wait(0.24f);
            if (!target.Standing) yield break;
            actor.Play(DotMotion.Leap, 0.26f);
            yield return actor.MoveTo(home, 0.24f, 0.25f);
        }
    }
}
