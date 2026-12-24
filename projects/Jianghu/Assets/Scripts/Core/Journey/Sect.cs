using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;

namespace Jianghu.Core.Journey
{
    /// <summary>문파가 내주는 무공 하나.</summary>
    public sealed class SectArt
    {
        public MartialArt Art { get; internal set; }

        /// <summary>전수받는 데 있어야 하는 공적. 문하생과 벗은 덜 든다(<see cref="Sect.NeedOf"/>).</summary>
        public int Merit { get; internal set; }

        /// <summary>비전 — 문하생에게만 가르친다. 빼앗을 수는 있다.</summary>
        public bool Secret { get; internal set; }

        /// <summary>절대비기 — 비전까지 익힌 문하생이 장문의 시험(<see cref="Sect.TrialScene"/>)을 이겨야 얻는다. 비급으로는 얻지 못한다.</summary>
        public bool Ultimate { get; internal set; }
    }

    /// <summary>지금 왜 배울 수 없는가.</summary>
    public enum LessonBlock { None = 0, Known = 1, Grudge = 2, MembersOnly = 3, Merit = 4, Lore = 5, SecretFirst = 6, Trial = 7, Path = 8 }

    /// <summary>
    /// 문파의 연무장(<c>Story/sects.txt</c>). 위력적인 무공은 저마다 임자가 있고, 배우는 길은 셋이다.
    /// <list type="bullet">
    /// <item>공적 — 의뢰와 대련으로 쌓아 전수받는다. 입문했으면 절반이면 된다.</item>
    /// <item>인연 — 그 문파에 벗이 있으면 덜 까다롭다.</item>
    /// <item>도장깨기 — 산문을 연달아 이기면 비급 하나를 가져간다. 대신 원한이 남아 다시는 가르치지 않는다.</item>
    /// </list>
    /// </summary>
    public sealed class Sect
    {
        /// <summary>전수에 드는 날.</summary>
        public const int LessonDays = 3;

        /// <summary>전수에 드는 심득 — 여느 무공과 비전.</summary>
        public const int LessonLore = 4, SecretLore = 10;

        /// <summary>벗 하나가 덜어 주는 공적(%)과 그 끝.</summary>
        private const int FriendDiscount = 20, MaxDiscount = 40;

        public string Name { get; private set; }
        public string PlaceName { get; private set; }
        public FieldPoint At { get; private set; }
        public string About { get; private set; }
        public Alignment Alignment { get; private set; }
        public IReadOnlyList<SectArt> Arts { get; private set; }
        public IReadOnlyList<string> Friends { get; private set; }

        /// <summary>대련과 도장깨기의 이야기. 조건과 되풀이는 그 장면이 안다.</summary>
        public string SparScene { get; private set; }
        public string StormScene { get; private set; }

        /// <summary>절대비기를 건 시험의 장면. 없으면 빈 문자열.</summary>
        public string TrialScene { get; private set; }

        /// <summary>연무장에 세운 그림과 높이. 없으면 빈 문자열.</summary>
        public string Prop { get; private set; }
        public double PropHeight { get; private set; }

        public string JoinMark { get; private set; }
        internal IReadOnlyList<StoryCondition> Shown { get; private set; }

        /// <summary>연무장이 열렸는가. '보임' 가운데 하나만 맞으면 된다.</summary>
        public bool IsOpen(JourneyState state)
        {
            foreach (StoryCondition when in Shown) if (when.IsMet(state)) return true;
            return Shown.Count == 0;
        }

        public static string MeritMark(string sect) => "공적:" + sect;
        public static string GrudgeMark(string sect) => "원한:" + sect;
        public static string BookMark(string sect) => "비급:" + sect;

        public int MeritOf(JourneyState state) => state.MarkOf(MeritMark(Name));
        public bool IsMember(JourneyState state) => JoinMark.Length > 0 && state.MarkOf(JoinMark) != 0;
        public bool HoldsGrudge(JourneyState state) => state.MarkOf(GrudgeMark(Name)) != 0;

        /// <summary>도장깨기로 얻은, 아직 고르지 않은 비급의 수.</summary>
        public int Books(JourneyState state) => state.MarkOf(BookMark(Name));

        /// <summary>벗 이상인 사람들.</summary>
        public List<string> FriendsOf(JourneyState state)
        {
            var close = new List<string>();
            foreach (string who in Friends) if (Bond.Level(state, who) >= 2) close.Add(who);
            return close;
        }

        /// <summary>이 사람에게 이 무공이 요구하는 공적.</summary>
        public int NeedOf(JourneyState state, SectArt lesson)
        {
            int need = lesson.Merit * (100 - Math.Min(MaxDiscount, FriendsOf(state).Count * FriendDiscount)) / 100;
            return IsMember(state) ? need / 2 : need;
        }

