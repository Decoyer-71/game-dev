namespace Jianghu.Core.Combat
{
    /// <summary>
    /// 무공이 아니라 **몸에 밴 것**이 싸움에 얹는 몫. 단전이 개화한 사람의 특성망이 채운다. 적과 측정용 대전자는 언제나 <see cref="None"/> 이다.
    /// 단위는 모두 화면에 적는 그대로다(%p · %). 체력 · 공격 · 방어처럼 능력치에 있는 것은 <see cref="Characters.CharacterStats"/> 에 바로 더하고 여기 두지 않는다.
    /// </summary>
    public sealed class InnateGift
    {
        public static readonly InnateGift None = new InnateGift();

        /// <summary>명중 · 치명률 · 회피 · 막기 · 반격 · 상태이상 저항(%p).</summary>
        public int Accuracy { get; }
        public int Crit { get; }
        public int Evasion { get; }
        public int Block { get; }
        public int Counter { get; }
        public int Resist { get; }

        /// <summary>치명타의 피해에 더하는 몫(%). 20 이면 두 배가 2.2 배가 된다.</summary>
        public int CritPower { get; }

        /// <summary>모든 타격의 위력에 곱하는 몫(%).</summary>
        public int Power { get; }

        /// <summary>무시하는 방어(%). 유형 숙달과 형태소의 것에 더해지고 100 을 넘지 않는다.</summary>
        public int Pierce { get; }

        /// <summary>합마다 더 차는 기력과, 초식에 덜 드는 기력(%).</summary>
        public int QiRegen { get; }
        public int QiSave { get; }

        /// <summary>찬 무공이 주는 이득 모두에 곱하는 몫(%) — 삼화취정. 무공의 대가(음수)는 키우지 않는다.</summary>
        public int ArtLift { get; }

        public InnateGift(int accuracy = 0, int crit = 0, int critPower = 0, int evasion = 0, int resist = 0, int power = 0, int pierce = 0, int block = 0, int counter = 0, int qiRegen = 0, int qiSave = 0, int artLift = 0)
        {
            Accuracy = accuracy; Crit = crit; CritPower = critPower; Evasion = evasion;
            Resist = resist; Power = power; Pierce = pierce; Block = block;
            Counter = counter; QiRegen = qiRegen; QiSave = qiSave; ArtLift = artLift;
        }

        internal double Lift(double gain) => gain > 0 ? gain * (100 + ArtLift) / 100.0 : gain;
    }
}
