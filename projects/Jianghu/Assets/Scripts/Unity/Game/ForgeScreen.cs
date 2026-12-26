using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 모루 — 남는 장비를 녹인다. 합성은 같은 등급 셋을 한 등급 위 하나로, 강화는 장비 하나에 다른 것들을 녹여 넣는다.
    /// 왼쪽에서 고르고 오른쪽에서 무엇이 될지 보고 두드린다.
    /// </summary>
    internal sealed class ForgeScreen : GameScreen
    {
        private const int Across = 7;
        private const float TileSize = 94f, Gap = 11f;

        private readonly Transform tabs, shelf, anvil;
        private readonly List<GearItem> feed = new List<GearItem>();
        private readonly Image flash;
        private readonly SharedBag bag;
        private GearItem target, made;
        private bool tempering, done, striking;
        private int raisedFrom;

        /// <param name="target">벼리려고 들고 온 장비. 없으면 합성부터 편다.</param>
        public ForgeScreen(GameApp app, GearItem target = null) : base(app, "ForgeRoom")
        {
            bag = new SharedBag(app.Library, app.State);
            this.target = target;
            tempering = target != null;
            InkUi.Page(Root);
            InkUi.Heading(Root, "모루");
            tabs = InkUi.Pin(InkUi.Group(Root, "Modes"), 0f, 1f, 336, -34, 400, 58, 0f, 1f);
            Image left = InkUi.Panel(Root, "Bag", 1f, Cut.Paper);
            InkUi.Place(left.gameObject, 0, 0, 0.55f, 1, 60, 40, 10, 116);
            shelf = InkUi.Place(InkUi.Group(left.transform, "Shelf"), 0, 0, 1, 1, 26, 20, 14, 26);
            Image right = InkUi.Panel(Root, "Anvil", 1f, Cut.Paper);
            InkUi.Place(right.gameObject, 0.55f, 0, 1, 1, 10, 40, 60, 116);
            anvil = InkUi.Group(right.transform, "Body").transform;
            Button close = InkUi.Button(Root, "CloseForge", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            flash = InkUi.Fill(Root, "Flash", new Color(1f, 0.86f, 0.6f, 0f));
            flash.raycastTarget = false;
            InkUi.Place(flash.gameObject, 0, 0, 1, 1);
            Refresh();
        }

        private void Refresh()
        {
            UiFactory.Clear(tabs);
            UiFactory.Clear(shelf);
            UiFactory.Clear(anvil);
            for (int i = 0; i < 2; i++)
            {
                bool temper = i == 1;
                Button tab = InkUi.Button(tabs, temper ? "ModeTemper" : "ModeFuse", temper ? "강화" : "합성", 26, () =>
                {
                    if (tempering == temper) return;
                    tempering = temper;
                    feed.Clear();
                    made = null;
                    target = null;
                    ScrollKeep.Forget(shelf);
                    Refresh();
                }, tempering == temper);
                InkUi.Pin(tab.gameObject, 0f, 1f, i * 196f, 0, 184, 58, 0f, 1f);
            }
            ShowBag();
            if (tempering) ShowTemper(); else ShowFuse();
        }

        // ─────────────── 왼쪽 ───────────────

        /// <summary>지금 이 장비를 누를 수 있는가.</summary>
        private bool Fits(GearItem item)
        {
            if (striking) return false;
            if (feed.Contains(item) || item == target) return true;
            if (tempering) return target == null ? item.Level < GearItem.MaxLevel : target.Level < GearItem.MaxLevel && App.State.CanSell(item);
            return App.State.CanSell(item) && item.Grade != GearGrade.Mythic && feed.Count < Forge.FuseCount && (feed.Count == 0 || feed[0].Grade == item.Grade);
        }

        private void Tap(GearItem item)
        {
            if (!Fits(item)) return;
            made = null;
            if (item == target) { target = null; feed.Clear(); }
            else if (tempering && target == null) { target = item; feed.Clear(); }
            else if (!feed.Remove(item)) feed.Add(item);
            Refresh();
        }

        private void ShowBag()
        {
            RectTransform rows = InkUi.Scroll(shelf, "Rows");
            List<Trainee> all = Trainee.All(App);
            bool choosing = tempering && target == null;                // 벼릴 것을 고를 때는 동료가 찬 것까지, 재료를 고를 때는 녹일 수 있는 것만
            int at = 0, locked = 0;
            foreach (GearItem each in GearView.Sorted(choosing ? bag.All() : new List<GearItem>(App.State.Items), i => bag.IsWorn(i) ? 0 : 1))
            {
                GearItem item = each;
                if (!choosing && !App.State.CanSell(item))
                {
                    if (item.Locked && !App.State.IsWorn(item)) locked++;
                    if (item != target) continue;
                }
                Shard tile = GearView.Tile(rows, "Item" + at, item.Origin, item.Grade, TileSize, () => Tap(item));
                InkUi.Pin(tile.gameObject, 0f, 1f, 4 + at % Across * (TileSize + Gap), -6 - at / Across * (TileSize + Gap), TileSize, TileSize, 0f, 1f);
                GearView.Badge(tile.transform, item);
                if (item == target) Mark(tile.transform, "대상", InkUi.Gold);
                else if (feed.Contains(item)) Mark(tile.transform, "재료", new Color(1f, 0.62f, 0.52f));
                if (bag.IsWorn(item))
                {
                    Companion holder = bag.HolderOf(item);
                    GearView.Wearer(tile.transform, all.Find(t => t.Mate == holder), item, TileSize);
                }
                if (item == target || feed.Contains(item)) { tile.Light(true, false, false); tile.transform.localScale = Vector3.one * 1.06f; }
                else if (!Fits(item)) tile.gameObject.AddComponent<CanvasGroup>().alpha = 0.35f;
                at++;
            }
            if (at == 0)
            {
                Text none = InkUi.Label(rows, "None", "녹일 장비 없음", 26, InkUi.Ash, TextAnchor.UpperCenter);
                InkUi.Place(none.gameObject, 0, 1, 1, 1, 0, -120, 0, 60);
            }
            float tall = Mathf.Max(at == 0 ? 130f : 0f, (at + Across - 1) / Across * (TileSize + Gap) + 12f);
            if (locked > 0)
            {
                Text kept = InkUi.Label(rows, "Kept", "잠근 장비 " + locked + "개 제외", 22, InkUi.Ash, TextAnchor.MiddleLeft, true);
                InkUi.Pin(kept.gameObject, 0f, 1f, 50, -tall - 4f, 400, 36, 0f, 1f);
                RawImage bolt = InkUi.Icon(rows, Glyph.Sealed);
                InkUi.Pin(bolt.gameObject, 0f, 1f, 6, -tall - 4f, 36, 36, 0f, 1f);
                tall += 52f;
            }
            rows.sizeDelta = new Vector2(0f, tall);
        }

        // ─────────────── 합성 ───────────────

        private void ShowFuse()
        {
            for (int i = 0; i < Forge.FuseCount; i++) Slot(i < feed.Count ? feed[i] : null, (i - 1) * 172f, -44f, 148f, "재료");
            string slots = "";
            if (feed.Count == Forge.FuseCount)
            {
                var names = new List<string>();
                foreach (GearItem each in feed) if (!names.Contains(Gear.SlotNames[(int)each.Origin.Slot])) names.Add(Gear.SlotNames[(int)each.Origin.Slot]);
                slots = Gear.GradeNames[(int)feed[0].Grade + 1] + "   " + string.Join(" · ", names) + (names.Count > 1 ? " 가운데 하나" : " 확정");
            }
            Line("같은 등급 셋으로 한 등급 위 하나", -210f, InkUi.Ash, 22);
            if (made != null)
            {
                Shard big = GearView.Tile(anvil, "Made", made.Origin, made.Grade, 180f, null);
                InkUi.Pin(big.gameObject, 0.5f, 1f, 0, -262, 180, 180, 0.5f, 1f);
                Line(made.Title, -452f, GearView.Ink(made.Grade), 34);
                Line(GearView.KindOf(made), -492f, InkUi.Ash, 22);
                Line(GearView.Words(made, 3), GearView.RowsOf(made, 3) > 1 ? -542f : -528f, InkUi.Black, 22);
            }
            else if (slots.Length > 0) Line(slots, -330f, GearView.Ink(feed[0].Grade + 1), 30);

            Button go = InkUi.Button(anvil, "Fuse", "합성", 28, () => App.StartCoroutine(Fuse()), true);
            InkUi.Pin(go.gameObject, 0.5f, 0f, 110, 40, 210, 74, 0.5f, 0f);
            go.interactable = !striking && Forge.WhyNotFuse(App.State, feed) == null;
            Button fill = InkUi.Button(anvil, "FillFuse", "알아서 고르기", 25, FillFuse);
            InkUi.Pin(fill.gameObject, 0.5f, 0f, -120, 40, 220, 74, 0.5f, 0f);
            fill.interactable = !striking && Cheapest() != null;
        }

        /// <summary>셋 이상 모인 가장 낮은 등급에서 셋. 되도록 같은 자리로, 벼리지 않은 것부터.</summary>
        private List<GearItem> Cheapest()
        {
            for (int grade = 0; grade < (int)GearGrade.Mythic; grade++)
            {
                var some = new List<GearItem>();
                foreach (GearItem item in App.State.Items) if ((int)item.Grade == grade && item.Level == 0 && App.State.CanSell(item)) some.Add(item);
                if (some.Count < Forge.FuseCount) continue;
                foreach (GearItem first in some)
                {
                    List<GearItem> same = some.FindAll(each => each.Origin.Slot == first.Origin.Slot);
                    if (same.Count >= Forge.FuseCount) return same.GetRange(0, Forge.FuseCount);
                }
                return some.GetRange(0, Forge.FuseCount);
            }
            return null;
        }

        private void FillFuse()
        {
            List<GearItem> found = Cheapest();
            if (found == null) return;
            made = null;
            feed.Clear();
            feed.AddRange(found);
            Refresh();
        }

        private IEnumerator Fuse()
        {
            if (striking) yield break;
            striking = true;
            yield return Hammer();
            made = Forge.Fuse(App.Library, App.State, feed);
            feed.Clear();
            striking = false;
            Refresh();
            yield return Shine(made.Grade >= GearGrade.Rare);
        }

        /// <summary>그림 위에 얹는 표. 먹을 깔아 글자가 그림에 묻히지 않게 한다.</summary>
        private static void Mark(Transform tile, string word, Color color)
        {
            Image under = Skew.On(InkUi.Fill(tile, "Under", new Color(0.03f, 0.03f, 0.035f, 0.92f)), 0.3f);
            float end = InkUi.Chip(tile, word, 0f, 4f, color, 24f);
            InkUi.Pin(under.gameObject, 0f, 0f, 0f, 4f, end - 8f, 24f, 0f, 0f);
        }

        // ─────────────── 강화 ───────────────

        private void ShowTemper()
        {
            Slot(target, 0f, -40f, 180f, "대상");
            if (target == null)
            {
                Line("벼릴 장비 선택", -240f, InkUi.Black, 28);
                Line("찬 것도 가능. 재료는 남는 장비, 등급이 높을수록 큰 힘", -284f, InkUi.Ash, 22);
                return;
            }
            int heat = target.Heat;
            foreach (GearItem each in feed) heat += each.Worth;
            int after = target.LevelAt(heat);
            Line(target.Name + (after > target.Level ? "   +" + target.Level + " → +" + after : target.Level > 0 ? " +" + target.Level : ""), -232f, GearView.Ink(target.Grade), 32);

            // 다음 단계까지 찬 만큼. 지금 찬 것 위에 넣으려는 재료의 몫이 밝게 얹힌다.
            if (target.Level < GearItem.MaxLevel)
            {
                int at = Mathf.Min(after, GearItem.MaxLevel - 1), floor = target.HeatFor(at), roof = target.HeatFor(at + 1);
                float want = after >= GearItem.MaxLevel ? 1f : (heat - floor) / (float)(roof - floor), have = at > target.Level ? 0f : (target.Heat - floor) / (float)(roof - floor);
                Stripe.Draw(anvil, "Heat", 110, -284, 440, 18, Mathf.Clamp01(want), 0f, InkUi.Gold, new Color(0.2f, 0.18f, 0.16f, 0.25f));
                if (have > 0f) Stripe.Draw(anvil, "HeatNow", 110, -284, 440, 18, Mathf.Clamp01(have), 0f, InkUi.Bronze, Color.clear);
                Line(after >= GearItem.MaxLevel ? "마지막 단계" : "다음 단계까지 " + (roof - heat), -310f, InkUi.Ash, 21);
            }
            else Line(made == target ? "더 벼릴 곳 없음" : "마지막 단계", -290f, InkUi.Bronze, 24);

            float y = -362f;
            for (int i = 0; i < Gear.StatNames.Length; i++)
            {
                var stat = (GearStat)i;
                int now = target.AmountOf(stat), then = now - target.GainAt(stat, target.Level) + target.GainAt(stat, Mathf.Max(after, target.Level));
                if (now == 0 && then == 0) continue;
                Text name = InkUi.Label(anvil, "Stat" + i, Gear.StatNames[i], 24, InkUi.Ash, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, 200, y, 90, 34, 0f, 1f);
                Text value = InkUi.Label(anvil, "Value" + i, now.ToString(), 28, InkUi.Black, TextAnchor.MiddleLeft, true);
                InkUi.Pin(value.gameObject, 0f, 1f, 300, y, 80, 34, 0f, 1f);
                if (then > now)
                {
                    Text more = InkUi.Label(anvil, "Then" + i, "→ " + then, 28, InkUi.Moss, TextAnchor.MiddleLeft, true);
                    InkUi.Pin(more.gameObject, 0f, 1f, 370, y, 120, 34, 0f, 1f);
                }
                y -= 38f;
            }

            Button go = InkUi.Button(anvil, "Temper", feed.Count > 0 ? "강화 · 재료 " + feed.Count : "강화", 28, () => App.StartCoroutine(Temper()), true);
            InkUi.Pin(go.gameObject, 0.5f, 0f, 120, 40, 240, 74, 0.5f, 0f);
            go.interactable = !striking && Forge.WhyNotTemper(App.State, target, feed) == null;
            Button fill = InkUi.Button(anvil, "FillTemper", "일반 · 고급 넣기", 25, FillTemper);
            InkUi.Pin(fill.gameObject, 0.5f, 0f, -126, 40, 230, 74, 0.5f, 0f);
            fill.interactable = !striking && target.Level < GearItem.MaxLevel && Spare().Count > 0;
        }

        /// <summary>아쉽지 않은 재료 — 차지 않은 일반과 고급. 벼려 둔 것은 뺀다.</summary>
        private List<GearItem> Spare()
        {
            var spare = new List<GearItem>();
            foreach (GearItem item in App.State.Items)
                if (item != target && item.Grade <= GearGrade.Fine && item.Level == 0 && App.State.CanSell(item) && !feed.Contains(item)) spare.Add(item);
            spare.Sort((a, b) => a.Worth.CompareTo(b.Worth));
            return spare;
        }

        /// <summary>마지막 단계에 닿을 때까지만 넣는다.</summary>
        private void FillTemper()
        {
            made = null;
            int heat = target.Heat;
            foreach (GearItem each in feed) heat += each.Worth;
            foreach (GearItem each in Spare())
            {
                if (heat >= target.HeatFor(GearItem.MaxLevel)) break;
                feed.Add(each);
                heat += each.Worth;
            }
            Refresh();
        }

        private IEnumerator Temper()
        {
            if (striking) yield break;
            striking = true;
            raisedFrom = target.Level;
            yield return Hammer();
            Forge.Temper(App.State, target, feed);
            feed.Clear();
            made = target;
            striking = false;
            Refresh();
            yield return Shine(target.Level > raisedFrom);
        }

        // ─────────────── 공용 ───────────────

        private void Slot(GearItem item, float x, float y, float size, string ask)
        {
            if (item != null)
            {
                Shard tile = GearView.Tile(anvil, "Slot " + item.Name, item.Origin, item.Grade, size, () => Tap(item));
                InkUi.Pin(tile.gameObject, 0.5f, 1f, x, y, size, size, 0.5f, 1f);
                GearView.Badge(tile.transform, item);
                return;
            }
            RawImage empty = Relics.Type(anvil, "Empty", "", false, 0);          // 빈 나무 틀
            InkUi.Pin(empty.gameObject, 0.5f, 1f, x, y, size, size, 0.5f, 1f);
            Text word = InkUi.Label(empty.transform, "Ask", ask, 25, InkUi.Faint, TextAnchor.MiddleCenter, true);
            InkUi.Place(word.gameObject, 0, 0, 1, 1);
        }

        private void Line(string words, float y, Color ink, int size)
        {
            Text line = InkUi.Label(anvil, "Line", words, size, ink, TextAnchor.MiddleCenter, size >= 24);
            InkUi.Pin(line.gameObject, 0.5f, 1f, 0, y, 640, size + 16, 0.5f, 1f);
        }

        /// <summary>세 번 두드린다. 한 번마다 판이 흔들리고 불빛이 튄다.</summary>
        private IEnumerator Hammer()
        {
            foreach (Button button in anvil.GetComponentsInChildren<Button>()) button.interactable = false;
            for (int i = 0; i < 3; i++)
            {
                Sound.Play("clang", 0.8f, 0.8f + i * 0.12f, 0f);
                for (float t = 0f; t < 0.26f; t += Tick.Step)
                {
                    float left = 1f - t / 0.26f;
                    anvil.localPosition = Random.insideUnitCircle * 9f * left * left;
                    flash.color = new Color(1f, 0.86f, 0.6f, 0.24f * left * left);
                    yield return null;
                }
            }
            anvil.localPosition = Vector3.zero;
        }

        private IEnumerator Shine(bool great)
        {
            Sound.Play(great ? "win" : "heft", great ? 0.6f : 0.8f);
            if (great) Sound.Play("surge", 0.6f);
            for (float t = 0f; t < 0.5f; t += Tick.Step)
            {
                flash.color = new Color(1f, 0.94f, 0.8f, (great ? 0.8f : 0.35f) * Mathf.Clamp01(1f - t / 0.5f));
                yield return null;
            }
            flash.color = Color.clear;
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !(!striking && Dismissed())) yield return null;
        }
    }
}
