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
    /// <summary>
    /// 개입 전투 화면. 싸움은 저절로 흐르고, 사람은 두 순간에 끼어든다 — 살초가 올 때와 기세가 찼을 때.
    /// 판정은 전부 <see cref="CombatResolver.LiveBattle"/> 이 하고 여기는 그 기록을 연기한다.
    /// </summary>
    internal sealed partial class BattleScreen : GameScreen
    {
        private const float HeroX = -2.1f;

        /// <summary>이펙트 한 칸의 높이(m) — 평소 · 살초 · 절초.</summary>
        private const float PlainSize = 3.6f, CrisisSize = 4.8f, FinisherSize = 6.4f, GrandSize = 8.2f;

        /// <summary>한 초식을 몇 번까지 나눠 베는가. 더 많이 맞히는 초식은 묶어서 보인다.</summary>
        private const int MaxCuts = 4;

        /// <summary>적 수에 따른 자리(가로, 깊이).</summary>
        private static readonly Vector2[][] FoeSpots =
        {
            new[] { new Vector2(2.0f, 0f) },
            new[] { new Vector2(1.5f, -0.5f), new Vector2(2.7f, 0.6f) },
            new[] { new Vector2(1.0f, 0.5f), new Vector2(2.15f, -0.6f), new Vector2(3.65f, 0.5f) },
        };

        private static readonly (CrisisAnswer answer, string label, ArtKind needs, string missing)[] Answers =
        {
            (CrisisAnswer.Block, "방어", ArtKind.Internal, "내공 없음"),
            (CrisisAnswer.Dodge, "회피", ArtKind.Movement, "경공 없음"),
            (CrisisAnswer.Clash, "반격", ArtKind.Attack, "초식 없음"),
        };

        private static readonly (ArtKind kind, Glyph glyph, string label, string effect, KeyCode key)[] Finishers =
        {
            (ArtKind.Attack, Glyph.Strike, "강공", "반드시 명중", KeyCode.Q),
            (ArtKind.Internal, Glyph.Breathe, "운기", "회복 · 해독 · 호신강기", KeyCode.W),
            (ArtKind.Movement, Glyph.Afterimage, "질풍", "모두 한 번 더 행동 · 살초 1회 무효", KeyCode.E),
        };

        private sealed class Side
        {
            public DotActor Actor;
            public Gauge Health;
            public GameObject Tag;

            /// <summary>걸린 상태이상을 보이는 것.</summary>
            public Ailing Ailing;

            /// <summary>머리 위의 글자(이름표 · 상태이상)를 보이거나 감춘다.</summary>
            public void Label(bool on)
            {
                if (Tag != null) Tag.SetActive(on);
                if (Ailing != null) Ailing.gameObject.SetActive(on);
            }
            public int MaxHealth;

            /// <summary>지금 막대에 보이는 체력. 아직 한 번도 바뀌지 않았으면 -1.</summary>
            public int Shown = -1;
            public string Name;

            /// <summary>나와 동료.</summary>
            public bool Ours;

            /// <summary>지금 화면에 보이는 자세. 규칙은 이미 다음 자세로 넘어가 있을 수 있다.</summary>
            public FoeStance Stance;

            /// <summary>잇달아 쌓이는 피해 숫자.</summary>
            public HitNumbers Numbers;
            public bool Standing = true;

            /// <summary>이때까지는 물러나는 중이라 움직일 수 없다.</summary>
            public float FreeAt;

            /// <summary>든 무공. 이름으로 못 찾는 평타는 이것의 병기로 그린다.</summary>
            public MartialArt Weapon;

            /// <summary>바로 앞의 두 몸짓. 같은 것을 되풀이하지 않는다.</summary>
            public Move Last = Move.Pass, Before = Move.Chop;
        }

        private readonly CombatResolver.LiveBattle battle;
        private readonly Dictionary<string, Side> sides = new Dictionary<string, Side>();
        private readonly BattleHud hud;
        private readonly BattleTally tally;
        private readonly Side hero;
        private ArtKind? wanted;

        /// <summary>지금 막고 선 사람. 없으면 null.</summary>
        private Side guarding;

        private readonly (int silver, int lore) spoils;
        private readonly System.Func<IReadOnlyList<GearItem>> loot;

        /// <param name="spoils">이기면 얻는 것.</param>
        /// <param name="loot">이긴 뒤에 물으면 떨어진 장비를 알려 준다.</param>
        /// <param name="present">싸우기 전에 얼굴을 맞대고 있던 사람들의 모습과 자리. 길에서 맞닥뜨렸으면 null.</param>
        /// <param name="here">이야기하던 무대에서 화면을 끊지 않고 이어 싸운다.</param>
        public BattleScreen(GameApp app, CombatResolver.LiveBattle battle, IReadOnlyList<string> foeLooks, (int silver, int lore) spoils,
            IReadOnlyDictionary<string, Vector3> present = null, bool here = false, IReadOnlyList<string> allyLooks = null,
            System.Func<IReadOnlyList<GearItem>> loot = null) : base(app, "Battle")
        {
            this.spoils = spoils;
            this.loot = loot;
            this.battle = battle;
            WorldStage stage = app.Stage;
            stage.ClearActors();
            if (!here) stage.Aim(StageShot.Wide, 0f);

            Vector2 place = FormationBanner.SpotOf(battle, 0, new Vector2(HeroX, 0f));
            hero = new Side { Name = battle.Hero.Name, Ours = true, Actor = stage.Enter(app.HeroLook, place.x, true, place.y), MaxHealth = battle.Hero.Stats.MaxHealth, Weapon = WeaponOf(battle.Hero) };
            sides[battle.Hero.Name] = hero;
            WorldStage.Footing(hero.Actor.Home.y);
            Reel.Rehearse(app.HeroSelf);          // 앞서 읽어 둔 것을 비우므로 동료를 세우기 전에 부른다
            Muster(allyLooks);
            Vector2[] spots = FoeSpots[Mathf.Min(battle.FoeCount, FoeSpots.Length) - 1];
            for (int i = 0; i < battle.FoeCount; i++)
            {
                Vector2 spot = spots[i % spots.Length] + new Vector2(0.9f, 0f) * (i / spots.Length);
                var side = new Side { Name = battle.FoeAt(i).Name, Actor = stage.Enter(foeLooks[i], spot.x + FormationBanner.FoeStep(battle, i), false, spot.y), MaxHealth = battle.FoeAt(i).Stats.MaxHealth, Weapon = WeaponOf(battle.FoeAt(i)) };
                (side.Tag, side.Health) = FoeTag.Build(Root, app, side.Actor, battle.FoeAt(i).Name, i);
                ReadTag(side)?.Notch(battle.TurnAt(i));
                sides[side.Name] = side;
            }

            foreach (Side side in sides.Values)
            {
                side.Numbers = HitNumbers.Build(Root, app);
                side.Ailing = Ailing.Build(Root, app, side.Actor, 10f, side.Ours ? null : (RectTransform)side.Tag.transform);
            }
            tally = BattleTally.Build(Root);
            Score.Fight(sides.Keys, SchoolOf(battle));
            hud = new BattleHud(Root, battle, app.HeroFace, foeLooks, kind => wanted = kind, Finishers, allyLooks, index => wantedMate = index);
            Sync(true);
            Withdraw(present, here);
        }

        private static FoeTag ReadTag(Side side) => side.Tag == null ? null : side.Tag.GetComponent<FoeTag>();

        private static MartialArt WeaponOf(Combatant who) => who.Loadout.SlotOf(ArtKind.Attack)?.Art;

        /// <summary>기록에는 이름만 있다. 창안한 무공은 목록에 없으므로 지닌 것부터 찾는다.</summary>
        /// <summary>맞은편에 선 사람들의 문파. 앞사람의 것을 따른다.</summary>
        private static string SchoolOf(CombatResolver.LiveBattle battle)
        {
            for (int i = 0; i < battle.FoeCount; i++)
                foreach (LearnedArt known in battle.FoeAt(i).Equipped)
                    if (known.Art.Kind == ArtKind.Attack && !known.Art.IsWandererArt) return known.Art.School;
            return null;
        }

        private MartialArt ArtOf(string name, Side actor)
        {
            foreach (var known in App.State.Arts) if (known.Art.Name == name) return known.Art;
            return MartialArtCatalog.ByName(name) ?? actor.Weapon ?? BareFist;
        }

        /// <summary>공격 무공이 없는 사람의 맨주먹. 동작과 소리는 가장 흔한 권법을 빌린다.</summary>
        private static MartialArt BareFist
        {
            get
            {
                foreach (MartialArt art in MartialArtCatalog.All)
                    if (art.Kind == ArtKind.Attack && art.Discipline == Discipline.Fist && art.IsWandererArt) return art;
                return null;
            }
        }

        // ─────────────── 흐름 ───────────────

        public IEnumerator Run()
        {
            App.Stage.Aim(StageShot.Battle, 1.1f);
            App.Stage.Dusk(1f, 1.6f);                 // 무대가 가라앉고 사람과 기운만 밝게 남는다
            App.StartCoroutine(Arrive());
            yield return App.Uncover(0.3f);
            while (arriving > 0) yield return null;
            yield return Wait(0.2f);
            yield return Ambushed();
            FormationBanner.Show(Root, battle);       // 켜진 세트를 알린다. 첫 초식의 이름과 겹치지 않게 먼저 부른다
            App.StartCoroutine(Listen());

            while (!battle.IsOver)
            {
                Time.timeScale = Pace;
                if (Press.Down(KeyCode.F)) Root.Find("Hud/Speed").GetComponent<Button>().onClick.Invoke();

                if (battle.Phase == LiveBattlePhase.Crisis) yield return Crisis();
                else if (wanted.HasValue && battle.CanUseFinisher(wanted.Value)) { ArtKind kind = wanted.Value; wanted = null; yield return Finisher(kind); }
                else if (battle.CanUseUnison(wantedMate)) { int index = wantedMate; wantedMate = -1; yield return Unison(index); }
                else if (battle.Phase == LiveBattlePhase.Fighting && battle.EagerAlly() >= 0) yield return MateFinisher(battle.EagerAlly());
                else yield return Play(battle.Step(), PlainSize);
                Sync(false);
            }
            yield return Wait(0.5f);

            Time.timeScale = 1f;
            Tick.Together = false;
            bool won = battle.Phase == LiveBattlePhase.Won;
            hud.ShowControls(false);
            tally.Show(false);
            foreach (Side side in sides.Values) if (side.Tag != null) side.Tag.SetActive(false);
            Score.Hush();
            yield return won ? Triumph() : Ruin();
            App.Stage.Dusk(0f, 0.6f);
        }

        /// <summary>땅에서 먼저 친 쪽을 큰 글자로 알린다. 허를 찔린 쪽은 번쩍이고 움츠린다.</summary>
        private IEnumerator Ambushed()
        {
            if (battle.Surprise == Surprise.None) yield break;
            bool ours = battle.Surprise == Surprise.Ours;
            foreach (Side side in sides.Values)
                if (side.Ours != ours) { side.Actor.Play(DotMotion.Hurt, 0.7f); side.Actor.Flash(new Color(1f, 0.3f, 0.2f), 1f); }
            Sound.Play("hit_heavy", 0.8f);
            App.Stage.Shake(0.1f);
            GameObject sign = InkUi.Group(Root, "Surprise");
            InkUi.Pin(sign, 0.5f, 0.5f, 0, 285, 900, 200);
            var veil = sign.AddComponent<CanvasGroup>();
            Text word = InkUi.Label(sign.transform, "Word", ours ? "기습 성공" : "기습당함", 92, ours ? InkUi.Gold : new Color(1f, 0.36f, 0.28f), TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Place(word.gameObject, 0, 0, 1, 1, 0, 50, 0, 0);
            Text rule = InkUi.Label(sign.transform, "Rule", ours ? "적의 첫 차례 상실" : "우리 편의 첫 차례 상실", 30, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Pin(rule.gameObject, 0.5f, 0f, 0, 0, 600, 46, 0.5f, 0f);
            for (float t = 0f; t < 1.25f; t += Tick.Step)
            {
                word.transform.localScale = Vector3.one * (1f + 0.7f * Mathf.Pow(Mathf.Clamp01(1f - t / 0.16f), 2f));
                veil.alpha = Mathf.Clamp01((1.25f - t) / 0.25f);
                yield return null;
            }
            Object.Destroy(sign);
        }

        /// <summary>절초 글쇠는 언제 눌러도 받는다. 누가 움직이는 중이면 그 동작이 끝나자마자 나간다.</summary>
        private IEnumerator Listen()
        {
            while (Root != null && !battle.IsOver)
            {
                foreach (var finisher in Finishers) if (Press.Down(finisher.key) && battle.CanUseFinisher(finisher.kind)) wanted = finisher.kind;
                for (int i = 0; i < mates.Count; i++) if (Press.Down(UnisonKeys[i]) && battle.CanUseUnison(i)) wantedMate = i;
                yield return null;
            }
        }

        /// <summary>
        /// 이겼다. 칼을 거두고 숨을 고르는 사이 북이 세 번 울리고, 마지막 북에 큰 글자가 찍힌다. 얻은 것은 그 아래에 하나씩 뜬다.
        /// </summary>
        private IEnumerator Triumph()
        {
            hero.Actor.Rest = DotMotion.Stand;
            App.Stage.Aim(StageShot.CloseOn(hero.Actor.Home.x), 0.9f);
            Sound.Play("win", 0.95f, 1f, 0f);
            yield return Wait(StampAt);
            (Transform seal, CanvasGroup group) = Seal("win", 0.66f, 1f);
            App.Stage.Shake(0.09f);
            hero.Actor.Flash(InkUi.Gold, 0.9f);
            DotSpell.Cast("finisher_qi", hero.Actor.Chest, 4.2f, true, ArtLook.Glow, 1.4f);
            var gains = new List<(Glyph glyph, string text, Color color)>();
            if (spoils.lore > 0) gains.Add((Glyph.Lore, "심득  +" + spoils.lore, InkUi.Sky));
            if (spoils.silver > 0) gains.Add((Glyph.Silver, "은전  +" + spoils.silver, InkUi.Gold));
            yield return Stamp(seal);
            for (int i = 0; i < gains.Count; i++)
            {
                RawImage icon = InkUi.Icon(group.transform, gains[i].glyph);
                float x = (i - (gains.Count - 1) * 0.5f) * 230f;
                InkUi.Pin(icon.gameObject, 0.5f, 0.5f, x - 74, -196, 50, 50);
                Text line = InkUi.Label(group.transform, "Gain", gains[i].text, 31, gains[i].color, TextAnchor.MiddleLeft, true).Outlined();
                InkUi.Pin(line.gameObject, 0.5f, 0.5f, x - 38, -196, 240, 50, 0f, 0.5f);
                Sound.Play("coin", 0.5f, 1f + i * 0.12f);
                yield return Wait(0.16f);
            }
            bool told = Report(group.transform);
            IReadOnlyList<GearItem> found = loot?.Invoke();
            if (found != null && found.Count > 0) { yield return Drop(found); told = true; }
            yield return Linger(group, told ? 7f : 1.7f);
        }

        private bool TurnNamed(CombatLogEntry entry)
        {
            for (int i = 0; i < battle.FoeCount; i++) if (battle.FoeAt(i).Name == entry.ActorName && battle.TurnName(i) == entry.ArtName) return true;
            return false;
        }

        /// <summary>보스가 둘째 국면으로 넘어간다. 소리가 가라앉고, 가까이 잡은 몸에서 기운이 터지며 국면의 이름이 찍힌다.</summary>
        private IEnumerator TurnOver(Side boss, string name)
        {
            App.StartCoroutine(App.Stage.Mute(0.7f, 0.25f));
            App.Stage.Aim(StageShot.CloseOn(boss.Actor.Home.x), 0.5f);
            boss.Actor.Play(DotMotion.Guard, 1.2f);
            yield return Beat(0.55f);
            Sound.Play("finisher", 0.9f, 0.62f, 0f);
            App.Stage.Shake(0.16f);
            App.Stage.Punch(3f);
            boss.Actor.Flash(InkUi.Blood, 1f);
            DotSpell.Cast("finisher_qi", boss.Actor.Chest, 5.2f, false, new Color(1.5f, 0.35f, 0.25f), 1.6f);
            Impact.Flood(boss.Actor.Home + new Vector3(0f, 0.7f, -0.7f), InkUi.Blood, 110f, 14f, 0.8f);
            yield return Banner(name, InkUi.Blood, 1.7f, "둘째 국면 · 자세 변화 · 곧 살초");
            App.StartCoroutine(App.Stage.Mute(0f, 0.4f));
            App.Stage.Aim(StageShot.Battle, 0.6f);
            ReadTag(boss)?.Notch(0);
            yield return Beat(0.3f);
        }

        /// <summary>졌다. 색이 빠지고 소리가 가라앉은 뒤에야 글자가 번져 나온다.</summary>
        private IEnumerator Ruin()
        {
            App.Stage.Aim(StageShot.CloseOn(hero.Actor.Home.x), 2.6f);
            Sound.Play("lose", 0.95f, 1f, 0f);
            yield return App.Stage.Mute(1f, 1.0f);
            (Transform seal, CanvasGroup group) = Seal("lose", 0.5f, 0f);
            Text word = InkUi.Label(group.transform, "Word", "눈앞이 어두워진다…", 28, InkUi.Faint, TextAnchor.MiddleCenter).Outlined();
            InkUi.Pin(word.gameObject, 0.5f, 0.5f, 0, -190, 700, 44);
            for (float t = 0f; t < 1.3f; t += Tick.Step)
            {
                float p = t / 1.3f;
                group.alpha = p;
                seal.localScale = Vector3.one * Mathf.Lerp(1.14f, 1f, p);
                yield return null;
            }
            yield return Linger(group, Report(group.transform) ? 6f : 1.5f);
            App.StartCoroutine(App.Stage.Mute(0f, 0.6f));
        }

        /// <summary>초식마다 얼마나 들었는지. 다음 싸움의 순서를 고칠 거리다. 적은 것이 없으면 false.</summary>
        private bool Report(Transform parent)
        {
            IReadOnlyList<MoveTally> tallies = battle.Tallies;
            int most = 1;
            foreach (MoveTally tally in tallies) most = Mathf.Max(most, tally.Damage);
            for (int i = 0; i < tallies.Count; i++)
            {
                MoveTally tally = tallies[i];
                Image row = InkUi.Fill(parent, "Tally" + i, new Color(1f, 1f, 1f, 0.92f));
                row.sprite = InkUi.Frame("Wash");
                InkUi.Pin(row.gameObject, 0.5f, 0.5f, 0, -258 - i * 52, 780, 54);
                Text name = InkUi.Label(row.transform, "Name", tally.ArtName, 26, InkUi.Paper, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 0.5f, 44, 0, 150, 40, 0f, 0.5f);
                Text uses = InkUi.Label(row.transform, "Uses", tally.Uses + "번", 23, InkUi.Faint, TextAnchor.MiddleRight);
                InkUi.Pin(uses.gameObject, 0f, 0.5f, 190, 0, 64, 40, 0f, 0.5f);
                Gauge bar = Relics.Vessel(row.transform, "Damage", VesselKind.Brush, InkUi.Gold, 154f, out _, 20f);
                InkUi.Pin(bar.gameObject, 0f, 0.5f, 270, 0, 154, 20, 0f, 0.5f);
                bar.Set(tally.Damage / (float)most, true);
                Text damage = InkUi.Label(row.transform, "Sum", tally.Damage.ToString(), 24, InkUi.Paper, TextAnchor.MiddleLeft, true);
                InkUi.Pin(damage.gameObject, 0f, 0.5f, 434, 0, 80, 40, 0f, 0.5f);
                float x = 520f;
                if (tally.Strong > 0) x = InkUi.Chip(row.transform, "허점 " + tally.Strong, x, 13f, InkUi.Jade, 28f);
                if (tally.Weak > 0) InkUi.Chip(row.transform, "막힘 " + tally.Weak, x, 13f, InkUi.Faint, 28f);
            }
            return tallies.Count > 0;
        }

        /// <summary>소리 파일 안에서 마지막 북이 울리는 때(초). <c>AgentScripts/sound/make_results.py</c> 의 STAMP 와 같다.</summary>
        private const float StampAt = 0.72f;

        private (Transform, CanvasGroup) Seal(string picture, float across, float alpha)
        {
            GameObject go = InkUi.Group(Root, "Result");
            InkUi.Pin(go, across, 0.56f, 0, 0, 900, 460);
            var group = go.AddComponent<CanvasGroup>();
            group.alpha = alpha;
            RawImage art = InkUi.Picture(go.transform, "Seal", Resources.Load<Texture2D>("Ui/" + picture));
            InkUi.Pin(art.gameObject, 0.5f, 0.5f, 0, 30, 380, 380);
            return (art.transform, group);
        }

        /// <summary>크게 내려앉아 한 번 눌린다.</summary>
        private static IEnumerator Stamp(Transform seal)
        {
            for (float t = 0f; t < 0.3f; t += Tick.Step)
            {
                seal.localScale = Vector3.one * (t < 0.11f ? Mathf.Lerp(2.1f, 0.94f, t / 0.11f) : Mathf.Lerp(0.94f, 1f, (t - 0.11f) / 0.19f));
                yield return null;
            }
            seal.localScale = Vector3.one;
        }

        /// <summary>누르면 바로, 아니면 잠시 뒤에 스러진다.</summary>
        private static IEnumerator Linger(CanvasGroup group, float seconds)
        {
            for (float t = 0f; t < seconds && !Press.Go() && !Press.Down(KeyCode.Mouse0); t += Tick.Step) yield return null;
            for (float t = 0f; t < 0.3f; t += Tick.Step) { group.alpha = 1f - t / 0.3f; yield return null; }
            group.alpha = 0f;
        }

        /// <summary>체력·기력·기세를 규칙이 아는 값으로 맞춘다.</summary>
        private void Sync(bool now)
        {
            for (int i = 0; i < battle.FoeCount; i++)
            {
                Side foe = sides[battle.FoeAt(i).Name];
                foe.Health.Set(battle.FoeHealth(i) / (float)foe.MaxHealth, now);
                foe.Stance = battle.FoeStanceAt(i);
                foe.Tag.GetComponent<FoeTag>().Show(foe.Stance);
                foe.Ailing.Show(battle.FoeAilments(i));
            }
            hero.Ailing.Show(battle.OurAilments(0));
            for (int i = 0; i < mates.Count; i++) mates[i].Ailing.Show(battle.OurAilments(i + 1));
            hud.Refresh(now);
        }

        private void ShowHealth(Side who, int health)
        {
            if (who == hero) hud.ShowHealth(health);
            else if (who.Ours) hud.ShowAlly(mates.IndexOf(who), health);
            else { who.Shown = health; who.Health.Set(health / (float)who.MaxHealth); tally.Foe(who.Name, who.Actor.Look, health, who.MaxHealth); }
        }

        private float Pace => BattleHud.Fast ? 2f : 1f;

        /// <summary>시간을 붙든다 — 맞는 순간이 눈에 박히게.</summary>
        private IEnumerator Hold(float seconds, float scale = 0.02f)
        {
            Time.timeScale = scale;
            for (float t = 0f; t < seconds / Pace; t += Tick.Step) yield return null;
            Time.timeScale = Pace;
        }

        private static IEnumerator Until(Side who)
        {
            while (Time.time < who.FreeAt) yield return null;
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
                        if (TurnNamed(entry)) { yield return TurnOver(actor, entry.ArtName); break; }
                        ShowTick(actor, entry);
                        yield return Wait(0.35f);
                        break;

                    case CombatLogKind.Incapacitated:
                        Pop(actor.Actor.OverHead, entry.ArtName, entry.ArtName == CombatResolver.LiveBattle.BreathName ? InkUi.Jade : InkUi.Faint, 26);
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

        /// <summary>
        /// 앞의 <paramref name="done"/> 번까지 들어간 피해의 합. 벨 때마다 조금씩 다르게 나누되 다 더하면 규칙이 낸 피해 그대로다.
        /// </summary>
        private static int SplitDamage(int damage, int done, int cuts, int lastShare)
        {
            if (done >= cuts) return damage;
            float whole = 0f, sum = 0f;
            int shared = lastShare > 0 && cuts > 1 ? cuts - 1 : cuts;
            for (int i = 0; i < shared; i++)
            {
                float weight = 1f + 0.4f * Mathf.Sin(i * 2.4f + damage);
                whole += weight;
                if (i < done) sum += weight;
            }
            return Mathf.RoundToInt(damage * (shared < cuts ? (100 - lastShare) / 100f : 1f) * sum / whole);
        }

        /// <summary>
        /// 한 번의 공방. 달려들고, 여러 번 맞히는 초식은 그만큼 잇달아 베고, 맞는 순간 멎는다.
        /// 물러나는 동안 상대는 이미 움직인다 — 주고받는 틈이 초식마다 다르다.
        /// </summary>
        private IEnumerator Strike(Side from, List<CombatLogEntry> strikes, float size, string finisher)
        {
            yield return Until(from);
            Side target = sides[strikes[0].TargetName];
            yield return Until(target);
            bool right = from.Ours;
            MartialArt art = ArtOf(strikes[0].ArtName, from);
            Tempo tempo = size > PlainSize ? Tempo.Grand : Tempo.Of(art);
            if (strikes[0].ArtName == "평타") hud.HideCallout();          // 이름 없는 주먹질은 외치지 않는다
            else hud.Callout(secretNamed ?? strikes[0].ArtName, right);

            int cuts = 1;
            foreach (CombatLogEntry strike in strikes) cuts = Mathf.Max(cuts, Mathf.Min(MaxCuts, strike.LandedHits));
            ArtLook look = ArtLook.Of(art);
            if (art.Discipline == Discipline.Dagger && strikes[0].ArtName != "평타") { yield return Hurl(from, strikes, art, look, tempo, cuts, size, finisher); yield break; }
            Move move = Pick(from, art, true, strikes.Count == 1 && cuts == 1 && strikes[0].LandedHits > 0);
            CombatLogEntry telling = Telling(from, strikes, finisher);

            // 절초는 무공의 결을 따른다. 속이는 칼은 앞에서 사라지고 등 뒤에서 온다.
            Way way = finisher != null ? WayOf(art) : Way.Straight;
            if (way == Way.Feint)
            {
                Color aura = Tone.Aura;
                Vector3 lure = target.Actor.Chest + new Vector3(right ? -0.4f : 0.4f, 0f, 0f);
                from.Actor.Play(DotMotion.Thrust, 0.5f);
                Slash.Reach(from.Actor.Chest, lure, 0.18f, aura, 0.6f);
                Sound.Play("swish_heavy", 0.9f, 1.15f);
                yield return Wait(0.3f);
                from.Actor.Phantom(aura, 0.45f);
                DotSpell.Cast("mirage_break", lure, 3f, right, Glowing(aura, 0.6f), 0.7f);
                Sound.Play("mirage", 1f, 1.2f, 0f);
                from.Actor.gameObject.SetActive(false);
                yield return Wait(0.3f);
                right = !right;
                from.Actor.transform.position = target.Actor.Home + (right ? Vector3.left : Vector3.right) * 2.2f;
                from.Actor.gameObject.SetActive(true);
                from.Actor.Face(right);
            }

            Vector3 back = right ? Vector3.left : Vector3.right, reach = target.Actor.Home + back * 1.25f + Vector3.back * 0.4f;
            foreach (Side other in sides.Values)          // 뒷줄을 벨 때 앞줄에 선 몸이 베는 사람을 가리지 않게, 그보다 앞에 내려선다
                if (other != from && other != target && other.Actor.Home.z < reach.z && Mathf.Abs(other.Actor.Home.x - reach.x) < 1.5f) reach.z = other.Actor.Home.z - 0.35f;
            Vector3 set = move == Move.Chop ? reach + back * 0.5f + Vector3.up * ChopHeight : reach;      // 내려찍으려면 머리 위까지 솟는다
            from.Actor.Play(DotMotion.Leap, tempo.Dash + 0.04f);
            DotSpell.Cast("dust", from.Actor.Chest, 2.6f, right, new Color(0.9f, 0.86f, 0.8f), 0.45f);
            Sound.Play("dash", 0.7f);
            yield return from.Actor.MoveTo(set, tempo.Dash, move == Move.Chop ? 0.3f : 0.35f + tempo.Dash);

            for (int cut = 0; cut < cuts; cut++)
            {
                if (cut > 0) move = Pick(from, art, false, false);
                bool last = cut == cuts - 1;
                // 이어지는 베기는 짧게, 마지막 한 번은 제 박자로.
                float swing = last ? tempo.Swing * (way == Way.Heavy ? 1.5f : 1f) : Mathf.Min(0.34f, tempo.Swing), meet = swing * 5f / 12f, spell = Mathf.Min(0.66f, swing * 1.1f);
                Swing(from, move, reach, right, swing, meet, look.Tint);
                if (tempo.Swing > 0.7f && last) from.Actor.Flash(right ? InkUi.Gold : InkUi.Blood, 0.7f);
                float lead = spell * DotSpell.HitAt;
                if (way == Way.Heavy && last)
                {
                    Heft(DotAct.Dive, target.Actor.Chest, right, 1.3f, 0.75f, Tone.Aura, meet, 0.45f);
                    Sound.Play("heft", 1f, 0.61f / meet, 0f);
                }
                yield return Wait(meet - lead);
                Sound.Play(last ? tempo.Swish : "swish_quick", 0.8f);
                foreach (CombatLogEntry strike in strikes) if (last || cut == 0) Defend(sides[strike.TargetName], strike, move, lead, cut == 0, last);
                foreach (CombatLogEntry strike in strikes)
                {
                    Side struck = sides[strike.TargetName];
                    Vector3 chest = struck.Actor.Home + (struck.Actor.Chest - struck.Actor.transform.position);
                    if (strike.LandedHits == 0)
                    {
                        if (FormationRule.IsGuarded(strike)) chest += back * 0.9f;
                        // 빗나간 칼은 빈자리를 벤다. 터지는 것까지 그리면 비켜선 몸이 안 보인다.
                        Mark(look, move, chest, Mathf.Min(size, CrisisSize) * 0.85f, right, spell);
                        continue;
                    }
                    bool blocked = Blocks(struck, strike);
                    float burst = blocked ? 0.55f : 1f;                      // 막아 낸 칼은 병기가 부딪친 자리에서 작게 터진다
                    if (blocked) chest += back * 0.7f;
                    if (finisher != null && last && way != Way.Heavy) DotSpell.Cast(MarkOf(way) ?? finisher, chest, size, right, way == Way.Straight ? ArtLook.Glow : Glowing(Tone.Aura), 1.1f);
                    if (last && look.Edge != null)
                    {
                        // 문파의 무늬 — 여느 초식은 칼끝에서 터지고, 절초와 살초는 크게 핀다
                        bool grand = size > PlainSize && look.Bloom != null && !blocked;
                        DotSpell.Cast(grand ? look.Bloom : look.Edge, chest + Vector3.up * (grand ? 0.35f : 0f), size * (grand ? 1.25f : 1.05f) * burst, right, ArtLook.Glow, spell * (grand ? 1.9f : 1.35f));
                        if (grand) Impact.Flood(chest + Vector3.back, look.Aura ?? look.Tint, 20f, 7f, 0.6f);
                    }
                    if (look.Energy != null && last && !blocked)
                    {
                        DotSpell.Cast(look.Energy, chest, size * burst, right, ArtLook.Glow, spell * 1.3f);
                        Impact.Cloud(chest + Vector3.forward * 0.3f, look.Tint, size * 0.9f, spell * 1.5f, 0f, lead);
                    }
                    Mark(look, move, chest, Mathf.Min(size, CrisisSize) * (last ? 1f : 0.8f), right, spell, !blocked);
                    if (last && !blocked && look.Burst != null) DotSpell.Shine(look.Burst, chest, size * 1.1f, right, new Color(1.25f, 1.25f, 1.25f), spell * 1.6f);
                }
                if (last && telling != null) yield return SlowIn(sides[telling.TargetName], lead); else yield return Wait(lead);
                if (last && way != Way.Straight) Flourish(way, target.Actor.Chest, target.Actor.Home, right);
                if (move == Move.Chop) { App.Stage.Shake(0.05f); DotSpell.Cast("dust", reach + Vector3.up * 0.8f, 2.4f, right, new Color(0.9f, 0.86f, 0.8f), 0.4f); }

                bool landed = false, killed = false;
                touch = finisher != null ? Touch.None : TouchOf(art, move);
                touching = move;
                foreach (CombatLogEntry strike in strikes)
                {
                    Land(sides[strike.TargetName], strike, cut, cuts, tempo, right);
                    landed |= strike.LandedHits > 0;
                    killed |= last && strike.LandedHits > 0 && strike.TargetHealthAfter <= 0;
                }
                if (landed && last) Kindle(look);
                if (killed) App.Stage.Punch(4.5f);
                if (last && telling != null) yield return SlowOut(killed ? 0.16f : tempo.Stop);
                else if (killed)
                {
                    yield return Hold(0.16f);
                    yield return Hold(0.55f, 0.22f);           // 쓰러지는 것은 느리게 본다
                }
                else if (landed) yield return Hold(last ? tempo.Stop : 0.04f);
                if (cut == 0 && strikes.Exists(FormationRule.IsGuarded)) { yield return Hold(0.12f); yield return Hold(0.5f, 0.25f); }
                yield return Wait(swing * (last ? 0.30f : 0.16f));
            }

            touch = Touch.None;
            from.FreeAt = Time.time + 0.36f;
            from.Actor.Trail(look.Tint, 0f);
            from.Actor.Face(from.Ours);               // 등 뒤에서 벤 사람도 제자리에서는 상대를 본다
            from.Actor.Play(DotMotion.Leap, 0.32f);
            App.StartCoroutine(from.Actor.MoveTo(from.Actor.Home, 0.30f, 0.45f));
            yield return Wait(tempo.Gap + 0.10f);
        }

        /// <param name="lastShare">마지막 한 번이 가져갈 몫(%). 0 이면 고르게 나눈다.</param>
        /// <param name="cut">여러 번 베는 초식의 몇 번째인가. 피해를 그만큼 나눠 보인다.</param>
        private void Land(Side target, CombatLogEntry strike, int cut, int cuts, Tempo tempo, bool right, int lastShare = 0)
        {
            bool last = cut == cuts - 1;
            if (strike.LandedHits == 0)
            {
                if (cut > 0) return;
                if (FormationRule.IsGuarded(strike)) { Warded(target, right); return; }
                bool ghost = strike.Note != null && strike.Note.Contains("잔영");
                Splash(target.Actor.OverHead + Vector3.up * 0.55f, ghost ? "잔영" : target.Ours ? "회피" : "빗나감", target.Ours ? InkUi.Jade : InkUi.Faint, 56f);
                return;                 // 몸은 칼이 닿기 전에 이미 빠졌다(Defend)
            }

            int before = SplitDamage(strike.Damage, cut, cuts, lastShare), after = SplitDamage(strike.Damage, cut + 1, cuts, lastShare), dealt = after - before;
            int healthLeft = strike.TargetHealthAfter + strike.Damage - after;
            // 남은 체력보다 큰 피해로 쓰러질 때는 보이던 체력을 나눠 깎는다. 그러지 않으면 막대가 먼저 차올랐다가 내려간다.
            if (strike.TargetHealthAfter <= 0 && !target.Ours)
                healthLeft = Mathf.CeilToInt((target.Shown < 0 ? target.MaxHealth : target.Shown) * (strike.Damage - after) / (float)Mathf.Max(1, strike.Damage - before));
            bool heavy = strike.Damage * 5 >= target.MaxHealth, guarded = target == guarding;
            bool crit = strike.Note != null && strike.Note.Contains("치명");
            if (dealt > 0)
                target.Numbers.Add(target.Actor.OverHead + new Vector3(among * 1.9f, 0.35f + among * 0.2f, 0f), dealt,
                    target.Ours ? HitNumbers.Ink.Taken : (heavy || crit) && (last || lastShare == 0) ? HitNumbers.Ink.Heavy : HitNumbers.Ink.Plain,
                    last && lastShare > 0 ? 112f : (heavy || crit) && last ? 84f : last ? 62f : 50f);
            if (target.Ours) tally.Break(); else tally.Hit(last ? Remark(strike.Note) : null);
            if (guarded) Splash(target.Actor.Chest, "방어", InkUi.Jade, 50f);
            if (last && strike.Note != null && strike.Note.Contains(CombatResolver.LiveBattle.WardNote)) Pop(target.Actor.Chest + Vector3.up * 0.3f, "호신강기", InkUi.Sky, 26);
            string note = PlainNote(strike.Note);
            if (note.Length > 0 && last) Pop(target.Actor.Chest, note, InkUi.Jade, 24);
            bool strong = strike.Note != null && strike.Note.Contains("[허점]"), dull = IsDull(strike), blocked = last && Blocks(target, strike);
            if (last && strong)
            {
                // 짜 둔 초식이 적의 자세에 맞아떨어졌다. 누구의 무엇이 통했는지 한눈에 보이게 한다.
                if (among == 0) Splash(target.Actor.OverHead + Vector3.up * (target.Ours ? 0.75f : 1.05f), target.Ours ? "허점" : "허점 적중", target.Ours ? InkUi.Blood : InkUi.Gold, target.Ours ? 72f : 96f, target.Ours ? 0.62f : 1.05f);
                if (!target.Ours)
                {
                    App.StartCoroutine(Glitter(target.Actor.Chest, right));
                    if (among == 0) Reason(target.Actor.OverHead + Vector3.up * 1.05f, Why(ArtOf(strike.ArtName, sides[strike.ActorName]), target.Stance, strike.Note), 1.25f);
                }
            }
            else if (last && dull && !dullHushed && among == 0) Splash(target.Actor.OverHead + dullSpot, "막힘", InkUi.Faint, 62f);
            ShowHealth(target, healthLeft);
            Color blood = target.Ours ? new Color(1.1f, 0.24f, 0.2f) : Tone.Aura;
            if (touch != Touch.None) { if (!guarded && !blocked) Bite(target.Actor.Chest, right, last, heavy, blood); }
            else if (lastShare == 0 && !guarded)
                Slash.Spray(target.Actor.Chest, last ? heavy ? 5 : 3 : 1, heavy && last ? 7f : 4.2f, heavy && last ? 0.075f : 0.045f,
                    blood, last ? 0.32f : 0.2f);
            if (!(last && strong && !target.Ours)) Sound.Play(guarded || blocked ? "clang" : strike.Note != null && strike.Note.StartsWith("[파훼]") ? "parry" : heavy && last ? "hit_heavy" : last ? tempo.Hit : "hit", (last ? 1f : 0.65f) * (crowded ? 0.4f : 1f));
            App.Stage.Shake(last ? tempo.Shake + (heavy ? 0.05f : 0f) : 0.025f);
            if (last) App.Stage.Punch(tempo.Punch);

            target.Actor.Flash(Color.white, blocked ? 0.35f : 1f);
            // 가벼운 칼질은 작은 불꽃, 큰 초식은 꽃처럼 터지며 온 무대를 물들인다. 절초의 마지막 한 칼은 화면의 빛깔까지 가른다.
            Color ink = target.Ours ? new Color(1.25f, 0.3f, 0.16f) : Tone.Aura;
            float heft = lastShare > 0 ? last ? 2f : 0.3f : !last ? 0.1f : heavy || crit || tempo.Swing >= Tempo.Grand.Swing ? 1f : 0.4f;
            if (guarded || blocked) heft *= 0.4f;
            float bloom = touch == Touch.Thrown ? 0.55f : touch == Touch.None || touch == Touch.Blunt ? 1f : 0.72f;       // 불꽃이 칼자국과 박힌 암기를 덮지 않게 한다
            Impact.Strike(target.Actor.Chest, ink, heft);
            if (heft >= 1f) DotSpell.Cast(BurstOf(!target.Ours), target.Actor.Chest, heft > 1f ? 7.2f : 4.4f * bloom, right, new Color(1.5f, 1.5f, 1.5f), heft > 1f ? 0.8f : 0.6f);
            else if (!blocked) DotSpell.Cast("hit", target.Actor.Chest, last ? 2.4f : 1.7f, right, ArtLook.Glow, 0.4f);
            if (heft >= 1f)
            {
                App.Stage.Split(heft > 1f ? 1f : 0.45f);
                App.Stage.Hush(heft > 1f ? 1f : 0.7f);
                // 맞은 자리에서 터진 빛이 땅과 사람을 하얗게 비춘다
                DotSpell.Shine("burst", target.Actor.Chest, heft > 1f ? 6.4f : 3.9f * bloom, right, RayInk(ink) * 0.7f, heft > 1f ? 0.75f : 0.5f);
                Impact.Flood(target.Actor.Home + new Vector3(0f, 0.7f, -0.7f), Color.Lerp(ink, Color.white, 0.4f), heft > 1f ? 120f : 70f * bloom, heft > 1f ? 15f : 10f, heft > 1f ? 0.6f : 0.36f);
            }
            if (heft > 1f) Impact.Cloud(target.Actor.Chest + Vector3.forward * 0.4f, ink, 6.4f, 1.1f);
            // 방패가 깨지는 그림은 막기를 부쉈을 때만 — 다른 자세에서는 뜻도 안 맞고 맞은 몸을 가린다
            if (last && strong && target.Stance == FoeStance.Guard || strike.Note != null && strike.Note.StartsWith("[파훼]")) Impact.Shatter(target.Actor.Chest);
            if (last && strike.TargetHealthAfter <= 0)
            {
                Sound.Play("down");
                target.Standing = false;
                App.StartCoroutine(target.Actor.Fall());
                if (target.Tag != null) target.Tag.SetActive(false);
                return;
            }
            if (blocked) { Parry(target, heavy ? 0.75f : 0.5f, right); return; }
            if (guarded) return;
            target.Actor.Play(DotMotion.Hurt, last ? 0.42f : 0.2f);
            if (!last) return;
            if (heavy || crit) { App.StartCoroutine(Thrown(target, right)); return; }
            target.FreeAt = Time.time + 0.32f;
            App.StartCoroutine(target.Actor.Recoil(tempo.Knock));
        }

        /// <summary>기운이 실린 초식은 맞는 순간 제 소리가 겹친다 — 불은 타고 얼음은 깨진다.</summary>
        private static void Kindle(ArtLook look)
        {
            if (look.Energy != null) Sound.Play("element_" + look.Energy, 0.7f);
        }

        /// <summary>허점을 찌른 자리에서 금빛이 두 번에 걸쳐 튀어 오른다.</summary>
        private IEnumerator Glitter(Vector3 at, bool right)
        {
            var gold = new Color(1.6f, 1.15f, 0.4f);
            Sound.Play("hit_true", 1f, 1f, 0.03f);
            App.Stage.Punch(2.4f);
            DotSpell.Cast("hit", at, 3.6f, right, new Color(2f, 1.7f, 0.9f), 0.45f);
            Slash.Spray(at, 9, 8.5f, 0.06f, gold, 0.4f, 0.008f);
            Slash.Halo(at, 2.3f, 0.06f, gold, 0.5f);
            Impact.Embers(at, gold, 46, 11f);
            yield return Wait(0.09f);
            Slash.Spray(at + Vector3.up * 0.3f, 6, 5.5f, 0.045f, Color.white * 1.3f, 0.3f, 0.01f);
            Impact.Embers(at + Vector3.up * 0.3f, gold, 28, 7f);
        }

        /// <summary>큰 타격의 불꽃. 적은 언제나 뜨겁다.</summary>
        private string BurstOf(bool mine) => mine ? Tone.Burst : "burst";

        /// <summary>연격 옆에 뜨는 한마디.</summary>
        private static string Remark(string note)
        {
            if (string.IsNullOrEmpty(note)) return null;
            if (FormationRule.WordOf(note) is string word) return word;
            if (note.StartsWith("[파훼]")) return "파훼!";
            if (note.Contains("치명")) return "급소!";
            if (note.Contains("속공")) return "속공";
            if (note.StartsWith(CombatResolver.LiveBattle.StrokeTag)) return "한 칼";
            return note.StartsWith("[절초]") ? "절초" : note.StartsWith("[합공]") ? "합공" : null;
        }

        private void ShowTick(Side who, CombatLogEntry entry)
        {
            if (entry.Damage > 0)
            {
                Color hue = TickColor(entry.ArtName);
                Pop(who.Actor.OverHead, entry.ArtName + " " + entry.Damage, Color.Lerp(hue, Color.white, 0.25f), 30);
                who.Actor.Flash(hue, 1f);
                ShowHealth(who, entry.TargetHealthAfter);
                if (entry.TargetHealthAfter > 0) return;
                App.StartCoroutine(who.Actor.Fall());
                who.Standing = false;
                if (who.Tag != null) who.Tag.SetActive(false);
            }
            else
            {
                Pop(who.Actor.OverHead, entry.ArtName, InkUi.Jade, 28);
            }
        }

        /// <summary>출혈 · 중독 · 화상이 깎는 숫자의 빛깔.</summary>
        private static Color TickColor(string name)
        {
            foreach (StatusEffectKind kind in System.Enum.GetValues(typeof(StatusEffectKind)))
                if (name.Contains(StatusApplication.NameOf(kind))) return AilmentLook.ColorOf(kind);
            return new Color(0.78f, 0.58f, 0.95f);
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
            yield return Until(foe);
            yield return Until(hero);
            Sound.Play("crisis", 0.9f, 1f, 0f);
            MartialArt art = battle.CrisisArt;
            hud.HideCallout();
            hud.ShowFinishers(false);
            tally.Show(false);
            Time.timeScale = 0.06f;
            App.Stage.Aim(StageShot.CloseOn(foe.Actor.Home.x), 0.5f);          // 이 화면의 주인은 적이다. 내가 병기를 뽑는 그림은 내 절초에만 나온다
            foe.Actor.Flash(InkUi.Blood, 1.2f);
            DotSpell menace = DotSpell.Cast("menace", foe.Actor.Chest, 4.2f, false, new Color(2.4f, 1f, 0.9f), 0.9f, true, -0.1f);
            yield return App.Stage.Mute(1f, 0.35f);

            if (battle.IsFirstClash) yield return Banner("첫 일합", InkUi.Blood, 1.2f);          // 옛 영웅의 칼은 아무도 움직이기 전에 온다
            yield return CrisisGuide.Once(App, art);
            ShowTags(false);
            var panel = new CrisisPanel(Root, App.State, battle, foe.Actor.Look, Answers);
            int threatened = battle.CrisisAllyIndex, choices = Answers.Length + (threatened >= 0 ? 1 : 0);          // 넷째 칸은 받을 사람을 바꾼다
            float left = CrisisPanel.Limit;
            while (panel.Chosen < 0 && left > 0f)
            {
                panel.Remain(left);
                for (int i = 0; i < choices; i++) if (Press.Down(KeyCode.Alpha1 + i)) panel.Choose(i);
                yield return null;
                left -= Tick.Step;
            }
            bool late = panel.Chosen < 0, entrusted = threatened >= 0 && (late || panel.MateStands);          // 때를 놓치면 노려진 동료가 제 버릇대로 받는다
            Side stands = entrusted ? mates[threatened] : hero;
            CrisisAnswer? answer = !late ? Answers[panel.Chosen].answer : entrusted ? battle.AllyAt(threatened).Knack : (CrisisAnswer?)null;
            panel.Close();
            if (menace != null) Object.Destroy(menace.gameObject);
            hud.ShowFinishers(true);
            tally.Show(true);
            CrisisGrade grade = entrusted ? battle.GradeOfAlly(answer.Value) : late ? CrisisGrade.Bad : battle.GradeOf(answer.Value);
            IReadOnlyList<CombatLogEntry> log = entrusted ? battle.Entrust(answer.Value) : late ? battle.Miss() : battle.Answer(answer.Value);

            string word = grade == CrisisGrade.Good ? "완벽 대응" : grade == CrisisGrade.Fair ? "피해 감소" : "대응 실패";
            Color ink = grade == CrisisGrade.Good ? InkUi.Gold : grade == CrisisGrade.Fair ? InkUi.Paper : InkUi.Blood;
            // 틀렸을 때는 까닭을 읽을 시간을 준다.
            yield return Banner(word, ink, grade == CrisisGrade.Good ? 1.1f : 2.3f, Lesson(art, answer, grade));

            ShowTags(true);
            Time.timeScale = Pace;
            if (grade == CrisisGrade.Good) { Impact.Shatter(foe.Actor.Chest); App.Stage.Split(0.6f); }
            App.Stage.Aim(StageShot.Battle, 0.35f);
            App.StartCoroutine(App.Stage.Mute(0f, 0.3f));
            if (answer == CrisisAnswer.Block)
            {
                DotSpell.Cast("guard", stands.Actor.Chest, 3.8f, true, ArtLook.Glow, 1.1f);
                Impact.Flood(stands.Actor.Chest + Vector3.back, new Color(0.4f, 0.8f, 1.2f), 26f, 7f, 0.7f);
            }
            guarding = answer == CrisisAnswer.Block ? stands : null;
            if (log.Count > 0 && log[0].ActorName == stands.Name)
            {
                foe.Actor.Play(DotMotion.Slash, 1.5f);        // 살초를 당기는 사이에 먼저 파고든다
                yield return Wait(0.3f);
            }
            yield return Play(log, CrisisSize);
            guarding = null;
        }

        /// <summary>무엇이 왔고 왜 그 답인지 한 줄로 말한다. 한 번 겪은 글자는 기억해 다음부터 뜻이 함께 보인다.</summary>
        private string Lesson(MartialArt art, CrisisAnswer? answer, CrisisGrade grade)
        {
            Morpheme form = CrisisRule.FormOf(art);
            CrisisAnswer? best = CrisisRule.BestAnswer(art);
            if (form == null || best == null) return "읽을 틈이 없는 초식";
            App.State.SetMark(CrisisPanel.LetterMark(form), 1);
            string right = "", needs = "";
            foreach (var entry in Answers) if (entry.answer == best.Value) { right = entry.label; needs = Describe.Weapon(entry.needs == ArtKind.Internal ? Discipline.InnerArt : Discipline.Movement); }
            if (answer == best.Value) return grade == CrisisGrade.Good ? "" : (answer == CrisisAnswer.Clash ? "받아칠 초식" : "받쳐 줄 " + needs) + "이 없어 다 막지 못한 " + right;
            return (answer == null ? "시간 초과  " : "") + CrisisRule.WhyOf(art) + "  " + right + (right == "반격" ? "이" : "가") + " 정답";
        }

        // ─────────────── 절초 ───────────────

        private IEnumerator Finisher(ArtKind kind)
        {
            LearnedArt used = battle.Hero.Loadout.SlotOf(kind);
            yield return Until(hero);
            if (kind != ArtKind.Attack) { yield return Boon(kind, used.Art.Name); yield break; }
            if (IsSplendid(used) || Dressed)          // 차림을 갖췄으면 어떤 초식이든 제 영상이 나온다
            {
                yield return Splendor(used, ArtLook.Of(used.Art).Aura ?? Tone.Aura);
                yield break;
            }
            Time.timeScale = 0.15f;
            Sound.Rehearse(App.HeroSelf);
            hud.HideCallout();
            Sound.Play("finisher", 0.9f, 1f, 0f);
            Otherworld world = null;
            Unskip();
            App.StartCoroutine(Banner(used.Art.Name, InkUi.Paper, 1.25f, null, 0.36f));
            if (Mocking) App.StartCoroutine(App.Stage.Mute(0.55f, 0.25f));
            Bare(true);
            tally.Show(false);
            yield return Unsheathe(true, true, made => world = made);
            Bare(false);
            tally.Show(true);
            Unskip();
            if (world != null)
            {
                App.StartCoroutine(Blaze(0.5f, 0.2f));
                world.Vanish();
            }
            Time.timeScale = Pace;
            App.Stage.Aim(StageShot.Battle, 0.3f);
            Sound.Voice(App.HeroSelf, "shout", 0.9f);          // 영상이 없는 짧은 절초에서도 기합은 지른다
            yield return Play(battle.UseFinisher(kind), FinisherSize, "finisher_strike");
            yield return App.Stage.Mute(0f, 0.3f);
        }

        private static readonly Color HealInk = new Color(0.25f, 0.85f, 1.1f);

        // ─────────────── 글자 ───────────────

        /// <summary>수와 상태의 이름처럼 작게 읽는 글자. 판정(막힘 · 회피 · 방어 …)과 무공의 이름은 붓글씨(<see cref="Splash(Vector3,string,Color,float,float)"/>)로 쓴다.</summary>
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
            for (float t = 0f; t < 0.95f; t += Tick.Step)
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

        private void ShowTags(bool show)
        {
            foreach (Side side in sides.Values) side.Label(show && side.Standing);
        }

        /// <summary>인물 위에 터지는 짧은 붓글씨.</summary>
        private void Splash(Vector3 world, string text, Color color, float size, float stay = 0.62f)
        {
            BrushWord word = BrushWord.Write(Root, text, size, color, color, 0.05f, 1.7f);
            Vector2 at = App.ToScreen(world);
            ((RectTransform)word.transform).anchoredPosition = at;
            word.Leave(stay, 0.22f);
        }

        /// <summary>마주 선 적 가운데 맨 앞의 자리.</summary>
        private float FrontFoeX()
        {
            float x = 9f;
            foreach (Side side in sides.Values) if (!side.Ours && side.Standing) x = Mathf.Min(x, side.Actor.Home.x);
            return x > 8f ? 2f : x;
        }

        /// <summary>먹방울이 터지며 찍히는 큰 글씨.</summary>
        /// <param name="from">글씨가 시작하는 가로 자리(0~1). 가까이 잡은 인물을 가리지 않게 비킨다.</param>
        private IEnumerator Banner(string text, Color color, float seconds, string under = null, float from = 0f)
        {
            GameObject row = InkUi.Group(Root, "Banner");
            InkUi.Place(row, from, 0.5f, 1f, 0.5f, 0, -60, 0, -300);
            BrushWord word = BrushWord.Write(row.transform, text, 196f, color, color, 0.09f);
            if (!string.IsNullOrEmpty(under))
            {
                Text small = InkUi.Label(row.transform, "Under", under, 29, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
                InkUi.Place(small.gameObject, 0, 0, 1, 0, 30, -84, 30, -44);
            }
            var group = row.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            for (int i = 0; i < text.Length; i++) if (text[i] != ' ') App.StartCoroutine(Thump(0.05f + i * 0.09f, 1.1f + i * 0.08f));
            for (float t = 0f; t < seconds; t += Tick.Step)
            {
                group.alpha = Mathf.Min(1f, (seconds - t) / 0.2f);
                yield return null;
            }
            Object.Destroy(row);
        }

        /// <summary>글자가 땅을 치는 소리.</summary>
        private IEnumerator Thump(float after, float pitch)
        {
            for (float t = 0f; t < after; t += Tick.Step) yield return null;
            Sound.Play("hit_heavy", 0.4f, pitch, 0f);
            App.Stage.Shake(0.04f);
        }
    }
}
