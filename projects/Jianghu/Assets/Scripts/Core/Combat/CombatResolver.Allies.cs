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
        /// 절초는 한 싸움에 한 번이다. 더디게 차는 대신 내 절초보다 세고, 사람마다 남기는 것이 다르다(<see cref="MateSecret"/>).
        /// </summary>
        public sealed partial class LiveBattle
        {
            // 나는 곁의 사람이 치고 맞는 것으로도 기세가 차지만 동료는 제가 치고 맞은 것뿐이라, 한 번에 더 많이 찬다.
            private const int SpiritPerBlow = 18;
            private const int SpiritPerWound = 12;
            private const int SpiritOnGood = 25;

            /// <summary>동료 절초의 위력(%). 한 번뿐이라 내 절초(320)보다 세다. 사람마다의 배율이 여기에 곱해진다.</summary>
            private const int AllyFinisherPercent = 480;

            /// <summary>누군가의 체력이 이 아래(%)일 때 약손이 나선다.</summary>
            private const int AllyHealBelow = 60;

            private int[] spirits;
            private readonly HashSet<int> spentSecrets = new HashSet<int>();
            private readonly HashSet<Fighter> pulsing = new HashSet<Fighter>(), opened = new HashSet<Fighter>();

            /// <summary>그 동료의 기세. 다 차면(<see cref="MaxMomentum"/>) 제 절초를 쓴다.</summary>
            public int AllySpirit(int ally) => spirits[ally];

            /// <summary>그 동료의 절초. 돌보는 사람은 내공으로, 나머지는 제 초식으로 크게 친다.</summary>
            public ArtKind AllyFinisherKind(int ally) =>
                allyInfo[ally].Secret.Heals && allyInfo[ally].Fighter.Loadout.Internal != null ? ArtKind.Internal : ArtKind.Attack;

            /// <summary>화면에 크게 적는 절초의 이름. 제 이름이 없으면 무공의 이름이다.</summary>
            public string AllyFinisherName(int ally) => allyInfo[ally].Secret.Name.Length > 0 ? allyInfo[ally].Secret.Name : AllyFinisherArt(ally).Art.Name;

            /// <summary>이 싸움에서 그 동료가 절초를 이미 썼는가. 한 싸움에 한 번이다.</summary>
            public bool AllyFinisherSpent(int ally) => spentSecrets.Contains(ally);

            /// <summary>그 동료의 절초가 되는 무공. 제가 아는 가장 깊은 초식이다.</summary>
            public LearnedArt AllyFinisherArt(int ally)
            {
                Loadout loadout = allyInfo[ally].Fighter.Loadout;
                return AllyFinisherKind(ally) == ArtKind.Internal ? loadout.Internal : allyInfo[ally].Finisher ?? loadout.Attack ?? BasicStrike;
            }

            public bool CanUseAllyFinisher(int ally) =>
                Phase == LiveBattlePhase.Fighting && ally >= 0 && ally < allyInfo.Length && spirits[ally] >= MaxMomentum && !heroSide[ally + 1].IsDown;

            /// <summary>지금 스스로 절초를 쓰려는 동료의 번호. 없으면 -1. 약손은 돌볼 사람이, 때를 가리는 사람은 그런 적이 생길 때까지 아껴 둔다.</summary>
            public int EagerAlly()
            {
                for (int i = 0; i < allyInfo.Length; i++)
                {
                    if (!CanUseAllyFinisher(i)) continue;
                    bool now = AllyFinisherKind(i) == ArtKind.Attack ? Fitting(allyInfo[i].Secret.Whens, heroSide[i + 1]).Length > 0 : Array.Exists(heroSide, mine => !mine.IsDown && Percent(mine) < AllyHealBelow);
                    if (now) return i;
                }
                return -1;
            }

            /// <summary>동료의 절초. 내 절초처럼 차례를 쓰지 않고, 내 기세는 건드리지 않는다.</summary>
            public IReadOnlyList<CombatLogEntry> UseAllyFinisher(int ally)
            {
                if (!CanUseAllyFinisher(ally)) throw new InvalidOperationException("지금 쓸 수 없는 동료의 절초다: " + ally);
                spirits[ally] = 0;
                spentSecrets.Add(ally);
                Fighter who = heroSide[ally + 1];
                LearnedArt art = AllyFinisherArt(ally);
                MateSecret secret = allyInfo[ally].Secret;
                var log = new List<CombatLogEntry>();
                if (AllyFinisherKind(ally) == ArtKind.Internal) Tend(secret, log);
                else if (Unleash(who, art, secret, log) && secret.Rekindles) spentSecrets.Remove(ally);
                Linger(secret);
                Count(who, log, false);
                Settle(log);
                return log;
            }

            /// <summary>모두를 돌본다. 상한 몸과 걸린 것이 함께 풀린다.</summary>
            private void Tend(MateSecret secret, List<CombatLogEntry> log)
            {
                foreach (Fighter mine in heroSide)
                {
                    if (mine.IsDown) continue;
                    Heal(mine, secret.Rule.HealPercent);
                    mine.Statuses.Clear();
                    mine.ParalyzeTurns = 0;
                    log.Add(CombatLogEntry.StatusTick(Round, mine.Def.Name, "회복", 0, 0, mine.Health));
                }
            }

            /// <summary>제 비기로 친다. 기다리던 적이 있으면 그 적부터다. 누가 쓰러졌으면 true.</summary>
            /// <param name="first">먼저 칠 적. 합격기는 내가 친 사람을 잇달아 친다.</param>
            private bool Unleash(Fighter who, LearnedArt art, MateSecret secret, List<CombatLogEntry> log, int percent = AllyFinisherPercent, string note = "[절초]", Fighter first = null)
            {
                SecretRule rule = secret.Rule;
                bool felled = false;
                var struck = new List<Fighter>();
                for (int stroke = 0; stroke < secret.Strokes && AnyAlive(foes); stroke++)
                {
                    if (stroke == 0 && first != null && !first.IsDown && !rule.AllFoes) struck.Add(first);
                    if (struck.Count == 0 || struck.TrueForAll(foe => foe.IsDown))
                    {
                        Fighter[] fitting = Fitting(secret.Whens, who);
                        PickTargets(fitting.Length > 0 && !rule.AllFoes ? fitting : foes, art.Art, rule.AllFoes ? foes.Length : TargetCount(art.Art.Scope), rng, struck);
                    }
                    foreach (Fighter foe in struck)
                    {
                        if (foe.IsDown) continue;
                        Strike(who, foe, art, percent * SecretPower(rule, foe, who) / 100, note, log, rule.Through || first != null, rule.Exposes);
                        Aftermath(rule, foe, 0, log);
                        if (secret.Opens) opened.Add(foe);
                        felled |= foe.IsDown;
                    }
                }
                return felled;
            }

            /// <summary>절초가 지나간 자리에 남는 것.</summary>
            private void Linger(MateSecret secret)
            {
                if (secret.Rule.Afterimage) HasAfterimage = true;
                if (secret.MomentumGiven > 0) Momentum = Clamp(Momentum + secret.MomentumGiven, 0, MaxMomentum);
                if (secret.Rushes) rushing.Clear();
                foreach (Fighter mine in heroSide)
                {
                    if (mine.IsDown) continue;
                    mine.Ward = Math.Max(mine.Ward, mine.Def.Stats.MaxHealth * secret.WardPercent / 100);
                    if (secret.Rushes) rushing.Add(mine);
                    if (secret.Pulses) pulsing.Add(mine);
                }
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

            /// <summary>친 차례와 맞은 차례마다 오른다. 맞힌 수를 세면 잘게 치는 사람만 절초를 쓰고, 크게 한 번 치는 청류와 묵련은 싸움이 끝나도록 못 쓴다(2026-12-26 측정).</summary>
            private void GainSpirit(List<CombatLogEntry> log)
            {
                for (int i = 0; i < allyInfo.Length; i++)
                {
                    string name = allyInfo[i].Fighter.Name;
                    if (log.Exists(e => e.Kind == CombatLogKind.Action && e.LandedHits > 0 && e.ActorName == name)) AddSpirit(i, SpiritPerBlow);
                    if (log.Exists(e => e.Kind == CombatLogKind.Action && e.LandedHits > 0 && e.TargetName == name && e.ActorName != name)) AddSpirit(i, SpiritPerWound);
                }
            }

            private void AddSpirit(int ally, int amount)
            {
                if (heroSide[ally + 1].IsDown || spentSecrets.Contains(ally) || allyInfo[ally].Secret.IsNone) return;          // 비기를 아직 못 익힌 사람은 기세가 쌓이지 않는다
                spirits[ally] = Clamp(spirits[ally] + (amount * (100 + allyInfo[ally].Fighter.Stats.Ardor) + 50) / 100, 0, MaxMomentum);
            }
        }
    }
}
