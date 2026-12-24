using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;
namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 돌아다니며 부딪히는 것들(<c>Story/wilds.txt</c>) — 도적 · 궤짝 · 수련 자리 · 배움 · 공고의 일감. **한 덩어리가 곧 하나다.**
    /// 어디서나 같은 꼴이라 장면을 손으로 쓰지 않고 여기서 짓는다.
    /// <code>
    /// === 갈대밭의 도적
    /// 장소: 낙수나루 길
    /// 자리: 20 12
    /// 사람: 산적, 산적        선 사람들 (그림: chest 0.9 처럼 물건을 놓을 수도 있다)
    /// 적: 흑풍채 졸개, 흑풍채 졸개   있으면 싸운다
    /// 덮침: 4                이만큼 다가가면 먼저 덤빈다. 없으면 겨룰지 묻는다
    /// 다시: 3                며칠 뒤 다시 나오는가. 없으면 한 번뿐이다
    /// 값: 심득 3             치러야 얻는 것(배움)
    /// 얻음: 은전 6, 경험 10, 하단전 1, 무공 호중한보 1
    /// 말: 산적: 통행세는 알아서 놓고 가라.
    /// 이김: 둘은 숲으로 달아났다.
    /// 짐: 주머니가 가벼워졌다.
    /// 가르침: 예              이야기에서 '> 가르침 이름' 으로 들어야 나온다
    /// 공고: 갈대밭에 도적 둘. 잡는 이에게 은 여덟 냥.   게시판에서 받아야 나온다
    /// </code>
    /// </summary>
    public sealed partial class StoryLibrary
    {
        /// <summary>게시판에 붙은 일감 하나.</summary>
        public sealed class Notice
        {
            internal string SceneName;
            internal StoryCondition When;
            public string Name { get; internal set; }
            public string Text { get; internal set; }

            /// <summary>붙는 고을.</summary>
            public string Town { get; internal set; }

            /// <summary>찾아가야 할 곳.</summary>
            public string PlaceName { get; internal set; }
            public string Reward { get; internal set; }

            /// <summary>누군가를 잡아 달라는 일감인가. 수배지로 붙는다.</summary>
            public bool Hunt { get; internal set; }
        }

        private readonly List<Notice> notices = new List<Notice>();

        /// <summary>일감을 받았다는 기억. 마치면 지워진다.</summary>
        public static string TakenMark(string notice) => "일감:" + notice;

        /// <summary>이야기에서 배울 길을 들었다는 기억.</summary>
        public static string HeardMark(string lesson) => "가르침:" + lesson;

        private static readonly string[] Purses = { "은전", "심득", "경험", "치료", "내상", "깨달음" };

        private void AddWild(TextBlock b)
        {
            StoryLine Command(params string[] args) => new StoryLine { Kind = StoryLineKind.Command, Args = args };
            StoryLine Option(string text, string to, string when = "") => new StoryLine { Kind = StoryLineKind.Option, Text = text, Args = new[] { to }, Condition = StoryCondition.Parse(when) };
            List<StoryLine> Say(string key)
            {
                var lines = new List<StoryLine>();
                foreach (string line in b.GetAll(key)) lines.Add(ReadLine(b, line));
                return lines;
            }

            bool fights = b.Get("적").Length > 0, lesson = b.Get("값").Length > 0;
            double ambush = FieldPoint.Number(b.Get("덮침", "0"));
            string notice = b.Get("공고");
            StoryCondition when = StoryCondition.Parse(b.Get("조건"));
            if (notice.Length > 0)
            {
                notices.Add(new Notice { SceneName = b.Name, When = when, Name = b.Name, Text = notice, Town = b.Get("게시", TownNameOf(b.Get("장소"))), PlaceName = b.Get("장소"), Reward = b.Get("얻음"), Hunt = fights });
                when = StoryCondition.Parse(TakenMark(b.Name));
            }

            if (b.Get("가르침") == "예") when = StoryCondition.Parse(HeardMark(b.Name));

            var rewards = new List<StoryLine>();
            foreach (string each in b.GetList("얻음")) rewards.Add(Command(RewardOf(b, each)));
            if (notice.Length > 0) rewards.Add(Command("일감끝", b.Name));

            StoryScene Scene(string name, IEnumerable<StoryLine> lines)
            {
                var scene = new StoryScene
                {
                    Name = name, Title = b.Get("제목", b.Name), PlaceName = "", Stage = "", Condition = StoryCondition.Always, Side = true, InPlace = true,
                    Prop = "", Companion = "", Waiting = new string[0], Lines = new List<StoryLine>(lines),
                };
                Add(scene);
                return scene;
            }

            var first = Say("말");
            if (fights)
            {
                StoryLine fight = Command(b.Get("겨룸", "전투"), b.Get("적"), b.Name + ":이김", b.Name + ":짐");
                List<StoryLine> won = Say("이김");
                won.AddRange(rewards);
                if (won.Count == rewards.Count) won.Insert(0, new StoryLine { Kind = StoryLineKind.Say, Speaker = "", Text = "길이 다시 조용해졌다." });
                Scene(b.Name + ":이김", won);
                List<StoryLine> lost = Say("짐");
                if (lost.Count == 0) lost.Add(new StoryLine { Kind = StoryLineKind.Say, Speaker = "", Text = "정신을 차려 보니 하늘이 보였다. 몸을 추슬러 일어났다." });
                Scene(b.Name + ":짐", lost);
                if (ambush > 0) first.Add(fight);
                else
                {
                    Scene(b.Name + ":겨룸", new[] { fight });
                    Scene(b.Name + ":물러남", new[] { new StoryLine { Kind = StoryLineKind.Say, Speaker = "", Text = "지금은 때가 아니다." } });
                    first.Add(Option(b.Get("고름", "맞선다"), b.Name + ":겨룸"));
                    first.Add(Option("물러난다", b.Name + ":물러남"));
                }
            }
            else if (lesson)
            {
                string[] price = b.Get("값").Split(' ');
                if (price.Length != 2 || price[0] != "심득" && price[0] != "은전") throw new FormatException(b.Name + ": 값은 '심득 3' 이나 '은전 10' 이다 — " + b.Get("값"));
                List<StoryLine> learned = Say("이김");
                learned.Insert(0, Command(price[0], "-" + price[1]));
                learned.AddRange(rewards);
                Scene(b.Name + ":익힘", learned);
                Scene(b.Name + ":미룸", new[] { new StoryLine { Kind = StoryLineKind.Say, Speaker = "", Text = b.Get("미룸", "서두르지 않기로 했다. 다시 오면 된다.") } });
                string[] schools = SchoolsOf(b);
                string mine = string.Concat(Array.ConvertAll(schools, s => ", 소속:" + s));
                first.Add(Option(b.Get("고름", "익힌다") + " · " + price[0] + " " + price[1], b.Name + ":익힘", price[0] + ">=" + price[1] + mine));
                foreach (string school in schools)
                {
                    // 남의 문파 무공이다. 옮겨 적은 것은 무공 명령이 그 문파의 동료에게 건네거나 맡아 둔다
                    var copied = new List<StoryLine> { new StoryLine { Kind = StoryLineKind.Say, Speaker = "", Text = school + "의 무공이었다. 그 문파 사람이 아니면 익히지 않는 것이 강호의 법도다. 초식의 그림만 옮겨 적었다." } };
                    copied.AddRange(rewards);
                    copied.Add(Command("깃발", StoryRunner.SeenMark(b.Name + ":익힘")));
                    Scene(b.Name + ":옮김", copied);
                    first.Add(Option("옮겨 적는다", b.Name + ":옮김", "!소속:" + school));
                    break;
                }
                first.Add(Option("다음으로 미룬다", b.Name + ":미룸"));
            }
            else first.AddRange(rewards);

            string kind = b.Get("갈래");
            Add(new StoryScene
            {
                Name = b.Name, Title = b.Get("제목", b.Name), PlaceName = b.Get("장소"), Stage = "", Condition = when, Side = true, InPlace = true,
                // 배움은 익힐 때까지, 물러설 수 있는 싸움은 이길 때까지 그 자리에 남는다
                Again = b.GetInt("다시", 0), Ambush = ambush, Hidden = b.Get("숨음") == "예", Companion = b.Get("말동무"),
                Until = lesson ? StoryRunner.SeenMark(b.Name + ":익힘") : fights ? StoryRunner.SeenMark(b.Name + ":이김") : "",
                Sort = fights ? StoryKind.Fight : lesson || kind == "배움" ? StoryKind.Lesson : kind == "수련" ? StoryKind.Drill : StoryKind.Find,
                Prop = PropOf(b, out double tall), PropHeight = tall, At = b.Get("자리").Length > 0 ? SpotOf(b.Get("장소"), b.Get("자리")) : (FieldPoint?)null,
                Waiting = b.GetList("사람"), Lines = first,
            });
        }

        /// <summary>가르치는 무공의 임자 문파. 임자 없는 강호 무공이면 비어 있다. 한 자리에서 두 문파의 무공을 함께 내놓지 않는다.</summary>
        private static string[] SchoolsOf(TextBlock b)
        {
            var schools = new List<string>();
            foreach (string each in b.GetList("얻음"))
            {
                string[] w = each.Split(' ');
                MartialArt art = w[0] == "무공" ? FindArt(w[1]) : null;
                if (art != null && !art.IsWandererArt && !schools.Contains(art.School)) schools.Add(art.School);
            }
            if (schools.Count > 1) throw new FormatException(b.Name + ": 두 문파의 무공을 함께 내놓는다 — " + string.Join(", ", schools));
            return schools.ToArray();
        }

        private string TownNameOf(string placeName) => places.TryGetValue(placeName, out Place place) && place.IsDistrict ? place.Town : placeName;

        /// <summary><c>은전 10</c> · <c>하단전 2</c> · <c>무공 호중한보 1</c> · <c>금창약 1</c></summary>
        private static string[] RewardOf(TextBlock b, string text)
        {
            string[] w = text.Split(' ');
            if (w[0] == "무공") return w.Length > 2 ? new[] { "무공", w[1], w[2] } : new[] { "무공", w[1] };
            if (w[0] == "병기") return new[] { "물건", text.Substring(3) };
            if (w[0] == "깃발") return new[] { "깃발", w[1] };
            int cut = text.LastIndexOf(' ');
            if (cut < 0 || !int.TryParse(text.Substring(cut + 1), out _)) throw new FormatException(b.Name + ": 얻음은 '이름 수' 다 — " + text);
            string name = text.Substring(0, cut), count = text.Substring(cut + 1);
            if (Array.IndexOf(Purses, name) >= 0) return new[] { name, count };
            return Array.IndexOf(Growth.Names, name) >= 0 ? new[] { "단전", name, count } : new[] { "얻음", name, count };
        }

        // ─────────────── 게시판 ───────────────

        /// <summary>이 고을의 게시판에 지금 붙어 있는 일감들.</summary>
        public List<Notice> NoticesAt(JourneyState state)
        {
            string town = TownOf(state.Place).Name;
            return notices.FindAll(n => n.Town == town && n.When.IsMet(state) && state.MarkOf(TakenMark(n.Name)) == 0 && IsDue(scenes[n.SceneName], state));
        }

        public bool HasTaken(JourneyState state, Notice notice) => state.MarkOf(TakenMark(notice.Name)) > 0;

        /// <summary>맡은 일감들. 일지가 보여 준다.</summary>
        public List<Notice> Taken(JourneyState state) => notices.FindAll(n => HasTaken(state, n));

        /// <summary>길은 들었으나 아직 찾아가 익히지 않은 것들.</summary>
        public List<StoryScene> Unlearned(JourneyState state) => sceneOrder.FindAll(s => s.Sort == StoryKind.Lesson && state.MarkOf(HeardMark(s.Name)) > 0 && IsDue(s, state));

        public void Take(JourneyState state, Notice notice) => state.SetMark(TakenMark(notice.Name), 1);

        /// <summary>아직 맡지 않은 의뢰와 그것을 부탁할 사람. 게시판이 '찾아갈 사람' 으로 알려 준다.</summary>
        public List<(Quest quest, string who, string place)> OffersAt(JourneyState state)
        {
            string town = TownOf(state.Place).Name;
            var offers = new List<(Quest, string, string)>();
            foreach (Quest quest in quests)
            {
                if (quest.Kind != "의뢰" || quest.StatusOf(state) != QuestStatus.Hidden || !quest.IsFor(state)) continue;
                foreach (StoryScene scene in sceneOrder)
                {
                    if (!Opens(scene, quest)) continue;
                    Passerby giver = folk.Find(f => f.Name == scene.Companion);
                    string where = scene.PlaceName.Length > 0 ? scene.PlaceName : giver?.PlaceName;
                    if (where == null || TownNameOf(where) != town || !IsReady(scene, state)) continue;
                    offers.Add((quest, giver != null ? giver.Title : scene.Waiting.Count > 0 ? scene.Waiting[0] : scene.Title, where));
                    break;
                }
            }
            return offers;
        }

        /// <summary>이 장면이나 거기서 갈라지는 장면이 그 의뢰를 여는가.</summary>
        private bool Opens(StoryScene scene, Quest quest, int depth = 0)
        {
            foreach (StoryLine line in scene.Lines)
            {
                if (line.Kind == StoryLineKind.Command && line.Args[0] == "깃발") foreach (string mark in quest.Shown.MarksRead) if (mark == line.Args[1]) return true;
                if (depth < 3 && line.Kind == StoryLineKind.Option && scenes.TryGetValue(line.Args[0], out StoryScene next) && Opens(next, quest, depth + 1)) return true;
            }
            return false;
        }
    }
}
