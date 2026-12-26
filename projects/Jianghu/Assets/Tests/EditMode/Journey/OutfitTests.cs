using System.Collections.Generic;
using System.IO;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using NUnit.Framework;

namespace Jianghu.Tests.Journey
{
    /// <summary>주인공의 차림과, 차림이 바뀌는 날 풀리는 봉인.</summary>
    public sealed class OutfitTests
    {
        [Test]
        public void 이룬_일이_있어야_차림을_얻고_얻은_뒤에는_골라_입는다()
        {
            StoryLibrary library = StoryContentTests.Load();
            foreach (Protagonist hero in library.Heroes)
                foreach (Outfit outfit in hero.Outfits)
                {
                    JourneyState state = library.Begin(hero, 5u);
                    Assert.IsNull(hero.Claim(state), hero.Name + " 은 떠나는 날부터 차림이 있다.");
                    Assert.AreEqual(hero.Look, hero.LookIn(state));
                    hero.Wear(state, outfit);
                    Assert.AreEqual(hero.Look, hero.LookIn(state), "얻지 않은 " + outfit.Name + " 을 입었다.");
                }
        }

        [Test]
        public void 처음_입은_옷에도_저마다_이름과_풀이가_있다()
        {
            StoryLibrary library = StoryContentTests.Load();
            var names = new HashSet<string>();
            foreach (string background in new[] { "정파", "사파", "마교", "제천성" })
            {
                Protagonist hero = library.HeroOf(background);
                Assert.IsNotEmpty(hero.FirstWear, hero.Name);
                Assert.IsNotEmpty(hero.FirstWearAbout, hero.Name);
                Assert.IsTrue(names.Add(hero.FirstWear), hero.FirstWear);
                Assert.IsNull(hero.OutfitOf(hero.FirstWear), "얻는 차림과 이름이 같다.");
                Assert.AreEqual(hero.FirstWear, hero.WearNameIn(library.Begin(hero, 5u)));
            }
        }

        [Test]
        public void 첫_장을_맺은_위지헌은_법을_든_손의_옷을_입는다()
        {
            StoryLibrary library = StoryContentTests.Load();
            Protagonist hero = library.HeroOf("마교");
            JourneyState state = library.Begin(hero, 5u);
            state.SetMark("마교1_끝", 1);
            Outfit fresh = hero.Claim(state);
            Assert.AreEqual("법을 든 손", fresh.Name);
            Assert.AreEqual(fresh.Look, hero.LookIn(state));
            Assert.IsNull(hero.Claim(state), "같은 차림을 두 번 얻었다.");
            hero.Wear(state, null);
            Assert.AreEqual(hero.Look, hero.LookIn(state));

            JourneyState back = JourneySave.Read(JourneySave.Write(state), StoryLibrary.FindArt, library.Gears, a => library.HeroOf(a).Growth);
            Assert.IsTrue(fresh.IsEarned(back));
            hero.Wear(back, fresh);
            Assert.AreEqual(fresh.Look, hero.LookIn(back));
        }

        [TestCase(1u)]
        [TestCase(2u)]
        [TestCase(3u)]
        [TestCase(4u)]
        public void 소교주가_되는_날_단전의_봉인이_풀린다(uint seed)
        {
            StoryLibrary library = StoryContentTests.Load();
            Protagonist hero = library.HeroOf("마교");
            JourneyState state = library.Begin(hero, seed);
            state.EarnExp(6000);
            state.SetMark(seed % 2 == 0 ? "서리_침묵" : "서리_풀어줌", 1);
            state.SetMark(StoryRunner.SeenMark("불을 꺼뜨린 사람"), 1);
            state.SetMark("마교2_끝", 1);
            state.Place = "천마신교";
            Assert.AreEqual(70, state.Growth.ReleaseIn(state));
            Assert.IsTrue(new List<Trait>(state.Growth.TraitsIn(state)).Exists(t => t.Burden));
            int points = state.PointsOf(Dantian.Middle), held = state.DantianOf(Dantian.Middle);
            Assert.IsTrue(state.HasBloomed(Dantian.Middle), "이 무렵이면 중단전이 핀 뒤라야 한다.");

            // 봉인을 푸는 장면은 7장에 있다(docs/story/미룬 글/위지헌 7장.md). 그 장을 쓰기 전까지는 기억만 남겨 본다.
            state.SetMark("소교주", 1);
            Assert.AreEqual("소교주", hero.Claim(state).Name);
            Assert.IsTrue(hero.WornBy(state).Frees(state.Growth));
            Assert.AreEqual(100, state.Growth.ReleaseIn(state));
            Assert.GreaterOrEqual(state.ReleasedOf(Dantian.Middle), held);
            // 핀 단전은 저절로 세지는 대신 점수를 준다. 봉인에 묶여 있던 깊이가 그날 한꺼번에 점수로 들어온다.
            Assert.GreaterOrEqual(state.PointsOf(Dantian.Middle), points + 3);
            Assert.IsFalse(new List<Trait>(state.Growth.TraitsIn(state)).Exists(t => t.Burden), "봉인이 풀렸는데 제약이 남았다.");
        }

        [Test]
        public void 차림마다_흉상과_모든_도트가_그려져_있다()
        {
            string art = StoryContentTests.Resources();
            Assert.IsTrue(File.Exists(Path.Combine(art, "Dots", "마교주인공.png")), art + " 에 그림이 없다. 길이 틀렸다.");
            var missing = new List<string>();
            foreach (Protagonist hero in StoryContentTests.Load().Heroes)
                foreach (Outfit outfit in hero.Outfits)
                {
                    StringAssert.StartsWith(hero.Look + "_", outfit.Look);
                    foreach (string kind in new[] { "Portraits", "Dots", "Dots/Talk", "Dots/Acts", "Dots/Defend", "Dots/Lotus", "Fishing", "Relief" })
                        if (File.Exists(Path.Combine(art, kind, hero.Look + ".png")) && !File.Exists(Path.Combine(art, kind, outfit.Look + ".png"))) missing.Add(kind + "/" + outfit.Look);
                }
            Assert.IsEmpty(missing, string.Join("\n", missing));
        }
    }
}
