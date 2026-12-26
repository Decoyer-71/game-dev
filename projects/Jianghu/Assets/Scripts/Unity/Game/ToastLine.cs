using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 화면 위쪽에 잠깐 떴다 사라지는 알림. 은전과 심득처럼 짧은 것은 한 줄에 늘어놓고, 무공이나 장비처럼 귀한 것은 그림과 이름이 든 패로 하나씩 꽂힌다.
    /// 한꺼번에 많이 오면 넷까지만 보이고 나머지는 차례를 기다린다. 글을 어떻게 나누는지는 <see cref="NewsLine"/> 이 정한다.
    /// </summary>
    internal sealed class ToastLine : MonoBehaviour
    {
        private const float Seconds = 3.2f, Hurried = 1.9f, Come = 0.22f, Go = 0.35f, Gap = 10f;

        /// <summary>함께 보이는 줄의 수.</summary>
        private const int Most = 4;

        /// <summary>패 하나의 가장 넓은 너비. 넘치는 글은 줄을 바꾼다.</summary>
        private const float Widest = 600f;

        private sealed class Row
        {
            public RectTransform Rect;
            public CanvasGroup Veil;
            public Transform Seal;
            public Image Glint;
            public float Age, Y, Tall, Pop = 0.5f;
            public bool Placed;
        }

        private GameApp app;
        private bool hushed;
        private float wait;
        private readonly Queue<List<NewsLine>> waiting = new Queue<List<NewsLine>>();
        private readonly List<Row> rows = new List<Row>();

        /// <summary>영상이 도는 동안에는 알림을 감추고 시계도 멈춘다. 끝나면 이어서 보인다.</summary>
        public void Hush(bool on) => hushed = on;

        public bool Busy => rows.Count > 0 || waiting.Count > 0;

        public static ToastLine Build(Transform parent, GameApp app)
        {
            // 마을 화면의 왼쪽 위 줄(-68 까지) 아래에서 시작한다
            GameObject go = InkUi.Group(parent, "Toasts");
            InkUi.Pin(go, 0.5f, 1f, 0f, -82f, Widest, 10f, 0.5f, 1f);
            var line = go.AddComponent<ToastLine>();
            line.app = app;
            return line;
        }

        /// <summary>한꺼번에 온 소식. 짧은 것은 모아 한 줄로, 나머지는 하나씩 줄을 세운다.</summary>
        public void Tell(List<NewsLine> news)
        {
            List<NewsLine> brief = news.FindAll(n => n.IsBrief);
            foreach (NewsLine each in news) if (!each.IsBrief) waiting.Enqueue(new List<NewsLine> { each });
            for (int i = 0; i < brief.Count; i += 4) waiting.Enqueue(brief.GetRange(i, Mathf.Min(4, brief.Count - i)));
        }

        private void Update()
        {
            foreach (Row row in rows) if (hushed) row.Veil.alpha = 0f;
            if (hushed || app.Dark) return;             // 막이 내린 동안에는 시계를 멈춘다. 안 그러면 보기도 전에 지나간다
            wait -= Tick.Step;
            if (waiting.Count > 0 && rows.Count < Most && wait <= 0f)
            {
                List<NewsLine> next = waiting.Dequeue();
                rows.Add(next[0].IsBrief ? Strip(next) : Card(next[0]));
                wait = 0.12f;
            }
            float stay = waiting.Count > 0 ? Hurried : Seconds, y = 0f;
            for (int i = 0; i < rows.Count; i++)
            {
                Row row = rows[i];
                row.Age += Tick.Step;
                if (row.Age >= stay) row.Age = Mathf.Max(row.Age, Seconds);             // 뒤가 밀렸으면 일찍 물러난다
                float leave = Mathf.Clamp01((row.Age - Seconds) / Go), come = 1f - Mathf.Pow(1f - Mathf.Clamp01(row.Age / Come), 3f);
                row.Y = row.Placed ? Mathf.Lerp(row.Y, y, 1f - Mathf.Exp(-14f * Tick.Step)) : y;
                row.Placed = true;
                row.Rect.anchoredPosition = new Vector2(Mathf.Lerp(-70f, 0f, come) + 60f * leave * leave, row.Y);
                row.Veil.alpha = come * (1f - leave);
                float pop = Mathf.Clamp01((row.Age - 0.08f) / 0.22f);
                row.Seal.localScale = Vector3.one * (1f + row.Pop * Mathf.Pow(1f - pop, 2f));
                row.Glint.color = new Color(1f, 0.95f, 0.8f, 0.55f * Mathf.Pow(1f - Mathf.Clamp01(row.Age / 0.45f), 2f));
                y -= row.Tall + Gap;
            }
            for (int i = rows.Count - 1; i >= 0; i--)
                if (rows[i].Age >= Seconds + Go) { Destroy(rows[i].Rect.gameObject); rows.RemoveAt(i); }
        }

        // ─────────────── 모양 ───────────────

        private Row Begin(string name)
        {
            Shard back = Shard.Make(transform, name, Cut.Slab, 0.96f);
            back.raycastTarget = false;
            return new Row { Rect = back.rectTransform, Veil = back.gameObject.AddComponent<CanvasGroup>() };
        }

        private static Row End(Row row, float wide, float tall)
        {
            InkUi.Pin(row.Rect.gameObject, 0.5f, 1f, 0f, 0f, wide, tall, 0.5f, 1f);
            row.Tall = tall;
            row.Glint = Skew.On(InkUi.Fill(row.Rect, "Glint", Color.clear), 0.2f);
            InkUi.Place(row.Glint.gameObject, 0, 0, 1, 1, 14, 6, 14, 6);
            row.Veil.alpha = 0f;
            return row;
        }

        /// <summary>귀한 것 하나 — 왼쪽에 그림, 오른쪽에 작은 머리와 큰 이름.</summary>
        private Row Card(NewsLine news)
        {
            const float left = 88f, right = 30f, room = Widest - left - right;
            Row row = Begin("News " + news.Name);
            Color ink = InkOf(news);
            string title = HeadOf(news);
            float y = title.Length > 0 ? -9f : -20f, wide = 0f;
            if (title.Length > 0)
            {
                Text head = Line(row.Rect, "Head", title, 18, InkUi.Faint, left + 2f, y, room, out float headWide);
                wide = headWide;
                y -= Mathf.Max(24f, head.preferredHeight);
            }
            Text name = Line(row.Rect, "Name", news.Name, 27, ink, left, y, room, out float nameWide);
            name.font = InkUi.Heavy;
            nameWide = Mathf.Min(room, name.preferredWidth + 2f);
            name.rectTransform.sizeDelta = new Vector2(nameWide, 36f);
            float nameTall = Mathf.Max(36f, name.preferredHeight);
            wide = Mathf.Max(wide, nameWide);
            if (news.Note.Length > 0)
            {
                Text note = Line(row.Rect, "Note", news.Note, 20, InkUi.Paper, left + nameWide + 16f, y - 7f, room, out float noteWide);
                if (nameWide + 16f + noteWide <= room) wide = Mathf.Max(wide, nameWide + 16f + noteWide);
                else
                {
                    y -= nameTall;                                                      // 이름 옆에 자리가 없으면 아랫줄로 내린다
                    note.rectTransform.anchoredPosition = new Vector2(left, y);
                    nameTall = note.preferredHeight + 4f;
                    wide = Mathf.Max(wide, noteWide);
                }
            }
            float tall = Mathf.Max(76f, nameTall - y + 9f);
            row.Seal = Seal(row.Rect, news, 60f, 46f, tall * 0.5f, ink);
            return End(row, Mathf.Max(250f, left + wide + right), tall);
        }

        /// <summary>짧은 것 여럿 — 그림 · 이름 · 수를 한 줄에 늘어놓는다.</summary>
        private Row Strip(List<NewsLine> some)
        {
            const float tall = 58f;
            Row row = Begin("News " + some[0].Name);
            Transform inside = InkUi.Group(row.Rect, "Inside").transform;
            float x = 26f;
            for (int i = 0; i < some.Count; i++)
            {
                NewsLine news = some[i];
                if (i > 0)
                {
                    Image cut = Skew.On(InkUi.Fill(inside, "Cut" + i, new Color(1f, 1f, 1f, 0.20f)), 0.4f);
                    InkUi.Pin(cut.gameObject, 0f, 0.5f, x + 2f, 0f, 2f, 30f);
                    x += 18f;
                }
                Picture(inside, news, 42f, x + 21f, tall * 0.5f);
                x += 50f;
                Text name = InkUi.Label(inside, "Name" + i, news.Name, 20, InkUi.Paper, TextAnchor.MiddleLeft);
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(name.gameObject, 0f, 0.5f, x, 0f, name.preferredWidth + 2f, 36f, 0f, 0.5f);
                x += name.preferredWidth + 10f;
                Text sum = InkUi.Label(inside, "Sum" + i, news.Sum, 28, InkOf(news), TextAnchor.MiddleLeft, true);
                sum.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(sum.gameObject, 0f, 0.5f, x, 1f, sum.preferredWidth + 2f, 40f, 0f, 0.5f);
                x += sum.preferredWidth + 14f;
            }
            row.Seal = inside;
            row.Pop = 0f;               // 줄 전체가 커지면 글이 판을 벗어난다
            return End(row, x + 12f, tall);
        }

        /// <summary>한 줄 글. 자리보다 길면 줄을 바꾼다. 실제로 쓴 너비를 돌려준다.</summary>
        private static Text Line(Transform parent, string name, string word, int size, Color ink, float x, float y, float room, out float wide)
        {
            Text text = InkUi.Label(parent, name, word, size, ink, TextAnchor.UpperLeft);
            InkUi.Pin(text.gameObject, 0f, 1f, x, y, room, size * 1.4f, 0f, 1f);
            wide = Mathf.Min(room, text.preferredWidth + 2f);
            text.rectTransform.sizeDelta = new Vector2(wide, size * 1.4f);
            return text;
        }

        /// <summary>그림이 이미 말해 주는 머리는 적지 않는다. 사람의 소식이면 그 사람의 이름만 남긴다.</summary>
        private static string HeadOf(NewsLine news)
        {
            string head = news.Head, who = "";
            int cut = head.IndexOf(" · ", System.StringComparison.Ordinal);
            if (cut >= 0) { who = head.Substring(0, cut); head = head.Substring(cut + 3); }
            return System.Array.IndexOf(Plain, head) < 0 ? news.Head : who;
        }

        private static readonly string[] Plain = { "획득", "병기 획득", "장비 획득", "구입", "무공 습득", "구결 습득", "레벨 상승" };

        // ─────────────── 그림 ───────────────

        /// <summary>패의 왼쪽에 서는 그림. 사람이면 얼굴, 물건이면 그 물건, 아니면 뜻을 담은 문양이다.</summary>
        private Transform Seal(Transform parent, NewsLine news, float size, float x, float y, Color ink)
        {
            string look = LookOf(news);
            if (look != null) return Gem.Set(parent, "Face", look, news.Name, size * 1.14f, InkUi.Gold, x, y);
            return Picture(parent, news, size, x, y);
        }

        private Transform Picture(Transform parent, NewsLine news, float size, float x, float y)
        {
            if (news.Kind == NewsKind.Dantian && app.State != null)
            {
                Trainee me = Trainee.Me(app);               // 단전은 그 사람의 몸으로 보인다
                RawImage gate = GrowthView.Icon(parent, GrowthView.Named(news.Name), me.Look, me.Woman);
                InkUi.Pin(gate.gameObject, 0f, 0f, x, y, size, size);
                return gate.transform;
            }
            Texture2D drawn = Resources.Load<Texture2D>("Goods/" + news.Name);
            if (drawn == null && app.Library.Gears.TryGetValue(news.Name, out Gear gear)) drawn = Resources.Load<Texture2D>("Gear/" + gear.Picture);
            RawImage icon = drawn != null ? InkUi.Picture(parent, "Icon", drawn) : RelicOf(parent, news) ?? InkUi.Icon(parent, GlyphOf(news));
            InkUi.Pin(icon.gameObject, 0f, 0f, x, y, size, size);
            return icon.transform;
        }

        /// <summary>은전은 엽전 꾸러미, 무공과 서책은 비급, 부탁과 소문은 서찰. 그 밖에는 null.</summary>
        private static RawImage RelicOf(Transform parent, NewsLine news)
        {
            switch (news.Kind)
            {
                case NewsKind.Silver: return Relics.Show(parent, "Icon", RelicKind.String, 0);
                case NewsKind.Art:
                case NewsKind.Book:
                    MartialArt art = StoryLibrary.FindArt(news.Name);
                    return Relics.Show(parent, "Icon", RelicKind.Book, art == null ? 0 : art.Secret != null ? 3 : (int)art.Kind);
                case NewsKind.Lesson:
                case NewsKind.Plain: return Relics.Show(parent, "Icon", RelicKind.Letter, 0);
                default: return null;
            }
        }

        /// <summary>사람의 소식이면 그 사람의 얼굴. 그림이 없으면 null.</summary>
        private string LookOf(NewsLine news)
        {
            string who = news.Kind == NewsKind.Bond ? news.Head : news.Kind == NewsKind.Mate || news.Kind == NewsKind.Echo ? news.Name : news.Head.Contains(" · ") ? news.Head.Substring(0, news.Head.IndexOf(" · ", System.StringComparison.Ordinal)) : "";
            if (who.Length == 0) return null;
            if (who == app.State?.HeroName) return app.HeroFace;
            string look = app.Library.CompanionOf(who)?.Look ?? (app.Library.People.TryGetValue(who, out Person person) ? person.Look : who);
            return Resources.Load<Texture2D>("Portraits/" + look) != null ? look : null;
        }

        private static Glyph GlyphOf(NewsLine news)
        {
            switch (news.Kind)
            {
                case NewsKind.Silver: return Glyph.Silver;
                case NewsKind.Lore: return Glyph.Lore;
                case NewsKind.Exp: case NewsKind.Level: return Glyph.Meditate;
                case NewsKind.Item: return Glyph.Goods;
                case NewsKind.Art: return Glyph.Arts;
                case NewsKind.Book: case NewsKind.Lesson: case NewsKind.Saved: return Glyph.Journal;
                case NewsKind.Bond: return Glyph.Bond;
                case NewsKind.Merit: return Glyph.Duel;
                case NewsKind.Wound: case NewsKind.Defeat: return Glyph.Injury;
                case NewsKind.Heal: return Glyph.Fresh;
                case NewsKind.Day: return Glyph.Day;
                case NewsKind.Echo: return Glyph.Afterimage;
                case NewsKind.Mate: return Glyph.Farewell;
                case NewsKind.Hero: return Glyph.Story;
                case NewsKind.Place: return Glyph.Map;
                default: return Glyph.Quest;
            }
        }

        private static readonly Color Loss = new Color(1f, 0.50f, 0.42f);

        private static Color InkOf(NewsLine news)
        {
            if (news.IsBrief && news.Amount < 0 || news.IsBrief && news.Name == "악명") return Loss;
            switch (news.Kind)
            {
                case NewsKind.Lore: return InkUi.Sky;
                case NewsKind.Item: case NewsKind.Heal: case NewsKind.Dantian: return InkUi.Jade;
                case NewsKind.Wound: case NewsKind.Defeat: case NewsKind.Mate: return Loss;
                case NewsKind.Plain: case NewsKind.Day: case NewsKind.Place: case NewsKind.Saved: return InkUi.Paper;
                default: return InkUi.Gold;
            }
        }
    }
}
