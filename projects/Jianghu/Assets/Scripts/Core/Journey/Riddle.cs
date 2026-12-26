using System;
using System.Collections.Generic;

namespace Jianghu.Core.Journey
{
    /// <summary>돌등 하나를 건드린 결과.</summary>
    public enum RiddleTurn { Lit, Wrong, Solved }

    /// <summary>
    /// 숨은 석실을 여는 수수께끼(<c>Story/riddles.txt</c>). 돌등에 불을 밝혀 풀면 닫혀 있던 길목이 나타난다.
    /// <code>
    /// === 곰굴의 돌등
    /// 장소: 흑풍산 봉우리
    /// 여는곳: 곰굴 석실              그 땅의 지도에 길목이 미리 나 있다. 풀 때까지 보이지 않을 뿐이다
    /// 갈래: 차례                     차례 = 정한 순서로 밝힌다 · 이웃 = 건드린 등과 양옆이 함께 바뀐다. 모두 밝으면 풀린다
    /// 때: 밤                         있으면 밤에만 불이 붙는다
    /// 돌: 동쪽 돌등 FFB050            그 땅에 이름 붙은 자리와 불빛
    /// 차례: 동쪽 돌등, 남쪽 돌등
    /// 실마리: 이끼 낀 비석            그 앞에 서면 본문이 읽힌다
    /// </code>
    /// </summary>
    public sealed class Riddle
    {
        public sealed class Stone
        {
            public string Name { get; internal set; }
            public FieldPoint At { get; internal set; }

            /// <summary>불빛(RRGGBB).</summary>
            public string Hue { get; internal set; }
        }

        public string Name { get; internal set; }
        public string PlaceName { get; internal set; }
        public string Opens { get; internal set; }
        public bool NightOnly { get; internal set; }
        public bool Neighbours { get; internal set; }
        public IReadOnlyList<Stone> Stones { get; internal set; }
        public string ClueName { get; internal set; }
        public FieldPoint ClueAt { get; internal set; }
        public string Clue { get; internal set; }

        /// <summary>밝혀야 할 순서. 돌의 번호다. '이웃' 이면 비어 있다.</summary>
        public IReadOnlyList<int> Order { get; internal set; }

        public string Mark => "석실:" + Name;
        public bool IsSolved(JourneyState state) => state.MarkOf(Mark) > 0;

        /// <summary>실마리를 읽었는가.</summary>
        public bool IsRead(JourneyState state) => state.MarkOf("실마리:" + Name) > 0;
        public void Study(JourneyState state) => state.SetMark("실마리:" + Name, 1);

        /// <summary>지금 불이 붙는가.</summary>
        public bool Takes(JourneyState state) => !NightOnly || state.Part == DayPart.Night;

        /// <summary>
        /// 돌 하나를 건드린다. <paramref name="lit"/> 는 지금 밝은 돌들이고 여기서 고친다.
        /// 차례가 틀리면 모두 꺼진다. 풀리면 기억을 남긴다.
        /// </summary>
        public RiddleTurn Touch(JourneyState state, ISet<int> lit, int stone)
        {
            if (stone < 0 || stone >= Stones.Count) throw new ArgumentOutOfRangeException(nameof(stone));
            if (Neighbours)
            {
                for (int i = Math.Max(0, stone - 1); i <= Math.Min(Stones.Count - 1, stone + 1); i++) if (!lit.Remove(i)) lit.Add(i);
            }
            else
            {
                if (lit.Contains(stone)) return RiddleTurn.Lit;
                if (Order[lit.Count] != stone) { lit.Clear(); return RiddleTurn.Wrong; }
                lit.Add(stone);
            }
            if (lit.Count < Stones.Count) return RiddleTurn.Lit;
            state.SetMark(Mark, 1);
            return RiddleTurn.Solved;
        }
    }

    public sealed partial class StoryLibrary
    {
        private readonly List<Riddle> riddles = new List<Riddle>();
        public IReadOnlyList<Riddle> Riddles => riddles;

        public Riddle RiddleAt(string placeName) => riddles.Find(r => r.PlaceName == placeName);

        /// <summary>아직 수수께끼에 막혀 있는 곳인가.</summary>
        public bool IsSealed(JourneyState state, string placeName)
        {
            if (!places[placeName].Opens.IsMet(state)) return true;
            Riddle riddle = riddles.Find(r => r.Opens == placeName);
            return riddle != null && !riddle.IsSolved(state);
        }

        private Riddle ReadRiddle(TextBlock b)
        {
            string place = b.Get("장소");
            var stones = new List<Riddle.Stone>();
            foreach (string line in b.GetAll("돌"))
            {
                int cut = line.LastIndexOf(' ');
                if (cut < 0) throw new FormatException(b.Name + ": 돌은 '자리 불빛' 이다 — " + line);
                stones.Add(new Riddle.Stone { Name = line.Substring(0, cut), At = SpotOf(place, line.Substring(0, cut)), Hue = line.Substring(cut + 1) });
            }
            var order = new List<int>();
            foreach (string name in b.GetList("차례")) order.Add(stones.FindIndex(s => s.Name == name));
            return new Riddle
            {
                Name = b.Name, PlaceName = place, Opens = b.Get("여는곳"), NightOnly = b.Get("때") == "밤", Neighbours = b.Get("갈래") == "이웃",
                Stones = stones, Order = order, ClueName = b.Get("실마리"), ClueAt = SpotOf(place, b.Get("실마리")), Clue = string.Join("\n", b.Body),
            };
        }

        private void CheckRiddles(List<string> found)
        {
            foreach (Riddle riddle in riddles)
            {
                if (!places.TryGetValue(riddle.PlaceName, out Place place)) { found.Add(riddle.Name + ": 없는 곳에 있다 — " + riddle.PlaceName); continue; }
                if (!places.ContainsKey(riddle.Opens)) found.Add(riddle.Name + ": 없는 곳을 연다 — " + riddle.Opens);
                else if (place.Field != null && GateTo(place, riddle.Opens) == null) found.Add(riddle.Name + ": 열릴 길목이 지도에 없다 — " + riddle.Opens);
                if (riddle.Clue.Length == 0) found.Add(riddle.Name + ": 실마리가 비었다.");
                if (riddle.Neighbours) continue;
                var once = new HashSet<int>(riddle.Order);
                if (once.Contains(-1) || once.Count != riddle.Stones.Count || riddle.Order.Count != riddle.Stones.Count) found.Add(riddle.Name + ": 차례에 돌이 빠졌거나 겹친다.");
            }
        }
    }
}
