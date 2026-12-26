using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using NUnit.Framework;

namespace Jianghu.Tests
{
    public class InventionTests
    {
        private const int Mastery = 200;

        private static JourneyState Wanderer(int realm, params string[] mastered)
        {
            var state = new JourneyState("무명", "청하진", 7u);
            state.Awaken(realm);
            state.Take(TestWeapons.Sword);
            foreach (string name in mastered) state.Learn(StoryLibrary.FindArt(name), Mastery);
            return state;
        }

        private static List<Morpheme> Letters(string word)
        {
            var letters = new List<Morpheme>();
            foreach (char c in word) letters.Add(MorphemeDictionary.Get(c));
            return letters;
        }

        [Test]
        public void 다섯_성에_이르면_그_이름의_글자를_깨친다()
        {
            JourneyState state = Wanderer(0);
            LearnedArt art = state.Learn(StoryLibrary.FindArt("절정검법"));
            Assert.IsEmpty(Invention.KnownLetters(state));

            state.EarnLore(50);
            while (art.Stage < Invention.InsightStage) state.Train(art);
            CollectionAssert.AreEquivalent(Letters("절정"), Invention.KnownLetters(state));
            Assert.AreEqual(1, state.TakeInsights().Count);
            state.EarnLore(50);
            state.Train(art);
            Assert.IsEmpty(state.TakeInsights(), "같은 깨침을 두 번 알리면 안 된다.");
        }

        [Test]
        public void 깨친_글자로_지은_무공은_이름이_수치를_정한다()
        {
            JourneyState state = Wanderer(2, "절정검법", "양화신공");
            int before = state.Day;
            LearnedArt made = Invention.Create(state, Letters("화정절"), ArtKind.Attack, Discipline.Sword);
            Assert.AreEqual("화정절", made.Art.Name);
            ParsedArtName plain = MorphemeParser.Parse("화정절", ArtKind.Attack);
            double leaned = plain.Delta.Attack + (plain.Body[0].Delta.Attack - plain.Body[plain.Body.Count - 1].Delta.Attack) * Invention.Lean / 100.0;
            Assert.AreEqual(leaned, made.Art.Delta.Attack, 1e-9, "첫 글자는 세지고 끝 글자는 약해진다.");
            Assert.AreEqual(before + Invention.Days, state.Day);
            Assert.AreEqual(1, made.Stage);
            Assert.IsNotNull(CrisisRule.FormOf(made.Art), "지은 초식도 살초를 읽을 형이 있어야 한다.");
        }

        [TestCase("절", 2, ArtKind.Attack)]          // 한 글자
        [TestCase("절화", 2, ArtKind.Attack)]        // 형이 없다
        [TestCase("정화", 2, ArtKind.Attack)]        // 치는 글자가 없다
        [TestCase("절정화", 0, ArtKind.Attack)]      // 깨달음이 얕다
        [TestCase("절정뇌", 2, ArtKind.Attack)]      // 모르는 글자
        [TestCase("절정", 2, ArtKind.Internal)]      // 기의 글자가 없다
        public void 이을_수_없는_글자는_까닭을_말한다(string word, int realm, ArtKind kind)
        {
            JourneyState state = Wanderer(realm, "절정검법", "양화신공");
            Assert.IsNull(Invention.Compose(state, Letters(word), kind, Discipline.Sword, out string problem));
            Assert.IsNotEmpty(problem);
        }

        [Test]
        public void 익히지_않은_무기의_초식은_지을_수_없다()
        {
            JourneyState state = Wanderer(2, "절정검법", "양화신공");
            Assert.IsNull(Invention.Compose(state, Letters("화정절"), ArtKind.Attack, Discipline.Spear, out _));
        }

        [Test]
        public void 옛_이름을_지으면_옛_무공이_나온다()
        {
            // 환혈참의 세 글자를 다른 길로 깨친 사람이 같은 이름을 짓는다.
            MartialArt old = StoryLibrary.FindArt("환혈참");
            var teachers = new List<string>();
            foreach (Morpheme letter in Invention.LettersOf(old))
                foreach (MartialArt art in MartialArtCatalog.All)
                    if (art != old && art.Kind == ArtKind.Attack && ((List<Morpheme>)new List<Morpheme>(Invention.LettersOf(art))).Contains(letter)) { teachers.Add(art.Name); break; }
            JourneyState state = Wanderer(6, teachers.ToArray());
            state.Join(old.School);                    // 옛 무공은 그 문파 사람에게만 되살아난다
            Assert.IsNull(Invention.Compose(state, Invention.LettersOf(old), ArtKind.Attack, Invention.Weapons(state)[0], out string early), "서열을 건너뛰고 되살아났다.");
            StringAssert.Contains("궤독벌", early);
            LearnedArt below = state.Find("궤독벌") ?? state.Learn(StoryLibrary.FindArt("궤독벌"));
            while (!state.IsAtPeak(below)) { state.EarnLore(99); state.Train(below); }
            MartialArt made = Invention.Compose(state, Invention.LettersOf(old), ArtKind.Attack, Invention.Weapons(state)[0], out string problem);
            Assert.AreSame(old, made, problem);
        }

