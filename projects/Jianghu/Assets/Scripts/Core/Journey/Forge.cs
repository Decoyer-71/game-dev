using System;
using System.Collections.Generic;
using Jianghu.Core.Rng;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 대장간의 모루 — 팔기 아까운 장비를 녹여 쓴다.
    /// **합성**은 같은 등급 셋을 녹여 한 등급 위의 하나를 얻는다. **강화**는 한 장비에 다른 장비를 녹여 넣어 +5 까지 올린다.
    /// 몸에 찬 것, 이야기에서 얻은 것, 잠근 것은 녹이지 않는다(<see cref="JourneyState.CanSell"/> 과 같다).
    /// </summary>
    public static class Forge
    {
        public const int FuseCount = 3;
        private const string FuseMark = "합성";

        /// <summary>셋을 녹일 수 없으면 까닭을, 있으면 null 을 준다.</summary>
        public static string WhyNotFuse(JourneyState state, IReadOnlyList<GearItem> feed)
        {
            if (feed.Count != FuseCount) return "같은 등급 " + FuseCount + "개 필요";
            for (int i = 0; i < feed.Count; i++)
            {
                if (!state.CanSell(feed[i])) return "녹일 수 없는 장비";
                if (feed[i].Grade != feed[0].Grade) return "같은 등급끼리만 합성";
                for (int k = 0; k < i; k++) if (feed[k] == feed[i]) return "같은 장비 두 번";
            }
            return feed[0].Grade == GearGrade.Mythic ? "신화는 가장 높은 등급" : null;
        }

        /// <summary>
        /// 셋을 녹인다. 나오는 것의 자리(병기 · 모자 …)는 넣은 셋 가운데 하나의 자리다 — 셋을 같은 자리로 맞추면 그 자리가 나온다.
        /// 몇 번째 합성인지로 정해지므로 저장을 되돌려 다시 굴릴 수 없다.
        /// </summary>
        public static GearItem Fuse(StoryLibrary library, JourneyState state, IReadOnlyList<GearItem> feed)
        {
            string problem = WhyNotFuse(state, feed);
            if (problem != null) throw new InvalidOperationException(problem);
            var rng = new XorShiftRandom(unchecked(state.Seed * 3266489917u + (uint)state.MarkOf(FuseMark) * 668265263u + 17u) | 1u);
            rng.NextUInt();
            GearItem made = Loot.Pick(library, state, feed[rng.Range(0, feed.Count)].Origin.Slot, feed[0].Grade + 1, rng);
            foreach (GearItem each in feed) state.Melt(each);
            state.AddMark(FuseMark, 1);
            state.Gain(made);
            return made;
        }

        public static string WhyNotTemper(JourneyState state, GearItem target, IReadOnlyList<GearItem> feed)
        {
            if (target.Level >= GearItem.MaxLevel) return "더 벼릴 수 없는 장비";
            if (feed.Count == 0) return "재료 필요";
            foreach (GearItem each in feed) if (each == target || !state.CanSell(each)) return "녹일 수 없는 장비";
            return null;
        }

        /// <summary>재료를 녹여 넣는다. 넘친 힘은 다음 단계에 남는다.</summary>
        public static void Temper(JourneyState state, GearItem target, IReadOnlyList<GearItem> feed)
        {
            string problem = WhyNotTemper(state, target, feed);
            if (problem != null) throw new InvalidOperationException(problem);
            foreach (GearItem each in feed)
            {
                state.Melt(each);
                target.Heat += each.Worth;
            }
        }
    }
}
