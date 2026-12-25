using System.Collections;
using Jianghu.Unity.Stage;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 은휴의 절초 — 단 한 칼. 여러 번 베지 않고 소리치지도 않는다. 졸던 사람이 눈을 뜨고, 이름이 찍히고, 한 번 벤다.
    /// ⚠⚠ 2026-12-25 — 온몸의 하품 → 얼굴 → 다시 온몸으로 오갔더니 두 번 졸고 두 번 깨어 흐름이 끊겼다. 되돌아가지 않는다: 얼굴 한 번, 칼 한 번.
    /// 제 모습을 담은 영상(<c>Cutin/Schools/모습.mp4</c>)에 <c>한칼</c> 이라고 적은 주인공이 이 길로 간다. 문파의 영상 대신 제 칼을 보인다.
    /// </summary>
    internal sealed partial class BattleScreen
    {
        /// <summary>영상에서 칼을 뽑기 시작하는 자리(초). 그 앞의 하품은 얼굴 영상이 대신한다.</summary>
        private const float Drawn = 2.2f;

        /// <summary>눈을 뜨고, 이름이 찍히고, 벤다. 이름은 칼이 나가기 전에 걷힌다 — 한 칼을 글자가 가리지 않는다.</summary>
        private IEnumerator Single(string art, Color aura, bool full, Otherworld world, SchoolFilm own)
        {
            CanvasGroup title = null;
            hero.Actor.gameObject.SetActive(false);          // 큰 얼굴 앞에 작은 몸이 겹치지 않는다
            if (full && world.Faced)
            {
                App.Stage.Aim(StageShot.Corner, 0f);
                Reel film = world.Film(0.1f, 4.4f, 1.12f * Pace, 1.02f, 1.12f);
                yield return Till(() => film.At >= 1.18f);
                App.Stage.Punch(2f);
                Sound.Play("blade_song", 0.8f, 1.2f, 0f);
                yield return Till(() => film.At >= 1.6f);
                yield return Title(art, aura, 0.09f, made => title = made);
                yield return Till(() => film.At >= 2.95f);
                App.StartCoroutine(Fade(title, 0.15f));
                App.StartCoroutine(own.Play(Drawn, 4.9f, 1.05f * Pace, 0.1f, Skipped));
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

        /// <summary>
        /// 벤 뒤의 고요. 배경에는 벤 자세로 멎은 그가 크게 서 있고, 적은 그 칼끝에 놓인다. 한 박자 뒤에 칼이 지난 자리로 가는 금이 간다.
        /// 그가 이미 화면에 크게 있으므로 작은 몸은 세우지 않는다.
        /// </summary>
        private IEnumerator Stillness(Bout bout)
        {
            hero.Actor.transform.position = hero.Actor.Home;
            bool drawn = bout.World.Resting;
            if (!drawn)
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
