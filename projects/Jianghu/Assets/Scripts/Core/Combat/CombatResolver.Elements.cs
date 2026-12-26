using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Rng;

namespace Jianghu.Core.Combat
{
    public static partial class CombatResolver
    {
        /// <summary>명중한 뒤의 상태이상 — 초식 제 것과 구결 세트의 것(<see cref="ElementSet"/>)을 차례로 굴린다. 혈의 회복도 여기서 돌아온다. 세트가 없으면 난수를 더 쓰지 않는다.</summary>
        private static string ApplyEffects(
            int turn, Fighter actor, Fighter target, MartialArt art, int mastery, int artProficiency,
            IRandomSource rng, List<CombatLogEntry> log)
        {
            string own = ApplyArtEffects(turn, actor, target, art, mastery, artProficiency, rng, log);
            ElementSet set = actor.Def.Loadout.Set;
            if (set == null) return own;
            // 칠 때마다 조금씩이라 따로 적지 않는다. 적으면 연출이 한 번 칠 때마다 멈추고 여럿을 치는 초식이 끊긴다.
            if (set.Leech > 0) actor.Health = Math.Min(actor.Def.Stats.MaxHealth, actor.Health + Math.Max(1, actor.Def.Stats.MaxHealth * set.Leech / 100));
            if (!set.Afflicts.HasValue || target.Def.IsStatusImmune || !rng.Chance(Clamp(set.Chance - target.Def.StatusResistPercent, 0, 100))) return own;

            (int potency, int turns) = PlainForce(set.Afflicts.Value);
            string applied = Apply(turn, target, set.Afflicts.Value, potency, turns, 1, log);
            if (applied == null) return own;
            return (own == null ? "" : own + " ") + "[" + applied + "]";
        }

        /// <summary>무공의 숙련을 타지 않은 상태이상의 세기와 지속.</summary>
        private static (int potency, int turns) PlainForce(StatusEffectKind kind)
        {
            switch (kind)
            {
                case StatusEffectKind.Bleed: return (BleedPotency, BleedTurns);
                case StatusEffectKind.Burn: return (BurnPotency, BurnTurns);
                case StatusEffectKind.Frostbite: return (0, FrostbiteTurns);
                case StatusEffectKind.QiDrain: return (QiDrainPotency, QiDrainTurns);
                case StatusEffectKind.Stagger: return (StaggerPotency, StaggerTurns);
                default: return (PoisonPotencyPerStack, 1);
            }
        }
    }
}
