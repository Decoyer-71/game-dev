using System;
using System.Collections.Generic;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 함께 쓰는 짐. 모은 장비는 모두 내 짐에 있고, 데려다니는 동료도 거기서 꺼내 찬다.
    /// 동료의 몸(<see cref="JourneyState.Items"/>)에는 **지금 찬 것**과 **올 때 들고 온 제 것**만 남는다. 벗은 것은 짐으로 돌아온다.
    /// 동료의 제 것과, 내가 이야기에서 얻은 것은 서로 바꿔 차지 않는다.
    /// </summary>
    public sealed class SharedBag
    {
        private readonly StoryLibrary library;
        private readonly JourneyState state;

        public SharedBag(StoryLibrary library, JourneyState state)
        {
            this.library = library ?? throw new ArgumentNullException(nameof(library));
            this.state = state ?? throw new ArgumentNullException(nameof(state));
            Gather();
        }

        /// <summary>올 때부터 제 것이던 장비인가. 같은 이름의 것을 빌려 찼을 수 있다 — 먼저 지닌 것이 제 것이다.</summary>
        public static bool IsOwn(Companion who, JourneyState body, GearItem item)
        {
            if (!who.Owns(item)) return false;
            foreach (GearItem each in body.Items) if (each.Origin == item.Origin) return each == item;
            return false;
        }

        /// <summary>그 사람의 몸. null 이면 나다.</summary>
        internal JourneyState BodyOf(Companion who) => who == null ? state : who.BodyIn(state);

        /// <summary>동료가 벗어 둔 것을 짐으로 거둔다.</summary>
        private void Gather()
        {
            foreach (Companion who in library.Following(state))
            {
                JourneyState body = who.BodyIn(state);
                foreach (GearItem item in new List<GearItem>(body.Items))
                    if (!body.IsWorn(item) && !IsOwn(who, body, item)) { body.Surrender(item); state.Stow(item); }
            }
        }

        /// <summary>그 장비를 지닌 동료. 내 것이면 null.</summary>
        public Companion HolderOf(GearItem item)
        {
            foreach (Companion who in library.Following(state))
                foreach (GearItem each in who.BodyIn(state).Items) if (each == item) return who;
            return null;
        }

        public bool IsWorn(GearItem item) => BodyOf(HolderOf(item)).IsWorn(item);

        /// <summary>그 사람이 고를 수 있는 것 — 짐에 있는 것, 남이 빌려 찬 것, 그 사람의 제 것.</summary>
        public List<GearItem> For(Companion viewer) => Listed((who, body, item) => who == viewer || !IsOwn(who, body, item));

        /// <summary>벼릴 수 있는 것 — 짐과, 동료의 몸에 있는 것 모두.</summary>
        public List<GearItem> All() => Listed((who, body, item) => true);

        private List<GearItem> Listed(Func<Companion, JourneyState, GearItem, bool> shown)
        {
            var all = new List<GearItem>(state.Items);
            foreach (Companion who in library.Following(state))
            {
                JourneyState body = who.BodyIn(state);
                foreach (GearItem item in body.Items) if (shown(who, body, item)) all.Add(item);
            }
            return all;
        }

        /// <summary>그 사람이 찰 수 없는 까닭. 찰 수 있으면 null.</summary>
        public string WhyNotWear(GearItem item, Companion to)
        {
            Companion from = HolderOf(item);
            if (from == to) return null;
            JourneyState body = BodyOf(from);
            if (from != null && IsOwn(from, body, item)) return from.Name + "의 제 물건";
            if (item.Origin.Keepsake) return "이야기에서 얻은 물건, 주인공만 착용";
            return body.CanHandOver(item) ? null : (from == null ? state.HeroName : from.Name) + "의 초식에 필요한 병기";
        }

        /// <summary>찬다. 남이 차고 있던 것이면 그 사람에게서 옮겨 온다.</summary>
        public void Wear(GearItem item, Companion to)
        {
            string problem = WhyNotWear(item, to);
            if (problem != null) throw new InvalidOperationException(problem);
            JourneyState from = BodyOf(HolderOf(item)), body = BodyOf(to);
            if (from != body) { from.Surrender(item); body.Stow(item); }
            body.Wear(item);
            Gather();
        }

        /// <summary>벗을 수 있는가. 빌려 찬 병기는 제 병기로 돌아갈 수 있으면 벗는다.</summary>
        public bool CanTakeOff(GearItem item)
        {
            Companion who = HolderOf(item);
            JourneyState body = BodyOf(who);
            return body.IsWorn(item) && (body.CanTakeOff(item) || who != null && !IsOwn(who, body, item) && body.CanHandOver(item));
        }

        public void TakeOff(GearItem item)
        {
            if (!CanTakeOff(item)) throw new InvalidOperationException("벗을 수 없는 장비다: " + item.Name);
            Companion who = HolderOf(item);
            JourneyState body = BodyOf(who);
            if (who == null || IsOwn(who, body, item)) { body.TakeOff(item); return; }
            body.Surrender(item);
            state.Stow(item);
        }
    }
}
