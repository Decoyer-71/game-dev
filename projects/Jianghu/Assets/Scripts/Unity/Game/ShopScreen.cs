using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>가게 — 왼쪽은 파는 것, 오른쪽은 지닌 것. 약초와 물건은 반값에, 장비는 등급대로 사 준다.</summary>
    internal sealed class ShopScreen : GameScreen, IVisit
    {
        private readonly Place place;
        private readonly Transform wares, owned;
        private readonly Text purse;
        private bool done;

        public ShopScreen(GameApp app, Place place) : base(app, "ShopRoom")
        {
            this.place = place;
            InkUi.Page(Root);
            InkUi.Heading(Root, place.ShopName);
            new SharedBag(app.Library, app.State);          // 동료가 벗어 둔 것까지 짐으로 거둔다
            purse = InkUi.Label(Root, "Purse", "", 28, InkUi.Gold, TextAnchor.MiddleRight, true);
            InkUi.Pin(purse.gameObject, 1f, 1f, -560, -34, 300, 56, 1f, 1f);
            InkUi.Pin(Relics.Show(Root, "PurseCoins", RelicKind.String, 0).gameObject, 1f, 1f, -518, -30, 62, 62, 0.5f, 1f);          // 돈주머니는 끈에 꿴 엽전 꾸러미다
            Button forge = InkUi.Button(Root, "OpenForge", "합성 · 강화", 24, () => app.StartCoroutine(OpenForge()), true);
            InkUi.Pin(forge.gameObject, 1f, 1f, -256, -34, 220, 56, 1f, 1f);

            Image left = InkUi.Panel(Root, "Wares", 1f, Cut.Paper);
            InkUi.Place(left.gameObject, 0, 0, 0.62f, 1, 60, 40, 10, 116);
            wares = InkUi.Group(left.transform, "Rows").transform;
            Image right = InkUi.Panel(Root, "Owned", 1f, Cut.Paper);
            InkUi.Place(right.gameObject, 0.62f, 0, 1, 1, 10, 40, 60, 116);
            owned = InkUi.Group(right.transform, "Rows").transform;
            Button close = InkUi.Button(Root, "CloseShop", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            Refresh();
        }

        private void Refresh()
        {
            JourneyState state = App.State;
            int cut = App.Library.ShopCut(state);
            purse.text = (cut > 0 ? cut + "% 할인       " : "") + state.Silver;
            UiFactory.Clear(wares);
            UiFactory.Clear(owned);

            RectTransform shelf = InkUi.Scroll(wares, "Shelf");
            float y = -12f;
            foreach (Gear each in App.Library.WaresNow(state))
            {
                Gear gear = each;
                int price = App.Library.PriceNow(state, gear.Price);
                bool mine = state.Has(gear);
                var item = new GearItem(gear, gear.Low);
                Shard tile = GearView.Tile(shelf, "Ware " + gear.Name, gear, gear.Low, 96f, null);
                InkUi.Pin(tile.gameObject, 0f, 1f, 30, y, 96, 96, 0f, 1f);
                Text name = InkUi.Label(shelf, "Name", gear.Name, 28, mine ? InkUi.Ash : GearView.Ink(gear.Low), TextAnchor.MiddleLeft, true);
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(name.gameObject, 0f, 1f, 144, y, 300, 38, 0f, 1f);
                Text kind = InkUi.Label(shelf, "Kind", GearView.KindOf(item) + "   " + GearView.Words(item), 21, InkUi.Ash, TextAnchor.MiddleLeft, true);
                InkUi.Pin(kind.gameObject, 0f, 1f, 160 + name.preferredWidth, y - 3, 320, 36, 0f, 1f);
                kind.Fit(530f - name.preferredWidth);          // 구입 단추 앞까지. 줄을 바꾸면 풀이를 덮는다
                Text about = InkUi.Label(shelf, "About", gear.About, 21, InkUi.Ash, TextAnchor.UpperLeft);
                InkUi.Pin(about.gameObject, 0f, 1f, 144, y - 42, 500, 56, 0f, 1f);
                Button buy = InkUi.Button(shelf, "Buy " + gear.Name, mine ? "보유 중" : "구입 " + price, 24, () =>
                {
                    state.Buy(gear, price);
                    Sound.Play("coin");
                    App.Announce(new[] { "구입 — " + gear.Name });
                    Refresh();
                }, true);
                InkUi.Pin(buy.gameObject, 1f, 1f, -44, y - 18, 180, 58, 1f, 1f);
                buy.interactable = !mine && state.Silver >= price;
                if (!mine) buy.Coined();
                y -= 116f;
            }
            foreach (Goods each in App.Library.SundriesNow(state))
            {
                Goods goods = each;
                int price = App.Library.PriceNow(state, goods.Price);
                GoodsScreen.Line(shelf, goods, 0, y, 560f);          // 구입 단추 앞까지
                GoodsScreen.Act(shelf, "Buy " + goods.Name, "구입 " + price, y, state.Silver >= price, () =>
                {
                    state.Buy(goods, price);
                    Sound.Play("coin");
                    Refresh();
                }).Coined();
                y -= 104f;
            }
            shelf.sizeDelta = new Vector2(0f, -y + 12f);

            RectTransform bag = InkUi.Scroll(owned, "Bag");
            float down = -10f;
            void Head(string words)
            {
                Text head = InkUi.Label(bag, "Head", words, 26, InkUi.Bronze, TextAnchor.MiddleLeft, true);
                InkUi.Pin(head.gameObject, 0f, 1f, 34, down, 300, 38, 0f, 1f);
                down -= 48f;
            }
            if (GoodsScreen.Any(App)) Head("지닌 물건");
            foreach (Goods each in App.Library.Goods.Values)
            {
                Goods goods = each;
                int count = state.CountOf(goods);
                if (count == 0) continue;
                Text name = InkUi.Label(bag, "Name", goods.Name + "  ×" + count, 24, InkUi.Black, TextAnchor.MiddleLeft);
                InkUi.Pin(name.gameObject, 0f, 1f, 34, down, 260, 48, 0f, 1f);
                if (state.IsLocked(goods)) Note(bag, "잠금", down);
                else if (state.CanSell(goods))
                {
                    Button sell = InkUi.Button(bag, "Sell " + goods.Name, "판매 " + goods.SellPrice, 22, () =>
                    {
                        state.Sell(goods);
                        Sound.Play("coin");
                        Refresh();
                    });
                    InkUi.Pin(sell.gameObject, 1f, 1f, -32, down, 150, 46, 1f, 1f);
                    sell.Coined(26f);
                }
                down -= 54f;
            }
            down -= 8f;
            Head("지닌 장비");
            List<GearItem> plain = Plain();
            if (plain.Count > 0)
            {
                int sum = 0;
                foreach (GearItem item in plain) sum += item.SellPrice;
                Button all = InkUi.Button(bag, "SellPlain", "일반 · 고급 모두 판매 " + sum, 22, () =>
                {
                    foreach (GearItem item in Plain()) state.Sell(item);
                    Sound.Play("coin");
                    Refresh();
                }, true);
                InkUi.Pin(all.gameObject, 0f, 1f, 30, down, 400, 50, 0f, 1f);
                all.Coined(28f);
                down -= 64f;
            }
            foreach (GearItem each in GearView.Sorted(state.Items, i => state.IsWorn(i) ? 0 : 1))
            {
                GearItem item = each;
                Shard tile = GearView.Tile(bag, "Mine", item.Origin, item.Grade, 60f, null);
                InkUi.Pin(tile.gameObject, 0f, 1f, 30, down, 60, 60, 0f, 1f);
                GearView.Badge(tile.transform, item);
                int rows = GearView.RowsOf(item, 3);
                Text name = InkUi.Label(bag, "Name", item.Title, 23, GearView.Ink(item.Grade), TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, 102, down + 2, 230, 32, 0f, 1f);
                name.Fit(230f);
                Text gives = InkUi.Label(bag, "Gives", GearView.Words(item, 3), 18, InkUi.Ash, TextAnchor.UpperLeft);
                InkUi.Pin(gives.gameObject, 0f, 1f, 102, down - 32, 250, 28, 0f, 1f);
                gives.Fit(236f);
                if (state.CanSell(item))
                {
                    Button sell = InkUi.Button(bag, "Sell " + item.Name, "판매 " + item.SellPrice, 22, () =>
                    {
                        state.Sell(item);
                        Sound.Play("coin");
                        Refresh();
                    });
                    InkUi.Pin(sell.gameObject, 1f, 1f, -32, down - 6, 150, 48, 1f, 1f);
                    sell.Coined(26f);
                }
                else if (state.IsWorn(item) || item.Locked) Note(bag, item.Locked ? "잠금" : "착용", down - 6);
                down -= rows > 1 ? 96f : 74f;
            }
            bag.sizeDelta = new Vector2(0f, -down + 20f);
        }

        /// <summary>팔지 않는 까닭을 단추 자리에 적는다.</summary>
        private static void Note(Transform bag, string word, float y)
        {
            Text note = InkUi.Label(bag, "Note", word, 21, InkUi.Bronze, TextAnchor.MiddleCenter, true);
            InkUi.Pin(note.gameObject, 1f, 1f, -32, y, 150, 48, 1f, 1f);
        }

        /// <summary>한꺼번에 팔아도 아쉽지 않은 것 — 차지 않고 잠그지 않은 일반과 고급.</summary>
        private List<GearItem> Plain()
        {
            var plain = new List<GearItem>();
            foreach (GearItem item in App.State.Items) if (item.Grade <= GearGrade.Fine && item.Level == 0 && App.State.CanSell(item)) plain.Add(item);
            return plain;
        }

        /// <summary>그 무공을 쓰는 데 드는 병기의 이름.</summary>
        public static string KindOf(Discipline kind) => kind == Discipline.Dagger ? "단검" : kind == Discipline.Fist ? "권갑" : Describe.Weapon(kind);

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !(Root.gameObject.activeSelf && Dismissed())) yield return null;
        }

        private IEnumerator OpenForge()
        {
            Root.gameObject.SetActive(false);
            var room = new ForgeScreen(App);
            yield return room.Run();
            Root.gameObject.SetActive(true);
            room.Close();
            Refresh();
        }
    }
}
