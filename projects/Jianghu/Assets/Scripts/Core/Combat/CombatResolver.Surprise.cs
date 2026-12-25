using System;

namespace Jianghu.Core.Combat
{
    /// <summary>누가 먼저 쳤는가.</summary>
    public enum Surprise
    {
        None = 0,

        /// <summary>내가 먼저 쳤다.</summary>
        Ours = 1,

        /// <summary>적이 먼저 쳤다.</summary>
        Theirs = 2,
    }

    // 기습 — 땅에서 먼저 친 쪽은 첫 바퀴를 혼자 움직인다. 맞은 쪽은 병기를 뽑느라 한 차례를 잃는다.
    public static partial class CombatResolver
    {
        public sealed partial class LiveBattle
        {
            /// <summary>먼저 맞은 적이 잃고 시작하는 체력(%). 마당에서 이미 한 칼을 맞았다.</summary>
            public const int SurpriseWoundPercent = 12;

            public Surprise Surprise { get; private set; }

            /// <summary>기습으로 시작한다. 아무도 움직이기 전에만 부를 수 있다.</summary>
            public void Catch(Surprise how)
            {
                if (Round > 0) throw new InvalidOperationException("이미 싸움이 시작되었다.");
                Surprise = how;
                if (how == Surprise.Theirs) openers.Clear();             // 뛰쳐나갈 틈이 없다
                if (how != Surprise.Ours) return;
                foreach (Fighter foe in foes) foe.Health = Math.Max(1, foe.Health - foe.Health * SurpriseWoundPercent / 100);
            }

            /// <summary>허를 찔려 이번 차례를 잃는가.</summary>
            private bool IsCaught(Fighter who) => Round <= 1 && Surprise != Surprise.None && who.Team == (Surprise == Surprise.Ours ? TeamSideB : TeamSideA);
        }
    }
}
