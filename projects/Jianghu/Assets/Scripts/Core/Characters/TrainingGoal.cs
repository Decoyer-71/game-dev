using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Characters
{
    /// <summary>
    /// **수련 목표의 종류.** 플레이어는 세션 수를 세지 않고 *"어디까지 갈지"* 를 고른다
    /// (2026-12-18 사용자 확정: *"목표 단위로 가는게 맞고"*).
    ///
    /// ⚠⚠ **왜 셋인가** — 2026-12-17 확정(*"함께 올려야지"*) 때문에 *"만숙까지"* 의 **대상이 갈린다.**
    ///   무공 만숙과 주병 만숙은 필요 세션이 다르다(예: 정파 무공 143 · 검 250).
    /// </summary>
    public enum TrainingGoalKind
    {
        /// <summary>다음 성까지. ⚠ 10성이면 갈 곳이 없다.</summary>
        NextStage = 0,

        /// <summary>그 무공의 숙련 상한(10성)까지.</summary>
        ArtMastery = 1,

        /// <summary>주병 유형 숙달의 만숙까지. ⚠ 주병과 같은 유형의 공격 무공에서만 의미가 있다.</summary>
        WeaponMastery = 2,
    }

    /// <summary>
    /// **어느 슬롯을 어디까지 수련할 것인가.**
    ///
    /// ⚠ 슬롯을 함께 받는 이유는 장착이 **종류당 1개**이기 때문이다(정의서 §0-1) —
    ///   슬롯 하나가 곧 무공 하나를 가리킨다.
    /// </summary>
    public struct TrainingGoal
    {
        public TrainingGoal(ArtKind slot, TrainingGoalKind kind)
        {
            Slot = slot;
            Kind = kind;
        }

        public ArtKind Slot { get; }

        public TrainingGoalKind Kind { get; }

        public static TrainingGoal NextStage(ArtKind slot)
        {
            return new TrainingGoal(slot, TrainingGoalKind.NextStage);
        }

        public static TrainingGoal ArtMastery(ArtKind slot)
        {
            return new TrainingGoal(slot, TrainingGoalKind.ArtMastery);
        }

        public static TrainingGoal WeaponMastery(ArtKind slot)
        {
            return new TrainingGoal(slot, TrainingGoalKind.WeaponMastery);
        }
    }
}
