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
    /// 특성망 화면 — 단전 하나의 망을 거미줄로 펼친다. 가운데가 그 단전이고, 이어진 마디를 눌러 찍는다. 찍은 마디를 다시 누르면 되돌린다.
    /// 규칙은 전부 <see cref="Blossom"/> 에 있다. 여기서는 그리고 묻기만 한다.
    /// </summary>
    internal sealed class BloomScreen : GameScreen, IVisit
    {
        private const float Reach = 322f;

        private bool done;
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
            Middle(spot.transform, Growth.Names[(int)which] + "  " + Body.ReleasedOf(which), -152f, 25, on ? InkUi.Paper : InkUi.Faint, 230f);
            int free = Body.FreePoints(which);
            Middle(spot.transform, !bloomed ? "개화까지 " + Body.DepthToNextPoint(which) : free > 0 ? "남은 점수 " + free : "개화", -188f, 22, free > 0 ? InkUi.Gold : bloomed ? ink : InkUi.Faint, 230f);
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

        private static Vector2 At(BloomNode node)
        {
            float turn = (float)node.Angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * ((float)node.Reach * Reach);
        }

        private static float SizeOf(BloomNode node) =>
            node.Size == BloomSize.Small ? 58f : node.Size == BloomSize.Large ? 72f : node.Size == BloomSize.Trait ? 96f : 84f;

        private static Image Disc(Transform parent, string name, Color rim, float size)
        {
            Image edge = InkUi.Fill(parent, name, rim, true);
            edge.sprite = InkUi.Frame("disc");
            InkUi.Pin(edge.gameObject, 0.5f, 0.5f, 0, 0, size, size);
            Image face = InkUi.Fill(edge.transform, "Face", new Color(0.075f, 0.07f, 0.08f));
            face.sprite = InkUi.Frame("disc");
            InkUi.Place(face.gameObject, 0, 0, 1, 1, 4, 4, 4, 4);
            return edge;
        }

        private void Knot(Transform heart, BloomNode node, Color ink)
        {
            bool open = Body.IsOpen(node), near = Body.IsWithinReach(node), can = Body.CanOpen(node);
            float size = SizeOf(node);
            Vector2 at = At(node);
            if (can)
            {
                Image glow = InkUi.Fill(heart, "Glow", new Color(ink.r, ink.g, ink.b, 0.55f));
                glow.sprite = InkUi.Frame("disc");
                InkUi.Pin(glow.gameObject, 0.5f, 0.5f, at.x, at.y, size + 14f, size + 14f);
                glow.gameObject.AddComponent<Breathing>();
            }
            Image edge = Disc(heart, "Node " + node.Name, open ? InkUi.Gold : near ? ink : new Color(0.36f, 0.35f, 0.36f), size);
            edge.rectTransform.anchoredPosition = at;
            RawImage mark = MarkOf(edge.transform, node);
            mark.color = open ? Color.white : near ? new Color(0.86f, 0.86f, 0.86f) : new Color(0.44f, 0.44f, 0.46f);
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
            RawImage mark = InkUi.Picture(parent, "Mark", Resources.Load<Texture2D>("Ui/bloom"));
            int stat = (int)node.Gives[0].stat;
            mark.uvRect = new Rect(stat % 5 / 5f, (3 - stat / 5) / 4f, 1f / 5f, 1f / 4f);
            return mark;
        }

        private void Touch(BloomNode node)
        {
            seen = node;
            if (Body.CanOpen(node)) { Body.Open(node); Sound.Play("confirm", 0.6f); }
            else if (Body.CanClose(node)) { Body.Close(node); Sound.Play("page", 0.8f); }
            else { Tell(node); return; }
            Look(who);
        }

        // ─────────────── 오른쪽 — 풀이 ───────────────

        private void Tell(BloomNode node)
        {
            seen = node;
            UiFactory.Clear(note);
            const float wide = 364f;
            if (node == null)
            {
                bool bloomed = Body.HasBloomed(gate);
                Line(Growth.Names[(int)gate] + (bloomed ? " 특성망" : " 봉오리"), 28f, -26f, 34, InkUi.Black, true);
                Line(bloomed ? "저절로 자라는 능력은 줄고, 깊어질 때마다 특성 점수 하나" : "깊이 " + Blossom.Depth + "에서 개화. 그때부터 특성 점수로 마디를 찍음", 28f, -82f, 22, InkUi.Ash, false, wide, 64f);
                Line(bloomed ? "남은 점수 " + Body.FreePoints(gate) : "개화까지 깊이 " + Body.DepthToNextPoint(gate), 28f, -160f, 27, InkUi.Bronze, true);
                if (bloomed) Line("다음 점수까지 깊이 " + Body.DepthToNextPoint(gate), 28f, -200f, 21, InkUi.Ash, false);
            }
            else
            {
                RawImage mark = MarkOf(note, node);
                InkUi.Pin(mark.gameObject, 0f, 1f, 24, -24, 84, 84, 0f, 1f);
                Line(node.Name, 120f, -28f, 29, InkUi.Black, true);
                Trait root = Body.RootOf(node);
                Line(root != null ? root.Name + " 강화" : node.Size == BloomSize.Trait ? "새 특성" : node.Size == BloomSize.Peak ? "끝 마디" : node.Size == BloomSize.Large ? "큰 마디" : "작은 마디", 120f, -70f, 21, InkUi.Bronze, true);
                float y = -124f;
                foreach ((BloomStat stat, int amount) in node.Gives) { Line(Blossom.Word(stat, amount), 28f, y, 27, InkUi.Moss, true); y -= 38f; }
                Line(node.About, 28f, y - 4f, 20, InkUi.Ash, false, wide, 32f);
                (string word, Color color) = StateOf(node);
                Line(word, 28f, y - 44f, 22, color, true);
            }

            Image rule = InkUi.Fill(note, "Rule", new Color(0.2f, 0.17f, 0.14f, 0.35f));
            InkUi.Pin(rule.gameObject, 0f, 1f, 28, -326, wide, 2, 0f, 1f);
            Line("찍은 마디의 몫", 28f, -338f, 23, InkUi.Black, true);
            var sums = new int[Enum.GetValues(typeof(BloomStat)).Length];
            foreach (BloomNode each in Body.WebOf(gate).Nodes) if (Body.IsOpen(each)) foreach ((BloomStat stat, int amount) in each.Gives) sums[(int)stat] += amount;
            int row = 0;
            for (int i = 0; i < sums.Length; i++)
            {
                if (sums[i] == 0) continue;
                Line(Blossom.Word((BloomStat)i, sums[i]), 28f + row % 2 * 184f, -376f - row / 2 * 32f, 20, InkUi.Slate, true);
                row++;
            }
            if (row == 0) Line("아직 없음", 28f, -376f, 20, InkUi.Ash, false);

            if (!Body.HasBloomed(gate)) return;
            Button turn = InkUi.Button(note, "InTurn", "차례대로 찍기", 23, () => { Body.OpenInTurn(gate); Look(who); }, true);
            turn.interactable = Body.FreePoints(gate) > 0;
            InkUi.Pin(turn.gameObject, 0f, 0f, 28, 92, wide, 54, 0f, 0f);
            Button back = InkUi.Button(note, "CloseAll", "모두 되돌리기", 23, () => { Body.CloseAll(gate); Look(who); });
            back.interactable = row > 0;
            InkUi.Pin(back.gameObject, 0f, 0f, 28, 26, wide, 54, 0f, 0f);
        }

        private (string, Color) StateOf(BloomNode node)
        {
            if (Body.IsOpen(node)) return Body.CanClose(node) ? ("찍은 마디. 다시 누르면 되돌림", InkUi.Moss) : ("뒤에 이어진 마디부터 되돌리기", InkUi.Ash);
            string cost = "점수 " + node.Cost;
            if (!Body.HasBloomed(gate)) return (cost + ". 깊이 " + Blossom.Depth + " 개화 뒤", InkUi.Ash);
            if (!Body.IsWithinReach(node)) return (cost + ". 이어진 마디부터", InkUi.Ash);
            int free = Body.FreePoints(gate);
            return free >= node.Cost ? (cost + ". 누르면 찍음", InkUi.Bronze) : ("점수 " + (node.Cost - free) + " 모자람", InkUi.Crimson);
        }

        private void Line(string word, float x, float y, int size, Color color, bool bold, float width = 0f, float tall = 0f)
        {
            Text text = InkUi.Label(note, "Word", word, size, color, TextAnchor.UpperLeft, bold);
            if (width <= 0f) text.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(text.gameObject, 0f, 1f, x, y, Mathf.Max(width, 100f), Mathf.Max(tall, size + 10f), 0f, 1f);
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !Dismissed()) yield return null;
        }

        /// <summary>찍지 않은 점수가 있으면 인물 단추에 뜨는 표시. 나와 나설 동료의 점수를 함께 센다.</summary>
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

            public void Bind(GameApp of)
            {
                app = of;
                mark = InkUi.Alarm(transform, "Points", "", InkUi.Crimson);
                InkUi.Pin(mark, 1f, 1f, 6, 4, 34, 30, 1f, 1f);
                count = mark.GetComponentInChildren<Text>(true);
            }

            private void Update()
            {
                if (Time.unscaledTime < next) return;
                next = Time.unscaledTime + 1f;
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
