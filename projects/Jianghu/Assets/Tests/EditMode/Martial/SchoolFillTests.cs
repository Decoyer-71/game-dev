using System.Collections.Generic;
using System.Linq;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Tests.Journey;
using NUnit.Framework;

namespace Jianghu.Tests.Martial
{
    /// <summary>문파마다 무공이 열 가지가 되는가, 그것이 규칙에 맞고 저마다의 색을 지니며 얻을 길이 있는가(2026-12-26 사용자 지시 141).</summary>
    public sealed class SchoolFillTests
    {
        private const int Enough = 10, OldCount = 138;

        private static List<MartialArt> Fresh() => MartialArtCatalog.All.Skip(OldCount).ToList();

        [Test]
        public void 모든_문파와_세력의_무공이_절대비기까지_열을_넘는다()
        {
            foreach (string school in Affinity.Schools)
            {
                List<MartialArt> arts = ArtLadder.Of(school);
                string kinds = string.Join(" · ", new[] { ArtKind.Attack, ArtKind.Internal, ArtKind.Movement }.Select(k => k.ToKorean() + " " + arts.Count(a => a.Kind == k)));
                string ranks = string.Join(" · ", Enumerable.Range(1, 4).Select(r => ArtLadder.RankNames[r] + " " + arts.Count(a => (int)ArtLadder.RankOf(a) == r)));
                TestContext.WriteLine(school + " " + arts.Count + " — " + kinds + " — " + ranks);
                Assert.GreaterOrEqual(arts.Count, Enough, school);
                Assert.GreaterOrEqual(arts.Count(a => a.Kind == ArtKind.Internal && a.Secret == null), 2, school + " 내공");
                Assert.GreaterOrEqual(arts.Count(a => a.Kind == ArtKind.Movement), 2, school + " 경공");
                foreach (ArtRank rank in new[] { ArtRank.Entry, ArtRank.Middle, ArtRank.Upper }) Assert.IsTrue(arts.Any(a => ArtLadder.RankOf(a) == rank && a.Kind == ArtKind.Attack), school + " — " + ArtLadder.RankNames[(int)rank] + " 초식이 없다.");
            }
        }

        [Test]
        public void 채운_무공은_글자_규칙을_지키고_문파의_병기와_길을_따른다()
        {
            Assert.AreEqual(50, Fresh().Count);
            Assert.AreEqual(MartialArtCatalog.All.Count, MartialArtCatalog.All.Select(a => a.Name).Distinct().Count(), "이름이 겹친다.");
            foreach (MartialArt art in Fresh())
            {
                Assert.IsEmpty(ArtCompositionRule.Validate(MartialArtFactory.Decompose(art), art.Tier).Select(v => v.Message), art.Name);
                Assert.AreEqual(Affinity.SideOf(art.School), art.Alignment, art.Name);
                School school = SchoolCatalog.ByName(art.School);
                if (school != null && art.Kind == ArtKind.Attack) Assert.Contains(art.Discipline, school.Weapons.ToList(), art.School + " " + art.Name);
            }
        }

        [Test]
        public void 채운_무공은_같은_문파의_다른_무공과_힘이_다르다()
        {
            string Force(MartialArt art) => art.Discipline + ":" + string.Join(",", MartialArtFactory.Decompose(art).Body.Where(m => m.Category != MorphemeCategory.Background).Select(m => m.Category + m.Meaning).OrderBy(x => x));
            foreach (MartialArt art in Fresh())
                foreach (MartialArt other in MartialArtCatalog.BySchool(art.School))
                    if (other != art) Assert.AreNotEqual(Force(art), Force(other), art.School + " — 이름만 다른 무공: " + art.Name + " · " + other.Name);
        }

        [Test]
        public void 문파마다_제_무공만으로_구결_세트를_둘_넘게_짠다()
        {
            foreach (string school in Affinity.Schools)
            {
                List<MartialArt> arts = MartialArtCatalog.BySchool(school);
                var sets = new HashSet<ElementSet>();
                foreach (MartialArt a in arts.Where(x => x.Kind == ArtKind.Attack))
                    foreach (MartialArt b in arts.Where(x => x.Kind == ArtKind.Internal))
                        foreach (MartialArt c in arts.Where(x => x.Kind == ArtKind.Movement))
                            sets.UnionWith(ElementSet.Shared(a, b, c));
                TestContext.WriteLine(school + " " + sets.Count + " — " + string.Join(" · ", sets.Select(s => s.Name)));
                Assert.GreaterOrEqual(sets.Count, Fresh().Any(a => a.School == school) ? 2 : 1, school);
            }
        }

        [Test]
        public void 전승무공과_작은_문파의_끝은_정통무공_둘을_모두_대성해야_열린다()
        {
            int twins = 0;
            foreach (string school in Affinity.Schools)
            {
                List<MartialArt> hard = MartialArtCatalog.BySchool(school).Where(a => ArtLadder.NeedsOf(a).Count > 1).ToList();
                Assert.AreEqual(1, hard.Count, school);
                Assert.AreEqual(ArtRank.Upper, ArtLadder.RankOf(hard[0]), hard[0].Name);
                Assert.AreEqual(2, ArtLadder.NeedsOf(hard[0]).Count, hard[0].Name);
                foreach (string need in ArtLadder.NeedsOf(hard[0])) Assert.AreEqual(ArtRank.Middle, ArtLadder.RankOf(MartialArtCatalog.ByName(need)), hard[0].Name + " ← " + need);
                twins++;
            }
            Assert.AreEqual(Affinity.Schools.Count, twins);
            foreach (MartialArt art in MartialArtCatalog.All.Where(a => a.Tier == ArtTier.Legacy)) Assert.AreEqual(2, ArtLadder.NeedsOf(art).Count, art.Name);
        }

        [Test]
        public void 문파무공마다_얻는_길이_있다()
        {
            // 연무장이 있으면 그곳에서, 없으면 그 문파의 동료가 되살린다.
            StoryLibrary library = StoryContentTests.Load();
            var lost = new List<string>();
            foreach (string school in Affinity.Schools)
            {
                Sect hall = library.Sects.FirstOrDefault(s => s.Name == school);
                foreach (MartialArt art in MartialArtCatalog.BySchool(school))
                    if (hall != null ? hall.Arts.All(l => l.Art != art) : library.Companions.All(c => c.School != school)) lost.Add(school + " " + art.Name);
            }
            Assert.IsEmpty(lost, "얻을 길이 없는 무공");
        }
    }
}
