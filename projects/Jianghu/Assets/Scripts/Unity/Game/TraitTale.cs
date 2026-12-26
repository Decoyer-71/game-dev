using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 특성을 처음 얻는 순간. 그 사람의 짧은 장면(<c>Story/ch59.txt</c>)이 무대에서 벌어지고, 끝에 특성이 공개된다(<see cref="TraitReveal"/>).
    /// 여럿이면 하나씩 잇는다. 한 번 건너뛰면 남은 것까지 모두 넘어간다. 하나뿐이거나 마지막이면 장면만 넘기고 공개는 본다.
    /// </summary>
    internal static class TraitTale
    {
        /// <summary>열려 있던 화면들을 치우고 보여 준 뒤 그대로 되돌린다.</summary>
        public static IEnumerator Play(GameApp app, Trainee who, IReadOnlyList<Trait> traits)
        {
            var hidden = new List<GameObject>();
            yield return app.Cover(0.25f);
            foreach (Transform each in app.Screen) if (each.gameObject.activeSelf) { hidden.Add(each.gameObject); each.gameObject.SetActive(false); }
            Transform things = app.Stage.transform.Find("Things");              // 마을의 짐승과 불빛. 마을로 돌아가면 새로 놓인다
            if (things != null) things.gameObject.SetActive(false);

            for (int i = 0; i < traits.Count; i++)
            {
                bool last = i == traits.Count - 1;
                var skip = new Skip();
                StoryScene scene = app.Library.TaleOf(traits[i].Name, who.Mate);
                if (scene != null) yield return Scene(app, scene, who.Mate == null && traits[i].Name != Blossom.Triune, skip);
                if (skip.Asked && !last) break;

                var reveal = new TraitReveal(app, who, traits[i]);
                reveal.Uncovering = () =>
                {
                    if (last || reveal.Skipped) Restore(hidden);
                    else app.StartCoroutine(app.Cover(0f));                     // 다음 장면이 무대를 차릴 동안 어둡게 둔다
                };
                yield return reveal.Run();
                reveal.Close();
                if (reveal.Skipped) break;
            }
            Restore(hidden);
            if (app.Dark) yield return app.Uncover(0.3f);
        }

        /// <summary>방금 끝난 이야기에서 봉인이 풀렸으면 그 특성을 공개한다. 장면은 이야기가 이미 보여 주었다. 막은 있던 대로 둔다.</summary>
        public static IEnumerator Freed(GameApp app)
        {
            Trait freed = app.Library.TakeFreed(app.State);
            if (freed == null) yield break;
            bool dark = app.Dark;
            if (!dark) yield return app.Cover(0.25f);
            var reveal = new TraitReveal(app, Trainee.Me(app), freed);
            reveal.Uncovering = () => { if (dark) app.StartCoroutine(app.Cover(0f)); };
            yield return reveal.Run();
            reveal.Close();
        }

        private sealed class Skip { public bool Asked, Over; }

        /// <summary>장면 하나를 무대에서 벌인다. 막이 내린 채 시작하고 내린 채 끝난다.</summary>
        /// <param name="past">그 사람의 지난 일. 그때 입던 옷(처음 옷)으로 선다.</param>
        private static IEnumerator Scene(GameApp app, StoryScene scene, bool past, Skip skip)
        {
            Protagonist hero = app.Library.HeroOf(app.State);
            Outfit worn = hero.WornBy(app.State);
            if (past) hero.Wear(app.State, null);
            app.StartCoroutine(Watch(app, skip));
            yield return new StoryPlayer(app, scene).Run();
            skip.Over = true;
            if (past) hero.Wear(app.State, worn);
            app.Stage.ClearActors();
        }

        /// <summary>이야기의 건너뛰기를 엿본다. 누른 것은 이야기가 쓰고, 여기서는 눌렀다는 것만 적는다.</summary>
        private static IEnumerator Watch(GameApp app, Skip skip)
        {
            Button button = null;
            while (!skip.Over)
            {
                if (button == null)
                    foreach (Button each in app.Screen.GetComponentsInChildren<Button>(true))
                        if (each.name == "SkipTalk") { button = each; button.onClick.AddListener(() => skip.Asked = true); }
                if (button != null && button.gameObject.activeInHierarchy && (Input.GetKeyDown(KeyCode.Escape) || Press.Tapped == KeyCode.Escape)) skip.Asked = true;
                yield return null;
            }
        }

        private static void Restore(List<GameObject> hidden)
        {
            foreach (GameObject each in hidden) if (each != null) each.SetActive(true);
            hidden.Clear();
        }
    }
}
