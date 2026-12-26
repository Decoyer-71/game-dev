using System;
using System.Collections.Generic;
using Jianghu.Core.Characters;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;
using NUnit.Framework;

namespace Jianghu.Tests.Journey
{
    /// <summary>함께 걷는 사람들 — 합류 · 이탈 · 함께 싸우기.</summary>
    public class CompanionTests
    {
        private static LearnedArt Art(string name, int stage = 3) =>
            new LearnedArt(MartialArtCatalog.ByName(name), AlignmentCurve.SessionsToReach(Alignment.Orthodox, MartialStage.ProficiencyForStage(stage)), Alignment.Orthodox);

        private static Combatant Man(string name, params string[] arts)
        {
            var worn = new List<LearnedArt>();
            foreach (string art in arts) worn.Add(Art(art));
            return new Combatant(name, CharacterStats.Starting(), new Loadout(worn.ToArray()));
        }

        private static CombatResolver.LiveBattle Start(uint seed, int crisisEvery, CrisisAnswer knack = CrisisAnswer.Block, LearnedArt signature = null)
        {
            var foes = new List<LiveFoe>();
            for (int i = 0; i < 3; i++) foes.Add(new LiveFoe(Man("적" + i, "벌중도법"), BattleRow.Front, crisisEvery, new[] { Art("벌중도법") }));
            var allies = new[] { new LiveAlly(Man("벗1", "절정검법"), null, BattleRow.Front, knack, signature), new LiveAlly(Man("벗2", "자쾌창법"), null, BattleRow.Front, knack, signature) };
            return new CombatResolver.LiveBattle(Man("나", "절정검법", "양화신공", "피신보"), foes, new XorShiftRandom(seed), 0, null, allies);
        }

        [Test]
        public void 동료도_제_차례에_움직이고_차례표에_보인다()
        {
            CombatResolver.LiveBattle battle = Start(3, 0);
            battle.Step();
            CollectionAssert.IsSubsetOf(new[] { -3, -2, -1 }, battle.Upcoming(12));
            var moved = new HashSet<string>();
            for (int i = 0; i < 12 && !battle.IsOver; i++) foreach (CombatLogEntry entry in battle.Step()) moved.Add(entry.ActorName);
            CollectionAssert.IsSubsetOf(new[] { "벗1", "벗2" }, moved);
        }

        /// <summary>이 살초는 비켜야 하는 무거운 초식이다.</summary>
        [Test]
        public void 동료를_노린_살초는_대신_받거나_맡긴다()
        {
            bool stood = false, trusted = false;
            for (uint seed = 1; seed < 40 && !(stood && trusted); seed++)
            {
                CombatResolver.LiveBattle battle = Start(seed, 2, CrisisAnswer.Dodge);
                while (battle.Phase == LiveBattlePhase.Fighting) battle.Step();
                if (battle.Phase != LiveBattlePhase.Crisis || battle.CrisisAllyIndex < 0) continue;
                int marked = battle.CrisisAllyIndex, before = battle.AllyHealth(marked), mine = battle.HeroHealth;
                if (!stood)
                {
                    stood = true;
                    battle.Answer(CrisisAnswer.Block);
                    Assert.AreEqual(before, battle.AllyHealth(marked), "내가 대신 받았는데 동료가 다쳤다");
                    Assert.Less(battle.HeroHealth, mine);
                    continue;
                }
                trusted = true;
                Assert.AreEqual(CrisisGrade.Good, battle.GradeOfAlly());
                battle.Entrust();
                Assert.AreEqual(before, battle.AllyHealth(marked));
                Assert.AreEqual(mine, battle.HeroHealth);
            }
            Assert.IsTrue(stood && trusted);
        }

        /// <summary>이 살초는 비켜야 하는 무거운 초식이라 막으면 부러진다.</summary>
        [Test]
        public void 노려진_동료에게_답을_일러_준다()
        {
            for (uint seed = 1; seed < 40; seed++)
            {
                CombatResolver.LiveBattle battle = Start(seed, 2, CrisisAnswer.Clash);
                while (battle.Phase == LiveBattlePhase.Fighting) battle.Step();
                if (battle.Phase != LiveBattlePhase.Crisis || battle.CrisisAllyIndex < 0) continue;
                int marked = battle.CrisisAllyIndex, mine = battle.HeroHealth;
                Assert.AreEqual(CrisisGrade.Bad, battle.GradeOfAlly(CrisisAnswer.Block));
                Assert.IsFalse(battle.AllyKnows(marked, CrisisAnswer.Dodge));
                Assert.AreEqual(CrisisGrade.Fair, battle.GradeOfAlly(CrisisAnswer.Dodge), "경공이 없는데 온전히 비켰다");
                Assert.AreEqual(CrisisGrade.Fair, battle.GradeOfAlly(CrisisAnswer.Clash));
                IReadOnlyList<CombatLogEntry> log = battle.Entrust(CrisisAnswer.Clash);
                Assert.AreEqual(mine, battle.HeroHealth, "동료가 받았는데 내가 다쳤다");
                Assert.IsTrue(battle.AllyHealth(marked) <= 0 || log[log.Count - 1].Note.StartsWith("[반격]"), "맞받아친 기록이 없다");
                return;
            }
            Assert.Fail("동료를 노린 살초가 한 번도 없었다");
        }