        /// <summary>이 사람이 배울 수 있는 무공이 하나라도 있는 문파인가. 정파와 마교는 서로의 연무장에서 배울 것이 없다.</summary>
        public bool Teaches(JourneyState state)
        {
            foreach (SectArt each in Arts) if (Affinity.CanLearn(state.Alignment, each.Art)) return true;
            return false;
        }

        public int LoreOf(JourneyState state, SectArt lesson) =>
            Affinity.Cost(Affinity.Of(state.Alignment, lesson.Art), lesson.Secret ? SecretLore : LessonLore);

        public LessonBlock BlockOf(JourneyState state, SectArt lesson)
        {
            if (state.Find(lesson.Art.Name) != null) return LessonBlock.Known;
            if (!Affinity.CanLearn(state.Alignment, lesson.Art)) return LessonBlock.Path;
            if (lesson.Ultimate) return BlockOfUltimate(state, lesson);
            if (Books(state) > 0) return LessonBlock.None;
            if (HoldsGrudge(state)) return LessonBlock.Grudge;
            if (lesson.Secret && !IsMember(state)) return LessonBlock.MembersOnly;
            if (MeritOf(state) < NeedOf(state, lesson)) return LessonBlock.Merit;
            return state.Lore < LoreOf(state, lesson) ? LessonBlock.Lore : LessonBlock.None;
        }

        /// <summary>절대비기의 문턱. 다 갖추었으면 <see cref="LessonBlock.Trial"/> — 남은 것은 시험뿐이다.</summary>
        private LessonBlock BlockOfUltimate(JourneyState state, SectArt lesson)
        {
            if (HoldsGrudge(state)) return LessonBlock.Grudge;
            if (!IsMember(state)) return LessonBlock.MembersOnly;
            foreach (SectArt each in Arts) if (each.Secret && state.Find(each.Art.Name) == null) return LessonBlock.SecretFirst;
            return MeritOf(state) < NeedOf(state, lesson) ? LessonBlock.Merit : LessonBlock.Trial;
        }

        /// <summary>전수받는다. 비급이 있으면 그것을 먼저 쓴다 — 심득도 날도 들지 않지만 스승도 없다.</summary>
        public LearnedArt Teach(JourneyState state, SectArt lesson)
        {
            if (BlockOf(state, lesson) != LessonBlock.None) throw new InvalidOperationException("지금은 배울 수 없다: " + lesson.Art.Name);
            if (Books(state) > 0) state.AddMark(BookMark(Name), -1);
            else
            {
                state.EarnLore(-LoreOf(state, lesson));
                state.PassDays(LessonDays);
            }
            return state.Learn(lesson.Art);
        }

        internal static Sect Read(TextBlock b)
        {
            var sect = new Sect
            {
                Name = b.Name, PlaceName = b.Get("장소"), At = FieldPoint.Parse(b.Get("자리")), About = string.Join("\n", b.Body), JoinMark = b.Get("입문"),
                Friends = b.GetList("벗"), SparScene = b.Get("대련"), StormScene = b.Get("도장깨기"), TrialScene = b.Get("시험"),
            };
            string[] prop = b.Get("그림").Split(' ');
            sect.Prop = prop[0];
            sect.PropHeight = prop.Length > 1 ? FieldPoint.Number(prop[1]) : 0;
            var shown = new List<StoryCondition>();
            foreach (string line in b.GetAll("보임")) shown.Add(StoryCondition.Parse(line));
            sect.Shown = shown;
            School school = null;
            foreach (School each in SchoolCatalog.All) if (each.Name == b.Name) school = each;
            sect.Alignment = school == null ? throw new FormatException("없는 문파다 — " + b.Name) : school.Alignment;
            var arts = new List<SectArt>();
            foreach (string key in new[] { "비기", "무공", "비전" })
                foreach (string item in b.GetList(key))
                {
                    int cut = item.LastIndexOf(' ');
                    MartialArt art = cut < 0 ? null : StoryLibrary.FindArt(item.Substring(0, cut).Trim());
                    if (art == null) throw new FormatException(b.Name + ": 무공은 '이름 공적' 이다 — " + item);
                    if (art.School != b.Name) throw new FormatException(b.Name + ": 이 문파의 무공이 아니다 — " + art.Name);
                    arts.Add(new SectArt { Art = art, Merit = int.Parse(item.Substring(cut + 1)), Secret = key == "비전", Ultimate = key == "비기" });
                }
            sect.Arts = arts;
            return sect;
        }
    }
}
