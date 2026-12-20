using UnityEngine;

namespace Jianghu.Unity
{
    /// <summary>
    /// **무기를 손 본에 쥐여 준다.** 규칙은 전부 <see cref="WeaponGripProfile"/> 에 있고
    /// 여기는 그걸 적용하기만 한다.
    ///
    /// ⚠ 무기는 손 본의 **자식**이 되므로 애니메이션을 저절로 따라간다. 클립을 새로
    ///   붙이거나 바꿔도 이 코드는 손댈 일이 없다.
    ///
    /// ⚠⚠ **본 사슬 스케일을 반드시 상쇄한다.** 이 리그는 <c>RightHand.lossyScale = 0.01</c>
    ///   이라 <c>localScale = 0.52</c> 를 그대로 주면 월드에서 0.005 — **1cm 짜리 검**이 된다.
    ///   2026-12-20 에 실제로 밟았고, 증상이 *"검이 아예 안 보인다"* 라 원인이 안 보였다.
    /// </summary>
    public sealed class WeaponSocket : MonoBehaviour
    {
        [SerializeField] private WeaponGripProfile profile;

        /// <summary>깨어날 때 자동으로 쥐여 줄 무기. 비워 두면 아무것도 안 한다.</summary>
        [SerializeField] private GameObject weaponPrefab;

        private GameObject current;

        /// <summary>지금 쥐고 있는 무기 인스턴스. 없으면 null.</summary>
        public GameObject Current { get { return current; } }

        private void Awake()
        {
            if (weaponPrefab != null) Equip(weaponPrefab);
        }

        /// <summary>무기를 바꿔 쥔다. 들고 있던 것은 버린다.</summary>
        public GameObject Equip(GameObject weapon)
        {
            Unequip();
            current = Attach(transform, weapon, profile);
            return current;
        }

        public void Unequip()
        {
            if (current == null) return;
            if (Application.isPlaying) Destroy(current); else DestroyImmediate(current);
            current = null;
        }

        /// <summary>
        /// <paramref name="root"/> 아래에서 손 본을 찾아 <paramref name="weapon"/> 을 쥐여 준다.
        /// 컴포넌트 없이도 쓸 수 있게 static 으로 둔다 — 에디터 도구와 미리보기가 같은 경로를 탄다.
        /// </summary>
        /// <returns>붙인 인스턴스. 본을 못 찾으면 null 을 돌려주고 경고를 남긴다.</returns>
        public static GameObject Attach(Transform root, GameObject weapon, WeaponGripProfile profile)
        {
            if (root == null || weapon == null) return null;
            if (profile == null)
            {
                Debug.LogWarning("WeaponSocket: WeaponGripProfile 이 없다. 무기를 붙이지 않는다.");
                return null;
            }

            Transform hand = FindBone(root, profile.handBoneName);
            if (hand == null)
            {
                Debug.LogWarning("WeaponSocket: 본 '" + profile.handBoneName + "' 을 "
                               + root.name + " 아래에서 못 찾았다.");
                return null;
            }

            GameObject inst = Instantiate(weapon);
            inst.name = weapon.name;
            inst.transform.SetParent(hand, false);

            // ⚠⚠ 본 사슬 스케일 상쇄 — 위 주석 참조
            float boneScale = Mathf.Abs(hand.lossyScale.x);
            if (boneScale < 1e-6f) boneScale = 1f;
            float localScale = profile.weaponWorldScale / boneScale;
            inst.transform.localScale = Vector3.one * localScale;

            // 무기의 날 축을 손 본의 날 축에 맞춘다
            Quaternion align = Quaternion.FromToRotation(
                profile.weaponBladeAxisLocal.normalized,
                profile.bladeAxisInBone.normalized);
            inst.transform.localRotation = align * Quaternion.Euler(profile.extraEuler);

            // 무기의 "쥐는 지점" 이 주먹 구멍에 오도록 민다.
            // 쥐는 지점은 날 축의 **반대** 방향으로 weaponGripAlongAxis 만큼 떨어져 있다.
            Vector3 gripOffsetLocal = -profile.weaponBladeAxisLocal.normalized
                                    * profile.weaponGripAlongAxis * localScale;
            inst.transform.localPosition = profile.gripCenterInBone
                                         - inst.transform.localRotation * gripOffsetLocal;
            return inst;
        }

        /// <summary>이름으로 본을 찾는다. ⚠ 먼저 만나는 것을 쓴다 — 리그에 동명 본이 없다고 본다.</summary>
        public static Transform FindBone(Transform root, string boneName)
        {
            if (root.name == boneName) return root;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
                if (all[i].name == boneName) return all[i];
            return null;
        }
    }
}