        [Test]
        public void 동료는_제_기세가_차면_제_절초를_쓴다()
        {
            for (uint seed = 1; seed < 60; seed++)
            {
                CombatResolver.LiveBattle battle = Start(seed, 0);
                while (!battle.IsOver && !battle.CanUseAllyFinisher(0)) battle.Step();
                if (battle.IsOver) continue;
                int mine = battle.Momentum, other = battle.AllySpirit(1);
                IReadOnlyList<CombatLogEntry> log = battle.UseAllyFinisher(0);
                Assert.AreEqual("벗1", log[0].ActorName);
                Assert.IsTrue(log[0].Note.StartsWith("[절초]") && log[0].Damage > 0);
                Assert.AreEqual(0, battle.AllySpirit(0));
                Assert.AreEqual(mine, battle.Momentum, "동료의 절초가 내 기세를 썼다");
                Assert.AreEqual(other, battle.AllySpirit(1));
                Assert.IsFalse(battle.CanUseAllyFinisher(0));
                Assert.Throws<InvalidOperationException>(() => battle.UseAllyFinisher(0));
                Assert.IsTrue(battle.AllyFinisherSpent(0));
                while (!battle.IsOver) { battle.Step(); Assert.AreEqual(0, battle.AllySpirit(0), "한 싸움에 한 번이다"); }
                return;
            }
            Assert.Fail("동료의 기세가 한 번도 차지 않았다");
        }

        [Test]
        public void 약손의_절초는_모두를_돌본다()
        {
            for (uint seed = 1; seed < 60; seed++)
            {
                var foes = new[] { new LiveFoe(Man("적0", "벌중도법")), new LiveFoe(Man("적1", "벌중도법")) };
                var allies = new[] { new LiveAlly(Man("의원", "절정검법", "양화신공"), role: FormationRole.Mender) };
                var battle = new CombatResolver.LiveBattle(Man("나", "절정검법"), foes, new XorShiftRandom(seed), 0, null, allies);
                while (!battle.IsOver && !battle.CanUseAllyFinisher(0)) battle.Step();
                if (battle.IsOver || battle.HeroHealth >= battle.Hero.Stats.MaxHealth) continue;
                Assert.AreEqual(ArtKind.Internal, battle.AllyFinisherKind(0));
                bool hurt = battle.HeroHealth * 100 / battle.Hero.Stats.MaxHealth < 60 || battle.AllyHealth(0) * 100 / battle.AllyAt(0).Fighter.Stats.MaxHealth < 60;
                Assert.AreEqual(hurt ? 0 : -1, battle.EagerAlly(), "돌볼 사람이 없으면 아껴 둔다");
                int before = battle.HeroHealth, foe = battle.FoeHealth(0) + battle.FoeHealth(1);
                battle.UseAllyFinisher(0);
                Assert.Greater(battle.HeroHealth, before);
                Assert.AreEqual(foe, battle.FoeHealth(0) + battle.FoeHealth(1));
                return;
            }
            Assert.Fail("의원의 기세가 한 번도 차지 않았다");
        }

        [Test]
        public void 나를_노린_살초는_맡길_수_없다()
        {
            for (uint seed = 1; seed < 40; seed++)
            {
                CombatResolver.LiveBattle battle = Start(seed, 2);
                while (battle.Phase == LiveBattlePhase.Fighting) battle.Step();
                if (battle.Phase != LiveBattlePhase.Crisis || battle.CrisisAllyIndex >= 0) continue;
                Assert.Throws<InvalidOperationException>(() => battle.Entrust());
                return;
            }
            Assert.Fail("나를 노린 살초가 한 번도 없었다");
        }

