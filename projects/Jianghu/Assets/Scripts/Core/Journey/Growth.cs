using System;
using System.Collections.Generic;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 삼단전(三丹田). 상단전은 신(神) — 무공을 이해하는 힘(오성)과 신법, 중단전은 기(氣) — 힘, 하단전은 정(精) — 몸.
    /// 하나마다 하는 일이 하나라 화면에서 한 낱말로 말할 수 있다.
    /// </summary>
    public enum Dantian { Upper = 0, Middle = 1, Lower = 2 }

    /// <summary>타고난 특성 하나. 이름, 하는 일, 풀이.</summary>
    public sealed class Trait
    {
        public string Name { get; internal set; }
        public string Effect { get; internal set; }
        public string About { get; internal set; }

        /// <summary>짐이 되는 특성(제약).</summary>
        public bool Burden { get; internal set; }
    }

    /// <summary>
    /// 사람마다 다른 자라는 결(<c>Story/heroes.txt</c>). 레벨이 오를 때 세 단전이 저절로 자라고, 얼마나 빨리 자라는지가 여기 적힌다.
    /// </summary>
    public sealed class Growth
    {
        public static readonly string[] Names = { "상단전", "중단전", "하단전" };

        /// <summary>특성이 없는 사람. 옛 규칙(깨달음 하나로 고르게 자람)과 똑같이 자란다.</summary>
        public static readonly Growth Plain = new Growth();

        private readonly int[] rates = { 100, 100, 100 };
        private readonly List<Trait> traits = new List<Trait>();

        /// <summary>단전이 자라는 빠르기(%). 100 이 보통이다.</summary>
        public int RateOf(Dantian which) => rates[(int)which];

        /// <summary>쌓은 단전 가운데 몸이 꺼내 쓰는 몫(%).</summary>
        public int Release { get; private set; } = 100;

        /// <summary>운기조식 대성공에 더하는 확률(%p).</summary>
        public int Fortune { get; private set; }

        /// <summary>싸움에서 얻는 경험에 더하는 몫(%).</summary>
        public int Learning { get; private set; }

        public IReadOnlyList<Trait> Traits => traits;

        /// <summary><c>성장: 상 200, 중 200, 하 200</c> · <c>발휘: 70</c> · <c>특성: 이름 / 하는 일 / 풀이</c> · <c>제약:</c> 도 같다</summary>
        internal static Growth Read(TextBlock b)
        {
            var growth = new Growth { Release = b.GetInt("발휘", 100), Fortune = b.GetInt("운기", 0), Learning = b.GetInt("경험", 0) };
            foreach (string each in b.GetList("성장"))
            {
                int which = "상중하".IndexOf(each[0]);
                if (which < 0) throw new FormatException(b.Name + ": 성장은 '상 100, 중 100, 하 100' 이다 — " + each);
                growth.rates[which] = int.Parse(each.Substring(1).Trim());
            }
            foreach (string key in new[] { "특성", "제약" })
                foreach (string line in b.GetAll(key))
                {
                    string[] part = line.Split('/');
                    if (part.Length != 3) throw new FormatException(b.Name + ": " + key + "은 '이름 / 하는 일 / 풀이' 다 — " + line);
                    growth.traits.Add(new Trait { Name = part[0].Trim(), Effect = part[1].Trim(), About = part[2].Trim(), Burden = key == "제약" });
                }
            return growth;
        }

        /// <summary>따로 얻은 단전(영약 · 기연)이 쌓이는 기억.</summary>
        public static string BonusMark(Dantian which) => "단전:" + Names[(int)which];
    }
}
