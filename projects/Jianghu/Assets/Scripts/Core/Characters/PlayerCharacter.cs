using System;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Characters
{
    /// <summary>
    /// **플레이어가 조종하는 인물.** 성향 · 주병 · 장착 무공 · 유형 숙달을 한 몸에 들고,
    /// **수련으로 그것들을 함께 올린다.**
    ///
    /// ⚠⚠ **왜 Core 에 있는가** — 수련이 무엇을 올리는지는 **게임 규칙**이다(프로젝트 §1-1).
    ///   화면은 이 클래스를 부르기만 하고 규칙을 갖지 않는다. 그래야 `dotnet test` 가 닿는다.
    ///
    /// ⚠ **문파·제자는 여기 없다.** `Disciple`·`Npc` 가 아직 0 파일이고(2026-12-16 실측),
    ///   이 단계의 범위는 *"캐릭터 생성 및 전투 경험까지"* 다(2026-12-18 사용자 지시).
    /// </summary>
    public sealed class PlayerCharacter
    {
        private readonly Dictionary<Discipline, DisciplineMastery> masteries =
            new Dictionary<Discipline, DisciplineMastery>();

        private LearnedArt attack;
        private LearnedArt inner;
        private LearnedArt movement;

        /// <param name="name">인물 이름.</param>
        /// <param name="alignment">성향. **곡선의 모양 자체가 여기서 갈린다**(<see cref="AlignmentCurve"/>).</param>
        /// <param name="mainWeapon">주병 — 사람에게 딸린 무기 축(`disciple-inheritance-loop.md` D6).</param>
        public PlayerCharacter(string name, Alignment alignment, Discipline mainWeapon)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("이름은 비어 있을 수 없다.", nameof(name));
            if (mainWeapon.IsSupport())
            {
                throw new ArgumentException(
                    "내공·경공은 무기가 아니므로 주병이 될 수 없다.", nameof(mainWeapon));
            }

            Name = name;
            Alignment = alignment;
            MainWeapon = mainWeapon;
            Stats = CharacterStats.Starting();

            // 주병 숙달은 처음부터 자리를 잡아 둔다 — 0 이어도 존재해야 전투가 읽는다.
            masteries[mainWeapon] = new DisciplineMastery(mainWeapon);
        }

        public string Name { get; }

        public Alignment Alignment { get; }

        /// <summary>주병. ⚠ **전향 가능 여부는 미정이다**(`disciple-inheritance-loop.md:392`).</summary>
        public Discipline MainWeapon { get; }

        public CharacterStats Stats { get; }

        /// <summary>지금까지 쓴 수련 세션의 총합. ⚠ **운명 환산은 여기 없다** — 행동별 단가가 미정이다(정의서 `:1155` ①).</summary>
        public int TotalSessions { get; private set; }

        /// <summary>공격 슬롯. 종류당 1개다(정의서 §0-1).</summary>
        public LearnedArt Attack => attack;

        public LearnedArt Inner => inner;

        public LearnedArt Movement => movement;

        /// <summary>주병의 유형 숙달.</summary>
        public DisciplineMastery MainWeaponMastery => masteries[MainWeapon];

        /// <summary>
        /// 무공을 장착한다. **종류당 1개**이므로 같은 종류를 넣으면 **갈아 끼운다**(정의서 §0-1).
        ///
        /// ⚠ 이미 익힌 무공을 다시 장착하면 **숙련이 유지된다** — `LearnedArt` 를 새로 만들지 않는다.
        ///   그래서 *"뺐다 끼우면 수련이 날아간다"* 가 일어나지 않는다.
        /// </summary>
        public void Equip(LearnedArt art)
        {
            if (art == null) throw new ArgumentNullException(nameof(art));

            switch (art.Art.Kind)
            {
                case ArtKind.Attack: attack = art; break;
                case ArtKind.Internal: inner = art; break;
                case ArtKind.Movement: movement = art; break;
                default: throw new ArgumentOutOfRangeException(nameof(art), "알 수 없는 무공 종류다.");
            }
        }

        /// <summary>카탈로그의 무공을 이 인물의 성향으로 익혀 장착한다.</summary>
        public LearnedArt Learn(MartialArt art)
        {
            if (art == null) throw new ArgumentNullException(nameof(art));

            var learned = new LearnedArt(art, 0, Alignment);
            Equip(learned);
            return learned;
        }

        /// <summary>
        /// **목표 단위 수련** — 세션을 하나씩 쌓지 않고 **목표까지 한 번에 간다**
        /// (2026-12-18 사용자 확정: *"목표 단위로 가는게 맞고"*).
        ///
        /// ⚠⚠ **운명 비용은 여기서 다루지 않는다.** 행동별 단가와 소비 시점이 미정이고
        ///   (정의서 `:1155` ①③), *"모자랄 때 갈 수 있는 데까지"* 는 **기각됐다** — 버튼 한 번으로
        ///   교착(`:1152`)에 이르는 경로가 되기 때문이다. 비용은 단가가 정해진 뒤에 붙인다.
        /// </summary>
        /// <returns>실제로 들어간 세션 수. 이미 목표에 있으면 0.</returns>
        public int TrainTo(TrainingGoal goal)
        {
            LearnedArt target = SlotOf(goal.Slot);
            if (target == null) return 0;

            int needed = SessionsNeeded(goal);
            if (needed <= 0) return 0;

            target.Train(needed);
            TotalSessions += needed;

            // ⭐⭐ **한 번의 수련이 무공 숙련과 유형 숙달을 함께 올린다**
            //   (2026-12-17 사용자 확정: *"함께 올려야지"*).
            // ⚠ **비율은 확정되지 않았다** — 여기서는 1:1 로 둔다. 사용자는 비율을 말하지 않았고,
            //   비율을 정하는 것은 새 수치이므로 §5-C 대상이다(정의서 *"새 미정 — 「함께」가 1:1 인가 비율인가"*).
            // ⚠ **주병과 유형이 같을 때만 올린다.** 비주병 무공이 숙달을 올리는지는 미정이고
            //   (D6 는 `LearnedArt` 는 막는데 `DisciplineMastery` 는 막지 않는다 — `:195`·`:412`),
            //   둘 중 **덜 주는 쪽**을 골랐다. 틀렸다면 나중에 푸는 쪽이 쉽다.
            Discipline discipline = target.Art.Discipline;
            if (!discipline.IsSupport() && discipline == MainWeapon)
            {
                masteries[discipline].Train(needed);
            }

            return needed;
        }

        /// <summary>
        /// 그 목표까지 **몇 세션이 남았는가.** 화면이 누르기 전에 보여 주려고 쓴다.
        ///
        /// ⚠⚠ **`SessionsToReach` 의 역함수 오차를 피해 간다** — 숙련 1~100 전수 대조에서
        ///   **정파 숙련 63 이 1 모자라게** 멈추고 21·42·84 가 1 과다였다(2026-12-18).
        ///   성 목표(10·20…100)와 만숙은 **세 성향 전부 통과**하므로 여기서는 그 둘만 쓴다.
        ///   ⛔ **임의 숙련을 목표로 받게 되면 그때 테스트로 먼저 박는다.**
        /// </summary>
        public int SessionsNeeded(TrainingGoal goal)
        {
            LearnedArt target = SlotOf(goal.Slot);
            if (target == null) return 0;

            switch (goal.Kind)
            {
                case TrainingGoalKind.NextStage:
                {
                    // ⚠ 10성이면 더 갈 곳이 없다 — `ProficiencyForStage(11)` 이 10성으로 clamp 되므로
                    //   막지 않으면 "이미 도달" 로 보이는 0 이 아니라 **엉뚱한 0** 이 나온다.
                    if (target.Stage >= MartialStage.MaxStage) return 0;

                    int wanted = MartialStage.ProficiencyForStage(target.Stage + 1);
                    return Remaining(target, AlignmentCurve.SessionsToReach(target.EffectiveAlignment, wanted));
                }

                case TrainingGoalKind.ArtMastery:
                    return Remaining(target, AlignmentCurve.SessionsToMaster(target.EffectiveAlignment));

                case TrainingGoalKind.WeaponMastery:
                {
                    // ⚠ 주병 만숙은 **주병과 같은 유형의 공격 무공을 수련해야** 올라간다(위 TrainTo 주석).
                    if (target.Art.Discipline != MainWeapon) return 0;

                    DisciplineMastery mastery = masteries[MainWeapon];
                    int remain = DisciplineCurve.SessionsToMaster(MainWeapon) - mastery.TrainingSessions;
                    return remain < 0 ? 0 : remain;
                }

                default:
                    throw new ArgumentOutOfRangeException(nameof(goal), "알 수 없는 수련 목표다.");
            }
        }

        /// <summary>
        /// **그 목표까지 수련하면 실제로 몇 성이 되는가.** 화면의 이름표가 거짓말하지 않게 하려고 쓴다.
        ///
        /// ⚠⚠ **목표를 넘어서는 경우가 실재한다** (2026-12-18 전수 측정) — **사파 5성 하나**다.
        ///   학습률 1.60 이라 필요 세션 32 가 숙련 51 을 만들고, 그것은 이미 **6성**이다.
        ///   정파·마도는 2~10성 전부 정확히 맞는다.
        ///   ⇒ 모자라는 것이 아니라 **더 가는 것**이라 손해는 없지만, 버튼에 *"5성까지"* 라고 쓰면
        ///     **표기가 틀린다.** 그래서 화면은 목표가 아니라 **이 값**을 찍는다.
        ///   ⚠ 이것이 §1-0 의 *"이름과 실제 동작이 일치하는가"* 와 같은 선이다.
        /// </summary>
        public int StageAfter(TrainingGoal goal)
        {
            LearnedArt target = SlotOf(goal.Slot);
            if (target == null) return 0;

            int sessions = target.TrainingSessions + SessionsNeeded(goal);
            return MartialStage.StageOf(
                AlignmentCurve.ProficiencyFor(target.EffectiveAlignment, sessions));
        }

        /// <summary>장착한 것으로 대전자를 만든다. ⚠ **균일 경지를 쓰지 않는다** — 실제 수련값 그대로다.</summary>
        public Combatant ToCombatant()
        {
            var equipped = new List<LearnedArt>();
            if (attack != null) equipped.Add(attack);
            if (inner != null) equipped.Add(inner);
            if (movement != null) equipped.Add(movement);

            var owned = new List<DisciplineMastery>(masteries.Count);
            foreach (KeyValuePair<Discipline, DisciplineMastery> pair in masteries) owned.Add(pair.Value);

            return new Combatant(Name, Stats, new Loadout(equipped.ToArray()), owned);
        }

        /// <summary>
        /// 장착한 무공 중 <paramref name="discipline"/> 유형인 것의 **가장 높은 숙련**. 없으면 0.
        /// </summary>
        /// <remarks>
        /// ⚠ 이 사람은 **보유 목록이 없다** — `Learn` 이 곧 `Equip` 이라 종류당 1개씩 슬롯 셋이
        ///   전부다. 그래서 *"가장 높은"* 이 실제로 고르는 것은 **많아야 한 개**다.
        ///   보유 개념이 생기면 이 함수의 뜻이 달라진다.
        /// </remarks>
        public int BestProficiencyIn(Discipline discipline)
        {
            int best = 0;
            foreach (ArtKind kind in new[] { ArtKind.Attack, ArtKind.Internal, ArtKind.Movement })
            {
                LearnedArt art = SlotOf(kind);
                if (art == null || art.Art.Discipline != discipline) continue;
                if (art.Proficiency > best) best = art.Proficiency;
            }
            return best;
        }

        /// <summary>**소속 문파.** 무소속이면 <c>null</c>.</summary>
        /// <remarks>
        /// ⚠⚠ 2026-12-19 — 구조만 세웠다. **진로(졸업·분파·탈퇴, §5-5-a)는 만들지 않았다** —
        ///   엔드컨텐츠 둘이 *"미정"* 이고 전적(§7 ㉒)도 미정이다.
        /// ⚠ 그래서 지금은 **들어가는 길만 있고 나가는 길이 없다.** 입문 자체가 막혀 있어
        ///   아직 드러나지 않을 뿐이다.
        /// </remarks>
        public School School { get; private set; }

        /// <summary>
        /// 문파에 든다. 들어갈 수 없으면 <see cref="SchoolAdmission.CanJoin"/> 의 사유를 돌려주고
        /// 아무것도 바꾸지 않는다. 들어갔으면 <c>null</c>.
        /// </summary>
        public string JoinSchool(School school)
        {
            string why = SchoolAdmission.CanJoin(this, school);
            if (why != null) return why;
            School = school;
            return null;
        }

        /// <summary>
        /// **성향 배타로 묶인 성향.** 아직 아무 성향 무공도 안 익혔으면 <c>null</c>.
        /// </summary>
        /// <remarks>
        /// ⚠⚠ 정의서 §5-5-b 는 *"한 성향의 무공을 **배우면** 다른 성향을 배울 수 없다"* 이다.
        ///   그래서 **입문 화면에서 고른 성향이 아니라 실제로 익힌 무공**이 이것을 정한다.
        ///   고른 성향(<see cref="Alignment"/>)은 **성장 곡선**만 정한다.
        /// ⚠ 성향 없는 무공(강호무학·제천성·절대경지)은 아무것도 묶지 않는다.
        /// </remarks>
        public Alignment? BoundAlignment
        {
            get
            {
                // ⭐⭐ 2026-12-19 사용자 확정 — **소속 자체가 성향을 묶는다.**
                //   원문: *"무공을 안배우더라도 마도 즉, 신교에 입교한 사람은 정파무공 못배우지"*
                //   ⚠ 정의서 §5-5-b 원문은 *"무공을 **배우면**"* 이라 **학습만** 트리거였다.
                //     사용자가 **소속도 트리거**라고 확정해 조건이 하나 늘었다.
                //   ⚠ 소속이 학습보다 **먼저** 온다 — 들어간 순간 묶이고, 그다음에 그 문파
                //     무공을 배우므로 순서가 뒤집힐 일은 없다.
                if (School != null) return School.Alignment;

                foreach (ArtKind kind in new[] { ArtKind.Attack, ArtKind.Internal, ArtKind.Movement })
                {
                    LearnedArt art = SlotOf(kind);
                    if (art != null && art.Art.Alignment != null) return art.Art.Alignment.Value;
                }
                return null;
            }
        }

        /// <summary>지금 이 무공을 못 배우는 이유. 배울 수 있으면 <c>null</c>.</summary>
        public string LockReasonFor(MartialArt art)
        {
            string tier = LearningGate.TierLock(art, School);
            if (tier != null) return tier;
            return LearningGate.AlignmentLock(art, BoundAlignment);
        }

        /// <summary>
        /// 나와 **똑같은 사람**을 하나 만든다 — 같은 무공·같은 수련량·같은 능력치·같은 유형 숙달.
        /// 비무 상대로 쓴다.
        /// </summary>
        /// <remarks>
        /// ⚠⚠ 2026-12-19 밟음 — 전에는 <c>CombatantBuilder.Build</c> 로 상대를 만들었는데,
        /// 그 기본값이 <see cref="CharacterStats.MaxLevel"/> 이고 유형 숙달도 만숙으로 못박는다.
        /// 그래서 **시작 능력치인 주인공이 이길 수 없는 상대**와 붙었다(체력 600 대 260).
        /// 주석에는 *"같은 경지로 든 사람"* 이라고 적어 놓고 코드가 그걸 안 지킨 것이다.
        /// ⚠ <c>CombatantBuilder</c> 는 **측정용**이다 — 그 기본값은 측정에 맞는 것이고 버그가 아니다.
        ///   사람을 만드는 자리에서 그것을 쓴 쪽이 틀렸다.
        /// </remarks>
        public Combatant MirrorOf(string name)
        {
            var copied = new List<LearnedArt>();
            foreach (ArtKind kind in new[] { ArtKind.Attack, ArtKind.Internal, ArtKind.Movement })
            {
                LearnedArt mine = SlotOf(kind);
                if (mine != null) copied.Add(new LearnedArt(mine.Art, mine.TrainingSessions, Alignment));
            }

            var copiedMasteries = new List<DisciplineMastery>(masteries.Count);
            foreach (KeyValuePair<Discipline, DisciplineMastery> pair in masteries)
                copiedMasteries.Add(new DisciplineMastery(pair.Key, pair.Value.TrainingSessions));

            return new Combatant(name, Stats, new Loadout(copied.ToArray()), copiedMasteries);
        }
        private LearnedArt SlotOf(ArtKind kind)
        {
            switch (kind)
            {
                case ArtKind.Attack: return attack;
                case ArtKind.Internal: return inner;
                case ArtKind.Movement: return movement;
                default: return null;
            }
        }

        /// <summary>⚠ **음수를 0 으로 막는다** — 이미 지나쳤으면 더 쓸 세션이 없다.</summary>
        private static int Remaining(LearnedArt art, int totalNeeded)
        {
            int remain = totalNeeded - art.TrainingSessions;
            return remain < 0 ? 0 : remain;
        }
    }
}
