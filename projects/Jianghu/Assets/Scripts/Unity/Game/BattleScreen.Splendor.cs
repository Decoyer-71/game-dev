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
    /// 큰 한 칼 → 갈라진 벽을 가르는 칼 → 몰아치기 → 고요 속에 기를 모음 → **배경 가득한 얼굴**(감은 눈 · 뜬 눈 · 치켜든 칼 · 노려보는 눈) → 마지막 한 칼 → 연기.
    /// 작은 도트 인물은 그 앞에서 제 크기 그대로 움직인다. 판정은 규칙이 이미 냈고, 여기는 그 피해를 나눠 보일 뿐이다.
    /// 한 싸움에서 두 번째부터는 짧은 판이고, 누르면 언제든 끝으로 건너뛴다.
    /// </summary>
    internal sealed partial class BattleScreen
    {
        private int splendors;
        private bool skipping;

        /// <summary>마지막 한 칼이 전체 피해에서 차지하는 몫(%).</summary>
        private const int LastCutShare = 45;

        /// <summary>문파의 무공이거나, 제 손으로 끝(10성)까지 닦은 무공이면 온 힘을 다한 모습을 보인다.</summary>
        private static bool IsSplendid(LearnedArt art) => art.Art.Tier >= ArtTier.Major || art.Stage >= MartialStage.MaxStage;

        private static Color AuraOf(Alignment side) =>
            side == Alignment.Orthodox ? new Color(0.30f, 0.62f, 1.15f) : side == Alignment.Unorthodox ? new Color(1.2f, 0.52f, 0.14f) : new Color(1.15f, 0.14f, 0.24f);

        private IEnumerator Splendor(LearnedArt used, ArtKind kind, Color aura)
        {
            bool full = splendors++ == 0, heals = kind == ArtKind.Internal;
            skipping = false;
            hud.HideCallout();
            hud.ShowControls(false);
            foreach (Side side in sides.Values) if (side.Tag != null) side.Tag.SetActive(false);

            // 기를 끌어올리고, 무대가 꺼진다.
            Sound.Rehearse(App.HeroFace);
            Sound.Play("finisher", 1f, 1f, 0f);
            // 등 뒤에서 멀리 선 적을 바라본다. 병기를 당기는 순간 무대가 꺼진다.
            BackView back = heals ? null : BackView.Open(Root, App.HeroFace, hero.Actor, true);
            if (back != null)
            {
                App.Stage.Aim(StageShot.Shoulder(FrontFoeX()), full ? 0.45f : 0.25f);
                yield return Beat(full ? 0.7f : 0.3f);
                back.Draw();
                App.Stage.Punch(2f);
                Sound.Play("parry", 0.8f, 0.7f, 0f);
                yield return Beat(full ? 0.4f : 0.2f);
                back.Leave();
            }
            hero.Actor.Flash(InkUi.Gold, 1.4f);
            App.Stage.Aim(StageShot.Gather, 0.5f);
            DotSpell breath = DotSpell.Cast("finisher_qi", hero.Actor.Chest + Vector3.back * 0.3f, 3.2f, true, ArtLook.Glow, 0.9f, true);
            if (!skipping) yield return App.Stage.Mute(0.9f, full ? 0.38f : 0.18f);
            Otherworld world = Otherworld.Open(App.Stage, App.HeroFace, aura);
            yield return App.Stage.Mute(0f, 0f);
            yield return Beat(full ? 0.35f : 0.1f);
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
            Vector3 chest = mark + Vector3.up * 0.95f;
            int flurry = full ? 7 : 4, cuts = flurry + (full ? 3 : 1), cut = 0;

            float way = splendors % 2 == 1 ? 1f : -1f;           // 쓸 때마다 도는 쪽을 바꾼다

            void Blow(int heft)
            {
                foreach (CombatLogEntry strike in strikes) Land(sides[strike.TargetName], strike, cut, cuts, Tempo.Grand, true, LastCutShare);
                cut++;
                App.Stage.Shake(0.05f + heft * 0.06f);
                App.Stage.Punch(1f + heft * 2f);
            }

            if (!heals && strikes.Count > 0)
            {
                if (App.State.Alignment != Alignment.Demonic) Sound.Voice(App.HeroFace, "short", 0.85f);      // 위지헌은 끝까지 입을 다물고 있다
                hero.Actor.Trail(aura, 0.045f);
                if (full)
                {
                    // 첫 칼 — 솟구쳤다가 머리 위에서 내려찍는다. 땅에 닿는 순간 바위가 솟고 하늘이 터진다.
                    Vector3 roof = mark + new Vector3(-2.3f, 1.75f, -0.4f), floor = mark + new Vector3(-1.05f, 0f, -0.4f);
                    App.Stage.Aim(StageShot.Orbit(mark + new Vector3(-1.6f, 1.3f, 0f), way * 24f, -13f, 7.4f, way * 5f), 0.16f);      // 솟구친다 — 땅에서 올려다본다
                    Do(DotAct.Rise, 0.26f, hero.Actor.Home, roof, true);
                    Sound.Play("dash", 0.9f);
                    yield return Beat(0.22f);
                    Do(DotAct.Dive, 0.5f, roof, floor, true, 0.5f);
                    App.Stage.Aim(StageShot.Orbit(mark + Vector3.up * 0.9f, way * -20f, 17f, 7.8f), 0.2f);                               // 떨어진다 — 하늘에서 내려다본다
                    yield return Beat(0.24f);
                    world.Scene("rift", 1.5f, 1.05f, 0.8f, 1.25f);
                    Cut(DotAct.Dive, chest, true, aura, 1.35f, 0.55f);
                    Slash.Spray(chest + Vector3.back * 0.6f, 7, 8f, 0.09f, aura, 0.42f);
                    Otherworld.Burst(mark + Vector3.up * 0.2f, aura, 160, 13f);
                    App.StartCoroutine(Blaze(0.9f, 0.2f));
                    Blow(3);
                    yield return Beat(0.42f);

                    // 둘째 칼 — 몸을 낮춰 벽째 스쳐 가르고, 미끄러져 멎은 뒤 등 너머로 돌아본다.
                    Vector3 past = mark + new Vector3(2.3f, 0f, -0.4f);
                    Do(DotAct.Dash, 0.95f, floor, past, true, 0.34f);
                    Sound.Play("swish_heavy", 1f, 0.8f);
                    yield return Beat(0.14f);
                    world.Scene("wall", 1.65f, 1.3f, 0.9f, 0.8f, -9f);
                    App.Stage.Aim(StageShot.Orbit(mark + new Vector3(0.5f, 1f, 0f), way * 34f, 2f, 7.0f, -13f), 0.16f);                       // 스쳐 지난다 — 비스듬히 따라간다
                    for (int i = 0; i < 7; i++)
                        Slash.Line(chest + new Vector3(0f, (i - 3) * 0.42f, i % 2 == 0 ? -0.7f : 0.5f), -17f + Random.Range(-2.5f, 2.5f), Random.Range(11f, 17f), Random.Range(0.04f, 0.13f), aura, Random.Range(0.34f, 0.5f), i * 0.012f);
                    App.StartCoroutine(Blaze(1f, 0.16f));
                    Blow(2);
                    yield return Beat(0.62f);
                }
                yield return Flurry(full, way, world, mark, aura, strikes, () => Blow(0));
            }

            // 고요 — 제자리로 돌아와 칼끝에 빛을 모은다.
            foreach (CombatLogEntry strike in strikes) sides[strike.TargetName].Actor.transform.position = sides[strike.TargetName].Actor.Home;
            hero.Actor.Trail(aura, 0f);
            if (full || heals)
            {
                App.StartCoroutine(Blaze(0.5f, 0.25f));
                world.Scene("sky", 1.0f, 1.12f, 1.4f, 4.5f);
                Do(DotAct.Gather, 1.5f, hero.Actor.Home, hero.Actor.Home, true);
                // 멎은 사람 둘레를 카메라가 천천히 돈다.
                App.Stage.Aim(StageShot.Orbit(hero.Actor.Home + Vector3.up * 1.2f, way * -34f, -9f, 5.6f), 0f);
                App.Stage.Aim(StageShot.Orbit(hero.Actor.Home + Vector3.up * 1.4f, way * 16f, -3f, 8.2f), 1.0f);
                Vector3 tip = hero.Actor.Chest + new Vector3(0.1f, 0.9f, -0.2f);
                Sound.Play("finisher", 0.55f, 0.72f, 0f);
                for (int i = 0; i < 5; i++) Slash.Line(tip + Vector3.up * (1.4f + i * 0.25f), 90f, 3.4f + i * 1.3f, 0.10f + i * 0.045f, aura, 0.75f, i * 0.12f);
                Slash.Line(tip, 0f, 2.4f, 0.05f, aura, 0.8f, 0.2f);
                yield return Beat(0.45f);
                Otherworld.Burst(tip, aura, 70, 5f);
                yield return Beat(0.45f);
            }
            else Do(DotAct.Gather, 0.5f, hero.Actor.Home, hero.Actor.Home, true);

            // 얼굴 — 뒤 배경을 가득 채운다. 작은 인물은 그 앞에 그대로 서 있다.
            foreach (Side side in sides.Values) if (side != hero) side.Actor.gameObject.SetActive(false);        // 얼굴 위에 적이 겹치지 않는다
            App.Stage.Aim(StageShot.Gather, 0.2f);
            App.StartCoroutine(Blaze(0.7f, 0.14f));
            CanvasGroup title = null;
            string voice = App.HeroFace;
            bool mocking = App.State.Alignment == Alignment.Unorthodox, lordly = App.State.Alignment == Alignment.Demonic;
            if (world.HasFilm)
            {
                // 영상이 있는 사람 — 눈을 감고 있다가, 뜨고, 이를 악물며 칼에 불이 붙는다. 뒤는 마지막 한 칼이 잇는다.
                if (full)
                {
                    Sound.Voice(voice, "breath", 0.9f);
                    world.Film(0.70f, 1.18f, 1.1f * Pace, 1.12f, 1.05f);
                    yield return Beat(0.44f);
                    App.Stage.Punch(4f);
                    Sound.Play("parry", 0.9f, 0.8f, 0f);
                    App.StartCoroutine(Blaze(0.5f, 0.1f));
                    world.Film(1.20f, 2.08f, 1.45f * Pace, 1.02f, 1.06f);
                    yield return Beat(0.6f);
                }
                world.Film(2.10f, 3.18f, (full ? 1.15f : 2.2f) * Pace, 1.05f, 1.16f);
                App.StartCoroutine(Blaze(0.4f, 0.1f));
                Sound.Play("blade_song", 1f, 1f, 0f);
                App.Stage.Shake(0.12f);
                yield return Title(used.Art.Name, full ? 0.09f : 0.05f, made => title = made);
                yield return Beat(full ? 0.55f : 0.26f);
                App.StartCoroutine(Fade(title, 0.12f));
            }
            else
            {
                world.Rays(0.35f, 0.5f);
                if (full && mocking)
                {
                    // 도경 — 턱을 들고 내려다보다가, 우스워 못 참겠다는 듯 킥킥거린다.
                    world.Face("gather", 1.42f, new Vector3(-0.08f, -0.03f, 1.02f), new Vector3(-0.05f, 0f, 1.08f), 0.9f);
                    yield return Beat(0.62f);
                    App.StartCoroutine(Blaze(0.35f, 0.1f));
                    world.Rays(0.9f, 0.8f);
                    world.Face("open", 1.42f, new Vector3(-0.04f, 0f, 1.04f), new Vector3(-0.03f, 0.01f, 1.1f), 0.8f, 0.004f);
                    Sound.Voice(voice, "laugh", 0.95f);
                    yield return Beat(0.72f);
                }
                if (lordly)
                {
                    // 위지헌 — 솟구치는 마기 속에서 눈을 내리깔고 섰다가, 서두르지 않고 검을 들어 올리며 내려다본다. 힘을 주지 않으므로 얼굴도 화면도 떨리지 않는다.
                    world.Scene("abyss", 1.22f, 1.06f, 3.4f, 1.7f);
                    world.Miasma(0.05f);
                    if (full)
                    {
                        Sound.Voice(voice, "breath", 0.6f);
                        Sound.Play("finisher", 0.5f, 0.55f, 0f);
                        world.Face("lord_low", 1.3f, new Vector3(-0.02f, -0.15f, 1f), new Vector3(-0.02f, -0.14f, 1.03f), 1.2f);
                        yield return Beat(0.95f);
                    }
                    Sound.Play("blade_song", 1f, 0.8f, 0f);
                    world.Face("lord_high", 1.3f, new Vector3(-0.02f, -0.14f, 1.03f), new Vector3(-0.02f, -0.16f, 1.1f), 1.5f);
                }
                else
                {
                    world.Rays(2.4f, 1f);
                    world.Face("raise", 1.12f, new Vector3(0.03f, -0.1f, 1.35f), new Vector3(0f, 0f, 1f), 0.45f, 0.0015f);
                    App.StartCoroutine(Blaze(0.5f, 0.1f));
                    Sound.Play("blade_song", 1f, 1f, 0f);
                    App.Stage.Shake(0.12f);
                }
                yield return Title(used.Art.Name, full ? 0.09f : 0.05f, made => title = made);
                yield return Beat(full ? lordly ? 0.75f : 0.42f : 0.18f);
                App.StartCoroutine(Fade(title, 0.12f));
                if (full && !lordly)        // 위지헌은 내려다보던 눈 그대로 친다
                {
                    world.Face("eyes", 1.04f, new Vector3(0f, 0f, 1.1f), new Vector3(0f, 0f, 1.24f), 0.4f, 0.004f);
                    yield return Beat(0.28f);
                }
            }

            // 마지막 한 칼. 얼굴이 기합을 지르고, 바위가 부서지고, 온 화면이 하얗게 날아간다.
            // 입이 벌어지는 장(3.33초)과 목소리가 터지는 자리를 맞춘다. 목소리 파일은 터지는 순간부터 시작하고(cut_voices.py), 스피커까지 0.08초쯤 걸리므로 영상을 그만큼 앞에서 튼다. 입은 연기가 덮을 때까지 벌어져 있다.
            if (!skipping) Sound.Voice(voice, "shout");
            if (world.HasFilm) world.Film(3.24f, 5.0f, 1.2f * Pace, 1.04f, 1.18f);
            else
            {
                // 도경은 고개를 젖히고 웃으며 치고(어깨가 들썩인다), 위지헌은 입을 다문 채 한 번 끊어 뱉는다(얼굴이 흔들리지 않는다).
                world.Face("shout", 1.42f, new Vector3(-0.06f, mocking ? -0.04f : 0f, mocking ? 1.02f : 1.16f), new Vector3(-0.03f, 0f, mocking ? 1.14f : 1.24f), mocking ? 1.0f : 0.6f, mocking ? 0.012f : 0f);
                world.Rays(4.2f, 1.5f, -22f);
            }
            world.Shatter();
            foreach (Side side in sides.Values) if (side != hero) side.Actor.gameObject.SetActive(true);
            if (heals)
            {
                Otherworld.Burst(hero.Actor.Chest, aura, 160, 11f);
                DotSpell.Cast("finisher_qi", hero.Actor.Chest + Vector3.back * 0.3f, GrandSize, true, ArtLook.Glow, 1.3f);
                App.StartCoroutine(Blaze(1f, 0.4f));
                Sound.Play("heal", 1f, 1f, 0f);
                yield return Beat(0.5f);
                DotSpell.Cast("heal", hero.Actor.Chest + Vector3.back * 0.4f, 4.6f, true, ArtLook.Glow, 1.1f);
            }
            else if (strikes.Count > 0)
            {
                yield return Beat(mocking ? 0.5f : 0.16f);          // 벌어진 입이 먼저 보이고, 칼이 따라 나간다
                hero.Actor.Trail(aura, 0.04f);
                Do(DotAct.Final, 0.62f, hero.Actor.Home, mark + new Vector3(-1.25f, 0f, -0.4f), true, 0.36f);
                // 등 뒤쪽에서 뛰어드는 몸을 쫓다가, 베는 순간 정면으로 돌아 나온다.
                App.Stage.Aim(StageShot.Orbit(hero.Actor.Home + new Vector3(1.2f, 1.1f, 0f), 42f, 3f, 6.4f, 6f), 0f);
                App.Stage.Aim(StageShot.Orbit(mark + Vector3.up * 1.1f, -14f, -4f, 7.8f), 0.3f);
                Sound.Play("swish_heavy", 1f, 0.75f);
                yield return Beat(0.2f);
                hero.Actor.Trail(aura, 0f);
                Cut(DotAct.Final, chest, true, aura, 1.7f, 0.75f);
                Slash.Spray(chest + Vector3.back * 0.7f, 14, 13f, 0.16f, aura, 0.7f, 0.008f);
                Otherworld.Burst(chest, aura, 260, 17f);
                App.StartCoroutine(Blaze(1f, 0.5f));
                Sound.Play("thunder", 1f, 1f, 0f);
                Blow(5);
                yield return Hold(skipping ? 0.05f : 0.18f);
                yield return Beat(mocking ? 1f : 0.55f);          // 도경의 웃음은 2.5초다. 벤 뒤에도 웃는 얼굴이 남아 끝까지 들린다
            }

            // 연기가 덮고, 걷히면 처음의 자리다.
            world.Close();
            App.StartCoroutine(Sound.Hush(mocking ? 0.55f : 0.34f));
            yield return Beat(0.34f);
            App.Stage.Aim(StageShot.Battle, 0.5f);
            // 연기 속에서 뛰어 돌아와, 웅크려 내려앉고 미끄러지며 겨눈다.
            if (heals) Do(DotAct.Land, 0.5f, hero.Actor.Home, hero.Actor.Home, true);
            else Do(DotAct.Land, 0.62f, hero.Actor.Home + new Vector3(1.5f, 1.9f, 0f), hero.Actor.Home, true, 0.36f);
            hero.FreeAt = Time.time + 0.66f;
            foreach (Side side in sides.Values) if (side.Tag != null && side.Standing) side.Tag.SetActive(true);
            hud.ShowControls(true);
            hud.Refresh(false);
            skipping = false;
            yield return Wait(0.24f);
            Sound.Voice(voice, "after", 0.8f);          // 발이 땅에 닿을 때 숨을 뱉는다
            yield return Wait(0.38f);
            hero.Actor.Ease();

            if (told >= log.Count) yield break;
            var rest = new List<CombatLogEntry>();
            for (int i = told; i < log.Count; i++) rest.Add(log[i]);
            yield return Play(rest, PlainSize);
        }

        /// <summary>
        /// 몰아치기 — 동작이 이어지는 길을 따라간다. 올려 베어 띄우고, 공중에서 오가며 베고, 내려찍고, 스쳐 지나가고, 돌며 벤다.
        /// 벤 수는 반드시 부르는 쪽이 센 수와 같다(긴 판 일곱 · 짧은 판 넷).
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
                Slash.Spray(at + Vector3.back * 0.6f, 2, 9f, 0.07f, aura, 0.3f);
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

        /// <summary>칼이 지나간 길. 몸짓이 휘두르는 쪽을 그대로 따른다.</summary>
        private static void Cut(DotAct act, Vector3 at, bool right, Color tint, float size, float seconds)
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
            if (act == DotAct.Rise || act == DotAct.Dive) at += Vector3.left * ((right ? 1f : -1f) * across * size * 0.42f);       // 세로로 벤 길은 벤 사람의 팔 끝에 걸린다
            Slash.Arc(at + Vector3.back * 0.7f, new Vector2(across, tall) * size, start, sweep, tilt, 0.26f * size, tint, seconds);
        }

        /// <summary>멎은 시간과 상관없이 흐르는 한 박자. 한 번 누르면 이 절초의 남은 박자를 모두 건너뛴다.</summary>
        private IEnumerator Beat(float seconds)
        {
            for (float t = 0f; t < seconds && !skipping; t += Time.unscaledDeltaTime * Pace)
            {
                skipping |= Press.Go();
                yield return null;
            }
            if (skipping) yield return null;
        }

        /// <summary>초식 이름이 왼쪽 아래에 한 글자씩, 먹방울이 터지며 찍힌다.</summary>
        private IEnumerator Title(string name, float gap, System.Action<CanvasGroup> made)
        {
            GameObject row = InkUi.Group(Root, "Splendor");
            var group = row.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            made(group);
            BrushWord word = BrushWord.Write(row.transform, name, 200f, InkUi.Paper, AuraOf(App.State.Alignment), gap / Pace);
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
            for (float t = 0f; t < seconds && group != null; t += Time.unscaledDeltaTime) { group.alpha = 1f - t / seconds; yield return null; }
            if (group != null) Object.Destroy(group.gameObject);
        }

        /// <summary>온 화면이 하얗게 튄다. 숫자와 글자는 그 위에 남는다.</summary>
        private IEnumerator Blaze(float strength, float seconds)
        {
            Image light = InkUi.Fill(Root, "Blaze", Color.clear);
            InkUi.Place(light.gameObject, 0, 0, 1, 1);
            light.transform.SetAsFirstSibling();
            for (float t = 0f; t < seconds && light != null; t += Time.unscaledDeltaTime)
            {
                float left = 1f - t / seconds;
                light.color = new Color(1f, 0.99f, 0.96f, strength * left * left);
                yield return null;
            }
            if (light != null) Object.Destroy(light.gameObject);
        }
    }
}
