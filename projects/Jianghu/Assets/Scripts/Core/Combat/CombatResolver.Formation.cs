using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Combat
{
    // 편성 — 자리 · 구실 · 세트가 개입 전투에 끼어드는 자리. 편성이 없으면(field == null) 여기서 바뀌는 것은 하나도 없다.
    public static partial class CombatResolver
    {
        public sealed partial class LiveBattle
        {
            /// <summary>이 싸움의 편성. 동료가 없거나 동료가 들고 오지 않았으면 null.</summary>
            private Formation field;

            private readonly List<Fighter> openers = new List<Fighter>();
            private readonly HashSet<object> spent = new HashSet<object>();       // 이번 바퀴에 이미 끼어든 구실과 세트
            private readonly HashSet<object> used = new HashSet<object>();        // 싸움에 한 번뿐인 것
            private readonly Dictionary<Fighter, List<Fighter>> hitBy = new Dictionary<Fighter, List<Fighter>>();
            private bool[] delayed;
            private Fighter shaken;                // 자세가 흔들린 적. 그 적이 움직이면 자세를 추스른다

            public Formation Formation => field;

            /// <summary>적이 선 줄. 자리바꿈은 우리 편만 하므로 적의 줄은 싸움 내내 같다.</summary>
            public BattleRow FoeRow(int index) => foes[index].Row;

            /// <summary>우리 편이 지금 선 줄. 0 이 나, 그 뒤가 동료다. 자리바꿈이 일어나면 바뀐다.</summary>
            public BattleRow OurRow(int index) => heroSide[index].Row;

            private void TakeFormation(IReadOnlyList<LiveFoe> against)
            {
                delayed = new bool[foes.Length];
                for (int i = 0; i < foes.Length; i++) if (foeInfo[i].Feat == FoeFeat.FirstClash) openers.Add(foes[i]);          // 첫 일합은 선봉보다도 빠르다
                foreach (LiveAlly ally in allyInfo) field = field ?? ally.Formation;
                if (field == null) return;
                hero.Row = field.HeroRow;
                BattleRow[] rows = FormationRule.RowsOf(against);
                for (int i = 0; i < foes.Length; i++) { foes[i].Row = rows[i]; foes[i].Field = this; }
                foreach (Fighter mine in heroSide) mine.Field = this;
                for (int i = 0; i < allyInfo.Length; i++) if (Serves(i + 1, FormationRole.Vanguard)) openers.Add(heroSide[i + 1]);
            }

            // ─────────────── 자리 ───────────────

            private Fighter[] SideOf(Fighter who) => who.Team == TeamSideA ? heroSide : foes;

            /// <summary>뒷줄에 서 있고, 앞줄에 아직 누가 서 있는가.</summary>
            private bool IsCovered(Fighter who) =>
                who.Row == BattleRow.Rear && Array.Exists(SideOf(who), each => !each.IsDown && each.Row == BattleRow.Front);

            /// <summary>앞줄에 혼자 서서 뒤를 가리고 있는가.</summary>
            private bool IsSpearhead(Fighter who)
            {
                if (who.Row != BattleRow.Front) return false;
                bool behind = false;
                foreach (Fighter each in SideOf(who))
                {
                    if (each == who || each.IsDown) continue;
                    if (each.Row == BattleRow.Front) return false;
                    behind = true;
                }
                return behind;
            }

            /// <summary>두 사람 사이의 피해(%). 가려진 사람과 짧은 병기로 주고받으면 줄고, 외나무다리의 두 사람은 는다.</summary>
            /// <param name="abreast">나란히 뛰어드는 합공인가. 줄을 따지지 않는다.</param>
            internal int PercentBetween(Fighter from, Fighter to, MartialArt art, bool abreast)
            {
                int percent = 100;
                if (!abreast && (IsCovered(from) || IsCovered(to)))
                    percent = !FormationRule.Reaches(art) ? FormationRule.CoveredPercent : IsCovered(from) ? FormationRule.SafeReachPercent : 100;
                if (IsSpearhead(to)) percent = percent * FormationRule.SpearheadPercent / 100;
                if (SetOf(SetRule.Rivals, from) != null) percent = percent * FormationRule.RivalPercent / 100;
                if (SetOf(SetRule.Rivals, to) != null) percent = percent * FormationRule.RivalTakenPercent / 100;
                return percent;
            }

            // ─────────────── 구실 ───────────────

            private int IndexOf(Fighter who) => Array.IndexOf(heroSide, who);

            /// <summary>그 구실을 맡아 제 줄에 서 있는가.</summary>
            private bool Serves(int member, FormationRole role) =>
                member > 0 && allyInfo[member - 1].Role == role && !heroSide[member].IsDown && heroSide[member].ParalyzeTurns <= 0
                && (FormationRule.RowOf(role) == BattleRow.Rear ? IsCovered(heroSide[member]) : heroSide[member].Row == BattleRow.Front);

            /// <summary>이번 바퀴에 아직 끼어들지 않은, 그 구실의 사람. 끼어든 것으로 친다. 본인의 일에는 끼어들지 않는다.</summary>
            private Fighter Call(FormationRole role, Fighter besides)
            {
                for (int i = 1; i < heroSide.Length; i++)
                    if (heroSide[i] != besides && Serves(i, role) && spent.Add(heroSide[i])) return heroSide[i];
                return null;
            }

            private bool Awaits(FormationRole role, Fighter besides)
            {
                for (int i = 1; i < heroSide.Length; i++) if (heroSide[i] != besides && Serves(i, role) && !spent.Contains(heroSide[i])) return true;
                return false;
            }

            /// <summary>뒷줄로 가는 공격을 방패가 가로챈다.</summary>
            internal Fighter Shield(Fighter target, out bool shielded)
            {
                shielded = false;
                if (target.Team != TeamSideA || !IsCovered(target)) return target;
                Fighter shield = Call(FormationRole.Shield, target);
                shielded = shield != null;
                return shield ?? target;
            }

            /// <summary>선봉의 첫 한 방. 적이 자세를 잡기 전이라 언제나 허점이다.</summary>
            private bool Open(Fighter actor, List<CombatLogEntry> log)
            {
                if (actor != opening) return false;
                opening = null;
                LearnedArt art = actor.Def.Loadout.Attack ?? BasicStrike;
                var struck = new List<Fighter>();
                PickTargets(foes, art.Art, 1, rng, struck);
                Strike(actor, struck[0], art, FormationRule.VanguardPercent, FormationRule.Tag(FormationRule.NameOf(FormationRole.Vanguard)), log, exposes: struck[0].Stance != FoeStance.None);
                return true;
            }

            private Fighter opening;

            private Fighter NextOpener()
            {
                while (openers.Count > 0)
                {
                    Fighter opener = openers[0];
                    openers.RemoveAt(0);
                    if (!opener.IsDown) return opening = opener;
                }
                return null;
            }

            private void OpenRound()
            {
                if (field == null) return;
                spent.Clear();
                hitBy.Clear();
            }

            /// <summary>우리 편 한 사람이 움직인 뒤 — 뒤잇기 · 흔들기 · 눈썰미 · 약손, 그리고 번짐.</summary>
            private void Support(Fighter actor, List<CombatLogEntry> log)
            {
                if (field == null) return;
                Mend(log);
                bool shakes = Serves(IndexOf(actor), FormationRole.Unsettle) && !spent.Contains(actor);
                int until = log.Count;
                for (int i = 0; i < until; i++)
                {
                    CombatLogEntry entry = log[i];
                    if (entry.Kind != CombatLogKind.Action || entry.ActorName != actor.Def.Name || entry.LandedHits <= 0) continue;
                    Fighter foe = Array.Find(foes, f => f.Def.Name == entry.TargetName);
                    if (foe == null) continue;
                    if (foe.IsDown) continue;
                    Delay(foe, actor, log);
                    if (entry.Note != null && entry.Note.Contains("[허점]") && Call(FormationRole.Follow, actor) is Fighter follower) Interject(follower, foe, FormationRule.FollowPercent, FormationRule.NameOf(FormationRole.Follow), log);
                    if (shakes && !foe.IsDown && foe.Stance != FoeStance.None)
                    {
                        spent.Add(actor);
                        shakes = false;
                        shaken = foe;
                        Tell(foe, "자세 흔들림", log);
                    }
                    if (!foe.IsDown) Spread(actor, foe, log);
                }
            }

            /// <summary>적이 움직인 뒤 — 앙갚음과 자리바꿈.</summary>
            private void Avenge(Fighter foe, List<CombatLogEntry> log)
            {
                if (field == null) return;
                if (shaken == foe) shaken = null;
                opened.Remove(foe);
                int until = log.Count;
                for (int i = 0; i < until && !foe.IsDown; i++)
                {
                    CombatLogEntry entry = log[i];
                    if (entry.Kind != CombatLogKind.Action || entry.ActorName != foe.Def.Name || entry.LandedHits <= 0) continue;
                    Fighter hurt = Array.Find(heroSide, f => f.Def.Name == entry.TargetName);
                    if (hurt != null && Call(FormationRole.Riposte, hurt) is Fighter avenger) Interject(avenger, foe, FormationRule.RipostePercent, FormationRule.NameOf(FormationRole.Riposte), log);
                }
                Relieve(log);
            }

            private void Interject(Fighter who, Fighter foe, int percent, string word, List<CombatLogEntry> log) =>
                Strike(who, foe, who.Def.Loadout.Attack ?? BasicStrike, percent, FormationRule.Tag(word), log);

            private void Tell(Fighter who, string word, List<CombatLogEntry> log) => log.Add(CombatLogEntry.StatusTick(Round, who.Def.Name, word, 0, 0, who.Health));

            private void Mend(List<CombatLogEntry> log)
            {
                if (!Awaits(FormationRole.Mender, null)) return;
                Fighter worst = null;
                foreach (Fighter mine in heroSide)
                    if (!mine.IsDown && Percent(mine) < FormationRule.MendBelowPercent && (worst == null || Percent(mine) < Percent(worst))) worst = mine;
                if (worst == null) return;
                Call(FormationRole.Mender, null);
                Heal(worst, FormationRule.MendPercent);
                Tell(worst, FormationRule.NameOf(FormationRole.Mender), log);
            }

            private static int Percent(Fighter who) => who.Health * 100 / who.Def.Stats.MaxHealth;

            private static void Heal(Fighter who, int percent) => who.Health = Math.Min(who.Def.Stats.MaxHealth, who.Health + who.Def.Stats.MaxHealth * percent / 100);

            /// <summary>살초가 코앞인 적을 쳤다. 눈썰미 있는 사람이 때를 짚어 주어 살초가 두 차례 늦어진다. 살초마다 한 번이다.</summary>
            private void Delay(Fighter foe, Fighter actor, List<CombatLogEntry> log)
            {
                int i = Array.IndexOf(foes, foe);
                if (!IsCrisisDue(foe)) { if (turnsSinceCrisis[i] == 0) delayed[i] = false; return; }
                if (delayed[i] || Call(FormationRole.Reader, actor) == null) return;
                delayed[i] = true;
                turnsSinceCrisis[i] -= FormationRule.DelayTurns;
                Tell(foe, "살초 지연", log);
            }

            // ─────────────── 세트 ───────────────

            /// <summary>그 사람이 낀, 그 규칙의 켜진 세트. 없으면 null.</summary>
            private LitSet SetOf(SetRule rule, Fighter who)
            {
                if (field == null || who.Team != TeamSideA) return null;
                foreach (LitSet set in field.Sets) if (set.Rule == rule && set.Holds(IndexOf(who))) return set;
                return null;
            }

            private LitSet SetOf(SetRule rule)
            {
                if (field != null) foreach (LitSet set in field.Sets) if (set.Rule == rule) return set;
                return null;
            }

            /// <summary>자세를 다시 읽는다 — 기습은 처음 두 바퀴에, 겹쳐 치기는 짝이 먼저 친 적에게 허점을 본다.</summary>
            internal StanceMatch Read(Fighter from, Fighter to, StanceMatch match)
            {
                if (from.Team != TeamSideA) return match;
                if (!hitBy.TryGetValue(to, out List<Fighter> before)) hitBy[to] = before = new List<Fighter>();
                bool strong = Round <= FormationRule.AmbushRounds && SetOf(SetRule.Ambush, from) != null;
                strong |= to == shaken || opened.Contains(to);
                if (SetOf(SetRule.Overlap, from) is LitSet pair)
                    foreach (Fighter earlier in before) strong |= earlier != from && pair.Holds(IndexOf(earlier));
                before.Add(from);
                return strong && to.Stance != FoeStance.None ? StanceMatch.Strong : match;
            }

            /// <summary>대신 서는 사람. 살초는 줄을 가리지 않으므로 이 세트만이 노리는 사람을 바꾼다 — 서 있기만 하면 언제나 그 사람이다.</summary>
            private Fighter StandIn()
            {
                LitSet set = SetOf(SetRule.StandIn);
                if (set == null) return null;
                Fighter who = heroSide[set.Members[0]];
                return who.IsDown ? null : who;
            }

            /// <summary>적이 쓰러질 때마다 꼬리물기의 사람들이 다음 적을 곧바로 친다. 무엇으로 쓰러뜨렸든 — 절초든 합공이든 — 듣는다.</summary>
            private void Pursue(List<CombatLogEntry> log)
            {
                if (!(SetOf(SetRule.Chain) is LitSet set)) return;
                while (Array.FindAll(foes, foe => foe.IsDown).Length > pursued)
                {
                    pursued++;
                    foreach (int member in set.Members)
                    {
                        Fighter who = heroSide[member];
                        if (who.IsDown || who.ParalyzeTurns > 0 || !AnyAlive(foes)) continue;
                        // 차례를 통째로 주면 기력이 먼저 말라 오히려 손해였다(2026-12-25 측정). 기력을 쓰지 않는 한 방만 준다.
                        var struck = new List<Fighter>();
                        PickTargets(foes, (who.Def.Loadout.Attack ?? BasicStrike).Art, 1, rng, struck);
                        Interject(who, struck[0], FormationRule.ChainPercent, FormationRule.NameOf(SetRule.Chain), log);
                    }
                }
            }

            private int pursued;

            /// <summary>걸려 있는 것 하나가 아직 멀쩡한 적에게 옮는다. 한 바퀴에 한 번이다.</summary>
            private void Spread(Fighter actor, Fighter from, List<CombatLogEntry> log)
            {
                LitSet set = SetOf(SetRule.Spread, actor);
                if (set == null || from.Statuses.Count == 0 || spent.Contains(set)) return;
                ActiveStatus sick = from.Statuses[0];
                Fighter to = Array.Find(foes, f => !f.IsDown && f != from && !f.Def.IsStatusImmune && f.Find(sick.Kind) == null);
                if (to == null) return;
                spent.Add(set);
                to.Statuses.Add(new ActiveStatus { Kind = sick.Kind, Potency = sick.Potency, RemainingTurns = sick.RemainingTurns, Stacks = sick.Stacks });
                Tell(to, StatusApplication.NameOf(sick.Kind) + " " + FormationRule.NameOf(SetRule.Spread), log);
            }

            /// <summary>살초의 위력(%). 대신 서기로 나선 사람은 각오하고 받으므로 덜 다친다.</summary>
            private int BracedPercent(Fighter who) =>
                SetOf(SetRule.StandIn, who) is LitSet set && set.Members[0] == IndexOf(who) ? FormationRule.StandInPercent : 100;

            /// <summary>내가 맞혔을 때의 기세. 남의 등 뒤에 선 동안은 덜 오른다 — 뒷줄이 안전한 값이다.</summary>
            private int MomentumOfMine => field != null && IsCovered(hero) ? MomentumPerHitLanded * FormationRule.CoveredMomentumPercent / 100 : MomentumPerHitLanded;

            private int MomentumOfAlly(string name)
            {
                Fighter ally = Array.Find(heroSide, f => f.Def.Name == name);
                return ally != null && SetOf(SetRule.OneMomentum, ally) != null ? FormationRule.SharedMomentum : MomentumPerAllyHit;
            }

            /// <summary>그 동료와의 합공에 드는 기세.</summary>
            public int UnisonNeed(int ally) => SetOf(SetRule.EarlyUnison, heroSide[ally + 1]) != null ? Math.Min(FormationRule.EarlyUnisonAt, allyInfo[ally].UnisonAt) : allyInfo[ally].UnisonAt;

            /// <summary>쓰러질 한 방을 버틴다. 세트마다 싸움에 한 번이다.</summary>
            internal bool HoldOn(Fighter who)
            {
                if (who.IsDown && pulsing.Remove(who))          // 유백이 되살려 둔 맥
                {
                    who.Health = Math.Max(1, who.Def.Stats.MaxHealth * FormationRule.HoldPercent / 100);
                    return true;
                }
                if (!who.IsDown || !(SetOf(SetRule.HoldOn, who) is LitSet set) || !used.Add(set)) return false;
                who.Health = Math.Max(1, who.Def.Stats.MaxHealth * FormationRule.HoldPercent / 100);
                return true;
            }

            // ─────────────── 맺은 사이 ───────────────

            private Fighter guardian, guardedFrom;
            private int borne;                     // 대신 맞은 피해

            /// <summary>나와 정인 가운데 하나가 이 한 방에 쓰러졌다. 다른 하나가 서 있으면 없던 일이 되고, 막은 사람이 곧 받아친다. 싸움에 한 번이다.</summary>
            /// <param name="before">맞기 전의 체력.</param>
            /// <param name="damage">들어온 피해. 막아선 사람이 대신 진다. 이것으로 쓰러지지는 않는다.</param>
            internal bool Guarded(Fighter from, Fighter who, int before, int damage)
            {
                if (!who.IsDown || who.Team != TeamSideA) return false;
                int beloved = Array.FindIndex(allyInfo, ally => ally.Tie == TieRule.Guard) + 1;
                if (beloved == 0 || who != hero && who != heroSide[beloved]) return false;
                Fighter other = who == hero ? heroSide[beloved] : hero;
                if (other.IsDown || other.ParalyzeTurns > 0 || !used.Add(TieRule.Guard)) return false;
                who.Health = before;
                guardian = other;
                guardedFrom = from;
                borne = Math.Min(other.Health - 1, damage * FormationRule.BornePercent / 100);
                return true;
            }

            /// <summary>대신 막은 사람이 받아친다.</summary>
            private void Requite(List<CombatLogEntry> log)
            {
                if (guardian == null) return;
                guardian.Health -= borne;
                if (borne > 0) log.Add(CombatLogEntry.StatusTick(Round, guardian.Def.Name, "대신 맞음", 0, borne, guardian.Health));
                if (!guardedFrom.IsDown) Interject(guardian, guardedFrom, FormationRule.GuardPercent, FormationRule.NameOf(TieRule.Guard), log);
                guardian = guardedFrom = null;
            }

            /// <summary>의형제와의 합공에 곁의 다른 의형제가 뛰어든다. 맞은 적이 쓰러졌으면 다음 적을 친다.</summary>
            private void Relay(int ally, List<Fighter> struck, List<CombatLogEntry> log)
            {
                if (allyInfo[ally].Tie != TieRule.Relay) return;
                for (int i = 0; i < allyInfo.Length; i++)
                {
                    Fighter who = heroSide[i + 1];
                    if (i == ally || allyInfo[i].Tie != TieRule.Relay || who.IsDown || who.ParalyzeTurns > 0 || !AnyAlive(foes)) continue;
                    LearnedArt art = who.Def.Loadout.Attack ?? BasicStrike;
                    if (struck.Count == 0 || struck[0].IsDown) PickTargets(foes, art.Art, 1, rng, struck);
                    Strike(who, struck[0], art, FormationRule.RelayPercent, "[합공]" + FormationRule.Tag(FormationRule.NameOf(TieRule.Relay)), log, true);
                }
            }

            /// <summary>살초를 제대로 받아 냈다. 세트의 사람들이 잇달아 친다.</summary>
            private void Rebound(Fighter foe, List<CombatLogEntry> log)
            {
                if (!(SetOf(SetRule.Rebound) is LitSet set)) return;
                foreach (int member in set.Members)
                    if (!foe.IsDown && !heroSide[member].IsDown) Interject(heroSide[member], foe, FormationRule.ReboundPercent, FormationRule.NameOf(SetRule.Rebound), log);
            }

            private void Relieve(List<CombatLogEntry> log)
            {
                if (!(SetOf(SetRule.Relief) is LitSet set) || used.Contains(set)) return;
                Fighter front = heroSide[set.Members[0]], rear = heroSide[set.Members[1]];
                if (front.IsDown || rear.IsDown || Percent(front) >= FormationRule.ReliefBelowPercent) return;
                used.Add(set);
                (front.Row, rear.Row) = (rear.Row, front.Row);
                Heal(front, FormationRule.ReliefHealPercent);
                Tell(front, FormationRule.NameOf(SetRule.Relief), log);
            }
        }
    }
}
