using System;
using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 특성망 화면 — 단전 하나의 망을 거미줄로 펼친다. 가운데가 그 단전이고, 이어진 마디를 눌러 찍는다. 찍은 마디를 다시 누르면 되돌린다. 하는 법은 <see cref="BloomGuide"/> 가 따로 보인다.
    /// 규칙은 전부 <see cref="Blossom"/> 에 있다. 여기서는 그리고 묻기만 한다.
    /// </summary>
    internal sealed class BloomScreen : GameScreen, IVisit
    {
        private const float Reach = 322f;

        private bool done, away;
        private Trainee who;

        /// <summary>마지막으로 보던 사람. 닫으면 인물 화면이 그 사람으로 돌아간다.</summary>
        public Trainee Who => who;
        private Dantian gate;
        private BloomNode seen;             // 풀이를 보고 있는 마디
        private Transform note;

        public BloomScreen(GameApp app, Trainee of, Dantian which) : base(app, "Bloom")
        {
            gate = which;
            Look(of);
        }

        private JourneyState Body => who.Body;

        private void Look(Trainee of)
        {
            if (who == null || !who.Is(of)) seen = null;
            who = of;
            UiFactory.Clear(Root);
            InkUi.Page(Root);
            InkUi.Heading(Root, who.Name);
            Roster.Switch(App, Root, who, Look);
            Button close = InkUi.Button(Root, "CloseBloom", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);

            for (int i = 0; i < GrowthView.All.Length; i++) Tab(GrowthView.All[i], -124f - i * 250f);

            Shard bed = InkUi.Panel(Root, "Web", 1f, Cut.Slab);
            InkUi.Pin(bed.gameObject, 0f, 1f, 334, -124, 768, 744, 0f, 1f);
            Web(bed.transform);
            Corners(bed.transform);

            Image sheet = InkUi.Panel(Root, "Note", 1f, Cut.Paper);
            InkUi.Pin(sheet.gameObject, 0f, 1f, 1136, -124, 420, 744, 0f, 1f);
            note = InkUi.Place(InkUi.Group(sheet.transform, "Words"), 0, 0, 1, 1).transform;
            Tell(seen);
        }

        // ─────────────── 왼쪽 — 세 단전 ───────────────

        private void Tab(Dantian which, float y)
        {
            bool on = which == gate, bloomed = Body.HasBloomed(which);
            Color ink = GrowthView.BrightOf(which);
            Image spot = InkUi.Fill(Root, "Web" + (int)which, Color.clear, true);
            InkUi.Pin(spot.gameObject, 0f, 1f, 84, y, 230, 236, 0f, 1f);
            // 뒤의 벤 줄이 글을 지나가므로 고르지 않은 단전도 먹 조각을 깐다.
            if (on) InkUi.Place(Shard.Make(spot.transform, "Lit", Cut.TileDark, 1f).gameObject, 0, 0, 1, 1);
            else InkUi.Place(InkUi.Panel(spot.transform, "Bed", 0.92f, Cut.Slab).gameObject, 0, 0, 1, 1, 12, 6, 12, 2);
            var button = spot.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                if (which == gate) return;
                Sound.Play("page", 0.8f);
                gate = which;
                seen = null;
                Look(who);
            });
            RawImage icon = GrowthView.Icon(spot.transform, which, who.Look, who.Woman);
            icon.color = on ? Color.white : bloomed ? new Color(0.78f, 0.78f, 0.78f) : new Color(0.46f, 0.46f, 0.48f);
            InkUi.Pin(icon.gameObject, 0.5f, 1f, 0, -12, 136, 136, 0.5f, 1f);
            Middle(spot.transform, Growth.Names[(int)which], -152f, 25, on ? InkUi.Paper : InkUi.Faint, 230f);
            int free = Body.FreePoints(which);
            Middle(spot.transform, free > 0 ? "점수 " + free : GrowthView.DepthWord(Body, which), -186f, 24, free > 0 ? InkUi.Gold : bloomed ? ink : InkUi.Faint, 230f);
        }

        private static Text Middle(Transform parent, string word, float y, int size, Color color, float width)
        {
            Text text = InkUi.Label(parent, "Word", word, size, color, TextAnchor.UpperCenter, true);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(text.gameObject, 0.5f, 1f, 0, y, width, size + 10, 0.5f, 1f);
            return text;
        }

        // ─────────────── 가운데 — 거미줄 ───────────────

        private void Web(Transform bed)
        {
            BloomWeb web = Body.WebOf(gate);
            if (web == null) return;
            bool bloomed = Body.HasBloomed(gate);
            Color ink = GrowthView.BrightOf(gate);
            Transform heart = InkUi.Pin(InkUi.Group(bed, "Heart"), 0.5f, 0.5f, 0, 0, 10, 10).transform;

            var threads = WebThreads.Make(heart);
            foreach ((BloomNode a, BloomNode b) in web.Threads)
            {
                bool one = Body.IsOpen(a), two = b == null ? bloomed : Body.IsOpen(b);
                Color color = one && two ? InkUi.Gold : (one || two) && bloomed ? new Color(ink.r, ink.g, ink.b, 0.75f) : new Color(1f, 1f, 1f, 0.17f);
                threads.Add(At(a), b == null ? Vector2.zero : At(b), color, one && two ? 5f : 2.6f);
            }

            Image core = Disc(heart, "Core", bloomed ? ink : new Color(0.32f, 0.31f, 0.32f), 118f);
            RawImage body = GrowthView.Icon(core.transform, gate, who.Look, who.Woman);
            body.color = bloomed ? Color.white : new Color(0.5f, 0.5f, 0.5f);
            InkUi.Place(body.gameObject, 0, 0, 1, 1, 6, 6, 6, 6);
            foreach (BloomNode node in web.Nodes) Knot(heart, node, ink);

            if (Body.IsTriune)
            {
                RawImage flower = InkUi.Picture(bed, "Triune", Resources.Load<Texture2D>("Traits/" + Blossom.Triune));
                InkUi.Pin(flower.gameObject, 0f, 0f, 16, 12, 72, 72, 0f, 0f);
                Text word = InkUi.Label(bed, "TriuneWord", Blossom.Triune, 23, InkUi.Gold, TextAnchor.MiddleLeft, true);
                InkUi.Pin(word.gameObject, 0f, 0f, 92, 30, 130, 34, 0f, 0f);
            }
        }

        /// <summary>망의 네 귀퉁이 — 왼쪽 위에 점수, 오른쪽 위에 안내, 오른쪽 아래에 마디의 빛깔.</summary>
        private void Corners(Transform bed)
        {
            bool bloomed = Body.HasBloomed(gate);
            Color ink = GrowthView.BrightOf(gate);
            Text title = InkUi.Label(bed, "PointsWord", bloomed ? "특성 점수" : "개화", 21, InkUi.Faint, TextAnchor.UpperLeft, true);
            InkUi.Pin(title.gameObject, 0f, 1f, 34, -24, 160, 32, 0f, 1f);
            Text sum = InkUi.Label(bed, "PointsLeft", bloomed ? Body.FreePoints(gate).ToString() : GrowthView.DepthWord(Body, gate), bloomed ? 58 : 36, bloomed ? InkUi.Gold : ink, TextAnchor.UpperLeft, true);
            sum.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(sum.gameObject, 0f, 1f, 32, -46, 200, 70, 0f, 1f);
            // 다음 점수까지 — 깊이 하나에 붓자국 하나. 피지 않은 단전은 긴 붓자국 하나로 보인다.
            if (!bloomed) Stripe.Draw(bed, "Next", 38, -98, 170, 16, Body.ReleasedOf(gate) / (float)Blossom.Depth, 1f, ink, new Color(1f, 1f, 1f, 0.16f));
            else
                for (int i = 0; i < Blossom.Step; i++)
                {
                    RawImage dab = Relics.Stroke(bed, "Next" + i, i < Blossom.Step - Body.DepthToNextPoint(gate) ? InkUi.Gold : new Color(1f, 1f, 1f, 0.22f), 1f);
                    InkUi.Pin(dab.gameObject, 0f, 1f, 36 + i * 48, -124, 42, 17, 0f, 1f).localRotation = Quaternion.Euler(0f, 0f, 6f);
                }

            Button help = InkUi.Button(bed, "Guide", "안내", 22, () => App.StartCoroutine(Help()));
            InkUi.Pin(help.gameObject, 1f, 1f, -28, -24, 126, 48, 1f, 1f);

            string[] words = { "개방", "가능", "점수 부족", "잠김" };
            Color[] rims = { InkUi.Gold, ink, Short(ink), new Color(0.36f, 0.35f, 0.36f) };
            for (int i = 0; i < words.Length; i++)
            {
                Transform spot = InkUi.Pin(InkUi.Group(bed, "Key" + i), 1f, 0f, -136, 128 - i * 33, 10, 10).transform;
                if (i == 1) Glow(spot, Vector2.zero, ink, 29f);
                Disc(spot, "Dot", rims[i], 22f).raycastTarget = false;
                Text word = InkUi.Label(bed, "KeyWord", words[i], 20, i == 0 ? InkUi.Gold : i == 1 ? InkUi.Paper : InkUi.Faint, TextAnchor.MiddleLeft, true);
                InkUi.Pin(word.gameObject, 1f, 0f, -114, 128 - i * 33, 96, 30, 0f, 0.5f);
            }
        }

        private IEnumerator Help()
        {
            if (away) yield break;
            away = true;
            Root.gameObject.SetActive(false);
            yield return BloomGuide.Show(App, who, gate, false);
            Root.gameObject.SetActive(true);
            away = false;
        }

        private static Vector2 At(BloomNode node)
        {
            float turn = (float)node.Angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * ((float)node.Reach * Reach);
        }

        private static float SizeOf(BloomNode node) =>
            node.Size == BloomSize.Small ? 58f : node.Size == BloomSize.Large ? 72f : node.Size == BloomSize.Trait ? 96f : 84f;

        internal static Image Disc(Transform parent, string name, Color rim, float size)
        {
            Image edge = InkUi.Fill(parent, name, rim, true);
            edge.sprite = InkUi.Frame("disc");
            InkUi.Pin(edge.gameObject, 0.5f, 0.5f, 0, 0, size, size);
            Image face = InkUi.Fill(edge.transform, "Face", new Color(0.075f, 0.07f, 0.08f));
            face.sprite = InkUi.Frame("disc");
            InkUi.Place(face.gameObject, 0, 0, 1, 1, 4, 4, 4, 4);
            return edge;
        }

        /// <summary>찍을 수 있는 마디의 둘레에서 숨 쉬는 빛.</summary>
        internal static void Glow(Transform parent, Vector2 at, Color ink, float size)
        {
            Image glow = InkUi.Fill(parent, "Glow", new Color(ink.r, ink.g, ink.b, 0.55f));
            glow.sprite = InkUi.Frame("disc");
            InkUi.Pin(glow.gameObject, 0.5f, 0.5f, at.x, at.y, size, size);
            glow.gameObject.AddComponent<Breathing>();
        }

        /// <summary>길은 닿았으나 점수가 모자란 마디의 테.</summary>
        private static Color Short(Color ink) => Color.Lerp(ink, new Color(0.12f, 0.11f, 0.12f), 0.5f);

        private void Knot(Transform heart, BloomNode node, Color ink)
        {
            bool open = Body.IsOpen(node), near = Body.IsWithinReach(node), can = Body.CanOpen(node);
            float size = SizeOf(node);
            Vector2 at = At(node);
            if (can) Glow(heart, at, ink, size + 14f);
            Image edge = Disc(heart, "Node " + node.Name, open ? InkUi.Gold : can ? ink : near ? Short(ink) : new Color(0.36f, 0.35f, 0.36f), size);
            edge.rectTransform.anchoredPosition = at;
            RawImage mark = MarkOf(edge.transform, node);
            mark.color = open ? Color.white : can ? new Color(0.86f, 0.86f, 0.86f) : near ? new Color(0.62f, 0.62f, 0.62f) : new Color(0.44f, 0.44f, 0.46f);
            float inset = size * (node.Size == BloomSize.Trait || node.Size == BloomSize.Deepen ? 0.13f : 0.2f);
            InkUi.Place(mark.gameObject, 0, 0, 1, 1, inset, inset, inset, inset);

            var button = edge.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => Touch(node));
            edge.gameObject.AddComponent<Glance>().Bind(() => Tell(node), size);
        }

        /// <summary>마디의 문양. 새 특성과 강화는 그 특성의 문양이고, 나머지는 맨 앞 능력의 문양이다(<c>Ui/bloom.png</c>, 5×4, <see cref="BloomStat"/> 의 차례).</summary>
        private RawImage MarkOf(Transform parent, BloomNode node)
        {
            string trait = node.Size == BloomSize.Trait ? node.Name : Body.RootOf(node)?.Name;
            if (trait != null) return InkUi.Picture(parent, "Mark", Resources.Load<Texture2D>("Traits/" + trait));
            return StatMark(parent, node.Gives[0].stat);
        }

        internal static RawImage StatMark(Transform parent, BloomStat which)
        {
            RawImage mark = InkUi.Picture(parent, "Mark", Resources.Load<Texture2D>("Ui/bloom"));
            int stat = (int)which;
            mark.uvRect = new Rect(stat % 5 / 5f, (3 - stat / 5) / 4f, 1f / 5f, 1f / 4f);
            return mark;
        }

        private void Touch(BloomNode node)
        {
            seen = node;
            if (Body.CanOpen(node)) { Sound.Play("confirm", 0.6f); Unfold(() => Body.Open(node)); return; }
            if (Body.CanClose(node)) { Body.Close(node); Sound.Play("page", 0.8f); }
            else { Tell(node); return; }
            Look(who);
        }

        /// <summary>마디를 연다. 처음 얻은 특성이 있으면 그 장면을 보고 돌아온다.</summary>
        private void Unfold(Action open)
        {
            List<Trait> fresh = Body.Unfold(open);
            Look(who);
            if (fresh.Count > 0) App.StartCoroutine(Tale(fresh));
        }

        private IEnumerator Tale(List<Trait> fresh)
        {
            if (away) yield break;
            away = true;
            yield return TraitTale.Play(App, who, fresh);
            away = false;
        }

        // ─────────────── 오른쪽 — 풀이 ───────────────

        private const float Page = 364f;

        /// <summary>종이 한 장. 맨 위의 먹띠에 이름, 그 아래에 하는 일, 맨 아래에 지금까지 쌓은 몫.</summary>
        private void Tell(BloomNode node)
        {
            seen = node;
            UiFactory.Clear(note);
            Color ink = GrowthView.BrightOf(gate);
            Shard band = InkUi.Panel(note, "Band", 1f, Cut.Slab);
            InkUi.Pin(band.gameObject, 0f, 1f, -14, -22, 420, 132, 0f, 1f);
            Image plate = Disc(band.transform, "Plate", node == null || Body.IsOpen(node) ? InkUi.Gold : ink, 98f);
            InkUi.Pin(plate.gameObject, 0f, 0.5f, 72, 0, 98, 98);
            RawImage mark = node == null ? GrowthView.Icon(plate.transform, gate, who.Look, who.Woman) : MarkOf(plate.transform, node);
            float inset = node == null ? 7f : 15f;
            InkUi.Place(mark.gameObject, 0, 0, 1, 1, inset, inset, inset, inset);

            if (node == null) Overview(band.transform, ink); else Node(band.transform, node);
            Sums();

            if (!Body.HasBloomed(gate)) return;
            Button turn = InkUi.Button(note, "InTurn", "추천 개방", 22, () => Unfold(() => Body.OpenInTurn(gate)), true);
            turn.interactable = Body.FreePoints(gate) > 0;
            InkUi.Pin(turn.gameObject, 0f, 0f, 26, 28, 178, 54, 0f, 0f);
            Button back = InkUi.Button(note, "CloseAll", "전체 반환", 22, () => { Body.CloseAll(gate); Look(who); });
            back.interactable = Body.PointsOf(gate) > Body.FreePoints(gate);
            InkUi.Pin(back.gameObject, 0f, 0f, 214, 28, 178, 54, 0f, 0f);
        }

        /// <summary>마디를 가리키지 않을 때 — 이 단전이 무엇이고 어디까지 왔는가.</summary>
        private void Overview(Transform band, Color ink)
        {
            bool bloomed = Body.HasBloomed(gate);
            Fit(band, Growth.Names[(int)gate], 136f, 20f, 34, InkUi.Paper, 250f);
            Fit(band, bloomed ? "개화" : "개화 전", 136f, -24f, 22, bloomed ? InkUi.Gold : InkUi.Faint, 250f);
            int open = 0, all = 0;
            foreach (BloomNode each in Body.WebOf(gate).Nodes) { all++; if (Body.IsOpen(each)) open++; }
            float y = -172f;
            Row(null, "단전 깊이", GrowthView.DepthWord(Body, gate), ref y, 24);
            Row(null, "개방한 마디", open + " / " + all, ref y, 24);
            Row(null, bloomed ? "다음 점수" : "개화까지", "깊이 " + Body.DepthToNextPoint(gate), ref y, 24);
            About(GrowthView.MeaningOf(gate), y);
        }

        private void Node(Transform band, BloomNode node)
        {
            Trait root = Body.RootOf(node);
            Fit(band, node.Name, 136f, 20f, 30, InkUi.Paper, 254f);
            string kind = root != null ? root.Name + " 강화" : node.Size == BloomSize.Trait ? "새 특성" : node.Size == BloomSize.Peak ? "끝 마디" : node.Size == BloomSize.Large ? "큰 마디" : "작은 마디";
            Fit(band, kind, 136f, -24f, 21, node.Size == BloomSize.Trait || root != null ? InkUi.Gold : InkUi.Faint, 158f);
            for (int i = 0; i < node.Cost; i++)
            {
                Image pip = InkUi.Fill(band, "Cost" + i, InkUi.Gold);
                InkUi.Pin(pip.gameObject, 1f, 0.5f, -40 - (node.Cost - 1 - i) * 25, -25, 14, 14).localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            float y = -172f;
            foreach ((BloomStat stat, int amount) in node.Gives) Row(stat, Blossom.NameOf(stat), Blossom.AmountOf(stat, amount), ref y, 31);
            About(node.About, y);

            (string word, Color color) = StateOf(node);
            Image strip = Skew.On(InkUi.Fill(note, "State", color), 0.35f);
            InkUi.Pin(strip.gameObject, 0f, 1f, 34, -404, Page - 14f, 42, 0f, 1f);
            Text say = InkUi.Label(strip.transform, "Word", word, 23, Color.white, TextAnchor.MiddleCenter, true);
            InkUi.Place(say.gameObject, 0, 0, 1, 1);
        }

        /// <summary>능력 한 줄 — 문양, 이름, 오른쪽 끝에 큰 숫자.</summary>
        private void Row(BloomStat? stat, string name, string value, ref float y, int size)
        {
            float left = 30f;
            if (stat != null)
            {
                Image seat = Disc(note, "Seat", InkUi.Black, 40f);
                InkUi.Pin(seat.gameObject, 0f, 1f, 30, y - 2f, 40, 40, 0f, 1f);
                seat.raycastTarget = false;
                InkUi.Place(StatMark(seat.transform, stat.Value).gameObject, 0, 0, 1, 1, 8, 8, 8, 8);
                left = 82f;
            }
            Text word = InkUi.Label(note, "Give", name, 24, InkUi.Black, TextAnchor.MiddleLeft, true);
            word.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(word.gameObject, 0f, 1f, left, y, 180, 44, 0f, 1f);
            Text sum = InkUi.Label(note, "Amount", value, size, stat != null ? InkUi.Moss : InkUi.Bronze, TextAnchor.MiddleRight, true);
            sum.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(sum.gameObject, 0f, 1f, 28f + Page, y, 160, 44, 1f, 1f);
            RawImage rule = Relics.Stroke(note, "Rule", new Color(0.2f, 0.17f, 0.14f, 0.30f), 1f);
            InkUi.Pin(rule.gameObject, 0f, 1f, 28, y - 45f, Page, 6f, 0f, 1f);
            y -= 54f;
        }

        private void About(string word, float y)
        {
            Text text = InkUi.Label(note, "About", word, 20, InkUi.Ash, TextAnchor.UpperLeft);
            InkUi.Pin(text.gameObject, 0f, 1f, 30, y - 8f, Page - 2f, 56, 0f, 1f);
        }

        /// <summary>이 단전에서 찍은 마디가 주는 것을 다 더한 표.</summary>
        private void Sums()
        {
            Text head = InkUi.Label(note, "SumWord", "누적 효과", 22, InkUi.Black, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 28, -462, 140, 32, 0f, 1f);
            RawImage rule = Relics.Stroke(note, "SumRule", InkUi.Black, 1f);
            InkUi.Pin(rule.gameObject, 0f, 1f, 130, -473, Page - 102f, 10, 0f, 1f);
            var sums = new int[Enum.GetValues(typeof(BloomStat)).Length];
            foreach (BloomNode each in Body.WebOf(gate).Nodes) if (Body.IsOpen(each)) foreach ((BloomStat stat, int amount) in each.Gives) sums[(int)stat] += amount;
            int row = 0;
            for (int i = 0; i < sums.Length; i++)
            {
                if (sums[i] == 0) continue;
                float x = 28f + row % 2 * 190f, y = -500f - row / 2 * 30f;
                Text name = InkUi.Label(note, "SumName", Blossom.NameOf((BloomStat)i), 19, InkUi.Ash, TextAnchor.MiddleLeft, true);
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(name.gameObject, 0f, 1f, x, y, 110, 28, 0f, 1f);
                Text value = InkUi.Label(note, "SumValue", Blossom.AmountOf((BloomStat)i, sums[i]), 20, InkUi.Slate, TextAnchor.MiddleRight, true);
                value.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(value.gameObject, 0f, 1f, x + 174f, y, 80, 28, 1f, 1f);
                row++;
            }
            if (row > 0) return;
            Text none = InkUi.Label(note, "SumNone", "없음", 19, InkUi.Ash, TextAnchor.MiddleLeft, true);
            InkUi.Pin(none.gameObject, 0f, 1f, 28, -500, 110, 28, 0f, 1f);
        }

        private (string, Color) StateOf(BloomNode node)
        {
            if (Body.IsOpen(node)) return ("개방 완료", InkUi.Moss);
            if (!Body.HasBloomed(gate)) return ("개화 전", InkUi.Ash);
            if (!Body.IsWithinReach(node)) return ("이어진 마디 필요", InkUi.Ash);
            int free = Body.FreePoints(gate);
            return free >= node.Cost ? ("개방 가능", InkUi.Bronze) : ("점수 " + (node.Cost - free) + " 부족", InkUi.Crimson);
        }

        /// <summary>먹띠 위의 글. 길면 그만큼 작게 쓴다.</summary>
        private static void Fit(Transform band, string word, float x, float y, int size, Color color, float room)
        {
            Text text = InkUi.Label(band, "Word", word, size, color, TextAnchor.MiddleLeft, true);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            while (text.fontSize > 16 && text.preferredWidth > room) text.fontSize--;
            InkUi.Pin(text.gameObject, 0f, 0.5f, x, y, room, size + 10, 0f, 0.5f);
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && (away || !Dismissed()))
            {
                Trait crown = away ? null : Body.TakeTriune();
                if (crown != null) yield return Tale(new List<Trait> { crown });
                yield return null;
            }
        }

        /// <summary>찍지 않은 점수가 있으면 인물 단추에 뜨는 표시. 나와 나설 동료의 점수를 함께 센다. 새로 핀 단전이 있으면 단추를 대신 눌러 개화를 맞이한다.</summary>
        public static void Badge(GameApp app, Transform button) => button.gameObject.AddComponent<PointBadge>().Bind(app);

        /// <summary>마디에 마우스가 오거나 자판이 짚으면 풀이를 보이고 조금 키운다.</summary>
        private sealed class Glance : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
        {
            private Action show;
            private float size;

            public void Bind(Action onSee, float wide) { show = onSee; size = wide; }
            public void OnPointerEnter(PointerEventData e) => On(true);
            public void OnPointerExit(PointerEventData e) => On(false);
            public void OnSelect(BaseEventData e) => On(true);
            public void OnDeselect(BaseEventData e) => On(false);

            private void On(bool on)
            {
                transform.localScale = Vector3.one * (on ? 1f + 8f / size : 1f);
                if (on) show();
            }
        }

        private sealed class PointBadge : MonoBehaviour
        {
            private GameApp app;
            private GameObject mark;
            private Text count;
            private float next;

            /// <summary>땅에 내려선 뒤 숨을 고르는 사이. 화면이 밝아지고 나서 맞이한다.</summary>
            private float settle = 1.6f;

            public void Bind(GameApp of)
            {
                app = of;
                mark = InkUi.Alarm(transform, "Points", "", InkUi.Crimson);
                InkUi.Pin(mark, 1f, 1f, 6, 4, 34, 30, 1f, 1f);
                count = mark.GetComponentInChildren<Text>(true);
            }

            private void Update()
            {
                settle -= Tick.Step;
                if (Time.unscaledTime < next) return;
                next = Time.unscaledTime + 1f;
                if (settle < 0f && app.State.WaitingBlooms().Count > 0) { GetComponent<Button>().onClick.Invoke(); return; }
                int free = app.State.FreePoints();
                foreach (Companion mate in app.Library.Party(app.State)) free += mate.BodyIn(app.State).FreePoints();
                mark.SetActive(free > 0);
                count.text = free.ToString();
            }
        }
    }

    /// <summary>거미줄의 실. 둘레를 잇는 실은 가운데로 처진다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class WebThreads : MaskableGraphic
    {
        private const int Steps = 14;
        private readonly List<(Vector2 from, Vector2 to, Color color, float wide)> threads = new List<(Vector2, Vector2, Color, float)>();

        public static WebThreads Make(Transform parent)
        {
            var go = new GameObject("Threads", typeof(WebThreads));
            go.transform.SetParent(parent, false);
            var made = go.GetComponent<WebThreads>();
            made.raycastTarget = false;
            InkUi.Pin(go, 0.5f, 0.5f, 0, 0, 10, 10);
            return made;
        }

        public void Add(Vector2 from, Vector2 to, Color color, float wide)
        {
            threads.Add((from, to, color, wide));
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            // 밝은 실이 어두운 실 위에 놓이게 굵기 차례로 긋는다.
            threads.Sort((a, b) => (a.wide * 10f + a.color.a).CompareTo(b.wide * 10f + b.color.a));
            foreach ((Vector2 from, Vector2 to, Color ink, float wide) in threads)
            {
                bool around = Mathf.Abs(from.magnitude - to.magnitude) < 60f && from.sqrMagnitude > 1f && to.sqrMagnitude > 1f;
                Vector2 middle = (from + to) * 0.5f * (around ? 0.82f : 1f);
                int start = mesh.currentVertCount;
                for (int i = 0; i <= Steps; i++)
                {
                    float t = i / (float)Steps, u = 1f - t;
                    Vector2 at = u * u * from + 2f * u * t * middle + t * t * to, way = (u * (middle - from) + t * (to - middle)).normalized;
                    Vector2 side = new Vector2(-way.y, way.x) * wide * 0.5f;
                    mesh.AddVert(at + side, ink, Vector2.zero);
                    mesh.AddVert(at - side, ink, Vector2.zero);
                    if (i == 0) continue;
                    int v = start + i * 2;
                    mesh.AddTriangle(v - 2, v, v + 1);
                    mesh.AddTriangle(v - 2, v + 1, v - 1);
                }
            }
        }
    }
}