        [Test]
        public void 합공은_둘이_한_번씩_치고_기세를_비운다()
        {
            CombatResolver.LiveBattle battle = Start(5, 0, signature: Art("존풍쾌절"));
            while (!battle.IsOver && !battle.CanUseUnison(0)) battle.Step();
            Assert.IsTrue(battle.CanUseUnison(0));
            IReadOnlyList<CombatLogEntry> log = battle.UseUnison(0);
            Assert.AreEqual("나", log[0].ActorName);
            Assert.IsTrue(log[log.Count - 1].ActorName == "벗1" && log[log.Count - 1].ArtName == "존풍쾌절" || battle.Phase == LiveBattlePhase.Won);
            Assert.AreEqual(0, battle.Momentum);
            Assert.IsFalse(battle.CanUseUnison(0));
        }

        [Test]
        public void 동료가_쓰러져도_싸움은_이어지고_내가_쓰러지면_진다()
        {
            bool fallen = false, lost = false;
            for (uint seed = 1; seed < 200 && !(fallen && lost); seed++)
            {
                CombatResolver.LiveBattle battle = Start(seed, 0);
                while (!battle.IsOver)
                {
                    battle.Step();
                    if (battle.Phase == LiveBattlePhase.Fighting && battle.AllyHealth(0) <= 0) { fallen = true; Assert.IsFalse(battle.CanUseUnison(0)); }
                    if (battle.HeroHealth <= 0) Assert.AreEqual(LiveBattlePhase.Lost, battle.Phase);
                }
                lost |= battle.HeroHealth <= 0 && battle.AllyHealth(0) + battle.AllyHealth(1) > 0;
            }
            Assert.IsTrue(fallen && lost);
        }

        // ─────────────── 합류와 이탈 ───────────────

        private static JourneyState Friends(StoryLibrary library, params string[] names)
        {
            JourneyState state = Playthrough.Begin(library, "정파", 5u);
            foreach (string name in names)
            {
                state.SetMark(Bond.MarkOf(name), 12);
                library.CompanionOf(name).SetWith(state, true);
            }
            return state;
        }

        [Test]
        public void 한_싸움에는_둘까지_나서고_쉬던_사람을_부르면_한_사람이_비켜_준다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Friends(library, "하연", "한 사공", "원정");
            Assert.AreEqual(3, state.MarkOf(Companion.CountMark));
            Assert.AreEqual(2, library.Party(state).Count);
            Companion third = library.CompanionOf("원정");
            Assert.IsFalse(library.Party(state).Contains(third));
            library.TogglePick(state, third);
            Assert.AreEqual(2, library.Party(state).Count);
            Assert.IsTrue(library.Party(state).Contains(third));
            library.TogglePick(state, third);
            Assert.AreEqual(1, library.Party(state).Count);
        }

