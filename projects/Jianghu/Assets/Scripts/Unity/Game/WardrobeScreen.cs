using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 주인공의 옷을 고르는 화면. 왼쪽에 큰 흉상, 오른쪽에 서고 걷고 겨누는 온몸, 그 밑에 모든 차림이 한 줄로 선다.
    /// 고르면 바로 그 모습이 되고, 「입기」 를 눌러야 갈아입는다. 아직 얻지 못한 옷은 그림자로 서서 얻는 길만 알려 준다.
    /// </summary>
    internal sealed class WardrobeScreen : GameScreen
    {
        /// <summary>흉상의 가운데와 키, 오른쪽 칸의 왼쪽 끝과 너비.</summary>
        private const float BustX = 316f, Tall = 772f, Left = 636f, Wide = 904f;

        /// <summary>도트 한 점의 크기. 1080 화면에서 꼭 다섯 점이라 도트가 일그러지지 않는다.</summary>
        private const float DotScale = 25f / 6f;

        private const string Unknown = "？？？";
        private static readonly Color Shade = new Color(0.05f, 0.045f, 0.06f), Dusk = new Color(0.27f, 0.25f, 0.27f);          // 먹판 위의 작은 그림자는 조금 밝아야 윤곽이 남는다

        private static readonly (string name, DotMotion motion)[] Poses = { ("서기", DotMotion.Stand), ("걷기", DotMotion.Walk), ("겨눔", DotMotion.Guard) };

        private readonly Protagonist hero;
        private readonly List<Outfit> all = new List<Outfit> { null };          // 맨 앞의 null 이 처음 옷이다
        private readonly RawImage echo, bust;
        private readonly RawImage[] dots = new RawImage[Poses.Length];
        private readonly Image flash;
        private readonly Transform title, about, cards, act;
        private Texture2D sheet, stroll;
        private int at;
        private float clock, turned = 10f, worn = 10f;
        private bool done;

        public WardrobeScreen(GameApp app) : base(app, "WardrobeRoom")
        {
            hero = app.Library.HeroOf(app.State);
            all.AddRange(hero.Outfits);
            at = Mathf.Max(0, all.IndexOf(hero.WornBy(app.State)));
            InkUi.Page(Root);
            echo = InkUi.Picture(Root, "Echo", null);
            echo.material = InkUi.Heavy.material;          // 글자의 재질은 투명도만 읽는다 — 한 빛깔로 칠한 그림자가 된다
            bust = InkUi.Picture(Root, "Body", null);
            flash = Skew.On(InkUi.Fill(Root, "Flash", Color.clear), 0.35f);
            InkUi.Pin(flash.gameObject, 0f, 0.5f, BustX, 0, 700, 1300);
            InkUi.Heading(Root, "차림");
            Button close = InkUi.Button(Root, "CloseWardrobe", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);

            title = InkUi.Pin(InkUi.Group(Root, "Title"), 0f, 1f, Left - 6f, -112, 640, 104, 0f, 1f);
            act = InkUi.Pin(InkUi.Group(Root, "Act"), 1f, 1f, -60, -128, 230, 74, 1f, 1f);
            Stand();
            about = InkUi.Pin(InkUi.Panel(Root, "Words", 1f, Cut.Paper).gameObject, 0f, 1f, Left, -546, Wide, 122, 0f, 1f);
            cards = InkUi.Pin(InkUi.Group(Root, "Cards"), 0f, 0f, Left, 34, Wide, 178, 0f, 0f);
            Show();
        }

        /// <summary>온몸이 서는 자리. 세 몸이 한 땅을 딛는다.</summary>
        private void Stand()
        {
            Transform stage = InkUi.Pin(InkUi.Panel(Root, "Stage", 1f, Cut.Slab).gameObject, 0f, 1f, Left, -226, Wide, 300, 0f, 1f);
            Color tint = InkUi.Accent;
            for (int i = 0; i < Poses.Length; i++)
            {
                float x = Wide * (i + 0.5f) / Poses.Length;
                Image light = Skew.On(InkUi.Fill(stage, "Light" + i, new Color(tint.r, tint.g, tint.b, 0.34f)), 0.28f);
                InkUi.Pin(light.gameObject, 0f, 0f, x, 58, 196, 228, 0.5f, 0f);
                Image ground = Skew.On(InkUi.Fill(stage, "Ground" + i, new Color(0.96f, 0.95f, 0.92f, 0.85f)), 1.2f);
                InkUi.Pin(ground.gameObject, 0f, 0f, x, 55, 226, 4, 0.5f, 0f);
                Text name = InkUi.Label(stage, "Pose" + i, Poses[i].name, 22, InkUi.Faint, TextAnchor.MiddleCenter, true);
                InkUi.Pin(name.gameObject, 0f, 0f, x, 12, 160, 34, 0.5f, 0f);
            }
            for (int i = 0; i < Poses.Length; i++)          // 칼이 옆 칸의 빛에 가리지 않게 몸은 모두 그 뒤에 놓는다
            {
                dots[i] = InkUi.Picture(stage, "Dot" + Poses[i].name, null);
                InkUi.Pin(dots[i].gameObject, 0f, 0f, Wide * (i + 0.5f) / Poses.Length, 58f - DotSheet.FootMargin * DotScale, DotSheet.CellWidth * DotScale, DotSheet.CellHeight * DotScale, 0.5f, 0f);
            }
        }

        // ─────────────── 고른 것 ───────────────

        private Outfit Picked => all[at];
        private bool Owned(Outfit outfit) => outfit == null || outfit.IsEarned(App.State);
        private string LookOf(Outfit outfit) => outfit == null ? hero.Look : outfit.Look;

        /// <summary>그 옷에 지금 쥔 병기를 든 도트. 병기를 고르는 셈은 게임이 하던 것(<see cref="GameApp.HeroLook"/>)을 그대로 묻는다.</summary>
        private string ArmedLook(Outfit outfit)
        {
            if (!Owned(outfit)) return LookOf(outfit);
            Outfit now = hero.WornBy(App.State);
            hero.Wear(App.State, outfit);
            string look = App.HeroLook;
            hero.Wear(App.State, now);
            return look;
        }

        private void Pick(int which)
        {
            which = (which + all.Count) % all.Count;
            if (which == at) return;
            at = which;
            turned = 0f;
            Show();
        }

        private void Show()
        {
            bool owned = Owned(Picked);
            Texture2D drawn = DotSheet.LoadPortrait(LookOf(Picked));
            Dress(bust, drawn, owned);
            echo.texture = drawn;
            echo.enabled = drawn != null;
            echo.color = new Color(InkUi.Accent.r, InkUi.Accent.g, InkUi.Accent.b, 0.9f);
            if (drawn != null) foreach (RawImage each in new[] { echo, bust }) InkUi.Pin(each.gameObject, 0f, 0f, BustX, 0, Tall * drawn.width / drawn.height, Tall, 0.5f, 0f);

            string look = ArmedLook(Picked);
            sheet = DotSheet.Load(look);
            stroll = DotSheet.Stroll(look);
            foreach (RawImage dot in dots) { Dress(dot, sheet, owned); if (!owned) dot.color = Dusk; }

            UiFactory.Clear(title);
            string name = owned ? Picked?.Name ?? hero.FirstWear : Unknown;
            InkUi.Tiles(title, name, Mathf.Min(88f, 780f / name.Length));
            ShowWords(owned);
            ShowCards();
            ShowAct(owned);
            Step();
        }

        /// <summary>얻지 못한 옷은 윤곽만 보인다.</summary>
        private static void Dress(RawImage picture, Texture2D drawn, bool owned)
        {
            picture.texture = drawn;
            picture.enabled = drawn != null;
            picture.material = owned ? null : InkUi.Heavy.material;
            picture.color = owned ? Color.white : Shade;
        }

        private void ShowWords(bool owned)
        {
            UiFactory.Clear(about);
            if (owned)
            {
                Text tale = InkUi.Label(about, "Tale", Picked == null ? hero.FirstWearAbout : Picked.About, 25, InkUi.Black, TextAnchor.MiddleLeft);
                InkUi.Pin(tale.gameObject, 0f, 1f, 34, -10, Wide - 68f, 44, 0f, 1f);
                tale.Fit(Wide - 68f, 18);
            }
            else
            {
                RawImage bolt = InkUi.Icon(about, Glyph.Sealed);
                InkUi.Pin(bolt.gameObject, 0f, 1f, 26, -9, 46, 46, 0f, 1f);
                (int now, int goal) = Picked.ProgressIn(App.State);
                Text way = InkUi.Label(about, "Way", WayTo(Picked) + (goal > 0 ? "   " + now + " / " + goal : ""), 27, InkUi.Crimson, TextAnchor.MiddleLeft, true);
                InkUi.Pin(way.gameObject, 0f, 1f, 82, -10, Wide - 116f, 44, 0f, 1f);
                way.Fit(Wide - 116f, 18);
            }
            // 처음 옷의 절초는 도트로, 갈아입은 옷의 절초는 원화로 그린 영상이다(BattleScreen.Splendor 의 Dressed).
            Text film = InkUi.Label(about, "Film", "절초 영상", 21, InkUi.Ash, TextAnchor.MiddleLeft);
            InkUi.Pin(film.gameObject, 0f, 0f, 34, 18, 100, 34, 0f, 0f);
            float x = 128f;
            x = InkUi.Chip(about, "도트", x, 19f, Picked == null ? InkUi.Crimson : Pale, 32f);
            InkUi.Chip(about, "애니메이션", x, 19f, Picked != null ? InkUi.Crimson : Pale, 32f);
        }

        private static readonly Color Pale = new Color(0.62f, 0.60f, 0.57f);

        private void ShowAct(bool owned)
        {
            UiFactory.Clear(act);
            bool on = Picked == hero.WornBy(App.State);
            Button wear = InkUi.Button(act, "PutOn", !owned ? "미획득" : on ? "착용 중" : "입기", 30, PutOn, true);
            InkUi.Place(wear.gameObject, 0, 0, 1, 1);
            wear.interactable = owned && !on;
            if (owned && !on) InkUi.PinKey(wear.transform, "Space", 24f, 0f, 0.5f, 36, 0);
        }

        private void PutOn()
        {
            if (!Owned(Picked) || Picked == hero.WornBy(App.State)) return;
            hero.Wear(App.State, Picked);
            Sound.Play("surge", 0.6f);
            worn = 0f;
            ShowCards();
            ShowAct(true);
        }

        // ─────────────── 한 줄 ───────────────

        private void ShowCards()
        {
            UiFactory.Clear(cards);
            Outfit now = hero.WornBy(App.State);
            const float Gap = 14f;
            float wide = Mathf.Min(146f, (Wide - Gap * (all.Count - 1)) / all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                int which = i;
                bool owned = Owned(all[i]), on = all[i] == now;
                Shard card = Shard.Make(cards, "Card" + i, Cut.TileDark, 1f);
                InkUi.Pin(card.gameObject, 0f, 0f, i * (wide + Gap) + wide * 0.5f, 0, wide, 172, 0.5f, 0f);
                card.raycastTarget = true;
                var button = card.gameObject.AddComponent<InkButton>();
                button.targetGraphic = card;
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };          // 좌우 글쇠는 이 화면이 직접 받는다
                button.onClick.AddListener(() => { Sound.Play("page", 0.8f); Pick(which); });

                Texture2D drawn = DotSheet.LoadPortrait(LookOf(all[i]));
                Transform frame = InkUi.Place(InkUi.Group(card.transform, "Frame"), 0, 0, 1, 1, 8, 36, 8, 8);
                frame.gameObject.AddComponent<RectMask2D>();
                Image back = InkUi.Fill(frame, "Back", new Color(InkUi.Accent.r, InkUi.Accent.g, InkUi.Accent.b, owned ? 0.75f : 0.28f));
                InkUi.Place(back.gameObject, 0, 0, 1, 1);
                RawImage face = InkUi.Picture(frame, "Bust", null);
                Dress(face, drawn, owned);
                if (drawn != null) InkUi.Pin(face.gameObject, 0.5f, 1f, 0, -4, 148f * drawn.width / drawn.height, 148, 0.5f, 1f);
                if (which != at) InkUi.Place(InkUi.Fill(frame, "Dim", new Color(0.04f, 0.03f, 0.05f, 0.5f)).gameObject, 0, 0, 1, 1);          // 고른 것만 환하다
                if (!owned)
                {
                    RawImage bolt = InkUi.Icon(card.transform, Glyph.Sealed);
                    InkUi.Pin(bolt.gameObject, 0.5f, 0.5f, 0, 12, 56, 56);
                }
                Text name = InkUi.Label(card.transform, "Name", owned ? all[i]?.Name ?? hero.FirstWear : Unknown, 20, on ? InkUi.Gold : owned ? InkUi.Paper : InkUi.Faint, TextAnchor.MiddleCenter, true);
                InkUi.Pin(name.gameObject, 0.5f, 0f, 0, 5, wide - 12f, 30, 0.5f, 0f);
                name.Fit(wide - 14f);
                if (on)
                {
                    Image tag = Skew.On(InkUi.Fill(card.transform, "Tag", InkUi.Gold), 0.3f);
                    InkUi.Pin(tag.gameObject, 1f, 1f, 4, 6, 62, 28, 1f, 1f);
                    Text word = InkUi.Label(tag.transform, "Word", "착용", 19, InkUi.Black, TextAnchor.MiddleCenter, true);
                    InkUi.Place(word.gameObject, 0, 0, 1, 1);
                }
                if (which != at) continue;
                card.Light(true, false, false);
                card.transform.localScale = Vector3.one * 1.07f;
            }
            cards.Find("Card" + at).SetAsLastSibling();
        }

        // ─────────────── 얻는 길 ───────────────

        private static Dictionary<string, string> ways;

        /// <summary>차림마다 얻는 길은 <c>Resources/Ui/차림.txt</c> 의 한 줄이다.</summary>
        private static string WayTo(Outfit outfit)
        {
            if (ways == null)
            {
                ways = new Dictionary<string, string>();
                TextAsset list = Resources.Load<TextAsset>("Ui/차림");
                if (list != null)
                    foreach (string line in list.text.Split('\n'))
                    {
                        int cut = line.IndexOf(':');
                        if (cut > 0 && !line.StartsWith("//")) ways[line.Substring(0, cut).Trim()] = line.Substring(cut + 1).Trim();
                    }
            }
            return ways.TryGetValue(outfit.Name, out string way) ? way : "강호 어딘가";
        }

        // ─────────────── 흐름 ───────────────

        /// <summary>온몸 셋이 움직이고, 고른 흉상이 미끄러져 들어온다.</summary>
        private void Step()
        {
            clock += Tick.Step;
            turned += Tick.Step;
            worn += Tick.Step;
            float ease = 1f - Mathf.Pow(1f - Mathf.Clamp01(turned / 0.26f), 3f), late = 1f - Mathf.Pow(1f - Mathf.Clamp01(turned / 0.42f), 3f), pop = 1f - Mathf.Clamp01(worn / 0.32f);
            bust.rectTransform.anchoredPosition = new Vector2(BustX - 170f * (1f - ease), 0f);
            echo.rectTransform.anchoredPosition = new Vector2(BustX - 24f - 330f * (1f - late), 12f);
            bust.rectTransform.localScale = Vector3.one * (1f + 0.05f * pop * pop);
            flash.color = new Color(1f, 0.97f, 0.9f, 0.7f * pop * pop);

            for (int i = 0; i < Poses.Length; i++)
            {
                DotMotion motion = Poses[i].motion;
                if (motion == DotMotion.Walk)
                {
                    float beat = Mathf.Repeat(clock / DotActor.WalkSeconds, 1f);
                    dots[i].texture = stroll != null ? stroll : sheet;
                    dots[i].uvRect = stroll != null ? DotSheet.StrollUv(stroll, (int)(beat * DotSheet.LifeFrames)) : DotSheet.CellUv(sheet, motion, (int)(beat * DotSheet.FramesOf(motion)));
                    continue;
                }
                if (!DotSheet.Has(sheet, motion)) motion = DotMotion.Guard;
                dots[i].uvRect = DotSheet.CellUv(sheet, motion, (int)(clock * 6f) % DotSheet.FramesOf(motion));
            }
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !Press.Back())
            {
                if (Press.Down(KeyCode.RightArrow)) { Sound.Play("page", 0.8f); Pick(at + 1); }
                if (Press.Down(KeyCode.LeftArrow)) { Sound.Play("page", 0.8f); Pick(at - 1); }
                if (Press.Go()) PutOn();
                Step();
                yield return null;
            }
        }
    }
}
