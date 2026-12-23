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
    /// <summary>
    /// 개입 전투 화면. 싸움은 저절로 흐르고, 사람은 두 순간에 끼어든다 — 살초가 올 때와 기세가 찼을 때.
    /// 판정은 전부 <see cref="CombatResolver.LiveBattle"/> 이 하고 여기는 그 기록을 연기한다.
    /// </summary>
    internal sealed class BattleScreen : GameScreen
    {
        private const float HeroX = -2.1f;

        /// <summary>이펙트 한 칸의 높이(m) — 평소 · 살초 · 절초.</summary>
        private const float PlainSize = 3.6f, CrisisSize = 4.8f, FinisherSize = 6.4f;

        /// <summary>적 수에 따른 자리(가로, 깊이).</summary>
        private static readonly Vector2[][] FoeSpots =
        {
            new[] { new Vector2(2.0f, 0f) },
            new[] { new Vector2(1.5f, -0.5f), new Vector2(2.7f, 0.6f) },
            new[] { new Vector2(1.3f, 0.5f), new Vector2(2.2f, -0.6f), new Vector2(3.2f, 0.5f) },
        };

        private static readonly (CrisisAnswer answer, string label, ArtKind needs, string missing)[] Answers =
        {
            (CrisisAnswer.Block, "막는다", ArtKind.Internal, "받쳐 줄 내공이 없다"),
            (CrisisAnswer.Dodge, "피한다", ArtKind.Movement, "받쳐 줄 경공이 없다"),
            (CrisisAnswer.Clash, "맞받아친다", ArtKind.Attack, "받쳐 줄 초식이 없다"),
        };

        private static readonly (ArtKind kind, string label, KeyCode key)[] Finishers =
        {
            (ArtKind.Attack, "절초 · 일격", KeyCode.Q),
            (ArtKind.Internal, "절초 · 운기", KeyCode.W),
            (ArtKind.Movement, "절초 · 연격", KeyCode.E),
        };

        private sealed class Side
        {
            public DotActor Actor;
            public Gauge Health;
            public GameObject Tag;
            public int MaxHealth;

            /// <summary>든 무공. 이름으로 못 찾는 평타는 이것의 병기로 그린다.</summary>
            public MartialArt Weapon;
        }

        private readonly CombatResolver.LiveBattle battle;
        private readonly Dictionary<string, Side> sides = new Dictionary<string, Side>();
        private readonly BattleHud hud;
        private readonly Side hero;
        private ArtKind? wanted;
        private int swings;

        public BattleScreen(GameApp app, CombatResolver.LiveBattle battle, IReadOnlyList<string> foeLooks) : base(app, "Battle")
        {
            this.battle = battle;
            WorldStage stage = app.Stage;
            stage.ClearActors();
            stage.Aim(StageShot.Battle, 0f);

            hero = new Side { Actor = stage.Enter("주인공", HeroX, true), MaxHealth = battle.Hero.Stats.MaxHealth, Weapon = WeaponOf(battle.Hero) };
            sides[battle.Hero.Name] = hero;
            Vector2[] spots = FoeSpots[Mathf.Min(battle.FoeCount, FoeSpots.Length) - 1];
            for (int i = 0; i < battle.FoeCount; i++)
            {
                Vector2 spot = spots[i % spots.Length] + new Vector2(0.9f, 0f) * (i / spots.Length);
                var side = new Side { Actor = stage.Enter(foeLooks[i], spot.x, false, spot.y), MaxHealth = battle.FoeAt(i).Stats.MaxHealth, Weapon = WeaponOf(battle.FoeAt(i)) };
                (side.Tag, side.Health) = FoeTag.Build(Root, app, side.Actor, battle.FoeAt(i).Name, i);
                sides[battle.FoeAt(i).Name] = side;
            }

            hud = new BattleHud(Root, battle, kind => wanted = kind, Finishers);
            Sync(true);
        }

        private static MartialArt WeaponOf(Combatant who) => who.Loadout.SlotOf(ArtKind.Attack)?.Art;

        /// <summary>기록에는 이름만 있다. 창안한 무공은 목록에 없으므로 지닌 것부터 찾는다.</summary>
        private MartialArt ArtOf(string name, Side actor)
        {
            foreach (var known in App.State.Arts) if (known.Art.Name == name) return known.Art;
            foreach (MartialArt art in MartialArtCatalog.All) if (art.Name == name) return art;
            return actor.Weapon;
        }

        // ─────────────── 흐름 ───────────────

        public IEnumerator Run()
        {
            yield return App.Uncover();
            yield return Wait(0.5f);

            while (!battle.IsOver)
            {
                Time.timeScale = hud.Fast ? 2f : 1f;
                foreach (var finisher in Finishers) if (Input.GetKeyDown(finisher.key)) wanted = finisher.kind;

                if (battle.Phase == LiveBattlePhase.Crisis) yield return Crisis();
                else if (wanted.HasValue && battle.CanUseFinisher(wanted.Value)) yield return Finisher(wanted.Value);
                else yield return Play(battle.Step(), PlainSize);
                wanted = null;
                Sync(false);
                yield return Wait(0.10f);
            }

            Time.timeScale = 1f;
            bool won = battle.Phase == LiveBattlePhase.Won;
            hud.HideControls();
            if (won) App.Stage.Aim(StageShot.CloseOn(HeroX), 1.2f);
            yield return Banner(won ? "이겼다" : "쓰러졌다", won ? InkUi.Gold : InkUi.Blood, 1.9f, null, won ? 0.3f : 0f);
        }

        /// <summary>체력·기력·기세를 규칙이 아는 값으로 맞춘다.</summary>
        private void Sync(bool now)
        {
            for (int i = 0; i < battle.FoeCount; i++)
            {
                Side foe = sides[battle.FoeAt(i).Name];
                foe.Health.Set(battle.FoeHealth(i) / (float)foe.MaxHealth, now);
            }
            hud.Refresh(now);
        }

        private void ShowHealth(Side who, int health)
        {
            if (who == hero) hud.ShowHealth(health);
            else who.Health.Set(health / (float)who.MaxHealth);
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        // ─────────────── 기록을 연기한다 ───────────────

        private IEnumerator Play(IReadOnlyList<CombatLogEntry> log, float size, string finisher = null)
        {
            for (int i = 0; i < log.Count; i++)
            {
                CombatLogEntry entry = log[i];
                Side actor = sides[entry.ActorName];
                switch (entry.Kind)
                {
                    case CombatLogKind.StatusTick:
                        ShowTick(actor, entry);
                        yield return Wait(0.35f);
                        break;

                    case CombatLogKind.Incapacitated:
                        Pop(actor.Actor.OverHead, entry.ArtName, InkUi.Faint, 26);
                        yield return Wait(0.45f);
                        break;

                    default:
                        // 한 초식이 여럿을 치면 기록이 이어진다. 한 번의 휘두름으로 묶는다.
                        var strikes = new List<CombatLogEntry> { entry };
                        while (i + 1 < log.Count && log[i + 1].Kind == CombatLogKind.Action && log[i + 1].ActorName == entry.ActorName
                               && log[i + 1].ArtName == entry.ArtName && !strikes.Exists(s => s.TargetName == log[i + 1].TargetName))
                            strikes.Add(log[++i]);
                        yield return Strike(actor, strikes, size, finisher);
                        break;
                }
            }
        }

        private IEnumerator Strike(Side from, List<CombatLogEntry> strikes, float size, string finisher)
        {
            Side target = sides[strikes[0].TargetName];
            bool right = from == hero;
            hud.Callout(strikes[0].ArtName, right);

            Vector3 reach = target.Actor.Home + (right ? Vector3.left : Vector3.right) * 1.25f + Vector3.back * 0.4f;
            from.Actor.Play(DotMotion.Leap, 0.30f);
            DotSpell.Cast("dust", from.Actor.Chest, 2.6f, right, new Color(0.9f, 0.86f, 0.8f), 0.45f);
            yield return from.Actor.MoveTo(reach, 0.26f, 0.55f);

            ArtLook look = ArtLook.Of(ArtOf(strikes[0].ArtName, from), swings++);
            const float swing = 0.62f, cut = swing * 5f / 12f, spell = 0.66f;   // 휘두르는 그림은 열두 칸의 여섯째에서 나온다
            from.Actor.Play(look.Motion, swing);
            yield return Wait(cut - spell * DotSpell.HitAt);
            foreach (CombatLogEntry strike in strikes)
            {
                Vector3 chest = sides[strike.TargetName].Actor.Chest;
                if (finisher != null) DotSpell.Cast(finisher, chest + Vector3.back * 0.5f, size, right, ArtLook.Glow, 1.1f);
                if (look.Energy != null) DotSpell.Cast(look.Energy, chest + Vector3.back * 0.3f, size, right, ArtLook.Glow, spell * 1.3f);
                DotSpell.Cast(look.Mark, chest + Vector3.back * 0.4f, Mathf.Min(size, CrisisSize), right, look.Tint, spell);
            }
            yield return Wait(spell * DotSpell.HitAt);

            foreach (CombatLogEntry strike in strikes) Land(sides[strike.TargetName], strike, size, right);
            yield return Wait(0.32f);

            from.Actor.Play(DotMotion.Leap, 0.32f);
            yield return from.Actor.MoveTo(from.Actor.Home, 0.30f, 0.45f);
        }

        private void Land(Side target, CombatLogEntry strike, float size, bool right)
        {
            string note = PlainNote(strike.Note);
            if (strike.LandedHits == 0)
            {
                Pop(target.Actor.OverHead + Vector3.up * 0.55f, "빗나감", InkUi.Faint, 28);
                App.StartCoroutine(target.Actor.Recoil(0.55f));
                return;
            }

            bool heavy = strike.Damage * 5 >= target.MaxHealth;
            Color ink = target == hero ? new Color(1f, 0.45f, 0.36f) : heavy ? InkUi.Gold : InkUi.Paper;
            Pop(target.Actor.OverHead + Vector3.up * 0.55f, strike.Damage + (strike.LandedHits > 1 ? "  ×" + strike.LandedHits : ""), ink, heavy ? 54 : 38);
            if (note.Length > 0) Pop(target.Actor.Chest, note, InkUi.Jade, 24);
            ShowHealth(target, strike.TargetHealthAfter);
            App.Stage.Shake(Mathf.Clamp(size * 0.015f + (heavy ? 0.06f : 0f), 0.03f, 0.16f));

            target.Actor.Flash(Color.white);
            DotSpell.Cast("hit", target.Actor.Chest + Vector3.back * 0.6f, heavy ? 3.4f : 2.4f, right, ArtLook.Glow, 0.4f);
            if (strike.TargetHealthAfter <= 0)
            {
                App.StartCoroutine(target.Actor.Fall());
                if (target.Tag != null) target.Tag.SetActive(false);
                return;
            }
            target.Actor.Play(DotMotion.Hurt, 0.42f);
            App.StartCoroutine(target.Actor.Recoil(heavy ? 0.5f : 0.22f));
        }

        private void ShowTick(Side who, CombatLogEntry entry)
        {
            if (entry.Damage > 0)
            {
                Pop(who.Actor.OverHead, entry.ArtName + " " + entry.Damage, new Color(0.78f, 0.58f, 0.95f), 28);
                who.Actor.Flash(new Color(0.6f, 0.3f, 0.9f), 0.6f);
                ShowHealth(who, entry.TargetHealthAfter);
                if (entry.TargetHealthAfter > 0) return;
                App.StartCoroutine(who.Actor.Fall());
                if (who.Tag != null) who.Tag.SetActive(false);
            }
            else
            {
                Pop(who.Actor.OverHead, entry.ArtName, InkUi.Jade, 28);
            }
        }

        /// <summary>규칙이 붙인 꼬리표([살초] 등)를 떼고 걸린 상태만 남긴다.</summary>
        private static string PlainNote(string note)
        {
            if (string.IsNullOrEmpty(note)) return "";
            int close = note.LastIndexOf(']');
            return close >= 0 && note.StartsWith("[") ? note.Substring(close + 1).Trim() : note.Trim();
        }

        // ─────────────── 살초 ───────────────

        private IEnumerator Crisis()
        {
            Side foe = sides[battle.FoeAt(battle.CrisisFoeIndex).Name];
            MartialArt art = battle.CrisisArt;
            hud.HideCallout();
            hud.ShowFinishers(false);
            Time.timeScale = 0.06f;
            App.Stage.Aim(StageShot.CloseOn(foe.Actor.Home.x), 0.5f);
            foe.Actor.Flash(InkUi.Blood, 1.2f);
            DotSpell menace = DotSpell.Cast("menace", foe.Actor.Chest + Vector3.forward * 0.1f, 4.2f, false, new Color(2.4f, 1f, 0.9f), 0.9f, true);
            yield return App.Stage.Mute(1f, 0.35f);

            var panel = new CrisisPanel(Root, App.State, battle, foe.Actor.Look, Answers);
            while (panel.Chosen < 0)
            {
                for (int i = 0; i < Answers.Length; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) panel.Choose(i);
                yield return null;
            }
            CrisisAnswer answer = Answers[panel.Chosen].answer;
            panel.Close();
            if (menace != null) Object.Destroy(menace.gameObject);
            hud.ShowFinishers(true);
            CrisisGrade grade = battle.GradeOf(answer);
            IReadOnlyList<CombatLogEntry> log = battle.Answer(answer);

            string word = grade == CrisisGrade.Good ? "읽었다" : grade == CrisisGrade.Fair ? "스쳤다" : "잘못 읽었다";
            Color ink = grade == CrisisGrade.Good ? InkUi.Gold : grade == CrisisGrade.Fair ? InkUi.Paper : InkUi.Blood;
            yield return Banner(word, ink, 1.0f, Lesson(art));

            Time.timeScale = hud.Fast ? 2f : 1f;
            if (grade == CrisisGrade.Good) DotSpell.Cast("break", foe.Actor.Chest + Vector3.back * 0.3f, 4.2f, true, ArtLook.Glow, 0.8f);
            App.Stage.Aim(StageShot.Battle, 0.35f);
            App.StartCoroutine(App.Stage.Mute(0f, 0.3f));
            if (answer == CrisisAnswer.Block)
                DotSpell.Cast("guard", hero.Actor.Chest + Vector3.back * 0.3f, 3.8f, true, ArtLook.Glow, 1.1f);
            yield return Play(log, CrisisSize);
        }

        /// <summary>한 번 겪은 글자는 기억한다. 다음에 같은 글자가 오면 뜻이 함께 보인다.</summary>
        private string Lesson(MartialArt art)
        {
            Morpheme form = CrisisRule.FormOf(art);
            CrisisAnswer? best = CrisisRule.BestAnswer(art);
            if (form == null || best == null) return "읽을 글자가 없는 초식이었다";
            App.State.SetMark(CrisisPanel.LetterMark(form), 1);
            foreach (var entry in Answers) if (entry.answer == best.Value) return form.Hanja + "(" + form.Korean + ")는 " + form.Meaning + " — " + entry.label;
            return "";
        }

        // ─────────────── 절초 ───────────────

        private IEnumerator Finisher(ArtKind kind)
        {
            string name = battle.Hero.Loadout.SlotOf(kind).Art.Name;
            Time.timeScale = 0.15f;
            App.Stage.Aim(StageShot.CloseOn(HeroX), 0.35f);
            hero.Actor.Flash(InkUi.Gold, 1.2f);
            App.StartCoroutine(App.Stage.Mute(0.55f, 0.25f));
            hud.HideCallout();
            yield return Banner(name, InkUi.Gold, 0.95f, "절초", 0.32f);
            Time.timeScale = hud.Fast ? 2f : 1f;
            App.Stage.Aim(StageShot.Battle, 0.3f);

            IReadOnlyList<CombatLogEntry> log = battle.UseFinisher(kind);
            if (kind == ArtKind.Internal)
            {
                DotSpell.Cast("finisher_qi", hero.Actor.Chest + Vector3.back * 0.3f, 4.6f, true, ArtLook.Glow, 1.5f);
                yield return Wait(0.6f);
                DotSpell.Cast("heal", hero.Actor.Chest + Vector3.back * 0.4f, 3.6f, true, ArtLook.Glow, 1.1f);
                hud.ShowHealth(battle.HeroHealth);
            }
            yield return Play(log, FinisherSize, kind == ArtKind.Attack ? "finisher_strike" : kind == ArtKind.Movement ? "finisher_flurry" : null);
            yield return App.Stage.Mute(0f, 0.3f);
        }

        // ─────────────── 글자 ───────────────

        private void Pop(Vector3 world, string text, Color color, int size)
        {
            Text label = InkUi.Label(Root, "Pop", text, size + 2, color, TextAnchor.MiddleCenter, true).Outlined();
            Vector2 at = App.ToScreen(world);
            InkUi.Pin(label.gameObject, 0.5f, 0.5f, at.x, at.y, 420, 70);
            App.StartCoroutine(Rise(label, at));
        }

        private static IEnumerator Rise(Text label, Vector2 at)
        {
            Color color = label.color;
            for (float t = 0f; t < 0.95f; t += Time.unscaledDeltaTime)
            {
                if (label == null) yield break;
                float p = t / 0.95f;
                label.rectTransform.anchoredPosition = at + Vector2.up * (74f * (1f - (1f - p) * (1f - p)));
                label.transform.localScale = Vector3.one * (1f + 0.5f * Mathf.Max(0f, 1f - p * 6f));
                label.color = new Color(color.r, color.g, color.b, Mathf.Clamp01((1f - p) * 3f));
                yield return null;
            }
            if (label != null) Object.Destroy(label.gameObject);
        }

        /// <summary>화면을 가로지르는 큰 글씨.</summary>
        /// <param name="from">글씨가 시작하는 가로 자리(0~1). 가까이 잡은 인물을 가리지 않게 비킨다.</param>
        private IEnumerator Banner(string text, Color color, float seconds, string under = null, float from = 0f)
        {
            Image strip = InkUi.Panel(Root, "Banner", InkUi.InkSoft, "Jade");
            strip.raycastTarget = false;
            InkUi.Place(strip.gameObject, 0, 0.5f, 1, 0.5f, 48, -20, 48, -170);
            Text big = InkUi.Label(strip.transform, "Big", text, 84, color, TextAnchor.MiddleCenter, true);
            InkUi.Place(big.gameObject, from, 0, 1, 1, 0, under == null ? 0 : 44, 0, 0);
            if (under != null)
            {
                Text small = InkUi.Label(strip.transform, "Small", under, 30, InkUi.Paper, TextAnchor.MiddleCenter);
                InkUi.Place(small.gameObject, from, 0, 1, 0, 0, 14, 0, -58);
            }
            var group = strip.gameObject.AddComponent<CanvasGroup>();
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Min(1f, t / 0.12f, (seconds - t) / 0.2f);
                big.transform.localScale = Vector3.one * (1f + 0.25f * Mathf.Max(0f, 1f - t / 0.15f));
                yield return null;
            }
            Object.Destroy(strip.gameObject);
        }
    }
}
