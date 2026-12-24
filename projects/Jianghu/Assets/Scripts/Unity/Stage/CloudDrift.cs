using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>벼랑 아래를 흘러가는 구름. 낭떠러지 칸에서만 피어나 옆으로 흐르고 가장자리에서 스러진다.</summary>
    internal sealed class CloudDrift : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private const float Speed = 0.42f, Reach = 7f;

        private sealed class Puff { public Transform Body; public MeshRenderer View; public Vector3 From; public float Phase, Thick; }

        private readonly List<Puff> puffs = new List<Puff>();
        private MaterialPropertyBlock block;
        private Material mist;

        public static void Spread(Transform root, Field field)
        {
            var open = new List<Vector2>();
            for (int z = 1; z < field.Depth - 1; z++)
                for (int x = 2; x < field.Width - 2; x++)
                    if (Deep(field, x, z) && Deep(field, x - 2, z) && Deep(field, x + 2, z) && Deep(field, x, z - 1) && Deep(field, x, z + 1)) open.Add(new Vector2(x, z));
            if (open.Count < 12) return;
            var go = new GameObject("CloudDrift");
            go.transform.SetParent(root, false);
            var made = go.AddComponent<CloudDrift>();
            made.block = new MaterialPropertyBlock();
            made.mist = new Material(Resources.Load<Material>("Stage/Mote"));
            made.mist.SetFloat("_Cull", 0f);
            var dice = new System.Random(field.Width * 13 + field.Depth);
            int count = Mathf.Min(26, open.Count / 9);
            for (int i = 0; i < count; i++)
            {
                Vector2 at = open[dice.Next(open.Count)];
                var body = new GameObject("Puff", typeof(MeshFilter), typeof(MeshRenderer));
                body.transform.SetParent(go.transform, false);
                body.GetComponent<MeshFilter>().sharedMesh = Billow(dice);
                var view = body.GetComponent<MeshRenderer>();
                view.sharedMaterial = made.mist;
                view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                view.receiveShadows = false;
                made.puffs.Add(new Puff { Body = body.transform, View = view, From = new Vector3(at.x, 0.04f, at.y), Phase = (float)dice.NextDouble(), Thick = 0.22f + (float)dice.NextDouble() * 0.24f });
            }
        }

        private static bool Deep(Field field, int x, int z) => field.GroundAt(x, z) == "구름";

        /// <summary>납작하게 누운 구름 한 덩이 — 가운데가 짙고 둘레가 스러지는 울퉁불퉁한 원.</summary>
        private static Mesh Billow(System.Random dice)
        {
            const int around = 14;
            var points = new Vector3[around + 1];
            var hues = new Color[around + 1];
            var faces = new int[around * 3];
            float wide = 1.8f + (float)dice.NextDouble() * 1.6f;
            hues[0] = Color.white;
            for (int i = 0; i < around; i++)
            {
                float a = i / (float)around * Mathf.PI * 2f, far = wide * (0.8f + (float)dice.NextDouble() * 0.4f);
                points[i + 1] = new Vector3(Mathf.Cos(a) * far, 0f, Mathf.Sin(a) * far * 0.42f);
                hues[i + 1] = new Color(1f, 1f, 1f, 0f);
                faces[i * 3] = 0; faces[i * 3 + 1] = (i + 1) % around + 1; faces[i * 3 + 2] = i + 1;
            }
            return new Mesh { name = "Billow", vertices = points, colors = hues, uv = new Vector2[around + 1], triangles = faces };
        }

        private void Update()
        {
            foreach (Puff puff in puffs)
            {
                float t = Mathf.Repeat(puff.Phase + Time.time * Speed / Reach, 1f);
                puff.Body.localPosition = puff.From + Vector3.right * ((t - 0.5f) * Reach);
                block.SetVector(BaseColor, new Color(0.92f, 0.95f, 1f, puff.Thick * Mathf.Sin(t * Mathf.PI)));
                puff.View.SetPropertyBlock(block);
            }
        }

        private void OnDestroy()
        {
            Destroy(mist);
            foreach (Puff puff in puffs) if (puff.Body != null) Destroy(puff.Body.GetComponent<MeshFilter>().sharedMesh);
        }
    }
}
