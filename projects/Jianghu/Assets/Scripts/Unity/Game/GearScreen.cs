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
        }

        private void Worn(GearItem item, string name, float x, float y, float size)
        {
            Shard tile = GearView.Tile(body, name, item.Origin, item.Grade, size, () => { chosen = item; Refresh(); });
            InkUi.Pin(tile.gameObject, 0f, 1f, x, y, size, size, 0f, 1f);
            if (size == WornSize) GearView.Badge(tile.transform, item);
            if (item == chosen) tile.Light(true, false, false);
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
            }
        }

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
                Shard tile = GearView.Tile(rows, "Item" + at, item.Origin, item.Grade, TileSize, () => { chosen = item; Refresh(); });
                InkUi.Pin(tile.gameObject, 0f, 1f, 8 + at % Across * (TileSize + Gap), -8 - at / Across * (TileSize + Gap), TileSize, TileSize, 0f, 1f);
                GearView.Badge(tile.transform, item);
                if (bag.IsWorn(item)) GearView.Wearer(tile.transform, WearerIn(all, item), item, TileSize);
                if (item == chosen)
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
            if (chosen == null) return;
            GearItem item = chosen, beside = Mine.WornBeside(item);
            Image rule = InkUi.Fill(sheet, "Rule", new Color(0.2f, 0.18f, 0.16f, 0.35f));
            InkUi.Place(rule.gameObject, 0, 1, 1, 1, 4, -2, 4, 0);
            Shard big = GearView.Tile(sheet, "Chosen", item.Origin, item.Grade, 168f, null);
            InkUi.Pin(big.gameObject, 0f, 1f, 8, -26, 168, 168, 0f, 1f);
            if (bag.IsWorn(item)) GearView.Wearer(big.transform, WearerIn(Trainee.All(App), item), item, 130f);
            Text name = InkUi.Label(sheet, "Name", item.Title, 34, GearView.Ink(item.Grade), TextAnchor.MiddleLeft, true);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(name.gameObject, 0f, 1f, 204, -18, 400, 48, 0f, 1f);
            Text kind = InkUi.Label(sheet, "Kind", GearView.KindOf(item), 22, InkUi.Ash, TextAnchor.MiddleLeft, true);
            InkUi.Pin(kind.gameObject, 0f, 1f, 204 + name.preferredWidth + 18, -24, 200, 40, 0f, 1f);
            GearView.Stats(sheet, item, beside, 204, -74, 138, true);
            Text about = InkUi.Label(sheet, "About", item.Origin.About, 22, InkUi.Black, TextAnchor.UpperLeft);
            InkUi.Pin(about.gameObject, 0f, 1f, 204, -122, 340, 70, 0f, 1f);

            Companion holder = bag.HolderOf(item);
            bool worn = Mine.IsWorn(item), other = !worn && bag.IsWorn(item);
            string problem = bag.WhyNotWear(item, who.Mate);
            if (problem != null) Note(problem, InkUi.Crimson);
            else if (other) Note((holder == null ? App.State.HeroName : holder.Name) + " 착용 중", InkUi.Bronze);
            else if (worn && item.Origin.Slot == GearSlot.Weapon) Note(item == Mine.HeldWeapon ? "지금 초식에 쥐는 병기" : "이 병기의 초식을 쓸 때 저절로 바꿔 쥠", InkUi.Ash);
            else if (beside != null && !worn) Note("지금 찬 것   " + beside.Title, GearView.Ink(beside.Grade));

            Button bolt = InkUi.Button(sheet, "Lock", item.Locked ? "잠금 해제" : "잠금", 24, Bolt);
            InkUi.Pin(bolt.gameObject, 1f, 0f, -10, 112, 190, 56, 1f, 0f);
            InkUi.PinKey(bolt.transform, "L", 24f, 0f, 0.5f, 20, 0);
            if (problem != null || worn && !bag.CanTakeOff(item)) return;
            Button act = InkUi.Button(sheet, worn ? "TakeOff" : "Wear", worn ? "해제" : other ? "옮겨 착용" : "착용", 27, () =>
            {
                if (worn) bag.TakeOff(item); else bag.Wear(item, who.Mate);
                Sound.Play(worn ? "cancel" : "heft", 0.7f);
                Refresh();
            }, !worn);
            InkUi.Pin(act.gameObject, 1f, 0f, -10, 34, 190, 68, 1f, 0f);
        }

        private void Note(string word, Color ink)
        {
            Text note = InkUi.Label(sheet, "Beside", word, 21, ink, TextAnchor.MiddleLeft);
            InkUi.Pin(note.gameObject, 0f, 1f, 204, -198, 350, 34, 0f, 1f);
        }

        /// <summary>고른 것을 잠그거나 푼다. 잠근 것은 팔기와 모루의 재료에서 빠진다.</summary>
        private void Bolt()
        {
            if (chosen == null) return;
            chosen.Locked = !chosen.Locked;
            Sound.Play(chosen.Locked ? "clang" : "cancel", 0.5f);
            Refresh();
        }

        /// <summary>고른 장비가 벼릴 만하면 그대로 들고 간다.</summary>
        private IEnumerator OpenForge()
        {
            Root.gameObject.SetActive(false);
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
                    if (Press.Down(KeyCode.Tab)) { Sound.Play("page", 0.8f); Turned = done = true; }
                }
                yield return null;
            }
        }
    }
}
