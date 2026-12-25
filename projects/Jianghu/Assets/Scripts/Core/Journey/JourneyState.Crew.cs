using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Journey
{
    /// <summary>소속 문파와, 함께 걷는 사람들의 몸.</summary>
    public sealed partial class JourneyState
    {
        private readonly Dictionary<string, JourneyState> crew = new Dictionary<string, JourneyState>();

        /// <summary>동료마다의 몸 — 나와 같은 규칙으로 레벨이 오르고 무공을 닦는다. 이름은 그 사람의 인연 이름이다.</summary>
        public IReadOnlyDictionary<string, JourneyState> Crew => crew;

        internal void Admit(string who, JourneyState body) => crew[who] = body;

        // ─────────────── 소속 ───────────────

        private static string SchoolMark(string school) => "소속:" + school;

        /// <summary>그 문파의 사람인가. 제 문파의 무공만 배운다(<see cref="Affinity.CanLearn"/>).</summary>
        public bool BelongsTo(string school) => !string.IsNullOrEmpty(school) && MarkOf(SchoolMark(school)) != 0;

        public void Join(string school) => SetMark(SchoolMark(school), 1);

        // ─────────────── 맡아 둔 서책 ───────────────

        private const string BookPrefix = "서책:";

        /// <summary>내가 익힐 수 없어 그 문파 사람을 위해 맡아 둔 무공과 그 경지.</summary>
        public List<(MartialArt art, int stage)> KeptBooks(string school = null)
        {
            var kept = new List<(MartialArt, int)>();
            foreach (KeyValuePair<string, int> mark in marks)
            {
                if (!mark.Key.StartsWith(BookPrefix, StringComparison.Ordinal)) continue;
                MartialArt art = StoryLibrary.FindArt(mark.Key.Substring(BookPrefix.Length));
                if (art != null && (school == null || art.School == school)) kept.Add((art, mark.Value));
            }
            return kept;
        }

        internal void KeepBook(MartialArt art, int stage) => SetMark(BookPrefix + art.Name, Math.Max(stage, MarkOf(BookPrefix + art.Name)));

        /// <summary>맡아 둔 서책 가운데 그 사람이 익힐 수 있는 것을 건넨다. 새로 익힌 것을 돌려준다.</summary>
        internal List<LearnedArt> HandBooks(JourneyState to)
        {
            var learned = new List<LearnedArt>();
            foreach ((MartialArt art, int stage) in KeptBooks())
            {
                if (!Affinity.CanLearn(to, art) || !Succession.IsOpen(to, art)) continue;
                SetMark(BookPrefix + art.Name, 0);
                if (to.LearnAt(art, stage) is LearnedArt fresh) learned.Add(fresh);
            }
            return learned;
        }

        /// <summary>처음부터 그 경지로 익힌다. 이미 알면 null.</summary>
        internal LearnedArt LearnAt(MartialArt art, int stage) =>
            Learn(art, AlignmentCurve.SessionsToReach(art.Alignment ?? Alignment, MartialStage.ProficiencyForStage(stage)));

        // ─────────────── 장비를 주고받기 ───────────────

        /// <summary>건넬 수 있는가. 쥔 병기는 같은 종류의 다른 것이 있어야 내려놓는다.</summary>
        public bool CanHandOver(GearItem item) => items.Contains(item) && !item.Origin.Keepsake && (!IsWorn(item) || CanTakeOff(item) || Spare(item) != null);

        public void HandOver(GearItem item, JourneyState to)
        {
            if (!CanHandOver(item) || to == this) throw new InvalidOperationException("건넬 수 없는 장비다: " + item.Name);
            if (IsWorn(item)) { if (Spare(item) is GearItem other) Wear(other); else TakeOff(item); }
            items.Remove(item);
            to.Gain(item);
        }

        /// <summary>같은 자리에 찰 다른 장비 가운데 가장 좋은 것.</summary>
        private GearItem Spare(GearItem item)
        {
            GearItem best = null;
            foreach (GearItem each in items)
                if (each != item && GearItem.SeatOf(each.Origin) == GearItem.SeatOf(item.Origin) && (best == null || each.Grade > best.Grade)) best = each;
            return best;
        }

        // ─────────────── 고루 닦기 ───────────────

        /// <summary>싸움에 들고 나가는 가장 센 초식 — 절대비기, 깊은 계층, 깊은 성취 순서다.</summary>
        public LearnedArt BestAttack
        {
            get
            {
                LearnedArt best = null;
                foreach (LearnedArt art in arts)
                    if (art.Art.Kind == ArtKind.Attack && CanWield(art.Art) && (best == null || Weight(art) > Weight(best))) best = art;
                return best;
                int Weight(LearnedArt art) => (art.Art.Secret != null ? 1000 : 0) + (int)art.Art.Tier * 100 + art.Stage;
            }
        }

        public bool CanTrainAny() => arts.Exists(a => IsWorn(a) && CanTrain(a));

        /// <summary>찬 무공을 낮은 것부터 고루 닦는다. 심득이 모자랄 때까지. 몇 번 닦았는지 돌려준다.</summary>
        public int TrainEvenly()
        {
            int times = 0;
            while (true)
            {
                LearnedArt next = null;
                foreach (LearnedArt art in arts) if (IsWorn(art) && CanTrain(art) && (next == null || art.Stage < next.Stage)) next = art;
                if (next == null) return times;
                Train(next, WillBeGreat());
                times++;
            }
        }
    }
}
