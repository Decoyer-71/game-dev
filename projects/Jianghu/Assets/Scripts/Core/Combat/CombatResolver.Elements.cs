using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Rng;

namespace Jianghu.Core.Combat
{
    public static partial class CombatResolver
    {
        /// <summary>명중한 뒤의 상태이상 — 초식 제 것과 자연 속성 세트의 것(<see cref="ElementSet"/>)을 차례로 굴린다. 세트가 없으면 난수를 더 쓰지 않는다.</summary>
        private static string ApplyEffects(
            int turn, Fighter actor, Fighter target, MartialArt art, int mastery, int artProficiency,
            IRandomSource rng, List<CombatLogEntry> log)
        {
            string own = ApplyArtEffects(turn, actor, target, art, mastery, artProficiency, rng, log);
            ElementSet set = actor.Def.Loadout.SetWith(art);
            if (set == null || target.Def.IsStatusImmune || !rng.Chance(Clamp(ElementSet.Chance - target.Def.StatusResistPercent, 0, 100))) return own;

            (int potency, int turns) = PlainForce(set.Afflicts);
            string applied = Apply(turn, target, set.Afflicts, potency, turns, 1, log);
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
