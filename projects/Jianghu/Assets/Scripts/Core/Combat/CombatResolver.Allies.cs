using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Combat
{
    public static partial class CombatResolver
    {
        /// <summary>
        /// 동료가 스스로 쓰는 절초와 살초 대응 (2026-12-25 사용자 지시).
        ///
        /// 동료마다 제 기세가 따로 있다. 내 기세를 나눠 쓰게 하면 동료의 절초는 언제나 내 절초를 하나 버리는 일이 되어 아무도 쓰지 않는다.
        /// </summary>
        public sealed partial class LiveBattle
        {
            // 나는 곁의 사람이 치고 맞는 것으로도 기세가 차지만 동료는 제가 치고 맞은 것뿐이라, 한 번에 더 많이 찬다.
            // 10 · 8 로는 둘이서 여섯 싸움에 한 번 썼다. 22 · 16 이면 셋을 상대할 때 한 사람이 한 번쯤이다(2026-12-25 삼백 판씩 측정).
            private const int SpiritPerHitLanded = 22;
            private const int SpiritPerHitTaken = 16;
            private const int SpiritOnGood = 30;

            /// <summary>동료 절초의 위력(%). 내 절초(320)보다 낮고, 지기와 함께하는 합공의 한 사람 몫보다도 낮다.</summary>
            private const int AllyFinisherPercent = 220;

            /// <summary>약손의 절초가 모두에게 되돌리는 체력(최대 체력의 %).</summary>
            private const int AllyHealPercent = 20;

            /// <summary>누군가의 체력이 이 아래(%)일 때 약손이 나선다.</summary>
            private const int AllyHealBelow = 70;

            private int[] spirits;

            /// <summary>그 동료의 기세. 다 차면(<see cref="MaxMomentum"/>) 제 절초를 쓴다.</summary>
            public int AllySpirit(int ally) => spirits[ally];

            /// <summary>그 동료의 절초. 약손은 모두를 돌보고, 나머지는 제 초식으로 크게 친다.</summary>
            public ArtKind AllyFinisherKind(int ally) =>
                allyInfo[ally].Role == FormationRole.Mender && allyInfo[ally].Fighter.Loadout.Internal != null ? ArtKind.Internal : ArtKind.Attack;

            /// <summary>그 동료의 절초가 되는 무공. 지기가 되면 숨겨 둔 초식이 나온다.</summary>
            public LearnedArt AllyFinisherArt(int ally)
            {
                Loadout loadout = allyInfo[ally].Fighter.Loadout;
                return AllyFinisherKind(ally) == ArtKind.Internal ? loadout.Internal : allyInfo[ally].Signature ?? loadout.Attack ?? BasicStrike;
            }

            public bool CanUseAllyFinisher(int ally) =>
                Phase == LiveBattlePhase.Fighting && ally >= 0 && ally < allyInfo.Length && spirits[ally] >= MaxMomentum && !heroSide[ally + 1].IsDown;

            /// <summary>지금 스스로 절초를 쓰려는 동료의 번호. 없으면 -1. 약손은 돌볼 사람이 생길 때까지 아껴 둔다.</summary>
            public int EagerAlly()
            {
                for (int i = 0; i < allyInfo.Length; i++)
                {
                    if (!CanUseAllyFinisher(i)) continue;
                    if (AllyFinisherKind(i) == ArtKind.Attack || Array.Exists(heroSide, mine => !mine.IsDown && Percent(mine) < AllyHealBelow)) return i;
                }
                return -1;
            }

            /// <summary>동료의 절초. 내 절초처럼 차례를 쓰지 않고, 내 기세는 건드리지 않는다.</summary>
            public IReadOnlyList<CombatLogEntry> UseAllyFinisher(int ally)
            {
                if (!CanUseAllyFinisher(ally)) throw new InvalidOperationException("지금 쓸 수 없는 동료의 절초다: " + ally);
                spirits[ally] = 0;
                Fighter who = heroSide[ally + 1];
                LearnedArt art = AllyFinisherArt(ally);
                var log = new List<CombatLogEntry>();
                if (AllyFinisherKind(ally) == ArtKind.Internal)
                {
                    foreach (Fighter mine in heroSide)
                    {
                        if (mine.IsDown) continue;
                        Heal(mine, AllyHealPercent);
                        mine.Statuses.Clear();
                        mine.ParalyzeTurns = 0;
                        log.Add(CombatLogEntry.StatusTick(Round, mine.Def.Name, "회복", 0, 0, mine.Health));
                    }
                }
                else
                {
                    var struck = new List<Fighter>();
                    PickTargets(foes, art.Art, TargetCount(art.Art.Scope), rng, struck);
                    foreach (Fighter foe in struck) Strike(who, foe, art, AllyFinisherPercent, "[절초]", log, true);
                }
                Count(who, log, false);
                Settle(log);
                return log;
            }

            /// <summary>노려진 동료가 이 답으로 받을 때의 결과. 받쳐 줄 무공이 있어야 온전하고, 제 버릇이면 무공이 없어도 몸에 익어 있다.</summary>
            public CrisisGrade GradeOfAlly(CrisisAnswer answer)
            {
                if (Phase != LiveBattlePhase.Crisis || CrisisAllyIndex < 0) throw new InvalidOperationException("동료를 노린 살초가 아니다.");
                LiveAlly ally = allyInfo[CrisisAllyIndex];
                CrisisGrade grade = CrisisRule.Grade(crisisArt.Art, answer);
                if (answer == ally.Knack) return grade == CrisisGrade.Good ? CrisisGrade.Good : CrisisGrade.Fair;
                return grade == CrisisGrade.Good && !HasArtFor(ally.Fighter, answer) ? CrisisGrade.Fair : grade;
            }

            /// <summary>그 동료가 이 답을 온전히 해낼 수 있는가 — 받쳐 줄 무공이 있거나 제 버릇이다.</summary>
            public bool AllyKnows(int ally, CrisisAnswer answer) => allyInfo[ally].Knack == answer || HasArtFor(allyInfo[ally].Fighter, answer);

            /// <summary>노려진 동료에게 어떻게 받을지 일러 준다.</summary>
            public IReadOnlyList<CombatLogEntry> Entrust(CrisisAnswer answer)
            {
                CrisisGrade grade = GradeOfAlly(answer);
                int ally = CrisisAllyIndex;
                IReadOnlyList<CombatLogEntry> log = Meet(crisisMark, answer, grade);
                if (grade == CrisisGrade.Good) AddSpirit(ally, SpiritOnGood);
                return log;
            }

            private static bool HasArtFor(Combatant who, CrisisAnswer answer) =>
                who.Loadout.SlotOf(answer == CrisisAnswer.Block ? ArtKind.Internal : answer == CrisisAnswer.Dodge ? ArtKind.Movement : ArtKind.Attack) != null;

            private void GainSpirit(CombatLogEntry entry)
            {
                for (int i = 0; i < allyInfo.Length; i++)
                {
                    string name = allyInfo[i].Fighter.Name;
                    if (entry.ActorName == name) AddSpirit(i, SpiritPerHitLanded);
                    else if (entry.TargetName == name) AddSpirit(i, SpiritPerHitTaken);
                }
            }

            private void AddSpirit(int ally, int amount)
            {
                if (heroSide[ally + 1].IsDown) return;
                spirits[ally] = Clamp(spirits[ally] + (amount * (100 + allyInfo[ally].Fighter.Stats.Ardor) + 50) / 100, 0, MaxMomentum);
            }
        }
    }
}
