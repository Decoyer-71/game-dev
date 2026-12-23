using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>병기점 — 왼쪽은 파는 것, 오른쪽은 지닌 것.</summary>
    internal sealed class ShopScreen : GameScreen, IVisit
    {
        private readonly Place place;
        private readonly Transform wares, owned;
        private readonly Text purse;
        private bool done;

        public ShopScreen(GameApp app, Place place) : base(app, "ShopRoom")
        {
            this.place = place;
            Image dim = InkUi.Fill(Root, "Dim", new Color(0.025f, 0.04f, 0.09f, 0.62f), true);
            InkUi.Place(dim.gameObject, 0, 0, 1, 1);
            Text title = InkUi.Label(Root, "Title", place.ShopName, 46, InkUi.Gold, TextAnchor.MiddleLeft, true).Outlined();
            InkUi.Pin(title.gameObject, 0f, 1f, 78, -22, 400, 64, 0f, 1f);
            purse = InkUi.Label(Root, "Purse", "", 28, InkUi.Gold, TextAnchor.MiddleRight, true).Outlined();
            InkUi.Pin(purse.gameObject, 1f, 1f, -270, -34, 300, 56, 1f, 1f);

            Image left = InkUi.Panel(Root, "Wares", InkUi.InkSoft, "Jade");
            InkUi.Place(left.gameObject, 0, 0, 0.62f, 1, 60, 40, 10, 116);
            wares = InkUi.Group(left.transform, "Rows").transform;
            Image right = InkUi.Panel(Root, "Owned", InkUi.Ink);
            InkUi.Place(right.gameObject, 0.62f, 0, 1, 1, 10, 40, 60, 116);
            owned = InkUi.Group(right.transform, "Rows").transform;
            Button close = InkUi.Button(Root, "CloseShop", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            Refresh();
        }

        private void Refresh()
        {
            JourneyState state = App.State;
            purse.text = "은전 " + state.Silver;
            UiFactory.Clear(wares);
            UiFactory.Clear(owned);

            float y = -26f;
            foreach (Weapon each in place.Wares)
            {
                Weapon weapon = each;
                bool mine = Has(weapon);
                Text name = InkUi.Label(wares, "Name", weapon.Name + "   " + Stats(weapon), 27, mine ? InkUi.Faint : InkUi.Paper, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, 36, y, 600, 38, 0f, 1f);
                Text about = InkUi.Label(wares, "About", weapon.About, 21, InkUi.Faint, TextAnchor.UpperLeft);
                InkUi.Pin(about.gameObject, 0f, 1f, 36, y - 40, 600, 60, 0f, 1f);
                Button buy = InkUi.Button(wares, "Buy " + weapon.Name, mine ? "보유 중" : "구입 · " + weapon.Price, 24, () =>
                {
                    state.Buy(weapon);
                    Sound.Play("coin");
                    App.Announce(new[] { "구입 — " + weapon.Name });
                    Refresh();
                }, true);
                InkUi.Pin(buy.gameObject, 1f, 1f, -30, y - 6, 190, 58, 1f, 1f);
                buy.interactable = !mine && state.Silver >= weapon.Price;
                y -= 120f;
            }

            Text head = InkUi.Label(owned, "Head", "지닌 병기", 26, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 34, -24, 300, 38, 0f, 1f);
            var lines = new List<string>();
            foreach (Weapon weapon in state.Weapons) lines.Add(weapon.Name + "   " + Stats(weapon));
            lines.Add("");
            lines.Add("검법은 검, 도법은 도, 창법은 창, 비도술은 단검이 있어야 쓴다. 권법은 맨손이다.");
            lines.Add("같은 종류가 여럿이면 가장 좋은 것을 든다.");
            Text list = InkUi.Label(owned, "List", string.Join("\n", lines), 23, InkUi.Paper, TextAnchor.UpperLeft);
            InkUi.Place(list.gameObject, 0, 0, 1, 1, 34, 20, 28, 76);
        }

        private bool Has(Weapon weapon)
        {
            foreach (Weapon mine in App.State.Weapons) if (mine == weapon) return true;
            return false;
        }

        private static string Stats(Weapon weapon) => KindOf(weapon.Kind) + (weapon.Attack > 0 ? " · 공격 +" + weapon.Attack : "");

        /// <summary>그 무공을 쓰는 데 드는 병기의 이름.</summary>
        public static string KindOf(Discipline kind) => kind == Discipline.Dagger ? "단검" : kind == Discipline.Fist ? "맨손" : Describe.Weapon(kind);

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !Input.GetKeyDown(KeyCode.Escape)) yield return null;
        }
    }
}
