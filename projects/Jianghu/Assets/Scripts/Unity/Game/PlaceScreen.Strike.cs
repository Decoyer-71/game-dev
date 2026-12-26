using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 땅에서 치고받기. [F] 로 병기를 휘두른다. 덤벼드는 무리를 먼저 치면 기습 성공, 먼저 맞으면 기습당한 채 싸움에 들어간다.
    /// 무리는 다가온 사람을 알아채고 쫓아온다. 뛰면 떨칠 수 있고, 멀어지면 제자리로 돌아간다.
    /// </summary>
    internal sealed partial class PlaceScreen
    {
        /// <summary>쫓는 걸음은 내 걸음보다 조금 느리다. 칼을 드는 동안 물러서면 빗나간다.</summary>
        private const float ChaseSpeed = 4.3f, HomeSpeed = 2.6f, ArmLength = 1.25f, SwingReach = 1.9f, Windup = 0.42f, Wakes = 0.45f, LoseSight = 5.5f, HeroReach = 2.3f;

        /// <summary>쫓아오는 무리 하나.</summary>
        private sealed class Hunt
        {
            public IReadOnlyList<DotActor> Pack;
            public Vector3[] Homes;
            public bool Roused, Lifting;
            public float Wait;
            public Text Mark;
        }

        private bool swinging;

        private static bool IsPrey(Spot spot) => spot.Scene.Sort == StoryKind.Fight && spot.Body is DotActor;

        // ─────────────── 적이 다가온다 ───────────────

        private void Prowl(Spot spot)
        {
            Hunt hunt = spot.Hunt ?? (spot.Hunt = Watch(spot));
            DotActor lead = Closest(hunt);
            if (lead == null) return;
            Vector3 me = view.Hero.transform.position;
            float gap = Flat(lead.transform.position, me);
            string name = spot.Scene.Name;
            if (gap > spot.Scene.Ambush + 3) App.Shaken.Remove(name);

            if (!hunt.Roused)
            {
                Settle(hunt);
                if (gap > spot.Scene.Ambush + 1.2 || App.Shaken.Contains(name)) return;
                hunt.Roused = true;
                hunt.Wait = Wakes;
                hunt.Mark.enabled = true;
                Sound.Play("notice", 0.8f);
                foreach (DotActor each in hunt.Pack) { each.Face(me.x > each.transform.position.x); each.Rest = DotMotion.Guard; }
                return;
            }

            speakLeft = 0f;          // 쫓기는 동안에는 혼잣말이 적을 가리지 않는다
            hunt.Mark.rectTransform.anchoredPosition = App.ToScreen(lead.OverHead + Vector3.up * 0.25f);
            if (gap > spot.Scene.Ambush + LoseSight) { hunt.Roused = hunt.Lifting = hunt.Mark.enabled = false; return; }
            hunt.Wait -= Time.deltaTime;
            if (hunt.Lifting)
            {
                if (hunt.Wait > 0f) return;
                hunt.Lifting = false;
                if (gap > SwingReach || !App.Shaken.Add(name)) { hunt.Wait = 0.45f; return; }         // 물러서서 피했다
                view.Wound(view.Hero);
                Do(() => Clash(spot, Surprise.Theirs));
                return;
            }
            if (hunt.Wait > 0f) return;
            if (gap <= ArmLength)
            {
                hunt.Lifting = true;
                hunt.Wait = Windup;
                lead.Face(me.x > lead.transform.position.x);
                lead.Rest = DotMotion.Guard;
                App.StartCoroutine(Lash(lead));
                return;
            }
            for (int i = 0; i < hunt.Pack.Count; i++)
            {
                // 앞선 사람은 제 쪽에서, 다음 사람은 반대쪽으로 돌아 에워싼다
                float near = hunt.Pack[0].transform.position.x < me.x ? -1f : 1f;
                Vector3 goal = me + new Vector3((i % 2 == 0 ? near : -near) * (0.95f + 0.4f * (i / 2)), 0f, 0.15f + 0.3f * (i / 2));
                Step(hunt.Pack[i], goal, ChaseSpeed, true);
            }
        }

        private Hunt Watch(Spot spot)
        {
            IReadOnlyList<DotActor> pack = view.PackOf(spot.Scene);
            var homes = new Vector3[pack.Count];
            for (int i = 0; i < homes.Length; i++) homes[i] = pack[i].transform.position;
            Text mark = InkUi.Label(street, "Alert", "!", 58, new Color(1f, 0.42f, 0.28f), TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Pin(mark.gameObject, 0.5f, 0.5f, 0, 0, 60, 70);
            mark.enabled = false;
            return new Hunt { Pack = pack, Homes = homes, Mark = mark };
        }

        private DotActor Closest(Hunt hunt)
        {
            DotActor best = null;
            float gap = float.MaxValue;
            foreach (DotActor each in hunt.Pack)
            {
                if (each == null) continue;
                float far = Flat(each.transform.position, view.Hero.transform.position);
                if (far < gap) { gap = far; best = each; }
            }
            return best;
        }

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        /// <summary>놓쳤으면 서 있던 자리로 돌아간다.</summary>
        private void Settle(Hunt hunt)
        {
            for (int i = 0; i < hunt.Pack.Count; i++)
                if (hunt.Pack[i] != null && (hunt.Pack[i].Rest != DotMotion.Guard || Flat(hunt.Pack[i].transform.position, hunt.Homes[i]) > 0.1f)) Step(hunt.Pack[i], hunt.Homes[i], HomeSpeed, false);
        }

        private void Step(DotActor who, Vector3 goal, float speed, bool running)
        {
            Vector3 at = who.transform.position;
            var way = new Vector2(goal.x - at.x, goal.z - at.z);
            if (way.magnitude < 0.08f) { who.Rest = running ? DotMotion.Guard : DotMotion.Stand; who.Running = false; return; }
            Vector2 stride = way.normalized * Mathf.Min(speed * Time.deltaTime, way.magnitude);
            FieldPoint next = view.Field.Move(new FieldPoint(at.x, at.z), stride.x, stride.y);
            who.transform.position = who.Home = FieldView.World(next);
            who.Turn(way);
            who.Rest = DotMotion.Walk;
            who.Running = running;
        }

        private static IEnumerator Lash(DotActor who)
        {
            yield return new WaitForSeconds(Windup - FieldView.Meets);
            if (who != null) FieldView.Swing(who);
        }

        // ─────────────── 내가 친다 ───────────────

        private IEnumerator Strike()
        {
            swinging = true;
            path.Clear();
            heading = null;
            Spot prey = PreyAhead(HeroReach);
            Transform dummy = prey == null ? view.Dummy(2f) : null;
            Vector3 me = view.Hero.transform.position;
            // 손 닿는 곳에 노릴 것이 있으면 그쪽으로, 없으면 보고 있던 쪽으로 벤다. 위아래로 걷던 사람은 위아래로 벤다.
            Vector3 mark = prey != null ? Closest(prey.Hunt ?? (prey.Hunt = Watch(prey))).transform.position : dummy != null ? dummy.position : me;
            var toward = new Vector2(mark.x - me.x, mark.z - me.z);
            if (toward.magnitude > 0.05f) App.Way = toward.normalized;
            view.Hero.Rest = DotMotion.Stand;
            FieldView.Swing(view.Hero, App.Way);
            yield return new WaitForSeconds(FieldView.Meets);
            prey = busy ? null : PreyAhead(HeroReach);
            if (prey != null)
            {
                view.Hero.Ease();
                App.Shaken.Add(prey.Scene.Name);
                view.Wound(Closest(prey.Hunt ?? (prey.Hunt = Watch(prey))));
                swinging = false;
                Spot caught = prey;
                Do(() => Clash(caught, Surprise.Ours));
                yield break;
            }
            if (dummy != null && !busy) view.Thump(dummy, false);
            yield return new WaitForSeconds(0.24f);
            view.Hero.Ease();
            swinging = false;
        }

        /// <summary>칼이 닿는 자리의 무리.</summary>
        private Spot PreyAhead(float within)
        {
            Spot best = null;
            foreach (Spot spot in spots)
            {
                if (spot.Scene == null || spot.Scene.Ambush <= 0 || !IsPrey(spot)) continue;
                DotActor lead = Closest(spot.Hunt ?? (spot.Hunt = Watch(spot)));
                if (lead == null) continue;
                float gap = Flat(lead.transform.position, view.Hero.transform.position);
                if (gap < within) { within = gap; best = spot; }
            }
            return best;
        }

        /// <summary>맞은 쪽이 휘청이는 것을 보여 주고 싸움으로 넘어간다.</summary>
        private IEnumerator Clash(Spot spot, Surprise how)
        {
            view.Hero.Rest = DotMotion.Guard;
            if (spot.Hunt != null) foreach (DotActor each in spot.Hunt.Pack) if (each != null) { each.Rest = DotMotion.Guard; each.Running = false; }
            yield return new WaitForSeconds(0.55f);
            yield return Begin(spot.Scene, how);
        }

        /// <summary>[Esc] — 저장하거나, 그만두거나, 표지로 돌아간다.</summary>
        private IEnumerator Leave() => LeaveBox.Ask(App, true, () => { Leaving = true; done = true; }, OpenSaves, OpenLoads);
    }
}
