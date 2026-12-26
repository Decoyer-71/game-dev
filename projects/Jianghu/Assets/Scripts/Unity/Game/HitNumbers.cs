using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 피해 숫자. 하얗게 크게 터졌다가 제 빛깔로 줄어든다. 잇달아 맞으면 앞의 숫자를 위로 밀어 올리며 쌓인다.
    /// 숫자판은 <c>Resources/Ui/Digits.png</c>(열 자 × 네 빛깔) — <c>AgentScripts/ui/hit_digits.py</c> 가 만든다.
    /// </summary>
    internal sealed class HitNumbers : MonoBehaviour
    {
        /// <summary>숫자판의 줄. 위에서부터다.</summary>
        public enum Ink { Plain, Heavy, Taken }
        private const int Rows = 4, White = 3;

        private const float Stay = 0.85f, Gone = 1.15f, Burn = 0.09f;

        /// <summary>칸이 넓으므로 글자를 당겨 붙인다(칸 너비의 배).</summary>
        private const float Pitch = 0.60f, CellRatio = 104f / 128f;

        private sealed class Entry
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public RawImage[] Letters;
            public int[] Digits;
            public Ink Ink;
            public float Clock, Lift, Raised, Size;
            public bool Cooled;
        }

        private static Texture2D sheet;
        private readonly List<Entry> stack = new List<Entry>();
        private GameApp app;
        private Vector3 world;

        public static HitNumbers Build(Transform parent, GameApp app)
        {
            if (sheet == null) sheet = Resources.Load<Texture2D>("Ui/Digits");
            var made = InkUi.Group(parent, "Numbers").AddComponent<HitNumbers>();
            made.app = app;
            return made;
        }

        /// <param name="size">글자 키(화면 1080 기준).</param>
        public void Add(Vector3 at, int amount, Ink ink, float size)
        {
            if (stack.Count == 0) world = at;           // 쌓이는 동안에는 자리를 지킨다
            foreach (Entry old in stack) old.Lift += size * 0.8f;          // 잇달아 터진 숫자가 겹쳐 읽히지 않던 것(0.62)
            string text = amount.ToString();
            var entry = new Entry { Ink = ink, Size = size, Digits = new int[text.Length], Letters = new RawImage[text.Length] };
            GameObject go = InkUi.Group(transform, "Number");
            entry.Rect = (RectTransform)go.transform;
            entry.Rect.anchorMin = entry.Rect.anchorMax = new Vector2(0.5f, 0.5f);
            entry.Group = go.AddComponent<CanvasGroup>();
            entry.Group.blocksRaycasts = false;
            float cell = size * CellRatio / 0.72f, tall = size / 0.72f;
            for (int i = 0; i < text.Length; i++)
            {
                entry.Digits[i] = text[i] - '0';
                var letterGo = new GameObject("Digit", typeof(RectTransform));
                letterGo.transform.SetParent(go.transform, false);
                RawImage letter = entry.Letters[i] = letterGo.AddComponent<RawImage>();
                letter.texture = sheet;
                letter.raycastTarget = false;
                letter.rectTransform.sizeDelta = new Vector2(cell, tall);
                letter.rectTransform.anchoredPosition = new Vector2((i - (text.Length - 1) * 0.5f) * cell * Pitch, 0f);
            }
            Dye(entry, White);
            stack.Add(entry);
            LateUpdate();
        }

        /// <summary>떠 있는 숫자를 모두 걷는다.</summary>
        public void Clear()
        {
            foreach (Entry entry in stack) Destroy(entry.Rect.gameObject);
            stack.Clear();
        }

        private static void Dye(Entry entry, int row)
        {
            for (int i = 0; i < entry.Letters.Length; i++)
                entry.Letters[i].uvRect = new Rect(entry.Digits[i] / 10f, 1f - (row + 1f) / Rows, 0.1f, 1f / Rows);
        }

        private void LateUpdate()
        {
            if (stack.Count == 0) return;
            Vector2 at = app.ToScreen(world);
            at.y = Mathf.Min(at.y, 330f);                 // 큰 숫자가 쌓여도 적의 체력 판을 넘지 않게
            for (int i = stack.Count - 1; i >= 0; i--)
            {
                Entry entry = stack[i];
                entry.Clock += Tick.Step;
                if (entry.Clock > Gone) { Destroy(entry.Rect.gameObject); stack.RemoveAt(i); continue; }
                if (!entry.Cooled && entry.Clock > Burn) { entry.Cooled = true; Dye(entry, (int)entry.Ink); }
                entry.Raised = Mathf.Lerp(entry.Raised, entry.Lift, 1f - Mathf.Exp(-22f * Tick.Step));
                float grow = Mathf.Max(0f, 1f - entry.Clock / (Burn * 1.6f)), leave = Mathf.Clamp01((entry.Clock - Stay) / (Gone - Stay));
                entry.Rect.anchoredPosition = at + Vector2.up * (entry.Raised + leave * 18f);
                entry.Rect.localScale = Vector3.one * (1f + 0.75f * grow);
                entry.Group.alpha = 1f - leave;
            }
        }
    }
}
