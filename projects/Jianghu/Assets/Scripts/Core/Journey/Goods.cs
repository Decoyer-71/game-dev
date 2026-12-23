namespace Jianghu.Core.Journey
{
    /// <summary>물건 — 캐고 줍고 사서 쓰거나, 선물하거나, 판다. 가진 수는 강호의 기억에 적힌다(<see cref="MarkOf"/>).</summary>
    public sealed class Goods
    {
        public string Name { get; internal set; }
        public string About { get; internal set; }

        /// <summary>가게에서 사는 값. 팔 때는 반값이다. 0 이면 사고팔 수 없다.</summary>
        public int Price { get; internal set; }

        /// <summary>쓰면 가라앉는 내상(%). 0 이면 쓰는 물건이 아니다.</summary>
        public int Heals { get; internal set; }

        public int SellPrice => Price / 2;

        /// <summary>이야기의 조건이 <c>물건:약초>=3</c> 으로 읽는다.</summary>
        public static string MarkOf(string name) => "물건:" + name;
    }
}
