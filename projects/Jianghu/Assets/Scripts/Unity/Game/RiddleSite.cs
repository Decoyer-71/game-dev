using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>땅 위에 놓인 수수께끼 한 벌. 돌등의 불을 켜고 끄고, 다 풀리면 산이 울린다. 규칙은 <see cref="Riddle"/> 이 안다.</summary>
    internal sealed class RiddleSite
    {
        private const float DishHeight = 1.5f;

        private readonly GameApp app;
        private readonly HashSet<int> lit = new HashSet<int>();
        private readonly GameObject[] fires;
        private Transform root;

        public Riddle Riddle { get; }

        public RiddleSite(GameApp app, Riddle riddle)
        {
            this.app = app;
            Riddle = riddle;
            fires = new GameObject[riddle.Stones.Count];
            if (riddle.IsSolved(app.State)) for (int i = 0; i < fires.Length; i++) lit.Add(i);
        }

        /// <summary>불을 지금 상태대로 다시 붙인다. 땅을 새로 폈을 때 부른다.</summary>
        public void Raise(Transform under)
        {
            root = under;
            for (int i = 0; i < fires.Length; i++) Show(i, true);
        }

        private void Show(int i, bool anew = false)
        {
            bool on = lit.Contains(i);
            if (!anew && on == (fires[i] != null)) return;
            if (fires[i] != null) Object.Destroy(fires[i]);
            fires[i] = null;
            if (!on) return;
            Riddle.Stone stone = Riddle.Stones[i];
            fires[i] = Beacon.Raise(root, FieldView.World(stone.At) + new Vector3(0f, DishHeight, 1.05f), StageMood.Hex(stone.Hue), 1.5f, 0.34f).Flame().gameObject;
        }

        /// <summary>돌 하나를 건드린다. 화면에 띄울 한 줄을 돌려준다.</summary>
        public IEnumerator Touch(int stone, System.Action<string> say)
        {
            if (!Riddle.Takes(app.State)) { Sound.Play("cancel", 0.6f); say("불씨가 붙었다가 이내 꺼졌다. 해가 떠 있는 동안에는 붙지 않는 불인 듯하다."); yield break; }
            RiddleTurn turn = Riddle.Touch(app.State, lit, stone);
            if (turn == RiddleTurn.Wrong)
            {
                Sound.Play("cancel", 0.9f);
                for (int i = 0; i < fires.Length; i++) Show(i);
                app.Stage.Shake(0.04f);
                say("바람도 없는데 불이 모두 꺼졌다. 차례가 틀렸다.");
                yield break;
            }
            Sound.Play("surge", 0.5f, 1.2f + lit.Count * 0.08f);
            for (int i = 0; i < fires.Length; i++) Show(i);
            if (turn != RiddleTurn.Solved) yield break;

            yield return new WaitForSeconds(0.7f);
            Sound.Play("stone_gate", 1f);
            Sound.Play("quake", 0.7f);
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                app.Stage.Shake(0.05f * (1f - t / 2.2f));
                yield return null;
            }
            app.Announce(new[] { "숨은 길 발견   " + Riddle.Opens });
        }
    }
}
