using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;

namespace Jianghu.Core.Combat
{
    // 다대다 — 경합 루프 · 행동 순서 · 대상 선정.
    public static partial class CombatResolver
    {
        // ─────────────────────────── 다대다 (팀 전투) ───────────────────────────

        /// <summary>A 팀 표식. <see cref="Fighter.Team"/> 에 들어간다.</summary>
        private const int TeamSideA = 0;
        private const int TeamSideB = 1;

        /// <summary>
        /// 이니셔티브 동률을 가르는 난수의 폭. 값 자체에 의미는 없다 —
        /// 같은 값이 또 나와도 등록 순서로 갈리므로 결정론은 유지된다.
        /// </summary>
        private const int TieBreakRange = 1 << 16;

        /// <summary>큐 한 자리. 정렬을 위해 이니셔티브 외에 동률 난수와 등록 순서를 함께 든다.</summary>
        private struct QueueSlot
        {
            public Fighter Actor;
            public int Tie;
            public int Order;
        }

        /// <summary>
        /// 정렬 규칙을 델리게이트로 한 번만 만들어 둔다 — 경합마다 새로 만들 이유가 없다.
        /// </summary>
        private static readonly Comparison<QueueSlot> QueueOrder = CompareQueueSlots;

        /// <summary>
        /// **팀 대 팀 전투.** 1대1 <see cref="Resolve"/> 의 <b>형제 메서드</b>다.
        ///
        /// ⚠⚠ 한 사람의 차례(<see cref="TakeTurn"/>)부터 아래 전부(<see cref="PerformAction"/> 가 부르는
        ///   <see cref="SelectArt"/>·<see cref="StrikeTarget"/>·<see cref="TickStatuses"/>·<see cref="Regenerate"/>)는
        ///   **전부 공유**하고, 갈라지는 것은 <b>턴 루프와 승패 판정뿐</b>이다.
        ///   근거와 그 대가는 <c>docs/multi-combat-plan.md</c> §3-2 — *"한 값을 두 곳에서 따로 계산하면 언젠가 갈라진다"*.
        ///
        /// **한 경합(round)의 진행** (설계 §D2):
        ///   1. 살아 있는 전원이 기력을 <b>1회</b> 회복한다
        ///   2. 살아 있는 전원을 <see cref="Combatant.Initiative"/> 내림차순으로 세운다. 동률은 난수
        ///   3. 큐 순서대로 각자 1회 행동한다 — 그 사이에 쓰러진 사람은 자기 차례를 건너뛴다
        ///
        /// ⚠⚠ 정렬 키는 <b>속도가 아니라 이니셔티브</b>다. 둘은 2026-07-31 에 일부러 갈라 뒀고
        ///   (<c>Combatant.Initiative</c> 주석), 속도를 순서에 쓰면 창을 든 사람이 추가 행동까지 독식한다.
        ///   순서 = 이니셔티브 · 추가 행동 = 속도라는 현행 역할 분리를 그대로 옮긴 것이다.
        ///
        /// ⚠⚠ 회복이 <b>경합 시작 1회</b>인 것은 1대1이 턴 시작에 <c>Regenerate(a); Regenerate(d);</c> 로
        ///   양쪽 동시에 부르는 것을 라운드 단위로 옮긴 것이다. *"각자 자기 차례 직전"* 으로 바꾸면
        ///   기력 압력 축(인계 §4-3)의 캘리브레이션이 **조용히** 달라진다.
        ///
        /// ⚠⚠ **진형이 붙어 있다**(2026-08-09 2차). 팀은 <see cref="BattlePlacement"/> 로 받으며,
        ///   대상은 무공이 먼저 닿는 열(<see cref="MartialArt.PreferredRow"/>)부터 채우고
        ///   모자라면 반대 열로 넘어간다 — 규칙은 <see cref="PickTargets"/>.
        /// </summary>
        /// <param name="maxRounds">이 경합을 넘기면 무승부. 1대1의 최대 턴과 같은 장치다.</param>
        public static TeamCombatResult ResolveTeams(
            IReadOnlyList<BattlePlacement> teamA, IReadOnlyList<BattlePlacement> teamB,
            IRandomSource rng, int maxRounds = DefaultMaxTurns)
        {
            if (teamA == null) throw new ArgumentNullException(nameof(teamA));
            if (teamB == null) throw new ArgumentNullException(nameof(teamB));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (teamA.Count < 1) throw new ArgumentException("팀에는 한 명 이상이 있어야 한다.", nameof(teamA));
            if (teamB.Count < 1) throw new ArgumentException("팀에는 한 명 이상이 있어야 한다.", nameof(teamB));
            if (maxRounds < 1) throw new ArgumentOutOfRangeException(nameof(maxRounds), "최대 경합은 1 이상이어야 한다.");

            Fighter[] a = NewTeam(teamA, TeamSideA);
            Fighter[] b = NewTeam(teamB, TeamSideB);
            var log = new List<CombatLogEntry>();
            var queue = new List<QueueSlot>(a.Length + b.Length);
            var targets = new List<Fighter>(a.Length + b.Length);

            int round = 0;
            while (round < maxRounds && AnyAlive(a) && AnyAlive(b))
            {
                round++;

                // 1) 회복 — 생존자 전원 1회. `Regenerate` 가 쓰러진 사람은 스스로 걸러낸다.
                for (int i = 0; i < a.Length; i++) Regenerate(a[i]);
                for (int i = 0; i < b.Length; i++) Regenerate(b[i]);

                // 2) 큐를 다시 세운다. **생존자 구성이 경합마다 바뀌기 때문**이고, 그것이 유일한 이유다.
                BuildQueue(queue, a, b, rng);

                // 3) 순서대로 1회씩.
                for (int i = 0; i < queue.Count; i++)
                {
                    Fighter actor = queue[i].Actor;
                    if (actor.IsDown) continue;   // 이 경합 안에서 이미 쓰러졌다 — 큐는 경합 시작에 한 번 만들어진다

                    Fighter[] enemies = actor.Team == TeamSideA ? b : a;
                    if (!AnyAlive(enemies)) break;

                    TakeTurn(round, actor, enemies, rng, targets, log);
                    if (!AnyAlive(a) || !AnyAlive(b)) break;
                }
            }

            bool aAlive = AnyAlive(a);
            bool bAlive = AnyAlive(b);

            TeamOutcome outcome;
            if (aAlive && !bAlive) outcome = TeamOutcome.TeamAWin;
            else if (bAlive && !aAlive) outcome = TeamOutcome.TeamBWin;
            else outcome = TeamOutcome.Draw;   // 최대 경합 도달 또는 동시 전멸(출혈사)

            return new TeamCombatResult(
                outcome, round, HealthOf(a), HealthOf(b), log,
                ActionsOf(a), BasicStrikesOf(a), ActionsOf(b), BasicStrikesOf(b));
        }

