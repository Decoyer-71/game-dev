using System;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>돌아다니는 규칙 — 마을 땅 · 물건 · 인연 · 일지. 콘텐츠가 아니라 규칙만 본다.</summary>
    public class WanderRuleTests
    {
        private const string Ground = "글자 . 풀\n글자 # 돌 막힘\n세움 inn 4 6 3 발판 2 1\n길목 저쪽 1.5 1.5\n지도\n";

        private static Field Yard(params string[] rows) => Field.Parse(Ground + string.Join("\n", rows) + "\n");

        private static readonly Field Walled = Yard(
            "..........",
            "..........",
            "..........",
            "..........",
            "..........",
            ".########.",
            "..........",
            "..........");

        [Test]
        public void 막힌_곳에_비스듬히_부딪히면_벽을_따라_미끄러진다()
        {
            var from = new FieldPoint(5, 1.7);
            FieldPoint to = Walled.Move(from, 0.1, 0.1);
            Assert.Greater(to.X, from.X);
            Assert.AreEqual(from.Z, to.Z, 1e-9, "벽 쪽으로는 가지 못한다.");
        }

        [Test]
        public void 이름_없는_행인은_길을_오가고_상에_앉는다()
        {
            Field street = Field.Parse("행인 아이 2.5 3 길 2.5 3 6 3 걸음 2.2\n행인 노인 4.5 4 왼쪽 거닐기 1.5\n앉은이 3 7 2 왼쪽\n" + Ground + "..........\n..........\n..........\n..........\n..........\n..........\n");
            Assert.AreEqual(3, street.Crowd.Count);
            FieldFolk child = street.Crowd[0], elder = street.Crowd[1], guest = street.Crowd[2];
            Assert.AreEqual("아이", child.Look);
            Assert.AreEqual(2, child.Way.Count);
            Assert.AreEqual(2.2, child.Pace, 1e-9);
            Assert.IsTrue(elder.Left);
            Assert.AreEqual(1.5, elder.Roams, 1e-9);
            Assert.IsNull(guest.Look, "앉은 손님은 마을 사람의 그림을 쓰지 않는다.");
            Assert.AreEqual(3, guest.Seat);
            Assert.Throws<FormatException>(() => Field.Parse("행인 아이 1 1 춤\n" + Ground + "....\n"));
        }

        [Test]
        public void 벽_너머로는_돌아서_간다()
        {
            var from = new FieldPoint(5, 1);
            var to = new FieldPoint(5, 4.5);
            List<FieldPoint> path = Walled.Path(from, to);
            Assert.IsNotNull(path);
            Assert.Greater(path.Count, 1, "곧장 갈 수는 없다.");
            FieldPoint at = from;
            foreach (FieldPoint next in path)
            {
                for (int i = 0; i <= 20; i++) Assert.IsTrue(Walled.IsOpen(new FieldPoint(at.X + (next.X - at.X) * i / 20, at.Z + (next.Z - at.Z) * i / 20)), "길이 막힌 곳을 지난다.");
                at = next;
            }
            Assert.Less(at.To(to), 0.5);
        }

        [Test]
        public void 갇힌_곳으로는_길이_없다()
        {
            Field cut = Yard("..........", "..........", "..........", "..........", "..........", "##########", "..........", "..........");
            Assert.IsNull(cut.Path(new FieldPoint(5, 1), new FieldPoint(5, 4.5)));
        }

        [Test]
        public void 건물의_발판은_막고_지도_밖은_나갈_수_없다()
        {
            Assert.IsFalse(Walled.IsOpen(new FieldPoint(4, 6.5)));
            Assert.IsTrue(Walled.IsOpen(new FieldPoint(4, 5.5)), "건물 앞에는 설 수 있다.");
            Assert.IsFalse(Walled.IsOpen(new FieldPoint(-1, 4)));
        }

        private static StoryLibrary Small()
        {
            var texts = new Dictionary<string, string>
            {
                { "goods", "=== 약초\n값: 4\n내상: 8\n\n=== 탁주\n값: 3\n" },
                { "places", "=== 마당\n경위: 111 34\n길: 저쪽 1\n\n=== 저쪽\n경위: 112 34\n길: 마당 1\n" },
                { "folk", "=== 노인\n장소: 마당\n인연: 노인\n좋아함: 탁주\n속말: 안면 / 뒷산에 뭐가 있다네. / 뒷산_소문\n말: 왔나.\n" },
                { "quests", "=== 뒷산\n갈래: 소문\n조건: 뒷산_소문\n끝: 본장면:뒷산\n걸음: 뒷산으로 @저쪽\n걸음: [물건:약초>=2] 약초를 갖고 노인에게 @마당\n" },
            };
            return StoryLibrary.Load(name => texts.TryGetValue(name, out string text) ? text : "", new[] { "=== 뒷산\n장소: 저쪽\n갈래: 곁\n조건: 뒷산_소문\n다시: 3\n\n풀이 있었다.\n> 얻음 약초 / 2\n" });
        }

        private static void Tell(StoryLibrary library, JourneyState state, string scene)
        {
            var runner = new StoryRunner(library, state, library.SceneOf(scene));
            while (runner.Beat != StoryBeat.Done) runner.Next();
        }

        [Test]
        public void 모으는_걸음은_지금까지_모은_수를_적는다()
        {
            StoryLibrary library = Small();
            var state = new JourneyState("무명", "마당", 3u);
            state.SetMark("뒷산_소문", 1);
            Quest quest = library.Quests[0];
            Assert.AreEqual("뒷산으로 (0/2)", quest.Now(state).TextFor(state));
            state.Gain(library.Goods["약초"], 1);
            Assert.AreEqual("뒷산으로 (1/2)", quest.Now(state).TextFor(state));
            state.Gain(library.Goods["약초"], 1);
            Assert.AreEqual("약초를 갖고 노인에게", quest.Now(state).TextFor(state));
        }

        [Test]
        public void 약은_내상을_달래고_줄어든다()
        {
            StoryLibrary library = Small();
            var state = new JourneyState("무명", "마당", 3u);
            Goods herb = library.Goods["약초"];
            state.EarnSilver(4);
            state.Buy(herb);
            Assert.AreEqual(0, state.Silver);
            Assert.IsFalse(state.CanUse(herb), "안 다치고 안 지쳤으면 쓰지 않는다.");
            state.Hurt(20);
            state.Use(herb);
            Assert.AreEqual(12, state.Injury);
            Assert.AreEqual(0, state.CountOf(herb));
            Assert.Throws<InvalidOperationException>(() => state.Spend(herb, 1));
        }

        [Test]
        public void 인사와_선물은_하루_한_번이고_좋아하는_것이_낫다()
        {
            StoryLibrary library = Small();
            Passerby old = library.Folk[0];
            var state = new JourneyState("무명", "마당", 3u);
            Assert.IsTrue(Bond.Greet(state, "노인"));
            Assert.IsFalse(Bond.Greet(state, "노인"));
            state.Gain(library.Goods["약초"], 1);
            state.Gain(library.Goods["탁주"], 1);
            Assert.AreEqual(Bond.GiftGain, Bond.Gift(state, old, library.Goods["약초"]));
            Assert.IsFalse(Bond.CanGift(state, "노인"));
            state.PassDays(1);
            Assert.AreEqual(Bond.FavoriteGain, Bond.Gift(state, old, library.Goods["탁주"]));
        }

        [Test]
        public void 속말은_사이가_깊어져야_한_번_듣고_일지가_열린다()
        {
            StoryLibrary library = Small();
            Passerby old = library.Folk[0];
            Quest quest = library.Quests[0];
            var state = new JourneyState("무명", "마당", 3u);
            Assert.IsNull(Bond.Confide(state, old));
            Assert.AreEqual(QuestStatus.Hidden, quest.StatusOf(state));

            state.AddMark(Bond.MarkOf("노인"), 3);
            Assert.AreEqual("뒷산에 뭐가 있다네.", Bond.Confide(state, old).Text);
            Assert.IsNull(Bond.Confide(state, old), "같은 말을 두 번 하지 않는다.");
            Assert.AreEqual(QuestStatus.Open, quest.StatusOf(state));
            Assert.AreEqual("저쪽", quest.Now(state).PlaceName);

            state.Gain(library.Goods["약초"], 2);
            Assert.AreEqual("마당", quest.Now(state).PlaceName, "조건이 맞는 마지막 걸음이 지금 할 일이다.");
            library.Travel(state, "저쪽");
            Tell(library, state, "뒷산");
            Assert.AreEqual(QuestStatus.Done, quest.StatusOf(state));
        }

        [Test]
        public void 다시_나는_것은_날이_차야_열린다()
        {
            StoryLibrary library = Small();
            var state = new JourneyState("무명", "저쪽", 3u);
            state.SetMark("뒷산_소문", 1);
            Tell(library, state, "뒷산");
            Assert.AreEqual(2, state.CountOf(library.Goods["약초"]));
            Assert.IsEmpty(library.OpenScenes(state));
            state.PassDays(2);
            Assert.IsEmpty(library.OpenScenes(state));
            state.PassDays(1);
            Assert.AreEqual(1, library.OpenScenes(state).Count);
        }

        [Test]
        public void 띄어_쓴_이름도_조건에서_견준다()
        {
            var state = new JourneyState("무명", "마당", 3u);
            StoryCondition two = StoryCondition.Parse("물건:한철 조각>=2, !다른 일");
            state.SetMark("물건:한철 조각", 1);
            Assert.IsFalse(two.IsMet(state));
            state.SetMark("물건:한철 조각", 2);
            Assert.IsTrue(two.IsMet(state));
        }
    }
}
