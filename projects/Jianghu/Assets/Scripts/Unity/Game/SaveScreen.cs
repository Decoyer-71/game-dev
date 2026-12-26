using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>저장 목록. 여정 중에는 적고 불러오며, 표지에서는 불러오기만 한다. 덮어쓰기는 한 번 더 눌러야 된다.</summary>
    internal sealed class SaveScreen : GameScreen, IVisit
    {
        private readonly bool writing;
        private readonly Transform body;
        private int sure = -1;
        private bool done;

        /// <summary>불러오기로 고른 여정. 고르지 않았으면 null.</summary>
        public JourneyState Loaded { get; private set; }

        public SaveScreen(GameApp app, bool writing) : base(app, "Saves")
        {
            this.writing = writing;
            InkUi.Page(Root);
            InkUi.Heading(Root, writing ? "저장 목록" : "불러오기");
            Button close = InkUi.Button(Root, "CloseSaves", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            Image back = InkUi.Panel(Root, "List", 1f, Cut.Paper);
            InkUi.Place(back.gameObject, 0, 0, 1, 1, 60, 40, 60, 116);
            body = back.transform;
            Refresh();
        }

        private void Refresh()
        {
            UiFactory.Clear(body);
            RectTransform rows = InkUi.Scroll(body, "Rows");
            float y = -10f;
            if (JourneySlots.Has(0))
            {
                Head(rows, "자동 저장", ref y);
                Row(rows, 0, y);
                y -= 104f;
            }
            Head(rows, "직접 저장", ref y);
            for (int slot = 1; slot <= JourneySlots.Count; slot++) { Row(rows, slot, y); y -= 104f; }
            rows.sizeDelta = new Vector2(0f, -y + 10f);
        }

        private static void Head(Transform rows, string word, ref float y)
        {
            Text head = InkUi.Label(rows, "Head", word, 27, InkUi.Bronze, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 34, y, 400, 44, 0f, 1f);
            y -= 50f;
        }

        private void Row(Transform parent, int slot, float y)
        {
            JourneyState state = JourneySlots.Read(slot, App.Library);
            Image row = InkUi.Panel(parent, "Slot" + slot, 0.94f, Cut.Slab);
            InkUi.Place(row.gameObject, 0, 1, 1, 1, 26, y - 96, 30, -y);
            Text index = InkUi.Label(row.transform, "Index", JourneySlots.IsAuto(slot) ? "자동" : Numbers.Of(slot), 27, InkUi.Gold, TextAnchor.MiddleCenter, true);
            InkUi.Pin(index.gameObject, 0f, 0.5f, 30, 0, 90, 60, 0f, 0.5f);
            if (state == null)
            {
                Text none = InkUi.Label(row.transform, "None", JourneySlots.Has(slot) ? "읽을 수 없는 기록" : "빈 자리", 25, InkUi.Faint);
                InkUi.Pin(none.gameObject, 0f, 0.5f, 226, 0, 400, 50, 0f, 0.5f);
            }
            else
            {
                Gem.Set(row.transform, "Face", App.Library.HeroOf(state).LookIn(state), state.HeroName, 78f, InkUi.Gold, 170f, 48f);
                Text name = InkUi.Label(row.transform, "Name", state.HeroName, 28, InkUi.Paper, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, 226, -10, 250, 40, 0f, 1f);
                Text where = InkUi.Label(row.transform, "Where", state.Place, 24, InkUi.Jade);
                InkUi.Pin(where.gameObject, 0f, 0f, 226, 8, 330, 38, 0f, 0f);
                float x = 540f;
                x = InkUi.Chip(row.transform, "레벨 " + state.Level, x, 12f, InkUi.Gold, 32f);
                x = InkUi.Chip(row.transform, state.Day + "일째", x, 12f, InkUi.Paper, 32f);
                InkUi.Pin(Relics.Show(row.transform, "Coin", RelicKind.Coin, 0).gameObject, 0f, 0f, x + 8f, 11, 34, 34, 0f, 0f);
                Text purse = InkUi.Label(row.transform, "Purse", state.Silver.ToString(), 25, InkUi.Gold, TextAnchor.MiddleLeft, true);
                InkUi.Pin(purse.gameObject, 0f, 0f, x + 48f, 10, 120, 36, 0f, 0f);
                Text when = InkUi.Label(row.transform, "When", JourneySlots.WhenOf(slot), 22, InkUi.Faint, TextAnchor.MiddleLeft);
                InkUi.Pin(when.gameObject, 0f, 0f, 544, 49, 300, 36, 0f, 0f);
            }

            if (state != null) Act(row.transform, "Load" + slot, "불러오기", -30f, () => { Loaded = state; done = true; }, !writing);
            if (!writing || JourneySlots.IsAuto(slot)) return;
            bool asking = sure == slot;
            Act(row.transform, "Write" + slot, asking ? "덮어쓰기" : "저장", state != null ? -214f : -30f, () =>
            {
                if (JourneySlots.Has(slot) && !asking) { sure = slot; Refresh(); return; }
                sure = -1;
                JourneySlots.Write(slot, App.State);
                App.Announce(new[] { "저장 완료" });
                Refresh();
            }, true);
        }

        private static void Act(Transform row, string name, string label, float x, UnityEngine.Events.UnityAction act, bool strong)
        {
            Button button = InkUi.Button(row, name, label, 23, act, strong);
            InkUi.Pin(button.gameObject, 1f, 0.5f, x, 0, 172, 58, 1f, 0.5f);
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !Dismissed(KeyCode.K)) yield return null;
        }
    }

    /// <summary>보고서처럼 보이지 않게 숫자를 한자로 적는다.</summary>
    internal static class Numbers
    {
        private const string Digits = "一二三四五六七八九";

        public static string Of(int number)
        {
            int tens = number / 10, ones = number % 10;
            return (tens > 1 ? Digits[tens - 1].ToString() : "") + (tens > 0 ? "十" : "") + (ones > 0 ? Digits[ones - 1].ToString() : "");
        }
    }
}
