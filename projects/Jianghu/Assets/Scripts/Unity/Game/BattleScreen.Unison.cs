using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>동료와 함께 서는 자리와 합공.</summary>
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
            Time.timeScale = 0.15f;
            hud.HideCallout();
            Sound.Play("finisher", 0.9f, 1f, 0f);
            Unskip();
            Bare(true);
            tally.Show(false);
            App.Stage.Aim(StageShot.CloseOn(hero.Actor.Home.x), 0.35f);
            App.StartCoroutine(App.Stage.Mute(0.55f, 0.25f));
            Color aura = AuraOf(App.State.Alignment);
            hero.Actor.Flash(aura, 1.1f);
            mate.Actor.Flash(InkUi.Gold, 1.1f);
            GameObject faces = InkUi.Group(Root, "Duo");
            InkUi.Place(faces, 0, 0, 1, 1);
            faces.transform.SetAsFirstSibling();
            Image wash = InkUi.Fill(faces.transform, "Wash", new Color(1f, 1f, 1f, 0.96f));
            wash.sprite = InkUi.Frame("Wash");
            InkUi.Place(wash.gameObject, 0, 0, 1, 0, -160, -10, -160, -470);
            App.StartCoroutine(SlideIn(faces.transform, mate.Actor.Look, 660f, 420f, 0.12f));
            App.StartCoroutine(SlideIn(faces.transform, App.HeroFace, 720f, 10f, 0f));
            App.StartCoroutine(Banner(art.Name, InkUi.Paper, 1.35f, mate.Name + " · 합공", 0.42f));
            yield return Beat(1.2f);
            Object.Destroy(faces);
            Bare(false);
            tally.Show(true);
            Unskip();
            Time.timeScale = Pace;
            App.Stage.Aim(StageShot.Battle, 0.3f);
            App.StartCoroutine(Blaze(0.35f, 0.18f));
            yield return Play(battle.UseUnison(index), FinisherSize, "finisher_strike");
            yield return App.Stage.Mute(0f, 0.3f);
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
