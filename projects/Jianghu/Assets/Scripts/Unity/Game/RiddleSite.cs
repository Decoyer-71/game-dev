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
            if (!Riddle.IsSolved(app.State) && !Riddle.IsRead(app.State)) clue = Beacon.Raise(root, FieldView.World(Riddle.ClueAt) + new Vector3(0f, 0f, 1.05f), new Color(0.55f, 0.95f, 0.85f), 3.4f, 0.5f);
        }

        /// <summary>실마리 위의 빛. 읽고 나면 걷힌다.</summary>
        private Beacon clue;

        /// <summary>실마리를 읽는다.</summary>
        public string Read()
        {
            Riddle.Study(app.State);
            if (clue != null) Object.Destroy(clue.gameObject);
            clue = null;
            return Riddle.Clue;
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
                say(Riddle.IsRead(app.State) ? "불이 모두 꺼졌다. 차례가 틀렸다. " + Riddle.ClueName + "의 글을 다시 떠올렸다.\n" + Riddle.Clue : "불이 모두 꺼졌다. 정해진 차례가 있는 모양이다. 근처의 " + Riddle.ClueName + "에 실마리가 있을 듯하다.");
                yield break;
            }
            Sound.Play("surge", 0.5f, 1.2f + lit.Count * 0.08f);
            for (int i = 0; i < fires.Length; i++) Show(i);
            if (turn != RiddleTurn.Solved)
            {
                if (!Riddle.IsRead(app.State) && lit.Count == 1) say("돌등에 불이 붙었다. 등 밑에 작은 글씨가 있다. '" + Riddle.ClueName + "에 새긴 뜻대로 밝히라.'");
                yield break;
            }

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
