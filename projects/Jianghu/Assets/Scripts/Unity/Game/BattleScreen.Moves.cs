using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Unity.Stage;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>보통 공격의 몸짓. 규칙은 피해만 내고, 어떻게 휘두르는지는 여기서 고른다.</summary>
    internal sealed partial class BattleScreen
    {
        /// <summary>내려베기 · 찌르기 · 올려베기 · 돌려베기 · 뛰어올라 내려찍기 · 스쳐 지나가기.</summary>
        private enum Move { Down, Thrust, Rise, Spin, Chop, Pass }

        private const float ChopHeight = 1.7f;

        private readonly List<Move> choices = new List<Move>();

        /// <summary>
        /// 바로 앞의 두 번과 다른 몸짓을 고른다. 올려베기와 돌려베기는 그 그림(<see cref="DotActs"/>)이 있는 사람만 한다.
        /// 뛰어들거나 지나치는 것은 다가설 때만, 지나치는 것은 한 사람을 한 번 벨 때만이다.
        /// </summary>
        private Move Pick(Side from, MartialArt art, bool opening, bool alone)
        {
            bool fist = art.Discipline == Discipline.Fist;
            choices.Clear();
            choices.Add(Move.Down);
            choices.Add(Move.Thrust);
            if (from.Actor.Skilled) { choices.Add(Move.Rise); choices.Add(Move.Spin); }
            if (opening) choices.Add(Move.Chop);
            if (opening && alone && !fist) choices.Add(Move.Pass);
            for (int i = choices.Count - 1; i >= 0 && choices.Count > 1; i--)
                if (choices[i] == from.Last || (choices[i] == from.Before && choices.Count > 2)) choices.RemoveAt(i);
            Move move = choices[Random.Range(0, choices.Count)];
            from.Before = from.Last;
            from.Last = move;
            return move;
        }

        /// <summary>몸짓을 시작한다. 닿는 순간은 <paramref name="meet"/> 초 뒤다.</summary>
        private void Swing(Side from, Move move, Vector3 reach, bool right, float seconds, float meet, Color tint)
        {
            DotActor actor = from.Actor;
            Vector3 ahead = right ? Vector3.right : Vector3.left;
            switch (move)
            {
                case Move.Rise: actor.Perform(DotAct.Rise, seconds); break;
                case Move.Spin: actor.Perform(DotAct.Spin, seconds); break;
                case Move.Thrust:
                    actor.Play(DotMotion.Thrust, seconds);
                    App.StartCoroutine(actor.MoveTo(reach + ahead * 0.35f, meet));
                    break;
                case Move.Chop:
                    if (actor.Skilled) actor.Perform(DotAct.Dive, seconds); else actor.Play(DotMotion.Slash, seconds);
                    App.StartCoroutine(actor.MoveTo(reach, meet));
                    break;
                case Move.Pass:
                    if (actor.Skilled) actor.Perform(DotAct.Dash, seconds); else actor.Play(DotMotion.Thrust, seconds);
                    actor.Trail(tint * 0.5f, 0.05f);
                    App.StartCoroutine(actor.MoveTo(reach + ahead * 2.6f, meet * 1.3f));
                    break;
                default: actor.Play(DotMotion.Slash, seconds); break;
            }
        }

        /// <summary>칼이 지나간 자국. 휘두른 쪽을 따라 눕히고 뒤집는다.</summary>
        /// <summary>빛의 색. 기운의 색을 짙게 하고 흰 심이 남게 조금 섞는다.</summary>
        private static Color RayInk(Color tint) => Color.Lerp(Otherworld.Pure(tint), Color.white, 0.18f) * 1.15f;

        private static void Mark(ArtLook look, Move move, Vector3 chest, float height, bool right, float seconds, bool bright = false)
        {
            Vector3 at = chest;
            // 도트 자국 위에 같은 꼴의 빛을 더한다. 가운데는 희게 타고 가장자리에 기운의 색이 남는다.
            if (bright)
            {
                DotSpell ray = DotSpell.Shine(move == Move.Thrust ? "thrust" : look.Ray, at, height * 1.25f, move == Move.Rise ? !right : right, RayInk(look.Tint), seconds * 0.9f);
                if (move == Move.Rise && ray != null) ray.transform.Rotate(0f, 0f, 180f);
            }
            switch (move)
            {
                case Move.Rise: DotSpell.Cast(look.Slash, at, height, !right, look.Tint, seconds).transform.Rotate(0f, 0f, 180f); break;      // 거꾸로 돌리고 좌우를 바꾸면 아래에서 위로 벤 자국이다
                case Move.Spin: Cut(DotAct.Spin, chest, right, look.Tint, 0.62f, seconds * 0.7f); break;
                case Move.Pass: Cut(DotAct.Dash, chest, right, look.Tint, 0.75f, seconds * 0.7f); break;
                case Move.Thrust: if (Stabs(look.Thrust)) Stab(at, height, right, look.Tint, seconds, bright); else DotSpell.Cast(look.Thrust, at, height, right, look.Tint, seconds); break;
                default: if (Stabs(look.Slash)) Stab(at, height, right, look.Tint, seconds, bright); else DotSpell.Cast(look.Slash, at, height * (move == Move.Chop ? 1.15f : 1f), right, look.Tint, seconds); break;
            }
        }

        private static bool Stabs(string mark) => mark.EndsWith("_thrust");

        /// <summary>
        /// 찌른 자국. 가는 날 한 줄이 몸을 향해 곧게 뻗고 실 같은 바람 두 줄이 따른다.
        /// 그림(spear_thrust)은 고리가 겹친 뭉치라 비켜서는 몸까지 덮었다(2026-12-25). 빗나가면 바람만 남긴다.
        /// </summary>
        private static void Stab(Vector3 chest, float height, bool right, Color tint, float seconds, bool landed)
        {
            float way = right ? 1f : -1f, angle = right ? 0f : 180f, size = height / PlainSize, meet = seconds * DotSpell.HitAt;
            Color pale = Color.Lerp(tint, Color.white, 0.6f);
            Vector3 at = chest + Vector3.left * way * 0.5f * size;
            Slash.Line(at, angle, (landed ? 4.6f : 3.6f) * size, (landed ? 0.13f : 0.07f) * size, landed ? Color.white : pale, seconds * 0.45f, meet * 0.55f);
            for (int i = -1; i <= 1; i += 2)
                Slash.Line(at + new Vector3(-way * 0.5f, i * 0.24f, 0f) * size, angle, 2.6f * size, 0.03f, pale, seconds * 0.5f, meet * 0.7f);
        }
    }
}
