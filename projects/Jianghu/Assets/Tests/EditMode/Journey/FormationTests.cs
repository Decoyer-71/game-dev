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
    /// <summary>편성 — 자리 · 구실 · 세트.</summary>
    public sealed class FormationTests
    {
        private const BattleRow Front = BattleRow.Front, Rear = BattleRow.Rear;

        private static LearnedArt Art(string name, int stage = 3) =>
            new LearnedArt(MartialArtCatalog.ByName(name), AlignmentCurve.SessionsToReach(Alignment.Orthodox, MartialStage.ProficiencyForStage(stage)), Alignment.Orthodox);

        private static Combatant Man(string name, int health, params string[] arts)
        {
            var worn = new List<LearnedArt>();
            foreach (string art in arts) worn.Add(Art(art));
            return new Combatant(name, new CharacterStats(health, 60, 8, 2, 10), new Loadout(worn.ToArray()));
        }

        /// <summary>나와 벗 둘이 적 셋과 맞선다.</summary>
        private static CombatResolver.LiveBattle Start(uint seed, Formation field, FormationRole role = FormationRole.None, BattleRow first = Front, BattleRow second = Front,
            string mine = "절정검법", string theirs = "벌중도법", int momentum = 0, int crisisEvery = 3, int health = 260, TieRule tie = TieRule.None, TieRule other = TieRule.None)
        {
            var foes = new List<LiveFoe>();
            for (int i = 0; i < 3; i++) foes.Add(new LiveFoe(Man("적" + i, 200, theirs), Front, crisisEvery, new[] { Art("벌중도법") }, new[] { FoeStance.Guard, FoeStance.Press }));
            var allies = new[]
            {
                new LiveAlly(Man("벗1", health, "유독척"), null, first, CrisisAnswer.Block, null, role, field, tie: tie),
                new LiveAlly(Man("벗2", health, "절정검법"), null, second, CrisisAnswer.Dodge, null, FormationRole.None, field, tie: other),
            };
            return new CombatResolver.LiveBattle(Man("나", health, mine, "양화신공", "피신보"), foes, new XorShiftRandom(seed), momentum, null, allies);
        }

        /// <summary>끝까지 싸운 기록. 살초는 맞는 답으로 받는다.</summary>
        private static List<CombatLogEntry> Fight(CombatResolver.LiveBattle battle)
        {
            var log = new List<CombatLogEntry>();
            while (!battle.IsOver)
            {
                if (battle.Phase == LiveBattlePhase.Fighting) { log.AddRange(battle.Step()); continue; }
                CrisisAnswer best = CrisisAnswer.Block;
                foreach (CrisisAnswer each in new[] { CrisisAnswer.Dodge, CrisisAnswer.Clash }) if (battle.GradeOf(each) < battle.GradeOf(best)) best = each;
                log.AddRange(battle.CrisisAllyIndex >= 0 ? battle.Entrust() : battle.Answer(best));
            }
            return log;
        }

        private static string Text(CombatResolver.LiveBattle battle)
        {
            var lines = new List<string>();
            foreach (CombatLogEntry e in Fight(battle)) lines.Add(e.ActorName + ">" + e.TargetName + " " + e.ArtName + " " + e.Damage + " " + e.TargetHealthAfter + " " + e.Note);
            return string.Join("\n", lines) + "\n" + battle.Phase + battle.Momentum;
        }

        private static Formation With(SetRule rule, params int[] members) => new Formation(Front, new[] { new LitSet("시험", rule, members) });

        private static JourneyState Friends(StoryLibrary library, string side, params string[] names)
        {
            JourneyState state = Playthrough.Begin(library, side, 5u);
            foreach (string name in names)
            {
                state.SetMark(Bond.MarkOf(name), 12);
                library.CompanionOf(name).SetWith(state, true);
            }
            return state;
        }

        private static bool IsLit(StoryLibrary library, JourneyState state, string set) => Formations.Lit(library, state, library.Party(state)).Exists(s => s.Name == set);

        // ─────────────── 목록 ───────────────

        [Test]
        public void 동료_모두가_구실_하나와_세트_하나쯤을_갖는다()
        {
            StoryLibrary library = StoryContentTests.Load();
            Assert.AreEqual(22, library.Companions.Count);
            foreach (Companion who in library.Companions)
            {
                Assert.AreNotEqual(FormationRole.None, who.Role, who.Name);
                bool named = false;
                foreach (FormationSet set in library.Sets) foreach (FormationSet.Seat seat in set.Seats) named |= seat.Who == who.Name;
                Assert.IsTrue(named, who.Name + " 의 이름이 적힌 세트가 없다.");
            }
        }

        [Test]
        public void 주인공_셋도_저마다_제_세트가_있다([Values("강운", "도경", "위지헌")] string hero)
        {
            int count = 0;
            foreach (FormationSet set in StoryContentTests.Load().Sets) foreach (FormationSet.Seat seat in set.Seats) if (seat.Who == hero) count++;
            Assert.Greater(count, 0);
        }

        /// <summary>적힌 자리에 그대로 세우면 어느 세트든 켜져야 한다. 누구의 이야기에서도 못 켜는 줄이 있으면 죽은 글이다.</summary>
        [Test]
        public void 모든_세트를_실제로_켤_수_있다()
        {
            StoryLibrary library = StoryContentTests.Load();
            foreach (FormationSet set in library.Sets)
            {
                bool lit = false;
                foreach (string side in new[] { "정파", "사파", "마교" })
                {
                    JourneyState state = Playthrough.Begin(library, side, 5u);
                    var picked = new List<Companion>();
                    bool seated = false;
                    foreach (FormationSet.Seat seat in set.Seats)
                    {
                        if (!seated && (seat.Who == library.HeroOf(state).Name || seat.Side == state.Alignment)) { seated = true; Formations.Place(state, null, seat.Row ?? Front); continue; }
                        foreach (Companion each in library.Companions)
                        {
                            if (picked.Contains(each) || each.Name != seat.Who && (seat.Side == null || Affinity.SideOf(each.School) != seat.Side)) continue;
                            picked.Add(each);
                            each.SetWith(state, true);
                            Formations.Place(state, each, seat.Row ?? Front);
                            break;
                        }
                    }
                    lit |= picked.Count <= Companion.MaxParty && IsLit(library, state, set.Name);
                }
                Assert.IsTrue(lit, set.Name);
            }
        }

        // ─────────────── 켜지고 꺼지기 ───────────────

        [Test]
        public void 세트는_정해진_줄에_서야_켜진다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Friends(library, "사파", "하연", "원정");
            Companion hayeon = library.CompanionOf("하연");
            const string set = "산문을 나선 둘";
            Assert.IsFalse(IsLit(library, state, set), "처음 줄에서는 하연이 앞이다.");
            Assert.IsTrue(Formations.Near(library, state, library.Party(state)).Exists(h => h.Set.Name == set && h.Missing == null));
            Formations.Place(state, hayeon, Rear);
            Assert.IsTrue(IsLit(library, state, set));
            Assert.IsFalse(Formations.Near(library, state, library.Party(state)).Exists(h => h.Set.Name == set));
            library.TogglePick(state, library.CompanionOf("원정"));
            Assert.IsFalse(IsLit(library, state, set), "원정이 쉬는데 켜져 있다.");
        }

        [Test]
        public void 한_사람만_더_있으면_켜질_세트를_알려_준다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Friends(library, "정파", "하연", "한 사공", "원정", "당유화");
            List<Formations.Hint> near = Formations.Near(library, state, library.Party(state));
            Assert.IsTrue(near.Exists(h => h.Set.Name == "산문을 나선 둘" && h.Missing == library.CompanionOf("원정")));
            Assert.IsFalse(near.Exists(h => h.Set.Name == "독과 약"), "두 사람이 모자란 세트다.");
        }

        /// <summary>알려 주는 말을 누르면 그대로 서야 한다. 세트에 드는 사람이 자리를 내주고 나가면 안 된다.</summary>
        [Test]
        public void 알려_준_대로_서면_그_세트가_켜진다()
        {
            StoryLibrary library = StoryContentTests.Load();
            int followed = 0;
            foreach (string side in new[] { "정파", "사파", "마교" })
                foreach (string[] party in new[] { new[] { "하연", "한 사공", "원정", "당유화", "유백" }, new[] { "적심", "독고한", "묵련", "석태중" }, new[] { "남궁진", "마운희", "열아홉", "단목비" } })
                {
                    int count = Formations.Near(library, Friends(library, side, party), library.Party(Friends(library, side, party))).Count;
                    for (int i = 0; i < count; i++)
                    {
                        JourneyState state = Friends(library, side, party);
                        Formations.Hint hint = Formations.Near(library, state, library.Party(state))[i];
                        Formations.Follow(library, state, hint);
                        Assert.IsTrue(IsLit(library, state, hint.Set.Name), side + " · " + hint.Set.Name);
                        followed++;
                    }
                }
            Assert.Greater(followed, 10);
        }

        [Test]
        public void 결로_적힌_세트는_나도_센다()
        {
            StoryLibrary library = StoryContentTests.Load();
            Assert.IsTrue(IsLit(library, Friends(library, "정파", "하연", "원정"), "산문의 벽"));
            Assert.IsFalse(IsLit(library, Friends(library, "마교", "하연", "원정"), "산문의 벽"));
        }

        [Test]
        public void 잘못_적은_세트는_읽을_때_알린다()
        {
            foreach (string line in new[] { "이름 / 하연 앞, 원정 뒤 / 없는 규칙 / 까닭", "이름 / 하연 앞 / 기습 / 까닭", "이름 / 하연 앞, 원정 앞 / 자리바꿈 / 까닭", "이름 / 하연 앞, 원정 뒤 / 기습" })
                Assert.Throws<FormatException>(() => StoryLibrary.Load(name => name == "sets" ? "=== 세트\n세트: " + line + "\n" : "", new string[0]), line);
        }

        // ─────────────── 저장 ───────────────

        [Test]
        public void 고른_줄은_저장했다_되살려도_그대로다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Friends(library, "정파", "하연", "원정");
            Formations.Place(state, null, Rear);
            Formations.Place(state, library.CompanionOf("하연"), Rear);
            string text = JourneySave.Write(state);
            JourneyState back = library.Restore(text);
            Assert.AreEqual(text, JourneySave.Write(back));
            Assert.AreEqual(Rear, Formations.HeroRow(back));
            Assert.AreEqual(Rear, Formations.RowOf(back, library.CompanionOf("하연")));
            Assert.AreEqual(Front, Formations.RowOf(back, library.CompanionOf("원정")));
            Assert.IsTrue(IsLit(library, back, "산문을 나선 둘"));
        }

        [Test]
        public void 줄을_모르는_옛_저장은_처음_줄로_열린다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Friends(library, "정파", "하연", "당유화");
            string text = JourneySave.Write(state);
            Assert.IsFalse(text.Contains("줄:"), "고르지도 않은 줄이 저장에 적혔다.");
            JourneyState back = library.Restore(text);
            Assert.AreEqual(Front, Formations.HeroRow(back));
            foreach (Companion each in library.Party(back)) Assert.AreEqual(each.Row, Formations.RowOf(back, each));
        }

        // ─────────────── 혼자 ───────────────

        [Test]
        public void 혼자_싸울_때는_편성이_없고_줄을_바꿔도_똑같다()
        {
            StoryLibrary library = StoryContentTests.Load();
            JourneyState state = Playthrough.Begin(library, "정파", 5u);
            Assert.IsNull(Formations.Of(library, state));
            string Alone()
            {
                var foes = new List<LiveFoe> { library.Foes["살수"].Create("살수 하나"), library.Foes["떠돌이 창객"].Create("창객") };
                return Text(new CombatResolver.LiveBattle(state.ToCombatant(), foes, new XorShiftRandom(9), 0, state.ToMoves()));
            }
            string before = Alone();
            Formations.Place(state, null, Rear);
            Assert.AreEqual(before, Alone());
        }

        [Test]
        public void 편성을_들지_않은_동료와는_자리가_듣지_않는다()
        {
            for (uint seed = 1; seed <= 10; seed++)
                Assert.IsFalse(Text(Start(seed, null, FormationRole.Shield)).Contains("[방패]"));
            Assert.IsNull(Start(1, null).Formation);
        }

        // ─────────────── 자리 ───────────────

        private static int Finisher(string art, BattleRow hero, BattleRow mates)
        {
            CombatResolver.LiveBattle battle = Start(3, new Formation(hero), FormationRole.None, mates, mates, art, momentum: 100);
            return battle.UseFinisher(ArtKind.Attack)[0].Damage;
        }

        [Test]
        public void 가려진_사람의_짧은_병기는_덜_닿고_긴_병기는_더_매섭다()
        {
            int sword = Finisher("절정검법", Front, Front), spear = Finisher("자쾌창법", Front, Front);
            Assert.AreEqual(sword * FormationRule.CoveredPercent / 100.0, Finisher("절정검법", Rear, Front), 1.0);
            Assert.AreEqual(spear * FormationRule.SafeReachPercent / 100.0, Finisher("자쾌창법", Rear, Front), 1.0);
            Assert.AreEqual(spear, Finisher("자쾌창법", Rear, Rear));
            Assert.AreEqual(sword, Finisher("절정검법", Rear, Rear), "앞에 아무도 없으면 뒷줄이 곧 앞줄이다.");
        }

        [Test]
        public void 앞사람이_서_있는_동안_뒷사람은_덜_맞는다()
        {
            int Taken(BattleRow row)
            {
                int taken = 0;
                for (uint seed = 1; seed <= 30; seed++)
                {
                    CombatResolver.LiveBattle battle = Start(seed, new Formation(row), crisisEvery: 0);
                    while (!battle.IsOver && battle.AllyHealth(0) > 0 && battle.AllyHealth(1) > 0) battle.Step();
                    taken += battle.Hero.Stats.MaxHealth - battle.HeroHealth;
                }
                return taken;
            }
            Assert.Less(Taken(Rear) * 2, Taken(Front));
        }

        [Test]
        public void 긴_병기를_든_적은_앞에_설_사람이_있을_때만_뒤에_선다()
        {
            LiveFoe Foe(string art) => new LiveFoe(Man(art, 100, art));
            CollectionAssert.AreEqual(new[] { Front, Rear }, FormationRule.RowsOf(new[] { Foe("벌중도법"), Foe("자쾌창법") }));
            CollectionAssert.AreEqual(new[] { Front, Front }, FormationRule.RowsOf(new[] { Foe("자쾌창법"), Foe("자쾌창법") }));
        }

        // ─────────────── 구실 ───────────────

        [Test]
        public void 구실은_제_줄에_서야_듣는다([Values(FormationRole.Shield, FormationRole.Vanguard, FormationRole.Riposte, FormationRole.Follow, FormationRole.Unsettle, FormationRole.Mender, FormationRole.Reader)] FormationRole role)
        {
            bool Heard(BattleRow row)
            {
                string tag = role == FormationRole.Unsettle ? "자세 흔들림" : role == FormationRole.Reader ? "살초 지연" : FormationRule.NameOf(role);
                for (uint seed = 1; seed <= 40; seed++)
                {
                    // 방패는 뒷줄부터 노리는 적이 있어야 나설 일이 생긴다
                    var field = new Formation(role == FormationRole.Shield ? Rear : Front);
                    if (Text(Start(seed, field, role, row, Front, theirs: role == FormationRole.Shield ? "유독척" : "벌중도법")).Contains(tag)) return true;
                }
                return false;
            }
            BattleRow home = FormationRule.RowOf(role);
            Assert.IsTrue(Heard(home), "제 줄에서도 듣지 않는다.");
            Assert.IsFalse(Heard(home == Front ? Rear : Front), "남의 줄에서도 듣는다.");
        }

        [Test]
        public void 뒷줄의_구실은_앞을_막아_줄_사람이_없으면_듣지_않는다()
        {
            for (uint seed = 1; seed <= 20; seed++)
                Assert.IsFalse(Text(Start(seed, new Formation(Rear), FormationRole.Mender, Rear, Rear)).Contains("약손"));
        }

        // ─────────────── 세트 ───────────────

        /// <summary>세트마다 켜면 싸움이 달라져야 한다. 이름만 있고 하는 일이 없는 규칙을 잡는다.</summary>
        [Test]
        public void 켜진_세트는_싸움을_바꾼다([Values] SetRule rule)
        {
            Assert.IsNotEmpty(FormationRule.NameOf(rule));
            Assert.IsNotEmpty(FormationRule.AboutOf(rule, "아무개"));
            Assert.AreEqual(rule, FormationRule.ParseSet(FormationRule.NameOf(rule)));
            bool relief = rule == SetRule.Relief, early = rule == SetRule.EarlyUnison;
            int changed = 0, crisis = rule == SetRule.OneMomentum ? 0 : 3;
            for (uint seed = 1; seed <= 30; seed++)
            {
                CombatResolver.LiveBattle on = Start(seed, With(rule, 1, 2), second: relief ? Rear : Front, crisisEvery: crisis), off = Start(seed, new Formation(), second: relief ? Rear : Front, crisisEvery: crisis);
                if (rule == SetRule.OneMomentum)
                {
                    for (int i = 0; i < 4; i++) { on.Step(); off.Step(); }
                    if (on.Momentum > off.Momentum) changed++;
                }
                else if (early) { if (on.UnisonNeed(0) < off.UnisonNeed(0)) changed++; }
                else if (Text(on) != Text(off)) changed++;
            }
            Assert.Greater(changed, 0);
        }

        [Test]
        public void 대신_서기는_모든_살초를_한_사람에게_모은다()
        {
            int seen = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                CombatResolver.LiveBattle battle = Start(seed, With(SetRule.StandIn, 1, 2));
                while (!battle.IsOver)
                {
                    if (battle.Phase == LiveBattlePhase.Fighting) { battle.Step(); continue; }
                    if (battle.AllyHealth(0) > 0) { seen++; Assert.AreEqual(0, battle.CrisisAllyIndex); }
                    if (battle.CrisisAllyIndex >= 0) battle.Entrust(); else battle.Answer(CrisisAnswer.Block);
                }
            }
            Assert.Greater(seen, 0);
        }

        [Test]
        public void 이른_합공은_그_동료와만_이르다()
        {
            CombatResolver.LiveBattle battle = Start(3, With(SetRule.EarlyUnison, 0, 1), momentum: FormationRule.EarlyUnisonAt);
            Assert.IsTrue(battle.CanUseUnison(0));
            Assert.IsFalse(battle.CanUseUnison(1));
            Assert.IsFalse(battle.CanUseFinisher(ArtKind.Attack), "절초까지 싸지면 안 된다.");
        }

        [Test]
        public void 붙들기는_싸움에_한_번뿐이다()
        {
            bool held = false;
            for (uint seed = 1; seed <= 40; seed++)
            {
                int times = Text(Start(seed, With(SetRule.HoldOn, 0, 1, 2), health: 120)).Split(new[] { "[붙들기]" }, StringSplitOptions.None).Length - 1;
                Assert.LessOrEqual(times, 1);
                held |= times == 1;
            }
            Assert.IsTrue(held);
        }

        // ─────────────── 맺은 사이 ───────────────

        private static int Count(string text, string word) => text.Split(new[] { word }, StringSplitOptions.None).Length - 1;

        [Test]
        public void 정인은_쓰러질_공격을_싸움에_한_번_대신_막고_받아친다()
        {
            int guarded = 0, answered = 0;
            for (uint seed = 1; seed <= 60; seed++)
            {
                CombatResolver.LiveBattle battle = Start(seed, new Formation(), health: 120, tie: TieRule.Guard);
                List<CombatLogEntry> log = Fight(battle);
                List<CombatLogEntry> saves = log.FindAll(FormationRule.IsGuarded);
                Assert.LessOrEqual(saves.Count, 1);
                if (saves.Count == 0) continue;
                guarded++;
                CombatLogEntry save = saves[0], back = log.Find(e => e.LandedHits > 0 && e.Note != null && e.Note.Contains("[감싸기]"));
                Assert.That(save.TargetName, Is.EqualTo("나").Or.EqualTo("벗1"), "정인이 아닌 사람을 막았다.");
                Assert.Greater(save.TargetHealthAfter, 0);
                if (back == null) continue;
                answered++;
                Assert.AreEqual(save.TargetName == "나" ? "벗1" : "나", back.ActorName, "막은 사람이 받아쳐야 한다.");
                Assert.AreEqual(save.ActorName, back.TargetName);
            }
            Assert.Greater(guarded, 20);
            Assert.Greater(answered, guarded / 2);
        }

        [Test]
        public void 의형제가_둘이면_합공에_다른_의형제가_뛰어든다()
        {
            int Joined(TieRule first, TieRule second, int with)
            {
                int joined = 0;
                foreach (CombatLogEntry each in Start(3, new Formation(), momentum: 100, tie: first, other: second).UseUnison(with)) if (each.Note != null && each.Note.Contains("[합세]")) { joined++; Assert.AreEqual(with == 0 ? "벗2" : "벗1", each.ActorName); }
                return joined;
            }
            Assert.AreEqual(1, Joined(TieRule.Relay, TieRule.Relay, 0));
            Assert.AreEqual(1, Joined(TieRule.Relay, TieRule.Relay, 1));
            Assert.AreEqual(0, Joined(TieRule.Relay, TieRule.None, 0), "의형제가 아닌 사람이 뛰어들었다.");
            Assert.AreEqual(0, Joined(TieRule.Relay, TieRule.None, 1), "의형제와의 합공이 아니다.");
            Assert.AreEqual(0, Joined(TieRule.Relay, TieRule.Guard, 0));
        }

        /// <summary>두 사이의 값이 비슷해야 답이 취향으로 남는다. 이긴 싸움의 수로 견준다.</summary>
        [Test]
        public void 의형제_둘과_정인_하나는_비슷하게_이롭고_싸움을_대신_이겨_주지_않는다()
        {
            int Won(TieRule first, TieRule second)
            {
                int won = 0;
                for (uint seed = 1; seed <= 400; seed++)
                {
                    CombatResolver.LiveBattle battle = Start(seed, new Formation(), health: 150, tie: first, other: second);
                    while (!battle.IsOver)
                    {
                        if (battle.CanUseUnison(0)) battle.UseUnison(0);
                        else if (battle.CanUseUnison(1)) battle.UseUnison(1);
                        else if (battle.Phase == LiveBattlePhase.Fighting) battle.Step();
                        else if (battle.CrisisAllyIndex >= 0) battle.Entrust();
                        else battle.Answer(CrisisAnswer.Dodge);
                    }
                    if (battle.Phase == LiveBattlePhase.Won) won++;
                }
                return won / 4;
            }
            int none = Won(TieRule.None, TieRule.None), sworn = Won(TieRule.Relay, TieRule.Relay), beloved = Won(TieRule.Guard, TieRule.None), both = Won(TieRule.Guard, TieRule.Relay);
            string told = "벗 " + none + "% · 의형제 둘 " + sworn + "% · 정인 " + beloved + "% · 정인과 의형제 " + both + "%";
            TestContext.WriteLine(told);
            Assert.That(none, Is.InRange(20, 80), told);
            Assert.Greater(sworn, none, told);
            Assert.Greater(beloved, none, told);
            Assert.LessOrEqual(Math.Abs(sworn - beloved), 8, told);
            Assert.LessOrEqual(Math.Max(sworn, beloved) - none, 20, told);
        }

        [Test]
        public void 자리바꿈은_앞뒤를_바꾼다()
        {
            for (uint seed = 1; seed <= 40; seed++)
            {
                CombatResolver.LiveBattle battle = Start(seed, new Formation(Front, new[] { new LitSet("시험", SetRule.Relief, new[] { 1, 2 }) }), second: Rear, health: 160);
                Assert.AreEqual(Front, battle.OurRow(1));
                Fight(battle);
                if (battle.OurRow(1) == Rear && battle.OurRow(2) == Front) return;
            }
            Assert.Fail("한 번도 바꾸지 않았다.");
        }

        [Test]
        public void 기록의_꼬리표에서_편성의_이름을_읽는다()
        {
            Assert.AreEqual("맞섬", FormationRule.WordOf("[맞섬] [허점]"));
            Assert.AreEqual("방패", FormationRule.WordOf("[방패] 치명"));
            Assert.IsNull(FormationRule.WordOf("[절초] [허점]"));
            Assert.IsNull(FormationRule.WordOf(null));
        }
    }
}
