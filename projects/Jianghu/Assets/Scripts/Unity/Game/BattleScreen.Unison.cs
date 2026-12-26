using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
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
        private string secretNamed;          // 동료가 절대비기를 치는 동안 초식 이름 대신 외치는 이름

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
                Reel.Await(MateFilm.SheetOf(looks[i]));
                Sound.Rehearse(looks[i]);
            }
        }

        /// <summary>둘의 얼굴이 먹띠를 타고 엇갈려 들어오고, 잇달아 한 사람을 친다.</summary>
        private IEnumerator Unison(int index)
        {
            Side mate = mates[index];
            yield return Until(hero);
            yield return Until(mate);
            MartialArt art = (battle.AllyAt(index).Signature ?? battle.AllyAt(index).Fighter.Loadout.Attack).Art;
            hero.Actor.Flash(Tone.Aura, 1.1f);
            mate.Actor.Flash(InkUi.Gold, 1.1f);
            MateSecret duo = battle.AllyAt(index).Duo;          // 둘만의 합격기가 열렸으면 그 이름을 부른다
            yield return Herald(duo?.Name ?? art.Name, mate.Name + (duo == null ? " · 합공" : " · " + duo.Words), hero.Actor.Home.x, 1.2f, (mate.Actor.Look, 660f, 420f, 0.12f), (App.HeroFace, 720f, 10f, 0f));
            IReadOnlyList<CombatLogEntry> log = battle.UseUnison(index);
            if (duo != null && duo.Heals) Tend();
            yield return Play(log, FinisherSize, "finisher_strike");
            yield return App.Stage.Mute(0f, 0.3f);
        }

        /// <summary>
        /// 동료의 절대비기. 제 영상이 있는 사람은 <see cref="MateStrike"/> 로 간다. 없으면 제 문파의 영상이 화면을 채우고 이름과 효과 한 줄이 뜬 뒤 바로 친다. 한 싸움에 한 번이라 언제나 처음부터 다 보여 준다.
        /// 영상이 없는 문파의 사람은 얼굴이 먹띠를 타고 들어와 이름을 부른다.
        /// </summary>
        private IEnumerator MateFinisher(int index)
        {
            Side mate = mates[index];
            yield return Until(mate);
            MartialArt art = battle.AllyFinisherArt(index).Art;
            bool heals = battle.AllyFinisherKind(index) == ArtKind.Internal;
            MateFilm.Marks marks = MateFilm.MarksOf(mate.Actor.Look);
            if (marks != null && Resources.Load<Texture2D>("Cutin/" + MateFilm.SheetOf(mate.Actor.Look)) != null)          // 제 영상이 있는 사람
            {
                string kept = battle.AllyFinisherName(index), said = mate.Name + " · " + battle.AllyAt(index).Secret.Words;
                yield return heals ? MateTend(index, marks, kept, said) : MateStrike(index, marks, kept, said);
                yield break;
            }
            Color aura = ArtLook.Of(art).Aura ?? Tone.Aura;
            mate.Actor.Flash(InkUi.Gold, 1.2f);
            DotSpell.Cast("finisher_qi", mate.Actor.Chest, 3f, true, ArtLook.Glow, 0.8f);
            Impact.Flood(mate.Actor.Chest + Vector3.back, aura, 22f, 7f, 0.8f);
            string named = battle.AllyFinisherName(index), under = mate.Name + " · " + battle.AllyAt(index).Secret.Words, school = SchoolOfMate(mate.Name) ?? art.School;
            SchoolFilm emblem = SchoolFilm.Load(Root, school);
            if (emblem != null) yield return Emblem(emblem, named, under, aura, mate.Actor.Home.x, true);
            if (emblem == null || emblem.At < 0f && !skipping) yield return Herald(named, under, mate.Actor.Home.x, 1.3f, (mate.Actor.Look, 720f, 10f, 0f));
            Unskip();
            IReadOnlyList<CombatLogEntry> log = battle.UseAllyFinisher(index);
            if (heals) Tend();
            hud.Refresh(false);
            secretNamed = named;
            yield return Play(log, FinisherSize, heals ? null : "finisher_strike");
            secretNamed = null;
            yield return App.Stage.Mute(0f, 0.3f);
        }

        /// <summary>선 사람 모두가 숨을 돌린다.</summary>
        private void Tend()
        {
            Sound.Play("heal", 0.9f, 1f, 0f);
            foreach (Side side in sides.Values)
            {
                if (!side.Ours || !side.Standing) continue;
                Impact.Embrace(side.Actor.Home, HealInk, 1.6f);
                DotSpell.Cast("heal", side.Actor.Chest, 3.4f, true, ArtLook.Glow, 1.1f);
            }
        }

        /// <summary>동료가 몸담은 문파. 익힌 무공이 임자 없는 강호 무공이어도 제 문파의 영상이 나온다.</summary>
        private string SchoolOfMate(string name)
        {
            foreach (Companion who in App.Library.Companions) if (who.Name == name) return who.School;
            return null;
        }

        /// <summary>문파의 영상을 튼다. 한 싸움에서 그 문파가 처음이면 처음부터, 다시 나오면 터지기 직전부터다.</summary>
        private IEnumerator Emblem(SchoolFilm emblem, string art, string under, Color aura, float at, bool full)
        {
            Time.timeScale = 0.15f;
            hud.HideCallout();
            Sound.Play("finisher", 0.9f, 1f, 0f);
            Unskip();
            Bare(true);
            tally.Show(false);
            App.Stage.Aim(StageShot.CloseOn(at), 0.35f);
            App.StartCoroutine(App.Stage.Mute(0.8f, 0.25f));
            yield return Beat(0.3f);
            Time.timeScale = Pace;          // 화면을 받아 적을 때는 영상이 게임의 시간을 따라간다. 늦춘 채로 두지 않는다
            App.StartCoroutine(emblem.Play(full ? 0f : Mathf.Max(0f, emblem.Breaks - 0.5f), float.MaxValue, (full ? 1.2f : 1.35f) * Pace, 0.2f, Skipped));
            yield return Till(() => emblem.At >= 0f || emblem.Over);
            CanvasGroup title = null;
            if (emblem.At >= 0f && !skipping)
            {
                yield return Title(art, aura, full ? 0.08f : 0.04f, made => title = made);
                Text who = InkUi.Label(title.transform, "Who", under, 34, InkUi.Paper, TextAnchor.LowerLeft, true).Outlined();
                InkUi.Pin(who.gameObject, 0f, 1f, 12, 6, 1100, 50, 0f, 0f);
                yield return Till(() => emblem.At >= emblem.Breaks + 0.45f || emblem.Over);
                App.StartCoroutine(Fade(title, 0.2f));
            }
            yield return Till(() => emblem.Over);
            App.StartCoroutine(Blaze(1f, 0.25f));
            emblem.Leave();
            Bare(false);
            tally.Show(true);
            Time.timeScale = Pace;
            App.Stage.Aim(StageShot.Battle, 0f);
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
