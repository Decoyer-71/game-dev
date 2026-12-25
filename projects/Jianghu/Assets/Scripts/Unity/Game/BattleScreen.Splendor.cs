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
    /// 강한 절초. 무대가 캄캄해지고 다른 세계가 열린다 —
    /// 사람마다 다른 시선으로 병기를 뽑고 → 무공의 결을 따라 몰아치고(<c>BattleScreen.Ways.cs</c>) → **배경 가득한 얼굴**이 눈을 뜨고(<see cref="Reel"/>) → 그 눈 속에서 문파의 세계가 열려 터지고(<see cref="SchoolFilm"/>, 한 번에 끝까지) → 얼굴이 기합을 지르고 → 마지막 한 칼 → 연기.
    /// 영상이 없는 문파는 그 자리에서 제 기를 모은다.
    /// 작은 도트 인물은 그 앞에서 제 크기 그대로 움직인다. 판정은 규칙이 이미 냈고, 여기는 그 피해를 나눠 보일 뿐이다.
    /// 한 싸움에서 두 번째부터는 짧은 판이고, 누르면 언제든 끝으로 건너뛴다.
    /// </summary>
    internal sealed partial class BattleScreen
    {
        private static readonly int DotRound = Shader.PropertyToID("_DotRound");
        private int splendors;
        private bool skipping;
        private float began;

        /// <summary>마지막 한 칼이 전체 피해에서 차지하는 몫(%).</summary>
        private const int LastCutShare = 45;

        /// <summary>얼굴 영상에서 기운이 터지는 자리(초). 뽑을 때 세 사람을 여기에 맞췄다.</summary>
        private const float BurstAt = 3.33f;

        /// <summary>문파의 무공이거나, 제 손으로 끝(10성)까지 닦은 무공이면 온 힘을 다한 모습을 보인다.</summary>
        private static bool IsSplendid(LearnedArt art) => art.Art.Tier >= ArtTier.Major || art.Stage >= MartialStage.MaxStage;

        private HeroTone Tone => HeroTone.Of(App.State.Background);

        /// <summary>컷신 동안 판과 이름표를 치운다. 그림 위에 글자가 겹치지 않게.</summary>
        private void Bare(bool bare)
        {
            hud.ShowControls(!bare);
            foreach (Side side in sides.Values) side.Label(!bare && side.Standing);
        }

        private IEnumerator Splendor(LearnedArt used, ArtKind kind, Color aura)
        {
            bool full = splendors++ == 0, heals = kind == ArtKind.Internal;
            Unskip();
            Shader.SetGlobalFloat(DotRound, 1f);          // 크게 비추는 동안은 도트의 계단을 깎는다
            hud.HideCallout();
            Bare(true);
            SchoolFilm own = heals ? null : SchoolFilm.Load(Root, App.HeroSelf);          // 제 모습을 담은 영상이 있으면 문파의 것 대신 튼다
            bool once = own != null && own.Whole;          // 단 한 칼로 끝낸다(Single)
            SchoolFilm emblem = once ? null : own ?? SchoolFilm.Load(Root, used.Art.School);

            // 기를 끌어올리고, 무대가 꺼진다.
            Sound.Rehearse(App.HeroSelf);
            Otherworld world = null;
            if (once)
            {
                // 기를 끌어올리지 않는다. 싸움터가 조용히 어두워지면 그는 졸고 있다.
                if (!skipping) yield return App.Stage.Mute(0.9f, full ? 0.4f : 0.15f);
                world = Otherworld.Open(App.Stage, App.HeroSelf, aura);
            }
            else Sound.Play("finisher", 1f, 1f, 0f);
            if (!heals && !once) yield return Unsheathe(full, true, made => world = made);
            if (!once) hero.Actor.Flash(InkUi.Gold, 1.4f);
            App.Stage.Aim(StageShot.Gather, 0.5f);
            DotSpell breath = once ? null : DotSpell.Cast("finisher_qi", hero.Actor.Chest, 3.2f, true, ArtLook.Glow, 0.9f, true);
            if (world == null)
            {
                if (!skipping) yield return App.Stage.Mute(0.9f, full ? 0.38f : 0.18f);
                world = Otherworld.Open(App.Stage, App.HeroSelf, aura);
            }
            yield return App.Stage.Mute(0f, 0f);
            if (!once) yield return Beat(full ? 0.35f : 0.1f);
            if (breath != null) Object.Destroy(breath.gameObject);

            IReadOnlyList<CombatLogEntry> log = battle.UseFinisher(kind);
            var strikes = new List<CombatLogEntry>();
            int told = 0;
            while (told < log.Count && log[told].Kind == CombatLogKind.Action && log[told].ActorName == battle.Hero.Name && log[told].TargetName != battle.Hero.Name) strikes.Add(log[told++]);
            Vector3 mark = Vector3.right * 2f;
            if (strikes.Count > 0)
            {
                mark = Vector3.zero;
                foreach (CombatLogEntry strike in strikes) mark += sides[strike.TargetName].Actor.Home / strikes.Count;
            }
            Way way = WayOf(used.Art);
            int cuts = once ? 1 : CutsBefore(way, full) + 1, cut = 0;
            float turn = splendors % 2 == 1 ? 1f : -1f;           // 쓸 때마다 도는 쪽을 바꾼다

            void Blow(int heft)
            {
                foreach (CombatLogEntry strike in strikes)
                {
                    Side struck = sides[strike.TargetName];
                    // 여럿을 벨 때 큰 칼은 그 가운데를 지난다. 한 사람 한 사람에게도 칼자국을 남긴다.
                    if (strikes.Count > 1 && strike.LandedHits > 0) Slash.Line(struck.Actor.Chest, Random.Range(-40f, 40f), 4.6f, 0.09f, aura, 0.3f);
                    Land(struck, strike, cut, cuts, Tempo.Grand, true, LastCutShare);
                }
                cut++;
                if (cut == cuts && strikes.Exists(strike => strike.LandedHits > 0)) Kindle(ArtLook.Of(used.Art));
                App.Stage.Shake(0.05f + heft * 0.06f);
                App.Stage.Punch(1f + heft * 2f);
            }

            foreach (CombatLogEntry strike in strikes) sides[strike.TargetName].Actor.transform.position = sides[strike.TargetName].Actor.Home;      // 앞서 밀려난 자리에 있으면 칼이 빈 곳을 벤다
            // 맞는 사람보다 앞에 선 이들은 비켜선다. 카메라가 가까이 붙으면 그 등이 칼을 통째로 가린다.
            var aside = new List<DotActor>();
            if (!heals && strikes.Count > 0)
                foreach (Side side in sides.Values)
                    if (side != hero && !strikes.Exists(strike => strike.TargetName == side.Name) && side.Actor.gameObject.activeSelf && side.Actor.Home.z < mark.z) aside.Add(side.Actor);
            foreach (DotActor one in aside) one.gameObject.SetActive(false);
            var bout = new Bout { Full = full, Turn = turn, World = world, Mark = mark, Aura = aura, Strikes = strikes, Blow = Blow };
            if (!heals && !once && strikes.Count > 0)
            {
                if (!Lordly) Sound.Voice(App.HeroSelf, "short", 0.85f);      // 위지헌은 끝까지 입을 다물고 있다
                yield return Assault(way, bout);
                hero.Actor.gameObject.SetActive(true);          // 속이는 결은 사라졌다 나타난다. 건너뛰면 사라진 채로 끝날 수 있다
            }

            // 고요 — 제자리로 돌아와 칼끝에 빛을 모은다.
            foreach (CombatLogEntry strike in strikes) sides[strike.TargetName].Actor.transform.position = sides[strike.TargetName].Actor.Home;
            hero.Actor.Trail(aura, 0f);
            if (emblem != null || once) Do(DotAct.Gather, 0.5f, hero.Actor.Home, hero.Actor.Home, true);
            else if (full || heals)
            {
                App.StartCoroutine(Blaze(0.5f, 0.25f));
                world.Scene("sky", 1.0f, 1.12f, 1.4f, 4.5f);
                Do(DotAct.Gather, 1.5f, hero.Actor.Home, hero.Actor.Home, true);
                // 멎은 사람 둘레를 카메라가 천천히 돈다.
                App.Stage.Aim(StageShot.Orbit(hero.Actor.Home + Vector3.up * 1.2f, turn * -34f, -9f, 5.6f), 0f);
                App.Stage.Aim(StageShot.Orbit(hero.Actor.Home + Vector3.up * 1.4f, turn * 16f, -3f, 8.2f), 1.0f);
                Vector3 tip = hero.Actor.Chest + new Vector3(0.1f, 0.9f, -0.2f);
                Sound.Play("gather", 0.9f, 1f, 0f);               // 1초 동안 모이다 뚝 끊긴다
                for (int i = 0; i < 5; i++) Slash.Line(tip + Vector3.up * (1.4f + i * 0.25f), 90f, 3.4f + i * 1.3f, 0.10f + i * 0.045f, aura, 0.75f, i * 0.12f);
                Slash.Line(tip, 0f, 2.4f, 0.05f, aura, 0.8f, 0.2f);
                Impact.Cloud(hero.Actor.Home + new Vector3(0f, 1.7f, 0.5f), aura, 4.2f, 1.2f, 1f);          // 발밑에서 기운이 솟구친다
                Impact.Flood(hero.Actor.Chest + Vector3.back, aura, 24f, 7f, 1.1f);
                string crest = ArtLook.Of(used.Art).Bloom;
                if (crest != null) DotSpell.Cast(crest, hero.Actor.Chest + Vector3.up * 0.9f, 5.2f, true, ArtLook.Glow, 1.5f, false, -0.5f);        // 등 뒤로 문파의 상징이 피어오른다
                yield return Beat(0.45f);
                Otherworld.Burst(tip, aura, 70, 5f);
                yield return Beat(0.45f);
            }
            else Do(DotAct.Gather, 0.5f, hero.Actor.Home, hero.Actor.Home, true);

            foreach (Side side in sides.Values) if (side != hero) side.Actor.gameObject.SetActive(false);        // 얼굴 위에 적이 겹치지 않는다
            tally.Show(false);
            Sweep();
            if (once) yield return Single(used.Art.Name, aura, full, world, own);
            else if (emblem != null) yield return Called(used.Art.Name, aura, full, world, emblem);
            else yield return Faced(used.Art.Name, aura, full, world);
            if (!once) world.Shatter();
            tally.Show(true);
            foreach (Side side in sides.Values) if (side != hero && !aside.Contains(side.Actor)) side.Actor.gameObject.SetActive(true);
            if (heals)
            {
                Otherworld.Burst(hero.Actor.Chest, aura, 160, 11f);
                DotSpell.Cast(ArtLook.Of(used.Art).Bloom ?? "finisher_qi", hero.Actor.Chest + Vector3.up * 0.4f, GrandSize, true, ArtLook.Glow, 1.5f);
                App.StartCoroutine(Blaze(1f, 0.4f));
                Sound.Play("heal", 1f, 1f, 0f);
                Sound.Play("jade_flow", 0.7f, 1f, 0f);
                Impact.Embrace(hero.Actor.Home, HealInk, 2f);
                yield return Beat(0.5f);
                DotSpell.Cast("heal", hero.Actor.Chest, 4.6f, true, ArtLook.Glow, 1.1f);
            }
            else if (strikes.Count > 0)
            {
                if (emblem == null && !once) yield return Beat(Mocking ? 0.5f : 0.16f);          // 벌어진 입이 먼저 보이고, 칼이 따라 나간다
                hero.Actor.Trail(aura, 0.04f);
                yield return once ? Stillness(bout) : LastCut(way, bout);
                string bloom = ArtLook.Of(used.Art).Bloom;
                if (bloom != null && !once) foreach (CombatLogEntry strike in strikes) DotSpell.Cast(bloom, sides[strike.TargetName].Actor.Chest, GrandSize * 1.15f, true, ArtLook.Glow, 1.5f);
                hero.Actor.gameObject.SetActive(!world.Resting || !once);
                cut = cuts - 1;
                Blow(5);
                yield return Hold(skipping ? 0.05f : 0.18f);
                yield return Beat(Mocking && emblem == null ? 1f : 0.55f);          // 도경의 웃음은 2.5초다. 벤 뒤에도 웃는 얼굴이 남아 끝까지 들린다
            }

            // 연기가 덮고, 걷히면 처음의 자리다.
            world.Close();
            App.StartCoroutine(Sound.Hush(Mocking ? 0.55f : 0.34f));
            yield return Beat(0.34f);
            hero.Actor.gameObject.SetActive(true);
            foreach (DotActor one in aside) one.gameObject.SetActive(true);
            App.Stage.Aim(StageShot.Battle, 0.5f);
            // 연기 속에서 뛰어 돌아와, 웅크려 내려앉고 미끄러지며 겨눈다.
            if (heals) Do(DotAct.Land, 0.5f, hero.Actor.Home, hero.Actor.Home, true);
            else Do(DotAct.Land, 0.62f, hero.Actor.Home + new Vector3(1.5f, 1.9f, 0f), hero.Actor.Home, true, 0.36f);
            hero.FreeAt = Time.time + 0.66f;
            Shader.SetGlobalFloat(DotRound, 0f);
            Bare(false);
            hud.Refresh(false);
            Unskip();
            yield return Wait(0.24f);
            Sound.Voice(App.HeroSelf, "after", 0.8f);          // 발이 땅에 닿을 때 숨을 뱉는다
            yield return Wait(0.38f);
            hero.Actor.Ease();

            if (told >= log.Count) yield break;
            var rest = new List<CombatLogEntry>();
            for (int i = told; i < log.Count; i++) rest.Add(log[i]);
            yield return Play(rest, PlainSize);
        }

        /// <summary>앞 장면에서 남은 칼자국과 숫자를 걷는다. 얼굴 위에 걸리면 흠처럼 보인다.</summary>
        private void Sweep()
        {
            foreach (Slash left in Object.FindObjectsByType<Slash>(FindObjectsSortMode.None)) Object.Destroy(left.gameObject);
            foreach (DotSpell left in Object.FindObjectsByType<DotSpell>(FindObjectsSortMode.None)) Object.Destroy(left.gameObject);
            foreach (Side side in sides.Values) side.Numbers.Clear();
        }

        private bool Mocking => App.State.Background == "사파";
        private bool Lordly => App.State.Background == "마교";

        /// <summary>얼굴 영상에서 눈이 있는 자리(화면 가운데에서 잰 화면의 배).</summary>
        private Vector2 Eyes => Lordly ? new Vector2(0.05f, 0.26f) : Mocking ? new Vector2(0.13f, 0.06f) : new Vector2(0.2f, 0.09f);

        /// <summary>
        /// 문파를 부른다 — 얼굴이 눈을 뜨고, 그 눈 속으로 들어가면 문파의 세계다. 고요 위에 초식 이름이 찍히고, 세계가 터지고,
        /// 다 터진 끝에 얼굴이 돌아와 기합을 지른다. 문파의 영상은 한 번만, 끊지 않고 나온다.
        /// </summary>
        private IEnumerator Called(string art, Color aura, bool full, Otherworld world, SchoolFilm emblem)
        {
            App.Stage.Aim(StageShot.Corner, 0f);
            if (full && world.Faced)
            {
                App.StartCoroutine(Blaze(0.5f, 0.18f));
                Reel film = world.Film(0.35f, 3f, 1.12f * Pace, 1.02f, 1.08f);
                yield return OpenEyes(film);
                yield return Till(() => film.At >= 1.72f);
                world.Dive(Eyes, 0.5f / Pace);
                yield return Till(() => film.At >= 2.05f);
            }

            App.StartCoroutine(emblem.Play(full ? 0f : Mathf.Max(0f, emblem.Breaks - 0.5f), emblem.Length, (full ? 1.1f : 1.35f) * Pace, full ? 0.32f : 0f, Skipped));
            yield return Till(() => emblem.At >= (full ? 0.4f : 0f) || emblem.Over);
            CanvasGroup title = null;
            Sound.Play("blade_song", 0.8f, Lordly ? 0.8f : 1f, 0f);
            yield return Title(art, aura, full ? 0.09f : 0.05f, made => title = made);
            yield return Till(() => emblem.At >= emblem.Breaks + 0.45f || emblem.Over);
            App.StartCoroutine(Fade(title, 0.2f));
            yield return Till(() => emblem.Over);

            // 터진 기운이 그대로 얼굴로 몰려든다. 입이 벌어지고, 칼이 따라 나간다.
            App.StartCoroutine(Blaze(1f, 0.22f));
            Sound.Play("gather", 0.75f, 1f, 0f);
            if (!world.Faced) emblem.Leave();
            else yield return Shouted(world.Film(full ? 2.5f : 2.8f, 5f, (full ? 1.12f : 1.4f) * Pace, 1.1f, 1.2f), () => emblem.Leave());
            if (!skipping) yield return Beat(Mocking ? 0.5f : 0.3f);
            if (emblem.Last != null) world.Still(emblem.Last);          // 마지막 한 칼은 문파의 상징을 등지고 떨어진다
            App.StartCoroutine(Blaze(1f, 0.3f));
        }

        /// <summary>문파의 영상이 없을 때 — 얼굴 영상 한 편이 눈을 뜨는 데서 기합까지 끊기지 않고 간다.</summary>
        private IEnumerator Faced(string art, Color aura, bool full, Otherworld world)
        {
            if (!world.Faced) { yield return Quiet(art, aura, full, world); yield break; }
            App.Stage.Aim(StageShot.Gather, 0.2f);
            App.StartCoroutine(Blaze(0.7f, 0.18f));
            Reel film = world.Film(full ? 0.35f : 1.9f, 5f, (full ? 1.12f : 1.7f) * Pace, 1.02f, 1.13f);
            if (full)
            {
                yield return OpenEyes(film);
                yield return Till(() => film.At >= 2.1f);
            }
            CanvasGroup title = null;
            Sound.Play("blade_song", 1f, Lordly ? 0.8f : 1f, 0f);
            if (!Lordly) App.Stage.Shake(0.08f);                            // 위지헌은 힘을 주지 않으므로 화면도 떨리지 않는다
            yield return Title(art, aura, full ? 0.09f : 0.05f, made => title = made);
            yield return Till(() => film.At >= 3.05f);
            App.StartCoroutine(Fade(title, 0.12f));
            yield return Shouted(film, null);
        }

        /// <summary>얼굴 영상이 없는 사람 — 하늘 앞에 칼을 들고 선 도트를 천천히 돌아보는 동안 초식 이름이 찍힌다.</summary>
        private IEnumerator Quiet(string art, Color aura, bool full, Otherworld world)
        {
            Vector3 heart = hero.Actor.Home + Vector3.up * 1.4f;
            world.Scene("sky", 1.12f, 1.22f, 1.6f, 4.5f);
            hero.Actor.gameObject.SetActive(true);
            App.Stage.Aim(StageShot.Orbit(heart, -14f, -4f, 6.4f), 0f);
            App.Stage.Aim(StageShot.Orbit(heart, 6f, -6f, 5.0f), 1.4f);
            CanvasGroup title = null;
            Sound.Play("blade_song", 1f, 0.9f, 0f);
            yield return Title(art, aura, full ? 0.09f : 0.05f, made => title = made);
            yield return Beat(full ? 0.6f : 0.25f);
            App.StartCoroutine(Fade(title, 0.12f));
            App.StartCoroutine(Blaze(1f, 0.22f));
        }

        /// <summary>눈을 뜬다. 세 사람 모두 1.2초다.</summary>
        private IEnumerator OpenEyes(Reel film)
        {
            if (!Mocking) Sound.Voice(App.HeroSelf, "breath", Lordly ? 0.6f : 0.9f);
            if (Lordly) Sound.Play("finisher", 0.5f, 0.55f, 0f);
            yield return Till(() => film.At >= 1.18f);
            if (Mocking) Sound.Voice(App.HeroSelf, "laugh", 0.95f);          // 입꼬리가 올라가며 킥킥거린다
            else if (!Lordly) { App.Stage.Punch(3f); Sound.Play("parry", 0.9f, 0.8f, 0f); }
        }

        /// <summary>
        /// 기합. 입이 벌어지는 장(3.33초)과 목소리가 터지는 자리를 맞춘다. 목소리 파일은 터지는 순간부터 시작하고(cut_voices.py),
        /// 스피커까지 0.08초쯤 걸리므로 그만큼 앞에서 부른다. 입은 다음 장면이 덮을 때까지 벌어져 있다.
        /// </summary>
        /// <param name="shown">얼굴이 화면에 깔린 뒤 할 일.</param>
        private IEnumerator Shouted(Reel film, System.Action shown)
        {
            shown?.Invoke();
            yield return Till(() => film.At >= BurstAt - 0.08f);
            if (skipping) film.Seek(BurstAt);
            else Sound.Voice(App.HeroSelf, "shout");
        }

        // ─────────────── 정(正) ───────────────

        /// <summary>곧은 결 — 큰 칼 둘로 길을 열고 정면으로 몰아친다.</summary>
        private IEnumerator Straight(Bout bout)
        {
            hero.Actor.Trail(bout.Aura, 0.045f);
            if (bout.Full)
            {
                // 첫 칼 — 솟구쳤다가 머리 위에서 내려찍는다. 땅에 닿는 순간 바위가 솟고 하늘이 터진다.
                Vector3 roof = bout.Mark + new Vector3(-2.3f, 1.75f, -0.4f), floor = bout.Mark + new Vector3(-1.05f, 0f, -0.4f);
                App.Stage.Aim(StageShot.Orbit(bout.Mark + new Vector3(-1.6f, 1.3f, 0f), bout.Turn * 24f, -13f, 7.4f, bout.Turn * 5f), 0.16f);      // 솟구친다 — 땅에서 올려다본다
                Do(DotAct.Rise, 0.26f, hero.Actor.Home, roof, true);
                Sound.Play("dash", 0.9f);
                yield return Beat(0.22f);
                Do(DotAct.Dive, 0.5f, roof, floor, true, 0.5f);
                App.Stage.Aim(StageShot.Orbit(bout.Mark + Vector3.up * 0.9f, bout.Turn * -20f, 17f, 7.8f), 0.2f);                               // 떨어진다 — 하늘에서 내려다본다
                yield return Beat(0.24f);
                bout.World.Scene("rift", 1.5f, 1.05f, 0.8f, 1.25f);
                Cut(DotAct.Dive, bout.Body, true, bout.Aura, 1.35f, 0.55f);
                Slash.Spray(bout.Body, 7, 8f, 0.09f, bout.Aura, 0.42f);
                Otherworld.Burst(bout.Mark + Vector3.up * 0.2f, bout.Aura, 160, 13f);
                App.StartCoroutine(Blaze(0.9f, 0.2f));
                bout.Blow(3);
                yield return Beat(0.42f);

                // 둘째 칼 — 몸을 낮춰 벽째 스쳐 가르고, 미끄러져 멎은 뒤 등 너머로 돌아본다.
                Vector3 past = bout.Mark + new Vector3(2.3f, 0f, -0.4f);
                Do(DotAct.Dash, 0.95f, floor, past, true, 0.34f);
                Sound.Play("swish_heavy", 1f, 0.8f);
                yield return Beat(0.14f);
                bout.World.Scene("wall", 1.65f, 1.3f, 0.9f, 0.8f, -9f);
                App.Stage.Aim(StageShot.Orbit(bout.Mark + new Vector3(0.5f, 1f, 0f), bout.Turn * 34f, 2f, 7.0f, -13f), 0.16f);                       // 스쳐 지난다 — 비스듬히 따라간다
                for (int i = 0; i < 7; i++)
                    Slash.Line(bout.Body + new Vector3(0f, (i - 3) * 0.42f, 0f), -17f + Random.Range(-2.5f, 2.5f), Random.Range(11f, 17f), Random.Range(0.04f, 0.13f), bout.Aura, Random.Range(0.34f, 0.5f), i * 0.012f);
                App.StartCoroutine(Blaze(1f, 0.16f));
                bout.Blow(2);
                yield return Beat(0.62f);
            }
            yield return Flurry(bout.Full, bout.Turn, bout.World, bout.Mark, bout.Aura, bout.Strikes, () => bout.Blow(0));
        }

        /// <summary>
        /// 몰아치기 — 동작이 이어지는 길을 따라간다. 올려 베어 띄우고, 공중에서 오가며 베고, 내려찍고, 스쳐 지나가고, 돌며 벤다.
        /// 벤 수는 <see cref="CutsBefore"/> 와 맞춘다(긴 판 일곱 · 짧은 판 넷).
        /// </summary>
        private IEnumerator Flurry(bool full, float way, Otherworld world, Vector3 mark, Color aura, List<CombatLogEntry> strikes, System.Action blow)
        {
            Vector3 At(float x, float y) => mark + new Vector3(x, y, -0.4f);
            Vector3 body = mark + Vector3.up * 0.95f;
            Color gold = new Color(1.2f, 0.62f, 0.16f);
            float side = full ? 1f : -1f;                                   // 긴 판은 지나친 오른쪽에서 돌아오고, 짧은 판은 왼쪽에서 뛰어든다
            bool right = !full;
            const float High = 1.35f;                                       // 적이 떠오르는 높이

            // 한 칼에 카메라 한 자리. yaw 는 도는 쪽, pitch 는 올려다봄(-)과 내려다봄(+), up 은 바라보는 높이다.
            void Tilt(float spin, float turn, float roll, float yaw, float pitch, float up, float far)
            {
                world.Rays(spin, 0.55f, turn);
                App.Stage.Aim(StageShot.Orbit(mark + Vector3.up * up, way * yaw, pitch, far, roll), 0.12f);
            }
            void Hit(DotAct act, Vector3 at, bool toRight, Color hue, float size)
            {
                Cut(act, at, toRight, hue, size, 0.4f);
                Slash.Spray(at, 2, 9f, 0.07f, aura, 0.3f);
                Sound.Play("swish_quick", 0.7f);
                blow();
            }

            // 올려 베어 함께 떠오른다.
            Tilt(1.6f, 70f, right ? 5f : -5f, 22f, -11f, 1.5f, 7.2f);
            Do(DotAct.Rise, 0.30f, full ? At(side * 2.3f, 0f) : hero.Actor.Home, At(side * 1.05f, 0f), right, 0.3f);
            yield return Beat(full ? 0.09f : 0.12f);
            Do(DotAct.Rise, 0.30f, At(side * 1.05f, 0f), At(side * 0.95f, High + 0.25f), right, 0.9f, 0.3f);
            Hit(DotAct.Rise, body + Vector3.up * 0.4f, right, aura, 1.05f);
            Toss(strikes, 0f, High, 0.24f);
            yield return Beat(0.21f);

            // 공중에서 가로로 베며 지나치고, 돌아서서 한 번 더.
            Vector3 air = body + Vector3.up * High;
            Tilt(right ? 2.6f : -2.6f, 0f, right ? 7f : -7f, -18f, -6f, 2.1f, 6.2f);
            Do(DotAct.Air, 0.24f, At(side * 0.95f, High + 0.25f), At(-side * 1.35f, High + 0.1f), right, 0.6f);
            yield return Beat(0.06f);
            Hit(DotAct.Air, air, right, gold, 1f);
            yield return Beat(0.13f);
            if (full)
            {
                Do(DotAct.Air, 0.24f, At(-side * 1.35f, High + 0.1f), At(side * 1.2f, High + 0.45f), !right, 0.6f);
                App.Stage.Aim(StageShot.Orbit(mark + Vector3.up * 2.2f, way * 30f, 3f, 6.6f, -8f), 0.1f);
                yield return Beat(0.06f);
                App.StartCoroutine(Blaze(0.5f, 0.09f));
                Hit(DotAct.Air, air, !right, aura, 1.15f);
                yield return Beat(0.13f);
            }

            // 솟구친 자리에서 내려찍어 땅에 꽂는다.
            float from = full ? side : -side;                               // 지금 서 있는 쪽
            bool inward = from < 0f;
            Tilt(3.2f, -78f, 0f, -26f, 19f, 1.1f, 8.2f);
            Do(DotAct.Dive, 0.42f, At(from * 1.25f, High + 0.6f), At(from * 0.95f, 0f), inward, 0.5f);
            yield return Beat(0.14f);
            Toss(strikes, High, 0f, 0.09f);
            yield return Beat(0.05f);
            App.StartCoroutine(Blaze(0.62f, 0.12f));
            Otherworld.Burst(mark + Vector3.up * 0.15f, aura, 60, 8f);
            Hit(DotAct.Dive, body, inward, aura, 1.1f);
            App.Stage.Shake(0.12f);
            yield return Beat(0.2f);

            // 몸을 낮춰 스쳐 지나간다.
            Tilt(inward ? 3f : -3f, 0f, inward ? -9f : 9f, 36f, 1f, 0.9f, 6.4f);
            Do(DotAct.Dash, 0.42f, At(from * 0.95f, 0f), At(-from * 1.9f, 0f), inward, 0.4f);
            yield return Beat(0.09f);
            Hit(DotAct.Dash, body, inward, gold, 1f);
            yield return Beat(0.24f);
            if (!full) yield break;

            // 미끄러진 발을 축으로 돌며 두 번 벤다.
            for (int i = 0; i < 2; i++)
            {
                Tilt(inward ? -2.4f : 2.4f, i == 0 ? 12f : -12f, inward ? 6f : -6f, i == 0 ? -30f : 12f, i == 0 ? 10f : -8f, 1.1f, i == 0 ? 6.8f : 7.8f);
                Do(DotAct.Spin, i == 0 ? 0.22f : 0.44f, At(-from * (i == 0 ? 1.9f : 1.25f), 0f), At(-from * (i == 0 ? 1.25f : 1.0f), 0f), !inward, 0.5f);
                yield return Beat(0.07f);
                if (i == 1) App.StartCoroutine(Blaze(0.62f, 0.1f));
                Hit(DotAct.Spin, body + Vector3.up * (0.15f - 0.3f * i), !inward, i == 0 ? aura : gold, 1f + 0.25f * i);
                yield return Beat(i == 0 ? 0.12f : 0.28f);
            }
        }

        /// <summary>몸짓 하나를 하며 옮겨 간다. <paramref name="share"/> 는 동작 가운데 움직이는 몫, <paramref name="skip"/> 은 건너뛸 앞부분이다.</summary>
        private void Do(DotAct act, float seconds, Vector3 from, Vector3 to, bool right, float share = 0.7f, float skip = 0f)
        {
            hero.Actor.Face(right);
            hero.Actor.transform.position = from;
            hero.Actor.Perform(act, seconds, skip);
            App.StartCoroutine(Glide(++glides, from, to, seconds * share, act == DotAct.Dive || act == DotAct.Land));
        }

        private int glides;

        /// <summary>떨어지는 몸은 점점 빨라지고, 튀어나가는 몸은 점점 느려진다. 다음 몸짓이 시작되면 그친다.</summary>
        private IEnumerator Glide(int mine, Vector3 from, Vector3 to, float seconds, bool falling)
        {
            for (float t = 0f; t < seconds && mine == glides && !skipping; t += Time.deltaTime)
            {
                float p = t / seconds, eased = 1f - (1f - p) * (1f - p) * (1f - p);
                Vector3 at = Vector3.Lerp(from, to, falling ? p : eased);
                if (falling) at.y = Mathf.Lerp(from.y, to.y, p * p);
                hero.Actor.transform.position = at;
                yield return null;
            }
            if (mine == glides) hero.Actor.transform.position = to;
        }

        /// <summary>맞은 이들을 띄우거나 떨어뜨린다.</summary>
        private void Toss(List<CombatLogEntry> strikes, float from, float to, float seconds)
        {
            foreach (CombatLogEntry strike in strikes)
                if (strike.LandedHits > 0) App.StartCoroutine(sides[strike.TargetName].Actor.Lift(from, to, seconds));
        }

        /// <summary>몸짓마다 칼끝이 그리는 호 — 가로 · 세로 반지름, 시작 각도, 도는 각도, 기울기.</summary>
        private static (float across, float tall, float start, float sweep, float tilt) Path(DotAct act, bool right)
        {
            // 오른쪽을 볼 때의 값: 가로 · 세로 반지름, 시작 각도, 도는 각도(+ 는 아래에서 앞을 지나 위로), 기울기
            var (across, tall, start, sweep, tilt) =
                act == DotAct.Rise ? (1.9f, 2.5f, -125f, 230f, 0f) :
                act == DotAct.Dive ? (2.1f, 2.6f, 125f, -215f, 0f) :
                act == DotAct.Air ? (3.0f, 0.62f, 160f, 235f, 6f) :
                act == DotAct.Dash ? (3.7f, 0.34f, 170f, 215f, 0f) :
                act == DotAct.Spin ? (2.8f, 0.85f, 120f, 335f, -8f) :
                (3.1f, 1.5f, 165f, 235f, 14f);
            if (!right) { start = 180f - start; sweep = -sweep; tilt = -tilt; }
            return (across, tall, start, sweep, tilt);
        }

        /// <summary>
        /// 맞는 사람의 가슴을 지나가도록 놓은 호. 세로로 벤 길은 앞으로 불룩한 자리가, 가로로 벤 길은 이쪽으로 휘어 나온 자리가 가슴에 닿는다.
        /// </summary>
        /// <returns>가슴에 놓일 길 위의 점, 반지름, 시작 각도, 도는 각도, 기울기, 그리고 가슴에 닿는 때(길의 0~1).</returns>
        private static (Vector2 pass, Vector2 radius, float start, float sweep, float tilt, float met) Through(DotAct act, bool right, float size)
        {
            var (across, tall, start, sweep, tilt) = Path(act, right);
            var radius = new Vector2(across, tall) * size;
            bool upright = act == DotAct.Rise || act == DotAct.Dive;
            float touch = upright ? right ? 0f : 180f : 270f, met = 0f;
            for (int turn = -2; turn <= 2; turn++)               // 같은 자리를 한 바퀴 더하거나 덜어, 이 칼이 실제로 지나는 때를 찾는다
            {
                float u = (touch + 360f * turn - start) / sweep;
                if (u > 0f && u < 1f) met = u;
            }
            Vector2 pass = upright ? new Vector2(right ? radius.x : -radius.x, 0f) : new Vector2(0f, -radius.y);
            return (pass, radius, start, sweep, tilt, met);
        }

        /// <summary>칼이 지나간 길. 몸짓이 휘두르는 쪽을 그대로 따르고, 언제나 <paramref name="chest"/> 를 가른다.</summary>
        private static void Cut(DotAct act, Vector3 chest, bool right, Color tint, float size, float seconds)
        {
            var (pass, radius, start, sweep, tilt, _) = Through(act, right, size);
            Slash.Arc(chest, radius, start, sweep, tilt, 0.26f * size, tint, seconds, 0f, pass);
        }

        /// <summary>무거운 칼이 지나가는 길. <paramref name="meet"/> 초에 가슴에 닿는다.</summary>
        private static void Heft(DotAct act, Vector3 chest, bool right, float size, float width, Color tint, float meet, float linger)
        {
            var (pass, radius, start, sweep, tilt, met) = Through(act, right, size);
            Slash.Heavy(chest, radius, start, sweep, tilt, width, tint, meet, linger, met, pass);
        }

        /// <summary>한 번 눌렀으면 이 절초의 남은 것을 모두 건너뛴다.</summary>
        /// <summary>건너뛰기를 새로 받는다. 앞의 대응에서 두드리던 손이 절초 장면까지 통째로 넘기지 않게 처음 잠깐은 듣지 않는다.</summary>
        private void Unskip() { skipping = false; began = Time.unscaledTime; }

        private bool Skipped() => skipping |= Time.unscaledTime - began > 0.8f && Press.Go();

        /// <summary>영상이 그 자리에 이를 때까지 기다린다. 건너뛰면 바로 지나간다.</summary>
        private IEnumerator Till(System.Func<bool> reached)
        {
            while (!skipping && !reached())
            {
                Skipped();
                yield return null;
            }
        }

        /// <summary>멎은 시간과 상관없이 흐르는 한 박자. 한 번 누르면 이 절초의 남은 박자를 모두 건너뛴다.</summary>
        private IEnumerator Beat(float seconds)
        {
            for (float t = 0f; t < seconds && !skipping; t += Tick.Step * Pace)
            {
                Skipped();
                yield return null;
            }
            if (skipping) yield return null;
        }

        /// <summary>초식 이름이 왼쪽 아래에 한 글자씩, 먹방울이 터지며 찍힌다.</summary>
        private IEnumerator Title(string name, Color aura, float gap, System.Action<CanvasGroup> made)
        {
            GameObject row = InkUi.Group(Root, "Splendor");
            var group = row.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            made(group);
            BrushWord word = BrushWord.Write(row.transform, name, 200f, InkUi.Paper, aura, gap / Pace);
            float wide = ((RectTransform)word.transform).sizeDelta.x;
            InkUi.Pin(row, 0f, 0f, 90, 70, wide, 200, 0f, 0f);
            for (int i = 0; i < name.Length && !skipping; i++)
            {
                Sound.Play("hit_heavy", 0.4f, 1.1f + i * 0.08f, 0f);
                App.Stage.Shake(0.04f);
                yield return Beat(gap);
            }
        }

        private static IEnumerator Fade(CanvasGroup group, float seconds)
        {
            for (float t = 0f; t < seconds && group != null; t += Tick.Step) { group.alpha = 1f - t / seconds; yield return null; }
            if (group != null) Object.Destroy(group.gameObject);
        }

        /// <summary>온 화면이 하얗게 튄다. 숫자와 글자는 그 위에 남는다.</summary>
        private IEnumerator Blaze(float strength, float seconds)
        {
            Image light = InkUi.Fill(Root, "Blaze", Color.clear);
            InkUi.Place(light.gameObject, 0, 0, 1, 1);
            light.transform.SetAsFirstSibling();
            for (float t = 0f; t < seconds && light != null; t += Tick.Step)
            {
                float left = 1f - t / seconds;
                light.color = new Color(1f, 0.99f, 0.96f, strength * 0.6f * left * left);          // 다 덮으면 동작이 끊겨 보인다
                yield return null;
            }
            if (light != null) Object.Destroy(light.gameObject);
        }
    }
}
