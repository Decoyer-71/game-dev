using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>강호 지도. 아는 곳이 늘수록 채워진다.</summary>
    internal sealed class MapScreen : GameScreen
    {
        private static readonly Color MapInk = new Color(0.20f, 0.14f, 0.11f);

        private readonly RectTransform sheet;
        private string target;
        private bool done;

        public bool Travelled { get; private set; }

        public MapScreen(GameApp app) : base(app, "Map")
        {
            Image dim = InkUi.Fill(Root, "Dim", new Color(0.025f, 0.04f, 0.09f, 0.78f), true);
            InkUi.Place(dim.gameObject, 0, 0, 1, 1);
            RawImage paper = InkUi.Picture(Root, "Paper", MapPainter.Paint());
            sheet = InkUi.Pin(paper.gameObject, 0.5f, 0.5f, 0, 10, 1280, 768);

            JourneyState state = app.State;
            List<Place> places = app.Library.VisiblePlaces(state);
            Place here = app.Library.Places[state.Place];
            foreach (Place a in places) foreach (Place b in places)
                if (string.CompareOrdinal(a.Name, b.Name) < 0 && a.Roads.ContainsKey(b.Name)) Road(a, b);

            foreach (Place place in places)
            {
                bool current = place == here;
                bool near = here.Roads.TryGetValue(place.Name, out int days);
                Image dot = InkUi.Fill(sheet, "Dot " + place.Name, current ? new Color(0.66f, 0.18f, 0.10f) : MapInk);
                RectTransform rect = InkUi.Pin(dot.gameObject, (float)place.X, (float)place.Y, 0, 0, current ? 24 : 18, current ? 24 : 18);
                rect.localRotation = Quaternion.Euler(0, 0, 45);

                string name = place.Name;
                string label = place.Name + (current ? "\n현재 위치" : near ? "\n" + days + "일 거리" : "\n길 없음");
                if (app.Library.HasStory(state, name)) label = "◆ " + label;
                Button button = InkUi.Button(sheet, "Go " + name, label, 24, () => { target = name; done = true; }, near);
                InkUi.Pin(button.gameObject, (float)place.X, (float)place.Y, 0, -64, 258, 88);
                button.interactable = near;
            }

            Text title = InkUi.Label(sheet, "Title", "강호", 50, MapInk, TextAnchor.UpperLeft, true);
            InkUi.Pin(title.gameObject, 0f, 1f, 72, -56, 300, 70, 0f, 1f);
            Text legend = InkUi.Label(sheet, "Legend", "◆ 새로운 사건", 24, MapInk, TextAnchor.UpperLeft, true);
            InkUi.Pin(legend.gameObject, 0f, 1f, 76, -126, 300, 40, 0f, 1f);
            Button close = InkUi.Button(Root, "Close", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 0f, -44, 26, 218, 62, 1f, 0f);
        }

        private void Road(Place a, Place b)
        {
            var from = new Vector2((float)a.X * sheet.sizeDelta.x, (float)a.Y * sheet.sizeDelta.y);
            var to = new Vector2((float)b.X * sheet.sizeDelta.x, (float)b.Y * sheet.sizeDelta.y);
            int steps = Mathf.Max(2, (int)((to - from).magnitude / 18f));
            Vector2 bend = Vector2.Perpendicular(to - from) * 0.09f;
            for (int i = 1; i < steps; i++)
            {
                float t = i / (float)steps;
                Vector2 at = Vector2.Lerp(from, to, t) + bend * Mathf.Sin(t * Mathf.PI);
                Image dash = InkUi.Fill(sheet, "Road", new Color(0.36f, 0.20f, 0.14f, 0.8f));
                InkUi.Pin(dash.gameObject, 0f, 0f, at.x, at.y, 8, 5).localRotation =
                    Quaternion.FromToRotation(Vector3.right, to - from);
            }
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !Input.GetKeyDown(KeyCode.Escape)) yield return null;
            if (target == null) yield break;

            int days = App.Library.Travel(App.State, target);
            Travelled = true;
            App.Announce(new[] { target + " — " + days + "일 만에 도착" });
        }
    }

    /// <summary>먹으로 번진 산과 강을 종이에 그린다. 그림 파일 없이 코드로 만든다.</summary>
    internal static class MapPainter
    {
        private const int W = 640, H = 384;
        private static Texture2D painted;

        public static Texture2D Paint()
        {
            if (painted != null) return painted;
            var height = new float[W, H];
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) height[x, y] = Height(x, y);

            var pixels = new Color[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float grain = Mathf.PerlinNoise(x * 0.31f, y * 0.31f) * 0.05f + Mathf.PerlinNoise(x * 0.02f, y * 0.02f) * 0.10f;
                var c = new Color(0.86f - grain, 0.79f - grain * 1.1f, 0.63f - grain * 1.3f);

                float h = height[x, y];
                float slope = h - height[Mathf.Min(W - 1, x + 2), Mathf.Max(0, y - 2)];
                float mountain = Mathf.Clamp01((h - 0.52f) * 3.2f);
                float ink = Mathf.Clamp01(slope * 11f) * mountain + mountain * 0.10f;
                c = Color.Lerp(c, new Color(0.24f, 0.26f, 0.25f), ink * 0.78f);

                // 강 — 왼쪽 위 산에서 오른쪽 아래로
                float river = Mathf.Abs(y - (H * 0.47f - x * 0.13f + Mathf.Sin(x * 0.021f) * 26f + Mathf.Sin(x * 0.057f) * 8f)) - 2.5f - x * 0.011f;
                if (river < 0f) c = Color.Lerp(c, new Color(0.45f, 0.56f, 0.58f), 0.72f);
                else if (river < 1.6f) c = Color.Lerp(c, new Color(0.22f, 0.25f, 0.26f), 0.5f);

                // 해진 가장자리
                float edge = Mathf.Min(x, W - 1 - x, Mathf.Min(y, H - 1 - y)) - Mathf.PerlinNoise(x * 0.09f, y * 0.09f) * 9f;
                c = Color.Lerp(new Color(0.42f, 0.30f, 0.18f), c, Mathf.Clamp01(edge / 16f));
                c.a = edge < 0f ? 0f : 1f;
                pixels[y * W + x] = c;
            }
            painted = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            painted.SetPixels(pixels);
            painted.Apply();
            return painted;
        }

        private static float Height(int x, int y)
        {
            float a = Mathf.PerlinNoise(x * 0.012f + 7f, y * 0.016f + 3f), b = Mathf.PerlinNoise(x * 0.035f + 1f, y * 0.045f), c = Mathf.PerlinNoise(x * 0.10f, y * 0.12f);
            return a * 0.62f + (1f - Mathf.Abs(b * 2f - 1f)) * 0.26f + c * 0.10f;
        }
    }
}
