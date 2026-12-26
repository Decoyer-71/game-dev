using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Unity.Stage;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 치지 않는 절초 둘. 내공은 우리 모두를 돌보고 호신강기를 두르며, 경공은 우리 모두를 한 번 더 움직이게 한다.
    /// 영상도 얼굴도 없이 싸움터에서 바로 터진다 — 칠 상대가 없는데 칼을 뽑아 보이면 헛칼질로 읽힌다.
    /// </summary>
    internal sealed partial class BattleScreen
    {
        private static readonly Color WindInk = new Color(0.55f, 1.05f, 0.86f);

        private IEnumerator Boon(ArtKind kind, string name)
        {
            bool heals = kind == ArtKind.Internal;
            Time.timeScale = 0.15f;
            hud.HideCallout();
            Sound.Play("finisher", 0.9f, heals ? 1f : 1.25f, 0f);
            Unskip();
            App.StartCoroutine(Banner(name, InkUi.Paper, 1.25f));
            App.Stage.Aim(StageShot.CloseOn(hero.Actor.Home.x), 0.35f);
            hero.Actor.Flash(heals ? InkUi.Gold : WindInk, 1.2f);
            App.StartCoroutine(App.Stage.Mute(0.55f, 0.25f));
            yield return Beat(1.05f);
            Unskip();
            Time.timeScale = Pace;
            App.Stage.Aim(StageShot.Battle, 0.3f);

            IReadOnlyList<CombatLogEntry> log = battle.UseFinisher(kind);
            yield return heals ? Mended() : Hastened();
            yield return Play(log, FinisherSize);
            yield return App.Stage.Mute(0f, 0.3f);
        }

        /// <summary>기운이 나에게서 번져 우리 모두를 감싼다.</summary>
        private IEnumerator Mended()
        {
            DotSpell.Cast("finisher_qi", hero.Actor.Chest, 4.6f, true, ArtLook.Glow, 1.5f);
            yield return Wait(0.6f);
            Sound.Play("heal", 0.9f, 1f, 0f);
            int index = 0;
            foreach (Side side in Ours())
            {
                Impact.Embrace(side.Actor.Home, HealInk, 1.6f);
                DotSpell.Cast("heal", side.Actor.Chest, 3.6f, true, ArtLook.Glow, 1.1f);
                Slash.Halo(side.Actor.Chest, 1.15f, 0.07f, HealInk, 0.9f);
                int ward = battle.WardOf(index++);
                if (ward > 0) Pop(side.Actor.OverHead, "호신강기 " + ward, InkUi.Sky, 26);          // 가슴에는 회복한 수가 뜬다
            }
            hud.Refresh(false);
        }

        /// <summary>바람이 우리 쪽을 훑고 지나가면, 저마다 잔상을 남기며 한 걸음 앞으로 나선다.</summary>
        private IEnumerator Hastened()
        {
            Sound.Play("mirage", 0.9f, 1.1f, 0f);
            Sound.Play("dash", 0.8f, 1f, 0f);
            Vector3 middle = Vector3.zero;
            foreach (Side side in Ours()) middle += side.Actor.OverHead / Ours().Count;
            Splash(middle + Vector3.up * 0.3f, "한 번 더", InkUi.Jade, 64f, 0.8f);          // 사람마다 찍으면 서로 겹친다
            foreach (Side side in Ours())
            {
                Vector3 chest = side.Actor.Chest;
                for (int i = 0; i < 4; i++) Slash.Line(chest + new Vector3(-0.4f, -0.7f + i * 0.45f, -0.1f), 2f, 3.6f + i * 0.5f, 0.05f, WindInk, 0.4f, i * 0.04f);
                DotSpell.Cast("dust", side.Actor.Home + Vector3.up * 0.7f, 2.2f, true, WindInk, 0.4f);
                side.Actor.Trail(WindInk, 0.03f);
                side.Actor.Play(DotMotion.Leap, 0.4f);
                App.StartCoroutine(StepUp(side.Actor));
                yield return Wait(0.09f);
            }
            hud.Refresh(false);
            yield return Wait(0.5f);
        }

        private static IEnumerator StepUp(DotActor who)
        {
            Vector3 home = who.Home;
            yield return who.MoveTo(home + Vector3.right * 1.1f, 0.16f, 0.12f);
            yield return who.MoveTo(home, 0.24f, 0.2f);
            who.Trail(WindInk, 0f);
        }

        /// <summary>서 있는 우리 편. 나부터 동료의 차례다.</summary>
        private List<Side> Ours()
        {
            var ours = new List<Side> { hero };
            foreach (Side mate in mates) if (mate.Standing) ours.Add(mate);
            return ours;
        }
    }
}
