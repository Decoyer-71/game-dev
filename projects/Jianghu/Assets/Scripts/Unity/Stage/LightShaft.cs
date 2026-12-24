using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>싸우는 동안 왼쪽 위에서 비껴드는 옅은 빛기둥. 카메라에 매달려 언제나 같은 자리에 든다.</summary>
    public sealed class LightShaft : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private const float Far = 9f;

        private Material body;
        private Color hue;
        private float bright;

        public static GameObject Make(Transform eye)
        {
            var go = new GameObject("LightShaft", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(eye, false);
            go.transform.localPosition = new Vector3(0f, 0f, Far);
            var made = go.AddComponent<LightShaft>();
            // 굵기가 다른 세 줄기. 아래로 갈수록, 가장자리로 갈수록 스러진다.
            var points = new Vector3[27];
            var hues = new Color[27];
            var faces = new int[3 * 4 * 6];
            for (int s = 0, f = 0; s < 3; s++)
            {
                float left = -5.4f + s * 2.1f, wide = s == 1 ? 1.9f : 1f, lit = s == 1 ? 1f : 0.6f;
                for (int row = 0; row < 3; row++)
                for (int col = 0; col < 3; col++)
                {
                    float down = row / 2f, across = col - 1f;
                    int at = s * 9 + row * 3 + col;
                    points[at] = new Vector3(left + down * 4.6f + across * wide * (0.35f + 0.55f * down), 3.4f - down * 5.4f, s * 0.05f);
                    hues[at] = new Color(1f, 1f, 1f, across == 0f ? lit * (row == 0 ? 0.9f : row == 1 ? 0.6f : 0f) : 0f);
                    if (row == 2 || col == 2) continue;
                    int[] six = { at, at + 1, at + 4, at, at + 4, at + 3 };
                    foreach (int corner in six) faces[f++] = corner;
                }
            }
            var mesh = new Mesh { name = "LightShaft", vertices = points, colors = hues, uv = new Vector2[27], triangles = faces };
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var view = go.GetComponent<MeshRenderer>();
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows = false;
            view.material = made.body = new Material(Resources.Load<Material>("Stage/Mote"));
            made.body.SetFloat("_Cull", 0f);
            return go;
        }

        /// <param name="amount">0 이면 없다.</param>
        public void Show(float amount, Color sun)
        {
            hue = Color.Lerp(sun, Color.white, 0.2f);
            bright = 0.13f * amount;
            gameObject.SetActive(amount > 0f);
        }

        private void LateUpdate()
        {
            Color now = hue;
            now.a = bright * (0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 0.7f));
            body.SetVector(BaseColor, now);
        }

        private void OnDestroy()
        {
            Destroy(body);
            Destroy(GetComponent<MeshFilter>().sharedMesh);
        }
    }
}
