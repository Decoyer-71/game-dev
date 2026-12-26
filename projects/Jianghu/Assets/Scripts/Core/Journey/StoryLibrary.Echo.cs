using System;

namespace Jianghu.Core.Journey
{
    // 만상령 — 만상비를 깎고 남은 돌로 만든 패. 하나를 끼우면 그림자와 한 번 겨룬다.
    // 사람들과 사이가 깊어지며 넉넉히 받고, 지기는 열흘마다 하나씩 더 챙겨 준다. 공고의 보수에도 이따금 끼어 있다.
    public sealed partial class StoryLibrary
    {
        public const string EchoKeyName = "만상령";

        /// <summary>지기가 만상령을 다시 챙겨 줄 때까지의 날수. 보상을 다 받은 뒤에도 비석 앞에 설 길이 남는다.</summary>
        public const int KeyDays = 10;

        /// <summary>공고에 만상령이 끼어 있을 확률(%).</summary>
        public const int NoticeKeyChance = 30;

        private const string FirstKeyMark = "만상령:첫걸음";
        private static string KeyDayMark(string who) => "만상령받은날:" + who;

        public Goods EchoKey => goods[EchoKeyName];

        /// <summary>비친 그림자가 하나라도 있는 비석을 처음 찾은 사람은 그 아래에서 만상령 하나를 줍는다. 주웠으면 true.</summary>
        public bool FindFirstKey(JourneyState state)
        {
            if (state.MarkOf(FirstKeyMark) != 0 || BeatenBosses(state).Count == 0) return false;
            state.SetMark(FirstKeyMark, 1);
            state.Gain(EchoKey, 1);
            return true;
        }

        /// <summary>
        /// 보상과 따로 건네받을 만상령의 수 — 보상에 만상령이 없던 때에 이미 받아 간 단계의 몫과, 지기가 열흘마다 챙겨 주는 것.
        /// </summary>
        public int KeysDue(JourneyState state, Acquaintance kin)
        {
            if (!kin.IsMet(state) || Bond.IsWary(state, kin.Name)) return 0;
            int due = 0;
            foreach (BondGift gift in kin.Gifts) if (kin.IsShort(state, gift)) due += KeysIn(gift);
            return due + (DaysToKey(state, kin) == 0 ? 1 : 0);
        }

        /// <summary>지기가 만상령을 다시 챙겨 줄 때까지 남은 날. 아직 지기의 보상을 받지 않았으면 -1.</summary>
        public int DaysToKey(JourneyState state, Acquaintance kin)
        {
            BondGift last = kin.Gifts[kin.Gifts.Count - 1];
            if (last.Level > Bond.Level(state, kin.Name) || !kin.HasTaken(state, last)) return -1;
            return Math.Max(0, state.MarkOf(KeyDayMark(kin.Name)) + KeyDays - state.Day);
        }

        /// <summary>밀린 만상령을 건네받는다. 받은 수를 돌려준다.</summary>
        public int TakeKeys(JourneyState state, Acquaintance kin)
        {
            int due = KeysDue(state, kin);
            if (due == 0) return 0;
            state.Gain(EchoKey, due);
            kin.SettleShort(state);
            if (DaysToKey(state, kin) == 0) state.SetMark(KeyDayMark(kin.Name), state.Day);
            return due;
        }

        /// <summary>단계의 보상을 건네받는다. 지기의 보상이면 그날부터 열흘을 센다.</summary>
        public System.Collections.Generic.List<string> TakeGift(JourneyState state, Acquaintance kin, BondGift gift)
        {
            var got = kin.Take(state, gift);
            if (gift == kin.Gifts[kin.Gifts.Count - 1]) state.SetMark(KeyDayMark(kin.Name), state.Day);
            return got;
        }

        public static int KeysIn(BondGift gift)
        {
            int keys = 0;
            foreach (Boon boon in gift.Boons) if (boon.Kind == BoonKind.Goods && boon.Goods.Name == EchoKeyName) keys += boon.Amount;
            return keys;
        }

        /// <summary>이 공고의 보수에 만상령이 끼어 있는가. 여정마다 정해져 있어 저장을 되돌려도 같다.</summary>
        public bool HidesKey(JourneyState state, Notice notice)
        {
            uint roll = 2166136261u ^ state.Seed;
            foreach (char letter in notice.Name) roll = unchecked((roll ^ letter) * 16777619u);
            return (roll ^ roll >> 15) % 100 < NoticeKeyChance;
        }
    }
}
