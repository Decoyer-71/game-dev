using System.Collections.Generic;
using System.Linq;
using Jianghu.Core.Characters;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;
using NUnit.Framework;

namespace Jianghu.Tests.Journey
{
    /// <summary>무공의 서열 · 자연 속성의 합일 · 지은 무공 버리기 · 심득이 나오는 자리(2026-12-26 사용자 지시 113~125).</summary>
    public sealed class LadderTests
    {
        private static MartialArt Art(string name) => MartialArtCatalog.ByName(name);

        private static LearnedArt Master(JourneyState body, string name)
        {
            LearnedArt art = body.Find(name) ?? body.Learn(Art(name));
            while (!body.IsAtPeak(art)) { body.EarnLore(99); body.Train(art); }
            return art;
        }

        // ─────────────── 서열 ───────────────

        [Test]
        public void 서열표의_이름은_모두_있고_같은_문파끼리만_잇는다()
        {
            foreach (string name in ArtLadder.Names) Assert.IsNotNull(Art(name), name);
            foreach (MartialArt art in MartialArtCatalog.All)
                foreach (string below in ArtLadder.NeedsOf(art))
                {
                    Assert.AreEqual(art.School, Art(below).School, art.Name + " ← " + below);
                    Assert.IsFalse(art.IsWandererArt, art.Name + " — 강호무학은 누구나 배운다.");
                }
        }

        [Test]
        public void 문파무공은_빠짐없이_서열에_들고_아래에서부터_모두_닿는다()
        {
            var named = new HashSet<string>(ArtLadder.Names);
            int all = 0;
            foreach (MartialArt art in MartialArtCatalog.All.Where(a => !a.IsWandererArt))
            {
                all++;
                if (!named.Contains(art.Name)) Assert.AreEqual(ArtKind.Movement, art.Kind, art.School + " " + art.Name + " — 서열에 없다. 홀로 서는 것은 작은 문파의 경공뿐이다.");
            }
            foreach (string school in MartialArtCatalog.All.Where(a => !a.IsWandererArt).Select(a => a.School).Distinct())
            {
                List<MartialArt> left = ArtLadder.Of(school);
                var done = new HashSet<string>();
                while (left.Count > 0)
                {
                    List<MartialArt> open = left.Where(a => ArtLadder.NeedsOf(a).All(done.Contains)).ToList();
                    Assert.IsNotEmpty(open, school + " — 되돌이가 있어 닿지 못한다: " + string.Join(", ", left.Select(a => a.Name)));
                    foreach (MartialArt art in open) { done.Add(art.Name); left.Remove(art); }
                }
                Assert.IsTrue(ArtLadder.Of(school).Any(a => ArtLadder.RankOf(a) == ArtRank.Entry && a.Kind == ArtKind.Attack), school + " — 입문 초식이 없다.");
            }
            TestContext.WriteLine("서열에 든 문파무공 " + all);
            Assert.Greater(all, 100);
        }

        [Test]
        public void 배울_수_있는_몸은_남의_무공으로도_서열을_오른다()
        {
            // 이질 무공은 9성이 끝이다. 10성을 바라면 영영 막힌다.
            StoryLibrary library = StoryContentTests.Load();
            foreach (string background in new[] { "정파", "사파", "마교", "제천성" })
            {
                JourneyState state = library.Begin(library.HeroOf(background), 3u);
                foreach (MartialArt art in MartialArtCatalog.All.Where(a => !a.IsWandererArt && Affinity.CanLearn(state, a)))
                    foreach (string below in ArtLadder.NeedsOf(art))
                        Assert.IsTrue(Affinity.CanLearn(state, Art(below)), background + ": " + art.Name + " 은 배우는데 아래의 " + below + " 를 못 배운다.");
            }
            JourneyState yin = library.Begin(library.HeroOf("제천성"), 3u);
            MartialArt goal = Art("유풍명참");
            Assert.IsFalse(Succession.IsOpen(yin, goal));
            Assert.AreEqual("쾌풍절탈 " + Succession.GoalOf(yin, Art("쾌풍절탈")) + "성 필요", Succession.WhyNot(yin, goal));
            Master(yin, "쾌풍절탈");
            Assert.IsTrue(Succession.IsOpen(yin, goal));
            Assert.IsNull(Succession.WhyNot(yin, goal));
        }

