using System.Collections.Generic;
using Jianghu.Core.Characters;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;
using NUnit.Framework;

namespace Jianghu.Tests.Martial
{
    /// <summary>절대비기 — 이름난 무공이 저마다 다른 규칙 하나를 갖고, 시험을 거쳐야만 손에 들어온다.</summary>
    public class SecretArtTests
    {
        private static LearnedArt Learn(string name, int stage = 5) =>
            new LearnedArt(MartialArtCatalog.ByName(name), AlignmentCurve.SessionsToReach(Alignment.Orthodox, MartialStage.ProficiencyForStage(stage)), Alignment.Orthodox);

        private static CombatResolver.LiveBattle Fight(string secret, int foes = 1, int foeHealth = 0, int crisisEvery = 0, uint seed = 7)
        {
            LearnedArt art = Learn(secret);
            Loadout worn = art.Art.Kind == ArtKind.Internal ? new Loadout(Learn("절정검법"), art, Learn("피신보")) : new Loadout(art, Learn("양화신공"), Learn("피신보"));
            var enemies = new List<LiveFoe>();
            for (int i = 0; i < foes; i++)
            {
                CharacterStats plain = CharacterStats.Starting();
                var body = new CharacterStats(foeHealth > 0 ? foeHealth : plain.MaxHealth, plain.MaxQi, plain.Attack, plain.Defense, plain.Agility);
                enemies.Add(new LiveFoe(new Combatant("적" + i, body, new Loadout(Learn("벌중도법"))), BattleRow.Front, crisisEvery, new[] { Learn("벌중도법") }));
            }
            return new CombatResolver.LiveBattle(new Combatant("나", CharacterStats.Starting(), worn), enemies, new XorShiftRandom(seed));
        }

        private static void Charge(CombatResolver.LiveBattle battle)
        {
            while (!battle.IsOver && battle.Momentum < CombatResolver.LiveBattle.MaxMomentum) battle.Step();
            Assert.IsFalse(battle.IsOver, "기세가 차기 전에 끝난 싸움이다.");
        }

        [Test]
        public void 비기마다_이름과_규칙이_다르고_하나씩_말로_적혀_있다()
        {
            var names = new HashSet<string>();
            var words = new HashSet<string>();
            var schools = new HashSet<string>();
            foreach (MartialArt art in SecretArts.All)
            {
                Assert.IsTrue(names.Add(art.Name), art.Name);
                Assert.IsTrue(words.Add(art.Secret.Words), art.Name + " 의 규칙이 다른 비기와 같다.");
                Assert.IsTrue(schools.Add(art.School), art.School + " 의 비기가 둘이다.");
                Assert.IsNotEmpty(SecretArts.TaleOf(art));
                Assert.AreSame(art, MartialArtCatalog.ByName(art.Name));
                foreach (MartialArt plain in MartialArtCatalog.All) Assert.AreNotEqual(plain.Name, art.Name);
            }
        }

        [Test]
        public void 만천화우는_모두를_치고_겹겹이_중독시킨다()
        {
            CombatResolver.LiveBattle battle = Fight("만천화우", 3, 2000);
            Charge(battle);
            var before = new[] { battle.FoeHealth(0), battle.FoeHealth(1), battle.FoeHealth(2) };
            IReadOnlyList<CombatLogEntry> log = battle.UseFinisher(ArtKind.Attack);
            var struck = new HashSet<string>();
            foreach (CombatLogEntry e in log) if (e.Kind == CombatLogKind.Action) struck.Add(e.TargetName);
            Assert.AreEqual(3, struck.Count, "셋을 다 치지 않았다.");
            for (int i = 0; i < 3; i++) Assert.Less(battle.FoeHealth(i), before[i]);
            string deep = null;
            for (int i = 0; i < 12 && !battle.IsOver && deep == null; i++)
                foreach (CombatLogEntry e in battle.Step())
                    if (e.ArtName != null && e.ArtName.Contains("중독") && deep == null) deep = e.ArtName;
            StringAssert.Contains(CombatResolver.MaxPoisonStacks + "중첩", deep);
        }

        [Test]
        public void 역근경은_한_번만_일으켜_세운다()
        {
            CombatResolver.LiveBattle battle = Fight("역근경", 3, 100000);
            int rose = 0;
            while (!battle.IsOver) foreach (CombatLogEntry e in battle.Step()) if (e.ArtName == "환골탈태") rose++;
            Assert.AreEqual(LiveBattlePhase.Lost, battle.Phase);
            Assert.AreEqual(1, rose);
        }

