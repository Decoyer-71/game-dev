using System.Collections;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial.Morphemes;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>싸움이 열릴 때 켜진 세트의 이름을 잠깐 띄운다. 아무 세트도 켜지지 않았으면 아무것도 하지 않는다.</summary>
    internal sealed class FormationBanner : MonoBehaviour
    {
        private const float Stay = 2.4f, Fade = 0.35f, Tall = 78f;

        /// <summary>우리 편이 설 자리(옆, 깊이). 뒷줄은 앞줄보다 확실히 뒤에 선다. 편성이 없는 싸움이면 원래 자리 그대로다.</summary>
        /// <param name="member">0 이 나, 그 뒤가 동료다.</param>
        /// <param name="usual">편성이 없을 때 서던 자리.</param>
        public static Vector2 SpotOf(CombatResolver.LiveBattle battle, int member, Vector2 usual)
        {
            if (battle.Formation == null) return usual;
            BattleRow row = battle.OurRow(member);
            int ahead = 0;                                   // 같은 줄에 먼저 선 사람 수 — 겹쳐서 가려지지 않게 그만큼 비켜선다
            for (int i = 0; i < member; i++) if (battle.OurRow(i) == row) ahead++;
            return new Vector2((row == BattleRow.Front ? -2.05f : -3.75f) - 0.75f * ahead, member == 0 ? 0f : member == 1 ? 0.8f : -0.6f);
        }

        /// <summary>뒷줄에 선 적이 더 물러설 거리(옆).</summary>
        public static float FoeStep(CombatResolver.LiveBattle battle, int foe) => battle.Formation == null || battle.FoeRow(foe) == BattleRow.Front ? 0f : 0.6f;

        public static void Show(Transform parent, CombatResolver.LiveBattle battle)
        {
            if (battle.Formation == null || battle.Formation.Sets.Count == 0) return;
            GameObject group = InkUi.Group(parent, "FormationBanner");
            InkUi.Pin(group, 0f, 1f, 24, -262, 520, battle.Formation.Sets.Count * Tall, 0f, 1f);
            for (int i = 0; i < battle.Formation.Sets.Count; i++)
            {
                LitSet set = battle.Formation.Sets[i];
                Shard slab = InkUi.Panel(group.transform, "Lit " + set.Name, 0.9f, Cut.Slab);
                InkUi.Pin(slab.gameObject, 0f, 1f, 0, -i * Tall, 430, Tall - 8f, 0f, 1f);
                Text name = InkUi.Label(slab.transform, "Name", set.Name, 25, InkUi.Gold, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 0.5f, 24, 0, 260, 40, 0f, 0.5f);
                Text rule = InkUi.Label(slab.transform, "Rule", FormationRule.NameOf(set.Rule), 21, InkUi.Jade, TextAnchor.MiddleRight, true);
                InkUi.Pin(rule.gameObject, 1f, 0.5f, -26, 0, 130, 36, 1f, 0.5f);
            }
            group.AddComponent<FormationBanner>();
        }

        private IEnumerator Start()
        {
            CanvasGroup veil = gameObject.AddComponent<CanvasGroup>();
            veil.blocksRaycasts = false;
            for (float t = 0f; t < Fade; t += Time.unscaledDeltaTime) { veil.alpha = t / Fade; yield return null; }
            veil.alpha = 1f;
            yield return new WaitForSecondsRealtime(Stay);
            for (float t = Fade; t > 0f; t -= Time.unscaledDeltaTime) { veil.alpha = t / Fade; yield return null; }
            Destroy(gameObject);
        }
    }
}