        [Test]
        public void 이미_배운_무공은_서열과_상관없이_그대로다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = library.Begin(library.HeroOf("정파"), 3u);
            state.Join("화산파");
            LearnedArt old = state.Learn(Art("존풍쾌절"));
            state.EarnLore(99);
            state.Train(old);
            JourneyState back = JourneySave.Read(JourneySave.Write(state), StoryLibrary.FindArt, library.Gears, a => library.HeroOf(a).Growth);
            Assert.AreEqual(old.Stage, back.Find("존풍쾌절").Stage);
            back.EarnLore(99);
            Assert.IsTrue(back.CanTrain(back.Find("존풍쾌절")));
        }

        [Test]
        public void 때가_이른_서책은_맡아_두었다가_서열이_열리면_익힌다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = library.Begin(library.HeroOf("정파"), 3u);
            state.Join("화산파");
            Assert.IsNull(state.Find("유풍명참"));
            state.SetMark("서책:유풍명참", 2);
            Assert.IsEmpty(library.OpenBooks(state));
            Master(state, "쾌풍절탈");
            List<(string who, LearnedArt art)> opened = library.OpenBooks(state);
            Assert.AreEqual(1, opened.Count);
            Assert.AreEqual("유풍명참", opened[0].art.Art.Name);
            Assert.AreEqual(2, state.Find("유풍명참").Stage);
            Assert.IsEmpty(library.OpenBooks(state));
        }

        // ─────────────── 자연 속성의 합일 ───────────────

        [Test]
        public void 세_무공의_자연이_같아야_세트가_선다()
        {
            ElementSet wind = ElementSet.Of(Art("쾌풍절탈"), Art("쾌풍양공"), Art("섬풍쾌보"));
            Assert.AreEqual('풍', wind.Letter);
            Assert.IsNull(ElementSet.Of(Art("쾌풍절탈"), Art("쾌풍양공"), null));
            Assert.IsNull(ElementSet.Of(Art("쾌풍절탈"), Art("냉음중공"), Art("섬풍쾌보")));
            Assert.AreEqual(5, ElementSet.All.Select(e => e.Afflicts).Distinct().Count());
            foreach (MorphemeCategory category in new[] { MorphemeCategory.Element })
                foreach (Morpheme letter in MorphemeDictionary.All.Where(m => m.Category == category))
                    Assert.IsTrue(ElementSet.All.Any(e => e.Letter == letter.Korean), letter.Korean + " — 세트가 없는 자연이다.");
        }

        [Test]
        public void 세트가_서면_더_아프고_그_자연의_상태이상이_걸린다()
        {
            (double damage, int bled) Fight(string steps)
            {
                double dealt = 0;
                int bled = 0;
                for (uint seed = 1; seed <= 200; seed++)
                {
                    var hero = new Combatant("나", new CharacterStats(600, 200, 14, 4, 8), new Loadout(new LearnedArt(Art("쾌풍절탈"), 60), new LearnedArt(Art("쾌풍양공"), 60), new LearnedArt(Art(steps), 60)), null);
                    var foe = new Combatant("적", new CharacterStats(600, 200, 10, 4, 4), new Loadout(new LearnedArt(Art("유수참탈"), 30)), null);
                    CombatResult result = CombatResolver.Resolve(hero, foe, new XorShiftRandom(seed));
                    dealt += result.Log.Where(l => l.ActorName == "나").Sum(l => l.Damage) / (double)System.Math.Max(1, result.Log.Count(l => l.ActorName == "나"));
                    if (result.Log.Any(l => l.Note != null && l.Note.Contains("출혈"))) bled++;
                }
                return (dealt / 200, bled);
            }
            (double with, int marked) = Fight("섬풍쾌보");
            (double without, int plain) = Fight("계중명보");
            TestContext.WriteLine($"한 수의 피해 {without:F1} → {with:F1} · 출혈이 걸린 싸움 {plain} → {marked} / 200");
            Assert.Greater(with, without);
            Assert.Greater(marked, plain + 50);
        }

        [Test]
        public void 은휴는_처음_글자만으로_얼음_경공을_지어_세트를_채울_수_있다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = library.Begin(library.HeroOf("제천성"), 3u);
            foreach (string name in new[] { "중냉참경", "냉음중공", "거후명보" })
            {
                foreach (Gear gear in library.Gears.Values)
                    if (!state.CanWield(Art(name)) && gear.Slot == GearSlot.Weapon && gear.Kind == Art(name).Discipline) state.Take(gear);
                state.Equip(state.Find(name) ?? state.Learn(Art(name)));
            }
            LearnedArt Worn(ArtKind kind) => state.EquippedIn(kind);
            Assert.AreEqual('냉', ElementSet.OfArt(Worn(ArtKind.Attack).Art).Letter);
            Assert.AreEqual('냉', ElementSet.OfArt(Worn(ArtKind.Internal).Art).Letter);
            Assert.IsNull(ElementSet.OfArt(Worn(ArtKind.Movement).Art), "처음부터 세트가 서 있다.");
            var letters = new List<Morpheme>();
            foreach (char each in "거냉") letters.Add(MorphemeDictionary.All.First(m => m.Korean == each));
            state.EarnLore(200);
            foreach (LearnedArt art in state.Arts.ToList()) while (art.Stage < 6) { state.EarnLore(99); state.Train(art); }
            MartialArt made = Invention.Compose(state, letters, ArtKind.Movement, Discipline.Sword, out string problem);
            Assert.IsNotNull(made, problem);
            state.Equip(Invention.Create(state, letters, ArtKind.Movement, Discipline.Sword));
            Assert.AreEqual('냉', ElementSet.Of(Worn(ArtKind.Attack).Art, Worn(ArtKind.Internal).Art, Worn(ArtKind.Movement).Art).Letter);
        }

        [Test]
        public void 다섯_자연_모두_세트를_채울_길이_있다()
        {
            // 카탈로그에 없는 자리(뇌의 경공)는 글자를 익혀 지어서 채운다.
            foreach (ElementSet set in ElementSet.All)
                foreach (ArtKind kind in new[] { ArtKind.Attack, ArtKind.Internal, ArtKind.Movement })
                {
                    if (MartialArtCatalog.All.Any(a => a.Kind == kind && ElementSet.OfArt(a) == set)) continue;
                    var state = new JourneyState("무명", "청하진", 7u);
                    state.Awaken(6);
                    foreach (string name in new[] { "중뇌양공", "피신보" }) state.Learn(Art(name), 60);
                    var letters = new List<Morpheme>();
                    foreach (char each in "피" + set.Letter) letters.Add(MorphemeDictionary.All.First(m => m.Korean == each));
                    MartialArt made = Invention.Compose(state, letters, kind, Discipline.Sword, out string problem);
                    Assert.IsNotNull(made, set.Name + " " + kind + ": " + problem);
                    Assert.AreSame(set, ElementSet.OfArt(made));
                }
        }

        // ─────────────── 버리기 ───────────────

        private static JourneyState Inventor(out LearnedArt made)
        {
            var state = new JourneyState("무명", "청하진", 7u);
            state.Awaken(6);
            state.Take(TestWeapons.Sword);
            foreach (string name in new[] { "절정검법", "양화신공", "피신보" }) state.Learn(Art(name), 60);
            var letters = new List<Morpheme>();
            foreach (char each in "화정절") letters.Add(MorphemeDictionary.All.First(m => m.Korean == each));
            made = Invention.Create(state, letters, ArtKind.Attack, Discipline.Sword);
            return state;
        }

        [Test]
        public void 지은_무공을_버리면_치른_심득의_절반이_돌아온다()
        {
            JourneyState state = Inventor(out LearnedArt made);
            Assert.AreEqual(0, state.PaidFor(made));
            state.Equip(made);
            state.EarnLore(500);
            int before = state.Lore;
            for (int i = 0; i < 4; i++) state.Train(made);
            int paid = before - state.Lore;
            Assert.AreEqual(paid, state.PaidFor(made), "대성공으로 돌려받은 것은 빼고 센다.");

            JourneyState back = JourneySave.Read(JourneySave.Write(state), StoryLibrary.FindArt, new Dictionary<string, Gear>(), null);
            Assert.AreEqual(paid / 2, back.ReturnFor(back.Find(made.Art.Name)));

            int held = state.Lore;
            Assert.AreEqual(paid / 2, state.Forget(made));
            Assert.AreEqual(held + paid / 2, state.Lore);
            Assert.IsNull(state.Find(made.Art.Name));
            Assert.AreEqual("절정검법", state.EquippedIn(ArtKind.Attack).Art.Name, "빈 자리를 남은 초식이 잇지 않는다.");
            Assert.IsFalse(state.Tactics.Any(t => t.Art == made));
        }

        [Test]
        public void 배운_무공은_버리지_못한다()
        {
            JourneyState state = Inventor(out _);
            LearnedArt learned = state.Find("절정검법");
            Assert.IsFalse(state.CanForget(learned));
            Assert.Throws<System.InvalidOperationException>(() => state.Forget(learned));
        }

        [Test]
        public void 버리고_다시_지어도_심득이_늘거나_단전이_거듭_깊어지지_않는다()
        {
            JourneyState state = Inventor(out LearnedArt made);
            IReadOnlyList<Morpheme> letters = Invention.LettersOf(made.Art);
            state.EarnLore(2000);
            while (!state.IsAtPeak(made)) state.Train(made);
            int lore = state.Lore, depth = state.DantianOf(Dantian.Middle) + state.DantianOf(Dantian.Upper) + state.DantianOf(Dantian.Lower);
            int spent = state.PaidFor(made);
            state.Forget(made);
            Assert.AreEqual(lore + spent / 2, state.Lore);
            LearnedArt again = Invention.Create(state, letters, ArtKind.Attack, Discipline.Sword);
            while (!state.IsAtPeak(again)) { state.EarnLore(99); state.Train(again); }
            int after = state.DantianOf(Dantian.Middle) + state.DantianOf(Dantian.Upper) + state.DantianOf(Dantian.Lower);
            Assert.AreEqual(depth, after, "같은 이름을 다시 지어 단전을 거듭 키운다.");
        }

        // ─────────────── 심득이 나오는 자리 ───────────────

        [Test]
        public void 심득은_허수아비와_대련과_싸움에서만_나온다()
        {
            string folder = System.IO.Path.Combine(StoryContentTests.Resources(), "Story");
            var given = new List<(string scene, string file)>();
            var after = new HashSet<string>(Dummies);
            foreach (string file in System.IO.Directory.GetFiles(folder, "ch*.txt"))
            {
                string scene = "";
                foreach (string raw in System.IO.File.ReadAllLines(file))
                {
                    string line = raw.Trim();
                    if (line.StartsWith("=== ")) scene = line.Substring(4).Trim();
                    if (!line.StartsWith("> ")) continue;
                    string body = line.Substring(2);
                    if (body.StartsWith("[")) body = body.Substring(body.IndexOf(']') + 1).Trim();
                    if (body.StartsWith("심득 ") && !body.StartsWith("심득 -")) given.Add((scene, System.IO.Path.GetFileName(file)));
                    if (Fights.Any(f => body.StartsWith(f + " "))) foreach (string next in body.Split('/').Skip(1)) after.Add(next.Trim());
                }
            }
            Assert.IsNotEmpty(given);
            Assert.IsEmpty(given.Where(g => !after.Contains(g.scene)).Select(g => g.file + " " + g.scene), "싸우지 않고 심득을 준다.");

            string place = "";
            bool foe = false;
            var wrong = new List<string>();
            foreach (string line in System.IO.File.ReadAllLines(System.IO.Path.Combine(folder, "wilds.txt")))
            {
                if (line.StartsWith("=== ")) { place = line.Substring(4); foe = false; }
                if (line.StartsWith("적:")) foe = true;
                if (line.StartsWith("얻음:") && line.Contains("심득") && !foe) wrong.Add(place);
            }
            Assert.IsEmpty(wrong, "싸우지 않고 심득을 주는 탐험.");
        }

        private static readonly string[] Fights = { "싸움", "비무", "전투", "단체비무", "합전" };
        private static readonly string[] Dummies = { "청하진 허수아비", "소림의 허수아비", "삼웅을 이기다", "삼웅을 또 이기다" };
    }
}