        [Test]
        public void 천마신공은_기세를_배로_채우고_적을_얼린다()
        {
            int Steps(string inner)
            {
                CombatResolver.LiveBattle battle = Fight(inner, 1, 100000);
                int steps = 0;
                while (!battle.IsOver && battle.Momentum < CombatResolver.LiveBattle.MaxMomentum) { battle.Step(); steps++; }
                return steps;
            }
            Assert.Less(Steps("천마신공"), Steps("역근경"));
            CombatResolver.LiveBattle frozen = Fight("천마신공", 2, 100000);
            Charge(frozen);
            int stunned = 0;
            foreach (CombatLogEntry e in frozen.UseFinisher(ArtKind.Internal)) if (e.Kind == CombatLogKind.Incapacitated) stunned++;
            Assert.AreEqual(2, stunned);
        }

        [Test]
        public void 무영살은_가득_찬_기세로_열고_매화검은_절반을_남긴다()
        {
            Assert.AreEqual(CombatResolver.LiveBattle.MaxMomentum, Fight("무영살").Momentum);
            CombatResolver.LiveBattle plum = Fight("이십사수매화검", 1, 100000);
            Charge(plum);
            plum.UseFinisher(ArtKind.Attack);
            Assert.GreaterOrEqual(plum.Momentum, 50);
        }

        [Test]
        public void 어느_비기로든_절초가_끝까지_돈다()
        {
            foreach (MartialArt art in SecretArts.All)
            {
                CombatResolver.LiveBattle battle = Fight(art.Name, 2, 100000);
                Charge(battle);
                int health = battle.FoeHealth(0) + battle.FoeHealth(1);
                battle.UseFinisher(art.Kind);
                if (art.Kind == ArtKind.Attack) Assert.Less(battle.FoeHealth(0) + battle.FoeHealth(1), health, art.Name);
                for (int i = 0; i < 20 && !battle.IsOver; i++) battle.Step();
            }
        }

        // ─────────────── 배우는 길 ───────────────

        [Test]
        public void 비기는_비전을_익힌_문하생이_시험을_이겨야_얻는다()
        {
            StoryLibrary library = StoryContentTests.Load();
            int trials = 0;
            foreach (Sect sect in library.Sects)
            {
                foreach (SectArt lesson in sect.Arts)
                {
                    if (!lesson.Ultimate) continue;
                    trials++;
                    Alignment side = lesson.Art.Alignment.Value;
                    JourneyState state = Playthrough.Begin(library, side == Alignment.Orthodox ? "정파" : side == Alignment.Demonic ? "마교" : "사파", 7u);
                    state.Join(sect.Name);
                    Assert.AreEqual(LessonBlock.MembersOnly, sect.BlockOf(state, state, lesson), "입문하지 않고 얻는다 — " + lesson.Art.Name);
                    state.SetMark(sect.JoinMark, 1);
                    foreach (string below in Succession.Missing(state, lesson.Art))
                    {
                        Assert.AreEqual(LessonBlock.Ladder, sect.BlockOf(state, state, lesson));
                        LearnedArt art = state.Find(below) ?? state.Learn(MartialArtCatalog.ByName(below));
                        Assert.AreEqual(LessonBlock.Ladder, sect.BlockOf(state, state, lesson), below + " 을 배우기만 하고 비기가 열린다.");
                        while (!state.IsAtPeak(art)) { state.EarnLore(99); state.Train(art); }
                    }
                    Assert.AreEqual(LessonBlock.Merit, sect.BlockOf(state, state, lesson));
                    state.SetMark(Sect.MeritMark(sect.Name), sect.NeedOf(state, state, lesson));
                    Assert.AreEqual(LessonBlock.Trial, sect.BlockOf(state, state, lesson));
                    Assert.IsNotNull(library.SceneOf(sect.TrialScene), sect.Name);
                    state.Learn(lesson.Art);
                    Assert.AreEqual(LessonBlock.Known, sect.BlockOf(state, state, lesson));
                    JourneyState back = JourneySave.Read(JourneySave.Write(state), StoryLibrary.FindArt, library.Gears, a => library.HeroOf(a).Growth);
                    Assert.IsNotNull(back.Find(lesson.Art.Name)?.Art.Secret, "저장했다 되살리면 규칙이 사라진다.");
                }
            }
            Assert.AreEqual(5, trials);
        }

