using System.Collections;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>소지품. 쓰거나, 누군가에게 줄 것을 고른다.</summary>
    internal sealed class GoodsScreen : GameScreen, IPack
    {
        private readonly Passerby friend;
        private readonly Transform panel;
        private readonly Text state;
        private bool done;

        public bool Turned { get; private set; }

        /// <param name="friend">선물을 받을 사람. 없으면 소지품을 살핀다.</param>
        public GoodsScreen(GameApp app, Passerby friend = null) : base(app, "Pack")
        {
            this.friend = friend;
            InkUi.Page(Root);
            InkUi.Heading(Root, friend == null ? "소지품" : friend.BondName + "에게 줄 선물", friend == null ? 34f : 234f);
            state = InkUi.Label(Root, "State", "", 26, InkUi.Paper, TextAnchor.MiddleRight);
            InkUi.Pin(state.gameObject, 1f, 1f, friend == null ? -262 : -462, -34, 560, 56, 1f, 1f);
            Button close = InkUi.Button(Root, "ClosePack", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, friend == null ? -60 : -260, -34, 180, 56, 1f, 1f);
            if (friend == null) GearView.Tabs(Root, false, () => Turned = done = true);
            Image back = InkUi.Panel(Root, "List", 1f, Cut.Paper);
            InkUi.Place(back.gameObject, 0, 0, 1, 1, 260, 40, 260, 116);
            panel = back.transform;
            Refresh();
        }

        /// <summary>지닌 물건이 하나라도 있는가.</summary>
        public static bool Any(GameApp app)
        {
            foreach (Goods each in app.Library.Goods.Values) if (app.State.CountOf(each) > 0) return true;
            return app.State.KeptBooks().Count > 0;
        }

        private void Refresh()
        {
            JourneyState hero = App.State;
            state.text = "체력 " + hero.Vigor + "%   ·   내상 " + hero.Injury + "%   ·   은전 " + hero.Silver;
            UiFactory.Clear(panel);
            RectTransform rows = InkUi.Scroll(panel, "Goods");
            float y = -12f;
            foreach (Goods each in App.Library.Goods.Values)
            {
                Goods goods = each;
                int count = hero.CountOf(goods);
                if (count == 0 || friend != null && (hero.IsLocked(goods) || goods.Name == StoryLibrary.EchoKeyName)) continue;          // 잠근 것과 만상비의 열쇠는 선물하지 않는다
                Line(rows, goods, count, y);
                if (friend != null) Act(rows, "Give " + goods.Name, "선물", y, true, () => Give(goods));
                else if (goods.Heals > 0) Act(rows, "Use " + goods.Name, "사용", y, hero.CanUse(goods), () => Use(goods));
                if (friend == null) Bolt(rows, goods, y);
                y -= 104f;
            }
            if (friend == null) foreach ((MartialArt art, int stage) in hero.KeptBooks())
            {
                Text name = InkUi.Label(rows, "Book", art.Name + " 서책   " + stage + "성", 27, InkUi.Black, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, 132, y - 6, 640, 38, 0f, 1f);
                Icon(rows, "무공서책", y);
                Text about = InkUi.Label(rows, "About", art.School + "의 무공. 그 문파의 동료를 영입하면 바로 습득", 21, InkUi.Ash, TextAnchor.UpperLeft);
                InkUi.Pin(about.gameObject, 0f, 1f, 132, y - 48, 700, 44, 0f, 1f);
                y -= 104f;
            }
            if (y > -20f)
            {
                Text none = InkUi.Label(rows, "None", "지닌 물건 없음", 26, InkUi.Ash, TextAnchor.UpperCenter);
                InkUi.Place(none.gameObject, 0, 1, 1, 1, 0, -100, 0, 40);
            }
            rows.sizeDelta = new Vector2(0f, -y + 12f);
        }

        internal static void Line(Transform rows, Goods goods, int count, float y, float room = 700f)
        {
            Text name = InkUi.Label(rows, "Name", goods.Name + (count > 0 ? "  ×" + count : "") + (goods.Heals > 0 ? "   내상 -" + goods.Heals + "%  ·  체력 +" + Mathf.Min(99, goods.Heals * JourneyState.VigorPerHeal) + "%" : ""), 27, InkUi.Black, TextAnchor.MiddleLeft, true);
            InkUi.Pin(name.gameObject, 0f, 1f, 132, y - 6, 640, 38, 0f, 1f);
            name.Fit(room);
            Icon(rows, goods.Name, y);
            Text about = InkUi.Label(rows, "About", goods.About, 21, InkUi.Ash, TextAnchor.UpperLeft);
            InkUi.Pin(about.gameObject, 0f, 1f, 132, y - 48, room, 44, 0f, 1f);
        }

        /// <summary>물건의 그림 — <c>Resources/Goods/&lt;이름&gt;.png</c>. 없으면 비워 둔다.</summary>
        internal static void Icon(Transform rows, string name, float y)
        {
            Texture2D drawn = Resources.Load<Texture2D>("Goods/" + name);
            if (drawn == null) return;
            RawImage icon = InkUi.Picture(rows, "Icon " + name, drawn);
            InkUi.Pin(icon.gameObject, 0f, 1f, 30, y - 4, 86, 86, 0f, 1f);
        }

        internal static Button Act(Transform rows, string name, string label, float y, bool open, UnityEngine.Events.UnityAction act)
        {
            Button button = InkUi.Button(rows, name, label, 24, act, true);
            InkUi.Pin(button.gameObject, 1f, 1f, -44, y - 14, 170, 58, 1f, 1f);
            button.interactable = open;
            return button;
        }

        /// <summary>자물쇠. 채우면 팔거나 선물하는 자리에서 빠진다.</summary>
        private void Bolt(Transform rows, Goods goods, float y)
        {
            bool on = App.State.IsLocked(goods);
            Button lockUp = InkUi.IconButton(rows, "Lock " + goods.Name, Glyph.Sealed, "", on ? "잠금 해제" : "잠금", 54f, () =>
            {
                App.State.Lock(goods, !on);
                Sound.Play(on ? "cancel" : "clang", 0.5f);
                Refresh();
            });
            InkUi.Pin(lockUp.gameObject, 1f, 1f, -258, y - 43, 54, 54);
            if (!on) lockUp.gameObject.AddComponent<CanvasGroup>().alpha = 0.32f;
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
            while (!done && !Dismissed(friend == null ? KeyCode.I : KeyCode.None)) { if (friend == null && Press.Down(KeyCode.Tab)) { Sound.Play("page", 0.8f); Turned = done = true; } yield return null; }
        }
    }
}
