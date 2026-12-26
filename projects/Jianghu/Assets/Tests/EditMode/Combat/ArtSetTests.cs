using System.Collections.Generic;
using System.Linq;
using Jianghu.Core.Characters;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;
using NUnit.Framework;

namespace Jianghu.Tests.Combat
{
    /// <summary>구결 세트(2026-12-26 사용자 지시 134 · 140 · 152). 문파와 구결은 표에서 읽는다 — 무공이나 구결이 늘어도 고칠 것이 없다.</summary>
    public sealed class ArtSetTests
    {
        /// <summary>이 구결 하나만 함께 든 세 무공. 카탈로그에 없는 자리는 글자로 짓는다.</summary>
        private static MartialArt[] Trio(ElementSet set)
        {
            List<MartialArt> With(ArtKind kind, string plain)
            {
                List<MartialArt> found = MartialArtCatalog.All.Where(a => a.Kind == kind && a.Tier != ArtTier.Absolute && set.IsIn(a)).ToList();
                if (found.Count == 0) found.Add(Invention.Rebuild(plain, kind, Discipline.Sword));
                return found;
            }
            foreach (MartialArt attack in With(ArtKind.Attack, "참" + set.Letter + "환"))
                foreach (MartialArt inner in With(ArtKind.Internal, "양" + set.Letter + "공"))
                    foreach (MartialArt steps in With(ArtKind.Movement, "피" + set.Letter + "보"))
                        if (ElementSet.Shared(attack, inner, steps).Count == 1) return new[] { attack, inner, steps };
            Assert.Fail(set.Name + " 하나만 서는 짝이 없다.");
            return null;
        }

        private static (Combatant with, Combatant without) Pair(ElementSet set)
        {
            MartialArt[] arts = Trio(set);
            Combatant plain = CombatantBuilder.Build(arts[0], 6, CharacterStats.MaxLevel());
            var loadout = new Loadout(arts.Select(a => new LearnedArt(a, MartialStage.ProficiencyForStage(6), a.Alignment ?? Alignment.Orthodox)).ToArray());
            return (new Combatant("세트", plain.Stats, loadout, plain.Masteries), new Combatant("홑", plain.Stats, loadout.WithoutSet(), plain.Masteries));
        }

        [Test]
        public void 글자는_한_구결에만_들고_이득의_갈래가_저마다_다르다()
        {
            Assert.AreEqual(ElementSet.All.Sum(s => s.Letters.Length), ElementSet.All.SelectMany(s => s.Letters).Distinct().Count());
            foreach (char letter in ElementSet.All.SelectMany(s => s.Letters)) Assert.AreEqual(letter, MorphemeDictionary.Get(letter).Korean);
            foreach (ElementSet set in ElementSet.All)
            {
                TestContext.WriteLine(set.Name + " — " + set.About);
                Assert.IsNotEmpty(set.About, set.Name);
            }
            // 수치를 뺀 효과의 이름이 겹치면 같은 세트가 둘인 셈이다.
            Assert.AreEqual(ElementSet.All.Count, ElementSet.All.Select(s => new string(s.About.Where(c => !char.IsDigit(c)).ToArray())).Distinct().Count());
        }

        [Test]
        public void 구결마다_세트가_서면_뺀_것보다_강하되_한쪽으로_쏠리지_않는다()
        {
            const int fights = 300;
            foreach (ElementSet set in ElementSet.All)
            {
                (Combatant with, Combatant without) = Pair(set);
                Assert.AreSame(set, with.Loadout.Set);
                Assert.IsNull(without.Loadout.Set);
                double score = 0;
                for (uint seed = 1; seed <= fights; seed++)
                {
                    CombatOutcome first = CombatResolver.Resolve(with, without, new XorShiftRandom(seed)).Outcome, second = CombatResolver.Resolve(without, with, new XorShiftRandom(seed)).Outcome;
                    score += (first == CombatOutcome.AttackerWin ? 1 : first == CombatOutcome.Draw ? 0.5 : 0) + (second == CombatOutcome.DefenderWin ? 1 : second == CombatOutcome.Draw ? 0.5 : 0);
                }
                double gain = score / fights * 50 - 50;
                TestContext.WriteLine($"{set.Name} {gain:+0.0;-0.0}%p — {string.Join(" · ", new[] { with.Loadout.Attack, with.Loadout.Internal, with.Loadout.Movement }.Select(a => a.Art.Name))}");
                Assert.Greater(gain, 2, set.Name + " — 서도 이득이 없다.");
                Assert.Less(gain, 35, set.Name + " — 이것만 찾게 된다.");
            }
        }

        [Test]
        public void 세트는_몸에_적힌_만큼만_얹히고_없으면_그대로다()
        {
            foreach (ElementSet set in ElementSet.All)
            {
                (Combatant with, Combatant without) = Pair(set);
                Assert.AreSame(InnateGift.None, without.Gift, set.Name);
                Assert.AreEqual(set.Speed, with.Speed - without.Speed, set.Name + " 속도");
                Assert.AreEqual(set.Gift.Evasion, with.Gift.Evasion, set.Name);
                Assert.AreEqual(set.Gift.Block, with.Gift.Block, set.Name);
                Assert.AreEqual(set.Gift.Counter, with.Gift.Counter, set.Name);
                Assert.AreEqual(set.Gift.QiRegen, with.Gift.QiRegen, set.Name);
            }
        }

        [Test]
        public void 순서의_줄마다_그_초식의_구결이_듣는다()
        {
            // 같은 내공과 경공에서 초식만 바꾸면 세트도 바뀐다. 속도도 그 줄의 것을 따른다.
            MartialArt Art(string name) => MartialArtCatalog.ByName(name);
            Combatant With(string attack) => new Combatant("나", CharacterStats.MaxLevel(), new Loadout(new LearnedArt(Art(attack), 60), new LearnedArt(Art("쾌풍양공"), 60), new LearnedArt(Art("섬풍쾌보"), 60)), null);
            Assert.AreEqual('쾌', With("쾌풍절탈").Loadout.Set.Letter);
            Assert.AreEqual('풍', With("유풍명참").Loadout.Set.Letter);
            Assert.AreEqual(0, With("유풍명참").Loadout.Set.Speed);
            Assert.Greater(With("쾌풍절탈").Loadout.Set.Speed, 0);
            Assert.IsNull(With("유수참탈").Loadout.Set);
        }

        [Test]
        public void 강호무학까지_섞으면_어느_문파든_둘_이상에서_고른다()
        {
            foreach (string school in Affinity.Schools)
            {
                List<MartialArt> arts = MartialArtCatalog.BySchool(school).Concat(MartialArtCatalog.All.Where(a => a.Tier == ArtTier.Wanderer)).ToList();
                List<MartialArt> Of(ArtKind kind) => arts.Where(a => a.Kind == kind).ToList();
                var sets = new HashSet<ElementSet>();
                foreach (MartialArt a in Of(ArtKind.Attack)) foreach (MartialArt b in Of(ArtKind.Internal)) foreach (MartialArt c in Of(ArtKind.Movement)) sets.UnionWith(ElementSet.Shared(a, b, c));
                TestContext.WriteLine(school + " " + sets.Count + " — " + string.Join(" ", ElementSet.All.Where(sets.Contains).Select(s => s.Letter)));
                Assert.GreaterOrEqual(sets.Count, 2, school);
            }
        }
    }
}
