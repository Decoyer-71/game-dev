using System;
using System.Collections.Generic;
using Jianghu.Core.Characters;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>단전의 개화 — 점수, 특성망의 길, 되돌리기, 저장, 그리고 적힌 효과가 정말 몸과 싸움에 닿는가.</summary>
    public class BloomTests
    {
        private static readonly Dantian[] Gates = { Dantian.Upper, Dantian.Middle, Dantian.Lower };
        private static readonly string[] Backgrounds = { "정파", "사파", "마교", "제천성" };

        private static JourneyState HeroOf(string background, int depth = 0)
        {
            JourneyState state = Playthrough.Begin(StoryContentTests.Load(), background, 7u);
            foreach (Dantian which in Gates) DeepenTo(state, which, depth);
            return state;
        }

        private static void DeepenTo(JourneyState state, Dantian which, int depth)
        {
            while (state.ReleasedOf(which) < depth) state.Deepen(which, 1);
        }

        private static IEnumerable<(string who, JourneyState body)> Everyone(int depth)
        {
            foreach (string background in Backgrounds) yield return (background, HeroOf(background, depth));
            JourneyState host = HeroOf("정파");
            foreach (Companion mate in StoryContentTests.Load().Companions)
            {
                JourneyState body = mate.BodyIn(host);
                foreach (Dantian which in Gates) DeepenTo(body, which, depth);
                yield return (mate.Name, body);
            }
        }

        [Test]
        public void 깊이가_차야_꽃피고_깊어질_때마다_점수가_는다()
        {
            JourneyState state = HeroOf("정파");
            DeepenTo(state, Dantian.Upper, Blossom.Depth - 1);
            Assert.IsFalse(state.HasBloomed(Dantian.Upper));
            Assert.AreEqual(0, state.FreePoints(Dantian.Upper));
            Assert.AreEqual(1, state.DepthToNextPoint(Dantian.Upper));

            DeepenTo(state, Dantian.Upper, Blossom.Depth);
            Assert.IsTrue(state.HasBloomed(Dantian.Upper));
            Assert.AreEqual(Blossom.First, state.FreePoints(Dantian.Upper));
            Assert.IsFalse(state.HasBloomed(Dantian.Middle), "다른 단전까지 피었다.");

            DeepenTo(state, Dantian.Upper, Blossom.Depth + Blossom.Step * 5);
            Assert.AreEqual(Blossom.First + 5, state.PointsOf(Dantian.Upper));
            Assert.AreEqual(Blossom.Step, state.DepthToNextPoint(Dantian.Upper));
        }

        [Test]
        public void 꽃핀_뒤에는_능력이_훨씬_더디게_자란다()
        {
            JourneyState state = HeroOf("정파", Blossom.Depth);
            CharacterStatsNote before = new CharacterStatsNote(state);
            foreach (Dantian which in Gates) state.Deepen(which, 50);
            CharacterStatsNote after = new CharacterStatsNote(state);
            var plain = new JourneyState("무명", "청하진", 7u);
            foreach (Dantian which in Gates) state.OpenInTurn(which);
            foreach (Dantian which in Gates) DeepenTo(plain, which, Blossom.Depth);
            CharacterStatsNote start = new CharacterStatsNote(plain);
            foreach (Dantian which in Gates) plain.Deepen(which, 50);
            CharacterStatsNote end = new CharacterStatsNote(plain);
            Assert.Less((after.Health - before.Health) * 3, end.Health - start.Health);
            Assert.Less((after.Insight - before.Insight) * 3, end.Insight - start.Insight);
            Assert.AreEqual(state.Growth.RateOf(Dantian.Upper) * Blossom.Slowed / 100, state.PaceOf(Dantian.Upper));
        }

        private readonly struct CharacterStatsNote
        {
            public readonly int Health, Insight;
            public CharacterStatsNote(JourneyState s) { Health = s.WholeStats.MaxHealth; Insight = s.Comprehension; }
        }

        [Test]
        public void 이어지지_않은_마디는_찍을_수_없다()
        {
            JourneyState state = HeroOf("정파", Blossom.Depth + 80);
            foreach (Dantian which in Gates)
            {
                BloomWeb web = state.WebOf(which);
                var first = new HashSet<BloomNode>();
                foreach ((BloomNode a, BloomNode b) in web.Threads) if (b == null) first.Add(a);
                Assert.IsNotEmpty(first);
                foreach (BloomNode node in web.Nodes)
                {
                    Assert.AreEqual(first.Contains(node), state.CanOpen(node), node.Name);
                    if (!first.Contains(node)) Assert.Throws<InvalidOperationException>(() => state.Open(node), node.Name);
                }
            }
        }

        [Test]
        public void 점수가_모자라면_찍을_수_없고_찍은_만큼_준다()
        {
            JourneyState state = HeroOf("정파", Blossom.Depth);
            int left = state.FreePoints(Dantian.Lower);
            while (left > 0)
            {
                BloomNode next = Find(state, Dantian.Lower, n => state.CanOpen(n));
                state.Open(next);
                Assert.AreEqual(left -= next.Cost, state.FreePoints(Dantian.Lower));
            }
            Assert.IsNull(Find(state, Dantian.Lower, n => state.CanOpen(n)));
        }

        [Test]
        public void 길을_끊는_마디는_되돌릴_수_없고_끝에서부터_모두_돌아온다()
        {
            JourneyState state = HeroOf("제천성", Blossom.Depth + 50);
            state.OpenInTurn();
            foreach (Dantian which in Gates)
            {
                BloomNode root = Find(state, which, n => state.IsOpen(n) && !state.CanClose(n));
                Assert.IsNotNull(root, "끊길 길이 하나도 없다.");
                Assert.Throws<InvalidOperationException>(() => state.Close(root));
                for (BloomNode edge; (edge = Find(state, which, n => state.CanClose(n))) != null;) state.Close(edge);
                Assert.AreEqual(state.PointsOf(which), state.FreePoints(which));
                state.OpenInTurn(which);
                state.CloseAll(which);
                Assert.AreEqual(state.PointsOf(which), state.FreePoints(which));
            }
        }

        private static BloomNode Find(JourneyState state, Dantian which, Predicate<BloomNode> which2)
        {
            foreach (BloomNode node in state.WebOf(which).Nodes) if (which2(node)) return node;
            return null;
        }

        [Test]
        public void 누구나_점수만_있으면_망을_다_찍을_수_있다()
        {
            foreach ((string who, JourneyState body) in Everyone(Blossom.Depth + 160))
            {
                body.OpenInTurn();
                foreach (Dantian which in Gates) foreach (BloomNode node in body.WebOf(which).Nodes) Assert.IsTrue(body.IsOpen(node), who + " " + node.Name);
            }
        }

        [Test]
        public void 네_주인공은_새로_여는_특성이_저마다_다르다()
        {
            var seen = new HashSet<string>();
            foreach (string background in Backgrounds)
            {
                JourneyState state = HeroOf(background, Blossom.Depth + 160);
                state.OpenInTurn();
                int gained = 0, deeper = 0;
                foreach (Dantian which in Gates)
                    foreach (BloomNode node in state.WebOf(which).Nodes)
                    {
                        if (node.Size == BloomSize.Trait) { gained++; Assert.IsTrue(seen.Add(node.Name), node.Name); }
                        if (node.Size == BloomSize.Deepen) { deeper++; Assert.IsNotNull(state.RootOf(node), background + " " + node.Name + " 이 가리키는 특성이 없다."); }
                    }
                Assert.AreEqual(6, gained, background);
                Assert.AreEqual(3, deeper, background);
                var now = new List<Trait>(state.Traits);
                Assert.AreEqual(state.Growth.TraitsIn(state).Count + 7, now.Count, background);
                Assert.IsTrue(now.Exists(t => t.Deeper.Length > 0), background);
            }
        }

        /// <summary>마디 하나만 찍힌 몸과 안 찍힌 몸을 견준다. 적힌 능력마다 그것을 읽는 자리의 값이 움직여야 한다.</summary>
        [Test]
        public void 적힌_효과는_전부_몸에_닿는다()
        {
            foreach ((string who, JourneyState body) in Everyone(Blossom.Depth + 20))
                foreach (Dantian which in Gates)
                    foreach (BloomNode node in body.WebOf(which).Nodes)
                    {
                        int[] bare = Readings(body);
                        body.SetMark("마디:" + node.Name, 1);
                        int[] with = Readings(body);
                        body.SetMark("마디:" + node.Name, 0);
                        foreach ((BloomStat stat, int amount) in node.Gives) Assert.AreEqual(amount, with[(int)stat] - bare[(int)stat], who + " " + node.Name + " " + stat);
                    }
        }

        private static int[] Readings(JourneyState s)
        {
            Combatant c = s.ToCombatant();
            var now = new int[Enum.GetValues(typeof(BloomStat)).Length];
            now[(int)BloomStat.Insight] = s.Comprehension;
            now[(int)BloomStat.Great] = s.GreatChance;
            now[(int)BloomStat.Agility] = s.WholeStats.Agility;
            now[(int)BloomStat.Ardor] = s.WholeStats.Ardor;
            now[(int)BloomStat.Attack] = s.WholeStats.Attack;
            now[(int)BloomStat.Health] = s.WholeStats.MaxHealth;
            now[(int)BloomStat.Defense] = s.WholeStats.Defense;
            now[(int)BloomStat.Qi] = s.WholeStats.MaxQi;
            now[(int)BloomStat.Accuracy] = c.Gift.Accuracy;
            now[(int)BloomStat.Crit] = c.Gift.Crit;
            now[(int)BloomStat.CritPower] = c.Gift.CritPower;
            now[(int)BloomStat.Evasion] = c.Gift.Evasion;
            now[(int)BloomStat.Resist] = c.Gift.Resist;
            now[(int)BloomStat.Power] = c.Gift.Power;
            now[(int)BloomStat.Pierce] = c.Gift.Pierce;
            now[(int)BloomStat.Block] = c.Gift.Block;
            now[(int)BloomStat.Counter] = c.Gift.Counter;
            now[(int)BloomStat.QiRegen] = c.Gift.QiRegen;
            now[(int)BloomStat.QiSave] = c.Gift.QiSave;
            now[(int)BloomStat.Momentum] = s.Blooms[BloomStat.Momentum];
            now[(int)BloomStat.Recovery] = s.Blooms[BloomStat.Recovery];
            now[(int)BloomStat.Learning] = s.Blooms[BloomStat.Learning];
            return now;
        }

        /// <summary>싸움 엔진이 넘겨받은 몫을 정말 읽는가. 하나씩만 크게 실어 같은 난수로 싸우면 결과가 달라져야 한다.</summary>
        [Test]
        public void 싸움에_넘긴_몫을_엔진이_읽는다()
        {
            // 갓 나선 몸의 초식에는 키울 이득이 없다. 글자가 다 실린 무공을 든 몸으로 잰다.
            Combatant bare = CombatantBuilder.Build(MartialArtCatalog.BySchool("화산파").Find(a => !a.Discipline.IsSupport()), 5, HeroOf("정파", Blossom.Depth + 20).WholeStats);
            var gifts = new Dictionary<string, InnateGift>
            {
                ["명중"] = new InnateGift(accuracy: 60), ["치명"] = new InnateGift(crit: 100), ["위력"] = new InnateGift(power: 50), ["방어 무시"] = new InnateGift(pierce: 100),
                ["치명 위력"] = new InnateGift(crit: 100, critPower: 80), ["회피"] = new InnateGift(evasion: 60), ["막기"] = new InnateGift(block: 60), ["반격"] = new InnateGift(counter: 80), ["무공"] = new InnateGift(artLift: 100),
            };
            // 맞은편은 방어를 두껍게 세운다. 물렁한 상대에게는 방어 무시가 할 일이 없다.
            var wall = new Combatant(bare.Name, new CharacterStats(bare.Stats.MaxHealth, bare.Stats.MaxQi, bare.Stats.Attack, 30, bare.Stats.Agility, bare.Stats.Ardor), bare.Loadout, bare.Masteries);
            foreach (KeyValuePair<string, InnateGift> each in gifts)
            {
                Combatant foe = each.Key == "방어 무시" ? wall : bare;
                var gifted = new Combatant(bare.Name, bare.Stats, bare.Loadout, bare.Masteries, gift: each.Value);
                int more = 0, less = 0;
                for (uint seed = 1; seed <= 60; seed++)
                {
                    if (CombatResolver.Resolve(gifted, foe, new Jianghu.Core.Rng.XorShiftRandom(seed)).Outcome == CombatOutcome.AttackerWin) more++;
                    if (CombatResolver.Resolve(bare, foe, new Jianghu.Core.Rng.XorShiftRandom(seed)).Outcome == CombatOutcome.AttackerWin) less++;
                }
                Assert.Greater(more, less, each.Key);
            }
            var calm = new Combatant(bare.Name, bare.Stats, bare.Loadout, bare.Masteries, gift: new InnateGift(qiRegen: 3, qiSave: 12, resist: 9));
            Assert.AreEqual(3, calm.QiRegenPerTurn - bare.QiRegenPerTurn);
            Assert.AreEqual(-12, calm.SupportQiCostPercent - bare.SupportQiCostPercent);
            Assert.AreEqual(9, calm.StatusResistPercent - bare.StatusResistPercent);
        }

        [Test]
        public void 시작_기세와_숨_고르기와_경험이_주인공의_몸에서_돈다()
        {
            JourneyState eunhyu = HeroOf("제천성", Blossom.Depth + 160);
            int before = eunhyu.SpendFreshness();
            eunhyu.OpenInTurn();
            Assert.AreEqual(eunhyu.Blooms[BloomStat.Momentum], eunhyu.SpendFreshness() - before);
            Assert.Greater(eunhyu.Blooms[BloomStat.Momentum], 0);

            JourneyState tired = HeroOf("제천성", Blossom.Depth + 160), slept = HeroOf("제천성", Blossom.Depth + 160);
            slept.OpenInTurn();
            tired.BearWounds(40, 100);
            slept.BearWounds(40, 100);
            Assert.Greater(slept.Vigor, tired.Vigor);
        }

        [Test]
        public void 동료의_마디에는_주인공만_쓰는_능력이_없다()
        {
            JourneyState host = HeroOf("정파");
            foreach (Companion mate in StoryContentTests.Load().Companions)
                foreach (Dantian which in Gates)
                    foreach (BloomNode node in mate.BodyIn(host).WebOf(which).Nodes)
                        foreach ((BloomStat stat, _) in node.Gives) Assert.IsFalse(Blossom.HeroOnly(stat), mate.Name + " " + node.Name);
        }

        [Test]
        public void 세_단전이_다_피면_삼화취정이_찬_무공의_이득을_키운다()
        {
            JourneyState state = HeroOf("정파", Blossom.Depth);
            Assert.IsTrue(state.IsTriune);
            Assert.AreEqual(Blossom.TriuneLift, state.ToCombatant().Gift.ArtLift);
            Assert.IsTrue(new List<Trait>(state.Traits).Exists(t => t.Name == Blossom.Triune));
            List<string> fresh = state.TakeBlooms();
            Assert.AreEqual(4, fresh.Count, string.Join(" / ", fresh));
            Assert.IsEmpty(state.TakeBlooms(), "한 번 알린 것이 또 나왔다.");

            JourneyState two = HeroOf("정파");
            DeepenTo(two, Dantian.Upper, Blossom.Depth + 40);
            DeepenTo(two, Dantian.Lower, Blossom.Depth + 40);
            Assert.IsFalse(two.IsTriune);
            Assert.AreEqual(0, two.ToCombatant().Gift.ArtLift);
        }

        [Test]
        public void 찍은_마디는_저장을_다녀와도_그대로다()
        {
            StoryLibrary library = StoryContentTests.Load();
            foreach (string background in Backgrounds)
            {
                JourneyState state = HeroOf(background, Blossom.Depth + 45);
                state.OpenInTurn();
                JourneyState back = library.Restore(JourneySave.Write(state));
                foreach (Dantian which in Gates)
                {
                    Assert.AreEqual(state.FreePoints(which), back.FreePoints(which));
                    foreach (BloomNode node in state.WebOf(which).Nodes) Assert.AreEqual(state.IsOpen(node), back.IsOpen(node), node.Name);
                }
                Assert.AreEqual(state.WholeStats.MaxHealth, back.WholeStats.MaxHealth);
            }
        }

        /// <summary>개화가 깊이 40 이던 때의 저장에는 아직 피지 않은 단전에 찍은 마디가 있다.</summary>
        [Test]
        public void 덜_깊은_단전에_찍혀_있던_마디는_거두고_필_때_다시_알린다()
        {
            JourneyState state = HeroOf("정파", 60);
            state.SetMark("개화:상단전", 1);
            state.SetMark("마디:빠른 눈", 1);
            BloomNode node = Find(state, Dantian.Upper, n => n.Name == "빠른 눈");
            Assert.IsFalse(state.IsOpen(node), "피지 않은 단전의 마디가 찍힌 것으로 보인다.");
            Assert.IsEmpty(state.TakeBlooms());
            DeepenTo(state, Dantian.Upper, Blossom.Depth);
            Assert.AreEqual(Blossom.First, state.FreePoints(Dantian.Upper));
            Assert.AreEqual(1, state.TakeBlooms().Count);
        }

        /// <summary>수련으로 핀 단전도 개화 화면에 오르고, 한 번 맞이하면 다시 오르지 않는다.</summary>
        [Test]
        public void 새로_핀_단전은_한_번만_맞이한다()
        {
            JourneyState state = HeroOf("정파");
            Assert.IsEmpty(state.WaitingBlooms());
            Assert.Throws<System.InvalidOperationException>(() => state.GreetBloom(Dantian.Lower));
            DeepenTo(state, Dantian.Lower, Blossom.Depth);
            CollectionAssert.AreEqual(new[] { Dantian.Lower }, state.WaitingBlooms());
            Assert.AreEqual(1, state.TakeBlooms().Count);
            CollectionAssert.AreEqual(new[] { Dantian.Lower }, state.WaitingBlooms(), "알림 한 줄이 개화 화면까지 삼켰다.");
            state.GreetBloom(Dantian.Lower);
            Assert.IsEmpty(StoryContentTests.Load().Restore(JourneySave.Write(state)).WaitingBlooms());
            Assert.IsEmpty(state.TakeBlooms());

            // 개화 화면을 먼저 보았어도 삼화취정은 따로 알린다.
            DeepenTo(state, Dantian.Upper, Blossom.Depth);
            DeepenTo(state, Dantian.Middle, Blossom.Depth);
            state.GreetBloom(Dantian.Upper);
            state.GreetBloom(Dantian.Middle);
            Assert.AreEqual(1, state.TakeBlooms().Count);
        }

        /// <summary>망의 크기는 레벨의 끝에서 받는 점수에 맞춘다. 가장 깊은 사람은 거의 다 채우고, 아무도 점수가 남아돌지 않는다.</summary>
        [Test]
        public void 레벨의_끝에서_가장_깊은_단전이_망을_거의_다_채운다()
        {
            var fills = new List<double>();
            foreach (string background in Backgrounds)
            {
                JourneyState state = HeroOf(background);
                while (state.Level < JourneyState.MaxLevel) state.EarnExp(state.ExpNeeded);
                if (state.Growth.FreeMark.Length > 0) state.SetMark(state.Growth.FreeMark, 1);
                foreach (Dantian which in Gates)
                {
                    int cost = 0;
                    foreach (BloomNode node in state.WebOf(which).Nodes) cost += node.Cost;
                    TestContext.WriteLine(background + " " + Growth.Names[(int)which] + "  깊이 " + state.ReleasedOf(which) + "  점수 " + state.PointsOf(which) + " / " + cost);
                    fills.Add(state.PointsOf(which) / (double)cost);
                }
            }
            fills.Sort();
            Assert.LessOrEqual(fills[fills.Count - 1], 1.0, "찍을 데 없는 점수가 남는다.");
            Assert.GreaterOrEqual(fills[fills.Count - 1], 0.8, "끝까지 자라도 망이 비어 있다.");
        }

        [Test]
        public void 개화가_없던_때의_저장은_깊이만큼_점수를_몰아_받는다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState old = HeroOf("정파", Blossom.Depth + 32);
            old.SetMark("마디:이제는 없는 마디", 1);          // 자료에서 지운 마디의 기억은 그냥 흘려보내고 점수를 돌려준다
            JourneyState back = library.Restore(JourneySave.Write(old));
            foreach (Dantian which in Gates)
            {
                Assert.IsTrue(back.HasBloomed(which));
                Assert.AreEqual(Blossom.First + (back.ReleasedOf(which) - Blossom.Depth) / Blossom.Step, back.FreePoints(which));
            }
        }

        [Test]
        public void 새로_온_동료는_제_망을_찍어_온다()
        {
            JourneyState host = HeroOf("정파");
            while (host.Level < JourneyState.MaxLevel) host.EarnExp(host.ExpNeeded);
            int bloomed = 0;
            foreach (Companion mate in StoryContentTests.Load().Companions)
            {
                JourneyState body = mate.BodyIn(host);
                foreach (Dantian which in Gates)
                {
                    if (!body.HasBloomed(which)) continue;
                    bloomed++;
                    Assert.LessOrEqual(body.FreePoints(which), 2, mate.Name + " " + which);
                }
            }
            Assert.Greater(bloomed, 0);
        }

        [Test]
        public void 글이_잘못된_마디는_읽을_때_알린다()
        {
            string Node(string change, string to) => ("=== 가\n단전: 상단전\n자리: 0 / 0.3\n크기: 작은\n길: 꽃술\n효과: 오성 4\n\n풀이\n").Replace(change, to);
            const string Hero = "=== 누구\n배경: 정파\n모습: 가\n시작: 가\n성장: 상 100, 중 100, 하 100\n\n글\n";
            StoryLibrary Read(string web) => StoryLibrary.Load(name => name == "bloom" ? web : name == "heroes" ? Hero : "", new string[0]);
            Assert.DoesNotThrow(() => Read(Node("없음", "")));
            foreach ((string from, string to) in new[] { ("오성", "행운"), ("작은", "커다란"), ("길: 꽃술", "길: 나"), ("상단전", "옆단전"), ("크기: 작은", "크기: 강화") })
                Assert.Throws<FormatException>(() => Read(Node(from, to)), to);
        }
    }
}
