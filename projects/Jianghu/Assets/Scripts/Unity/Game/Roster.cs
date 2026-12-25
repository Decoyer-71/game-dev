using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 누구를 볼지 고르는 얼굴 띠. 화면 왼쪽 끝에 서고, 얼굴을 누르거나 [Q] [E] 로 바로 갈아 본다.
    /// 인물 · 소지품 · 무공 · 동료 화면이 함께 쓴다. 자리가 언제나 같아 화면을 옮겨도 눈이 헤매지 않는다.
    /// </summary>
    internal static class Roster
    {
        /// <summary>띠의 너비. 이만큼은 화면마다 비워 둔다.</summary>
        public const float Wide = 64f;

        private const float Cell = 80f, Head = 30f;

        /// <summary>한 띠에 서는 얼굴의 수. 넘치면 끝 칸이 모두를 펼친다.</summary>
        private const int Most = 8;

        /// <summary>얼굴 띠를 세운다. 볼 사람이 하나뿐이면 놓지 않는다.</summary>
        /// <param name="all">늘어놓을 사람. 없으면 나와 동료 모두.</param>
        public static void Switch(GameApp app, Transform root, Trainee now, Action<Trainee> onPick, List<Trainee> all = null)
        {
            Transform old = root.Find("Roster");
            if (old != null)
            {
                old.name = "RosterGone";                     // 방금 누른 단추가 이 안에 있다. 그 자리에서 없애지 않고 감춰 둔다
                old.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(old.gameObject);
            }
            all ??= Trainee.All(app);
            if (all.Count < 2) return;

            // 지금 보는 사람이 뒤쪽에 있으면 띠의 끝에 세운다. 고른 얼굴은 언제나 보여야 한다.
            int at = all.FindIndex(now.Is);
            bool over = all.Count > Most;
            List<Trainee> shown = over ? all.GetRange(0, Most - 1) : all;
            if (over && at >= shown.Count) shown[shown.Count - 1] = all[at];

            int cells = shown.Count + (over ? 1 : 0);
            Transform strip = InkUi.Pin(InkUi.Group(root, "Roster"), 0f, 1f, 0, -116, Wide, cells * Cell + 2f * Head, 0f, 1f);
            Shard back = InkUi.Panel(strip, "Strip", 0.94f);                 // 흰 테가 없는 조각이라야 세 글자 이름이 묻히지 않는다
            InkUi.Place(back.gameObject, 0, 0, 1, 1, -12, 0, -6, 0);
            InkUi.PinKey(strip, "Q", 22f, 0.5f, 1f, 0, -18);
            InkUi.PinKey(strip, "E", 22f, 0.5f, 0f, 0, 18);
            for (int i = 0; i < shown.Count; i++)
            {
                Trainee each = shown[i];
                Face(strip, each, -Head - i * Cell, each.Is(now), () => { if (!each.Is(now)) onPick(each); });
            }
            if (over)
            {
                Button more = Spot(strip, "FaceMore", -Head - shown.Count * Cell, () => app.StartCoroutine(Choose(app, "누구를 볼까", all, now, onPick)));
                Text count = InkUi.Label(more.transform, "Count", "+" + (all.Count - shown.Count), 24, InkUi.Paper, TextAnchor.MiddleCenter, true);
                InkUi.Place(count.gameObject, 0, 0, 1, 1);
            }
            strip.gameObject.AddComponent<RosterKeys>().Bind(root, step => onPick(all[(at + step + all.Count) % all.Count]));
        }

        private static Button Spot(Transform strip, string name, float y, Action act)
        {
            Image spot = InkUi.Fill(strip, name, Color.clear, true);
            InkUi.Pin(spot.gameObject, 0f, 1f, 0, y, Wide, Cell, 0f, 1f);
            var button = spot.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => { Sound.Play("page", 0.8f); act(); });
            return button;
        }

        private static void Face(Transform strip, Trainee who, float y, bool here, Action act)
        {
            Button spot = Spot(strip, "Face " + who.Name, y, act);
            if (here)
            {
                Shard lit = Shard.Make(spot.transform, "Here", Cut.Tile, 1f);
                lit.raycastTarget = false;
                InkUi.Place(lit.gameObject, 0, 0, 1, 1, -8, 1, -6, 1);
            }
            Gem.Set(spot.transform, "Face", who.Look, who.Name, here ? 56f : 48f, here ? InkUi.Gold : InkUi.Faint, Wide * 0.5f, 49f);
            Text name = InkUi.Label(spot.transform, "Name", who.Name, who.Name.Length > 2 ? 17 : 18, here ? InkUi.Paper : InkUi.Faint, TextAnchor.MiddleCenter, true);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(name.gameObject, 0.5f, 0f, 0, 2, Wide, 22, 0.5f, 0f);
        }

        /// <summary>사람을 늘어놓고 하나를 고르게 한다.</summary>
        public static IEnumerator Choose(GameApp app, string title, List<Trainee> all, Trainee now, Action<Trainee> onPick)
        {
            const int across = 3;
            const float wide = 372f, tall = 164f;
            var board = new RosterBoard(app, title);
            Trainee picked = null;
            for (int i = 0; i < all.Count; i++)
            {
                Trainee each = all[i];
                Button card = InkUi.Button(board.Rows, "Who " + each.Name, "", 24, () => { picked = each; board.Done = true; }, each.Is(now));
                InkUi.Pin(card.gameObject, 0f, 1f, 10 + i % across * (wide + 14f), -10 - i / across * (tall + 14f), wide, tall, 0f, 1f);
                Gem.Set(card.transform, "Face", each.Look, each.Name, 104f, InkUi.Gold, 78f, tall * 0.5f);
                Line(card.transform, "Name", each.Name, 28, InkUi.Paper, 92f);
                Line(card.transform, "School", each.SchoolName(), 21, InkUi.Faint, 56f);
                Line(card.transform, "Depth", "레벨 " + each.Body.Level + "   심득 " + each.Body.Lore, 21, InkUi.Gold, 24f);
            }
            board.Rows.sizeDelta = new Vector2(0f, (all.Count + across - 1) / across * (tall + 14f) + 20f);
            yield return board.Run();
            board.Close();
            if (picked != null) onPick(picked);
        }

        private static void Line(Transform card, string name, string word, int size, Color color, float y)
        {
            Text text = InkUi.Label(card, name, word, size, color, TextAnchor.MiddleLeft, name == "Name");
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(text.gameObject, 0f, 0f, 144, y, 210, size + 12, 0f, 0f);
        }

        private sealed class RosterBoard : GameScreen
        {
            public readonly RectTransform Rows;
            public bool Done;

            public RosterBoard(GameApp app, string title) : base(app, "RosterBoard")
            {
                InkUi.Place(InkUi.Fill(Root, "Dim", new Color(0.02f, 0.02f, 0.025f, 0.93f), true).gameObject, 0, 0, 1, 1);
                InkUi.Heading(Root, title);
                Button close = InkUi.Button(Root, "CloseRoster", "닫기", 24, () => Done = true);
                InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
                Rows = InkUi.Scroll(InkUi.Place(InkUi.Group(Root, "People"), 0, 0, 1, 1, 170, 60, 170, 170), "Rows");
            }

            public IEnumerator Run()
            {
                yield return null;
                while (!Done && !Dismissed()) yield return null;
            }
        }
    }

    /// <summary>얼굴 띠의 글쇠. 그 화면이 맨 위에 있을 때만 듣는다.</summary>
    internal sealed class RosterKeys : MonoBehaviour
    {
        private Transform screen;
        private Action<int> turn;

        public void Bind(Transform root, Action<int> onTurn) { screen = root; turn = onTurn; }

        private void Update()
        {
            if (screen.GetSiblingIndex() != screen.parent.childCount - 1) return;
            int step = Press.Down(KeyCode.Q) ? -1 : Press.Down(KeyCode.E) ? 1 : 0;
            if (step == 0) return;
            Sound.Play("page", 0.8f);
            turn(step);
        }
    }
}
