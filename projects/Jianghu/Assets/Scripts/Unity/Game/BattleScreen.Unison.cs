using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>동료와 함께 서는 자리 · 합공 · 동료의 절초.</summary>
    internal sealed partial class BattleScreen
    {
        /// <summary>동료 수에 따른 자리(가로, 깊이). 주인공보다 반걸음 뒤다.</summary>
        private static readonly Vector2[][] MateSpots =
        {
            new[] { new Vector2(-3.05f, 0.7f) },
            new[] { new Vector2(-2.95f, 0.8f), new Vector2(-3.35f, -0.6f) },
        };

        public static readonly KeyCode[] UnisonKeys = { KeyCode.A, KeyCode.S };

        private readonly List<Side> mates = new List<Side>();
        private int wantedMate = -1;

        private void Muster(IReadOnlyList<string> looks)
        {
            if (battle.AllyCount == 0) return;
            Vector2[] spots = MateSpots[Mathf.Min(battle.AllyCount, MateSpots.Length) - 1];
            for (int i = 0; i < battle.AllyCount; i++)
            {
                Combatant who = battle.AllyAt(i).Fighter;
                Vector2 spot = FormationBanner.SpotOf(battle, i + 1, spots[i % spots.Length]);
                var side = new Side { Name = who.Name, Ours = true, Actor = App.Stage.Enter(looks[i], spot.x, true, spot.y), MaxHealth = who.Stats.MaxHealth, Weapon = WeaponOf(who) };
                mates.Add(side);
                sides[side.Name] = side;
            }
        }

        /// <summary>둘의 얼굴이 먹띠를 타고 엇갈려 들어오고, 잇달아 한 사람을 친다.</summary>
        private IEnumerator Unison(int index)
        {
            Side mate = mates[index];
            yield return Until(hero);
            yield return Until(mate);
            MartialArt art = (battle.AllyAt(index).Signature ?? battle.AllyAt(index).Fighter.Loadout.Attack).Art;
            hero.Actor.Flash(AuraOf(App.State.Alignment), 1.1f);
            mate.Actor.Flash(InkUi.Gold, 1.1f);
            yield return Herald(art.Name, mate.Name + " · 합공", hero.Actor.Home.x, 1.2f, (mate.Actor.Look, 660f, 420f, 0.12f), (App.HeroFace, 720f, 10f, 0f));
            yield return Play(battle.UseUnison(index), FinisherSize, "finisher_strike");
            yield return App.Stage.Mute(0f, 0.3f);
        }

        /// <summary>
        /// 동료의 절초. 얼굴이 먹띠를 타고 들어와 이름을 부르고 바로 친다. 스스로 쓰는 것이라 자주 나오므로 내 절초보다 훨씬 짧다.
        /// </summary>
        private IEnumerator MateFinisher(int index)
        {
            Side mate = mates[index];
            yield return Until(mate);
            MartialArt art = battle.AllyFinisherArt(index).Art;
            bool heals = battle.AllyFinisherKind(index) == ArtKind.Internal;
            Color aura = ArtLook.Of(art).Aura ?? AuraOf(App.State.Alignment);
            mate.Actor.Flash(InkUi.Gold, 1.2f);
            DotSpell.Cast("finisher_qi", mate.Actor.Chest, 3f, true, ArtLook.Glow, 0.8f);
            Impact.Flood(mate.Actor.Chest + Vector3.back, aura, 22f, 7f, 0.8f);
            yield return Herald(art.Name, mate.Name + " · 절초", mate.Actor.Home.x, 0.95f, (mate.Actor.Look, 720f, 10f, 0f));
            IReadOnlyList<CombatLogEntry> log = battle.UseAllyFinisher(index);
            if (heals)
            {
                Sound.Play("heal", 0.9f, 1f, 0f);
                foreach (Side side in sides.Values)
                {
                    if (!side.Ours || !side.Standing) continue;
                    Impact.Embrace(side.Actor.Home, HealInk, 1.6f);
                    DotSpell.Cast("heal", side.Actor.Chest, 3.4f, true, ArtLook.Glow, 1.1f);
                }
                hud.Refresh(false);
            }
            yield return Play(log, FinisherSize, heals ? null : "finisher_strike");
            yield return App.Stage.Mute(0f, 0.3f);
        }

        /// <summary>시간을 늦추고 먹띠 위로 얼굴과 초식 이름을 보인다. 합공과 동료의 절초가 함께 쓴다.</summary>
        private IEnumerator Herald(string art, string under, float at, float seconds, params (string look, float tall, float x, float after)[] who)
        {
            Time.timeScale = 0.15f;
            hud.HideCallout();
            Sound.Play("finisher", 0.9f, 1f, 0f);
            Unskip();
            Bare(true);
            tally.Show(false);
            App.Stage.Aim(StageShot.CloseOn(at), 0.35f);
            App.StartCoroutine(App.Stage.Mute(0.55f, 0.25f));
            GameObject faces = InkUi.Group(Root, "Duo");
            InkUi.Place(faces, 0, 0, 1, 1);
            faces.transform.SetAsFirstSibling();
            Image wash = InkUi.Fill(faces.transform, "Wash", new Color(1f, 1f, 1f, 0.96f));
            wash.sprite = InkUi.Frame("Wash");
            InkUi.Place(wash.gameObject, 0, 0, 1, 0, -160, -10, -160, -470);
            foreach (var face in who) App.StartCoroutine(SlideIn(faces.transform, face.look, face.tall, face.x, face.after));
            App.StartCoroutine(Banner(art, InkUi.Paper, seconds + 0.15f, under, 0.42f));
            yield return Beat(seconds);
            Object.Destroy(faces);
            Bare(false);
            tally.Show(true);
            Unskip();
            Time.timeScale = Pace;
            App.Stage.Aim(StageShot.Battle, 0.3f);
            App.StartCoroutine(Blaze(0.35f, 0.18f));
        }

        /// <summary>흉상 하나가 왼쪽에서 미끄러져 들어와 천천히 흐른다.</summary>
        private static IEnumerator SlideIn(Transform parent, string look, float tall, float x, float after)
        {
            Texture2D bust = DotSheet.LoadPortrait(look);
            if (bust == null) yield break;
            RawImage face = InkUi.Picture(parent, "Bust " + look, bust);
            RectTransform rect = InkUi.Pin(face.gameObject, 0f, 0f, -1200, 0, tall * bust.width / bust.height, tall, 0f, 0f);
            for (float t = 0f; face != null; t += Tick.Step)
            {
                float rush = 1f - Mathf.Clamp01((t - after) / 0.2f);
                rect.anchoredPosition = new Vector2(x + t * 26f - rush * rush * 1400f, 0f);
                yield return null;
            }
        }
    }
}
