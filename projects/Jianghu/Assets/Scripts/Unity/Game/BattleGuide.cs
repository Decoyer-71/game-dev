using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 전투 가이드 — 왼쪽은 자세마다 무엇에 약하고 무엇을 막는지, 오른쪽은 그것을 그대로 보여 주는 되풀이되는 시범이다.
    /// 형은 초식 창에 뜨는 것과 똑같은 초록 패로 적는다. 상성은 <see cref="StanceRule"/> 에서 읽으므로 규칙이 바뀌면 함께 바뀐다.
    /// </summary>
    internal sealed class BattleGuide : GameScreen
    {
        private const string Seen = "도움말:전투 가이드 그림";
        private const float Wide = 1420f, Tall = 690f, RowTall = 148f, RowTop = 518f, StageX = 868f, StageWide = 500f;
        private static readonly Color Soft = new Color(1f, 0.42f, 0.36f);

        private readonly Image[] glows = new Image[3];

        /// <summary>시범이 지금 보여 주는 줄의 바탕 — 약한 형의 줄과 막는 형의 줄.</summary>
        private readonly Image[] openings = new Image[3], walls = new Image[3];
        private readonly Transform demo;
        private readonly RectTransform hero, foe, hint;
        private readonly RawImage stanceIcon;
        private readonly Text stanceWord, verdict, percent, lesson;
        private bool done;
        private Vector2 foeHome, heroHome;

        private BattleGuide(GameApp app) : base(app, "Guide")
        {
            Image dim = InkUi.Fill(Root, "Dim", new Color(0.02f, 0.02f, 0.025f, 0.82f), true);
            InkUi.Place(dim.gameObject, 0, 0, 1, 1);
            Transform card = InkUi.Panel(Root, "Card", 0.95f, Cut.Slab).transform;
            InkUi.Pin(card.gameObject, 0.5f, 0.5f, 0, 0, Wide, Tall);
            Rect view = ((RectTransform)Root).rect;          // 좁거나 납작한 창에서는 통째로 줄인다
            card.localScale = Vector3.one * Mathf.Clamp(Mathf.Min((view.width - 36f) / Wide, (view.height - 36f) / Tall), 0.4f, 1f);
            Text head = InkUi.Label(card, "Title", "전투 가이드", 40, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 56, -24, 400, 56, 0f, 1f);
            Say(card, "적의 자세를 보고, 약한 초식을 순서 앞쪽에 배치", 330, Tall - 76, 25, InkUi.Paper);

            for (int i = 0; i < StanceLook.All.Length; i++) Row(card, i, RowTop - RowTall - i * (RowTall + 10f) + 62f);

            Order(card);

            // ── 시범 ──
            demo = InkUi.Fill(card, "Demo", new Color(0f, 0f, 0f, 0.42f)).transform;
            InkUi.Pin(demo.gameObject, 0f, 0f, StageX, 110, StageWide, 474, 0f, 0f);
            Text name = InkUi.Label(demo, "Name", "시범", 24, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(name.gameObject, 0f, 1f, 20, -10, 200, 36, 0f, 1f);
            hero = Gem.Set(demo, "Hero", App.HeroFace, "나", 150f, InkUi.Gold, 96, 200);
            foe = Gem.Set(demo, "Foe", "산적", "적", 150f, new Color(0.78f, 0.3f, 0.24f), StageWide - 96, 200);
            heroHome = hero.anchoredPosition;
            foeHome = foe.anchoredPosition;
            stanceIcon = InkUi.Icon(demo, Glyph.Guard);
            InkUi.Pin(stanceIcon.gameObject, 0f, 0f, StageWide - 178, 304, 48, 48, 0f, 0f);
            stanceWord = InkUi.Label(demo, "Stance", "", 30, InkUi.Paper, TextAnchor.MiddleLeft, true).Outlined();
            InkUi.Pin(stanceWord.gameObject, 0f, 0f, StageWide - 126, 304, 130, 48, 0f, 0f);
            verdict = InkUi.Label(demo, "Verdict", "", 40, InkUi.Gold, TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Pin(verdict.gameObject, 0f, 0f, StageWide * 0.5f, 384, 460, 56, 0.5f, 0f);
            lesson = InkUi.Label(demo, "Lesson", "", 27, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Pin(lesson.gameObject, 0f, 0f, StageWide * 0.5f, 66, 490, 40, 0.5f, 0f);
            percent = InkUi.Label(demo, "Percent", "", 34, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Pin(percent.gameObject, 0f, 0f, StageWide * 0.5f, 14, 460, 48, 0.5f, 0f);
            hint = InkUi.Group(demo, "Flying").GetComponent<RectTransform>();
            InkUi.Pin(hint.gameObject, 0f, 0f, 0, 0, 110, 44);

            Button go = InkUi.Button(card, "CloseGuide", "확인", 26, () => done = true, true);
            InkUi.Pin(go.gameObject, 1f, 0f, -52, 24, 240, 62, 1f, 0f);
        }

        /// <summary>초식 순서를 읽는 법. 전투 준비에 놓인 것과 같은 책 세 권으로 보인다 — 때가 안 맞는 책은 어둡고, 맞는 첫 책이 나가고, 맨 끝 책은 나머지를 맡는다.</summary>
        private static void Order(Transform card)
        {
            const float size = 62f, step = 84f, left = 66f, low = 28f;
            for (int i = 1; i < 3; i++)
            {
                float from = left + (i - 1) * step + size * 0.86f, to = left + i * step + size * 0.14f, knot = low + size * 0.57f - Tall;
                Cord.Draw(card, "Thread" + i, new Color(0.91f, 0.13f, 0.09f), 3.5f, 20f, false, new Vector2(from, knot), new Vector2((from + to) * 0.5f, knot - 7f), new Vector2(to, knot));
            }
            for (int i = 0; i < 3; i++)
            {
                RawImage book = Relics.Show(card, "Book" + i, RelicKind.Book, 0);
                InkUi.Pin(book.gameObject, 0f, 0f, left + i * step, low, size, size, 0f, 0f);
                if (i == 0) book.color = new Color(0.36f, 0.35f, 0.36f);
            }
            float x = left + 3f * step + 14f;
            float at = Say(card, "왼쪽 초식부터", x, 60, 23, InkUi.Gold);
            Say(card, "때를 살펴, 맞는 첫 초식 사용", at + 12f, 60, 23, InkUi.Paper);
            at = Say(card, "맨 끝 초식은", x, 24, 23, InkUi.Gold);
            Say(card, "반격과 강공 절초, 회피 · 막기 · 기력 회복의 구결 담당", at + 12f, 24, 23, InkUi.Paper);
        }

        /// <summary>자세 하나 — 약한 형과 막는 형, 그리고 내가 가진 무공 가운데 통하는 것.</summary>
        private void Row(Transform card, int index, float y)
        {
            FoeStance stance = StanceLook.All[index];
            Color tone = StanceLook.ColorOf(stance);
            Image back = InkUi.Fill(card, "Row" + index, new Color(tone.r, tone.g, tone.b, 0.018f));
            InkUi.Pin(back.gameObject, 0f, 0f, 44, y, 800, RowTall, 0f, 0f);
            glows[index] = InkUi.Fill(back.transform, "Glow", new Color(tone.r, tone.g, tone.b, 0f));
            InkUi.Place(glows[index].gameObject, 0, 0, 1, 1);
            Transform row = back.transform;
            RawImage icon = InkUi.Icon(row, StanceLook.GlyphOf(stance));
            icon.color = tone;
            InkUi.Pin(icon.gameObject, 0f, 0f, 18, 46, 88, 88, 0f, 0f);
            Text word = InkUi.Label(row, "Word", StanceRule.NameOf(stance), 26, tone, TextAnchor.MiddleCenter, true);
            InkUi.Pin(word.gameObject, 0f, 0f, 62, 8, 130, 36, 0.5f, 0f);

            openings[index] = Band(row, 94f, Soft);
            walls[index] = Band(row, 50f, new Color(0.62f, 0.66f, 0.74f));
            float x = Chips(row, StanceRule.FormsAgainst(stance), 140, 98);
            x = Say(row, "초식에", x + 2, 96, 26, InkUi.Paper);
            x = Say(row, "약함", x + 8, 96, 30, Soft);
            Say(row, "피해 " + Times(StanceRule.StrongPercent), x + 22, 96, 26, InkUi.Gold);
            x = Chips(row, StanceRule.FormsStoppedBy(stance), 140, 54);
            x = Say(row, stance == FoeStance.Guard ? "초식은 막힘" : stance == FoeStance.Flow ? "초식은 비껴감" : "초식은 짓눌림", x + 2, 52, 26, InkUi.Paper);
            Say(row, "피해 " + Times(StanceRule.WeakPercent), x + 22, 52, 26, InkUi.Faint);

            // 형이 무엇인지는 말로 적지 않고, 내 무공 이름 옆에 그 패를 붙여 보인다. 살초와 절초는 처음 만날 때 그 자리에서 알린다.
            var mine = new List<MartialArt>();
            foreach (LearnedArt art in App.State.Arts) if (art.Art.Kind == ArtKind.Attack && StanceRule.StrongAgainst(art.Art) == stance && mine.Count < 3) mine.Add(art.Art);
            x = Say(row, "쓸 무공", 142, 8, 25, InkUi.Gold);
            if (mine.Count == 0) Say(row, "아직 없음", x + 14, 8, 27, InkUi.Faint);
            x += 14f;
            foreach (MartialArt art in mine)
            {
                if (x > 580f) break;          // 줄을 넘기지 않는다
                x = Say(row, art.Name, x, 8, 27, InkUi.Paper);
                x = InkUi.Chip(row, CrisisRule.FormOf(art).Meaning, x + 8f, 10, InkUi.Jade, 32f) + 14f;
            }
        }

        /// <summary>줄 뒤에 까는 바탕. 시범이 그 줄을 보일 때만 밝다.</summary>
        private static Image Band(Transform row, float y, Color tone)
        {
            Image band = InkUi.Fill(row, "Band", new Color(tone.r, tone.g, tone.b, 0f));
            InkUi.Pin(band.gameObject, 0f, 0f, 128, y, 664, 42, 0f, 0f);
            Image edge = InkUi.Fill(band.transform, "Edge", tone);
            InkUi.Place(edge.gameObject, 0, 0, 0, 1, 0, 0, -6, 0);
            edge.enabled = false;
            return band;
        }

        /// <summary>시범이 보이는 줄을 밝힌다. 맞는 순간(<paramref name="now"/>)에 더 밝다.</summary>
        private void Mark(int row, bool strong, float now)
        {
            for (int i = 0; i < openings.Length; i++)
            {
                Lit(openings[i], i == row && strong, now);
                Lit(walls[i], i == row && !strong, now);
            }
        }

        private static void Lit(Image band, bool on, float now)
        {
            Color c = band.color;
            c.a = on ? 0.24f + 0.34f * now : 0f;
            band.color = c;
            band.transform.GetChild(0).GetComponent<Image>().enabled = on;
        }

        private static string Times(int percent) => (percent / 100f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "배";

        private static float Chips(Transform parent, IReadOnlyList<string> forms, float x, float y)
        {
            foreach (string form in forms) x = InkUi.Chip(parent, form, x, y, InkUi.Jade, 34f);
            return x;
        }

        /// <summary>한 줄을 적고 끝나는 자리를 돌려준다.</summary>
        private static float Say(Transform parent, string words, float x, float y, int size, Color color)
        {
            Text text = InkUi.Label(parent, "Line", words, size, color, TextAnchor.MiddleLeft, true);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            float width = Mathf.Max(size, text.preferredWidth);
            InkUi.Pin(text.gameObject, 0f, 0f, x, y, width, 38, 0f, 0f);
            return x + width;
        }

        // ─────────────── 시범 ───────────────

        private IEnumerator Demo()
        {
            for (int turn = 0; ; turn = (turn + 1) % 6)
            {
                int row = turn / 2;
                bool strong = turn % 2 == 0;
                FoeStance stance = StanceLook.All[row];
                Color tone = StanceLook.ColorOf(stance);
                string form = (strong ? StanceRule.FormsAgainst(stance) : StanceRule.FormsStoppedBy(stance))[0];
                InkUi.Draw(stanceIcon, StanceLook.GlyphOf(stance));
                stanceIcon.color = stanceWord.color = tone;
                stanceWord.text = StanceRule.NameOf(stance);
                verdict.text = percent.text = "";
                lesson.text = StanceRule.NameOf(stance) + "에는 " + form + " 초식" + (strong ? "" : " 금물");
                lesson.color = strong ? InkUi.Gold : InkUi.Faint;
                Mark(row, strong, 0f);
                for (int i = 0; i < glows.Length; i++) { Color c = glows[i].color; c.a = i == row ? 0.09f : 0f; glows[i].color = c; }

                UiFactory.Clear(hint);
                float wide = InkUi.Chip(hint, form, 0, 0, InkUi.Jade, 44f) - 8f;
                hint.sizeDelta = new Vector2(wide, 44f);
                Vector2 from = heroHome + new Vector2(0f, 104f), to = foeHome + new Vector2(-50f, 10f);
                hint.anchoredPosition = from;
                yield return Rest(0.75f);

                // 뒤로 당겼다가 날아간다
                for (float t = 0f; t < 0.18f; t += Tick.Step) { hero.anchoredPosition = heroHome + Vector2.left * 16f * (t / 0.18f); yield return null; }
                for (float t = 0f; t < 0.24f; t += Tick.Step)
                {
                    float p = t / 0.24f;
                    hero.anchoredPosition = heroHome + Vector2.right * Mathf.Lerp(-16f, 26f, p);
                    hint.anchoredPosition = Vector2.Lerp(from, to, p * p);
                    yield return null;
                }
                UiFactory.Clear(hint);
                Sound.Play(strong ? "hit_true" : "clang", 0.35f);
                verdict.text = strong ? "허점 적중" : "막힘";
                verdict.color = strong ? InkUi.Gold : InkUi.Faint;
                percent.text = "피해 " + Times(strong ? StanceRule.StrongPercent : StanceRule.WeakPercent);
                percent.color = strong ? Soft : InkUi.Faint;
                float push = strong ? 34f : 8f;
                for (float t = 0f; t < 0.5f; t += Tick.Step)
                {
                    float p = t / 0.5f, back = Mathf.Pow(1f - p, 2f);
                    Mark(row, strong, back);
                    foe.anchoredPosition = foeHome + new Vector2(push * back + (strong ? Mathf.Sin(t * 70f) * 7f * back : 0f), 0f);
                    hero.anchoredPosition = heroHome + Vector2.right * 26f * back;
                    verdict.transform.localScale = percent.transform.localScale = Vector3.one * (1f + (strong ? 0.6f : 0.15f) * Mathf.Clamp01(1f - t / 0.14f));
                    yield return null;
                }
                foe.anchoredPosition = foeHome;
                hero.anchoredPosition = heroHome;
                yield return Rest(1.1f);
            }
        }

        private static IEnumerator Rest(float seconds)
        {
            for (float t = 0f; t < seconds; t += Tick.Step) yield return null;
        }

        /// <summary>처음 싸우기 전에 한 번 펴 준다.</summary>
        public static IEnumerator Once(GameApp app)
        {
            if (app.State.MarkOf(Seen) > 0) yield break;
            app.State.SetMark(Seen, 1);
            yield return Show(app);
        }

        public static IEnumerator Show(GameApp app)
        {
            var card = new BattleGuide(app);
            float pace = Time.timeScale;
            Time.timeScale = 0f;
            Coroutine play = app.StartCoroutine(card.Demo());
            yield return null;
            while (!card.done && !card.Dismissed() && !Press.Go()) yield return null;
            app.StopCoroutine(play);
            Time.timeScale = pace;
            card.Close();
            yield return null;
        }
    }
}
