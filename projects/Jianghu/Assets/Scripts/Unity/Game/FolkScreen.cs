using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 인연 — 고을마다 사귄 사람들. 왼쪽에서 고을을 고르면 가운데에 그 고을의 명성과 사람들이, 오른쪽에 고른 사람의 사연과 보상이 선다.
    /// 만나지 않은 사람은 검은 그림자로만 보인다. 마지막 단계의 보상은 받기 전까지 알려 주지 않는다.
    /// </summary>
    internal sealed class FolkScreen : GameScreen, IVisit
    {
        private const float CardWide = 178f, CardTall = 150f, SheetWide = 624f, FameTall = 322f;
        private const string Hidden = "???";

        private readonly Transform towns, middle, sheet;
        private string town;
        private Acquaintance open;
        private bool done;

        public FolkScreen(GameApp app) : base(app, "FolkRoom")
        {
            InkUi.Page(Root);
            InkUi.Heading(Root, "인연");
            Button close = InkUi.Button(Root, "CloseFolk", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            towns = InkUi.Place(InkUi.Group(Root, "Towns"), 0, 0, 0, 1, 52, 40, -290, 126);
            middle = InkUi.Place(InkUi.Group(Root, "Middle"), 0, 0, 1, 1, 306, 40, 700, 116);
            Image right = InkUi.Panel(Root, "Sheet", 1f, Cut.Paper);
            InkUi.Place(right.gameObject, 1, 0, 1, 1, -SheetWide - 56f, 40, 56, 116);
            sheet = InkUi.Group(right.transform, "Body").transform;

            town = app.Library.TownHere(app.State);
            if (app.Library.FameOf(town) == null) town = app.Library.Fames[0].Town;
            Turn(town);
        }

        private void Turn(string to)
        {
            town = to;
            open = null;
            List<Acquaintance> people = App.Library.CircleIn(town, App.State);
            foreach (Acquaintance each in people) if (open == null && each.IsMet(App.State)) open = each;
            if (open == null && people.Count > 0) open = people[0];
            Refresh();
        }

        private void Refresh()
        {
            DrawTowns();
            UiFactory.Clear(middle);
            DrawFame();
            DrawPeople();
            UiFactory.Clear(sheet);
            if (open != null) DrawPerson(open);
        }

        // ─────────────── 고을 ───────────────

        private void DrawTowns()
        {
            UiFactory.Clear(towns);
            float y = 0f;
            foreach (Fame each in App.Library.Fames)
            {
                Fame fame = each;
                Button tab = InkUi.Button(towns, "Town " + fame.Town, "", 24, () => Turn(fame.Town), fame.Town == town);
                InkUi.Pin(tab.gameObject, 0f, 1f, 0, y, 226, 60, 0f, 1f);
                Color ink = fame.Town == town ? InkUi.Gold : InkUi.Paper;
                Text name = InkUi.Label(tab.transform, "Name", fame.Town, 25, ink, TextAnchor.MiddleLeft, true);
                InkUi.Place(name.gameObject, 0, 0, 1, 1, 26, 0, 56, 0);
                RawImage plate = Relics.Show(tab.transform, "Plaque", RelicKind.Plaque, App.Library.FameLevel(fame.Town, App.State));
                InkUi.Pin(plate.gameObject, 1f, 0.5f, -22, 2, 46, 46, 1f, 0.5f);
                y -= 72f;
            }
        }

        /// <summary>고을의 명성 — 지금 걸린 명패와, 단계마다 새로 걸릴 명패. 얻는 것은 그 아래에 적는다.</summary>
        private void DrawFame()
        {
            StoryLibrary library = App.Library;
            Fame fame = library.FameOf(town);
            int score = library.FameIn(town, App.State), level = library.FameLevel(town, App.State);
            Shard panel = InkUi.Panel(middle, "Fame", 0.96f, Cut.Slab);
            InkUi.Place(panel.gameObject, 0, 1, 1, 1, 0, -FameTall, 0, 0);
            Transform body = panel.transform;
            Text head = InkUi.Label(body, "Head", town + "의 명성", 30, InkUi.Paper, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 226, -40, 310, 44, 0f, 1f);
            Text next = InkUi.Label(body, "Next", level < fame.Tiers.Count ? "다음   " + fame.Tiers[level].Name : "가장 높은 명패", 21, InkUi.Faint, TextAnchor.MiddleLeft);
            InkUi.Pin(next.gameObject, 0f, 1f, 226, -86, 320, 32, 0f, 1f);
            for (int i = 0; i < fame.Tiers.Count; i++)
            {
                Fame.Tier tier = fame.Tiers[i];
                bool got = i < level;
                float x = 28f + i * 176f;
                RawImage small = Relics.Show(body, "Plate" + i, RelicKind.Plaque, i + 1);
                InkUi.Pin(small.gameObject, 0f, 1f, x, -178, 58, 58, 0f, 1f);
                if (!got) small.color = new Color(0.45f, 0.44f, 0.43f);
                Text name = InkUi.Label(body, "Tier" + i, tier.Name, 18, got ? InkUi.Gold : InkUi.Faint, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, x + 64f, -182, 98, 54, 0f, 1f);
                var gains = new List<string>();
                foreach (Boon boon in tier.Boons) gains.Add(Brief(boon));
                Text gain = InkUi.Label(body, "Gains" + i, string.Join("\n", gains), 18, got ? InkUi.Jade : InkUi.Faint, TextAnchor.UpperLeft);
                gain.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(gain.gameObject, 0f, 1f, x + 4f, -240, 168, 84, 0f, 1f);
            }
            RawImage plaque = Relics.Show(body, "Plaque", RelicKind.Plaque, level);
            InkUi.Pin(plaque.gameObject, 0f, 1f, 22, 6, 186, 186, 0f, 1f);
            Text called = InkUi.Label(plaque.transform, "Called", level == 0 ? "낯선 손님" : fame.Tiers[level - 1].Name, 22, level == 0 ? new Color(0.24f, 0.13f, 0.06f) : level == 1 ? InkUi.Paper : InkUi.Gold, TextAnchor.MiddleCenter, true);
            InkUi.Place(called.gameObject, 0.13f, 0.08f, 0.87f, 0.52f);
            plaque.raycastTarget = true;
            Tooltip.Under(plaque.gameObject, "명성 " + score + " / 100");
        }

        /// <summary>물건 그림 곁이나 명패 아래에 적는 짧은 말.</summary>
        private static string Brief(Boon boon)
        {
            switch (boon.Kind)
            {
                case BoonKind.Gear: return Gear.GradeNames[(int)boon.Grade] + " " + boon.Gear.Name;
                case BoonKind.Art: return boon.Art.Name;
                case BoonKind.Care: return "휴식 회복 +" + boon.Amount;
                case BoonKind.Shelf: return (boon.Gear != null ? boon.Gear.Name : boon.Goods.Name) + " 판매";
                default: return boon.Text;
            }
        }

        /// <summary>받는 것의 그림. 손에 잡히지 않는 것은 서찰로 적어 준다.</summary>
        private static RawImage Token(Transform parent, Boon boon)
        {
            switch (boon.Kind)
            {
                case BoonKind.Silver: return Relics.Show(parent, "Token", RelicKind.String, 0);
                case BoonKind.Art: return Relics.Show(parent, "Token", RelicKind.Book, (int)boon.Art.Kind);
            }
            Texture2D drawn = boon.Gear != null ? Resources.Load<Texture2D>("Gear/" + boon.Gear.Picture) : boon.Goods != null ? Resources.Load<Texture2D>("Goods/" + boon.Goods.Name) : null;
            return drawn != null ? InkUi.Picture(parent, "Token", drawn) : Relics.Show(parent, "Token", RelicKind.Letter, 0);
        }

        /// <summary>그림과 이름을 왼쪽부터 늘어놓고, 자리가 모자라면 다음 줄로 내린다. 차지한 높이를 돌려준다.</summary>
        private static float Lay(Transform rows, List<(RawImage token, string word)> gifts, float left, float y, float wide, bool lit)
        {
            const float size = 38f, line = 46f;
            float x = 0f, top = y;
            foreach ((RawImage token, string word) in gifts)
            {
                Text name = InkUi.Label(rows, "Gift", word, 21, lit ? InkUi.Black : InkUi.Ash, TextAnchor.MiddleLeft, lit);
                float need = size + 6f + name.preferredWidth + 4f;
                if (x > 0f && x + need > wide) { x = 0f; y -= line; }
                InkUi.Pin(token.gameObject, 0f, 1f, left + x, y - 2f, size, size, 0f, 1f);
                if (!lit) token.color = new Color(1f, 1f, 1f, 0.45f);
                InkUi.Pin(name.gameObject, 0f, 1f, left + x + size + 6f, y, name.preferredWidth + 4f, size + 4f, 0f, 1f);
                x += need + 14f;
            }
            return top - y + line;
        }

        /// <summary>
        /// 호감도(0~100)를 붉은 실의 길이로 옮긴다. 단계에 이르면 그 매듭이 다 물들고, 다음 단계에 못 미치면 다음 매듭 앞에서 멈춘다.
        /// </summary>
        private static float Tied(int score)
        {
            for (int i = 1; i < Bond.Names.Length; i++)
            {
                int from = Bond.ScoreAt(i - 1), to = Bond.ScoreAt(i);
                if (score < to) return Mathf.Lerp(KnotEnds[i - 1], KnotStarts[i], (score - from) / (float)(to - from));
            }
            return 1f;
        }

        // 그림(Ui/Relic/Thread)에서 안면 · 벗 · 지기의 매듭이 시작하고 끝나는 자리. 지기의 끝은 술까지다.
        private static readonly float[] KnotStarts = { 0f, 0.27f, 0.555f, 0.825f }, KnotEnds = { 0f, 0.345f, 0.66f, 1f }, KnotMiddles = { 0f, 0.307f, 0.608f, 0.883f };

        // ─────────────── 사람들 ───────────────

        private void DrawPeople()
        {
            JourneyState state = App.State;
            List<Acquaintance> people = App.Library.CircleIn(town, state);
            Image back = InkUi.Panel(middle, "People", 1f, Cut.Paper);
            InkUi.Place(back.gameObject, 0, 0, 1, 1, 0, 0, 0, FameTall + 16f);
            RectTransform rows = InkUi.Scroll(back.transform, "Faces " + town);
            Text met = InkUi.Label(rows, "Met", "만난 사람 " + people.FindAll(p => p.IsMet(state)).Count + " / " + people.Count, 22, InkUi.Bronze, TextAnchor.MiddleLeft, true);
            InkUi.Pin(met.gameObject, 0f, 1f, 30, -6, 400, 34, 0f, 1f);
            for (int i = 0; i < people.Count; i++)
            {
                Acquaintance kin = people[i];
                bool known = kin.IsMet(state);
                Shard card = Shard.Make(rows, "Kin " + kin.Name, Cut.Slab, 1f, kin == open);
                card.raycastTarget = true;
                InkUi.Pin(card.gameObject, 0f, 1f, 24 + i % 3 * (CardWide + 6f), -48 - i / 3 * (CardTall + 10f), CardWide, CardTall, 0f, 1f);
                var press = card.gameObject.AddComponent<InkButton>();
                press.targetGraphic = card;
                press.transition = Selectable.Transition.None;
                press.onClick.AddListener(() => { open = kin; Sound.Play("page", 0.8f); Refresh(); });

                RectTransform ring = InkUi.Pin(InkUi.Fill(card.transform, "Ring", kin == open ? InkUi.Gold : new Color(0.33f, 0.31f, 0.30f)).gameObject, 0.5f, 1f, 0, -12, 82, 82, 0.5f, 1f);
                ring.GetComponent<Image>().sprite = InkUi.Frame("disc");
                Image hole = InkUi.Fill(ring, "Hole", new Color(0.80f, 0.77f, 0.70f));
                hole.sprite = InkUi.Frame("disc");
                hole.gameObject.AddComponent<Mask>();
                InkUi.Place(hole.gameObject, 0, 0, 1, 1, 4, 4, 4, 4);
                Bust(hole.transform, kin.Look, known, true);
                Text name = InkUi.Label(card.transform, "Name", known ? kin.Name : Hidden, 21, known ? kin == open ? InkUi.Gold : InkUi.Paper : InkUi.Faint, TextAnchor.MiddleCenter, true);
                InkUi.Pin(name.gameObject, 0.5f, 0f, 0, 26, CardWide - 14f, 30, 0.5f, 0f);
                if (!known) continue;
                RectTransform thread = Relics.Thread(card.transform, "Thread", Bond.IsWary(state, kin.Name) ? 0f : Tied(Bond.Score(state, kin.Name)), 144f, out float slim);
                InkUi.Pin(thread.gameObject, 0.5f, 0f, 0, 10, 144f, slim, 0.5f, 0f);
                if (kin.NextGift(state) != null || App.Library.KeysDue(state, kin) > 0) InkUi.Pin(InkUi.Icon(card.transform, Glyph.Gift).gameObject, 1f, 1f, -10, -8, 38, 38, 1f, 1f);       // 건네받을 것이 있다
            }
            rows.sizeDelta = new Vector2(0f, 60f + (people.Count + 2) / 3 * (CardTall + 10f));
        }

        /// <summary>얼굴. 만나지 않았으면 그림자만 비친다.</summary>
        private static RawImage Bust(Transform parent, string look, bool known, bool face)
        {
            Texture2D bust = DotSheet.LoadPortrait(look);
            RawImage picture = InkUi.Picture(parent, "Bust", bust);
            picture.enabled = bust != null;
            if (!known) picture.color = new Color(0.05f, 0.045f, 0.05f);
            if (face && bust != null) picture.uvRect = BattleTally.FaceOf(bust);
            InkUi.Place(picture.gameObject, 0, 0, 1, 1);
            return picture;
        }

        // ─────────────── 한 사람 ───────────────

        private void DrawPerson(Acquaintance kin)
        {
            JourneyState state = App.State;
            bool known = kin.IsMet(state), wary = known && Bond.IsWary(state, kin.Name);
            int score = known ? Bond.Score(state, kin.Name) : 0, level = known ? Bond.Level(state, kin.Name) : -1;
            const float left = 200f, inner = SheetWide - 64f;

            Image frame = InkUi.Fill(sheet, "Frame", new Color(0.80f, 0.77f, 0.70f));
            InkUi.Pin(frame.gameObject, 0f, 1f, 32, -26, 148, 168, 0f, 1f);
            frame.gameObject.AddComponent<RectMask2D>();
            RawImage bust = Bust(frame.transform, kin.Look, known, false);
            if (bust.texture != null)
            {
                Rect face = BattleTally.FaceOf((Texture2D)bust.texture);
                float tall = 0.62f, wide = tall * bust.texture.height / bust.texture.width * 148f / 168f;
                bust.uvRect = new Rect(face.center.x - wide * 0.5f, face.center.y - tall * 0.56f, wide, tall);
            }
            Write(sheet, "Name", known ? kin.Name : Hidden, 38, known ? InkUi.Bronze : InkUi.Ash, left, -24f, 390f, 50f, true);
            Write(sheet, "About", known ? kin.About : "아직 만나지 않은 사람", 22, InkUi.Black, left, -76f, 400f, 32f);
            Write(sheet, "Where", kin.PlaceName, 22, InkUi.Slate, left, -110f, 400f, 32f, true);
            if (kin.Likes.Count > 0)
            {
                Write(sheet, "LikeHead", "좋아하는 것", 21, InkUi.Ash, left, -150f, 110f, 32f);
                Write(sheet, "Likes", level >= 1 ? string.Join(" · ", kin.Likes) : Hidden, 22, level >= 1 ? InkUi.Moss : InkUi.Ash, left + 118f, -150f, 280f, 32f, true);
            }

            Write(sheet, "ScoreHead", "호감도", 24, InkUi.Bronze, 32f, -210f, 90f, 36f, true);
            Write(sheet, "Level", !known ? Hidden : wary ? "경계" : Bond.Names[level], 26, wary ? InkUi.Ash : InkUi.Crimson, 118f, -209f, 120f, 36f, true);
            RectTransform thread = Relics.Thread(sheet, "Bond", wary ? 0f : Tied(score), inner, out float slim);
            InkUi.Pin(thread.gameObject, 0f, 1f, 32, -240, inner, slim, 0f, 1f);
            for (int i = 1; i < Bond.Names.Length; i++)
            {
                Text mark = InkUi.Label(sheet, "Mark" + i, Bond.Names[i], 20, level >= i ? InkUi.Crimson : InkUi.Ash, TextAnchor.MiddleCenter, true);
                InkUi.Pin(mark.gameObject, 0f, 1f, 32f + inner * KnotMiddles[i], -292f, 80, 28, 0.5f, 1f);
            }
            foreach (Graphic part in thread.GetComponentsInChildren<Graphic>()) part.raycastTarget = true;
            Tooltip.Under(thread.gameObject, "호감도 " + score + " / 100");

            Transform rest = InkUi.Place(InkUi.Group(sheet, "Rest"), 0, 0, 1, 1, 0, 4, 0, 326);
            thread.SetAsLastSibling();          // 뜬 글이 아래 줄에 가리지 않게
            RectTransform rows = InkUi.Scroll(rest, "More " + kin.Name);
            float y = 0f;
            Write(rows, "GiftHead", "단계별 보상", 23, InkUi.Bronze, 32f, y, 300f, 32f, true);
            y -= 36f;
            foreach (BondGift gift in kin.Gifts)
            {
                bool taken = kin.HasTaken(state, gift), reached = level >= gift.Level, last = gift.Level == Bond.Names.Length - 1;
                Write(rows, "GiftLevel", Bond.Names[gift.Level], 22, reached ? InkUi.Crimson : InkUi.Ash, 32f, y, 60f, 42f, true);
                var gifts = new List<(RawImage, string)>();
                if (last && !taken) gifts.Add((Relics.Show(rows, "Token", RelicKind.Letter, 0), Hidden));
                else foreach (Boon boon in gift.Boons) if (boon.Kind != BoonKind.Mate) gifts.Add((Token(rows, boon), Brief(boon)));       // 동행은 조건과 함께 따로 적는다
                float tall = Lay(rows, gifts, 96f, y, 346f, reached);
                Text note = InkUi.Label(rows, "Note", taken ? "받음" : reached ? "말을 걸면 받음" : "", 19, taken ? InkUi.Moss : InkUi.Crimson, TextAnchor.MiddleRight, true);
                InkUi.Pin(note.gameObject, 0f, 1f, 32f + inner, y, 150, 42, 1f, 1f);
                y -= tall;
            }
            if (known && !wary)
            {
                int wait = App.Library.DaysToKey(state, kin);
                Write(rows, "KeepHead", "이후", 22, wait >= 0 ? InkUi.Crimson : InkUi.Ash, 32f, y, 60f, 42f, true);
                RawImage key = InkUi.Picture(rows, "Token", Resources.Load<Texture2D>("Goods/" + StoryLibrary.EchoKeyName));
                float high = Lay(rows, new List<(RawImage, string)> { (key, StoryLibrary.KeyDays + "일마다 " + StoryLibrary.EchoKeyName) }, 96f, y, 346f, wait >= 0);
                Text when = InkUi.Label(rows, "KeepWhen", wait < 0 ? "지기부터" : wait == 0 ? "말을 걸면 받음" : wait + "일 뒤", 19, wait == 0 ? InkUi.Crimson : InkUi.Ash, TextAnchor.MiddleRight, true);
                InkUi.Pin(when.gameObject, 0f, 1f, 32f + inner, y, 150, 42, 1f, 1f);
                y -= high;
            }
            Companion mate = App.Library.CompanionOf(kin.Name);
            if (mate != null && known)
            {
                bool with = mate.IsWith(state);
                Write(rows, "MateHead", "동행", 22, with || mate.IsRipe(state) ? InkUi.Crimson : InkUi.Ash, 32f, y, 60f, 32f, true);
                Write(rows, "Mate", with ? "함께 걷는 중" : mate.RecruitText(state), 21, with ? InkUi.Moss : InkUi.Black, 96f, y, 400f, 32f, with);
                y -= 36f;
            }
            y -= 12f;
            Write(rows, "FactHead", "알게 된 것", 23, InkUi.Bronze, 32f, y, 300f, 32f, true);
            y -= 38f;
            List<Fact> facts = kin.Known(state);
            foreach (Fact fact in facts)
            {
                Text line = InkUi.Label(rows, "Fact", fact.Text, 21, InkUi.Black, TextAnchor.UpperLeft);
                InkUi.Pin(line.gameObject, 0f, 1f, 32, y, inner, 60, 0f, 1f);
                float high = line.preferredHeight;
                line.rectTransform.sizeDelta = new Vector2(inner, high + 4f);
                y -= high + 10f;
            }
            for (int i = known ? Mathf.Max(0, level) + 1 : 0; i < Bond.Names.Length; i++)
            {
                Write(rows, "Locked", Hidden, 21, InkUi.Ash, 32f, y, 60f, 30f, true);
                Write(rows, "LockedAt", i == 0 ? "만나면 공개" : Bond.Names[i] + " 단계에 공개", 19, InkUi.Ash, 96f, y, 300f, 30f);
                y -= 32f;
            }
            rows.sizeDelta = new Vector2(0f, -y + 10f);
        }

        private static Text Write(Transform parent, string name, string word, int size, Color ink, float x, float y, float wide, float tall, bool bold = false)
        {
            Text text = InkUi.Label(parent, name, word, size, ink, TextAnchor.MiddleLeft, bold);
            InkUi.Pin(text.gameObject, 0f, 1f, x, y, wide, tall, 0f, 1f);
            return text;
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !Dismissed(KeyCode.B)) yield return null;
        }
    }
}
