using System.Collections;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>소지품. 쓰거나, 누군가에게 줄 것을 고른다.</summary>
    internal sealed class GoodsScreen : GameScreen, IVisit
    {
        private readonly Passerby friend;
        private readonly Transform panel;
        private readonly Text state;
        private bool done;

        /// <param name="friend">선물을 받을 사람. 없으면 소지품을 살핀다.</param>
        public GoodsScreen(GameApp app, Passerby friend = null) : base(app, "Pack")
        {
            this.friend = friend;
            Image dim = InkUi.Fill(Root, "Dim", new Color(0.025f, 0.04f, 0.09f, 0.62f), true);
            InkUi.Place(dim.gameObject, 0, 0, 1, 1);
            Text title = InkUi.Label(Root, "Title", friend == null ? "소지품" : friend.BondName + "에게 줄 선물", 46, InkUi.Gold, TextAnchor.MiddleLeft, true).Outlined();
            InkUi.Pin(title.gameObject, 0f, 1f, 278, -22, 700, 64, 0f, 1f);
            state = InkUi.Label(Root, "State", "", 26, InkUi.Paper, TextAnchor.MiddleRight).Outlined();
            InkUi.Pin(state.gameObject, 1f, 1f, -478, -34, 400, 56, 1f, 1f);
            Button close = InkUi.Button(Root, "ClosePack", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -260, -34, 180, 56, 1f, 1f);
            Image back = InkUi.Panel(Root, "List", InkUi.InkSoft, "Jade");
            InkUi.Place(back.gameObject, 0, 0, 1, 1, 260, 40, 260, 116);
            panel = back.transform;
            Refresh();
        }

        /// <summary>지닌 물건이 하나라도 있는가.</summary>
        public static bool Any(GameApp app)
        {
            foreach (Goods each in app.Library.Goods.Values) if (app.State.CountOf(each) > 0) return true;
            return false;
        }

        private void Refresh()
        {
            JourneyState hero = App.State;
            state.text = "내상 " + hero.Injury + "%   ·   은전 " + hero.Silver;
            UiFactory.Clear(panel);
            RectTransform rows = InkUi.Scroll(panel, "Goods");
            float y = -12f;
            foreach (Goods each in App.Library.Goods.Values)
            {
                Goods goods = each;
                int count = hero.CountOf(goods);
                if (count == 0) continue;
                Line(rows, goods, count, y);
                if (friend != null) Act(rows, "Give " + goods.Name, "선물", y, true, () => Give(goods));
                else if (goods.Heals > 0) Act(rows, "Use " + goods.Name, "사용", y, hero.CanUse(goods), () => Use(goods));
                y -= 104f;
            }
            if (y > -20f)
            {
                Text none = InkUi.Label(rows, "None", "지닌 물건 없음", 26, InkUi.Faint, TextAnchor.UpperCenter);
                InkUi.Place(none.gameObject, 0, 1, 1, 1, 0, -100, 0, 40);
            }
            rows.sizeDelta = new Vector2(0f, -y + 12f);
        }

        internal static void Line(Transform rows, Goods goods, int count, float y)
        {
            Text name = InkUi.Label(rows, "Name", goods.Name + (count > 0 ? "  ×" + count : "") + (goods.Heals > 0 ? "   내상 -" + goods.Heals + "%" : ""), 27, InkUi.Paper, TextAnchor.MiddleLeft, true);
            InkUi.Pin(name.gameObject, 0f, 1f, 36, y - 6, 640, 38, 0f, 1f);
            Text about = InkUi.Label(rows, "About", goods.About, 21, InkUi.Faint, TextAnchor.UpperLeft);
            InkUi.Pin(about.gameObject, 0f, 1f, 36, y - 48, 760, 44, 0f, 1f);
        }

        internal static void Act(Transform rows, string name, string label, float y, bool open, UnityEngine.Events.UnityAction act)
        {
            Button button = InkUi.Button(rows, name, label, 24, act, true);
            InkUi.Pin(button.gameObject, 1f, 1f, -44, y - 14, 170, 58, 1f, 1f);
            button.interactable = open;
        }

        private void Use(Goods goods)
        {
            App.State.Use(goods);
            Sound.Play("heal", 0.6f);
            App.Announce(new[] { goods.Name + " 사용 — 내상 " + App.State.Injury + "%" });
            Refresh();
        }

        private void Give(Goods goods)
        {
            int gain = Bond.Gift(App.State, friend, goods);
            Sound.Play("pick");
            App.Announce(new[] { gain >= Bond.FavoriteGain ? goods.Name + " — 무척 반가운 기색" : goods.Name + " — 고마운 기색", FolkTalk.BondLine(App.State, friend) });
            done = true;
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !Input.GetKeyDown(KeyCode.Escape) && !(friend == null && Input.GetKeyDown(KeyCode.I))) yield return null;
        }
    }
}
