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
}
}
