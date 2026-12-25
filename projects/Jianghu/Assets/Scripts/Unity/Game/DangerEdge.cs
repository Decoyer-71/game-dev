using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>몸이 위태로우면 화면 가장자리가 핏빛으로 숨 쉰다. 가운데는 비워 둔다.</summary>
    internal sealed class DangerEdge : MonoBehaviour
    {
        private const float Beat = 2.6f;
        private const int Size = 64;

        private static Texture2D haze;
        private RawImage image;
        private bool on;
        private float strength, deep;

        /// <param name="deep">가장 짙을 때의 세기. 걸어 다니는 땅에서는 옅게, 싸움에서는 짙게.</param>
        public static DangerEdge Build(Transform parent, float deep)
        {
            RawImage image = InkUi.Picture(parent, "Danger", Haze());
            image.color = Color.clear;
            InkUi.Place(image.gameObject, 0, 0, 1, 1);
            var made = image.gameObject.AddComponent<DangerEdge>();
            made.image = image;
            made.deep = deep;
            return made;
        }

        public void Show(bool danger) => on = danger;

        private void Update()
        {
            strength = Mathf.MoveTowards(strength, on ? 1f : 0f, Tick.Step * 1.6f);
            float breath = 0.72f + 0.28f * Mathf.Sin(Time.time * Beat);
            image.color = new Color(0.62f, 0.04f, 0.05f, deep * strength * breath);
            image.enabled = strength > 0f;
        }

        /// <summary>가장자리로 갈수록 짙어지는 결. 한 번만 굽는다.</summary>
        private static Texture2D Haze()
        {
            if (haze != null) return haze;
            haze = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var from = new Vector2(x + 0.5f, y + 0.5f) / Size * 2f - Vector2.one;
                    float far = Mathf.Pow(Mathf.Pow(Mathf.Abs(from.x), 4f) + Mathf.Pow(Mathf.Abs(from.y), 4f), 0.25f);
                    haze.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.84f, 1.14f, far))));
                }
            haze.Apply();
            return haze;
        }
    }

    /// <summary>숨 쉬듯 밝아졌다 어두워지는 것.</summary>
    internal sealed class Breathing : MonoBehaviour
    {
        private CanvasGroup group;

        private void Awake()
        {
            group = gameObject.GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        }

        private void Update() => group.alpha = 0.78f + 0.22f * Mathf.Sin(Time.time * 4f);
    }
}
