using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Unity.Stage;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 무엇에 맞았는가 — 벤 것은 몸을 가로지르고, 찌른 것은 등 뒤로 꿰뚫고, 때린 것은 둥글게 퍼지고, 던진 것은 날아와 박힌다.
    /// 넷이 같은 불꽃을 튀기면 무슨 무공인지 눈으로 알 수 없다.
    /// </summary>
    internal sealed partial class BattleScreen
    {
        /// <summary>None 은 절초처럼 제 연출이 따로 있는 것.</summary>
        private enum Touch { None, Cut, Pierce, Blunt, Thrown }

        /// <summary>지금 들어가는 공격. <see cref="Strike"/> 가 정하고 <see cref="Land"/> 가 읽는다.</summary>
        private Touch touch;
        private Move touching;

        /// <summary>암기가 날아가는 시간(초). 이보다 짧으면 눈이 못 따라간다.</summary>
        private const float Flight = 0.2f;

        /// <summary>허점을 꿰는 암기가 날아가는 시간. 눈으로 좇을 수 없게 빠르다.</summary>
        private const float Snap = 0.09f;

        private static Touch TouchOf(MartialArt art, Move move)
        {
            switch (art.Discipline)
            {
                case Discipline.Fist: return Touch.Blunt;
                case Discipline.Spear: return move == Move.Spin || move == Move.Rise ? Touch.Cut : Touch.Pierce;
                default: return move == Move.Thrust ? Touch.Pierce : Touch.Cut;
            }
        }

        /// <summary>맞은 자리에 남는 결. <paramref name="heavy"/> 면 크게.</summary>
        private void Bite(Vector3 at, bool right, bool last, bool heavy, Color ink)
        {
            float way = right ? 1f : -1f, size = last ? heavy ? 1.35f : 1f : 0.7f, stay = last ? 0.34f : 0.2f;
            Color pale = Color.Lerp(ink, Color.white, 0.55f);
            switch (touch)
            {
                case Touch.Pierce:
                    // 한 줄이 몸을 지나 등 뒤로 빠지고, 빠진 자리에서만 좁게 튄다.
                    Slash.Line(at + Vector3.right * way * 0.9f, right ? 0f : 180f, 6.2f * size, 0.085f * size, ink, stay);
                    for (int i = 0; i < (last ? 5 : 2); i++)
                    {
                        float lean = (i - (last ? 2f : 0.5f)) * 11f;
                        Vector3 fan = Quaternion.Euler(0f, 0f, lean) * Vector3.right;
                        Slash.Line(at + new Vector3(fan.x * way, fan.y, 0f) * 1.7f * size, right ? lean : 180f - lean, 1.7f * size, 0.04f, pale, stay * 0.9f, 0.03f);
                    }
                    break;

                case Touch.Blunt:
                    // 선이 없다. 충격이 둥글게 퍼지고 발밑의 먼지가 함께 밀린다.
                    Slash.Halo(at, 1.05f * size, 0.10f * size, ink, stay + 0.12f);
                    if (!last) break;
                    Slash.Halo(at, 1.75f * size, 0.05f, pale, stay + 0.24f);
                    Slash.Ring(at + Vector3.down * 0.9f, 2.1f * size, 0.07f, pale, 0.36f);
                    break;

                case Touch.Thrown:
                    Slash.Spray(at, last ? 4 : 2, 2.2f * size, 0.04f, pale, 0.22f);
                    break;

                default:
                {
                    // 벤 방향으로 길게 한 줄, 그 끝에서 같은 쪽으로 튄다.
                    float slope = touching == Move.Rise ? 52f : touching == Move.Spin || touching == Move.Pass ? 5f : -52f;
                    float angle = right ? slope : 180f - slope;
                    Vector3 along = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad), 0f);
                    Slash.Line(at, angle, 5.0f * size, 0.10f * size, ink, stay);
                    if (!last) break;
                    Slash.Line(at + Vector3.right * way * 0.16f, angle, 3.8f * size, 0.035f, pale, stay, 0.04f);
                    for (int i = 0; i < 3; i++) Slash.Line(at + along * (1.3f + i * 0.25f) * size, angle + (i - 1) * 16f, 1.3f * size, 0.035f, pale, stay * 0.8f, 0.05f);
                    break;
                }
            }
        }

        /// <summary>무슨 암기인가. 표법은 표창을, 비처럼 뿌리는 무공은 침을, 나머지는 비도를 던진다.</summary>
        private static Missile.Kind MissileOf(MartialArt art) =>
            art.Name.Contains("표") ? Missile.Kind.Dart : art.Name.Contains("우") || art.Name.Contains("포") ? Missile.Kind.Needle : Missile.Kind.Knife;

        /// <summary>
        /// 던지는 무공. 다가서지 않고 제자리에서 한 발 내디며 던진다. 맞으면 박히고, 피하면 지나가고, 막으면 튕긴다.
        /// </summary>
        private IEnumerator Hurl(Side from, List<CombatLogEntry> strikes, MartialArt art, ArtLook look, Tempo tempo, int cuts, float size, string finisher)
        {
            bool right = from.Ours;
            Vector3 ahead = right ? Vector3.right : Vector3.left;
            DotActor actor = from.Actor;
            Missile.Kind kind = MissileOf(art);
            CombatLogEntry telling = Telling(from, strikes, finisher);
            touch = Touch.Thrown;
            actor.Play(DotMotion.Leap, 0.2f);
            Sound.Play("step", 0.7f, 1.1f);
            yield return actor.MoveTo(actor.Home + ahead * 0.8f, 0.16f, 0.25f);

            for (int cut = 0; cut < cuts; cut++)
            {
                bool last = cut == cuts - 1;
                float swing = last ? Mathf.Max(0.46f, tempo.Swing) : 0.28f, lead = 0.16f;
                actor.Play(cut % 2 == 0 ? DotMotion.Slash : DotMotion.Thrust, swing);
                bool pierces = last && telling != null;
                if (pierces)
                {
                    yield return Wait(swing * 0.22f);
                    yield return SlowDraw(actor, ahead, sides[telling.TargetName], look.Tint, swing * 0.14f);
                }
                else yield return Wait(swing * 0.36f);

                float flight = pierces ? Snap : Flight;
                int volley = kind == Missile.Kind.Needle ? last ? 7 : 4 : last ? 3 : 1;
                if (size > PlainSize && last) volley = volley * 2 + 1;
                float step = volley > 4 ? 0.018f : pierces ? 0.04f : 0.07f, wind = (volley - 1) * step;       // 곁의 것이 먼저 떠나고 가슴을 맞히는 것이 마지막에 닿는다
                Vector3 hand = actor.Chest + ahead * 0.55f + Vector3.up * 0.18f;
                Sound.Play("swish_quick", 1f, kind == Missile.Kind.Needle ? 1.35f : 1.15f);
                foreach (CombatLogEntry strike in strikes)
                {
                    Side struck = sides[strike.TargetName];
                    bool missed = strike.LandedHits == 0;
                    if (missed && cut > 0) continue;
                    Missile.Fate fate = FormationRule.IsGuarded(strike) ? Missile.Fate.Glance : missed ? Missile.Fate.Pass : last && Blocks(struck, strike) ? Missile.Fate.Glance : Missile.Fate.Stick;
                    Vector3 chest = struck.Actor.Home + (struck.Actor.Chest - struck.Actor.transform.position);
                    if (fate == Missile.Fate.Glance) chest -= ahead * 0.55f;
                    for (int k = 0; k < volley; k++)
                    {
                        // 하나는 가슴으로, 나머지는 어깨와 허리로. 나란히 날지 않게 하나씩 띄엄띄엄 떠난다.
                        float spread = k == 0 ? 0f : (k % 2 == 0 ? 1f : -1f) * ((k + 1) / 2) * (volley > 4 ? 0.13f : 0.26f);
                        Vector3 mark = chest + new Vector3(-ahead.x * 0.12f + Random.Range(-0.05f, 0.05f), (missed ? 1f : 0.55f) * spread + Random.Range(-0.03f, 0.03f), -0.05f * k);
                        Missile.Throw(kind, hand + Vector3.up * spread * 0.2f, mark, flight, fate, look.Tint, struck.Actor.transform, (volley - 1 - k) * step);
                    }
                    if (volley > 1) App.StartCoroutine(Follow(volley > 4 ? 3 : 2));
                }

                lead = Mathf.Min(lead, wind + flight);
                yield return Wait(wind + flight - lead);
                foreach (CombatLogEntry strike in strikes) if (last || cut == 0) Defend(sides[strike.TargetName], strike, Move.Thrust, lead, cut == 0, last);
                yield return Wait(lead);

                bool landed = false, killed = false;
                foreach (CombatLogEntry strike in strikes)
                {
                    Side struck = sides[strike.TargetName];
                    if (strike.LandedHits > 0 && last && !Blocks(struck, strike))
                    {
                        Vector3 chest = struck.Actor.Chest;
                        bool grand = size > PlainSize && look.Bloom != null;
                        if (finisher != null) DotSpell.Cast(finisher, chest, size, right, ArtLook.Glow, 1.1f);
                        if (grand) DotSpell.Cast(look.Bloom, chest + Vector3.up * 0.35f, size * 1.2f, right, ArtLook.Glow, 1f);
                        if (look.Energy != null)
                        {
                            DotSpell.Cast(look.Energy, chest, size * 0.85f, right, ArtLook.Glow, 0.6f);
                            Impact.Cloud(chest + Vector3.forward * 0.3f, look.Tint, size * 0.8f, 0.8f);
                        }
                        if (look.Burst != null) DotSpell.Shine(look.Burst, chest, size * 0.9f, right, new Color(1.25f, 1.25f, 1.25f), 0.7f);
                    }
                    Land(struck, strike, cut, cuts, tempo, right);
                    landed |= strike.LandedHits > 0;
                    killed |= last && strike.LandedHits > 0 && strike.TargetHealthAfter <= 0;
                }
                if (landed && last) Kindle(look);
                if (killed) App.Stage.Punch(4.5f);
                if (last && telling != null) yield return SlowOut(killed ? 0.16f : tempo.Stop);
                else if (killed)
                {
                    yield return Hold(0.16f);
                    yield return Hold(0.55f, 0.22f);
                }
                else if (landed) yield return Hold(last ? tempo.Stop : 0.03f);
                if (cut == 0 && strikes.Exists(FormationRule.IsGuarded)) { yield return Hold(0.12f); yield return Hold(0.5f, 0.25f); }
                yield return Wait(last ? 0.16f : 0.05f);
            }

            touch = Touch.None;
            from.FreeAt = Time.time + 0.3f;
            actor.Play(DotMotion.Leap, 0.26f);
            App.StartCoroutine(actor.MoveTo(actor.Home, 0.24f, 0.25f));
            yield return Wait(tempo.Gap + 0.14f);
        }

        /// <summary>잇달아 떠나는 소리.</summary>
        private IEnumerator Follow(int count)
        {
            for (int i = 1; i < count; i++)
            {
                yield return Wait(0.05f);
                Sound.Play("swish_quick", 0.6f, 1.25f + i * 0.1f);
            }
        }
    }
}