        private static Fighter[] NewTeam(IReadOnlyList<BattlePlacement> team, int side)
        {
            var fighters = new Fighter[team.Count];
            for (int i = 0; i < team.Count; i++)
            {
                Combatant who = team[i].Fighter;
                if (who == null) throw new ArgumentException("팀에 비어 있는 자리가 있다.", nameof(team));
                fighters[i] = NewFighter(who);
                fighters[i].Team = side;
                fighters[i].Row = team[i].Row;
            }
            return fighters;
        }

        private static void BuildQueue(List<QueueSlot> queue, Fighter[] a, Fighter[] b, IRandomSource rng)
        {
            queue.Clear();
            AddAliveToQueue(queue, a, rng);
            AddAliveToQueue(queue, b, rng);
            queue.Sort(QueueOrder);
        }

        private static void AddAliveToQueue(List<QueueSlot> queue, Fighter[] team, IRandomSource rng)
        {
            for (int i = 0; i < team.Length; i++)
            {
                if (team[i].IsDown) continue;
                queue.Add(new QueueSlot
                {
                    Actor = team[i],
                    Tie = rng.Range(0, TieBreakRange),
                    Order = queue.Count,
                });
            }
        }

        /// <summary>
        /// 이니셔티브 내림차순. 동률이면 난수, 그것도 같으면 등록 순서.
        ///
        /// ⚠⚠ 동률 난수를 **정렬 중에** 굴리지 않고 미리 뽑아 두는 것이 요점이다.
        ///   비교 함수 안에서 굴리면 같은 두 항목을 비교할 때마다 답이 달라져
        ///   <c>List.Sort</c> 가 *"비교자가 일관되지 않다"* 로 던진다.
        /// </summary>
        private static int CompareQueueSlots(QueueSlot x, QueueSlot y)
        {
            int c = y.Actor.Def.Initiative.CompareTo(x.Actor.Def.Initiative);
            if (c != 0) return c;
            c = y.Tie.CompareTo(x.Tie);
            if (c != 0) return c;
            return x.Order.CompareTo(y.Order);
        }

        /// <summary>
        /// 범위(<see cref="AttackScope"/>)가 정한 대상 수. <see cref="AttackScope.All"/> 은 살아 있는 전원이다.
        /// </summary>
        private static int TargetCount(AttackScope scope)
        {
            switch (scope)
            {
                case AttackScope.Two: return 2;
                case AttackScope.Three: return 3;
                case AttackScope.All: return int.MaxValue;
                default: return 1;
            }
        }

