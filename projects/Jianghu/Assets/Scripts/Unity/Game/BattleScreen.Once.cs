using System.Collections;
using Jianghu.Unity.Stage;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 은휴의 절초 — 단 한 칼. 여러 번 베지 않고 소리치지도 않는다. 졸던 사람이 눈을 뜨고, 이름이 찍히고, 한 번 벤다.
    /// ⚠⚠ 2026-12-25 — 온몸의 하품 → 얼굴 → 다시 온몸으로 오갔더니 두 번 졸고 두 번 깨어 흐름이 끊겼다. 되돌아가지 않는다: 한 편을 처음부터 끝까지 튼다.
    /// 처음 옷일 때는 앉은 채로 베는 도트 영상(<see cref="Seated"/>), 차림을 갈아입으면 제 모습을 담은 애니메이션 영상(<c>Cutin/Schools/모습.mp4</c>)이다. <c>자리.txt</c> 에 <c>한칼</c> 이라고 적은 주인공이 이 길로 간다.
    /// </summary>
    internal sealed partial class BattleScreen
    {
        /// <summary>눈을 뜨고, 이름이 찍히고, 벤다. 이름은 칼이 나가기 전에 걷힌다 — 한 칼을 글자가 가리지 않는다.</summary>
        private IEnumerator Single(string art, Color aura, bool full, Otherworld world, SchoolFilm own)
        {
            if (own == null) yield break;
            CanvasGroup title = null;
            hero.Actor.gameObject.SetActive(false);          // 큰 얼굴 앞에 작은 몸이 겹치지 않는다
            if (full)
            {
                App.StartCoroutine(own.Play(0f, 4.9f, 1.05f * Pace, 0.3f, Skipped));          // 하품에서 한 칼까지 한 번에
                yield return Till(() => own.At >= 1.9f || own.Over);
                Sound.Play("blade_song", 0.8f, 1.2f, 0f);
                yield return Title(art, aura, 0.09f, made => title = made);
                yield return Till(() => own.At >= own.Breaks - 0.25f || own.Over);
                App.StartCoroutine(Fade(title, 0.12f));
            }
            else
            {
                App.StartCoroutine(own.Play(own.Breaks - 1f, 5f, 1.2f * Pace, 0.2f, Skipped));
                yield return Till(() => own.At >= own.Breaks - 0.9f || own.Over);
                yield return Title(art, aura, 0.04f, made => title = made);
                yield return Till(() => own.At >= own.Breaks - 0.25f || own.Over);
                App.StartCoroutine(Fade(title, 0.12f));
            }
            yield return Till(() => own.Over);
            if (own.Last != null) world.Still(own.Last);          // 잘린 등꽃을 등지고 적이 선다
            else world.Scene("sky", 1.1f, 1.2f, 1.6f, 3f);         // 건너뛰었거나 영상이 멎었다. 얼굴 앞에서 싸우지 않게 하늘을 깐다
            own.Leave();
        }

        /// <summary>앉은 그림책(<c>제천주인공_seat_film</c>)의 자리(초) — 눈을 뜨고, 칼집을 허리에 내리고, 자세가 멎고, 칼이 반쯤 나온다.</summary>
        private const float Rouses = 0.7f, Settled = 1.95f, Poised = 2.3f, Bared = 3.45f;

        /// <summary>베어 올리는 그림책(<c>arc</c>)의 자리 — 칼이 나가고, 적을 지나고, 머리 위에 멎는다.</summary>
        private const float Sweeps = 0.13f, Leaps = 0.2f, Passes = 0.25f, Aloft = 0.42f;

        /// <summary>납검 그림책(<c>sheathe</c>)에서 칼을 휙 돌려 쥐는 자리.</summary>
        private const float Whirls = 0.88f, Enters = 1.08f, Slides = 1.2f, Glides = 1.47f, Sheathed = 2.17f, Shut = 3.25f;          // ⚠ Sheathed 는 넣는 그림책의 마지막 그림이다. 그 뒤는 빈 칸이라 끝(99)까지 보내면 칼이 반쯤 나온 채 멎는다. Shut 은 앉은 그림책에서 코등이가 칼집 입에 닿는 장이다

        private static readonly Color Wisteria = new Color(0.62f, 0.45f, 0.86f, 0.95f);

        /// <summary>한 칼의 소리. 빠르게 볼 때는 소리도 그만큼 짧아지고, 건너뛰는 중이면 한꺼번에 쏟아지지 않게 내지 않는다.</summary>
        private void Ring(string name, float volume, float pitch = 1f)
        {
            if (!skipping) Sound.Play(name, volume, pitch * (Pace > 1f ? 1.5f : 1f), 0f);
        }

        /// <summary>
        /// 처음 옷의 한 칼 — 끝까지 일어나지 않는다. 싸움터 앞에 크게 주저앉아 졸다가 눈만 뜨고, 앉은 채 한 번 베어 올린다.
        /// 칼은 적에게서 멎지 않고 지나가 머리 위에서 한 숨 머문다. 아무 일도 없다. 칼이 칼집에 다 들어가는 소리가 나고서야 적이 갈라지고, 그는 벌써 다시 존다.
        /// ⭐ 도트풍 영상이다(2026-12-25 사용자: 처음 옷은 도트, 차림은 애니메이션 · 찌르기로 멎지 말고 상단까지 베고, 잠깐 머문 뒤 넣고, 다시 잔다).
        /// </summary>
        private IEnumerator Seated(string art, Bout bout)
        {
            bool full = bout.Full;
            Sound.Still(1f, (full ? 3.2f : 1.1f) / Pace);          // 졸음에 끌려가듯 곡이 스미어 사라진다. 칼이 나갈 때쯤에는 소리가 하나씩만 남는다
            hero.Actor.transform.position = hero.Actor.Home;
            tally.Show(false);
            App.StartCoroutine(App.Stage.Mute(0.5f, 0.35f));
            App.Stage.Aim(StageShot.Shoulder(FrontFoeX()), full ? 0.5f : 0.25f);
            SeatView view = SeatView.Open(Root, App.HeroSelf, hero.Actor);
            ParticleSystem petals = Petals(App.Stage.Eye.transform, bout.Mark + new Vector3(-1.9f, 1.4f, 0f));
            CanvasGroup title = null;
            if (view != null)
            {
                view.Seat(full ? 0f : Settled - 0.35f, Poised, (full ? 1f : 1.4f) * Pace);
                if (full)
                {
                    yield return Till(() => view.At >= Rouses);
                    Sound.Play("notice", 0.35f, 0.7f, 0f);
                }
                yield return Title(art, bout.Aura, full ? 0.09f : 0.04f, made => title = made, true);
                yield return Till(() => view.At >= Settled);
                Sound.Play("sheath", 0.8f, 0.8f, 0f);
                yield return Till(() => view.Done);
                App.StartCoroutine(App.Stage.Mute(0.9f, 0.3f));          // 숨을 멈춘 사이 싸움터가 가라앉는다
                yield return Beat(full ? 0.4f : 0.1f);
                App.StartCoroutine(Fade(title, 0.12f));
            }

            // 한 칼. 세계가 옆으로 찢어지고, 칼은 적을 지나 위로 올라간다.
            yield return App.Stage.Mute(0f, 0f);
            Otherworld world = bout.World = Otherworld.Open(App.Stage, App.HeroSelf, Wisteria);
            world.Rays(2.8f, 0.9f);
            if (view != null)
            {
                view.Arc(0f, 99f, 1.1f * Pace);
                view.Zoom(1f, 0.3f);
                Ring("blade_draw", 0.9f);
                yield return Till(() => view.At >= Sweeps);
            }
            Ring("blade_sweep", 1f);
            if (view != null) yield return Till(() => view.At >= Leaps);
            App.StartCoroutine(Blaze(0.8f, 0.14f));
            Slash.Line(bout.Body, 6f, 30f, 0.07f, Color.white, 0.4f);
            App.Stage.Punch(3f);
            if (view != null)
            {
                yield return Till(() => view.At >= Passes);
                Slash.Arc(bout.Body + new Vector3(-2.6f, 0f, 0f), new Vector2(4.6f, 3.6f), -12f, 150f, 0f, 0.5f, bout.Aura, 0.5f);
                yield return Till(() => view.At >= Aloft);
            }

            // 상단에서 한 숨. 싸움터는 아무 일도 없었던 듯 그대로 있고, 떨어지던 꽃잎만 멎는다.
            world.Vanish();
            bout.World = null;
            App.StartCoroutine(App.Stage.Mute(0.6f, 0.12f));
            Slow(petals, 0.03f);
            yield return Beat(full ? 0.75f : 0.35f);
            if (view != null)
            {
                view.Sheathe(0f, Sheathed, (full ? 1.3f : 2.4f) * Pace);
                Ring("blade_lower", 1f, full ? 1f : 1.6f);
                yield return Till(() => view.At >= Whirls);
                Ring("blade_whirl", 0.9f);
                bool slow = full && Pace <= 1f;          // 첫 번째는 칼을 길게 밀어 넣는다(2026-12-25 사용자: 스르릉이 더 길게 들리게)
                if (slow)
                {
                    yield return Till(() => view.At >= Enters);
                    view.Sheathe(view.At, Sheathed, 0.62f);
                }
                yield return Till(() => view.At >= (slow ? Glides : Slides));
                Ring(slow ? "blade_slide_long" : "blade_slide", 1f, full ? 1f : 1.3f);
                yield return Till(() => view.Done);
                view.Seat(Bared, Poised, (slow ? 1.8f : 3f) * Pace);
                yield return Till(() => view.At <= Shut);
            }

            // 착. 코등이가 닿는 바로 그 장에서 난다. 한 박자의 고요가 지나고 그제야 갈라진다.
            Sound.Play("blade_click", 1f, 1f, 0f);
            yield return Beat(full ? 0.34f : 0.16f);
            if (view != null) view.Finish();
            Sever(petals);
            yield return App.Stage.Mute(0f, 0f);
            world = bout.World = Otherworld.Open(App.Stage, App.HeroSelf, Wisteria);
            world.Scene("rift", 1.5f, 1.05f, 0.8f, 1.25f);
            Slash.Line(bout.Body, 12f, 36f, 0.4f, bout.Aura, 0.8f);
            Slash.Line(bout.Body, 12f, 36f, 0.1f, Color.white, 0.6f);
            Slash.Spray(bout.Body, 7, 8f, 0.09f, bout.Aura, 0.42f);
            Otherworld.Burst(bout.Body, bout.Aura, 160, 12f);
            App.StartCoroutine(Blaze(0.9f, 0.25f));
            Sound.Play("hit_true", 1f, 0.8f);
            Ring("blade_song", 0.7f, 0.85f);
            tally.Show(true);
            if (view != null) view.Seat(Poised, 0f, (full ? 1.5f : 2.2f) * Pace);          // 적이 쓰러지는 동안 다시 존다
            bout.Blow(5);
            yield return Hold(skipping ? 0.05f : 0.18f);
            yield return Till(() => view == null || view.Done);
            Sound.Still(0f, 2.4f);
            yield return Beat(full ? 0.5f : 0.2f);
            if (view != null) view.Leave(0.3f);
            if (petals != null) Object.Destroy(petals.gameObject);
        }

        private static void Slow(ParticleSystem petals, float speed)
        {
            if (petals == null) return;
            ParticleSystem.MainModule main = petals.main;
            main.simulationSpeed = speed;
        }

        /// <summary>적과 그 사이에 등꽃잎이 드문드문 떨어진다.</summary>
        private static ParticleSystem Petals(Transform parent, Vector3 around)
        {
            GameObject fall = StageWeatherMaker.Make(StageWeather.Petals, parent);
            fall.transform.position = around + new Vector3(0f, 2.6f, 0f);
            fall.transform.rotation = Quaternion.identity;
            var petals = fall.GetComponent<ParticleSystem>();
            ParticleSystem.MainModule main = petals.main;
            main.startColor = new ParticleSystem.MinMaxGradient(Wisteria, Color.Lerp(Wisteria, Color.white, 0.4f));
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.11f);
            ParticleSystem.ShapeModule shape = petals.shape;
            shape.scale = new Vector3(9f, 1f, 2.4f);
            petals.Play();
            return petals;
        }

        /// <summary>떨어지던 꽃잎이 칼이 지난 자리에서 위아래로 갈라진다.</summary>
        private static void Sever(ParticleSystem petals)
        {
            if (petals == null) return;
            Slow(petals, 1f);
            var all = new ParticleSystem.Particle[petals.particleCount];
            int count = petals.GetParticles(all);
            float middle = petals.transform.position.y - 2.9f;
            for (int i = 0; i < count; i++)
            {
                float side = all[i].position.y > middle ? 1f : -1f;
                all[i].velocity = new Vector3(Random.Range(0.6f, 2.4f), side * Random.Range(1.2f, 3.2f), 0f);
            }
            petals.SetParticles(all, count);
        }

        /// <summary>
        /// 벤 뒤의 고요. 배경에는 벤 자세로 멎은 그가 크게 서 있고, 적은 그 칼끝에 놓인다. 한 박자 뒤에 칼이 지난 자리로 가는 금이 간다.
        /// 그가 이미 화면에 크게 있으므로 작은 몸은 세우지 않는다.
        /// </summary>
        private IEnumerator Stillness(Bout bout)
        {
            hero.Actor.transform.position = hero.Actor.Home;
            bool drawn = bout.World.Resting;
            if (!drawn)          // 건너뛰었거나 영상이 멎었다
            {
                hero.Actor.gameObject.SetActive(true);
                Do(DotAct.Final, 0.9f, bout.At(-1.5f, 0f), bout.At(-1.3f, 0f), true, 0.3f, 0.45f);
            }
            Vector3 seen = bout.Mark + new Vector3(drawn ? -2.7f : 0f, 1.0f, 0f);
            App.Stage.Aim(StageShot.Orbit(seen, 0f, 0f, 6.4f), 0f);
            App.Stage.Aim(StageShot.Orbit(seen, 0f, 0f, 6.0f), 0.9f);
            yield return Beat(0.5f);
            Slash.Line(bout.Body, 1f, 34f, 0.05f, Color.white, 0.5f);
            Sound.Play("swish_quick", 0.9f, 1.3f, 0f);
            yield return Beat(0.16f);
            Slash.Line(bout.Body, 1f, 34f, 0.36f, bout.Aura, 0.7f);
            Otherworld.Burst(bout.Body, bout.Aura, 140, 9f);
            App.StartCoroutine(Blaze(0.8f, 0.35f));
        }
    }
}
