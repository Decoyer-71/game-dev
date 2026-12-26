using System.Collections;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>저장 한 칸을 지우거나 불러오기 전에 한 번 더 묻는 판. 어느 저장인지 얼굴 · 레벨 · 날짜로 보여 준다.</summary>
    internal sealed class SlotBox : GameScreen
    {
        private bool done;

        /// <summary>그러겠다고 했는가.</summary>
        public bool Agreed { get; private set; }

        /// <param name="state">그 칸에 적힌 여정. 읽을 수 없는 기록이면 null.</param>
        /// <param name="act">하려는 일의 이름. 단추에도 그대로 적힌다.</param>
        /// <param name="warning">하고 나면 잃는 것.</param>
        public SlotBox(GameApp app, int slot, JourneyState state, string title, string act, string warning) : base(app, "SlotBox")
        {
            InkUi.Place(InkUi.Fill(Root, "Dim", new Color(0.02f, 0.02f, 0.025f, 0.72f), true).gameObject, 0, 0, 1, 1);
            Image card = InkUi.Panel(Root, "Card", 0.98f, Cut.Slab);
            InkUi.Pin(card.gameObject, 0.5f, 0.5f, 0, 0, 720, 400);
            Text head = InkUi.Label(card.transform, "Title", title, 36, InkUi.Gold, TextAnchor.MiddleCenter, true);
            InkUi.Pin(head.gameObject, 0.5f, 1f, 0, -22, 600, 52, 0.5f, 1f);

            Transform about = InkUi.Pin(InkUi.Group(card.transform, "About"), 0.5f, 1f, 0, -88, 560, 118, 0.5f, 1f);
            if (state == null)
            {
                Text none = InkUi.Label(about, "None", "읽을 수 없는 기록", 27, InkUi.Faint, TextAnchor.MiddleCenter);
                InkUi.Place(none.gameObject, 0, 0, 1, 1);
            }
            else
            {
                Gem.Set(about, "Face", app.Library.HeroOf(state).LookIn(state), state.HeroName, 112f, InkUi.Gold, 66f, 59f);
                Text name = InkUi.Label(about, "Name", state.HeroName, 30, InkUi.Paper, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, 150, -2, 160, 42, 0f, 1f);
                Text where = InkUi.Label(about, "Where", state.Place, 24, InkUi.Jade, TextAnchor.MiddleRight, true);
                InkUi.Pin(where.gameObject, 1f, 1f, 0, -2, 240, 42, 1f, 1f);
                float x = InkUi.Chip(about, "레벨 " + state.Level, 152f, 36f, InkUi.Gold, 32f);
                InkUi.Chip(about, state.Day + "일째", x, 36f, InkUi.Paper, 32f);
                Text when = InkUi.Label(about, "When", (JourneySlots.IsAuto(slot) ? "자동 저장" : "직접 저장 " + Numbers.Of(slot)) + "   " + JourneySlots.WhenOf(slot), 21, InkUi.Faint);
                InkUi.Pin(when.gameObject, 0f, 0f, 152, 0, 408, 32, 0f, 0f);
            }
            Text loss = InkUi.Label(card.transform, "Loss", warning, 23, new Color(1f, 0.55f, 0.46f), TextAnchor.MiddleCenter, true);
            InkUi.Pin(loss.gameObject, 0.5f, 1f, 0, -224, 640, 36, 0.5f, 1f);

            // 자판으로 먼저 짚이는 것은 그만두기다
            Button no = InkUi.Button(card.transform, "Refuse", "그만두기", 27, () => done = true, true);
            InkUi.Pin(no.gameObject, 0.5f, 0f, 130, 34, 236, 70, 0.5f, 0f);
            Button yes = InkUi.Button(card.transform, "Agree", act, 27, () => { Agreed = true; done = true; });
            InkUi.Pin(yes.gameObject, 0.5f, 0f, -130, 34, 236, 70, 0.5f, 0f);
            InkUi.PinKey(no.transform, "esc", 24f, 1f, 1f, -8, 4, 1f, 0.5f);
        }

        /// <summary>[Space] 로는 아무것도 지워지지 않는다. 단추를 짚어야 한다.</summary>
        public IEnumerator Run()
        {
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            yield return null;
            while (!done && !Dismissed()) yield return null;
        }
    }
}
