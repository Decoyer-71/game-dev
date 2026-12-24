using System.Collections;
using Jianghu.Core.Martial;
using Jianghu.Unity.Stage;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 절초를 여는 장면. 세 사람을 서로 다른 눈으로 본다 —
    /// 도경은 등 뒤에서, 강운은 제 눈으로, 위지헌은 그 앞에 선 적의 눈으로.
    /// </summary>
    internal sealed partial class BattleScreen
    {
        /// <param name="whole">화면의 단추가 치워졌는가.</param>
        /// <param name="opened">다른 세계를 먼저 연 사람(위지헌)은 그 세계를 넘긴다. 받은 쪽이 닫는다.</param>
        private IEnumerator Unsheathe(bool full, bool whole, System.Action<Otherworld> opened)
        {
            switch (App.State.Alignment)
            {
                case Alignment.Unorthodox: return Shouldering(full, whole);
                case Alignment.Demonic: return Descend(full, opened);
                default: return Drawing(full);
            }
        }

        /// <summary>도경 — 등 뒤에서 멀리 선 적을 바라본다. 도를 당기는 순간 뛰쳐나간다.</summary>
        private IEnumerator Shouldering(bool full, bool whole)
        {
            BackView back = BackView.Open(Root, App.HeroSelf, hero.Actor, whole);
            if (back == null) yield break;
            App.Stage.Aim(StageShot.Shoulder(FrontFoeX()), full ? 0.45f : 0.25f);
            yield return Beat(full ? 0.45f : 0.15f);
            // 무릎을 굽히며 도를 등 뒤로 당긴다. 당겨진 도에 불이 붙는 순간 뛰쳐나간다.
            back.Draw((full ? 1.35f : 0.6f) / Pace);
            Sound.Play("sheath", 0.8f, 0.8f, 0f);
            yield return Till(() => back.Reached(1.45f));
            back.Push();
            App.Stage.Punch(2f);
            Sound.Play("parry", 0.8f, 0.7f, 0f);
            yield return Till(() => back.Reached(2.55f));
            back.Leave();
        }

        /// <summary>강운 — 두 손이 칼집을 쥐고, 엄지가 코등이를 민다. 날이 드러나며 맑은 눈이 비친다.</summary>
        private IEnumerator Drawing(bool full)
        {
            DrawView hands = DrawView.Open(Root, App.HeroSelf, hero.Actor);
            if (hands == null) yield break;
            App.Stage.Aim(StageShot.Eyes(FrontFoeX()), full ? 0.45f : 0.25f);
            App.StartCoroutine(App.Stage.Mute(0.55f, 0.35f));
            yield return Beat(full ? 0.4f : 0.15f);
            hands.Draw((full ? 1.6f : 0.7f) / Pace);
            Sound.Play("sheath", 0.9f, 1f, 0f);
            yield return Till(() => hands.Reached(1.35f));         // 날이 칼집을 빠져나온다
            hands.Push();
            App.StartCoroutine(Blaze(0.4f, 0.16f));
            App.Stage.Punch(3f);
            Sound.Play("parry", 0.9f, 1.05f, 0f);
            Sound.Play("blade_song", 0.7f, 1.15f, 0f);
            yield return Till(() => hands.Reached(2.85f));         // 날에 두 눈이 비친다
            hands.Leave();
        }

        /// <summary>위지헌 — 무대가 먼저 캄캄해지고, 적의 등 너머로 거대한 모습이 내려다본다. 한 걸음 내딛으며 칼에 마기가 붙는다.</summary>
        private IEnumerator Descend(bool full, System.Action<Otherworld> opened)
        {
            if (!skipping) yield return App.Stage.Mute(0.9f, 0.18f);
            Otherworld world = Otherworld.Open(App.Stage, App.HeroSelf, AuraOf(App.State.Alignment));
            yield return App.Stage.Mute(0f, 0f);
            if (world == null) yield break;
            opened(world);
            hero.Actor.gameObject.SetActive(false);
            // 적은 오른쪽 아래에 작게 서고, 그는 화면을 다 차지한다.
            Vector3 foe = Vector3.right * FrontFoeX();
            App.Stage.Aim(StageShot.Orbit(foe + new Vector3(-1.9f, 2.15f, 0f), 0f, -5f, 8.8f), 0f);
            App.Stage.Aim(StageShot.Orbit(foe + new Vector3(-1.7f, 2.0f, 0f), 0f, -7f, 8.0f), full ? 2.2f : 0.9f);
            world.Scene("abyss", 1.3f, 1.12f, 2.4f, 1.5f);
            world.Miasma(0.06f);
            Reel step = world.Figure("front", Reel.FrontCell, 1.16f, new Vector3(-0.10f, -0.02f, 0.97f), new Vector3(-0.10f, -0.05f, 1.14f), full ? 2.1f : 0.9f);
            step?.Seek(full ? 0f : 0.5f).Play(2.9f, (full ? 1.4f : 2.7f) * Pace, 0.5f);
            Sound.Play("finisher", 0.5f, 0.5f, 0f);
            yield return Till(() => step == null || step.At >= 1.35f);         // 칼에 마기가 붙는다
            Sound.Play("blade_song", 0.9f, 0.7f, 0f);
            yield return Till(() => step == null || step.At >= 1.8f);          // 발이 땅을 디딘다
            App.Stage.Shake(0.12f);
            App.Stage.Punch(2f);
            Sound.Play("hit_heavy", 0.5f, 0.6f, 0f);
            yield return Till(() => step == null || step.At >= 2.8f);
            world.HideFace();
            world.Dark();
            hero.Actor.gameObject.SetActive(true);
        }
    }
}
