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
        private const float CardWide = 178f, CardTall = 150f, SheetWide = 624f;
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
                Text score = InkUi.Label(tab.transform, "Score", App.Library.FameIn(fame.Town, App.State).ToString(), 22, InkUi.Faint, TextAnchor.MiddleRight, true);
                InkUi.Place(score.gameObject, 0, 0, 1, 1, 60, 0, 24, 0);
                y -= 72f;
            }
        }

        /// <summary>고을의 명성 — 얼마나 찼고, 단계마다 무엇을 얻는가.</summary>
        private void DrawFame()
        {
            StoryLibrary library = App.Library;
            Fame fame = library.FameOf(town);
            int score = library.FameIn(town, App.State), level = library.FameLevel(town, App.State);
            Shard panel = InkUi.Panel(middle, "Fame", 0.96f, Cut.Slab);
            InkUi.Place(panel.gameObject, 0, 1, 1, 1, 0, -292, 0, 0);
            Transform body = panel.transform;
            Text head = InkUi.Label(body, "Head", town + "의 명성", 28, InkUi.Paper, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 34, -14, 290, 44, 0f, 1f);
            Text called = InkUi.Label(body, "Called", level == 0 ? "낯선 손님" : fame.Tiers[level - 1].Name, 25, level == 0 ? InkUi.Faint : InkUi.Gold, TextAnchor.MiddleRight, true);
            InkUi.Pin(called.gameObject, 1f, 1f, -34, -14, 270, 44, 1f, 1f);
            const float wide = 440f;
            Gauge bar = InkUi.Bar(body, "Bar", InkUi.Gold);
            InkUi.Pin(bar.gameObject, 0f, 1f, 34, -64, wide, 20, 0f, 1f);
            bar.Set(score / 100f, true);
            Text count = InkUi.Label(body, "Count", score + " / 100", 22, InkUi.Paper, TextAnchor.MiddleRight, true);
            InkUi.Pin(count.gameObject, 1f, 1f, -34, -56, 100, 36, 1f, 1f);
            for (int i = 0; i < fame.Tiers.Count; i++)
            {
                Fame.Tier tier = fame.Tiers[i];
                bool got = i < level;
                float y = -98f - i * 60f;
                Notch(body, 34f + wide * tier.Need / 100f, -64f, 20f, got);
                Text need = InkUi.Label(body, "Need" + i, tier.Need.ToString(), 25, got ? InkUi.Gold : InkUi.Faint, TextAnchor.MiddleCenter, true);
                InkUi.Pin(need.gameObject, 0f, 1f, 28, y, 48, 44, 0f, 1f);
                Text name = InkUi.Label(body, "Tier" + i, tier.Name, 20, got ? InkUi.Paper : InkUi.Faint, TextAnchor.LowerLeft, true);
                InkUi.Pin(name.gameObject, 0f, 1f, 88, y + 2, 460, 24, 0f, 1f);
                Text gains = InkUi.Label(body, "Gains" + i, Words(tier.Boons), 19, got ? InkUi.Jade : InkUi.Faint, TextAnchor.UpperLeft);
                gains.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(gains.gameObject, 0f, 1f, 88, y - 25, 490, 28, 0f, 1f);
            }
        }

        /// <summary>막대 위에 단계의 문턱을 긋는다.</summary>
        private static void Notch(Transform parent, float x, float y, float tall, bool passed)
        {
            Image line = Skew.On(InkUi.Fill(parent, "Notch", passed ? InkUi.Paper : new Color(0.62f, 0.60f, 0.57f)), 0.3f);
            InkUi.Pin(line.gameObject, 0f, 1f, x, y + 4f, 4, tall + 8f, 0.5f, 1f);
        }

        private static string Words(IReadOnlyList<Boon> boons)
        {
            var words = new List<string>();
            foreach (Boon boon in boons) if (boon.Kind != BoonKind.Mate) words.Add(boon.Text);       // 동행은 조건과 함께 따로 적는다
            return string.Join("   ", words);
        }

        // ─────────────── 사람들 ───────────────

        private void DrawPeople()
        {
            JourneyState state = App.State;
            List<Acquaintance> people = App.Library.CircleIn(town, state);
            Image back = InkUi.Panel(middle, "People", 1f, Cut.Paper);
            InkUi.Place(back.gameObject, 0, 0, 1, 1, 0, 0, 0, 312);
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
                Gauge bar = InkUi.Bar(card.transform, "Bar", Bond.IsWary(state, kin.Name) ? InkUi.Faint : InkUi.Blood);
                InkUi.Pin(bar.gameObject, 0.5f, 0f, 0, 12, 132, 12, 0.5f, 0f);
                bar.Set(Bond.Score(state, kin.Name) / 100f, true);
                if (kin.NextGift(state) != null) InkUi.Pin(InkUi.Icon(card.transform, Glyph.Gift).gameObject, 1f, 1f, -10, -8, 38, 38, 1f, 1f);       // 건네받을 것이 있다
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
            Text count = InkUi.Label(sheet, "Score", score + " / 100", 24, InkUi.Black, TextAnchor.MiddleRight, true);
            InkUi.Pin(count.gameObject, 0f, 1f, 32f + inner, -210f, 160, 36, 1f, 1f);
            Gauge bar = InkUi.Bar(sheet, "Bond", InkUi.Blood);
            InkUi.Pin(bar.gameObject, 0f, 1f, 32, -250, inner, 24, 0f, 1f);
            bar.Set(score / 100f, true);
            for (int i = 1; i < Bond.Names.Length; i++)
            {
                int need = Bond.ScoreAt(i);
                if (need < 100) Notch(sheet, 32f + inner * need / 100f, -250f, 24f, level >= i);
                Text mark = InkUi.Label(sheet, "Mark" + i, Bond.Names[i] + " " + need, 19, level >= i ? InkUi.Crimson : InkUi.Ash, need < 100 ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight, true);
                InkUi.Pin(mark.gameObject, 0f, 1f, 32f + inner * need / 100f, -280f, 120, 28, need < 100 ? 0.5f : 1f, 1f);
            }

            Transform rest = InkUi.Place(InkUi.Group(sheet, "Rest"), 0, 0, 1, 1, 0, 4, 0, 312);
            RectTransform rows = InkUi.Scroll(rest, "More " + kin.Name);
            float y = 0f;
            Write(rows, "GiftHead", "단계별 보상", 23, InkUi.Bronze, 32f, y, 300f, 32f, true);
            y -= 36f;
            BondGift ready = kin.NextGift(state);
            foreach (BondGift gift in kin.Gifts)
            {
                bool taken = kin.HasTaken(state, gift), reached = level >= gift.Level, last = gift.Level == Bond.Names.Length - 1;
                Write(rows, "GiftLevel", Bond.Names[gift.Level], 22, reached ? InkUi.Crimson : InkUi.Ash, 32f, y, 60f, 32f, true);
                Write(rows, "Gift", last && !taken ? Hidden : Words(gift.Boons), 21, reached ? InkUi.Black : InkUi.Ash, 96f, y, 360f, 32f, reached);
                Text note = InkUi.Label(rows, "Note", taken ? "받음" : reached ? "말을 걸면 받음" : "", 19, taken ? InkUi.Moss : InkUi.Crimson, TextAnchor.MiddleRight, true);
                InkUi.Pin(note.gameObject, 0f, 1f, 32f + inner, y, 150, 32, 1f, 1f);
                y -= 36f;
            }
            Companion mate = App.Library.CompanionOf(kin.Name);
            if (mate != null && known)
            {
                bool with = mate.IsWith(state);
                Write(rows, "MateHead", "동행", 22, with || mate.IsRipe(state) ? InkUi.Crimson : InkUi.Ash, 32f, y, 60f, 32f, true);
                Write(rows, "Mate", with ? "함께 걷는 중" : mate.RecruitText, 21, with ? InkUi.Moss : InkUi.Black, 96f, y, 400f, 32f, with);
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
