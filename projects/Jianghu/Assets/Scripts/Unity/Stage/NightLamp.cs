using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>해가 지면 켜지고 날이 밝으면 꺼지는 불. 얼마나 밝은지는 마을의 때가 정한다.</summary>
    internal sealed class NightLamp : MonoBehaviour
    {
        /// <summary>지금 마을의 불이 얼마나 밝은가. 0~1. <see cref="WorldStage"/> 가 빛을 바꿀 때 적는다.</summary>
        internal static float Kindled;

        private Light lamp;
        private float power, offset;

        public static void Hang(Transform root, Vector3 at, float power, float range)
        {
            var go = new GameObject("NightLamp");
            go.transform.SetParent(root, false);
            go.transform.position = at;
            var made = go.AddComponent<NightLamp>();
            made.lamp = go.AddComponent<Light>();
            made.lamp.type = LightType.Point;
            made.lamp.color = new Color(1f, 0.68f, 0.34f);
            made.lamp.range = range;
            made.power = power;
            made.offset = at.x * 7.3f + at.z;
            made.Update();
        }

        private void Update()
        {
            lamp.enabled = Kindled > 0.01f;
            lamp.intensity = power * Kindled * (0.88f + 0.24f * Mathf.PerlinNoise(Time.time * 2.2f, offset));
        }
    }
}
