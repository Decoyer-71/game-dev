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

        /// <summary>비전 — 문하생에게만 가르친다.</summary>
        public bool Secret { get; internal set; }

        /// <summary>절대비기 — 비전까지 익힌 문하생이 장문의 시험(<see cref="Sect.TrialScene"/>)을 이겨야 얻는다. 동료는 <see cref="Sect.UltimateStage"/> 까지 닦아 물려받는다.</summary>
        public bool Ultimate { get; internal set; }
    }

    /// <summary>지금 왜 배울 수 없는가.</summary>
    public enum LessonBlock { None = 0, Known = 1, Grudge = 2, MembersOnly = 3, Merit = 4, Lore = 5, SecretFirst = 6, Trial = 7, Path = 8, Depth = 9 }

    /// <summary>
    /// 문파의 연무장(<c>Story/sects.txt</c>). 무공은 그 문파 사람만 배운다 — 입문한 나, 그리고 그 문파에서 온 동료.
    /// 내가 의뢰와 대련으로 쌓은 공적을 배우는 사람이 함께 쓴다. 벗이 있으면 덜 까다롭다.
    /// 도장깨기로 빼앗은 비급은 읽고 덮을 뿐이다. 이치만 심득으로 남고, 그 문파는 다시는 가르치지 않는다.
    /// </summary>
    public sealed class Sect
    {
        /// <summary>전수에 드는 날.</summary>
        public const int LessonDays = 3;

        /// <summary>전수에 드는 심득 — 여느 무공과 비전, 그리고 동료가 물려받는 절대비기.</summary>
        public const int LessonLore = 4, SecretLore = 10, UltimateLore = 30;

        /// <summary>동료가 절대비기를 물려받으려면 제 문파의 무공 하나를 이만큼은 닦아야 한다.</summary>
        public const int UltimateStage = 8;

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

        public int MeritOf(JourneyState state) => state.MarkOf(MeritMark(Name));
        public bool IsMember(JourneyState state) => JoinMark.Length > 0 && state.MarkOf(JoinMark) != 0;
        public bool HoldsGrudge(JourneyState state) => state.MarkOf(GrudgeMark(Name)) != 0;

        /// <summary>벗 이상인 사람들.</summary>
        public List<string> FriendsOf(JourneyState state)
        {
            var close = new List<string>();
            foreach (string who in Friends) if (Bond.Level(state, who) >= 2) close.Add(who);
            return close;
        }

        // ─────────────── 배움 ───────────────
        // state 는 나의 여정이고 learner 는 배우는 사람이다. 공적과 원한은 나의 것이고, 심득과 익힌 무공은 배우는 사람의 것이다.

        /// <summary>문하생으로 배우는가. 동료는 제 문파의 연무장에서 언제나 문하생이다.</summary>
        private bool IsMember(JourneyState state, JourneyState learner) => learner == state ? IsMember(state) : learner.BelongsTo(Name);

        /// <summary>이 사람에게 이 무공이 요구하는 공적.</summary>
        public int NeedOf(JourneyState state, JourneyState learner, SectArt lesson)
        {
            int need = lesson.Merit * (100 - Math.Min(MaxDiscount, FriendsOf(state).Count * FriendDiscount)) / 100;
            return IsMember(state, learner) ? need / 2 : need;
        }

        public int LoreOf(JourneyState learner, SectArt lesson) =>
            learner.LoreFor(lesson.Art, lesson.Ultimate ? UltimateLore : lesson.Secret ? SecretLore : LessonLore);

        public LessonBlock BlockOf(JourneyState state, JourneyState learner, SectArt lesson)
        {
            if (learner.Find(lesson.Art.Name) != null) return LessonBlock.Known;
            if (!Affinity.CanLearn(learner, lesson.Art)) return LessonBlock.Path;
            if (HoldsGrudge(state)) return LessonBlock.Grudge;
            if ((lesson.Secret || lesson.Ultimate) && !IsMember(state, learner)) return LessonBlock.MembersOnly;
            if (lesson.Ultimate) foreach (SectArt each in Arts) if (each.Secret && learner.Find(each.Art.Name) == null) return LessonBlock.SecretFirst;
            if (MeritOf(state) < NeedOf(state, learner, lesson)) return LessonBlock.Merit;
            // 주인공은 장문과 겨뤄 비기를 얻고, 동료는 제 문파의 무공을 깊이 닦아 물려받는다.
            if (lesson.Ultimate && learner == state) return LessonBlock.Trial;
            if (lesson.Ultimate && DeepestOf(learner) < UltimateStage) return LessonBlock.Depth;
            return learner.Lore < LoreOf(learner, lesson) ? LessonBlock.Lore : LessonBlock.None;
        }

        /// <summary>이 문파의 무공 가운데 가장 깊이 익힌 성.</summary>
        private int DeepestOf(JourneyState learner)
        {
            int deepest = 0;
            foreach (LearnedArt art in learner.Arts) if (art.Art.School == Name) deepest = Math.Max(deepest, art.Stage);
            return deepest;
        }

        /// <summary>전수받는다. 배우는 사람의 심득이 들고, 나의 날이 간다.</summary>
        public LearnedArt Teach(JourneyState state, JourneyState learner, SectArt lesson)
        {
            if (BlockOf(state, learner, lesson) != LessonBlock.None) throw new InvalidOperationException("지금은 배울 수 없다: " + lesson.Art.Name);
            learner.EarnLore(-LoreOf(learner, lesson));
            state.PassDays(LessonDays);
            return learner.Learn(lesson.Art);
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
