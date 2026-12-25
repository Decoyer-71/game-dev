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
        private readonly RawImage figure;
        private readonly Button forge;
        private Trainee who;
        private JourneyState Mine => who.Body;
        private GearItem chosen;
        private int filter = -1;                // 자리. 음수면 모두
        private bool done;

        public bool Turned { get; private set; }

        public GearScreen(GameApp app) : base(app, "Pack")
        {
            who = Trainee.Me(app);
            InkUi.Page(Root);
            figure = InkUi.Picture(Root, "Body", null);
            InkUi.Heading(Root, "소지품");
            Button close = InkUi.Button(Root, "ClosePack", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            forge = InkUi.Button(Root, "OpenForge", "합성 · 강화", 24, () => app.StartCoroutine(OpenForge()), true);
            InkUi.Pin(forge.gameObject, 1f, 1f, -256, -34, 220, 56, 1f, 1f);
            GearView.Tabs(Root, true, () => Turned = done = true);
            body = InkUi.Group(Root, "Worn").transform;

            Image back = InkUi.Panel(Root, "Bag", 1f, Cut.Paper);
            InkUi.Place(back.gameObject, 0, 0, 1, 1, 600, 40, 60, 116);
            tabs = InkUi.Pin(InkUi.Group(back.transform, "Tabs"), 0f, 1f, 30, -22, 880, 48, 0f, 1f);
            shelf = InkUi.Place(InkUi.Group(back.transform, "Shelf"), 0, 0, 1, 1, 26, 286, 14, 80);
            sheet = InkUi.Place(InkUi.Group(back.transform, "Sheet"), 0, 0, 1, 0, 26, 18, 26, -276);
            Look(who);
        }

        /// <summary>이 사람이 지닌 것을 펼친다.</summary>
        private void Look(Trainee whom)
        {
            who = whom;
            ScrollKeep.Forget(shelf);
            forge.gameObject.SetActive(who.Mate == null);
            Texture2D bust = DotSheet.LoadPortrait(who.Look);
            figure.texture = bust;
            figure.enabled = bust != null;
            if (bust != null) InkUi.Pin(figure.gameObject, 0f, 0f, 440, 120, 660f * bust.width / bust.height, 660, 0.5f, 0f);
            Roster.Switch(App, Root, who, 600f, Look);
            ChooseFirst();
            Refresh();
        }

        private void ChooseFirst()
        {
            List<GearItem> items = GearView.Sorted(Mine);
            chosen = items.Count > 0 ? items[0] : null;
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
            JourneyState state = Mine;
            UiFactory.Clear(body);
            for (int i = 0; i < Gear.SlotNames.Length; i++)
            {
                GearItem item = state.WornIn((GearSlot)i);
                float y = -128f - i * 118f;
                Text slot = InkUi.Label(body, "Slot" + i, Gear.SlotNames[i], 21, InkUi.Faint, TextAnchor.MiddleLeft).Outlined();
                InkUi.Pin(slot.gameObject, 0f, 1f, 160, y - 14, 200, 30, 0f, 1f);
                Text name = InkUi.Label(body, "Name" + i, item == null ? "비어 있음" : item.Title, 25, item == null ? InkUi.Faint : GearView.Glow(item.Grade), TextAnchor.MiddleLeft, true).Outlined();
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(name.gameObject, 0f, 1f, 160, y - 44, 260, 38, 0f, 1f);
                if ((GearSlot)i == GearSlot.Weapon) ShowArms(y);
                if (item != null)
                {
                    GearItem worn = item;
                    Shard tile = GearView.Tile(body, "Worn" + i, item.Origin, item.Grade, 104f, () => { chosen = worn; Refresh(); });
                    InkUi.Pin(tile.gameObject, 0f, 1f, 44, y, 104, 104, 0f, 1f);
                    GearView.Badge(tile.transform, item);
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

        /// <summary>갖춰 둔 병기의 갈래. 갈래마다 하나씩 차고, 초식에 맞는 것을 저절로 바꿔 쥔다. 지금 쥔 갈래가 밝다.</summary>
        private void ShowArms(float y)
        {
            float x = 160f;
            foreach (GearItem each in GearView.Sorted(Mine))
            {
                if (each.Origin.Slot != GearSlot.Weapon || !Mine.IsWorn(each)) continue;
                x = InkUi.Chip(body, GearView.KindOf(each), x, 0f, each == Mine.HeldWeapon ? InkUi.Gold : InkUi.Faint, 26f);
                var chip = (RectTransform)body.GetChild(body.childCount - 1);
                chip.anchorMin = chip.anchorMax = new Vector2(0f, 1f);
                chip.anchoredPosition = new Vector2(chip.anchoredPosition.x, y - 108f);
            }
        }

        private void ShowTabs()
        {
            UiFactory.Clear(tabs);
            for (int i = -1; i < Gear.SlotNames.Length; i++)
            {
                int which = i;
                Button tab = InkUi.Button(tabs, "Tab" + (i + 1), i < 0 ? "모두" : Gear.SlotNames[i], 22, () => { filter = which; ScrollKeep.Forget(shelf); Refresh(); }, filter == which);
                InkUi.Pin(tab.gameObject, 0f, 1f, (i + 1) * 146f, 0, 136, 48, 0f, 1f);
            }
        }

        private void ShowBag()
        {
            UiFactory.Clear(shelf);
            RectTransform rows = InkUi.Scroll(shelf, "Rows");
            Transform raised = null;
            int at = 0;
            foreach (GearItem each in GearView.Sorted(Mine))
            {
                if (filter >= 0 && (int)each.Origin.Slot != filter) continue;
                GearItem item = each;
                Shard tile = GearView.Tile(rows, "Item" + at, item.Origin, item.Grade, TileSize, () => { chosen = item; Refresh(); });
                InkUi.Pin(tile.gameObject, 0f, 1f, 4 + at % Across * (TileSize + Gap), -6 - at / Across * (TileSize + Gap), TileSize, TileSize, 0f, 1f);
                GearView.Badge(tile.transform, item);
                bool spare = item.Origin.Slot == GearSlot.Weapon && item != Mine.HeldWeapon;       // 차 두었지만 지금 쥔 것은 아니다
                if (Mine.IsWorn(item)) InkUi.Chip(tile.transform, item.Origin.Slot != GearSlot.Weapon ? "착용" : spare ? "갖춤" : "쥠", 2f, TileSize - 26f, spare ? InkUi.Sky : InkUi.Gold, 24f);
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
            GearItem item = chosen, beside = Mine.WornBeside(item);
            Image rule = InkUi.Fill(sheet, "Rule", new Color(0.2f, 0.18f, 0.16f, 0.35f));
            InkUi.Place(rule.gameObject, 0, 1, 1, 1, 4, -2, 4, 0);
            Shard big = GearView.Tile(sheet, "Chosen", item.Origin, item.Grade, 168f, null);
            InkUi.Pin(big.gameObject, 0f, 1f, 8, -26, 168, 168, 0f, 1f);
            Text name = InkUi.Label(sheet, "Name", item.Title, 34, GearView.Ink(item.Grade), TextAnchor.MiddleLeft, true);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(name.gameObject, 0f, 1f, 204, -18, 400, 48, 0f, 1f);
            Text kind = InkUi.Label(sheet, "Kind", GearView.KindOf(item), 22, InkUi.Ash, TextAnchor.MiddleLeft, true);
            InkUi.Pin(kind.gameObject, 0f, 1f, 204 + name.preferredWidth + 18, -24, 200, 40, 0f, 1f);
            GearView.Stats(sheet, item, beside, 204, -74, 138, true);
            Text about = InkUi.Label(sheet, "About", item.Origin.About, 22, InkUi.Black, TextAnchor.UpperLeft);
            InkUi.Pin(about.gameObject, 0f, 1f, 204, -122, 480, 64, 0f, 1f);
            if (beside != null && beside != item)
            {
                Text now = InkUi.Label(sheet, "Beside", "지금 찬 것   " + beside.Title, 21, GearView.Ink(beside.Grade), TextAnchor.MiddleLeft);
                InkUi.Pin(now.gameObject, 0f, 1f, 204, -196, 480, 34, 0f, 1f);
            }
            else if (beside == item && item.Origin.Slot == GearSlot.Weapon)
            {
                Text note = InkUi.Label(sheet, "Beside", item == Mine.HeldWeapon ? "지금 초식에 쥐는 병기" : "이 병기의 초식을 쓸 때 저절로 바꿔 쥠", 21, InkUi.Ash, TextAnchor.MiddleLeft);
                InkUi.Pin(note.gameObject, 0f, 1f, 204, -196, 480, 34, 0f, 1f);
            }
            ShowHandOver(item);
            bool worn = beside == item;
            if (worn && !JourneyState.CanTakeOff(item)) return;
            Button act = InkUi.Button(sheet, worn ? "TakeOff" : "Wear", worn ? "해제" : "착용", 27, () =>
            {
                if (worn) Mine.TakeOff(item); else Mine.Wear(item);
                Sound.Play(worn ? "cancel" : "heft", 0.7f);
                Refresh();
            }, !worn);
            InkUi.Pin(act.gameObject, 1f, 0f, -10, 34, 190, 68, 1f, 0f);
        }

        /// <summary>내 것은 동료에게 건네고, 건넨 것은 돌려받는다. 동료가 들고 온 병기는 가져올 수 없다.</summary>
        private void ShowHandOver(GearItem item)
        {
            List<Trainee> all = Trainee.All(App);
            if (all.Count < 2 || !Mine.CanHandOver(item) || (who.Mate != null && who.Mate.Owns(item))) return;
            Button give = InkUi.Button(sheet, "HandOver", who.Mate == null ? "건네기" : "돌려받기", 24, () =>
            {
                if (who.Mate != null) { Hand(item, all[0]); return; }
                all.RemoveAt(0);
                App.StartCoroutine(Roster.Choose(App, "누구에게 건넬까", all, null, to => Hand(item, to)));
            });
            InkUi.Pin(give.gameObject, 1f, 0f, -10, 112, 190, 56, 1f, 0f);
        }

        private void Hand(GearItem item, Trainee to)
        {
            Mine.HandOver(item, to.Body);
            Sound.Play("heft", 0.7f);
            App.Announce(new[] { item.Title + " → " + to.Name });
            ChooseFirst();
            Refresh();
        }

        /// <summary>고른 장비가 벼릴 만하면 그대로 들고 간다.</summary>
        private IEnumerator OpenForge()
        {
            Root.gameObject.SetActive(false);
            var room = new ForgeScreen(App, Mine.IsWorn(chosen) && chosen.Level < GearItem.MaxLevel ? chosen : null);
            yield return room.Run();
            Root.gameObject.SetActive(true);
            room.Close();
            ChooseFirst();
            Refresh();
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !(Root.gameObject.activeSelf && Dismissed(KeyCode.I))) { if (Root.gameObject.activeSelf && Press.Down(KeyCode.Tab)) { Sound.Play("page", 0.8f); Turned = done = true; } yield return null; }
        }
    }
}
