using System;
using System.Collections.Generic;
using System.IO;
using Jianghu.Core.Journey;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>특성을 처음 얻는 순간의 장면(Story/ch59.txt) — 특성마다 있고, 두 번 나오지 않고, 옛 저장에서도 어긋나지 않는다.</summary>
    public class TraitSceneTests
    {
        private static readonly string[] Backgrounds = { "정파", "사파", "마교", "제천성" };

        private static JourneyState HeroOf(string background, int depth)
        {
            JourneyState state = Playthrough.Begin(StoryContentTests.Load(), background, 7u);
            Deepen(state, depth);
            return state;
        }

        private static void Deepen(JourneyState body, int depth)
        {
            foreach (Dantian which in Enum.GetValues(typeof(Dantian))) while (body.ReleasedOf(which) < depth) body.Deepen(which, 1);
        }

        private static List<BloomNode> TraitsOf(JourneyState body, Dantian? only = null)
        {
            var found = new List<BloomNode>();
            foreach (Dantian which in Enum.GetValues(typeof(Dantian)))
                if (only == null || only == which) foreach (BloomNode node in body.WebOf(which).Nodes) if (node.Size == BloomSize.Trait) found.Add(node);
            return found;
        }

        [Test]
        public void 특성_마디마다_장면이_있고_주인공은_모두_다르다()
        {
            StoryLibrary library = StoryContentTests.Load();
            var seen = new HashSet<StoryScene>();
            foreach (string background in Backgrounds)
                foreach (BloomNode node in TraitsOf(HeroOf(background, 0)))
                {
                    StoryScene scene = library.TaleOf(node.Name, null);
                    Assert.IsNotNull(scene, background + " " + node.Name + ": 장면이 없다.");
                    Assert.IsTrue(seen.Add(scene), node.Name + ": 같은 장면을 둘이 쓴다.");
                }
            Assert.AreEqual(24, seen.Count);
            Assert.IsNotNull(library.TaleOf(Blossom.Triune, null));
            Assert.IsNull(library.TaleOf("없는 특성", null), "장면이 없는 특성은 공개만 뜬다.");
        }

        [Test]
        public void 동료마다_단전마다_제_말이_있고_장면은_그_사람으로_바뀐다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState host = HeroOf("정파", 0);
            var words = new HashSet<string>();
            foreach (Companion mate in library.Companions)
                foreach (BloomNode node in TraitsOf(mate.BodyIn(host)))
                {
                    StoryScene scene = library.TaleOf(node.Name, mate);
                    Assert.IsNotNull(scene, mate.Name + " " + node.Name + ": 장면이나 말이 없다.");
                    int spoken = 0;
                    for (var runner = new StoryRunner(library, host, scene); runner.Beat != StoryBeat.Done; runner.Next())
                    {
                        StringAssert.DoesNotContain("{말}", runner.Text);
                        if (mate.Name != "하연") Assert.AreNotEqual("하연", runner.Speaker);
                        foreach (StoryCue cue in runner.TakeCues()) if (mate.Name != "하연") Assert.AreNotEqual("하연", cue.Who);
                        if (runner.Speaker != mate.Name) continue;
                        spoken++;
                        words.Add(runner.Text);
                    }
                    Assert.AreEqual(1, spoken, mate.Name + " " + node.Name);
                }
            Assert.AreEqual(library.Companions.Count * 3, words.Count, "같은 말을 둘이 한다.");
        }

        [Test]
        public void 가리키는_특성이_없는_장면은_문제로_잡힌다()
        {
            string folder = Path.Combine(StoryContentTests.Resources(), "Story");
            var chapters = new List<string> { "=== 특성:없는 특성\n배경: 산길\n\n아무 일도 없었다.\n" };
            foreach (string file in Directory.GetFiles(folder, "ch*.txt")) chapters.Add(File.ReadAllText(file));
            StoryLibrary library = StoryLibrary.Load(name => File.Exists(Path.Combine(folder, name + ".txt")) ? StoryContentTests.TextOf(name + ".txt") : "", chapters);
            List<string> problems = library.Problems();
            Assert.AreEqual(1, problems.Count, string.Join("\n", problems));
            StringAssert.Contains("특성:없는 특성", problems[0]);
        }

        [Test]
        public void 장면은_누구에게나_끝까지_흐른다()
        {
            StoryLibrary library = StoryContentTests.Load();
            void Play(JourneyState state, StoryScene scene)
            {
                var runner = new StoryRunner(library, state, scene);
                int heard = 0;
                for (int guard = 0; runner.Beat != StoryBeat.Done; guard++)
                {
                    Assert.Less(guard, 60, scene.Name);
                    Assert.AreEqual(StoryBeat.Say, runner.Beat, scene.Name);
                    heard++;
                    runner.Next();
                }
                Assert.That(heard, Is.InRange(3, 9), scene.Name + ": 짧은 장면이어야 한다.");
            }
            foreach (string background in Backgrounds)
            {
                JourneyState state = HeroOf(background, 0);
                foreach (BloomNode node in TraitsOf(state)) Play(state, library.TaleOf(node.Name, null));
                Play(state, library.TaleOf(Blossom.Triune, null));
                foreach (Companion mate in library.Companions) foreach (BloomNode node in TraitsOf(mate.BodyIn(state))) Play(state, library.TaleOf(node.Name, mate));
            }
        }

        [Test]
        public void 처음_열_때만_나오고_되돌렸다_다시_열면_나오지_않는다()
        {
            JourneyState state = HeroOf("정파", 400);
            List<Trait> first = state.Unfold(() => state.OpenInTurn(Dantian.Upper));
            Assert.AreEqual(2, first.Count, "차례대로 찍으면 그 단전의 특성 둘이 한꺼번에 열린다.");
            Assert.IsEmpty(state.Unfold(() => { }), "아무것도 열지 않았다.");
            state.CloseAll(Dantian.Upper);
            Assert.IsEmpty(state.Unfold(() => state.OpenInTurn(Dantian.Upper)));
            Assert.AreEqual(2, state.Unfold(() => state.OpenInTurn(Dantian.Middle)).Count, "다른 단전은 아직이다.");
        }

        [Test]
        public void 옛_저장에서_이미_연_특성은_본_것이다()
        {
            // 이 기억이 없던 때처럼, 장면을 거치지 않고 열어 둔 몸
            JourneyState old = HeroOf("제천성", 400);
            old.OpenInTurn(Dantian.Lower);
            foreach (BloomNode node in TraitsOf(old, Dantian.Lower)) Assert.IsFalse(old.HasMet(node.Name));

            JourneyState state = StoryContentTests.Load().Restore(JourneySave.Write(old));
            Assert.IsEmpty(state.Unfold(() => { }));
            state.CloseAll(Dantian.Lower);
            Assert.IsEmpty(state.Unfold(() => state.OpenInTurn(Dantian.Lower)));
            Assert.AreEqual(2, state.Unfold(() => state.OpenInTurn(Dantian.Upper)).Count);
        }

        [Test]
        public void 삼화취정의_장면은_한_번뿐이다()
        {
            JourneyState state = HeroOf("사파", Blossom.Depth);
            state.TakeBlooms();
            Assert.AreEqual(Blossom.Triune, state.TakeTriune()?.Name);
            Assert.IsNull(state.TakeTriune());
            state.TakeBlooms();
            Assert.IsNull(state.TakeTriune());
            Assert.IsNull(HeroOf("사파", 0).TakeTriune());
        }

        [Test]
        public void 천무개화는_봉인이_풀린_이야기_끝에_한_번만_나온다()
        {
            // 봉인을 푸는 이야기는 위지헌의 7장이다. 그 장을 쓰면 덧붙인 장면을 지운다.
            StoryLibrary library = StoryContentTests.Read("=== 시험용 봉인 해제\n\n불이 붙었다.\n> 깃발 소교주\n");
            JourneyState state = HeroOf("마교", 0);
            Assert.IsNull(library.TakeFreed(state), "아직 봉인이 풀리지 않았다.");

            // 전에 풀어 둔 저장 — 그 이야기를 본 지 오래다
            state.SetMark(state.Growth.FreeMark, 1);
            Assert.IsNull(library.TakeFreed(state));

            JourneyState fresh = HeroOf("마교", 0);
            StoryScene freeing = null;
            foreach (StoryScene scene in library.FreeingScenes(fresh)) freeing = scene;
            Assert.IsNotNull(freeing, "봉인을 푸는 이야기가 없다.");
            fresh.SetMark(StoryRunner.SeenMark(freeing.Name), fresh.Day);
            fresh.SetMark(fresh.Growth.FreeMark, 1);
            Assert.AreEqual("천무개화", library.TakeFreed(fresh)?.Name);
            Assert.IsNull(library.TakeFreed(fresh));
        }
    }
}
