using System;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 장면 파일의 <c>> 명령</c> 하나. **명령을 더하려면 <see cref="All"/> 에 한 항목만 넣는다** —
    /// 읽기·검사·실행이 모두 이 표를 본다.
    /// </summary>
    internal sealed class StoryCommand
    {
        private enum Arg { Toward, Scene, Art, Foes, Place, Number, Mark, Ending, Words, Person, Pose, Gear, Goods, Bond, Sect, Water, Companion, Mate, Kin, Side, Seat, Gesture, Table, Dantian, Wild, Lesson, Outfit, Stage }

        private string name;
        private Arg[] args;
        private int optional;
        private Action<StoryRunner, string[]> run;

        private static readonly Dictionary<string, StoryCommand> All = Table(
            Make("전투", (r, a) => r.StartBattle(TextBlock.SplitList(a[1]), a[2], a[3]), Arg.Foes, Arg.Scene, Arg.Scene),
            Make("비무", (r, a) => r.StartBattle(TextBlock.SplitList(a[1]), a[2], a[3], true), Arg.Foes, Arg.Scene, Arg.Scene),
            Make("단체전", (r, a) => r.StartBattle(TextBlock.SplitList(a[1]), a[2], a[3], false, true), Arg.Foes, Arg.Scene, Arg.Scene),
            Make("단체비무", (r, a) => r.StartBattle(TextBlock.SplitList(a[1]), a[2], a[3], true, true), Arg.Foes, Arg.Scene, Arg.Scene),
            Make("합류", (r, a) => Join(r, a[1]), Arg.Companion),
            Make("낚시", (r, a) => r.StartFishing(a[1], a[2], a[3]), Arg.Water, Arg.Scene, Arg.Scene),
            Make("공적", (r, a) => Serve(r, a[1], int.Parse(a[2])), Arg.Sect, Arg.Number),
            Make("비급", (r, a) => Plunder(r, a[1]), Arg.Sect),
            Make("입문", (r, a) => Enroll(r, a[1]), Arg.Sect),
            Make("장면", (r, a) => r.GoTo(a[1]), Arg.Scene),
            Make("무공", (r, a) => Learn(r, a[1], a.Length > 2 ? int.Parse(a[2]) : 1), 1, Arg.Art, Arg.Number),
            Make("배움", (r, a) => Study(r, a[1], a.Length > 2 ? int.Parse(a[2]) : 1), 1, Arg.Art, Arg.Number),
            Make("깃발", (r, a) => r.State.SetMark(a[1], 1), Arg.Mark),
            Make("기록", (r, a) => Record(r, a[1], int.Parse(a[2])), Arg.Mark, Arg.Number),
            Make("깨달음", (r, a) => Awaken(r, int.Parse(a[1])), Arg.Number),
            Make("자세", (r, a) => r.Pose(a[1], Poses[a[2]]), Arg.Person, Arg.Pose),
            Make("등장", (r, a) => r.Perform(a[1], StoryAct.Enter, a.Length > 2 ? a[2] : ""), 1, Arg.Person, Arg.Side),
            Make("퇴장", (r, a) => r.Perform(a[1], StoryAct.Leave, a.Length > 2 ? a[2] : ""), 1, Arg.Person, Arg.Side),
            Make("사라짐", (r, a) => r.Pose(a[1], StoryPose.Gone), Arg.Person),
            Make("앉음", (r, a) => r.Perform(a[1], StoryAct.Sit, a.Length > 2 ? a[2] : ""), 1, Arg.Person, Arg.Seat),
            Make("몸짓", (r, a) => r.Perform(a[1], StoryAct.Gesture, a[2]), Arg.Person, Arg.Gesture),
            Make("놓음", (r, a) => r.Perform(a[2], StoryAct.Place, a[1]), Arg.Table, Arg.Person),
            Make("치움", (r, a) => r.Perform(a.Length > 1 ? a[1] : "", StoryAct.Clear, ""), 1, Arg.Person),
            Make("배경", (r, a) => r.MoveTo(a[1]), Arg.Stage),
            Make("다가감", (r, a) => r.Perform(a[1], StoryAct.Approach, a[2]), Arg.Person, Arg.Person),
            Make("바라봄", (r, a) => r.Perform(a[1], StoryAct.Face, a[2]), Arg.Person, Arg.Toward),
            Make("함께걸음", (r, a) => r.Perform("", StoryAct.Stroll, a[1]), Arg.Side),
            Make("물건", (r, a) => r.Give(a[1]), Arg.Gear),
            Make("얻음", (r, a) => Gain(r, a[1], a.Length > 2 ? int.Parse(a[2]) : 1), 1, Arg.Goods, Arg.Number),
            Make("건넴", (r, a) => Gain(r, a[1], a.Length > 2 ? -int.Parse(a[2]) : -1), 1, Arg.Goods, Arg.Number),
            Make("인연", (r, a) => Befriend(r, a[1], int.Parse(a[2])), Arg.Bond, Arg.Number),
            Make("맺음", (r, a) => Tie(r, a[1], (KinKind)Array.IndexOf(Kinship.Kinds, a[2])), Arg.Mate, Arg.Kin),
            Make("깊어짐", (r, a) => Rise(r, a[1]), Arg.Mate),
            Make("은전", (r, a) => Pay(r, int.Parse(a[1])), Arg.Number),
            Make("경험", (r, a) => r.EarnExp(int.Parse(a[1])), Arg.Number),
            Make("단전", (r, a) => Deepen(r, a[1], int.Parse(a[2])), Arg.Dantian, Arg.Number),
            Make("일감끝", (r, a) => { int keys = r.State.CountOf(r.Library.EchoKey), more = r.Library.Settle(r.State, a[1]); if (more > 0) r.Notify("고을의 명성 덕에 은전 +" + more); if (r.State.CountOf(r.Library.EchoKey) > keys) r.Notify(StoryLibrary.EchoKeyName + " +1"); }, Arg.Wild),
            Make("가르침", (r, a) => Hear(r, a[1]), Arg.Lesson),
            Make("심득", (r, a) => Ponder(r, int.Parse(a[1])), Arg.Number),
            Make("시간", (r, a) => PassDays(r, int.Parse(a[1])), Arg.Number),
            Make("치료", (r, a) => Heal(r, int.Parse(a[1])), Arg.Number),
            Make("내상", (r, a) => Hurt(r, int.Parse(a[1])), Arg.Number),
            Make("이동", (r, a) => r.State.Place = a[1], Arg.Place),
            Make("장막", (r, a) => r.DropCurtain(a[1], a[2]), Arg.Words, Arg.Words),
            Make("오프닝", (r, a) => r.ShowFilm()),
            Make("차림", (r, a) => r.PutOn(r.Library.HeroOf(r.State).OutfitOf(a[1])), Arg.Outfit),
            Make("매듭", (r, a) => r.Finish(a[1]), Arg.Ending));

        /// <summary>싸움을 여는 명령인가. 둘째 값이 적, 셋째가 이긴 장면이다.</summary>
        internal static bool IsBattle(string command) => All.TryGetValue(command, out StoryCommand found) && found.args.Length > 0 && found.args[0] == Arg.Foes;

        private static readonly Dictionary<string, StoryPose> Poses = new Dictionary<string, StoryPose>
        {
            { "서기", StoryPose.Stand }, { "무릎", StoryPose.Kneel }, { "쓰러짐", StoryPose.Down },
        };

        /// <summary>드나들고 바라보는 쪽.</summary>
        private static readonly string[] Sides = { "왼쪽", "오른쪽", "뒤", "앞", "곁" };

        /// <summary>앉는 것. '바닥' 은 의자를 놓지 않고, '옥좌' 는 배경 그림 속 높은 자리에 정면으로 앉힌다.</summary>
        private static readonly string[] Seats = { "의자", "낮은 의자", "걸상", "밝은 의자", "밝은 걸상", "궤짝", "비석", "방석", "바닥", "옥좌" };

        private static readonly string[] Gestures = { "찻잔", "포권", "가리킴", "생각", "놀람", "앉음", "좌선", "식사", "뽑기", "베기", "맞음", "수련" };

        /// <summary>사람 앞에 놓는 것. 침상과 짚자리는 그 사람을 그 위에 눕힌다.</summary>
        private static readonly string[] Tables = { "밥상", "찻상", "술상", "낮은 찻상", "장부", "모닥불", "무덤", "침상", "짚자리" };

        public static StoryCommand Find(string name) => All.TryGetValue(name, out StoryCommand command) ? command : null;

        public void Run(StoryRunner runner, string[] values) => run(runner, values);

        // ─────────────── 실행 ───────────────

        /// <summary>익힐 사람이 없는 남의 문파 무공은 읽고 덮는다. 본 만큼 경험이 남는다 — 심득은 몸을 쓴 자리에서만 나온다.</summary>
        public const int StrangeExp = 32;

        /// <summary>산문을 셋이나 꺾은 싸움의 몫. 빼앗은 비급은 읽을 뿐 익히지는 않는다.</summary>
        public const int StrangeBookLore = 30;

        private static void Learn(StoryRunner r, string artName, int stage)
        {
            MartialArt art = StoryLibrary.FindArt(artName);
            if (!Affinity.CanLearn(r.State, art)) Pass(r, art, stage);
            else if (r.State.LearnAt(art, stage) != null) r.Notify("무공을 얻었다 — " + artName);
        }

        /// <summary>찾아가 배우는 무공. 서열의 아래를 다 닦지 않았으면 서책으로 두었다가 때가 되면 익힌다.</summary>
        private static void Study(StoryRunner r, string artName, int stage)
        {
            MartialArt art = StoryLibrary.FindArt(artName);
            if (Affinity.CanLearn(r.State, art) && r.State.Find(artName) == null && Succession.WhyNot(r.State, art) is string first)
            {
                r.State.KeepBook(art, stage);
                r.Notify(artName + " 서책 보관 — " + first);
            }
            else Learn(r, artName, stage);
        }

        /// <summary>남의 문파 무공. 그 문파의 동료가 곁에 있으면 바로 익히고, 앞으로 만날 사람이면 서책을 맡아 둔다.</summary>
        private static void Pass(StoryRunner r, MartialArt art, int stage)
        {
            bool someone = false;
            foreach (Companion who in r.Library.Companions)
            {
                if (who.School != art.School) continue;
                if (who.IsWith(r.State) && Succession.IsOpen(who.BodyIn(r.State), art))
                {
                    if (who.BodyIn(r.State).LearnAt(art, stage) == null) continue;
                    r.Notify(who.Name + " — " + art.Name + " 습득");
                    return;
                }
                someone |= !r.State.Crew.TryGetValue(who.Name, out JourneyState body) || body.Find(art.Name) == null;
            }
            if (someone)
            {
                r.State.KeepBook(art, stage);
                r.Notify(art.Name + " 서책 — " + art.School + " 사람을 위해 보관");
                return;
            }
            r.EarnExp(StrangeExp);
            r.Notify(art.Name + " — " + art.School + "의 무공. 경험 +" + StrangeExp);
        }

        /// <summary>문파에 이름을 올린다. 이제부터 그 문파의 무공을 배운다.</summary>
        private static void Enroll(StoryRunner r, string sect)
        {
            r.State.Join(sect);
            r.Notify(sect + " 입문");
            foreach (LearnedArt art in r.State.HandBooks(r.State)) r.Notify("맡아 둔 서책을 익혔다 — " + art.Art.Name);
        }

        private static void Record(StoryRunner r, string mark, int amount)
        {
            r.State.AddMark(mark, amount);
            int total = r.State.MarkOf(mark);
            // 의협과 악명은 오르내린 만큼, 헤아리는 일(찾은_닭)은 지금까지 몇인지를 말한다.
            r.Notify(mark == "의협" || mark == "악명" ? mark + (amount >= 0 ? " +" : " ") + amount : mark.Replace('_', ' ') + " — " + total + "번째");
        }

        private static void Serve(StoryRunner r, string sect, int amount)
        {
            r.State.AddMark(Sect.MeritMark(sect), amount);
            r.Notify(sect + " 공적 +" + amount);
        }

        /// <summary>산문을 꺾고 비급을 빼앗는다. 남의 무공이라 익히지는 못하고 이치만 읽는다. 그 문파는 잊지 않는다.</summary>
        private static void Plunder(StoryRunner r, string sect)
        {
            r.State.SetMark(Sect.GrudgeMark(sect), 1);
            r.State.EarnLore(StrangeBookLore);
            r.Notify(sect + "의 비급 한 권 — 읽고 덮음. 심득 +" + StrangeBookLore);
        }

        private static void Gain(StoryRunner r, string name, int count)
        {
            Goods goods = r.Library.Goods[name];
            r.State.Gain(goods, Math.Max(count, -r.State.CountOf(goods)));
            r.Notify(count > 0 ? name + " +" + count : name + " " + count);
        }

        private static void Befriend(StoryRunner r, string who, int amount)
        {
            r.State.AddMark(Bond.MarkOf(who), amount);
            r.Notify(who + " 인연 " + (amount >= 0 ? "+" : "") + amount);
        }

        private static void Join(StoryRunner r, string who)
        {
            Companion mate = r.Library.CompanionOf(who);
            if (mate.IsWith(r.State)) return;
            bool full = r.Library.Party(r.State).Count >= Companion.MaxParty;
            mate.SetWith(r.State, true);
            if (full) mate.Pick(r.State, false);          // 자리가 찼으면 제 고을에서 부를 때를 기다린다
            foreach (LearnedArt art in r.State.HandBooks(mate.BodyIn(r.State))) r.Notify(who + " — 맡아 둔 서책으로 " + art.Art.Name + " 습득");
            r.Welcome(mate);
        }

        private static void Tie(StoryRunner r, string who, KinKind kind)
        {
            Companion mate = r.Library.CompanionOf(who);
            int before = Kinship.StepOf(r.State, who);
            kind = Kinship.Tie(r.State, mate, kind);
            r.Notify(who + " — " + (kind == KinKind.Friend ? "벗으로 맺은 사이" : Kinship.Kinds[(int)kind]) + (before == 0 ? ". " + Kinship.PerkOf(1, mate) : "") + (kind == KinKind.Friend ? "" : ". " + FormationRule.AboutOf(Kinship.TieOf(kind))));
        }

        private static void Rise(StoryRunner r, string who)
        {
            Companion mate = r.Library.CompanionOf(who);
            int step = Kinship.Rise(r.State, mate);
            r.Notify(who + " — " + Kinship.Steps[step] + ". " + Kinship.PerkOf(step, mate));
        }

        private static void Deepen(StoryRunner r, string name, int amount)
        {
            r.State.Deepen((Dantian)Array.IndexOf(Growth.Names, name), amount);
            r.Notify(name + " +" + amount);
        }

        /// <summary>배울 길을 들었다. 무공은 이야기가 아니라 찾아가 익힌 손이 얻는다(2026-12-24 사용자 지시).</summary>
        private static void Hear(StoryRunner r, string lesson)
        {
            r.State.SetMark(StoryLibrary.HeardMark(lesson), 1);
            r.Notify("익힐 것 · " + lesson + " — " + r.Library.SceneOf(lesson).PlaceName);
        }

        private static void Awaken(StoryRunner r, int steps)
        {
            r.State.Awaken(steps);
            r.Notify("깨달음 — 레벨 " + r.State.Level);
        }

        private static void Pay(StoryRunner r, int amount)
        {
            r.State.EarnSilver(amount);
            r.Notify("은전 " + (amount >= 0 ? "+" : "") + amount);
        }

        private static void Ponder(StoryRunner r, int amount)
        {
            r.State.EarnLore(amount);
            r.Notify("심득 " + (amount >= 0 ? "+" : "") + amount);
        }

        private static void PassDays(StoryRunner r, int days)
        {
            r.State.PassDays(days);
            r.Notify(days + "일이 지났다.");
        }

        private static void Heal(StoryRunner r, int amount)
        {
            r.State.Heal(amount);
            r.Notify("내상이 가라앉는다.");
        }

        private static void Hurt(StoryRunner r, int amount)
        {
            r.State.Hurt(amount);
            r.Notify("내상을 입었다.");
        }

        // ─────────────── 검사 ───────────────

        /// <param name="written">이 명령이 남기는 기억을 모은다.</param>
        /// <param name="reached">이 명령이 이어 주는 장면을 모은다.</param>
        public void Check(StoryLibrary library, string[] values, Action<string> report, ISet<string> written, ISet<string> reached)
        {
            int given = values.Length - 1;
            if (given > args.Length || given < args.Length - optional)
            {
                report("'" + name + "' 의 값 수가 틀리다 — " + string.Join(" / ", values));
                return;
            }

            for (int i = 0; i < given; i++)
            {
                string value = values[i + 1];
                void OneOf(string[] known) { if (Array.IndexOf(known, value) < 0) report("모르는 말 — " + value + " (" + string.Join(" · ", known) + ")"); }
                switch (args[i])
                {
                    case Arg.Scene:
                        reached.Add(value);
                        if (!SceneExists(library, value)) report("없는 장면으로 간다 — " + value);
                        break;
                    case Arg.Art:
                        if (StoryLibrary.FindArt(value) == null) report("없는 무공 — " + value);
                        break;
                    case Arg.Foes:
                        foreach (string foe in TextBlock.SplitList(value))
                            if (!library.Foes.ContainsKey(foe)) report("없는 적 — " + foe);
                        break;
                    case Arg.Place:
                        if (!library.Places.ContainsKey(value)) report("없는 장소 — " + value);
                        break;
                    case Arg.Number:
                        if (!int.TryParse(value, out _)) report("수가 아니다 — " + value);
                        break;
                    case Arg.Person:
                        if (!library.People.ContainsKey(value)) report("인물에 없는 사람 — " + value);
                        break;
                    case Arg.Pose:
                        if (!Poses.ContainsKey(value)) report("모르는 자세 — " + value);
                        break;
                    case Arg.Stage:
                        bool built = false;                     // 무대 그림은 화면이 안다. 여기서는 다른 데서도 쓰는 이름인지만 본다
                        foreach (Place place in library.Places.Values) built |= place.Stage == value;
                        foreach (StoryScene each in library.Scenes) built |= each.Stage == value;
                        if (!built) report("다른 장면이 쓰지 않는 무대 — " + value);
                        break;
                    case Arg.Side: OneOf(Sides); break;
                    case Arg.Toward: if (!library.People.ContainsKey(value)) OneOf(Sides); break;
                    case Arg.Seat: OneOf(Seats); break;
                    case Arg.Gesture: OneOf(Gestures); break;
                    case Arg.Table: OneOf(Tables); break;
                    case Arg.Dantian: OneOf(Growth.Names); break;
                    case Arg.Outfit:
                        bool sewn = false;
                        foreach (Protagonist hero in library.Heroes) sewn |= hero.OutfitOf(value) != null;
                        if (!sewn) report("없는 차림 — " + value);
                        break;
                    case Arg.Wild:
                        written.Add(StoryLibrary.TakenMark(value));
                        break;
                    case Arg.Lesson:
                        written.Add(StoryLibrary.HeardMark(value));
                        if (!SceneExists(library, value)) report("없는 가르침 — " + value);
                        break;
                    case Arg.Gear:
                        if (!library.Gears.ContainsKey(value)) report("없는 장비 — " + value);
                        break;
                    case Arg.Goods:
                        written.Add(Goods.MarkOf(value));
                        if (!library.Goods.ContainsKey(value)) report("없는 물건 — " + value);
                        break;
                    case Arg.Water:
                        if (!library.Waters.TryGetValue(value, out FishingWater water)) { report("없는 물 — " + value); break; }
                        foreach (Bite bite in water.Bites) written.Add(Goods.MarkOf(bite.Goods.Name));
                        break;
                    case Arg.Sect:
                        written.Add(Sect.MeritMark(value));
                        written.Add(Sect.GrudgeMark(value));
                        bool known = false;
                        foreach (Sect sect in library.Sects) known |= sect.Name == value;
                        if (!known) report("없는 문파 — " + value);
                        break;
                    case Arg.Companion:
                        written.Add(Companion.JoinedMark(value));
                        written.Add(Companion.BenchMark(value));
                        written.Add(Companion.CountMark);
                        if (library.CompanionOf(value) == null) report("동료가 될 수 없는 사람 — " + value);
                        break;
                    case Arg.Mate:
                        written.Add(Kinship.StepMark(value));
                        if (library.CompanionOf(value) == null) report("동료가 될 수 없는 사람 — " + value);
                        break;
                    case Arg.Kin:
                        OneOf(Kinship.Kinds);
                        if (value == Kinship.Kinds[0]) break;
                        written.Add(value + ":" + values[i]);
                        if (value != Kinship.BelovedMark) break;
                        written.Add(Kinship.BelovedMark);
                        if (library.CompanionOf(values[i])?.HasLove != true) report("정인의 길이 없는 사람 — " + values[i]);
                        break;
                    case Arg.Bond:
                        if (!library.HasBond(value)) report("인연이 없는 사람 — " + value);
                        break;
                    case Arg.Mark:
                        written.Add(value);
                        break;
                    case Arg.Ending:
                        written.Add(StoryRunner.EndingMark(value));
                        break;
                }
            }
        }

        private static bool SceneExists(StoryLibrary library, string scene)
        {
            foreach (StoryScene each in library.Scenes) if (each.Name == scene) return true;
            return false;
        }

        // ─────────────── 표 만들기 ───────────────

        private static StoryCommand Make(string name, Action<StoryRunner, string[]> run, params Arg[] args) => Make(name, run, 0, args);

        private static StoryCommand Make(string name, Action<StoryRunner, string[]> run, int optional, params Arg[] args)
        {
            return new StoryCommand { name = name, run = run, optional = optional, args = args };
        }

        private static Dictionary<string, StoryCommand> Table(params StoryCommand[] commands)
        {
            var table = new Dictionary<string, StoryCommand>();
            foreach (StoryCommand command in commands) table.Add(command.name, command);
            return table;
        }
    }
}
