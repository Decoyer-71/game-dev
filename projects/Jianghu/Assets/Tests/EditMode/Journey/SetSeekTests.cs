using System.Collections.Generic;
using System.Linq;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using NUnit.Framework;

namespace Jianghu.Tests.Journey
{
    /// <summary>구결 세트의 길잡이(2026-12-26 사용자 지시 155). 띠가 대는 이름은 모두 참말이어야 한다.</summary>
    public sealed class SetSeekTests
    {
        private static StoryLibrary Library => StoryContentTests.Load();

        private static ElementSet Set(char letter) => ElementSet.All.First(s => s.Letter == letter);

        private static JourneyState Hero(params string[] arts)
        {
            JourneyState state = Playthrough.Begin(Library, "사파", 5u);
            foreach (string name in arts) state.Equip(state.Find(name) ?? state.Learn(MartialArtCatalog.ByName(name)));
            return state;
        }

        [Test]
        public void 이름에서_짚은_글자는_그_구결의_글자다()
        {
            int seen = 0;
            foreach (MartialArt art in MartialArtCatalog.All)
                foreach (ElementSet set in ElementSet.In(art))
                {
                    int at = SetSeek.At(art, set);
                    if (art.Secret != null) { Assert.AreEqual(-1, at, art.Name); continue; }
                    Assert.GreaterOrEqual(at, 0, art.Name + " " + set.Name);
                    Assert.GreaterOrEqual(set.Letters.IndexOf(art.Name[at]), 0, art.Name + " " + set.Name);
                    seen++;
                }
            Assert.Greater(seen, 188);
        }

        [Test]
        public void 빈_자리가_없으면_세트가_선다()
        {
            JourneyState state = Hero("음수유공", "유수피술");
            CollectionAssert.DoesNotContain(SetSeek.Lacking(state, Set('수')), ArtKind.Internal);
            CollectionAssert.DoesNotContain(SetSeek.Lacking(state, Set('수')), ArtKind.Movement);
            foreach (ElementSet set in ElementSet.All)
            {
                bool whole = ElementSet.Shared(state.EquippedIn(ArtKind.Attack)?.Art, state.EquippedIn(ArtKind.Internal)?.Art, state.EquippedIn(ArtKind.Movement)?.Art).Contains(set);
                Assert.AreEqual(whole, SetSeek.Lacking(state, set).Count == 0, set.Name);
            }
        }

        [Test]
        public void 배울_수_있다고_댄_무공은_정말_배울_수_있고_아직_모른다()
        {
            foreach (string side in new[] { "정파", "사파", "마교" })
            {
                JourneyState state = Playthrough.Begin(Library, side, 5u);
                foreach (ElementSet set in ElementSet.All)
                {
                    List<MartialArt> found = SetSeek.Teachable(state, set);
                    foreach (MartialArt art in found)
                    {
                        Assert.IsTrue(set.IsIn(art) && Affinity.CanLearn(state, art) && art.Secret == null, art.Name);
                        Assert.IsNull(state.Find(art.Name), art.Name);
                    }
                    // 서열이 열린 것이 앞에 선다.
                    List<bool> open = found.Select(a => Succession.IsOpen(state, a)).ToList();
                    CollectionAssert.AreEqual(open.OrderByDescending(o => o), open);
                }
            }
        }
    }
}
