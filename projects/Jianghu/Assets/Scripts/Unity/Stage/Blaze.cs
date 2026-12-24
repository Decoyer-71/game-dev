using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 화로 · 횃불 · 모닥불에서 타오르는 도트 불꽃. 자리는 물건을 지을 때 함께 나온다(<c>Resources/Stage/Fires/&lt;모델&gt;.txt</c>),
    /// 그림은 <c>AgentScripts/fx/cook_flame.py</c> 가 굽는다.
    /// </summary>
    public sealed class Blaze : MonoBehaviour
    {
        private const int Frames = 12;
        private const float Rate = 13f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static Mesh[] tongues;
        private static Material body;

        private MeshFilter shape;
        private int offset;

        /// <summary>그 모델에 불이 있으면 피운다. <paramref name="light"/> 면 둘레도 비춘다(무대는 제 등불이 따로 있다).</summary>
        public static void Kindle(Transform thing, string model, bool light)
        {
            var spots = Resources.Load<TextAsset>("Stage/Fires/" + model);
            if (spots == null) return;
            foreach (string line in spots.text.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                float[] at = Array.ConvertAll(line.Trim().Split(' '), word => float.Parse(word, CultureInfo.InvariantCulture));
                var go = new GameObject("Blaze", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(thing, false);
                go.transform.localPosition = new Vector3(at[0], at[1], at[2] - 0.02f);
                go.transform.localScale = Vector3.one * at[3] * 1.25f;
                var view = go.GetComponent<MeshRenderer>();
                view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                view.receiveShadows = false;
                view.sharedMaterial = Body();
                go.AddComponent<Blaze>();
                if (!light) continue;
                var lamp = new GameObject("Glow").AddComponent<Light>();
                lamp.transform.SetParent(go.transform, false);
                lamp.transform.localPosition = new Vector3(0f, 0.5f, -0.4f);
                lamp.type = LightType.Point;
                lamp.color = new Color(1f, 0.56f, 0.24f);
                lamp.range = 5f;
                lamp.intensity = 3f;
                lamp.gameObject.AddComponent<LampFlicker>();
            }
        }

        private static Material Body()
        {
            if (body != null) return body;
            body = new Material(Resources.Load<Material>("Stage/Mote"));
            body.SetTexture("_BaseMap", Resources.Load<Texture2D>("Stage/Fx/flame"));
            body.SetColor(BaseColor, new Color(2.1f, 1.7f, 1.5f, 1f));
            body.SetFloat("_Cull", 0f);
            return body;
        }

        private static Mesh Tongue(int frame)
        {
            float left = frame / (float)Frames, right = (frame + 1) / (float)Frames;
            const float half = 0.333f;
            return new Mesh
            {
                name = "Blaze " + frame,
                vertices = new[] { new Vector3(-half, 0f), new Vector3(-half, 1f), new Vector3(half, 1f), new Vector3(half, 0f) },
                uv = new[] { new Vector2(left, 0f), new Vector2(left, 1f), new Vector2(right, 1f), new Vector2(right, 0f) },
                colors = new[] { Color.white, Color.white, Color.white, Color.white },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
        }

        private void Awake()
        {
            if (tongues == null || tongues[0] == null)
            {
                tongues = new Mesh[Frames];
                for (int i = 0; i < Frames; i++) tongues[i] = Tongue(i);
            }
            shape = GetComponent<MeshFilter>();
            offset = UnityEngine.Random.Range(0, Frames);
            Update();
        }

        private void Update() => shape.sharedMesh = tongues[((int)(Time.time * Rate) + offset) % Frames];
    }
}