        /// <summary>다섯은 연무장의 시험으로 얻고, 열넷은 임자가 동료가 되어 함께 걷는다. 누구의 이야기에서든 만날 수 있다.</summary>
        [Test]
        public void 열아홉_비기마다_얻는_길이_하나씩_있다()
        {
            StoryLibrary library = StoryContentTests.Load();
            string script = StoryContentTests.TextOf("ch54.txt");
            int trials = 0, owners = 0;
            foreach (MartialArt art in SecretArts.All)
            {
                bool trial = false;
                foreach (Sect sect in library.Sects) foreach (SectArt lesson in sect.Arts) trial |= lesson.Art == art;
                if (trial)
                {
                    trials++;
                    StringAssert.Contains("> 무공 " + art.Name + " / 1", script);
                    continue;
                }
                owners++;
                StoryScene door = null;
                foreach (StoryScene scene in library.Scenes)
                    foreach (string mark in scene.Condition.MarksRead) if (door == null && mark == art.Name + "_이음") door = scene;      // 맨 앞의 것이 겨루는 자리다. 뒤에는 그 비기를 이은 젊은 쪽의 만남이 온다(ch56)
                Assert.IsNotNull(door, art.Name);
                foreach (string side in new[] { "정파", "사파", "마교" })
                {
                    JourneyState state = Playthrough.Begin(library, side, 7u);
                    state.PassDays(40);
                    Assert.IsTrue(door.Condition.IsMet(state), art.Name + " · " + side);
                    int with = 0;
                    foreach (Companion who in library.Companions) if (MateUltimate.Of(who) == art) { with++; Assert.IsNull(who.BodyIn(state).Find(art.Name), who.Name + " 이 처음부터 비기를 안다"); }
                    Assert.AreEqual(1, with, art.Name + " 를 이을 동료");
                }
            }
            Assert.AreEqual(5, trials);
            Assert.AreEqual(14, owners);
        }

        [Test]
        public void 제_문파의_무공만_배운다()
        {
            StoryLibrary library = StoryContentTests.Load();
            foreach (string side in new[] { "정파", "사파", "마교" })
            {
                JourneyState state = Playthrough.Begin(library, side, 7u);
                foreach (MartialArt art in MartialArtCatalog.All)
                    Assert.AreEqual(art.IsWandererArt || state.BelongsTo(art.School), Affinity.CanLearn(state, art), side + " · " + art.Name);
                foreach (Sect sect in library.Sects)
                {
                    state.SetMark(Sect.MeritMark(sect.Name), 999);
                    foreach (SectArt lesson in sect.Arts)
                        if (state.Find(lesson.Art.Name) == null) Assert.AreEqual(!state.BelongsTo(sect.Name), sect.BlockOf(state, state, lesson) == LessonBlock.Path, side + " · " + lesson.Art.Name);
                }
            }
        }

        /// <summary>둘째 장을 마치고 그 문파의 무공을 다섯 성쯤 닦은 사람에게 시험은 이길 만하고, 질 수도 있다.</summary>
        [Test]
        public void 비기의_시험은_해볼_만하고_쉽지_않다(
            [Values("정파 스물네 번째 꽃잎 존풍쾌절", "정파 노승이 넘어뜨리다 성뇌후격", "사파 세 번째 등잔 절해망혼", "사파 뒤집힐 듯한 배 환혈참",
                "마교 내 얼굴을 한 것 마한중참", "정파 하늘 가득 꽃비 존풍쾌절", "정파 끝이 없는 검 존풍쾌절",
                "정파 원 하나를 그리다 존풍쾌절", "정파 젖은 장작의 불 존풍쾌절", "정파 해 대신 선 사람 존풍쾌절", "정파 여섯 번째 문 존풍쾌절", "정파 삼백한 권째 존풍쾌절",
                "사파 하늘과 땅을 걸다 환혈참", "사파 백두 마리째 새 환혈참", "사파 검은 범의 칼 환혈참", "사파 맑은 날의 비 환혈참",
                "마교 스물세 해 된 손 마한중참", "마교 죽은 왕의 손톱 마한중참", "마교 흰 천의 붉은 점 마한중참")] string trial)
        {
            StoryLibrary library = StoryContentTests.Load();
            int head = trial.IndexOf(' '), tail = trial.LastIndexOf(' ');
            string background = trial.Substring(0, head), scene = trial.Substring(head + 1, tail - head - 1), secret = trial.Substring(tail + 1);
            int won = 0, all = 0, levels = 0;
            Playthrough[] runs = Playthrough.Many(library, 40, 0.6, background, Playthrough.Seasoned(background));
            for (int seed = 1; seed <= 40; seed++)
            {
                JourneyState state = runs[seed - 1].State;
                state.Heal(100);
                state.Refresh(100);
                levels += state.Level;
                if (state.Find(secret) == null) state.Learn(MartialArtCatalog.ByName(secret));
                LearnedArt art = state.Find(secret);
                state.EarnLore(400);
                while (art.Stage < 5 && state.CanTrain(art)) state.Train(art);
                if (state.CanWield(art.Art)) state.Equip(art);
                var runner = new StoryRunner(library, state, library.SceneOf(scene));
                while (runner.Beat != StoryBeat.Battle) runner.Next();
                Playthrough.Fight(runner.Battle, new XorShiftRandom((uint)seed * 31u + 7u), 0.6);
                all++;
                if (runner.Battle.Phase == LiveBattlePhase.Won) won++;
            }
            TestContext.WriteLine(trial + " — " + won * 100 / all + "% · 레벨 " + levels / all);
            Assert.That(won * 100 / all, Is.InRange(20, 90));
        }
    }
}
