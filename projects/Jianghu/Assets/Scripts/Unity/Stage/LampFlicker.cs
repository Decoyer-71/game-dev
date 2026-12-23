using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>등불의 일렁임.</summary>
    public sealed class LampFlicker : MonoBehaviour
    {
        private Light lamp;
        private float basis, offset;

        private void Awake()
        {
            lamp = GetComponent<Light>();
            basis = lamp.intensity;
            offset = Random.value * 100f;
        }

        private void Update()
        {
            lamp.intensity = basis * (0.86f + 0.28f * Mathf.PerlinNoise(Time.time * 2.6f, offset));
        }
    }
}
