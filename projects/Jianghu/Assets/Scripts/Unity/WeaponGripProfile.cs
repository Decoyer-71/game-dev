using UnityEngine;

namespace Jianghu.Unity
{
    /// <summary>
    /// **무기를 손에 어떻게 쥐는가** 를 담는 자료. 캐릭터 한 종류에 하나씩 둔다.
    ///
    /// ⚠⚠ **왜 자료로 빼는가** — 값이 전부 **그 캐릭터 메시의 실측치**다. 코드에 박으면
    ///   캐릭터가 둘이 되는 순간 갈라진다. 그리고 <see cref="gripCenterInBone"/> 은
    ///   에디터 쪽 <c>FistBuilder</c> 가 **메시에서 계산해 여기에 써 넣는다** — 손가락이
    ///   감는 고리의 중심과 칼자루가 어긋나면 안 되므로 출처가 하나여야 한다.
    ///
    /// ⚠⚠ **단위에 주의.** <see cref="gripCenterInBone"/> 은 손 본의 **로컬 좌표**이고,
    ///   이 리그는 본 사슬에 0.01 스케일이 들어 있어서 **월드의 1/100** 이다
    ///   (실측 <c>RightHand.lossyScale = 0.01</c>, 2026-12-20). 그래서 11 은 11cm 다.
    ///   자식으로 붙이는 무기의 <c>localScale</c> 도 그만큼 **나눠서** 올려야 한다
    ///   — 안 그러면 검이 1cm 가 되어 안 보인다. 실제로 그렇게 됐었다.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponGrip", menuName = "Jianghu/Weapon Grip Profile")]
    public sealed class WeaponGripProfile : ScriptableObject
    {
        [Header("손")]
        /// <summary>무기를 매다는 본 이름. Meshy 리그는 Mixamo 규격이라 <c>RightHand</c> 다.</summary>
        public string handBoneName = "RightHand";

        /// <summary>
        /// 손가락이 감는 **고리의 중심** (손 본 로컬). 칼자루 한가운데가 여기 와야 한다.
        /// ⚠ 기본값은 정파 검객 실측 (2026-12-20). 손목이 아니라 **주먹 구멍**이다 —
        ///   처음에 손목(0,11,0)에 뒀더니 칼이 고리 바깥에 떠 있었다.
        /// </summary>
        public Vector3 gripCenterInBone = new Vector3(3.39f, 12.00f, 1.38f);

        /// <summary>
        /// 날이 뻗어 나가는 방향 (손 본 로컬).
        /// ⚠⚠ **엄지 쪽이다.** 이 메시의 엄지 로브는 본 로컬 z 4.0~6.0 에 있으므로 <c>+Z</c>.
        ///   반대(<c>-Z</c>)로 두면 날이 새끼손가락 쪽으로 나가 **역수(逆手) 그립**이 된다 —
        ///   실제로 그렇게 내놨다가 사용자가 잡았다. **축이 아니라 엄지 위치로 정한다.**
        /// </summary>
        public Vector3 bladeAxisInBone = Vector3.forward;

        [Header("무기")]
        /// <summary>무기 메시에서 날이 향하는 로컬 축. Rodin 출력은 날이 <c>-Y</c> 였다.</summary>
        public Vector3 weaponBladeAxisLocal = Vector3.down;

        /// <summary>
        /// 무기 메시 로컬에서 **주먹이 쥐는 지점** 을 <see cref="weaponBladeAxisLocal"/> 의
        /// 반대 방향으로 잰 거리.
        /// ⚠ 정파 검객의 검 실측: 날끝 −0.94 · 가드 +0.39~+0.58 · 자루 +0.58~+0.86 · 술 +0.86~.
        ///   0.76 은 자루의 가드 쪽이 아니라 **가운데 쪽**이다 — 0.70 이면 주먹이 가드에 몰린다.
        /// </summary>
        public float weaponGripAlongAxis = 0.76f;

        /// <summary>무기의 **월드** 크기 배율. 본 스케일은 아래 Attach 가 알아서 상쇄한다.</summary>
        public float weaponWorldScale = 0.52f;

        /// <summary>손목 각도 미세 조정(도). 보통 0 이면 된다.</summary>
        public Vector3 extraEuler = Vector3.zero;
    }
}