        [Test]
        public void 지은_무공은_저장했다_되살려도_같다()
        {
            JourneyState state = Wanderer(6, "절정검법", "양화신공", "피신보");
            state.Equip(Invention.Create(state, Letters("화정절"), ArtKind.Attack, Discipline.Sword));
            Invention.Create(state, Letters("화양"), ArtKind.Internal, Discipline.Sword);
            Invention.Create(state, Letters("화피"), ArtKind.Movement, Discipline.Sword);

            string text = JourneySave.Write(state);
            JourneyState back = JourneySave.Read(text, StoryLibrary.FindArt, TestWeapons.All);
            Assert.AreEqual(text, JourneySave.Write(back));
            Assert.AreEqual("화정절", back.EquippedIn(ArtKind.Attack).Art.Name);
            Assert.AreEqual("화양공", back.Arts[4].Art.Name);
        }

        /// <summary>깨친 글자로 지을 수 있는 이름은 전부 싸울 수 있어야 한다 — 모든 글자를 아는 사람으로 훑는다.</summary>
        [Test]
        public void 지을_수_있는_두_글자_무공은_모두_싸울_수_있다()
        {
            var all = new List<string>();
            foreach (MartialArt art in MartialArtCatalog.All) all.Add(art.Name);
            JourneyState state = Wanderer(0, all.ToArray());
            List<Morpheme> known = Invention.KnownLetters(state);
            int made = 0;
            foreach (ArtKind kind in new[] { ArtKind.Attack, ArtKind.Internal, ArtKind.Movement })
                foreach (Morpheme a in known) foreach (Morpheme b in known)
                {
                    if (a == b) continue;
                    MartialArt art = Invention.Compose(state, new[] { a, b }, kind, Discipline.Sword, out string problem);
                    if (art == null) { Assert.IsNotEmpty(problem); continue; }
                    made++;
                    Assert.GreaterOrEqual(art.QiCost, 0, art.Name);
                    new Combatant("무명", state.Stats, new Loadout(new LearnedArt(art, 10, Alignment.Orthodox)), new List<DisciplineMastery>());
                }
            Assert.Greater(made, 300);
        }

        /// <summary>조합표가 내놓은 것은 전부 그대로 지어져야 하고, 두 글자로 되는 힘은 하나도 빠지지 않아야 한다.</summary>
        [Test]
        public void 조합표는_지을_수_있는_것만_빠짐없이_늘어놓는다()
        {
            JourneyState state = Wanderer(6, "절정검법", "양화신공", "피신보", "환혈참", "유독척", "중뇌창", "호중한보", "쾌풍양공", "풍정단");
            Discipline weapon = Invention.Weapons(state)[0];
            List<Morpheme> known = Invention.KnownLetters(state);
            foreach (ArtKind kind in new[] { ArtKind.Attack, ArtKind.Internal, ArtKind.Movement })
            {
                List<Invention.Recipe> recipes = Invention.Recipes(state, kind);
                Assert.Greater(recipes.Count, 6, kind.ToString());
                var names = new HashSet<string>();
                foreach (Invention.Recipe each in recipes)
                {
                    MartialArt art = Invention.Compose(state, each.Letters, kind, weapon, out string problem);
                    Assert.IsNotNull(art, each.Name + " — " + problem);
                    Assert.AreEqual(each.Name, art.Name);
                    Assert.AreEqual(each.Old != null, !Invention.IsOwn(art), each.Name);
                    Assert.IsTrue(names.Add(each.Name), "두 번 나온 이름 " + each.Name);
                }
                // 부정 글자만 홀로 든 것은 힘이 없어 일부러 뺀다.
                foreach (Morpheme a in known) foreach (Morpheme b in known)
                    if (a != b && !a.IsNegation && !b.IsNegation && Invention.Compose(state, new[] { a, b }, kind, weapon, out _) != null)
                        Assert.IsTrue(recipes.Exists(each => each.Letters.Count == 2 && each.Has(a) && each.Has(b)), kind + " " + a + b);
                TestContext.WriteLine(kind + " 조합 " + recipes.Count);
            }
        }

        [Test]
        public void 모든_글자를_알아도_조합표가_곧바로_나온다()
        {
            var all = new List<string>();
            foreach (MartialArt art in MartialArtCatalog.All) all.Add(art.Name);
            JourneyState state = Wanderer(6, all.ToArray());
            foreach (ArtKind kind in new[] { ArtKind.Attack, ArtKind.Internal, ArtKind.Movement })
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                int count = Invention.Recipes(state, kind).Count;
                TestContext.WriteLine(kind + " 조합 " + count + " · " + watch.ElapsedMilliseconds + "ms");
                Assert.Less(watch.ElapsedMilliseconds, 3000);
            }
        }
    }
}
