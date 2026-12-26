using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Journey
{
    /// <summary>구결 세트를 맞추는 길잡이 — 찬 세 무공 가운데 어느 자리가 비었고, 그 자리를 무엇으로 채울 수 있는가.</summary>
    public static class SetSeek
    {
        public static readonly IReadOnlyList<ArtKind> Seats = new[] { ArtKind.Attack, ArtKind.Internal, ArtKind.Movement };

        /// <summary>그 구결이 들지 않은 자리들.</summary>
        public static List<ArtKind> Lacking(JourneyState body, ElementSet set)
        {
            var lacking = new List<ArtKind>();
            foreach (ArtKind seat in Seats) if (!set.IsIn(body.EquippedIn(seat)?.Art)) lacking.Add(seat);
            return lacking;
        }

        /// <summary>무공 이름에서 이 구결로 치는 글자의 자리. 이름에 드러나지 않으면(절대비기) -1 이다.</summary>
        public static int At(MartialArt art, ElementSet set)
        {
            if (art == null || art.Secret != null || !set.IsIn(art)) return -1;
            foreach (Morpheme letter in MartialArtFactory.Decompose(art).Body)
                if (set.Letters.IndexOf(letter.Korean) >= 0) return art.Name.IndexOf(letter.Korean);
            return -1;
        }

        /// <summary>그 자리에 바로 찰 수 있는, 이미 익힌 무공. 가장 많이 닦은 것을 고른다.</summary>
        public static LearnedArt Ready(JourneyState body, ElementSet set, ArtKind seat)
        {
            LearnedArt best = null;
            foreach (LearnedArt art in body.Arts)
                if (art.Art.Kind == seat && set.IsIn(art.Art) && body.CanWield(art.Art) && (best == null || art.Stage > best.Stage)) best = art;
            return best;
        }

        /// <summary>아직 익히지 않았으나 이 사람이 배울 수 있는, 그 구결이 든 무공. 서열이 열린 것과 낮은 것부터다.</summary>
        public static List<MartialArt> Teachable(JourneyState body, ElementSet set, ArtKind? seat = null)
        {
            var found = new List<MartialArt>();
            foreach (MartialArt art in MartialArtCatalog.All)
                if ((seat == null || art.Kind == seat) && art.Secret == null && body.Find(art.Name) == null && Affinity.CanLearn(body, art) && set.IsIn(art)) found.Add(art);
            // 같은 값끼리는 카탈로그의 차례를 지킨다.
            var order = new Dictionary<MartialArt, int>();
            foreach (MartialArt art in found) order.Add(art, (Succession.IsOpen(body, art) ? 0 : 100000) + (art.IsWandererArt ? 10000 : 0) + (int)ArtLadder.RankOf(art) * 1000 + order.Count);
            found.Sort((a, b) => order[a].CompareTo(order[b]));
            return found;
        }
    }
}
