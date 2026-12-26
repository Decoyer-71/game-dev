using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Characters;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 장비 — 왼쪽은 그 사람이 몸에 찬 것, 오른쪽은 함께 쓰는 짐과 고른 것 하나. 고르면 찬 것과 견준다.
    /// 누가 차고 있는 것은 그 사람의 얼굴이 붙는다. 남이 빌려 찬 것도 여기서 바로 옮겨 찬다(<see cref="SharedBag"/>).
    /// </summary>
    internal sealed class GearScreen : GameScreen, IPack
    {
        private const int Across = 7;
        private const float TileSize = 100f, Gap = 12f;

        /// <summary>찬 것을 늘어놓는 줄. 그림 밑에 이름이 서고, 병기 이름 밑에는 갖춰 둔 다른 병기가 한 줄 더 선다.</summary>
        private const float WornX = 92f, WornWide = 160f, WornSize = 76f, ArmSize = 36f;
        private static readonly float[] WornY = { -118f, -278f, -391f, -504f, -617f };

        /// <summary>짐이 시작하는 자리와, 사람이 서는 칸 — 찬 것의 오른쪽에서 짐의 왼쪽까지, 능력 판의 위에서 제목 줄의 아래까지다.</summary>
        private const float BagX = 712f, FigureLeft = WornX + WornWide + 4f, FigureRight = BagX - 10f, FigureFoot = 154f, FigureTop = 900f - 124f;

        private readonly Transform body, tabs, shelf, sheet;
        private readonly RawImage figure;
        private readonly SharedBag bag;
        private Trainee who;
        private JourneyState Mine => who.Body;
        private GearItem chosen;
        private int filter = -1;                // 자리. 음수면 모두
        private bool done;

        /// <summary>방금 자동으로 갈아입힌 것들. 무엇을 고르거나 다른 사람을 보면 걷힌다.</summary>
        private GearFit dressed;

        public bool Turned { get; private set; }

        /// <param name="of">누구의 것부터 펼칠까. 없으면 나.</param>
        public GearScreen(GameApp app, Trainee of = null) : base(app, "Pack")
        {
            bag = new SharedBag(app.Library, app.State);
            InkUi.Page(Root);
            figure = InkUi.Picture(Root, "Body", null);
            InkUi.Heading(Root, "소지품");
            Button close = InkUi.Button(Root, "ClosePack", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            Button forge = InkUi.Button(Root, "OpenForge", "합성 · 강화", 24, () => app.StartCoroutine(OpenForge()), true);
            InkUi.Pin(forge.gameObject, 1f, 1f, -256, -34, 220, 56, 1f, 1f);
            GearView.Tabs(Root, true, () => Turned = done = true);
            body = InkUi.Group(Root, "Worn").transform;

            Image back = InkUi.Panel(Root, "Bag", 1f, Cut.Paper);
            InkUi.Place(back.gameObject, 0, 0, 1, 1, BagX, 40, 60, 116);
            tabs = InkUi.Pin(InkUi.Group(back.transform, "Tabs"), 0f, 1f, 24, -22, 790, 48, 0f, 1f);
            shelf = InkUi.Place(InkUi.Group(back.transform, "Shelf"), 0, 0, 1, 1, 26, 294, 14, 80);
            sheet = InkUi.Place(InkUi.Group(back.transform, "Sheet"), 0, 0, 1, 0, 26, 18, 26, -276);
            Look(of ?? Trainee.Me(app));
        }

        /// <summary>소지품을 펼친다. 장비와 물건 두 장을 오간다.</summary>
        public static IEnumerator Browse(GameApp app, Trainee of = null)
        {
            bool gears = true;
            while (true)
            {
                IPack pack = gears ? new GearScreen(app, of) : (IPack)new GoodsScreen(app);
                yield return pack.Run();
                pack.Close();
                if (!pack.Turned) yield break;
                gears = !gears;
            }
        }

        /// <summary>이 사람의 몸으로 견준다. 고른 장비는 그대로 두어 사람마다 어떤지 바로 갈아 본다.</summary>
        private void Look(Trainee whom)
        {
            who = whom;
            dressed = null;
            Texture2D bust = DotSheet.LoadPortrait(who.Look);
            figure.texture = bust;
            figure.enabled = bust != null;
            if (bust != null)
            {
                // 사람마다 그림의 비율이 다르다. 칸에 온전히 들어가는 가장 큰 크기로 세워 짐에도 찬 것에도 가리지 않는다.
                float tall = Mathf.Min(FigureTop - FigureFoot, (FigureRight - FigureLeft) * bust.height / bust.width);
                InkUi.Pin(figure.gameObject, 0f, 0f, (FigureLeft + FigureRight) * 0.5f, FigureFoot, tall * bust.width / bust.height, tall, 0.5f, 0f);
            }
            Roster.Switch(App, Root, who, Look);
            if (chosen == null || !bag.For(who.Mate).Contains(chosen)) ChooseFirst();
            Refresh();
        }

        /// <summary>내가 찬 것, 짐에 남은 것, 남이 찬 것의 차례.</summary>
        private List<GearItem> Listed() => GearView.Sorted(bag.For(who.Mate), i => Mine.IsWorn(i) ? 0 : bag.HolderOf(i) == who.Mate || !bag.IsWorn(i) ? 1 : 2);

        private void ChooseFirst()
        {
            List<GearItem> items = Listed();
            chosen = items.Count > 0 ? items[0] : null;
        }

        private void Refresh()
        {
            ShowWorn();
            ShowTabs();
            ShowBag();
            ShowChosen();
        }

        // ─────────────── 왼쪽 ───────────────

        private void ShowWorn()
        {
            UiFactory.Clear(body);
            for (int i = 0; i < Gear.SlotNames.Length; i++)
            {
                GearItem item = Mine.WornIn((GearSlot)i);
                float y = WornY[i];
                Text name = InkUi.Label(body, "Name" + i, item == null ? Gear.SlotNames[i] + " 없음" : item.Title, 19, item == null ? InkUi.Faint : GearView.Glow(item.Grade), TextAnchor.MiddleLeft, true).Outlined();
                InkUi.Pin(name.gameObject, 0f, 1f, WornX, y - WornSize - 11f, WornWide, 24, 0f, 1f);
                name.resizeTextForBestFit = true;               // 긴 이름은 줄을 바꾸지 않고 줄인다. 밑에 다음 칸이 바로 선다
                name.resizeTextMinSize = 13;
                name.resizeTextMaxSize = 19;
                if (item == null)
                {
                    Shard empty = Shard.Make(body, "Empty" + i, Cut.TileDark, 1f);
                    empty.raycastTarget = false;
                    InkUi.Pin(empty.gameObject, 0f, 1f, WornX, y, WornSize, WornSize, 0f, 1f);
                    continue;
                }
                Worn(item, "Worn" + i, WornX, y, WornSize);
            }
            ShowArms();
            ShowSums();
            Button auto = InkUi.Button(body, "AutoWear", "자동 착용", 26, AutoWear, true);          // 그 사람의 발치에 선다. 누구를 입히는지 묻지 않아도 안다
            InkUi.Pin(auto.gameObject, 0f, 0f, (FigureLeft + FigureRight) * 0.5f, FigureFoot + 10f, 250, 62, 0.5f, 0f);
            InkUi.PinKey(auto.transform, "R", 24f, 0f, 0.5f, 24, 0);
        }

        /// <summary>지금 보는 사람에게 가장 좋은 것을 자리마다 채운다.</summary>
        private void AutoWear()
        {
            dressed = new GearFit(bag, who.Mate);
            dressed.Wear();
            Sound.Play(dressed.Swaps.Count > 0 ? "heft" : "cancel", 0.7f);
            Refresh();
        }

        private void Worn(GearItem item, string name, float x, float y, float size)
        {
            Shard tile = GearView.Tile(body, name, item.Origin, item.Grade, size, () => Pick(item));
            InkUi.Pin(tile.gameObject, 0f, 1f, x, y, size, size, 0f, 1f);
            if (size == WornSize) GearView.Badge(tile.transform, item);
            if (dressed == null ? item == chosen : Fresh(item)) tile.Light(true, false, false);
        }

        private void Pick(GearItem item)
        {
            chosen = item;
            dressed = null;
            Refresh();
        }

        /// <summary>방금 자동으로 찬 것인가.</summary>
        private bool Fresh(GearItem item)
        {
            foreach (GearSwap swap in dressed.Swaps) if (swap.On == item) return true;
            return false;
        }

        /// <summary>갖춰 둔 다른 병기. 갈래마다 하나씩이라 많아도 넷이고, 병기 밑에 작은 그림으로만 선다. 초식에 맞는 것을 저절로 바꿔 쥔다.</summary>
        private void ShowArms()
        {
            float x = WornX;
            foreach (GearItem each in GearView.Sorted(Mine.Items, i => (int)i.Origin.Kind))
            {
                if (each.Origin.Slot != GearSlot.Weapon || !Mine.IsWorn(each) || each == Mine.HeldWeapon) continue;
                Worn(each, "Arm " + each.Name, x, WornY[0] - WornSize - 39f, ArmSize);
                x += ArmSize + 6f;
            }
        }

        private void ShowSums()
        {
            CharacterStats whole = Mine.WholeStats;
            int[] sums = { whole.Attack, whole.Defense, whole.MaxHealth, whole.Agility, Mine.BonusOf(GearStat.Fortune), Mine.BonusOf(GearStat.Insight) };
            Image back = InkUi.Panel(body, "Sums", 0.94f, Cut.Slab);
            InkUi.Pin(back.gameObject, 0f, 0f, 60, 36, 620, 116, 0f, 0f);
            for (int i = 0; i < sums.Length; i++)
            {
                float x = 40f + i % 3 * 194f, y = -14f - i / 3 * 46f;
                Text name = InkUi.Label(back.transform, "Sum" + i, Gear.StatNames[i], 21, InkUi.Faint, TextAnchor.MiddleLeft);
                InkUi.Pin(name.gameObject, 0f, 1f, x, y, 60, 40, 0f, 1f);
                Text value = InkUi.Label(back.transform, "Figure" + i, sums[i] + (i >= (int)GearStat.Fortune ? "%" : ""), 27, InkUi.Paper, TextAnchor.MiddleLeft, true);
                InkUi.Pin(value.gameObject, 0f, 1f, x + 56, y, 100, 40, 0f, 1f);
                int gap = 0;
                if (dressed != null) foreach (GearSwap swap in dressed.Swaps) if (Counts(swap)) gap += swap.GapOf((GearStat)i);
                if (gap != 0) GearView.Gap(back.transform, i, gap, x + 62 + value.preferredWidth, y - 4, false);
            }
        }

        /// <summary>능력 판의 수를 바꾸는가. 갖춰만 둔 병기는 쥐기 전까지 셈에 들지 않는다.</summary>
        private bool Counts(GearSwap swap) => swap.On.Origin.Slot != GearSlot.Weapon || swap.On == Mine.HeldWeapon;

        // ─────────────── 짐 ───────────────

        private void ShowTabs()
        {
            UiFactory.Clear(tabs);
            for (int i = -1; i < Gear.SlotNames.Length; i++)
            {
                int which = i;
                Button tab = InkUi.Button(tabs, "Tab" + (i + 1), i < 0 ? "모두" : Gear.SlotNames[i], 22, () => { filter = which; ScrollKeep.Forget(shelf); Refresh(); }, filter == which);
                InkUi.Pin(tab.gameObject, 0f, 1f, (i + 1) * 131f, 0, 123, 48, 0f, 1f);
            }
        }

        private void ShowBag()
        {
            UiFactory.Clear(shelf);
            RectTransform rows = InkUi.Scroll(shelf, "Rows");
            List<Trainee> all = Trainee.All(App);
            Transform raised = null;
            int at = 0;
            foreach (GearItem each in Listed())
            {
                if (filter >= 0 && (int)each.Origin.Slot != filter) continue;
                GearItem item = each;
                Shard tile = GearView.Tile(rows, "Item" + at, item.Origin, item.Grade, TileSize, () => Pick(item));
                InkUi.Pin(tile.gameObject, 0f, 1f, 8 + at % Across * (TileSize + Gap), -8 - at / Across * (TileSize + Gap), TileSize, TileSize, 0f, 1f);
                GearView.Badge(tile.transform, item);
                if (bag.IsWorn(item)) GearView.Wearer(tile.transform, WearerIn(all, item), item, TileSize);
                if (dressed != null && Fresh(item)) tile.Light(true, false, false);
                if (dressed == null && item == chosen)
                {
                    tile.Light(true, false, false);
                    tile.transform.localScale = Vector3.one * 1.08f;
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
            rows.sizeDelta = new Vector2(0f, (at + Across - 1) / Across * (TileSize + Gap) + 16f);
        }

        private Trainee WearerIn(List<Trainee> all, GearItem item)
        {
            Companion holder = bag.HolderOf(item);
            return all.Find(t => t.Mate == holder);
        }

        // ─────────────── 고른 것 ───────────────

        private void ShowChosen()
        {
            UiFactory.Clear(sheet);
            if (dressed != null) { ShowDressed(); return; }
            if (chosen == null) return;
            GearItem item = chosen, beside = Mine.WornBeside(item);
            Image rule = InkUi.Fill(sheet, "Rule", new Color(0.2f, 0.18f, 0.16f, 0.35f));
            InkUi.Place(rule.gameObject, 0, 1, 1, 1, 4, -2, 4, 0);
            Shard big = GearView.Tile(sheet, "Chosen", item.Origin, item.Grade, 168f, null);
            InkUi.Pin(big.gameObject, 0f, 1f, 8, -18, 168, 168, 0f, 1f);
            if (bag.IsWorn(item)) GearView.Wearer(big.transform, WearerIn(Trainee.All(App), item), item, 130f);
            Text name = InkUi.Label(sheet, "Name", item.Title, 34, GearView.Ink(item.Grade), TextAnchor.MiddleLeft, true);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(name.gameObject, 0f, 1f, 204, -14, 400, 48, 0f, 1f);
            Text kind = InkUi.Label(sheet, "Kind", GearView.KindOf(item), 22, InkUi.Ash, TextAnchor.MiddleLeft, true);
            InkUi.Pin(kind.gameObject, 0f, 1f, 204 + name.preferredWidth + 18, -20, 200, 40, 0f, 1f);
            // 단추는 맨 아랫줄에만 둔다. 그 위는 끝까지 글의 자리라 능력이 여섯이라도 단추 밑으로 들어가지 않는다.
            float down = GearView.Stats(sheet, item, beside, 204, -66, 556, true);
            Text about = InkUi.Label(sheet, "About", item.Origin.About, 20, InkUi.Black, TextAnchor.UpperLeft);
            InkUi.Pin(about.gameObject, 0f, 1f, 204, -72 - down, 556, 56, 0f, 1f);

            Companion holder = bag.HolderOf(item);
            bool worn = Mine.IsWorn(item), other = !worn && bag.IsWorn(item);
            string problem = bag.WhyNotWear(item, who.Mate);
            if (problem != null) Note(problem, InkUi.Crimson);
            else if (other) Note((holder == null ? App.State.HeroName : holder.Name) + " 착용 중", InkUi.Bronze);
            else if (worn && item.Origin.Slot == GearSlot.Weapon) Note(item == Mine.HeldWeapon ? "지금 초식에 쥐는 병기" : "이 병기의 초식을 쓸 때 저절로 바꿔 쥠", InkUi.Ash);
            else if (beside != null && !worn) Note("지금 찬 것   " + beside.Title, GearView.Ink(beside.Grade));

            Button bolt = InkUi.Button(sheet, "Lock", item.Locked ? "잠금 해제" : "잠금", 24, Bolt);
            InkUi.Pin(bolt.gameObject, 1f, 0f, -204, 0, 164, 56, 1f, 0f);
            InkUi.PinKey(bolt.transform, "L", 24f, 0f, 0.5f, 18, 0);
            if (problem != null || worn && !bag.CanTakeOff(item)) return;
            Button act = InkUi.Button(sheet, worn ? "TakeOff" : "Wear", worn ? "해제" : other ? "옮겨 착용" : "착용", 27, () =>
            {
                if (worn) bag.TakeOff(item); else bag.Wear(item, who.Mate);
                Sound.Play(worn ? "cancel" : "heft", 0.7f);
                Refresh();
            }, !worn);
            InkUi.Pin(act.gameObject, 1f, 0f, -10, 0, 180, 60, 1f, 0f);
        }

        /// <summary>자동 착용의 결과 — 자리마다 벗은 것과 찬 것을 나란히, 그 밑에 달라진 능력.</summary>
        private void ShowDressed()
        {
            IReadOnlyList<GearSwap> swaps = dressed.Swaps;
            Image rule = InkUi.Fill(sheet, "Rule", new Color(0.2f, 0.18f, 0.16f, 0.35f));
            InkUi.Place(rule.gameObject, 0, 1, 1, 1, 4, -2, 4, 0);
            Text head = InkUi.Label(sheet, "Dressed", swaps.Count == 0 ? "지금 찬 것이 가장 좋은 장비" : who.Name + "   " + swaps.Count + "자리 교체", 28, swaps.Count == 0 ? InkUi.Ash : InkUi.Bronze, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 8, -10, 500, 44, 0f, 1f);
            if (dressed.Held > 0)
            {
                RawImage bolt = InkUi.Icon(sheet, Glyph.Sealed);
                Text held = InkUi.Label(sheet, "Held", "더 좋은 잠긴 장비 " + dressed.Held, 21, InkUi.Ash, TextAnchor.MiddleRight);
                InkUi.Pin(held.gameObject, 1f, 1f, -10, -14, 240, 36, 1f, 1f);
                InkUi.Pin(bolt.gameObject, 1f, 1f, -16 - held.preferredWidth, -14, 36, 36, 1f, 1f);
            }
            float pitch = Mathf.Min(190f, 768f / Mathf.Max(1, swaps.Count)), big = Mathf.Min(92f, pitch * 0.5f), small = big * 0.62f;
            for (int i = 0; i < swaps.Count; i++)
            {
                GearSwap swap = swaps[i];
                Transform cell = InkUi.Pin(InkUi.Group(sheet, "Swap" + i), 0f, 1f, 8 + i * pitch, -62, pitch - 10f, 190, 0f, 1f);
                float at = 0f;
                if (swap.Off != null)
                {
                    Shard off = GearView.Tile(cell, "Off", swap.Off.Origin, swap.Off.Grade, small, null);
                    InkUi.Pin(off.gameObject, 0f, 1f, 0, big * -0.38f, small, small, 0f, 1f);
                    off.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
                    at = small * 0.82f;          // 벗은 것 위로 새것이 반쯤 겹쳐 든다
                }
                GearItem item = swap.On;
                Shard on = GearView.Tile(cell, "On", item.Origin, item.Grade, big, () => Pick(item));
                InkUi.Pin(on.gameObject, 0f, 1f, at, 0, big, big, 0f, 1f);
                GearView.Badge(on.transform, item);
                Text name = InkUi.Label(cell, "Name", item.Title, 20, GearView.Ink(item.Grade), TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, 0, -big - 8f, pitch - 10f, 28, 0f, 1f);
                name.Fit(pitch - 10f, 13);

                // 이 사람에게 크게 와닿는 것부터 넷까지. 칸이 좁으면 한 줄에 하나씩 셋까지 — 나머지는 왼쪽 능력 판에 다 있다.
                var stats = new List<int>();
                for (int k = 0; k < Gear.StatNames.Length; k++) if (swap.GapOf((GearStat)k) != 0) stats.Add(k);
                stats.Sort((a, b) => Weight(b).CompareTo(Weight(a)));
                double Weight(int stat) => dressed.WeightOf((GearStat)stat) * Mathf.Abs(swap.GapOf((GearStat)stat));
                for (int k = 0; k < stats.Count && k < (pitch > 170f ? 4 : 3); k++)
                {
                    int across = pitch > 170f ? 2 : 1;
                    float x = k % across * 90f, y = -big - 38f - k / across * 26f;
                    Text what = InkUi.Label(cell, "Stat" + stats[k], Gear.StatNames[stats[k]], 17, InkUi.Ash, TextAnchor.MiddleLeft);
                    InkUi.Pin(what.gameObject, 0f, 1f, x, y, 44, 26, 0f, 1f);
                    GearView.Gap(cell, stats[k], swap.GapOf((GearStat)stats[k]), x + 38f, y + 3f, true);
                }
            }
        }

        private void Note(string word, Color ink)
        {
            Text note = InkUi.Label(sheet, "Beside", word, 21, ink, TextAnchor.MiddleLeft);
            InkUi.Pin(note.gameObject, 0f, 0f, 8, 6, 380, 34, 0f, 0f);
            note.Fit(380f);
        }

        /// <summary>고른 것을 잠그거나 푼다. 잠근 것은 팔기와 모루의 재료에서 빠진다.</summary>
        private void Bolt()
        {
            if (chosen == null || dressed != null) return;
            chosen.Locked = !chosen.Locked;
            Sound.Play(chosen.Locked ? "clang" : "cancel", 0.5f);
            Refresh();
        }

        /// <summary>고른 장비가 벼릴 만하면 그대로 들고 간다.</summary>
        private IEnumerator OpenForge()
        {
            Root.gameObject.SetActive(false);
            dressed = null;
            var room = new ForgeScreen(App, chosen != null && bag.IsWorn(chosen) && chosen.Level < GearItem.MaxLevel ? chosen : null);
            yield return room.Run();
            Root.gameObject.SetActive(true);
            room.Close();
            if (chosen == null || !bag.For(who.Mate).Contains(chosen)) ChooseFirst();
            Refresh();
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done)
            {
                if (Root.gameObject.activeSelf)
                {
                    if (Dismissed(KeyCode.I)) yield break;
                    if (Press.Down(KeyCode.L)) Bolt();
                    if (Press.Down(KeyCode.R)) AutoWear();
                    if (Press.Down(KeyCode.Tab)) { Sound.Play("page", 0.8f); Turned = done = true; }
                }
                yield return null;
            }
        }
    }
}
