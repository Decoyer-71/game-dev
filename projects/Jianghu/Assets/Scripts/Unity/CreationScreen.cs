using System.Text;
using Jianghu.Core.Characters;
using Jianghu.Core.Martial;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity
{
    /// <summary>
    /// **입문 화면** — 성향과 주병을 고른다.
    ///
    /// ⚠⚠ **이 화면의 목적은 하나다: 고르기 전에 무엇이 달라지는지 숫자로 보여 주는 것.**
    ///   성향은 이 게임에서 *"조금 센 쪽/약한 쪽"* 이 아니라 **곡선의 모양 자체가 다르다**
    ///   (정파 선형 · 사파 제곱근 · 마도 25숙련 계단). 그런데 그 차이는 **수십 세션을 쓴 뒤에야**
    ///   드러나므로, 안 보여 주면 플레이어는 **뭘 고르는지 모르는 채로 고른다.**
    ///   ⇒ 그래서 여기서는 **수치를 숨기지 않는다.**
    ///
    /// ⚠ 숫자는 전부 Core 에서 읽는다 — <see cref="AlignmentCurve"/> · <see cref="DisciplineCurve"/>.
    ///   **이 파일에 상수를 베껴 적지 않는다**(프로젝트 §4 지뢰: 값을 박으면 상수가 움직여도 화면이 옛말을 한다).
    /// </summary>
    internal sealed class CreationScreen : MonoBehaviour
    {
        private static readonly Alignment[] Alignments =
        {
            Alignment.Orthodox, Alignment.Unorthodox, Alignment.Demonic,
        };

        /// <summary>⚠ 내공·경공은 무기가 아니므로 주병 후보가 아니다(<see cref="PlayerCharacter"/> 가 거부한다).</summary>
        private static readonly Discipline[] Weapons =
        {
            Discipline.Spear, Discipline.Fist, Discipline.Dagger, Discipline.Blade, Discipline.Sword,
        };

        private Alignment alignment = Alignment.Orthodox;
        private Discipline weapon = Discipline.Sword;

        private Transform detail;
        private readonly Button[] alignButtons = new Button[Alignments.Length];
        private readonly Button[] weaponButtons = new Button[Weapons.Length];

        public static void Build(Transform parent)
        {
            GameObject root = UiFactory.Panel(parent, "CreationScreen", UiFactory.Background);
            UiFactory.Stretch(root);
            root.AddComponent<CreationScreen>().Compose(root.transform);
        }

        private void Compose(Transform root)
        {
            UiFactory.VerticalStack(root.gameObject, 12, 8f);

            UiFactory.Label(root, "Title", "입문", 22, UiFactory.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            LayoutHelp.Height(root.GetChild(root.childCount - 1).gameObject, 30);

            UiFactory.Label(root, "Hint",
                "성향과 주병을 고른다. 둘 다 회차 내내 따라오고, 성향은 성장 곡선의 모양 자체를 바꾼다.",
                13, UiFactory.InkDim);

            Section(root, "성향");
            GameObject alignRow = UiFactory.HorizontalStrip(root, "Alignments", 34f, 6f);
            for (int i = 0; i < Alignments.Length; i++)
            {
                int index = i;
                string label = Describe.Alignment(Alignments[i]);
                Button b = UiFactory.Row(alignRow.transform, "Align" + i, label, 15,
                    UiFactory.RowFill, UiFactory.Ink, () => PickAlignment(index), 30f);
                b.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleCenter;
                LayoutHelp.Width(b.gameObject, 110);
                alignButtons[i] = b;
            }

            Section(root, "주병");
            GameObject weaponRow = UiFactory.HorizontalStrip(root, "Weapons", 34f, 6f);
            for (int i = 0; i < Weapons.Length; i++)
            {
                int index = i;
                string label = Describe.Weapon(Weapons[i]);
                Button b = UiFactory.Row(weaponRow.transform, "Weapon" + i, label, 15,
                    UiFactory.RowFill, UiFactory.Ink, () => PickWeapon(index), 30f);
                b.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleCenter;
                LayoutHelp.Width(b.gameObject, 76);
                weaponButtons[i] = b;
            }

            Section(root, "고른 것이 무엇을 뜻하는가");
            GameObject panel = UiFactory.Panel(root, "Detail", UiFactory.PanelFill);
            UiFactory.VerticalStack(panel, 10, 4f);
            LayoutHelp.Flexible(panel);
            detail = panel.transform;

            Button enter = UiFactory.Row(root, "Enter", "이 사람으로 입문한다", 16,
                UiFactory.RowSelected, UiFactory.Ink, Enter, 40f);
            enter.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleCenter;

            Refresh();
        }

        private static void Section(Transform parent, string title)
        {
            Text t = UiFactory.Label(parent, "Section_" + title, title, 14,
                UiFactory.InkDim, TextAnchor.MiddleLeft, FontStyle.Bold);
            LayoutHelp.Height(t.gameObject, 22);
        }

        private void PickAlignment(int index)
        {
            alignment = Alignments[index];
            Refresh();
        }

        private void PickWeapon(int index)
        {
            weapon = Weapons[index];
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < alignButtons.Length; i++)
            {
                alignButtons[i].GetComponent<Image>().color =
                    Alignments[i] == alignment ? UiFactory.RowSelected : UiFactory.RowFill;
            }

            for (int i = 0; i < weaponButtons.Length; i++)
            {
                weaponButtons[i].GetComponent<Image>().color =
                    Weapons[i] == weapon ? UiFactory.RowSelected : UiFactory.RowFill;
            }

            UiFactory.Clear(detail);

            int artSessions = AlignmentCurve.SessionsToMaster(alignment);
            int weaponSessions = DisciplineCurve.SessionsToMaster(weapon);

            Line(Describe.Alignment(alignment) + " — " + AlignmentShape(alignment), UiFactory.Ink);
            Line("무공 하나를 10성까지: 수련 " + artSessions + "세션", UiFactory.InkDim);
            Line(Describe.Weapon(weapon) + " 숙달 만숙까지: 수련 " + weaponSessions + "세션", UiFactory.InkDim);

            // ⭐⭐ 2026-12-17 확정(*"함께 올려야지"*)의 파급을 **그 자리에서** 보여 준다.
            //   이것을 안 보여 주면 플레이어는 창과 검을 같은 것으로 여기고 고른다.
            int extra = weaponSessions - artSessions;
            if (extra <= 0)
            {
                Line("⇒ 무공을 10성까지 올리는 동안 주병 숙달이 먼저 찬다. 주병에 더 들 세션이 없다.",
                    UiFactory.Gain);
            }
            else
            {
                Line("⇒ 무공을 10성까지 올려도 주병 숙달에 " + extra + "세션이 더 든다.", UiFactory.Loss);
            }

            Line("", UiFactory.InkDim);
            Line(PowerShape(alignment), UiFactory.InkDim);
        }

        private void Line(string text, Color color)
        {
            UiFactory.Label(detail, "Line", text, 14, color);
        }

        private void Enter()
        {
            GameSession.Begin(new PlayerCharacter(HeroName(alignment, weapon), alignment, weapon));
            ScreenRouter.Current.GoToTraining();
        }

        // ───────────────────────── 문구 ─────────────────────────

        /// <summary>⚠ 이름은 임시다 — 작명 규칙이 아직 없다(인물명 설계 문서 0건).</summary>
        private static string HeroName(Alignment alignment, Discipline weapon)
        {
            return Describe.Alignment(alignment) + " " + Describe.Weapon(weapon) + "객";
        }

        /// <summary>⚠ 학습률은 Core 에서 읽는다. 문구만 여기 있다.</summary>
        private static string AlignmentShape(Alignment alignment)
        {
            var sb = new StringBuilder();
            sb.Append("수련 1세션당 숙련 ").Append(AlignmentCurve.LearningRate(alignment).ToString("0.00"));
            return sb.ToString();
        }

        /// <summary>
        /// **위력 곡선의 모양.** ⚠⚠ 숙련이 선형이어도 **위력은 성향마다 모양이 다르다**
        ///   (`AlignmentCurve.PowerMultiplier`). 이것을 안 보여 주면 *"마도는 초반에 약하다"* 가
        ///   **버그로 오해된다** — 코드 주석이 *"버그가 아니라 설계다"* 라고 적어 둔 바로 그것이다.
        /// </summary>
        private static string PowerShape(Alignment alignment)
        {
            switch (alignment)
            {
                case Alignment.Orthodox:
                    return "위력은 숙련에 비례해 꾸준히 오른다. 예측이 쉽다.";
                case Alignment.Unorthodox:
                    return "위력이 초반에 급히 오르고 갈수록 완만해진다. 다만 8성부터 숙련이 5배 느려지고, 만숙 고점이 가장 낮다.";
                case Alignment.Demonic:
                    return "위력이 숙련 25마다 계단으로 뛴다. 숙련 24까지는 정파보다도 약하다 — 첫 계단까지 가는 비용이 마도가 치르는 대가다.";
                default:
                    return string.Empty;
            }
        }
    }
}
