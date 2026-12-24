using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Unity.Stage;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 절초의 칼질은 무공의 결을 따른다 — 이름의 형(形)이 곧 칼이 가는 길이다.
    /// 곧은 결은 정면으로 몰아치고, 무거운 결은 느리게 떠나 닿는 순간 땅이 꺼지고, 빠른 결은 지나간 뒤에야 베이고,
    /// 속이는 결은 뻗은 칼이 사라진 뒤 등 뒤에서 오고, 흐르는 결은 물길처럼 감아 돈다.
    /// </summary>
    internal sealed partial class BattleScreen
    {
        private enum Way { Straight, Heavy, Swift, Feint, Flow }

        private static Way WayOf(MartialArt art)
        {
            switch (CrisisRule.FormOf(art)?.Meaning)
            {
                case "무거움": return Way.Heavy;
                case "빠름": return Way.Swift;
                case "기만": return Way.Feint;
                case "변화": return Way.Flow;
                default: return Way.Straight;
            }
        }

        /// <summary>마지막 한 칼에 앞서 몇 번 베는가. 긴 판 · 짧은 판.</summary>
        private static int CutsBefore(Way way, bool full)
        {
            switch (way)
            {
                case Way.Heavy: return full ? 3 : 1;
                case Way.Swift: return full ? 14 : 6;
                case Way.Feint: return full ? 4 : 1;
                case Way.Flow: return full ? 7 : 3;
                default: return full ? 9 : 4;
            }
        }

        /// <summary>결마다 맞는 순간에 터지는 그림(<c>Stage/Fx</c>).</summary>
        private static string MarkOf(Way way) =>
            way == Way.Heavy ? "heavy_quake" : way == Way.Swift ? "swift_cross" : way == Way.Feint ? "mirage_break" : way == Way.Flow ? "flow_crest" : null;

        private static Color Glowing(Color aura, float white = 0.45f) => Color.Lerp(aura, Color.white, white * 0.5f) * 1.25f;        // 희게 넘치면 누구의 기운인지 모른다

        /// <summary>한 절초가 벌어지는 자리.</summary>
        private sealed class Bout
        {
            public bool Full;
            /// <summary>카메라가 도는 쪽(+1 · -1).</summary>
            public float Turn;
            public Otherworld World;
            public Vector3 Mark;
            public Color Aura;
            public List<CombatLogEntry> Strikes;
            /// <summary>한 번 맞힌다. 값은 화면이 흔들리는 세기다.</summary>
            public System.Action<int> Blow;

            /// <summary>맞는 이의 가슴.</summary>
            public Vector3 Body => Mark + Vector3.up * 0.95f;
            public Vector3 At(float x, float y, float z = -0.4f) => Mark + new Vector3(x, y, z);
        }

        private IEnumerator Assault(Way way, Bout bout)
        {
            switch (way)
            {
                case Way.Heavy: return Crush(bout);
                case Way.Swift: return Flicker(bout);
                case Way.Feint: return Deceive(bout);
                case Way.Flow: return Current(bout);
                default: return Straight(bout);
            }
        }

        private void Watch(Bout bout, float yaw, float pitch, float up, float far, float roll, float seconds) =>
            App.Stage.Aim(StageShot.Orbit(bout.Mark + Vector3.up * up, bout.Turn * yaw, pitch, far, roll), seconds);

        // ─────────────── 중(重) ───────────────

        /// <summary>칼 세 번뿐이다. 하나하나가 천천히 들려 올라가 점점 빨라지고, 닿으면 땅이 꺼진다.</summary>
        private IEnumerator Crush(Bout bout)
        {
            // 머리 위에서 — 내려다보던 눈이 칼을 따라 떨어진다.
            Vector3 roof = bout.At(-2.2f, 1.9f), floor = bout.At(-1.15f, 0f);
            if (bout.Full)
            {
                Watch(bout, 22f, -12f, 1.5f, 7.6f, 4f, 0.35f);
                Do(DotAct.Rise, 0.5f, hero.Actor.Home, roof, true);
                yield return Beat(0.42f);
            }
            else hero.Actor.transform.position = roof;
            yield return Heave(bout, DotAct.Dive, roof, floor, true, 1.25f, bout.Full ? 0.62f : 0.42f, 4);
            if (!bout.Full) yield break;

            // 땅을 끌며 옆으로 — 상대를 밀어붙인다.
            Watch(bout, -30f, 3f, 1f, 7.2f, -7f, 0.6f);
            yield return Heave(bout, DotAct.Final, bout.At(-2.0f, 0f), bout.At(-1.0f, 0f), true, 1.3f, 0.66f, 4);

            // 아래에서 위로 — 산을 뽑듯 띄운다.
            Watch(bout, 26f, -14f, 1.6f, 7.8f, 6f, 0.6f);
            Toss(bout.Strikes, 0f, 0f, 0f);
            yield return Heave(bout, DotAct.Rise, bout.At(-1.5f, 0f), bout.At(-1.0f, 0f), true, 1.4f, 0.58f, 5, true);
        }

        /// <summary>
        /// 무거운 한 칼. <paramref name="meet"/> 초에 걸쳐 느리게 떠나 점점 빨라지고, 닿는 순간 큰 소리와 함께 모든 것이 멎는다.
        /// </summary>
        private IEnumerator Heave(Bout bout, DotAct act, Vector3 from, Vector3 to, bool right, float size, float meet, int heft, bool lifts = false)
        {
            var (across, tall, start, sweep, tilt) = Path(act, right);
            Vector3 at = bout.Body + (act == DotAct.Rise || act == DotAct.Dive ? Vector3.left * ((right ? 1f : -1f) * across * size * 0.42f) : Vector3.zero);
            // 몸짓은 당긴 채로 오래 머물다가 닿는 순간 벤다(베는 장이 길이의 반쯤에 있다).
            Do(act, meet * 2f, from, to, right, 0.5f);
            Slash.Heavy(at + Vector3.back * 0.7f, new Vector2(across, tall) * size, start, sweep, tilt, 0.62f * size, bout.Aura, meet);
            Slash.Heavy(at + Vector3.back * 0.6f, new Vector2(across, tall) * size * 0.8f, start, sweep, tilt, 0.24f * size, Color.Lerp(bout.Aura, Color.white, 0.4f), meet);
            Sound.Play("heft", 1f, 0.61f / meet, 0f);                  // 소리도 닿는 순간에 가장 크다
            yield return Beat(meet);
            bout.World?.Scene("rift", 1.4f, 1.05f, 0.9f, 1.2f, act == DotAct.Final ? -90f : 0f);
            Quake(bout.Mark, bout.Aura, right, 1f);
            App.StartCoroutine(Blaze(0.85f, 0.18f));
            if (lifts) Toss(bout.Strikes, 0f, 1.1f, 0.3f);
            bout.Blow(heft);
            if (!skipping) yield return Hold(0.13f);
            yield return Beat(0.34f);
            if (lifts) { Toss(bout.Strikes, 1.1f, 0f, 0.16f); yield return Beat(0.18f); }
        }

        /// <summary>땅이 꺼진다 — 돌판이 솟고, 고리가 퍼지고, 흙먼지가 인다.</summary>
        private void Quake(Vector3 mark, Color aura, bool right, float size)
        {
            Sound.Play("quake", 1f, 1f, 0.05f);
            Sound.Play("hit_heavy", 1f, 0.8f);
            DotSpell.Cast("heavy_quake", mark + new Vector3(0f, 1.25f, -0.5f), 5.2f * size, right, Glowing(aura, 0.55f), 0.95f);
            Slash.Ring(mark + new Vector3(0f, 0.06f, -0.6f), 5.2f * size, 0.16f, aura, 0.55f);
            Slash.Ring(mark + new Vector3(0f, 0.06f, -0.6f), 3.2f * size, 0.10f, Color.Lerp(aura, Color.white, 0.5f), 0.45f, 0.08f);
            Otherworld.Burst(mark + Vector3.up * 0.15f, aura, (int)(120 * size), 14f * size);
            DotSpell.Cast("dust", mark + new Vector3(0f, 0.8f, -0.45f), 3.8f * size, right, new Color(0.9f, 0.86f, 0.8f), 0.6f);
            App.Stage.Shake(0.3f * size);
            App.Stage.Punch(6f * size);
        }

        // ─────────────── 쾌(快) ───────────────

        /// <summary>지나간 자리에는 실 같은 선만 남는다. 발을 멈추고 한 호흡 뒤, 그 선들이 한꺼번에 벌어진다.</summary>
        private IEnumerator Flicker(Bout bout)
        {
            int first = bout.Full ? 5 : 6, second = CutsBefore(Way.Swift, bout.Full) - first;
            yield return Streaks(bout, first, false);
            if (second > 0) yield return Streaks(bout, second, true);
        }

        private IEnumerator Streaks(Bout bout, int count, bool wild)
        {
            var lines = new List<(Vector3 at, float angle)>();
            bool right = !wild;
            bout.World?.Rays(5f, 0.35f, wild ? 58f : 0f);
            Watch(bout, wild ? -26f : 20f, wild ? 12f : 2f, 1.1f, 7.4f, wild ? -6f : 4f, 0.12f);
            hero.Actor.Trail(bout.Aura, 0.018f);
            for (int i = 0; i < count; i++)
            {
                // 몸은 보이지 않을 만큼 빨리 오간다.
                float y = wild ? Random.Range(0f, 1.3f) : 0f, tilt = wild ? 180f / count * i + Random.Range(-9f, 9f) : Random.Range(-16f, 16f);
                Vector3 at = bout.Body + new Vector3(Random.Range(-0.2f, 0.2f), wild ? Random.Range(-0.35f, 0.45f) : (i - count * 0.5f) * 0.2f, -0.7f);
                lines.Add((at, tilt));
                Do(i % 2 == 0 ? DotAct.Dash : DotAct.Air, 0.16f, bout.At(right ? -2.3f : 2.3f, y), bout.At(right ? 2.3f : -2.3f, wild ? Random.Range(0f, 1.3f) : 0f), right, 0.32f, 0.4f);
                Slash.Line(at, tilt, 16f, 0.022f, Color.white, 0.5f + (count - i) * 0.055f);          // 다 그어질 때까지 남아 있다
                Sound.Play("swish_quick", 0.75f, 1.1f + i * 0.05f);
                right = !right;
                yield return Beat(0.055f);
            }

            // 멎는다. 칼은 이미 칼집에 있고, 아직 아무도 베이지 않았다.
            hero.Actor.Trail(bout.Aura, 0f);
            Do(DotAct.Land, 0.6f, bout.At(right ? -2.3f : 2.3f, 0f), bout.At(right ? -2.5f : 2.5f, 0f), !right, 0.5f, 0.5f);
            bout.World?.Rays(0.05f, 0.18f, wild ? 58f : 0f);
            yield return Beat(bout.Full ? 0.26f : 0.14f);
            Sound.Play("sheath", 1f, 1f, 0f);
            yield return Beat(0.1f);

            App.StartCoroutine(Blaze(0.7f, 0.12f));
            DotSpell.Cast("swift_cross", bout.Body + Vector3.back * 0.5f, 4.4f, true, Glowing(bout.Aura), 0.7f);
            foreach (var (at, angle) in lines)
            {
                Slash.Line(at, angle, Random.Range(8f, 12f), 0.12f, bout.Aura, 0.34f);
                Otherworld.Burst(at, bout.Aura, 12, 9f);
                bout.Blow(0);
                yield return Beat(0.035f);
            }
            App.Stage.Shake(0.14f);
            yield return Beat(0.3f);
        }

        // ─────────────── 환(幻) ───────────────

        /// <summary>길게 뻗어 온 칼이 닿기 전에 사라진다. 진짜는 언제나 등 뒤에서 온다.</summary>
        private IEnumerator Deceive(Bout bout)
        {
            yield return Lure(bout, hero.Actor.Home, bout.Full ? 0.34f : 0.22f);
            yield return Ambush(bout, true, 0f, 3);
            if (!bout.Full) yield break;

            // 이번에는 위에서 떨어지는 척하고, 뒤를 막으려 돌아선 상대를 앞에서 벤다.
            yield return Lure(bout, bout.At(1.9f, 2.4f), 0.28f);
            yield return Ambush(bout, false, 0f, 3);

            // 세 사람이 한꺼번에 찌른다. 셋 다 가짜다.
            bout.World?.Rays(0.2f, 0.3f, 90f);
            Watch(bout, 0f, 4f, 1.4f, 8.6f, 0f, 0.2f);
            Vector3[] stands = { bout.At(-2.9f, 0f), bout.At(2.9f, 0f), bout.At(0f, 2.9f) };
            for (int i = 0; i < stands.Length; i++)
            {
                hero.Actor.gameObject.SetActive(true);
                hero.Actor.Face(stands[i].x < bout.Mark.x + 0.1f);
                hero.Actor.transform.position = stands[i];
                hero.Actor.Perform(DotAct.Dash, 0.5f, 0.3f);
                hero.Actor.Phantom(bout.Aura, 0.62f);
                Slash.Reach(stands[i] + Vector3.up * 0.95f + Vector3.back * 0.3f, bout.Body + (stands[i] - bout.Mark).normalized * 0.45f + Vector3.back * 0.3f, 0.13f, bout.Aura, 0.55f);
                Sound.Play("swish", 0.8f, 1f + i * 0.12f);
                yield return Beat(0.08f);
            }
            hero.Actor.gameObject.SetActive(false);
            yield return Beat(0.22f);
            Sound.Play("mirage", 1f, 1.1f, 0f);
            yield return Beat(0.24f);
            yield return Ambush(bout, true, 0.35f, 4);
            yield return Ambush(bout, false, 0f, 4);
        }

        /// <summary>거짓 칼 — 길게 뻗어 가슴 바로 앞까지 갔다가 조각나 없어진다. 몸도 함께 사라진다.</summary>
        private IEnumerator Lure(Bout bout, Vector3 from, float reach)
        {
            bool right = from.x < bout.Mark.x;
            hero.Actor.gameObject.SetActive(true);
            bout.World?.Rays(1.2f, 0.4f, right ? 0f : 40f);
            Watch(bout, right ? 30f : -24f, right ? 2f : -6f, 1.1f, 7.2f, right ? 5f : -5f, 0.25f);
            Vector3 chest = from + new Vector3(right ? 0.6f : -0.6f, 0.95f, -0.3f), tip = bout.Body + (chest - bout.Body).normalized * 0.4f + Vector3.back * 0.3f;
            Do(DotAct.Dash, reach * 2f, from, from + (tip - chest) * 0.25f, right, 0.8f, 0.2f);
            Slash.Reach(chest, tip, 0.2f, bout.Aura, reach * 2f);
            Slash.Reach(chest + Vector3.up * 0.12f, tip, 0.07f, Color.white, reach * 2f, 0.03f);
            Sound.Play("swish_heavy", 0.9f, 1.15f);
            yield return Beat(reach);
            // 닿는 순간 칼도 사람도 없다.
            hero.Actor.Phantom(bout.Aura, 0.45f);
            hero.Actor.gameObject.SetActive(false);
            DotSpell.Cast("mirage_break", tip, 2.7f, right, Glowing(bout.Aura, 0.6f), 0.7f);
            Sound.Play("mirage", 0.9f, 1.25f, 0f);
            yield return Beat(0.3f);
        }

        /// <summary>등 뒤(또는 앞)에서 불쑥 나타나 벤다. 카메라가 그쪽으로 홱 돈다.</summary>
        private IEnumerator Ambush(Bout bout, bool behind, float lift, int heft)
        {
            float side = behind ? 1f : -1f;
            hero.Actor.gameObject.SetActive(true);
            hero.Actor.Flash(bout.Aura, 1.2f);
            Watch(bout, behind ? -40f : 34f, 3f, 1f, 6.2f, behind ? -9f : 9f, 0.07f);
            Do(DotAct.Spin, 0.4f, bout.At(side * 1.35f, lift), bout.At(side * 1.05f, lift), !behind, 0.4f, 0.25f);
            yield return Beat(0.07f);
            Cut(DotAct.Air, bout.Body, !behind, bout.Aura, 1.15f, 0.42f);
            Slash.Line(bout.Body + Vector3.back * 0.75f, behind ? 172f : 8f, 13f, 0.11f, bout.Aura, 0.4f);
            Slash.Spray(bout.Body + Vector3.back * 0.6f, 4, 8f, 0.07f, bout.Aura, 0.32f);
            Otherworld.Burst(bout.Body, bout.Aura, 60, 10f);
            App.StartCoroutine(Blaze(0.6f, 0.12f));
            Sound.Play("hit_heavy", 0.9f);
            bout.Blow(heft);
            if (!skipping) yield return Hold(0.05f);
            yield return Beat(0.26f);
        }

        // ─────────────── 유(柔) ───────────────

        /// <summary>끊이지 않는 한 줄기. 상대를 가운데 두고 감아 돌며, 카메라도 물살을 따라 멎지 않고 돈다.</summary>
        private IEnumerator Current(Bout bout)
        {
            int count = CutsBefore(Way.Flow, bout.Full);
            float step = bout.Full ? 0.32f : 0.26f, whole = step * count;
            bout.World?.Rays(0.5f, 0.32f, -8f);
            App.Stage.Aim(StageShot.Orbit(bout.Mark + Vector3.up * 1f, bout.Turn * -44f, 12f, 7.6f, -4f), 0.2f);
            hero.Actor.Trail(bout.Aura, 0.05f);
            int mine = ++glides;
            App.StartCoroutine(Weave(mine, bout, whole + 0.2f, count * 0.5f));
            yield return Beat(0.12f);
            App.Stage.Aim(StageShot.Orbit(bout.Mark + Vector3.up * 1.2f, bout.Turn * 44f, -6f, 7.0f, 5f), whole);
            for (int i = 0; i < count; i++)
            {
                bool right = i % 2 == 0;
                hero.Actor.Perform(i % 3 == 0 ? DotAct.Dash : i % 3 == 1 ? DotAct.Spin : DotAct.Air, step * 1.25f, 0.15f);
                Slash.Stream(bout.Body + new Vector3(0f, Random.Range(-0.25f, 0.45f), right ? -0.8f : 0.3f), (right ? 0f : 180f) + (i % 4 < 2 ? 10f : -12f), 9.5f, 0.85f, 1.15f, 4, 0.2f, bout.Aura, 0.95f);
                if (i % 2 == 1) Slash.Whirl(bout.Body + Vector3.back * 0.5f, new Vector2(2.7f, 1.5f), right ? 200f : -20f, right ? 420f : -420f, 6f, 0.2f, bout.Aura, 0.85f);
                Sound.Play("stream", 0.9f, 0.94f + i * 0.03f);
                yield return Beat(step * 0.45f);
                DotSpell.Cast("flow_crest", bout.Body + Vector3.back * 0.45f, i == count - 1 ? 4.6f : 3f, right, Glowing(bout.Aura), 0.75f);
                Otherworld.Burst(bout.Body, Color.Lerp(bout.Aura, Color.white, 0.35f), 22, 5f);
                Toss(bout.Strikes, i == 0 ? 0f : 0.35f, i == count - 1 ? 0f : 0.35f, step);        // 물에 뜬 듯 가볍게 흔들린다
                bout.Blow(0);
                yield return Beat(step * 0.55f);
            }
            hero.Actor.Trail(bout.Aura, 0f);
            yield return Beat(0.22f);
        }

        /// <summary>상대 둘레를 물 흐르듯 돈다. 앞을 지날 때는 오른쪽을, 뒤를 지날 때는 왼쪽을 본다.</summary>
        private IEnumerator Weave(int mine, Bout bout, float seconds, float rounds)
        {
            for (float t = 0f; t < seconds && mine == glides && !skipping; t += Time.deltaTime)
            {
                float a = Mathf.PI + t / seconds * rounds * Mathf.PI * 2f;
                hero.Actor.Face(Mathf.Sin(a) <= 0f);
                hero.Actor.transform.position = bout.At(Mathf.Cos(a) * 1.75f, 0.18f + 0.18f * Mathf.Sin(a * 2f), Mathf.Sin(a) * 0.8f);
                yield return null;
            }
        }

        // ─────────────── 마지막 한 칼 ───────────────

        /// <summary>얼굴 앞에서 떨어지는 마지막 한 칼. 결마다 닿기까지의 박자가 다르다.</summary>
        private IEnumerator LastCut(Way way, Bout bout)
        {
            Vector3 chest = bout.Body;
            Color aura = bout.Aura;
            switch (way)
            {
                case Way.Heavy:
                {
                    // 화면을 다 덮는 칼이 기울어지듯 천천히 떨어지다, 끝에서 벼락처럼 닿는다.
                    var (across, tall, start, sweep, tilt) = Path(DotAct.Dive, true);
                    Do(DotAct.Dive, 1.3f, bout.At(-2.4f, 2.3f), bout.At(-1.2f, 0f), true, 0.5f);
                    App.Stage.Aim(StageShot.Orbit(bout.Mark + Vector3.up * 1.4f, bout.Turn * 18f, -12f, 8.6f, 5f), 0f);
                    App.Stage.Aim(StageShot.Orbit(bout.Mark + Vector3.up * 1f, bout.Turn * -8f, 5f, 7.4f), 0.65f);
                    for (int i = 0; i < 3; i++)
                        Slash.Heavy(chest + new Vector3(-1.6f, 0.2f, -0.7f + i * 0.1f), new Vector2(across, tall) * (1.95f - i * 0.28f), start, sweep, tilt, i == 0 ? 1.1f : 0.3f, i == 0 ? aura : Color.Lerp(aura, Color.white, 0.4f), 0.65f, 0.7f);
                    Sound.Play("heft", 1f, 0.8f, 0f);
                    yield return Beat(0.65f);
                    Quake(bout.Mark, aura, true, 1.6f);
                    Slash.Spray(chest + Vector3.back * 0.7f, 8, 13f, 0.2f, aura, 0.6f, 0.008f);
                    break;
                }
                case Way.Swift:
                {
                    // 실 한 올이 화면을 가로지른다. 아무 소리도 없다가, 그 선에서 세상이 갈라진다.
                    Do(DotAct.Final, 0.3f, hero.Actor.Home, bout.At(2.4f, 0f), true, 0.2f, 0.3f);
                    App.Stage.Aim(StageShot.Orbit(bout.Mark + Vector3.up * 1.1f, bout.Turn * -10f, 0f, 7.6f), 0.1f);
                    Slash.Line(chest + Vector3.back * 0.7f, 7f, 30f, 0.03f, Color.white, 0.8f);
                    Sound.Play("swish_quick", 1f, 1.3f, 0f);
                    yield return Beat(0.12f);
                    Do(DotAct.Land, 0.7f, bout.At(2.4f, 0f), bout.At(2.7f, 0f), true, 0.5f, 0.5f);
                    yield return Beat(0.24f);
                    Sound.Play("sheath", 1f, 0.9f, 0f);
                    yield return Beat(0.08f);
                    Slash.Line(chest + Vector3.back * 0.72f, 7f, 34f, 0.5f, aura, 0.8f);
                    for (int i = 0; i < 16; i++) Slash.Line(chest + (Vector3)(Random.insideUnitCircle * 0.8f) + Vector3.back * 0.7f, 7f + Random.Range(-32f, 32f), Random.Range(12f, 22f), Random.Range(0.03f, 0.1f), aura, 0.6f, i * 0.012f);
                    DotSpell.Cast("swift_cross", chest + Vector3.back * 0.5f, 6.4f, true, Glowing(aura), 0.8f);
                    break;
                }
                case Way.Feint:
                {
                    // 정면에서 뻗어 온 칼이 온 화면 앞에서 부서지고, 사방에 선 그림자가 하나로 모이며 등 뒤에서 벤다.
                    Do(DotAct.Final, 0.6f, hero.Actor.Home, bout.At(-1.9f, 0f), true, 0.6f, 0.2f);
                    App.Stage.Aim(StageShot.Orbit(bout.Mark + Vector3.up * 1f, bout.Turn * 28f, 2f, 7.4f, 5f), 0.12f);
                    Slash.Reach(bout.At(-5f, 1.1f), chest + new Vector3(-0.4f, 0f, -0.4f), 0.34f, aura, 0.6f);
                    Sound.Play("swish_heavy", 1f, 0.9f);
                    yield return Beat(0.3f);
                    hero.Actor.Phantom(aura, 0.5f);
                    hero.Actor.gameObject.SetActive(false);
                    DotSpell.Cast("mirage_break", chest + new Vector3(-0.5f, 0f, -0.5f), 4.4f, true, Glowing(aura, 0.6f), 0.8f);
                    Sound.Play("mirage", 1f, 1f, 0f);
                    yield return Beat(0.3f);
                    hero.Actor.gameObject.SetActive(true);
                    App.Stage.Aim(StageShot.Orbit(bout.Mark + Vector3.up * 1.1f, bout.Turn * -34f, 2f, 6.8f, -8f), 0.08f);
                    Do(DotAct.Spin, 0.6f, bout.At(1.6f, 0f), bout.At(1.1f, 0f), false, 0.3f, 0.2f);
                    yield return Beat(0.06f);
                    Cut(DotAct.Final, chest, false, aura, 1.7f, 0.75f);
                    Slash.Spray(chest + Vector3.back * 0.7f, 10, 13f, 0.13f, aura, 0.6f, 0.012f);
                    break;
                }
                case Way.Flow:
                {
                    // 온 물이 한 점으로 감겨 들었다가 크게 풀려 나간다.
                    Do(DotAct.Spin, 0.9f, hero.Actor.Home, bout.At(-1.2f, 0f), true, 0.5f);
                    App.Stage.Aim(StageShot.Orbit(bout.Mark + Vector3.up * 1.1f, bout.Turn * 40f, 14f, 8f, 6f), 0f);
                    App.Stage.Aim(StageShot.Orbit(bout.Mark + Vector3.up * 1.1f, bout.Turn * -24f, -5f, 7.4f, -4f), 1.1f);
                    for (int i = 0; i < 7; i++)
                        Slash.Whirl(chest + Vector3.back * (0.4f + i * 0.05f), new Vector2(4.4f, 2.4f) * (1f - i * 0.07f), i * 51f, 500f, 7f, i % 2 == 0 ? 0.32f : 0.13f, i % 2 == 0 ? aura : Color.Lerp(aura, Color.white, 0.5f), 1.5f, i * 0.03f);
                    Sound.Play("surge", 1f, 1f, 0f);
                    yield return Beat(0.42f);
                    Slash.Stream(chest + Vector3.back * 0.8f, 8f, 18f, 1.5f, 1.1f, 6, 0.42f, aura, 1.3f);
                    Slash.Stream(chest + Vector3.back * 0.7f, 172f, 18f, 1.3f, 1.3f, 5, 0.3f, aura, 1.3f);
                    DotSpell.Cast("flow_crest", chest + Vector3.back * 0.45f, 6.6f, true, Glowing(aura), 1f);
                    break;
                }
                default:
                    Do(DotAct.Final, 0.62f, hero.Actor.Home, bout.At(-1.25f, 0f), true, 0.36f);
                    // 등 뒤쪽에서 뛰어드는 몸을 쫓다가, 베는 순간 정면으로 돌아 나온다.
                    App.Stage.Aim(StageShot.Orbit(hero.Actor.Home + new Vector3(1.2f, 1.1f, 0f), 42f, 3f, 6.4f, 6f), 0f);
                    App.Stage.Aim(StageShot.Orbit(bout.Mark + Vector3.up * 1.1f, -14f, -4f, 7.8f), 0.3f);
                    Sound.Play("swish_heavy", 1f, 0.75f);
                    yield return Beat(0.2f);
                    Cut(DotAct.Final, chest, true, aura, 1.7f, 0.75f);
                    Slash.Spray(chest + Vector3.back * 0.7f, 14, 13f, 0.16f, aura, 0.7f, 0.008f);
                    break;
            }
            hero.Actor.Trail(aura, 0f);
            Otherworld.Burst(chest, aura, 260, way == Way.Flow ? 10f : 17f);
            App.StartCoroutine(Blaze(1f, 0.5f));
            Sound.Play("thunder", way == Way.Flow ? 0.6f : 1f, 1f, 0f);
        }

        /// <summary>무대 위에서 바로 쓰는 절초가 닿는 순간. 다른 세계를 열지 않아도 결은 보인다.</summary>
        private void Flourish(Way way, Vector3 chest, Vector3 foot, bool right)
        {
            Color aura = AuraOf(App.State.Alignment);
            switch (way)
            {
                case Way.Heavy: Quake(foot, aura, right, 0.85f); break;
                case Way.Swift:
                    for (int i = 0; i < 7; i++) Slash.Line(chest + new Vector3(0f, Random.Range(-0.4f, 0.4f), -0.7f), Random.Range(0f, 180f), 9f, 0.06f, aura, 0.34f, i * 0.03f);
                    break;
                case Way.Feint:
                    Slash.Line(chest + Vector3.back * 0.75f, right ? 8f : 172f, 11f, 0.12f, aura, 0.45f);
                    break;
                case Way.Flow:
                    Slash.Stream(chest + Vector3.back * 0.8f, right ? 6f : 174f, 10f, 0.9f, 1.15f, 5, 0.24f, aura, 1.0f);
                    Sound.Play("surge", 0.8f, 1.15f, 0f);
                    break;
            }
        }
    }
}
