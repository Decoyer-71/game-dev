using System;
using Jianghu.Core.Combat;
using Jianghu.Core.Characters;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>
    /// **목표 단위 수련**(2026-12-18 확정)과 **무공·숙달 합산**(2026-12-17 확정)의 회귀 테스트.
    ///
    /// ⚠⚠ 여기서 지키는 것은 **확정된 규칙**이지 수치가 아니다. 상수는 베끼지 않고
    ///   `AlignmentCurve`·`DisciplineCurve` 에서 **참조**한다 — 값을 박으면 상수가 움직였을 때
    ///   테스트가 옛 값을 지키며 통과해 결함을 가려 준다(프로젝트 §4 지뢰).
    /// </summary>
    [TestFixture]
    public sealed class PlayerCharacterTests
    {
        /// <summary>그 유형의 공격 무공 하나를 카탈로그에서 집는다.</summary>
        private static MartialArt AttackArtOf(Discipline discipline)
        {
            foreach (MartialArt art in MartialArtCatalog.All)
            {
                if (art.Kind == ArtKind.Attack && art.Discipline == discipline) return art;
            }

            Assert.Fail("카탈로그에 " + discipline + " 공격 무공이 없다.");
            return null;
        }

        private static PlayerCharacter NewCharacter(Alignment alignment, Discipline weapon)
        {
            return new PlayerCharacter("시험생", alignment, weapon);
        }

        // ───────────────────────── 생성 ─────────────────────────

        [Test]
        public void 내공이나_경공을_주병으로_삼을_수_없다()
        {
            Assert.Throws<ArgumentException>(() => NewCharacter(Alignment.Orthodox, Discipline.InnerArt));
            Assert.Throws<ArgumentException>(() => NewCharacter(Alignment.Orthodox, Discipline.Movement));
        }

        [Test]
        public void 생성_직후_주병_숙달은_0_이고_존재한다()
        {
            PlayerCharacter c = NewCharacter(Alignment.Orthodox, Discipline.Spear);

            Assert.That(c.MainWeaponMastery, Is.Not.Null);
            Assert.That(c.MainWeaponMastery.TrainingSessions, Is.Zero);
            Assert.That(c.MainWeaponMastery.Discipline, Is.EqualTo(Discipline.Spear));
        }

        // ───────────────────── 목표 단위 수련 ─────────────────────

        [Test]
        public void 다음_성까지_수련하면_정확히_한_성_오른다()
        {
            PlayerCharacter c = NewCharacter(Alignment.Orthodox, Discipline.Sword);
            LearnedArt art = c.Learn(AttackArtOf(Discipline.Sword));

            int before = art.Stage;
            int spent = c.TrainTo(TrainingGoal.NextStage(ArtKind.Attack));

            Assert.That(spent, Is.GreaterThan(0));
            Assert.That(art.Stage, Is.EqualTo(before + 1));
        }

        [Test]
        public void 성_목표는_세_성향_모두_목표에_도달한다()
        {
            // ⚠⚠ 이것이 이 파일의 핵심 단언이다. 역함수에 1 어긋나는 값이 실재하지만
            //   (정파 숙련 63), **성 목표는 세 성향 전부 안전**하다는 것을 전수로 지킨다.
            foreach (Alignment alignment in new[] { Alignment.Orthodox, Alignment.Unorthodox, Alignment.Demonic })
            {
                PlayerCharacter c = NewCharacter(alignment, Discipline.Sword);
                LearnedArt art = c.Learn(AttackArtOf(Discipline.Sword));

                for (int stage = 2; stage <= MartialStage.MaxStage; stage++)
                {
                    // ⚠⚠ **목표를 넘어설 수 있다** — 그래서 `StageAfter` 가 미리 알려 준 값과
                    //   실제 결과가 같은지를 본다. 목표와 같은지가 아니다.
                    var goal = TrainingGoal.NextStage(ArtKind.Attack);
                    int predicted = c.StageAfter(goal);
                    c.TrainTo(goal);

                    Assert.That(art.Stage, Is.EqualTo(predicted),
                        alignment + " 에서 예고한 경지와 실제가 다르다.");
                    Assert.That(art.Stage, Is.GreaterThanOrEqualTo(stage),
                        alignment + " 에서 " + stage + "성에 못 미쳤다.");

                    if (art.Stage >= MartialStage.MaxStage) break;
                    stage = art.Stage;
                }
            }
        }

        [Test]
        public void 사파_5성은_목표를_하나_넘어선다()
        {
            // ⚠⚠ **전수 측정으로 찾은 유일한 초과다**(2026-12-18). 학습률 1.60 이라 필요 세션 32 가
            //   숙련 51 을 만들고 그것은 이미 6성이다. 정파·마도는 2~10성 전부 정확하다.
            //   ⇒ 손해는 아니지만 **버튼에 "5성까지" 라고 쓰면 표기가 틀린다.** 그 사실을 여기 못박는다.
            PlayerCharacter c = NewCharacter(Alignment.Unorthodox, Discipline.Sword);
            LearnedArt art = c.Learn(AttackArtOf(Discipline.Sword));

            for (int i = 0; i < 3; i++) c.TrainTo(TrainingGoal.NextStage(ArtKind.Attack));
            Assert.That(art.Stage, Is.EqualTo(4), "4성까지는 정확해야 한다.");

            var goal = TrainingGoal.NextStage(ArtKind.Attack);
            Assert.That(c.StageAfter(goal), Is.EqualTo(6), "5성을 노리면 6성이 된다고 예고해야 한다.");

            c.TrainTo(goal);
            Assert.That(art.Stage, Is.EqualTo(6));
        }

        [Test]
        public void 만숙_목표는_숙련_상한에_도달한다()
        {
            foreach (Alignment alignment in new[] { Alignment.Orthodox, Alignment.Unorthodox, Alignment.Demonic })
            {
                PlayerCharacter c = NewCharacter(alignment, Discipline.Sword);
                LearnedArt art = c.Learn(AttackArtOf(Discipline.Sword));

                c.TrainTo(TrainingGoal.ArtMastery(ArtKind.Attack));

                Assert.That(art.IsMastered, Is.True, alignment + " 가 만숙에 도달하지 못했다.");
                Assert.That(art.Stage, Is.EqualTo(MartialStage.MaxStage));
            }
        }

        [Test]
        public void 만숙_뒤에_다시_수련하면_0_세션이_든다()
        {
            PlayerCharacter c = NewCharacter(Alignment.Orthodox, Discipline.Sword);
            c.Learn(AttackArtOf(Discipline.Sword));

            c.TrainTo(TrainingGoal.ArtMastery(ArtKind.Attack));
            int after = c.TotalSessions;

            // ⚠ 10성에서는 "다음 성" 이 없다 — ProficiencyForStage(11) 이 10성으로 clamp 되므로
            //   막지 않으면 엉뚱한 값이 나온다.
            Assert.That(c.TrainTo(TrainingGoal.NextStage(ArtKind.Attack)), Is.Zero);
            Assert.That(c.TrainTo(TrainingGoal.ArtMastery(ArtKind.Attack)), Is.Zero);
            Assert.That(c.TotalSessions, Is.EqualTo(after));
        }

        [Test]
        public void 장착하지_않은_슬롯을_수련하면_0_이다()
        {
            PlayerCharacter c = NewCharacter(Alignment.Orthodox, Discipline.Spear);

            Assert.That(c.TrainTo(TrainingGoal.NextStage(ArtKind.Attack)), Is.Zero);
            Assert.That(c.TrainTo(TrainingGoal.ArtMastery(ArtKind.Internal)), Is.Zero);
            Assert.That(c.TotalSessions, Is.Zero);
        }

        // ──────────────── 무공·숙달 합산 (12-17 확정) ────────────────

        [Test]
        public void 주병_무공을_수련하면_유형_숙달도_같이_오른다()
        {
            PlayerCharacter c = NewCharacter(Alignment.Orthodox, Discipline.Sword);
            c.Learn(AttackArtOf(Discipline.Sword));

            int spent = c.TrainTo(TrainingGoal.NextStage(ArtKind.Attack));

            // ⚠ 비율은 미확정이고 현재 구현은 1:1 이다. 그 1:1 을 여기서 못박는다 —
            //   비율이 바뀌면 이 테스트가 먼저 깨져서 알려 준다.
            Assert.That(c.MainWeaponMastery.TrainingSessions, Is.EqualTo(spent));
        }

        [Test]
        public void 내공_무공을_수련해도_주병_숙달은_오르지_않는다()
        {
            PlayerCharacter c = NewCharacter(Alignment.Orthodox, Discipline.Sword);

            MartialArt innerArt = null;
            foreach (MartialArt art in MartialArtCatalog.All)
            {
                if (art.Kind == ArtKind.Internal) { innerArt = art; break; }
            }
            Assert.That(innerArt, Is.Not.Null, "카탈로그에 내공 무공이 없다.");

            c.Equip(new LearnedArt(innerArt, 0, Alignment.Orthodox));
            int spent = c.TrainTo(TrainingGoal.NextStage(ArtKind.Internal));

            Assert.That(spent, Is.GreaterThan(0));
            Assert.That(c.MainWeaponMastery.TrainingSessions, Is.Zero);
        }

        [Test]
        public void 주병이_아닌_유형의_무공은_주병_숙달을_올리지_않는다()
        {
            // ⚠ 이것은 **미정을 「덜 주는 쪽」으로 구현한 것**을 고정하는 테스트다.
            //   D6 가 LearnedArt 는 막고 DisciplineMastery 는 안 막아 둬서 열려 있다.
            PlayerCharacter c = NewCharacter(Alignment.Orthodox, Discipline.Sword);
            c.Learn(AttackArtOf(Discipline.Spear));

            c.TrainTo(TrainingGoal.ArtMastery(ArtKind.Attack));

            Assert.That(c.MainWeaponMastery.TrainingSessions, Is.Zero);
        }

        [Test]
        public void 주병_만숙_목표는_유형_숙달을_만숙시킨다()
        {
            // 검은 250세션이라 무공 만숙(정파 143)보다 오래 걸린다 — 목표가 셋인 이유다.
            PlayerCharacter c = NewCharacter(Alignment.Orthodox, Discipline.Sword);
            c.Learn(AttackArtOf(Discipline.Sword));

            int spent = c.TrainTo(TrainingGoal.WeaponMastery(ArtKind.Attack));

            Assert.That(spent, Is.EqualTo(DisciplineCurve.SessionsToMaster(Discipline.Sword)));
            Assert.That(c.MainWeaponMastery.IsMastered, Is.True);
        }

        [Test]
        public void 창은_무공_만숙만_해도_주병이_이미_만숙이다()
        {
            // ⚠⚠ 2026-12-17 확정의 파급 — 창 50 < 정파 무공 143 이라 주병이 "공짜" 가 된다.
            //   주병 선택의 비용 차이가 거의 사라진다는 지적의 근거가 이 테스트다.
            PlayerCharacter c = NewCharacter(Alignment.Orthodox, Discipline.Spear);
            c.Learn(AttackArtOf(Discipline.Spear));

            c.TrainTo(TrainingGoal.ArtMastery(ArtKind.Attack));

            Assert.That(c.MainWeaponMastery.IsMastered, Is.True);
            Assert.That(c.TrainTo(TrainingGoal.WeaponMastery(ArtKind.Attack)), Is.Zero);
        }

        // ───────────────────────── 장착 ─────────────────────────

        [Test]
        public void 같은_종류를_장착하면_갈아_끼운다()
        {
            PlayerCharacter c = NewCharacter(Alignment.Orthodox, Discipline.Sword);

            MartialArt first = AttackArtOf(Discipline.Sword);
            MartialArt second = AttackArtOf(Discipline.Spear);

            c.Learn(first);
            c.Learn(second);

            Assert.That(c.Attack.Art, Is.EqualTo(second));
        }

        [Test]
        public void 다시_장착해도_수련이_날아가지_않는다()
        {
            PlayerCharacter c = NewCharacter(Alignment.Orthodox, Discipline.Sword);
            LearnedArt art = c.Learn(AttackArtOf(Discipline.Sword));

            c.TrainTo(TrainingGoal.ArtMastery(ArtKind.Attack));
            int sessions = art.TrainingSessions;

            c.Equip(new LearnedArt(AttackArtOf(Discipline.Spear), 0, Alignment.Orthodox));
            c.Equip(art);

            Assert.That(c.Attack.TrainingSessions, Is.EqualTo(sessions));
        }

        // ───────────────────────── 전투 ─────────────────────────

        [Test]
        public void 대전자로_바꾸면_실제_수련값이_실린다()
        {
            PlayerCharacter c = NewCharacter(Alignment.Orthodox, Discipline.Sword);
            LearnedArt art = c.Learn(AttackArtOf(Discipline.Sword));
            c.TrainTo(TrainingGoal.NextStage(ArtKind.Attack));

            Jianghu.Core.Combat.Combatant fighter = c.ToCombatant();

            Assert.That(fighter.Name, Is.EqualTo(c.Name));
            Assert.That(fighter.Loadout.Attack.Proficiency, Is.EqualTo(art.Proficiency));
            Assert.That(fighter.Loadout.Attack.Stage, Is.EqualTo(2));
        }
    
        // ───────────── 비무 상대 ─────────────

        /// <remarks>
        /// ⚠⚠ 2026-12-19 Play 에서 밟은 결함의 회귀 테스트. 전에는 CombatantBuilder 로 상대를
        /// 만들어 **능력치가 MaxLevel, 유형 숙달이 만숙**으로 섰다 — 시작 능력치인 주인공이
        /// 이길 수 없었다(체력 600 대 260).
        /// </remarks>
        [Test]
        public void 비무_상대는_내_능력치를_그대로_쓴다()
        {
            PlayerCharacter hero = NewCharacter(Alignment.Orthodox, Discipline.Spear);
            hero.Learn(AttackArtOf(Discipline.Spear));

            Combatant mine = hero.ToCombatant();
            Combatant foe = hero.MirrorOf("대련 상대");

            Assert.AreEqual(mine.Stats.MaxHealth, foe.Stats.MaxHealth, "상대 체력이 나와 다르다");
            Assert.AreEqual(mine.Stats.MaxQi, foe.Stats.MaxQi, "상대 기력이 나와 다르다");
        }

        [Test]
        public void 비무_상대는_내_수련량을_그대로_쓴다()
        {
            PlayerCharacter hero = NewCharacter(Alignment.Orthodox, Discipline.Spear);
            hero.Learn(AttackArtOf(Discipline.Spear));
            hero.TrainTo(TrainingGoal.NextStage(ArtKind.Attack));

            Combatant foe = hero.MirrorOf("대련 상대");

            Assert.AreEqual(hero.Attack.TrainingSessions, foe.Loadout.Attack.TrainingSessions,
                "상대 수련량이 나와 다르다");
            Assert.AreEqual(hero.Attack.Stage, foe.Loadout.Attack.Stage, "상대 경지가 나와 다르다");
        }

        /// <remarks>⚠ 복제본이 원본과 **같은 객체를 공유하면** 한쪽을 수련시킬 때 양쪽이 오른다.</remarks>
        [Test]
        public void 비무_상대는_나와_같은_객체를_공유하지_않는다()
        {
            PlayerCharacter hero = NewCharacter(Alignment.Orthodox, Discipline.Spear);
            hero.Learn(AttackArtOf(Discipline.Spear));

            Combatant foe = hero.MirrorOf("대련 상대");

            Assert.AreNotSame(hero.Attack, foe.Loadout.Attack, "같은 LearnedArt 를 공유한다");
        }

        // ───────────── 성향·계층 제한 (2026-12-19 사용자 확정) ─────────────

        [Test]
        public void 입문_직후에는_강호무학만_배울_수_있다()
        {
            PlayerCharacter hero = NewCharacter(Alignment.Orthodox, Discipline.Spear);

            int open = 0, locked = 0;
            foreach (MartialArt art in MartialArtCatalog.All)
            {
                if (hero.LockReasonFor(art) == null) open++; else locked++;
            }

            Assert.AreEqual(9, open, "열린 무공이 강호무학 9종이 아니다");
            Assert.AreEqual(MartialArtCatalog.All.Count - 9, locked);
        }

        /// <remarks>
        /// ⚠⚠ 정의서 §5-5-b 는 *"무공을 **배우면**"* 이라고 쓴다 — 입문에서 고른 성향은
        /// 성장 곡선만 정하고 배타를 걸지 않는다. 강호무학 9종이 전부 성향 없음이라
        /// **입문 직후에는 성향 축이 아무것도 막지 않는다.**
        /// </remarks>
        [Test]
        public void 입문에서_고른_성향은_아직_아무것도_묶지_않는다()
        {
            PlayerCharacter hero = NewCharacter(Alignment.Demonic, Discipline.Spear);
            Assert.IsNull(hero.BoundAlignment, "고르기만 했는데 성향이 묶였다");

            foreach (MartialArt art in MartialArtCatalog.All)
            {
                Assert.IsNull(LearningGate.AlignmentLock(art, hero.BoundAlignment),
                    "성향 배타가 입문 시점에 걸렸다: " + art.Name);
            }
        }

        [Test]
        public void 성향_무공을_익히면_다른_성향이_잠긴다()
        {
            PlayerCharacter hero = NewCharacter(Alignment.Orthodox, Discipline.Spear);
            MartialArt orthodox = null;
            foreach (MartialArt a in MartialArtCatalog.All)
            {
                if (a.Kind == ArtKind.Attack && a.Alignment == Alignment.Orthodox) { orthodox = a; break; }
            }
            Assert.IsNotNull(orthodox, "정파 공격 무공이 카탈로그에 없다");

            hero.Learn(orthodox);

            Assert.AreEqual(Alignment.Orthodox, hero.BoundAlignment);
            foreach (MartialArt a in MartialArtCatalog.All)
            {
                string why = LearningGate.AlignmentLock(a, hero.BoundAlignment);
                if (a.Alignment == Alignment.Unorthodox || a.Alignment == Alignment.Demonic)
                    Assert.IsNotNull(why, "다른 성향인데 안 잠겼다: " + a.Name);
                else
                    Assert.IsNull(why, "잠기면 안 되는데 잠겼다: " + a.Name);
            }
        }

        /// <remarks>⚠ 성향 없음은 **세 뜻**이다 — 한 문구로 뭉개면 거짓말이 된다.</remarks>
        [Test]
        public void 성향_없음은_계층마다_다르게_설명된다()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (MartialArt a in MartialArtCatalog.All)
            {
                if (a.Alignment != null) continue;
                string text = LearningGate.DescribeNoAlignment(a);
                Assert.IsNotNull(text, a.Name + " 에 설명이 없다");
                seen.Add(text);
            }

            Assert.AreEqual(3, seen.Count, "성향 없음 설명이 세 가지가 아니다: " + string.Join(" / ", new System.Collections.Generic.List<string>(seen).ToArray()));
        }

        [Test]
        public void 잠금_사유에_조건_미정이_새지_않는다()
        {
            PlayerCharacter hero = NewCharacter(Alignment.Orthodox, Discipline.Spear);
            foreach (MartialArt a in MartialArtCatalog.All)
            {
                string why = hero.LockReasonFor(a);
                if (why == null) continue;
                Assert.IsFalse(why.Contains("미정"), "화면에 '미정' 이 새어 나간다: " + why);
                Assert.IsFalse(why.Contains("조건 없음"), why);
            }
        }

        // ───────────── 문파 소속 (2026-12-19) ─────────────

        /// <remarks>
        /// ⛔⛔ **지금은 어느 문파에도 들어갈 수 없다.** 입문 조건이 정의서에 없기 때문이다.
        /// 이 테스트는 *"조건이 생기기 전까지 막혀 있다"* 를 못박는다 — 누가 조건을 0 으로
        /// 두고 열어 버리면 여기서 깨진다.
        /// </remarks>
        [Test]
        public void 수련하지_않은_사람은_어느_문파에도_들어갈_수_없다()
        {
            // ⚠ 2026-12-19 교정 — 전에는 *"조건이 미정이라"* 전부 거절됐다. 이제 조건이 섰으므로
            //   거절 사유가 **숙련 부족**이다. 전수(3성향 × 5주병 × 16문파)는 그대로 돈다.
            foreach (Alignment alignment in new[] { Alignment.Orthodox, Alignment.Unorthodox, Alignment.Demonic })
            {
                foreach (Discipline weapon in new[] { Discipline.Sword, Discipline.Blade, Discipline.Spear, Discipline.Fist, Discipline.Dagger })
                {
                    PlayerCharacter hero = NewCharacter(alignment, weapon);
                    foreach (School school in SchoolCatalog.All)
                    {
                        Assert.IsNotNull(SchoolAdmission.CanJoin(hero, school),
                            alignment + "/" + weapon + " 이(가) " + school.Name + " 에 들어갔다");
                    }
                }
            }
        }

        [Test]
        public void 주병을_가르치지_않는_문파는_주병_사유로_거절한다()
        {
            // 종남파는 창만 가르친다.
            School jongnam = SchoolCatalog.ByName("종남파");
            Assert.IsNotNull(jongnam);

            PlayerCharacter swordsman = NewCharacter(Alignment.Orthodox, Discipline.Sword);
            StringAssert.Contains("가르치지 않는다", SchoolAdmission.CanJoin(swordsman, jongnam));

            // 창객은 주병 사유로는 안 막힌다 — 숙련 사유로 막힌다.
            // ⚠ 2026-12-19 교정 — 전에는 *"조건 미정"* 사유였다. 조건이 서면서 사유가 바뀌었다.
            PlayerCharacter spearman = NewCharacter(Alignment.Orthodox, Discipline.Spear);
            string why = SchoolAdmission.CanJoin(spearman, jongnam);
            StringAssert.DoesNotContain("가르치지 않는다", why, "창객이 주병 사유로 막혔다");
            StringAssert.Contains("숙련", why);
        }

        /// <remarks>
        /// ⚠⚠ 정의서 §5-2 가 *"사파 권·마도 도·마도 비도는 대문파가 아예 없다"* 고 적은
        /// **막다른 길 3조합**이다. 소속 기구가 그것을 실제로 재현하는지 본다.
        /// </remarks>
        [Test]
        public void 막다른_길_3조합은_들어갈_문파가_한_곳도_없다()
        {
            var deadEnds = new[]
            {
                new object[] { Alignment.Unorthodox, Discipline.Fist },
                new object[] { Alignment.Demonic, Discipline.Blade },
                new object[] { Alignment.Demonic, Discipline.Dagger },
            };

            foreach (object[] pair in deadEnds)
            {
                var alignment = (Alignment)pair[0];
                var weapon = (Discipline)pair[1];
                PlayerCharacter hero = NewCharacter(alignment, weapon);

                foreach (School school in SchoolCatalog.All)
                {
                    if (school.Alignment != alignment) continue;
                    StringAssert.Contains("가르치지 않는다", SchoolAdmission.CanJoin(hero, school),
                        alignment + "/" + weapon + " 이 " + school.Name + " 에 주병으로 걸리지 않았다");
                }
            }
        }

        /// <remarks>
        /// ⚠ 입문을 막아 둔 채로도 **열림 규칙 자체**는 검사할 수 있다. 소속을 직접 주입한다.
        /// ⚠⚠ 대문파는 **8종**이다 — 전승무학 1종은 별도 계층이라 소속만으로 안 열린다.
        /// </remarks>
        [Test]
        public void 대문파에_소속되면_문파무학_8종만_열린다()
        {
            School hwasan = SchoolCatalog.ByName("화산파");
            Assert.IsNotNull(hwasan);

            int open = 0, legacy = 0;
            foreach (MartialArt art in MartialArtCatalog.All)
            {
                if (art.School != hwasan.Name) continue;
                if (LearningGate.TierLock(art, hwasan) == null) open++;
                else if (art.Tier == ArtTier.Legacy) legacy++;
            }

            Assert.AreEqual(8, open, "화산파 소속에게 열린 문파무학이 8종이 아니다");
            Assert.AreEqual(1, legacy, "화산파 전승무학이 1종이 아니다");
        }

        /// <remarks>
        /// ⚠⚠ 천마신교는 **문파 겸 연맹체**라 소속 무공이 13종이다(정의서 §5-5).
        /// 다른 대문파와 다르다 — 이것이 깨지면 교도가 세력 4종을 잃는다.
        /// </remarks>
        [Test]
        public void 천마신교_교도는_세력_무공까지_13종을_받는다()
        {
            School cheonma = SchoolCatalog.ByName("천마신교");
            Assert.IsNotNull(cheonma);

            int open = 0;
            foreach (MartialArt art in MartialArtCatalog.All)
            {
                if (LearningGate.TierLock(art, cheonma) == null && art.School == cheonma.Name) open++;
            }

            Assert.AreEqual(12, open, "천마신교 교도에게 열린 무공이 12종이 아니다 (13 - 전승 1)");
        }

        /// <remarks>⚠ 정파 소속이 무림맹 4종을 자동으로 여는지는 정의서가 말하지 않는다 — 열지 않는다.</remarks>
        [Test]
        public void 정파_문파_소속이_연맹_무공을_자동으로_열지_않는다()
        {
            School hwasan = SchoolCatalog.ByName("화산파");
            foreach (MartialArt art in MartialArtCatalog.All)
            {
                if (art.School != "무림맹") continue;
                Assert.IsNotNull(LearningGate.TierLock(art, hwasan), "무림맹 무공이 저절로 열렸다: " + art.Name);
            }
        }

        // ───────────── 소속이 성향을 묶는다 (2026-12-19 사용자 확정) ─────────────

        /// <remarks>
        /// ⭐⭐ 사용자 원문: *"무공을 안배우더라도 마도 즉, 신교에 입교한 사람은 정파무공 못배우지"*.
        /// 정의서 §5-5-b 원문은 *"무공을 **배우면**"* 이라 **학습만** 트리거였고, 사용자가
        /// **소속도 트리거**라고 확정했다.
        /// </remarks>
        [Test]
        public void 신교에_입교하면_무공을_안_배웠어도_정파가_잠긴다()
        {
            School cheonma = SchoolCatalog.ByName("천마신교");
            PlayerCharacter hero = NewCharacter(Alignment.Demonic, Discipline.Sword);

            Assert.IsNull(hero.BoundAlignment, "입교 전인데 성향이 묶였다");

            JoinByForce(hero, cheonma);

            Assert.AreEqual(Alignment.Demonic, hero.BoundAlignment, "입교했는데 성향이 안 묶였다");

            int blocked = 0;
            foreach (MartialArt art in MartialArtCatalog.All)
            {
                if (art.Alignment != Alignment.Orthodox) continue;
                Assert.IsNotNull(LearningGate.AlignmentLock(art, hero.BoundAlignment),
                    "정파 무공이 안 잠겼다: " + art.Name);
                blocked++;
            }
            Assert.Greater(blocked, 0, "정파 무공을 하나도 못 찾았다");
        }

        // ───────────── 소문파 → 대문파 이동 (2026-12-19 사용자 확정) ─────────────

        /// <remarks>⭐ 사용자 원문: *"소문파 -> 대문파 허용하고"*. 정의서 §7 ㉒ 가 닫혔다.</remarks>
        [Test]
        public void 소문파에서_같은_성향_대문파로_옮길_수_있다()
        {
            School jongnam = SchoolCatalog.ByName("종남파");   // 정파 · 창
            School sorim = SchoolCatalog.ByName("소림사");      // 정파 · 창/권

            PlayerCharacter hero = NewCharacter(Alignment.Orthodox, Discipline.Spear);
            JoinByForce(hero, jongnam);

            string why = SchoolAdmission.CanJoin(hero, sorim);
            StringAssert.DoesNotContain("옮기는 규칙", why ?? "", "이동이 막혔다");
        }

        /// <remarks>⚠ 사용자는 **올라가는 것만** 말했다. 넓혀 읽지 않는다.</remarks>
        [Test]
        public void 대문파에서_소문파로_내려가는_것은_아직_막혀_있다()
        {
            School sorim = SchoolCatalog.ByName("소림사");
            School jongnam = SchoolCatalog.ByName("종남파");

            PlayerCharacter hero = NewCharacter(Alignment.Orthodox, Discipline.Spear);
            JoinByForce(hero, sorim);

            StringAssert.Contains("옮기는 규칙", SchoolAdmission.CanJoin(hero, jongnam));
        }

        [Test]
        public void 소문파에서_다른_성향_대문파로는_옮길_수_없다()
        {
            School jongnam = SchoolCatalog.ByName("종남파");   // 정파 · 창
            School hyeolgyo = SchoolCatalog.ByName("혈교");     // 마도 · 권/창

            PlayerCharacter hero = NewCharacter(Alignment.Orthodox, Discipline.Spear);
            JoinByForce(hero, jongnam);

            StringAssert.Contains("익혔다", SchoolAdmission.CanJoin(hero, hyeolgyo));
        }

        // ───────────── 주병 숙련 조건 (형태만 확정) ─────────────

        /// <remarks>
        /// ⚠⚠ **수치는 미정이다.** 이 테스트는 *"조건 틀이 동작하는가"* 만 본다 —
        /// 숫자는 사용자가 정한다. 그래서 기준선을 테스트 안에서 임의로 준다.
        /// </remarks>
        [Test]
        public void 주병_숙련_조건은_모자라면_거절하고_채우면_통과한다()
        {
            School jongnam = SchoolCatalog.ByName("종남파");
            var need = new MainWeaponProficiency(30);

            PlayerCharacter hero = NewCharacter(Alignment.Orthodox, Discipline.Spear);
            hero.Learn(AttackArtOf(Discipline.Spear));

            StringAssert.Contains("숙련 30 필요", need.Unmet(hero, jongnam));

            hero.TrainTo(TrainingGoal.ArtMastery(ArtKind.Attack));
            Assert.IsNull(need.Unmet(hero, jongnam), "만숙인데 거절당했다");
        }

        [Test]
        public void 주병이_아닌_무공_숙련은_조건에_안_쳐준다()
        {
            School jongnam = SchoolCatalog.ByName("종남파");
            var need = new MainWeaponProficiency(10);

            // 주병은 창인데 검 무공만 올린다.
            PlayerCharacter hero = NewCharacter(Alignment.Orthodox, Discipline.Spear);
            hero.Learn(AttackArtOf(Discipline.Sword));
            hero.TrainTo(TrainingGoal.ArtMastery(ArtKind.Attack));

            StringAssert.Contains("지금 0", need.Unmet(hero, jongnam));
        }

        /// <remarks>
        /// ⭐ 2026-12-19 사용자 확정(*"후보2로 가고"*) — 소문파 숙련 20 · 대문파 50.
        /// ⚠ **값을 테스트에 박는다.** 보통은 상수를 참조해야 하지만(프로젝트 §4 지뢰), 여기서는
        ///   **그 상수 자체가 사용자 확정값**이라 테스트가 지켜야 할 대상이다. 바꾸려면 확정이 필요하다.
        /// </remarks>
        [Test]
        public void 입문_조건은_확정값으로_서_있다()
        {
            var minor = SchoolAdmission.MinorRequirement as MainWeaponProficiency;
            var major = SchoolAdmission.MajorRequirement as MainWeaponProficiency;

            Assert.IsNotNull(minor, "소문파 조건이 주병 숙련 조건이 아니다");
            Assert.IsNotNull(major, "대문파 조건이 주병 숙련 조건이 아니다");
            Assert.AreEqual(20, minor.Required, "소문파 숙련 기준이 바뀌었다 — 사용자 확정값은 20");
            Assert.AreEqual(50, major.Required, "대문파 숙련 기준이 바뀌었다 — 사용자 확정값은 50");
        }

        /// <remarks>⚠ 관문을 실제로 넘을 수 있는지 — 조건만 세워 두고 못 넘으면 소용이 없다.</remarks>
        [Test]
        public void 강호무학으로_수련하면_소문파_관문을_넘는다()
        {
            School jongnam = SchoolCatalog.ByName("종남파");   // 정파 · 창
            PlayerCharacter hero = NewCharacter(Alignment.Orthodox, Discipline.Spear);
            hero.Learn(AttackArtOf(Discipline.Spear));

            Assert.IsNotNull(SchoolAdmission.CanJoin(hero, jongnam), "수련 전인데 통과했다");

            hero.TrainTo(TrainingGoal.ArtMastery(ArtKind.Attack));
            Assert.IsNull(SchoolAdmission.CanJoin(hero, jongnam), "만숙인데 못 들어갔다");
        }

        /// <summary>⚠ 입문이 막혀 있으므로 테스트는 소속을 직접 주입한다.</summary>
        private static void JoinByForce(PlayerCharacter hero, School school)
        {
            IAdmissionRequirement savedMinor = SchoolAdmission.MinorRequirement;
            IAdmissionRequirement savedMajor = SchoolAdmission.MajorRequirement;
            try
            {
                SchoolAdmission.MinorRequirement = AlwaysMet.Instance;
                SchoolAdmission.MajorRequirement = AlwaysMet.Instance;
                string why = hero.JoinSchool(school);
                Assert.IsNull(why, school.Name + " 입문 실패: " + why);
            }
            finally
            {
                SchoolAdmission.MinorRequirement = savedMinor;
                SchoolAdmission.MajorRequirement = savedMajor;
            }
        }

        private sealed class AlwaysMet : IAdmissionRequirement
        {
            public static readonly AlwaysMet Instance = new AlwaysMet();
            public string Unmet(PlayerCharacter hero, School school) => null;
        }
}
}