        [Test]
        public void 함께_걷는_사람은_어느_고을에나_있고_떠나면_제자리로_돌아간다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Friends(library, "하연");
            state.Place = "낙양";
            Assert.IsTrue(library.FolkAt(state).Exists(p => p.BondName == "하연"));
            state.SetMark("원한:화산파", 1);
            List<(Companion who, string word)> left = library.PartWays(state);
            Assert.AreEqual(1, left.Count);
            Assert.IsNotEmpty(left[0].word);
            Assert.AreEqual(0, state.MarkOf(Companion.CountMark));
            Assert.IsFalse(library.FolkAt(state).Exists(p => p.BondName == "하연"));
        }

        [Test]
        public void 지기가_되어야_합공에_절초를_싣는다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Friends(library, "하연");
            Companion who = library.CompanionOf("하연");
            Assert.IsNotNull(who.ToAlly(state).Signature);
            state.SetMark(Bond.MarkOf("하연"), 7);
            Assert.IsNull(who.ToAlly(state).Signature);
        }

        [Test]
        public void 동료는_나와_같은_규칙으로_저_혼자_자란다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Friends(library, "하연");
            Companion who = library.CompanionOf("하연");
            JourneyState body = who.BodyIn(state);
            Assert.AreEqual(state.Level, body.Level);
            int health = body.WholeStats.MaxHealth, stage = body.EquippedIn(ArtKind.Attack).Stage, mine = state.Lore, day = state.Day;
            body.EarnExp(4000);
            Assert.Greater(body.Level, state.Level);
            Assert.Greater(body.WholeStats.MaxHealth, health);
            body.EarnLore(200);
            Assert.Greater(body.TrainEvenly(), 0);
            Assert.Greater(body.EquippedIn(ArtKind.Attack).Stage, stage);
            Assert.AreEqual(mine, state.Lore, "동료의 수련에 내 심득이 들었다.");
            Assert.AreEqual(day, state.Day);
            Assert.AreEqual(body.EquippedIn(ArtKind.Attack).Stage, who.ToAlly(state).Fighter.Loadout.Attack.Stage);
        }

        [Test]
        public void 동료의_성장은_저장했다_되살려도_같다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Friends(library, "하연", "당유화");
            foreach (string name in new[] { "하연", "당유화" })
            {
                JourneyState body = library.CompanionOf(name).BodyIn(state);
                body.EarnExp(900); body.EarnLore(77); body.TrainEvenly();
            }
            string text = JourneySave.Write(state);
            JourneyState back = library.Restore(text);
            Assert.AreEqual(text, JourneySave.Write(back));
            foreach (string name in new[] { "하연", "당유화" })
            {
                JourneyState before = library.CompanionOf(name).BodyIn(state), after = library.CompanionOf(name).BodyIn(back);
                Assert.AreEqual(before.Level, after.Level);
                Assert.AreEqual(before.Lore, after.Lore);
                Assert.AreEqual(before.WholeStats.Attack, after.WholeStats.Attack);
                Assert.AreEqual(before.Tactics.Count, after.Tactics.Count);
                Assert.AreEqual(before.EquippedIn(ArtKind.Attack).Stage, after.EquippedIn(ArtKind.Attack).Stage);
            }
        }

        [Test]
        public void 동료는_제_문파의_연무장에서_배우고_깊이_닦으면_비기를_물려받는다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Playthrough.Begin(library, "마교", 5u);
            JourneyState body = library.CompanionOf("하연").BodyIn(state);
            Sect hwasan = null;
            foreach (Sect sect in library.Sects) if (sect.Name == "화산파") hwasan = sect;
            state.SetMark(Sect.MeritMark("화산파"), 999);
            body.EarnLore(999);
            foreach (SectArt lesson in hwasan.Arts)
            {
                if (lesson.Ultimate) continue;
                Assert.AreEqual(LessonBlock.Path, hwasan.BlockOf(state, state, lesson));
                LessonBlock block = hwasan.BlockOf(state, body, lesson);
                if (block == LessonBlock.Known) continue;
                if (Succession.Missing(body, lesson.Art).Count > 0) Assert.AreEqual(LessonBlock.Ladder, block, lesson.Art.Name);
                foreach (string below in Succession.Missing(body, lesson.Art)) Master(body, body.Find(below));
                block = hwasan.BlockOf(state, body, lesson);
                Assert.AreEqual(LessonBlock.None, block, lesson.Art.Name);
                hwasan.Teach(state, body, lesson);
            }
            SectArt secret = null;
            foreach (SectArt lesson in hwasan.Arts) if (lesson.Ultimate) secret = lesson;
            Assert.AreEqual(LessonBlock.Ladder, hwasan.BlockOf(state, body, secret));
            foreach (string below in Succession.Missing(body, secret.Art)) Master(body, body.Find(below));
            Assert.AreEqual(LessonBlock.None, hwasan.BlockOf(state, body, secret));
            hwasan.Teach(state, body, secret);
            Assert.IsNotNull(body.Find(secret.Art.Name));
        }

        /// <summary>제 끝까지 닦는다.</summary>
        private static void Master(JourneyState body, LearnedArt art)
        {
            while (!body.IsAtPeak(art)) { body.EarnLore(99); body.Train(art); }
            body.EarnLore(999);
        }

        [Test]
        public void 연무장이_먼_문파의_동료는_사문_무공을_되살린다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Playthrough.Begin(library, "정파", 5u);
            Companion hall = library.CompanionOf("하연");
            Assert.IsEmpty(Heritage.Of(library, hall, hall.BodyIn(state)), "화산파의 무공은 화산에 가서 배운다.");
            Companion who = library.CompanionOf("당유화");
            JourneyState body = who.BodyIn(state);
            List<MartialArt> left = Heritage.Of(library, who, body);
            Assert.IsNotEmpty(left);
            body.EarnLore(999);
            MartialArt shut = left.Find(a => !Succession.IsOpen(body, a));
            Assert.IsNotNull(shut, "당문의 윗무공이 처음부터 다 열려 있다.");
            Assert.IsFalse(Heritage.CanRecover(body, shut), "서열을 건너뛰고 되살린다: " + shut.Name);
            foreach (string below in Succession.Missing(body, shut)) Master(body, body.Find(below) ?? body.Learn(MartialArtCatalog.ByName(below)));
            body.EarnLore(-body.Lore);
            Assert.IsFalse(Heritage.CanRecover(body, shut));
            body.EarnLore(Heritage.Lore);
            Heritage.Recover(body, shut);
            Assert.AreEqual(0, body.Lore);
            Assert.IsFalse(Heritage.Of(library, who, body).Contains(shut));
        }

        [Test]
        public void 건넨_장비는_떠날_때_돌아오고_제_병기는_가지고_간다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Friends(library, "하연");
            Companion who = library.CompanionOf("하연");
            JourneyState body = who.BodyIn(state);
            Gear hat = null;
            foreach (Gear gear in library.Gears.Values) if (gear.Slot == GearSlot.Hat && !gear.Keepsake) { hat = gear; break; }
            state.Take(hat);
            GearItem item = null;
            foreach (GearItem each in state.Items) if (each.Origin == hat) item = each;
            int before = state.Items.Count;
            state.HandOver(item, body);
            Assert.AreEqual(before - 1, state.Items.Count);
            body.Wear(item);
            who.SetWith(state, false);
            Assert.AreEqual(before, state.Items.Count);
            foreach (GearItem each in state.Items) Assert.IsFalse(who.Owns(each) && each.Origin.Name == "화산 매화검");
        }

        /// <summary>이야기에서 이미 곁에 있던 사람들. 청해서가 아니라 제 주인공의 이야기가 들인다.</summary>
        private static readonly string[] StoryMates = { "서리", "곰치", "여울" };

        [Test]
        public void 이야기의_사람은_제_대목에서_동료가_된다()
        {
            StoryLibrary library = StoryContentTests.Load();
            foreach ((string side, string scene, string who) in new[] { ("마교", "문 앞의 그림자", "서리"), ("사파", "배를 띄우다, 낙양으로", "곰치"), ("사파", "유령이 나오는 부두", "여울") })
            {
                Companion mate = library.CompanionOf(who);
                JourneyState state = Playthrough.Begin(library, side, 5u);
                Assert.IsFalse(mate.IsWith(state), who + " 이 이야기보다 먼저 와 있다");
                Playthrough.For(state).Tell(library, library.SceneOf(scene), new XorShiftRandom(3));
                Assert.IsTrue(mate.IsWith(state), who);
                Assert.Greater(Bond.Points(state, who), 3, who);
            }
        }

        [Test]
        public void 여울을_벤_이야기에서는_여울이_따라오지_않는다()
        {
            StoryLibrary library = StoryContentTests.Load();
            Companion mate = library.CompanionOf("여울");
            int slain = 0;
            Playthrough[] runs = Playthrough.Many(library, 60, 0.6, "사파", "사파2_끝");
            for (int seed = 1; seed <= 60; seed++)
            {
                JourneyState state = runs[seed - 1].State;
                if (state.MarkOf("여울_죽음") == 0) continue;
                slain++;
                Assert.IsFalse(mate.IsWith(state), "씨앗 " + seed);
                Assert.IsFalse(library.OpenScenes(state).Exists(s => s.Name == "갈 데를 안 정한 사람"));
            }
            Assert.Greater(slain, 0);
        }

        /// <summary>동료가 되기 전에 그 대목을 지나온 저장도 다시 만나 들일 수 있다.</summary>
        [Test]
        public void 지난_저장에서도_이야기의_사람을_들일_수_있다()
        {
            StoryLibrary library = StoryContentTests.Load();
            foreach ((string side, string place, string scene, string who, string[] past) in new[]
            {
                ("마교", "낙양", "그림자의 자리", "서리", new[] { "신교_하산" }),
                ("사파", "낙수나루", "배 앞에 선 곰치", "곰치", new[] { "사파1_끝", "곰치_살림" }),
                ("사파", "낙수나루", "갈 데를 안 정한 사람", "여울", new[] { "여울_도움", "장쇠_끝" }),
            })
            {
                JourneyState state = Playthrough.Begin(library, side, 5u);
                state.Place = place;
                Assert.IsFalse(library.OpenScenes(state).Exists(s => s.Name == scene), scene);
                foreach (string mark in past) state.SetMark(mark, 1);
                Assert.IsTrue(library.OpenScenes(state).Exists(s => s.Name == scene), scene);
                Playthrough.For(state).Tell(library, library.SceneOf(scene), new XorShiftRandom(3));
                Assert.IsTrue(library.CompanionOf(who).IsWith(state), who);
                Assert.IsFalse(library.OpenScenes(state).Exists(s => s.Name == scene), scene);
            }
        }

        [Test]
        public void 옛_저장의_동료는_같은_비기를_이은_사람으로_옮겨지고_어른과의_인연은_남는다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Friends(library, "하연", "당유화", "석태중");
            Companion heir = library.CompanionOf("당유화"), keeper = library.CompanionOf("석태중");
            heir.BodyIn(state).EarnLore(77);
            keeper.BodyIn(state);
            state.SetMark("대기:석태중", 1);
            Formations.Place(state, heir, BattleRow.Front);
            string old = JourneySave.Write(state).Replace("당유화", "당 할멈").Replace("석태중", "봉화지기");
            StringAssert.Contains("동료\t당 할멈\t무인\t당 할멈\t", old);

            JourneyState back = library.Restore(old);
            Assert.IsTrue(heir.IsWith(back));
            Assert.IsTrue(keeper.IsWith(back));
            Assert.IsFalse(keeper.IsPicked(back), "쉬던 사람은 그대로 쉰다");
            Assert.AreEqual(BattleRow.Front, Formations.RowOf(back, heir));
            Assert.AreEqual(77, heir.BodyIn(back).Lore);
            Assert.AreEqual("당유화", heir.BodyIn(back).HeroName);
            Assert.AreEqual(state.MarkOf(Companion.CountMark), back.MarkOf(Companion.CountMark));
            Assert.AreEqual(Bond.Points(state, "당유화"), Bond.Points(back, "당유화"));
            Assert.AreEqual(Bond.Points(state, "당유화"), Bond.Points(back, "당 할멈"), "어른과의 인연이 사라졌다");
            Assert.AreEqual(0, back.MarkOf(Companion.JoinedMark("당 할멈")));
            back.Place = "위수 길";
            Assert.IsTrue(library.FolkAt(back).Exists(f => f.BondName == "석태중"), "쉬는 동료가 제자리에 없다");
            string written = JourneySave.Write(back);
            Assert.AreEqual(written, JourneySave.Write(library.Restore(written)));
        }

        /// <summary>지기가 되어 말을 걸면 저마다 따라나서는 자리가 열리고, 끝까지 들으면 곁에 선다. 벗이거나 레벨이 모자라면 아직 열리지 않는다.</summary>
        [Test]
        public void 지기가_되면_길이_있는_사람은_따라나서고_없는_사람은_벗으로_남는다([Values("정파", "사파", "마교", "제천성")] string side)
        {
            StoryLibrary library = StoryContentTests.Load();
            foreach (Companion who in library.Companions)
            {
                if (Array.IndexOf(StoryMates, who.Name) >= 0) continue;
                JourneyState state = Playthrough.Begin(library, side, 5u);
                state.PassDays(30);
                foreach (Dantian each in new[] { Dantian.Upper, Dantian.Middle, Dantian.Lower }) state.Deepen(each, 300);      // 셋은 비무에서 이겨야 따라나선다
                while (state.Level < who.RecruitHero) state.EarnExp(state.ExpNeeded);
                state.SetMark(Bond.MarkOf(who.Name), 11);
                foreach (string told in new[] { "둘째수_전함", "노_전함", "부목_전함", "열아홉_이음", "적심_이음" }) state.SetMark(told, 1);
                foreach (MartialArt art in SecretArts.All) state.SetMark(art.Name + "_이음", 1);
                state.SetMark(who.Name + "_이음", 1);
                StoryScene asking = null;
                foreach (StoryScene scene in library.Scenes) if (scene.Name == who.Name + " · 함께 걷기" || scene.Name == who.Name + "의 시험") asking = scene;
                Assert.IsFalse(who.IsRipe(state));
                Assert.IsFalse(asking.Condition.IsMet(state), who.Name + " 이 벗일 때부터 따라나선다");
                CompanionWay way = library.WayOf(who, state);
                state.SetMark(Bond.MarkOf(who.Name), 12);
                if (way == null)
                {
                    Assert.IsFalse(who.IsRipe(state));
                    Assert.IsFalse(asking.Condition.IsMet(state), side + " · " + who.Name + " 은 길이 없는데 따라나선다");
                    Tell(library, state, who);
                    Assert.IsFalse(who.IsWith(state), side + " · " + who.Name);
                    Assert.AreEqual(1, state.MarkOf(who.Name.Replace(" ", "") + "_벗"), side + " · " + who.Name + " 이 까닭을 말하지 않는다");
                    continue;
                }
                if (way.Kind == WayKind.Story)
                {
                    Assert.IsFalse(who.IsRipe(state));
                    Assert.IsFalse(asking.Condition.IsMet(state), side + " · " + who.Name + " 이 사연도 없이 따라나선다");
                    Tell(library, state, who);
                    Assert.IsFalse(who.IsWith(state));
                    Assert.AreEqual(1, state.MarkOf(CompanionWay.StoryMark(who.Name)), side + " · " + who.Name + " 의 사연이 열리지 않는다");
                }
                Assert.IsTrue(who.IsRipe(state));
                Assert.IsTrue(asking.Condition.IsMet(state), who.Name + " 의 영입 줄과 장면의 조건이 다르다");
                JourneyState novice = Playthrough.Begin(library, side, 5u);
                foreach (string mark in new[] { Bond.MarkOf(who.Name), "둘째수_전함", "노_전함", "부목_전함" }) novice.SetMark(mark, 12);
                Assert.IsFalse(who.IsRipe(novice));
                Assert.IsFalse(asking.Condition.IsMet(novice), who.Name + " 이 1장 처음부터 따라나선다");
                Tell(library, state, who);
                Assert.IsTrue(who.IsWith(state), side + " · " + who.Name);
            }
        }

        /// <summary>그 사람이 서 있는 자리를 돌며 꺼내는 말을 모두 듣는다. 따라나설 때까지.</summary>
        private static void Tell(StoryLibrary library, JourneyState state, Companion who)
        {
            foreach (Passerby each in library.Folk)
            {
                if (library.CompanionOf(each) != who || who.IsWith(state)) continue;
                state.Place = each.PlaceName;
                if (!library.FolkAt(state).Contains(each)) continue;
                foreach (StoryScene topic in library.TopicsOf(each, state))
                    for (uint seed = 1; seed <= 12 && !who.IsWith(state); seed++) Playthrough.For(state).Tell(library, topic, new Jianghu.Core.Rng.XorShiftRandom(seed));
            }
        }

        /// <summary>누구도 모두를 얻지는 못한다. 대신 저마다 고를 만큼은 있고, 모든 동료와 세트는 적어도 한 주인공이 얻는다.</summary>
        [Test]
        public void 주인공마다_데려갈_수_있는_사람이_다르다()
        {
            StoryLibrary library = StoryContentTests.Load();
            var asked = new List<Companion>();
            foreach (Companion who in library.Companions) if (!who.ByStory) asked.Add(who);
            var taken = new HashSet<string>();
            var traits = new HashSet<string>();
            foreach (Protagonist hero in library.Heroes)
            {
                JourneyState state = Playthrough.Begin(library, hero.Background, 5u);
                int all = 0, early = 0;
                foreach (Companion who in asked)
                {
                    CompanionWay way = library.WayOf(who, state);
                    if (way == null) continue;
                    all++; taken.Add(who.Name);
                    if (who.RecruitHero <= 14) early++;
                    Assert.IsTrue(traits.Add(way.Trait.Name), way.Trait.Name + " 이 겹친다");
                    if (way.Kind == WayKind.School) Assert.IsTrue(new List<string>(hero.Schools).Contains(who.School), hero.Name + " · " + who.Name + " 은 동문이 아니다");
                }
                TestContext.WriteLine(hero.Name + " " + all + "명 · 레벨 14 까지 " + early);
                Assert.That(all, Is.InRange(9, asked.Count - 3), hero.Name);
                Assert.GreaterOrEqual(early, 2, hero.Name + " 은 셋이 나서는 첫 싸움 전에 둘을 못 얻는다");
            }
            foreach (Companion who in asked) Assert.IsTrue(taken.Contains(who.Name), who.Name + " 은 아무도 데려가지 못한다");
        }

        /// <summary>같은 사람도 누구를 따라나섰는가에 따라 특성이 다르고, 그 특성은 개화 전부터 몸에 실린다.</summary>
        [Test]
        public void 따라나선_길의_특성이_몸에_실린다()
        {
            StoryLibrary library = StoryContentTests.Load();
            foreach (CompanionWay way in library.Ways)
            {
                JourneyState state = Playthrough.Begin(library, way.Background, 5u);
                Companion who = library.CompanionOf(way.Mate);
                JourneyState body = who.BodyIn(state);
                Assert.AreEqual(way.Trait.Name, body.Growth.Traits[body.Growth.Traits.Count - 1].Name);
                Assert.IsTrue(new List<Trait>(body.Traits).Exists(t => t.Name == way.Trait.Name));
                Assert.IsFalse(new List<Trait>(who.Growth.Traits).Exists(t => t.Name == way.Trait.Name), "타고난 결이 물들었다");
                foreach ((BloomStat stat, int amount) in way.Gives) Assert.GreaterOrEqual(body.Blooms[stat], amount, way.Mate + " · " + way.Trait.Name);
            }
        }

        /// <summary>함께 서면 켜지는 세트마다 그 둘을 모두 얻는 주인공이 있다.</summary>
        [Test]
        public void 세트마다_모을_수_있는_주인공이_있다()
        {
            StoryLibrary library = StoryContentTests.Load();
            foreach (FormationSet set in library.Sets)
            {
                bool any = false;
                foreach (Protagonist hero in library.Heroes)
                {
                    JourneyState state = Playthrough.Begin(library, hero.Background, 5u);
                    bool whole = true;
                    foreach (FormationSet.Seat seat in set.Seats)
                    {
                        string name = seat.Who;
                        Companion who = library.CompanionOf(name);
                        if (who == null) { foreach (Protagonist each in library.Heroes) if (each.Name == name && each != hero) whole = false; }
                        else if (!who.ByStory && library.WayOf(who, state) == null) whole = false;
                    }
                    any |= whole;
                }
                Assert.IsTrue(any, set.Name + " 은 아무도 켜지 못한다");
            }
        }

        /// <summary>이름난 문파마다 적어도 한 사람은 함께 걸을 수 있다. 누구의 이야기에서든 청하는 자리가 열린다.</summary>
        [Test]
        public void 문파마다_영입할_동료가_있다()
        {
            StoryLibrary library = StoryContentTests.Load();
            var covered = new HashSet<string>();
            foreach (Companion who in library.Companions) covered.Add(who.School);
            foreach (MartialArt art in SecretArts.All) Assert.IsTrue(covered.Contains(art.School), art.School);
        }

        [Test]
        public void 셋째_동료부터는_자리가_날_때까지_쉰다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Friends(library, "하연", "원정", "당유화", "열아홉");
            Assert.AreEqual(2, library.Party(state).Count);
            state.Place = "소림사";
            int beside = 0;
            foreach (Passerby each in library.FolkAt(state)) if (library.CompanionOf(each) is Companion who && library.IsBeside(who, state)) beside++;
            Assert.AreEqual(2, beside);
        }

        /// <summary>셋이 나서는 싸움은 누구와 가도 해볼 만하고, 누구와 가도 질 수 있다.</summary>
        [Test]
        public void 황하삼웅은_누구와_가도_해볼_만하다([Values("정파", "사파", "마교", "제천성")] string background)
        {
            StoryLibrary library = StoryContentTests.Load();
            var names = new[] { "하연", "한 사공", "원정" };
            int lost = 0;
            for (int skip = 0; skip < names.Length; skip++)
            {
                int won = 0, all = 0, levels = 0;
                Playthrough[] runs = Playthrough.Many(library, 60, 0.6, background, Playthrough.Seasoned(background));
                for (int seed = 1; seed <= 60; seed++)
                {
                    JourneyState state = runs[seed - 1].State;
                    state.Heal(100); state.Refresh(100); levels += state.Level;
                    for (int i = 0; i < names.Length; i++)
                    {
                        state.SetMark(Bond.MarkOf(names[i]), 8);
                        library.CompanionOf(names[i]).SetWith(state, i != skip);
                    }
                    state.SetMark("삼웅_만남", 1);
                    foreach (string grudge in new[] { "악명", "원한:화산파", "원한:소림사", "원한:장강수로채" }) state.SetMark(grudge, 0);
                    Assert.AreEqual(2, library.Party(state).Count);
                    var runner = new StoryRunner(library, state, library.SceneOf("삼웅과 다시 겨루다"));
                    while (runner.Beat != StoryBeat.Battle) runner.Next();
                    Assert.AreEqual(2, runner.Battle.AllyCount);
                    Playthrough.Fight(runner.Battle, new XorShiftRandom((uint)seed * 31u + 7u), 0.6);
                    all++;
                    if (runner.Battle.Phase == LiveBattlePhase.Won) won++;
                }
                TestContext.WriteLine(background + " · 쉬는 사람 " + names[skip] + " — " + won * 100 / all + "% · 레벨 " + levels / all);
                Assert.That(won * 100 / all, Is.GreaterThanOrEqualTo(50), names[skip] + " 빼고");
                lost += all - won;
            }
            Assert.GreaterOrEqual(lost * 100 / 180, 2, "누구와 가도 지지 않는다");
        }
    }
}
