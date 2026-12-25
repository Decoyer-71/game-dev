using System.Collections.Generic;

namespace Jianghu.Core.Combat
{
    public static partial class CombatResolver
    {
        /// <summary>
        /// **장검의 박자** — 첫 차례에 바로 뽑고, 그 뒤로는 한 차례 숨을 고른 다음 차례에 한 번 벤다.
        /// 여러 번 치는 초식도 한 칼로 모인다. 기력은 벨 때만 들고, 숨을 고르는 동안은 덜 맞는다.
        /// 두 차례를 합친 피해는 보통 검보다 조금 적다. 대신 기력이 절반이고, 잘 맞고, 약한 상대는 한 번에 눕는다.
        /// </summary>
        public sealed partial class LiveBattle
        {
            public const int StrokePercent = 190, SettledPercent = 70, StrokeAccuracy = 15;
            public const string StrokeTag = "[한 칼]", BreathName = "힘 모으기";

            private readonly bool longSword;
            private bool ready;

            /// <summary>이번 차례에 뽑는가. 뽑지 않으면 숨을 고르고 차례를 마친다. 마비로 잃은 차례는 뽑을 힘을 그대로 남긴다.</summary>
            private bool Draw(List<CombatLogEntry> log)
            {
                hero.Settled = false;
                if (ready)
                {
                    if (hero.ParalyzeTurns > 0) return true;
                    ready = false;
                    hero.Stroke = StrokePercent;
                    return true;
                }
                if (hero.ParalyzeTurns > 0) return true;
                TickStatuses(Round, hero, log);
                if (hero.IsDown) return false;
                if (hero.StaggerLockTurns > 0) hero.StaggerLockTurns--;
                ready = hero.Settled = true;
                log.Add(CombatLogEntry.Incapacitated(Round, hero.Def.Name, BreathName));
                return false;
            }
        }
    }
}