        /// <summary>
        /// **진형에 따라** 살아 있는 적 중에서 <paramref name="count"/> 명을 중복 없이 고른다
        /// (설계 §D3-2 · §D4).
        ///
        /// **규칙 하나로 끝난다 — 무공이 먼저 닿는 열(<see cref="MartialArt.PreferredRow"/>)부터 채우고,
        /// 모자라면 반대 열로 넘어간다.** 단일기와 범위기가 같은 규칙을 쓰며 예외가 없다.
        ///
        /// ⚠ *"근접이면 전열부터"* 라고 읽으면 부정확하다. 우선 열은 <see cref="BattleRowRule"/> 가
        ///   정한다 — 근접 무공이라도 `어둡다`(야·암·한)가 공격방식보다 앞에 있으면 **후열부터** 친다.
        /// ⚠ **"전열 우선" 은 "전열만" 이 아니다.** 우선 열이 전멸하면 반대 열을 친다 —
        ///   그래서 *"전열이 전멸하면 후열이 곧 전열이 된다"*(§D3-1)가 따로 구현할 것 없이 성립한다.
        /// ⭐ <c>전全</c>·<c>만萬</c> 은 <see cref="AttackScope.All"/> 이라 <paramref name="count"/> 가
        ///   생존자 수를 넘으므로 **열과 무관하게 전원**을 친다 — 특례 코드가 필요 없다.
        ///
        /// ⚠⚠ **열 안에서는 무작위다.** *"어느 열을 치는가"* 는 진형이라는 **게임 규칙**이 정하고,
        ///   *"그 열의 누구를"* 에는 정책을 넣지 않는다. 최저 체력 우선 같은 것을 넣으면
        ///   우리가 재는 것이 범위 형태소의 값이 아니라 **우리가 고른 정책의 값**이 된다.
        /// ⚠ 고를 것이 없으면(전원을 치거나, 우선 열을 통째로 데려갈 때) 난수를 **쓰지 않는다.**
        ///   쓸데없이 굴리면 같은 시드의 전개가 대상 수에 따라 흔들린다.
        /// </summary>
        private static void PickTargets(
            Fighter[] enemies, MartialArt art, int count, IRandomSource rng, List<Fighter> into)
        {
            into.Clear();

            // 우선 열 생존자를 앞에, 반대 열 생존자를 뒤에 담는다.
            // ⚠ 이 순서가 곧 **때리는 순서**이고, 그래서 `primary`(속공의 속도 비교 상대)가
            //   언제나 우선 열의 사람이 된다.
            BattleRow preferred = art.PreferredRow;
            AddAliveInRow(enemies, preferred, into);
            int inPreferred = into.Count;
            AddAliveInRow(enemies, BattleRowRule.Opposite(preferred), into);

            if (count >= into.Count) return;   // 전원 — 고를 것이 없다

            if (count <= inPreferred)
            {
                // 우선 열 안에서만 고른다. 반대 열은 손도 대지 않는다.
                ShufflePick(into, 0, inPreferred, count, rng);
            }
            else
            {
                // 우선 열은 전원 데려가고, 모자란 만큼만 반대 열에서 고른다.
                ShufflePick(into, inPreferred, into.Count, count - inPreferred, rng);
            }

            into.RemoveRange(count, into.Count - count);
        }

        private static void AddAliveInRow(Fighter[] team, BattleRow row, List<Fighter> into)
        {
            for (int i = 0; i < team.Length; i++)
            {
                if (!team[i].IsDown && team[i].Row == row) into.Add(team[i]);
            }
        }

        /// <summary>
        /// <paramref name="list"/> 의 <c>[start, end)</c> 구간에서 <paramref name="pick"/> 개를 뽑아
        /// 구간 앞쪽으로 모은다(부분 피셔-예이츠).
        /// ⚠ 구간을 통째로 가져갈 때는 아무것도 하지 않는다 — 고를 것이 없으면 난수도 쓰지 않는다.
        /// </summary>
        private static void ShufflePick(List<Fighter> list, int start, int end, int pick, IRandomSource rng)
        {
            if (pick >= end - start) return;

            for (int i = 0; i < pick; i++)
            {
                int from = start + i;
                int j = from + rng.Range(0, end - from);
                Fighter swap = list[from];
                list[from] = list[j];
                list[j] = swap;
            }
        }

        private static bool AnyAlive(Fighter[] team)
        {
            for (int i = 0; i < team.Length; i++)
            {
                if (!team[i].IsDown) return true;
            }
            return false;
        }

        private static int[] HealthOf(Fighter[] team)
        {
            var health = new int[team.Length];
            for (int i = 0; i < team.Length; i++) health[i] = team[i].Health;
            return health;
        }

        private static int ActionsOf(Fighter[] team)
        {
            int n = 0;
            for (int i = 0; i < team.Length; i++) n += team[i].Actions;
            return n;
        }

        private static int BasicStrikesOf(Fighter[] team)
        {
            int n = 0;
            for (int i = 0; i < team.Length; i++) n += team[i].BasicStrikes;
            return n;
        }
    }
}
