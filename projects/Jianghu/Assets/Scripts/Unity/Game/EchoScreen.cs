using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>만상비 — 이긴 적이 있는 이름난 자의 그림자를 고르고, 몇 층에서 만날지 정한다. 한 번에 만상령 하나가 든다.</summary>
    internal sealed class EchoScreen : GameScreen, IVisit
    {
        private readonly Transform list, front;
        private readonly RawImage shadow;
        private readonly List<FoeTemplate> bosses;
        private FoeTemplate chosen;
        private bool done;

        /// <summary>겨루기로 한 사람. 그냥 닫았으면 null.</summary>
        public FoeTemplate Boss { get; private set; }
        public int Depth { get; private set; } = 1;

        public EchoScreen(GameApp app) : base(app, "Echo")
        {
            InkUi.Page(Root);
            shadow = InkUi.Picture(Root, "Shadow", null);
            shadow.color = new Color(0.50f, 0.66f, 0.95f);
            InkUi.Heading(Root, "만상비");
            Button close = InkUi.Button(Root, "CloseEcho", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            bosses = app.Library.BeatenBosses(app.State);
            if (app.Library.FindFirstKey(app.State)) { Sound.Play("coin"); app.Announce(new[] { StoryLibrary.EchoKeyName + " +1   비석 아래에서 발견" }); }
            Goods key = app.Library.EchoKey;
            RawImage icon = InkUi.Picture(Root, "KeyIcon", Resources.Load<Texture2D>("Goods/" + key.Name));
            InkUi.Pin(icon.gameObject, 1f, 1f, -440, -28, 68, 68, 1f, 1f);
            Text held = InkUi.Label(Root, "Keys", key.Name + " " + app.State.CountOf(key), 28, InkUi.Gold, TextAnchor.MiddleLeft, true).Outlined();
            InkUi.Pin(held.gameObject, 1f, 1f, -262, -34, 170, 56, 1f, 1f);
            if (bosses.Count == 0)
            {
                Text none = InkUi.Label(Root, "None", "이름난 자를 꺾으면 그 그림자가 비석에 남음", 28, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
                InkUi.Place(none.gameObject, 0, 0, 1, 1);
                shadow.enabled = false;
                return;
            }
            Image left = InkUi.Panel(Root, "Bosses", 1f, Cut.Paper);
            InkUi.Place(left.gameObject, 0, 0, 0, 1, 60, 40, -500, 116);
            list = InkUi.Group(left.transform, "List").transform;
            front = InkUi.Group(Root, "Front").transform;
            Choose(bosses[bosses.Count - 1]);
        }

        private void Choose(FoeTemplate boss)
        {
            chosen = boss;
            Depth = App.Library.OpenDepth(App.State, boss);
            Refresh();
        }

        private void Refresh()
        {
            JourneyState state = App.State;
            UiFactory.Clear(list);
            RectTransform rows = InkUi.Scroll(list, "Rows");
            float y = -10f;
            foreach (FoeTemplate each in bosses)
            {
                FoeTemplate boss = each;
                Button row = InkUi.Button(rows, "Boss " + boss.Name, boss.Name, 27, () => Choose(boss), boss == chosen);
                InkUi.Pin(row.gameObject, 0f, 1f, 24, y, 378, 62, 0f, 1f);
                y -= 74f;
            }
            rows.sizeDelta = new Vector2(0f, -y + 10f);

            Texture2D bust = DotSheet.LoadPortrait(chosen.Look);
            shadow.enabled = bust != null;
            if (bust != null)
            {
                shadow.texture = bust;
                shadow.uvRect = new Rect(1f, 0f, -1f, 1f);
                InkUi.Pin(shadow.gameObject, 1f, 0f, -230, 0, 720f * bust.width / bust.height, 720, 0.5f, 0f);
            }

            UiFactory.Clear(front);
            Image back = InkUi.Panel(front, "Sheet", 0.94f, Cut.Slab);
            InkUi.Pin(back.gameObject, 0f, 0f, 530, 40, 640, 744, 0f, 0f);
            Transform sheet = back.transform;
            Text name = InkUi.Label(sheet, "Name", chosen.Name, 42, InkUi.Paper, TextAnchor.MiddleLeft, true);
            InkUi.Pin(name.gameObject, 0f, 1f, 44, -30, 400, 58, 0f, 1f);
            int beaten = state.MarkOf(StoryLibrary.BeatenMark(chosen.Name));
            if (beaten > 0)
            {
                Text times = InkUi.Label(sheet, "Times", "꺾은 횟수 " + beaten, 22, InkUi.Faint, TextAnchor.MiddleRight);
                InkUi.Pin(times.gameObject, 1f, 1f, -44, -40, 240, 40, 1f, 1f);
            }

            Text head = InkUi.Label(sheet, "Head", "보물", 25, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 44, -106, 200, 36, 0f, 1f);
            for (int i = 0; i < chosen.Treasures.Count; i++)
            {
                Treasure treasure = chosen.Treasures[i];
                float top = -150f - i * 134f;
                Shard tile = GearView.Tile(sheet, "Treasure" + i, treasure.Gear, treasure.Gear.Low, 112f, null);
                InkUi.Pin(tile.gameObject, 0f, 1f, 44, top, 112, 112, 0f, 1f);
                Text what = InkUi.Label(sheet, "What" + i, treasure.Gear.Name, 28, GearView.Glow(treasure.Gear.Low), TextAnchor.MiddleLeft, true);
                InkUi.Pin(what.gameObject, 0f, 1f, 176, top - 2, 300, 38, 0f, 1f);
                var plain = new GearItem(treasure.Gear, treasure.Gear.Low);
                Text kind = InkUi.Label(sheet, "Kind" + i, GearView.KindOf(plain) + (state.Has(treasure.Gear) ? "   보유" : ""), 21, InkUi.Faint, TextAnchor.MiddleLeft);
                InkUi.Pin(kind.gameObject, 0f, 1f, 176, top - 40, 300, 32, 0f, 1f);
                Text gives = InkUi.Label(sheet, "Gives" + i, GearView.Words(plain), 22, InkUi.Paper, TextAnchor.MiddleLeft);
                InkUi.Pin(gives.gameObject, 0f, 1f, 176, top - 74, 320, 32, 0f, 1f);
                Text odds = InkUi.Label(sheet, "Odds" + i, (Loot.TreasurePermille(state, treasure, Depth) / 10f).ToString("0.#") + "%", 32, InkUi.Paper, TextAnchor.MiddleRight, true);
                InkUi.Pin(odds.gameObject, 1f, 1f, -44, top - 32, 130, 48, 1f, 1f);
            }

            int open = App.Library.OpenDepth(state, chosen);
            Text floor = InkUi.Label(sheet, "Floor", Depth + "층", 40, InkUi.Paper, TextAnchor.MiddleCenter, true);
            InkUi.Pin(floor.gameObject, 0.5f, 0f, 0, 208, 140, 60, 0.5f, 0f);
            Button up = InkUi.Button(sheet, "Shallower", "얕은 층", 23, () => { Depth--; Refresh(); }), down = InkUi.Button(sheet, "Deeper", "깊은 층", 23, () => { Depth++; Refresh(); });
            InkUi.Pin(up.gameObject, 0f, 0f, 44, 210, 180, 56, 0f, 0f);
            InkUi.Pin(down.gameObject, 1f, 0f, -44, 210, 180, 56, 1f, 0f);
            up.interactable = Depth > 1;
            down.interactable = Depth < open;
            Text note = InkUi.Label(sheet, "Note", "깊을수록 강한 상대, 높은 보물 확률", 21, InkUi.Faint, TextAnchor.MiddleCenter);
            InkUi.Pin(note.gameObject, 0.5f, 0f, 0, 164, 540, 34, 0.5f, 0f);
            bool ready = state.CountOf(App.Library.EchoKey) > 0;
            Button fight = InkUi.Button(sheet, "FaceEcho", ready ? "겨루기   " + StoryLibrary.EchoKeyName + " 1" : StoryLibrary.EchoKeyName + " 없음", 29, () => { Boss = chosen; done = true; }, true);
            InkUi.Pin(fight.gameObject, 0.5f, 0f, 0, 66, 360, 80, 0.5f, 0f);
            fight.interactable = ready;
            Text source = InkUi.Label(sheet, "Source", "만상령을 얻는 곳   인연의 단계 보상, 일부 공고", 20, InkUi.Faint, TextAnchor.MiddleCenter);
            InkUi.Pin(source.gameObject, 0.5f, 0f, 0, 24, 560, 32, 0.5f, 0f);
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !Dismissed()) yield return null;
        }
    }
}
