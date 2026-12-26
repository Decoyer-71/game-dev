using System.Collections;
using System.Collections.Generic;
using Jianghu.Unity.Stage;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 싸움터에 들어서는 모습. 화면 밖에서 걸어 들어오거나, 달려와 미끄러져 서거나, 뛰어내린다.
    /// **이야기를 나누던 사람은 다시 들어서지 않는다** — 섰던 자리에서 겨누며 물러설 뿐이다. 보이지 않던 졸개만 뛰어든다.
    /// </summary>
    internal sealed partial class BattleScreen
    {
        private enum Arrival { Walk, Run, Leap }

        /// <summary>싸움을 비추는 화면의 가장자리에서 몸 하나만큼 바깥(가로, m). 화면이 넓으면 멀어진다.</summary>
        private float OffStage => StageShot.Battle.Distance * Mathf.Tan(StageShot.Battle.Fov * 0.5f * Mathf.Deg2Rad) * App.Stage.Eye.aspect + 0.7f;

        /// <summary>걷고 달리는 빠르기(m/s)와, 두 발을 한 번씩 딛는 동안 나아가는 거리(m). 발이 땅에서 미끄러지지 않으려면 둘이 맞아야 한다.</summary>
        private const float WalkSpeed = 2.6f, WalkStride = 1.25f, RunSpeed = 7.4f, RunStride = 2.4f;

        private const float LeapIn = 0.56f;

        private int arriving;
        private readonly HashSet<Side> facing = new HashSet<Side>();      // 이미 마주 서 있던 사람

        /// <summary>
        /// 주인공은 성품대로 들어선다 — 강운은 달려오고, 도경은 뛰어내리고, 위지헌은 걸어온다.
        /// 적은 주인공보다 튼튼하면 느긋이 걸어오고, 아니면 달려오거나 뛰어내린다.
        /// </summary>
        private Arrival ArrivalOf(Side side, int order)
        {
            if (side == hero) return side.Actor.Look.StartsWith("사파") ? Arrival.Leap : side.Actor.Look.StartsWith("마교") ? Arrival.Walk : Arrival.Run;
            if (side.Ours) return mates.IndexOf(side) == 0 ? Arrival.Run : Arrival.Walk;
            if (side.MaxHealth > hero.MaxHealth) return Arrival.Walk;
            return order % 2 == 1 ? Arrival.Leap : Arrival.Run;
        }

        /// <summary>마주 서 있던 사람은 그 자리에, 나머지는 화면 밖에 둔다. 막이 걷히기 전에 부른다.</summary>
        private void Withdraw(IReadOnlyDictionary<string, Vector3> present, bool here)
        {
            // 무대를 새로 여는 싸움에서 적이 한 사람이라도 새로 온다면 모두 함께 들어선다. 혼자만 먼저 서 있지 않게.
            bool gather = false;
            var left = present == null ? new List<string>() : new List<string>(present.Keys);
            foreach (Side side in sides.Values) if (!side.Ours && !left.Remove(side.Actor.Look)) gather = !here;
            var seen = new HashSet<string>();        // 같은 모습의 졸개가 여럿이면 하나만 서 있던 사람이다
            foreach (Side side in sides.Values)
            {
                if (side.Tag != null) side.Tag.SetActive(false);
                if (present != null && !(gather && !side.Ours) && present.TryGetValue(side.Actor.Look, out Vector3 stood) && seen.Add(side.Actor.Look))
                {
                    facing.Add(side);
                    side.Actor.transform.position = here ? stood : side.Actor.Home;
                    continue;
                }
                side.Actor.transform.position = new Vector3(side.Ours ? -OffStage : OffStage, side.Actor.Home.y, side.Actor.Home.z);
            }
        }

        private IEnumerator Arrive()
        {
            int order = 0;
            arriving = sides.Count;                  // Run 이 이 수를 보고 기다린다
            yield return null;                       // 마지막 말을 넘긴 누름이 이리로 새지 않게
            foreach (Side side in sides.Values)
            {
                if (facing.Contains(side)) { App.StartCoroutine(Square(side)); if (side == hero) order++; continue; }
                Arrival how = ArrivalOf(side, order);
                App.StartCoroutine(Come(side, how, side == hero ? 0f : 0.12f + (order - 1) * 0.2f));
                order++;
            }
            // 확인 글쇠를 누르면 바로 자리에 선다.
            while (arriving > 0 && !Press.Go()) yield return null;
            if (arriving > 0)
            {
                arriving = 0;
                foreach (Side side in sides.Values) Stand(side);
            }
            yield return Wait(0.2f);
        }

        /// <summary>섰던 자리에서 겨누며 간격을 잡는다.</summary>
        private IEnumerator Square(Side side)
        {
            Vector3 from = side.Actor.transform.position;
            side.Actor.Rest = DotMotion.Guard;
            if ((from - side.Actor.Home).sqrMagnitude > 0.01f)
                for (float t = 0f; t < 0.34f && arriving > 0; t += Time.deltaTime)
                {
                    float left = 1f - t / 0.34f;
                    side.Actor.transform.position = Vector3.Lerp(side.Actor.Home, from, left * left);
                    yield return null;
                }
            if (arriving <= 0) yield break;
            Stand(side);
            arriving--;
        }

        private IEnumerator Come(Side side, Arrival how, float after)
        {
            for (float t = 0f; t < after && arriving > 0; t += Time.deltaTime) yield return null;
            DotActor actor = side.Actor;
            bool right = side.Ours;
            float way = right ? 1f : -1f;
            if (how == Arrival.Leap)
            {
                Vector3 from = actor.Home + new Vector3(-way * 2.4f, 5.4f, 0f);
                actor.Perform(DotAct.Land, LeapIn / 0.36f);        // 넷 중 첫 장(떨어짐)이 내려오는 동안, 나머지가 땅에서
                Sound.Play("dash", 0.5f);
                yield return Carry(actor, from, LeapIn, true);
                if (arriving > 0)
                {
                    App.Stage.Shake(0.10f);
                    Sound.Play("down", 0.55f, 1.25f);
                    Dust(actor, right, 3.0f);
                    // 웅크려 딛고 곧바로 일어선다. ⚠ 착지의 셋째 장은 뒤로 버티며 미끄러지는 그림이라, 제자리에 뛰어내린 사람이 하면 한 번 누웠다 일어나는 것처럼 보였다(2026-12-26 사용자).
                    yield return Rest(0.26f);
                    if (arriving > 0 && actor.Can(DotAct.Land)) actor.Perform(DotAct.Land, LeapIn / 0.36f, 0.84f);      // 몸짓 그림이 없는 사람은 저절로 일어선다. 다시 시키면 웅크린 채 머문다
                    yield return Rest(0.22f);
                }
            }
            else
            {
                bool run = how == Arrival.Run;
                Vector3 from = actor.transform.position;
                float stop = run ? 1.1f : 0f, pace = run ? RunSpeed : WalkSpeed, seconds = (Mathf.Abs(actor.Home.x - from.x) - stop) / pace;
                actor.Rest = DotMotion.Walk;
                actor.Running = run;
                actor.Hurry = pace / (run ? RunStride : WalkStride) * DotActor.WalkSeconds;
                if (run) App.StartCoroutine(Steps(actor, right, seconds));
                yield return Carry(actor, from, seconds, false, actor.Home - Vector3.right * way * stop);
                actor.Hurry = 1f;
                actor.Running = false;
                actor.Rest = DotMotion.Guard;
                if (run && arriving > 0)
                {
                    // 달려온 힘으로 미끄러지며 선다.
                    actor.Perform(DotAct.Land, 0.62f, 0.54f);
                    Sound.Play("swish_quick", 0.45f, 0.8f);
                    Dust(actor, right, 2.6f);
                    Vector3 edge = actor.transform.position;
                    for (float t = 0f; t < 0.26f && arriving > 0; t += Time.deltaTime)
                    {
                        float p = 1f - t / 0.26f;
                        actor.transform.position = Vector3.Lerp(actor.Home, edge, p * p);
                        yield return null;
                    }
                }
            }
            if (arriving <= 0) yield break;      // 건너뛰었으면 이미 섰다
            Stand(side);
            arriving--;
        }

        private void Stand(Side side)
        {
            side.Actor.transform.position = side.Actor.Home;
            side.Actor.Hurry = 1f;
            side.Actor.Rest = DotMotion.Guard;
            side.Actor.Ease();
            if (side.Tag != null) side.Tag.SetActive(true);
        }

        private IEnumerator Carry(DotActor actor, Vector3 from, float seconds, bool falling, Vector3? to = null)
        {
            Vector3 end = to ?? actor.Home;
            for (float t = 0f; t < seconds && arriving > 0; t += Time.deltaTime)
            {
                float p = t / seconds;
                Vector3 at = Vector3.Lerp(from, end, p);
                if (falling) at.y = Mathf.Lerp(from.y, end.y, p * p);      // 떨어질수록 빨라진다
                actor.transform.position = at;
                yield return null;
            }
            if (arriving > 0) actor.transform.position = end;
        }

        /// <summary>달리는 발밑의 소리와 먼지.</summary>
        private IEnumerator Steps(DotActor actor, bool right, float seconds)
        {
            for (float t = 0f; t < seconds && arriving > 0; t += 0.17f)
            {
                Sound.Play("step", 0.5f, 1.15f);
                Dust(actor, right, 1.5f);
                yield return Rest(0.17f);
            }
        }

        private IEnumerator Rest(float seconds)
        {
            for (float t = 0f; t < seconds && arriving > 0; t += Time.deltaTime) yield return null;
        }

        private static void Dust(DotActor actor, bool right, float size) =>
            DotSpell.Cast("dust", new Vector3(actor.transform.position.x, actor.Home.y, actor.Home.z) + Vector3.up * size * 0.36f, size, right, new Color(0.9f, 0.86f, 0.8f), 0.45f);
    }
}
