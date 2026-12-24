using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Characters;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>장비 — 왼쪽은 몸에 찬 것, 오른쪽은 지닌 것 모두와 고른 것 하나. 고르면 찬 것과 견준다.</summary>
    internal sealed class GearScreen : GameScreen, IPack
    {
        private const int Across = 8;
        private const float TileSize = 100f, Gap = 12f;

        private readonly Transform body, tabs, shelf, sheet;
        private GearItem chosen;
        private int filter = -1;                // 자리. 음수면 모두
        private bool done;

        public bool Turned { get; private set; }

        public GearScreen(GameApp app) : base(app, "Pack")
        {
            InkUi.Page(Root);
            Texture2D bust = DotSheet.LoadPortrait(app.HeroFace);
            if (bust != null)
            {
                RawImage figure = InkUi.Picture(Root, "Body", bust);
                InkUi.Pin(figure.gameObject, 0f, 0f, 440, 120, 660f * bust.width / bust.height, 660, 0.5f, 0f);
            }
            InkUi.Heading(Root, "장비");
            Button close = InkUi.Button(Root, "ClosePack", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            GearView.Turn(Root, "물건", () => Turned = done = true);
            body = InkUi.Group(Root, "Worn").transform;

            Image back = InkUi.Panel(Root, "Bag", 1f, Cut.Paper);
            InkUi.Place(back.gameObject, 0, 0, 1, 1, 600, 40, 60, 116);
            tabs = InkUi.Pin(InkUi.Group(back.transform, "Tabs"), 0f, 1f, 30, -22, 880, 48, 0f, 1f);
            shelf = InkUi.Place(InkUi.Group(back.transform, "Shelf"), 0, 0, 1, 1, 26, 286, 14, 80);
            sheet = InkUi.Place(InkUi.Group(back.transform, "Sheet"), 0, 0, 1, 0, 26, 18, 26, -276);
            List<GearItem> items = GearView.Sorted(app.State);
            if (items.Count > 0) chosen = items[0];
            Refresh();
        }

        private void Refresh()
        {
            ShowWorn();
            ShowTabs();
            ShowBag();
            ShowChosen();
        }

        private void ShowWorn()
        {
            JourneyState state = App.State;
            UiFactory.Clear(body);
            for (int i = 0; i < Gear.SlotNames.Length; i++)
            {
                GearItem item = state.WornIn((GearSlot)i);
                float y = -128f - i * 118f;
                Text slot = InkUi.Label(body, "Slot" + i, Gear.SlotNames[i], 21, InkUi.Faint, TextAnchor.MiddleLeft).Outlined();
                InkUi.Pin(slot.gameObject, 0f, 1f, 160, y - 14, 200, 30, 0f, 1f);
                Text name = InkUi.Label(body, "Name" + i, item == null ? "비어 있음" : item.Name, 25, item == null ? InkUi.Faint : GearView.Glow(item.Grade), TextAnchor.MiddleLeft, true).Outlined();
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(name.gameObject, 0f, 1f, 160, y - 44, 260, 38, 0f, 1f);
                if (item != null)
                {
                    GearItem worn = item;
                    Shard tile = GearView.Tile(body, "Worn" + i, item.Origin, item.Grade, 104f, () => { chosen = worn; Refresh(); });
                    InkUi.Pin(tile.gameObject, 0f, 1f, 44, y, 104, 104, 0f, 1f);
                    continue;
                }
                Shard empty = Shard.Make(body, "Empty" + i, Cut.TileDark, 1f);
                empty.raycastTarget = false;
                InkUi.Pin(empty.gameObject, 0f, 1f, 44, y, 104, 104, 0f, 1f);
            }

            CharacterStats whole = state.WholeStats;
            int[] sums = { whole.Attack, whole.Defense, whole.MaxHealth, whole.Agility, state.BonusOf(GearStat.Fortune), state.BonusOf(GearStat.Insight) };
            Image back = InkUi.Panel(body, "Sums", 0.94f, Cut.Slab);
            InkUi.Pin(back.gameObject, 0f, 0f, 44, 36, 530, 116, 0f, 0f);
            for (int i = 0; i < sums.Length; i++)
            {
                float x = 34f + i % 3 * 164f, y = -14f - i / 3 * 46f;
                Text name = InkUi.Label(back.transform, "Sum" + i, Gear.StatNames[i], 21, InkUi.Faint, TextAnchor.MiddleLeft);
                InkUi.Pin(name.gameObject, 0f, 1f, x, y, 60, 40, 0f, 1f);
                Text value = InkUi.Label(back.transform, "Figure" + i, sums[i] + (i >= (int)GearStat.Fortune ? "%" : ""), 27, InkUi.Paper, TextAnchor.MiddleLeft, true);
                InkUi.Pin(value.gameObject, 0f, 1f, x + 56, y, 100, 40, 0f, 1f);
            }
        }

        private void ShowTabs()
        {
            UiFactory.Clear(tabs);
            for (int i = -1; i < Gear.SlotNames.Length; i++)
            {
                int which = i;
                Button tab = InkUi.Button(tabs, "Tab" + (i + 1), i < 0 ? "모두" : Gear.SlotNames[i], 22, () => { filter = which; Refresh(); }, filter == which);
                InkUi.Pin(tab.gameObject, 0f, 1f, (i + 1) * 146f, 0, 136, 48, 0f, 1f);
            }
        }

        private void ShowBag()
        {
            UiFactory.Clear(shelf);
            RectTransform rows = InkUi.Scroll(shelf, "Rows");
            Transform raised = null;
            int at = 0;
            foreach (GearItem each in GearView.Sorted(App.State))
            {
                if (filter >= 0 && (int)each.Origin.Slot != filter) continue;
                GearItem item = each;
                Shard tile = GearView.Tile(rows, "Item" + at, item.Origin, item.Grade, TileSize, () => { chosen = item; Refresh(); });
                InkUi.Pin(tile.gameObject, 0f, 1f, 4 + at % Across * (TileSize + Gap), -6 - at / Across * (TileSize + Gap), TileSize, TileSize, 0f, 1f);
                if (App.State.IsWorn(item)) InkUi.Chip(tile.transform, "착용", 2f, TileSize - 26f, InkUi.Gold, 24f);
                if (item == chosen)
                {
                    tile.Light(true, false, false);
                    tile.transform.localScale = Vector3.one * 1.12f;
                    raised = tile.transform;
                }
                at++;
            }
            raised?.SetAsLastSibling();
            if (at == 0)
            {
                Text none = InkUi.Label(rows, "None", "지닌 장비 없음", 26, InkUi.Ash, TextAnchor.UpperCenter);
                InkUi.Place(none.gameObject, 0, 1, 1, 1, 0, -120, 0, 60);
            }
            rows.sizeDelta = new Vector2(0f, (at + Across - 1) / Across * (TileSize + Gap) + 12f);
        }

        private void ShowChosen()
        {
            UiFactory.Clear(sheet);
            if (chosen == null) return;
            GearItem item = chosen, beside = App.State.WornBeside(item);
            Image rule = InkUi.Fill(sheet, "Rule", new Color(0.2f, 0.18f, 0.16f, 0.35f));
            InkUi.Place(rule.gameObject, 0, 1, 1, 1, 4, -2, 4, 0);
            Shard big = GearView.Tile(sheet, "Chosen", item.Origin, item.Grade, 168f, null);
            InkUi.Pin(big.gameObject, 0f, 1f, 8, -26, 168, 168, 0f, 1f);
            Text name = InkUi.Label(sheet, "Name", item.Name, 34, GearView.Ink(item.Grade), TextAnchor.MiddleLeft, true);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(name.gameObject, 0f, 1f, 204, -18, 400, 48, 0f, 1f);
            Text kind = InkUi.Label(sheet, "Kind", GearView.KindOf(item), 22, InkUi.Ash, TextAnchor.MiddleLeft, true);
            InkUi.Pin(kind.gameObject, 0f, 1f, 204 + name.preferredWidth + 18, -24, 200, 40, 0f, 1f);
            GearView.Stats(sheet, item, beside, 204, -74, 138, true);
            Text about = InkUi.Label(sheet, "About", item.Origin.About, 22, InkUi.Black, TextAnchor.UpperLeft);
            InkUi.Pin(about.gameObject, 0f, 1f, 204, -122, 480, 64, 0f, 1f);
            if (beside != null && beside != item)
            {
                Text now = InkUi.Label(sheet, "Beside", "지금 찬 것   " + beside.Name, 21, GearView.Ink(beside.Grade), TextAnchor.MiddleLeft);
                InkUi.Pin(now.gameObject, 0f, 1f, 204, -196, 480, 34, 0f, 1f);
            }
            bool worn = beside == item;
            if (worn && !JourneyState.CanTakeOff(item)) return;
            Button act = InkUi.Button(sheet, worn ? "TakeOff" : "Wear", worn ? "해제" : "착용", 27, () =>
            {
                if (worn) App.State.TakeOff(item); else App.State.Wear(item);
                Sound.Play(worn ? "cancel" : "heft", 0.7f);
                Refresh();
            }, !worn);
            InkUi.Pin(act.gameObject, 1f, 0f, -10, 34, 190, 68, 1f, 0f);
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !Dismissed(KeyCode.I)) yield return null;
        }
    }
}
