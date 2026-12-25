using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 사문의 무공을 되살린다. 연무장이 그려지지 않은 먼 문파에서 온 동료가 어깨너머로 본 것을 제 심득으로 더듬어 익힌다. 서열은 여기서도 지킨다.
    /// 연무장이 있는 문파의 무공은 여기서 되살리지 않는다 — 그곳에 가서 배운다(<see cref="Sect"/>).
    /// </summary>
    public static class Heritage
    {
        /// <summary>되살리는 데 드는 심득. 공적이 들지 않는 대신 전수보다 비싸다.</summary>
        public const int Lore = 12;

        /// <summary>아직 되살리지 못한 제 문파의 무공. 이름난 문파의 사람이 아니거나 연무장이 있으면 비어 있다.</summary>
        public static List<MartialArt> Of(StoryLibrary library, Companion who, JourneyState body)
        {
            var left = new List<MartialArt>();
            foreach (Sect sect in library.Sects) if (sect.Name == who.School) return left;
            foreach (MartialArt art in MartialArtCatalog.All)
                if (art.School == who.School && art.Secret == null && body.Find(art.Name) == null) left.Add(art);
            return left;
        }

        public static bool CanRecover(JourneyState body, MartialArt art) => body.Lore >= Lore && body.Find(art.Name) == null && Affinity.CanLearn(body, art) && Succession.IsOpen(body, art);

        public static LearnedArt Recover(JourneyState body, MartialArt art)
        {
            if (!CanRecover(body, art)) throw new InvalidOperationException("아직 되살릴 수 없다: " + art.Name);
            body.EarnLore(-Lore);
            return body.Learn(art);
        }
    }
}
