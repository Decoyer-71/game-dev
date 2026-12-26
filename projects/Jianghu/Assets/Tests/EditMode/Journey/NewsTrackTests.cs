using System.Collections.Generic;
using System.Linq;
using Jianghu.Core.Journey;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>마을 화면의 임무 띠에 무엇이 뜨는가와, 알림 한 줄을 어떻게 나누는가.</summary>
    public class NewsTrackTests
    {
        private static StoryLibrary Library => StoryContentTests.Load();

        private static JourneyState With(params string[] marks)
        {
            JourneyState state = Playthrough.Begin(Library, "정파", 5u);
            foreach (string mark in marks) state.SetMark(mark, 1);
            return state;
        }

        private static string[] Shown(JourneyState state) => Library.Tracks(state).Select(t => t.Name).ToArray();

        [Test]
        public void 본줄기_하나와_맡은_일_셋까지만_뜬다()
        {
            JourneyState state = With("스승의_죽음", "닭_부탁", "짚신_부탁", "쇠_부탁", "솔씨_부탁", "잉어_부탁");
            List<Track> tracks = Library.Tracks(state);
            Assert.AreEqual(4, tracks.Count);
            Assert.IsTrue(tracks[0].IsMain);
            Assert.AreEqual(1, tracks.Count(t => t.IsMain));
        }

        [Test]
        public void 들은_소문은_맡은_의뢰_뒤에_선다()
        {
            JourneyState state = With("한철_소문", "돌탑_소문", "닭_부탁", "솔씨_부탁", "잉어_부탁");
            Assert.IsFalse(Library.Tracks(state).Any(t => t.Kind == "소문"));
            CollectionAssert.Contains(Shown(With("돌탑_소문", "닭_부탁")), "돌탑 아래");
        }

        [Test]
        public void 일지에서_고른_일이_앞에_서고_먼저_고른_것은_물러난다()
        {
            JourneyState state = With("닭_부탁", "짚신_부탁", "쇠_부탁", "솔씨_부탁", "잉어_부탁");
            foreach (string name in new[] { "솔씨 세 알", "제사상에 올릴 것", "한 치 큰 신", "닭 세 마리" }) Library.Follow(state, name);
            CollectionAssert.AreEqual(new[] { "닭 세 마리", "한 치 큰 신", "제사상에 올릴 것" }, Library.Tracks(state).Where(t => !t.IsMain).Select(t => t.Name));
            Assert.AreEqual("닭 세 마리", Library.Tracked(state).Name);
        }

        [Test]
        public void 끝난_일은_고른_표시가_남아도_뜨지_않는다()
        {
            JourneyState state = With("닭_부탁", "짚신_부탁");
            Library.Follow(state, "닭 세 마리");
            state.SetMark("닭_돌아감", 1);
            CollectionAssert.DoesNotContain(Shown(state), "닭 세 마리");
            Assert.AreNotEqual("닭 세 마리", Library.Tracked(state)?.Name);
        }

        [Test]
        public void 모으는_일은_모은_수가_함께_나온다()
        {
            JourneyState state = With("닭_부탁");
            state.SetMark("찾은_닭", 1);
            Track track = Library.Tracks(state).First(t => t.Name == "닭 세 마리");
            Assert.AreEqual((1, 3), (track.Count, track.Goal));
            StringAssert.DoesNotContain("(", track.Text);
        }

        [Test]
        public void 맡은_공고도_뜬다()
        {
            JourneyState state = With();
            StoryLibrary.Notice job = Library.Notices[0];
            Library.Take(state, job);
            Track track = Library.Tracks(state).First(t => t.Name == job.Name);
            Assert.AreEqual((job.PlaceName, "공고"), (track.PlaceName, track.Kind));
        }

        [TestCase("은전 +30", NewsKind.Silver, "은전", 30)]
        [TestCase("고을의 명성 덕에 은전 +5", NewsKind.Silver, "은전", 5)]
        [TestCase("심득 -4", NewsKind.Lore, "심득", -4)]
        [TestCase("젖은 종이 보따리 +1", NewsKind.Item, "젖은 종이 보따리", 1)]
        [TestCase("한 사공 인연 +2", NewsKind.Bond, "한 사공 인연", 2)]
        [TestCase("화산파 공적 +3", NewsKind.Merit, "화산파 공적", 3)]
        [TestCase("중단전 +1", NewsKind.Dantian, "중단전", 1)]
        [TestCase("찾은 닭 — 2번째", NewsKind.Tally, "찾은 닭", 2)]
        public void 짧은_소식은_이름과_수로_나뉜다(string line, NewsKind kind, string name, int amount)
        {
            NewsLine news = NewsLine.Read(line);
            Assert.IsTrue(news.IsBrief);
            Assert.AreEqual((kind, name, amount), (news.Kind, news.Name, news.Amount));
        }

        [TestCase("무공을 얻었다 — 중한참경", "무공 습득", "중한참경", "")]
        [TestCase("하연 · 무공을 배웠다 — 절정검법", "하연 · 무공 습득", "절정검법", "")]
        [TestCase("하연 — 맡아 둔 서책으로 절정검법 습득", "하연 · 무공 습득", "절정검법", "")]
        [TestCase("강운 — 서책 개봉. 절정검법 습득", "강운 · 무공 습득", "절정검법", "")]
        [TestCase("병기를 얻었다 — 용천검", "병기 획득", "용천검", "")]
        [TestCase("절정검법 서책 — 화산파 사람을 위해 보관", "서책 보관", "절정검법", "화산파 동료의 몫")]
        [TestCase("절정검법 — 화산파의 무공. 경험 +32", "화산파의 무공", "절정검법", "경험 +32")]
        [TestCase("레벨 7 도달  중단전 +1  하단전 +1", "레벨 상승", "레벨 7", "중단전 +1  하단전 +1")]
        [TestCase("하연  중단전 개화  특성 점수 3", "하연 · 개화", "중단전", "특성 점수 3")]
        [TestCase("중단전 개화  특성 점수 3", "개화", "중단전", "특성 점수 3")]
        [TestCase("3일이 지났다.", "시간 경과", "3일", "")]
        [TestCase("쓰러졌다. 3일이 지나고, 내상이 남았다.", "패배", "내상", "3일 경과")]
        [TestCase("비무에서 졌다. 내상 10%", "비무 패배", "내상 10%", "")]
        [TestCase("하연   벗   호감도 45", "하연", "벗", "호감도 45")]
        [TestCase("4일째 아침. 체력 100%   내상 5%", "아침", "4일째", "체력 100%   내상 5%")]
        [TestCase("연서에 싼 옥패 획득", "획득", "연서에 싼 옥패", "")]
        [TestCase("맡은 일감   타작마당의 소", "맡은 일감", "타작마당의 소", "")]
        [TestCase("무공 삭제 — 절정검법, 심득 +12", "무공 삭제", "절정검법", "심득 +12")]
        [TestCase("만상비의 새 그림자   월영", "만상비의 새 그림자", "월영", "")]
        [TestCase("만상령 +1   비석 아래에서 발견", "비석 아래에서 발견", "만상령", "+1")]
        [TestCase("동료 레벨 상승 — 하연 7, 원정 7", "동료 레벨 상승", "하연 7, 원정 7", "")]
        [TestCase("처음 보는 말", "", "처음 보는 말", "")]
        public void 긴_소식은_머리와_이름과_덧말로_나뉜다(string line, string head, string name, string note)
        {
            NewsLine news = NewsLine.Read(line);
            Assert.IsFalse(news.IsBrief);
            Assert.AreEqual((head, name, note), (news.Head, news.Name, news.Note));
        }

        [Test]
        public void 한꺼번에_온_같은_것은_더해진다()
        {
            List<NewsLine> news = NewsLine.ReadAll(new[] { "은전 +20", "무공을 얻었다 — 중한참경", "고을의 명성 덕에 은전 +4", "약초 +1" });
            Assert.AreEqual(3, news.Count);
            Assert.AreEqual("+24", news[0].Sum);
        }
    }
}
