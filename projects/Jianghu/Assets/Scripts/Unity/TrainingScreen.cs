using System.Text;
using Jianghu.Core.Characters;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Core.Rng;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity
{
    /// <summary>
    /// **수련 화면** — 무공을 고르고, 목표를 골라 수련하고, 비무로 확인한다.
    ///
    /// ⚠⚠ **투입 단위는 「목표 단위」다**(2026-12-18 사용자 확정: *"목표 단위로 가는게 맞고"*).
    ///   세션을 하나씩 쌓는 버튼은 두지 않는다 — 10성까지 143~223번을 눌러야 하고
    ///   **그 사이에 아무 일도 일어나지 않기 때문**이다(`LearnedArt.Train` 은 더하기 한 줄이다).
    ///
    /// ⚠⚠ **버튼은 목표가 아니라 「실제로 도달할 경지」를 찍는다**(<see cref="PlayerCharacter.StageAfter"/>).
    ///   사파 5성 하나가 목표를 넘어서기 때문이다 — *"5성까지"* 라고 쓰면 표기가 틀린다(§1-0).
    ///
    /// ⛔ **운명 비용이 없다.** 행동별 단가와 소비 시점이 미정이고(정의서 `:1155` ①③),
    ///   *"모자라면 갈 수 있는 데까지"* 는 **기각됐다**(버튼 한 번으로 교착에 이르는 경로가 된다).
    ///   ⇒ 지금 화면이 세는 것은 **세션뿐**이다. 단가가 정해지면 여기에 붙는다.
    /// </summary>
    internal sealed class TrainingScreen : MonoBehaviour
    {
        private const float PickerWidth = MartialPicker.PreferredWidth;

        private PlayerCharacter hero;
        private Transform status;
        private Transform logBox;
        private Text pickTitle;

        /// <summary>
        /// 화면 조립이 끝났는가. ⚠⚠ <see cref="MartialPicker"/> 가 **생성자 안에서 `onPick` 을 부르기 때문에**
        /// 필요하다 — 그 한 번은 사람의 선택이 아니다.
        /// </summary>
        private bool ready;

        public static void Build(Transform parent)
        {
            GameObject root = UiFactory.Panel(parent, "TrainingScreen", UiFactory.Background);
            UiFactory.Stretch(root);
            root.AddComponent<TrainingScreen>().Compose(root.transform);
        }

        private void Compose(Transform root)
        {
            hero = GameSession.Hero;
            if (hero == null)
            {
                UiFactory.VerticalStack(root.gameObject, 16, 8f);
                UiFactory.Label(root, "None", "아직 입문하지 않았다. 「입문」 탭에서 사람을 만든다.",
                    16, UiFactory.InkDim);
                return;
            }

            // ── 우: 사람 상태 + 수련 목표 + 비무 ──
            // ⚠⚠ **선택기보다 먼저 만든다** (2026-12-19 밟음). `MartialPicker` 는 생성자 끝에서
            //   `Refresh()` 를 부르고, 그것이 목록 첫 항목을 자동 선택해 **생성자 안에서 `onPick` 을
            //   호출한다**(`MartialPicker.cs:196` → `Pick` → `onPick`). 선택기를 먼저 만들면
            //   그 콜백이 `status` 가 아직 null 인 상태로 `Refresh()` 를 때려 **생성자 호출 줄에서
            //   `Compose` 가 통째로 중단된다** — 오른쪽 패널이 영영 안 생기고 이후 클릭마다 같은
            //   NRE 가 반복됐다(콘솔 12건).
            //   ⚠ `ScreenRouter` 가 같은 교훈을 이미 적어 뒀다 — *"화면 자리를 먼저 만든다"*.
            GameObject right = UiFactory.Panel(root, "Status", UiFactory.PanelFill);
            var rightRect = right.GetComponent<RectTransform>();
            rightRect.anchorMin = new Vector2(0, 0);
            rightRect.anchorMax = new Vector2(1, 1);
            rightRect.offsetMin = new Vector2(12 + PickerWidth + 12, 12);
            rightRect.offsetMax = new Vector2(-12, -12);

            Transform scroll = UiFactory.ScrollArea(right.transform, "StatusScroll", out ScrollRect unusedScroll);
            UiFactory.Stretch(scroll.parent.parent.gameObject);
            status = scroll;

            // ── 좌: 무공 선택기 (기존 부품 재사용 — 138종 필터가 이미 있다) ──
            GameObject left = UiFactory.Panel(root, "Picker", UiFactory.PanelFill);
            var leftRect = left.GetComponent<RectTransform>();
            leftRect.anchorMin = new Vector2(0, 0);
            leftRect.anchorMax = new Vector2(0, 1);
            leftRect.pivot = new Vector2(0, 0.5f);
            leftRect.offsetMin = new Vector2(12, 12);
            leftRect.offsetMax = new Vector2(12 + PickerWidth, -44);

            pickTitle = UiFactory.Label(root, "PickTitle", "", 14, UiFactory.InkDim);
            var titleRect = pickTitle.rectTransform;
            titleRect.anchorMin = new Vector2(0, 1);
            titleRect.anchorMax = new Vector2(0, 1);
            titleRect.pivot = new Vector2(0, 1);
            titleRect.offsetMin = new Vector2(12, -40);
            titleRect.offsetMax = new Vector2(12 + PickerWidth, -12);

            // ⚠ 선택기는 자기 패널을 스스로 채운다. 콜백만 넘긴다.
            // ⚠⚠ 2026-12-19 사용자 확정 *"성향·계층으로 제한해"* — 못 배우는 것은 **지우지 않고 잠근다**.
            var unusedPicker = new MartialPicker(left, OnPick, true, hero.LockReasonFor);

            // ⚠⚠ **여기서부터 사람의 클릭이다.** 위 생성자가 부른 자동 선택은 삼킨다 —
            //   아니면 **수련 탭에 들어올 때마다 목록 첫 무공이 저절로 장착되어** 내가 고른 것을
            //   덮어쓴다. 터지지만 않을 뿐 그쪽이 더 나쁘다.
            ready = true;

            Refresh();
        }

        private void OnPick(MartialArt art)
        {
            if (!ready || art == null || hero == null) return;

            // ⚠ 고른 무공의 종류가 곧 슬롯이다 — 장착은 종류당 1개다(정의서 §0-1).
            //   그래서 *"어느 칸에 넣을지"* 를 따로 묻지 않는다.
            hero.Learn(art);
            Refresh();
        }

        private void Refresh()
        {
            pickTitle.text = "무공을 고르면 그 종류의 칸에 장착된다 (공격·내공·경공 각 1개)";

            UiFactory.Clear(status);

            Head(hero.Name);
            Dim("성향 " + Describe.Alignment(hero.Alignment)
                + " · 주병 " + Describe.Weapon(hero.MainWeapon)
                + " · 지금까지 수련 " + hero.TotalSessions + "세션");

            DisciplineMastery mastery = hero.MainWeaponMastery;
            int weaponFull = DisciplineCurve.SessionsToMaster(hero.MainWeapon);
            Dim(Describe.Weapon(hero.MainWeapon) + " 숙달 " + mastery.Proficiency + "/100"
                + "  (수련 " + mastery.TrainingSessions + "/" + weaponFull + "세션)");

            Gap();
            Slot("공격", ArtKind.Attack, hero.Attack);
            Slot("내공", ArtKind.Internal, hero.Inner);
            Slot("경공", ArtKind.Movement, hero.Movement);

            Gap();
            if (hero.Attack != null)
            {
                Button spar = UiFactory.Row(status, "Spar", "비무한다", 16,
                    UiFactory.RowSelected, UiFactory.Ink, Spar, 38f);
                spar.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleCenter;
            }
            else
            {
                Dim("비무하려면 공격 무공이 있어야 한다.");
            }

            GameObject box = UiFactory.Panel(status, "Log", UiFactory.RowFill);
            UiFactory.VerticalStack(box, 8, 2f);
            logBox = box.transform;
        }

        /// <summary>한 칸(공격·내공·경공)과 그 칸의 수련 목표 버튼들.</summary>
        private void Slot(string title, ArtKind kind, LearnedArt art)
        {
            if (art == null)
            {
                Dim(title + " — 비어 있음");
                return;
            }

            Head(title + " · " + art.Art.Name
                 + "  " + MartialStage.Describe(art.Stage) + " (숙련 " + art.Proficiency + "/100)");

            GameObject row = UiFactory.HorizontalStrip(status, "Goals_" + title, 32f, 6f);

            GoalButton(row.transform, kind, TrainingGoalKind.NextStage, "다음 경지");
            GoalButton(row.transform, kind, TrainingGoalKind.ArtMastery, "무공 만숙");

            // ⚠ 주병 만숙은 **주병과 같은 유형의 공격 무공**에서만 뜻이 있다. 아니면 버튼을 내지 않는다 —
            //   눌러도 0 세션인 버튼을 보여 주면 그것이 거짓말이다.
            if (kind == ArtKind.Attack && art.Art.Discipline == hero.MainWeapon)
            {
                GoalButton(row.transform, kind, TrainingGoalKind.WeaponMastery, "주병 만숙");
            }
        }

        private void GoalButton(Transform parent, ArtKind kind, TrainingGoalKind goalKind, string label)
        {
            var goal = new TrainingGoal(kind, goalKind);
            int sessions = hero.SessionsNeeded(goal);

            string caption;
            if (sessions <= 0)
            {
                caption = label + " · 도달함";
            }
            else if (goalKind == TrainingGoalKind.WeaponMastery)
            {
                caption = label + " · " + sessions + "세션";
            }
            else
            {
                // ⚠⚠ 목표가 아니라 **실제로 닿을 경지**를 찍는다. 사파 5성이 6성이 되기 때문이다.
                caption = label + " · " + MartialStage.Describe(hero.StageAfter(goal))
                          + " · " + sessions + "세션";
            }

            Button b = UiFactory.Row(parent, "Goal_" + goalKind, caption, 13,
                sessions > 0 ? UiFactory.RowFill : UiFactory.Background,
                sessions > 0 ? UiFactory.Ink : UiFactory.InkDim,
                sessions > 0 ? (UnityEngine.Events.UnityAction)(() => Train(goal)) : null, 28f);

            b.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleCenter;
            LayoutHelp.Width(b.gameObject, 22 + caption.Length * 12);
        }

        private void Train(TrainingGoal goal)
        {
            hero.TrainTo(goal);
            Refresh();
        }

        /// <summary>
        /// **비무.** 같은 성향·같은 유형의 대전자를 **지금 내 경지에 맞춰** 세우고 한 판 붙인다.
        ///
        /// ⚠⚠ **상대는 제자도 NPC 도 아니다** — `Disciple`·`Npc` 가 0 파일이라 로스터가 없다.
        ///   그래서 **나 자신을 복제해** 상대로 세운다(<c>PlayerCharacter.MirrorOf</c>).
        ///   ⇒ *"내 수련이 전투에 실리는가"* 는 확인되지만 **문파·제자 경험은 아직 아니다.**
        ///
        /// ⚠ 난수는 <see cref="IRandomSource"/> 로만 뽑는다(프로젝트 §1-2). 씨앗을 매번 바꿔
        ///   같은 편성이라도 판마다 달라지게 한다 — 결정론이 필요한 것은 테스트이지 플레이가 아니다.
        /// </summary>
        private void Spar()
        {
            UiFactory.Clear(logBox);

            Combatant mine = hero.ToCombatant();

            // 상대는 나와 **똑같은 사람**이다 — 수련 차이가 아니라 **운**과 **조합**만 남긴다.
            // ⚠⚠ 2026-12-19 교정 — 여기서 CombatantBuilder.Build 를 쓰면 안 된다. 그것은 측정용이라
            //   능력치를 MaxLevel, 유형 숙달을 만숙으로 못박는다. 시작 능력치인 주인공과 붙이면
            //   체력 600 대 260 이 되어 **이길 수 없다**. Play 로 직접 돌려 보고 찾았다.
            Combatant foe = hero.MirrorOf("대련 상대");

            var rng = new XorShiftRandom((uint)(System.DateTime.Now.Ticks & 0x7FFFFFFF));
            CombatResult result = CombatResolver.Resolve(mine, foe, rng);

            var sb = new StringBuilder();
            sb.Append(result.WinnerName).Append(" 승 · ").Append(result.Turns).Append("턴")
              .Append(" · 내 체력 ").Append(result.AttackerHealthLeft)
              .Append(" · 상대 체력 ").Append(result.DefenderHealthLeft).Append('\n');

            for (int i = 0; i < result.Log.Count; i++) sb.Append(result.Log[i]).Append('\n');

            Text text = UiFactory.Label(logBox, "LogText", sb.ToString(), 13, UiFactory.InkDim);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        // ───────────────────────── 조각 ─────────────────────────

        private void Head(string text)
        {
            Text t = UiFactory.Label(status, "Head", text, 15, UiFactory.Ink,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            LayoutHelp.Height(t.gameObject, 24);
        }

        private void Dim(string text)
        {
            UiFactory.Label(status, "Dim", text, 13, UiFactory.InkDim);
        }

        private void Gap()
        {
            LayoutHelp.Height(UiFactory.Label(status, "Gap", "", 8, UiFactory.InkDim).gameObject, 8);
        }
    }
}
