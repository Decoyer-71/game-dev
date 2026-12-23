using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>무대에 세우는 도트 그림 한 장. 아래 끝 가운데가 (X, Y, Z) 에 선다.</summary>
    public sealed class PaintedLayer
    {
        public string Picture;
        public float X, Y, Z;
        public float Height = 1f;
        public bool Flip;
        /// <summary>빛을 받지 않고 스스로 내는 밝기. 먼 산은 1(빛을 안 탄다), 기둥은 조금만.</summary>
        public float SelfLight = 0.2f;
        public Color Tint = Color.white;
        /// <summary>젖은 바닥에 비치는가. 바닥보다 앞에 있거나 아주 먼 것은 끈다.</summary>
        public bool Mirrored = true;
        /// <summary>양옆으로 뒤집은 그림을 이어 붙이는가. 넓은 화면에서 그림의 끝이 드러나지 않게 한다.</summary>
        public bool Spread;
    }

    public struct StageLamp
    {
        public Vector3 At;
        public Color Color;
        public float Power, Range;
    }

    /// <summary>
    /// 그림으로 짓는 무대 — 도트 그림을 깊이가 다른 판으로 세우고, 바닥만 진짜 면으로 깐다.
    /// 빛 · 그림자 · 비 · 흐림은 엔진이 얹는다. <c>Resources/Stage/Sets/&lt;무대&gt;/</c> 에 그림과 배치(set.txt)를 넣으면
    /// 코드 없이 새 무대가 생긴다. 배치 문법은 set.txt 머리에 있다(본보기: 사당).
    /// </summary>
    public sealed class PaintedSet
    {
        public string Folder;
        public readonly List<PaintedLayer> Layers = new List<PaintedLayer>();
        public readonly List<StageLamp> Lamps = new List<StageLamp>();

        /// <summary>바닥 그림 한 장이 덮는 너비(m).</summary>
        public float FloorTile = 4f;
        public float FloorNear = -12f, FloorFar = 9f, FloorWidth = 44f;

        /// <summary>바닥이 젖은 정도. 0 이면 마른 땅, 1 이면 거울.</summary>
        public float Wet;

        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int EmissionMap = Shader.PropertyToID("_EmissionMap");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        /// <summary>그 이름의 폴더에 배치가 있으면 읽는다. 없으면 null.</summary>
        public static StageSet Load(string stage)
        {
            string folder = "Stage/Sets/" + stage;
            TextAsset text = Resources.Load<TextAsset>(folder + "/set");
            if (text == null) return null;
            var painted = new PaintedSet { Folder = folder };
            var set = new StageSet { Painted = painted, Mood = StageMood.Day() };
            int number = 0;
            foreach (string raw in text.text.Split('\n'))
            {
                number++;
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("//")) continue;
                try { painted.Read(line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries), set); }
                catch (Exception problem) { Debug.LogError("[Stage] " + folder + "/set.txt " + number + "줄: " + line + " — " + problem.Message); }
            }
            return set;
        }

        private void Read(string[] w, StageSet set)
        {
            switch (w[0])
            {
                case "공기":
                    set.Mood = w[1] == "밤" ? StageMood.Night() : w[1] == "노을" ? StageMood.Dusk() : StageMood.Day();
                    if (w.Length > 2) set.Mood.Weather = Weathers[w[2]];
                    break;
                case "카메라": set.Pull = Number(w[1]); break;
                case "노출": set.Mood.Exposure = Number(w[1]); break;
                case "안개": set.Mood.HazeStart = Number(w[1]); set.Mood.HazeEnd = Number(w[2]); set.Mood.Haze = Hex(w[3]); break;
                case "해": set.Mood.SunPower = Number(w[1]); set.Mood.SunAngle = new Vector3(Number(w[2]), Number(w[3]), 0f); if (w.Length > 4) set.Mood.Sun = Hex(w[4]); break;
                case "하늘빛": set.Mood.Sky = Hex(w[1]); set.Mood.Ground = Hex(w[2]); break;
                case "바닥": FloorTile = Number(w[1]); if (w.Length > 3 && w[2] == "젖음") Wet = Number(w[3]); break;
                case "등불":
                    Lamps.Add(new StageLamp { At = Point(w, 1), Power = Number(w[4]), Range = Number(w[5]), Color = w.Length > 6 ? Hex(w[6]) : new Color(1f, 0.70f, 0.36f) });
                    break;
                case "그림":
                    Vector3 at = Point(w, 2);
                    var layer = new PaintedLayer { Picture = w[1], X = at.x, Y = at.y, Z = at.z, Height = Number(w[5]) };
                    for (int i = 6; i < w.Length; i++)
                    {
                        if (w[i] == "밝기") layer.SelfLight = Number(w[++i]);
                        else if (w[i] == "색") layer.Tint = Hex(w[++i]);
                        else if (w[i] == "뒤집기") layer.Flip = true;
                        else if (w[i] == "이어짐") layer.Spread = true;
                        else if (w[i] == "비침없음") layer.Mirrored = false;
                        else throw new FormatException("모르는 말 " + w[i]);
                    }
                    Layers.Add(layer);
                    break;
                default: throw new FormatException("모르는 말 " + w[0]);
            }
        }

        private static readonly Dictionary<string, StageWeather> Weathers = new Dictionary<string, StageWeather>
        {
            { "맑음", StageWeather.Clear }, { "비", StageWeather.Rain }, { "꽃잎", StageWeather.Petals }, { "불티", StageWeather.Embers }, { "반딧불", StageWeather.Fireflies },
        };

        private static float Number(string word) => float.Parse(word, CultureInfo.InvariantCulture);
        private static Vector3 Point(string[] w, int from) => new Vector3(Number(w[from]), Number(w[from + 1]), Number(w[from + 2]));
        private static Color Hex(string word)
        {
            int rgb = int.Parse(word, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        public void Raise(Transform root)
        {
            foreach (PaintedLayer layer in Layers)
            {
                Texture2D picture = Resources.Load<Texture2D>(Folder + "/" + layer.Picture);
                if (picture == null) { Debug.LogWarning("[Stage] 그림이 없다: " + Folder + "/" + layer.Picture); continue; }
                Stand(root, layer, picture, false);
                if (Wet > 0f && layer.Mirrored) Stand(root, layer, picture, true);
            }
            LayFloor(root);
            foreach (StageLamp lamp in Lamps)
            {
                var go = new GameObject("Lamp");
                go.transform.SetParent(root, false);
                go.transform.position = lamp.At;
                var light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = lamp.Color;
                light.intensity = lamp.Power;
                light.range = lamp.Range;
                go.AddComponent<LampFlicker>();
            }
        }

        /// <summary>눈앞을 가리는 그림은 화면 구석에 붙어 다닌다 — 걸을 때 사람을 덮거나 잘린 끝이 지나가지 않게.</summary>
        public void KeepNear(float eyeX)
        {
            foreach ((Transform piece, float x) in near) if (piece != null) piece.localPosition = new Vector3(x + eyeX, 0f, piece.localPosition.z);
        }

        private readonly List<(Transform piece, float x)> near = new List<(Transform, float)>();

        private void Stand(Transform root, PaintedLayer layer, Texture2D picture, bool mirror)
        {
            float width = layer.Height * picture.width / picture.height * (layer.Spread ? 1.5f : 0.5f);
            float low = mirror ? -layer.Y : layer.Y, high = mirror ? low - layer.Height : low + layer.Height;
            // 거울 쪽은 위아래를 바꾼 판이다. 법선은 조금 위를 보게 해 위에서 오는 빛도 받는다.
            Vector3 normal = new Vector3(0f, 0.35f, -0.94f);
            var mesh = new Mesh { name = layer.Picture };
            mesh.vertices = new[] { new Vector3(-width, low), new Vector3(-width, high), new Vector3(width, high), new Vector3(width, low) };
            float left = layer.Flip ? 1f : 0f, right = 1f - left;
            if (layer.Spread) { picture.wrapModeU = TextureWrapMode.Mirror; left = -1f; right = 2f; }
            mesh.uv = new[] { new Vector2(left, 0), new Vector2(left, 1), new Vector2(right, 1), new Vector2(right, 0) };
            mesh.normals = new[] { normal, normal, normal, normal };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();

            var material = new Material(Resources.Load<Material>("Stage/Dot"));
            material.SetTexture(BaseMap, picture);
            material.SetTexture(EmissionMap, picture);
            Color lit = layer.Tint * (1f - Mathf.Clamp01(layer.SelfLight));
            lit.a = 1f;                                   // 함께 줄면 알파 자르기에 걸려 그림이 통째로 사라진다
            material.SetColor(BaseColor, lit);
            material.SetVector(EmissionColor, layer.Tint * layer.SelfLight);
            GameObject go = Piece(root, (mirror ? "Mirror " : "") + layer.Picture, mesh, material);
            go.transform.localPosition = new Vector3(layer.X, 0f, layer.Z);
            if (layer.Z < -3f) near.Add((go.transform, layer.X));
            if (mirror) go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void LayFloor(Transform root)
        {
            Texture2D picture = Resources.Load<Texture2D>(Folder + "/floor");
            if (picture == null) return;
            float w = FloorWidth * 0.5f;
            var mesh = new Mesh { name = "floor" };
            mesh.vertices = new[] { new Vector3(-w, 0, FloorNear), new Vector3(-w, 0, FloorFar), new Vector3(w, 0, FloorFar), new Vector3(w, 0, FloorNear) };
            mesh.uv = new[] { new Vector2(-w, FloorNear) / FloorTile, new Vector2(-w, FloorFar) / FloorTile, new Vector2(w, FloorFar) / FloorTile, new Vector2(w, FloorNear) / FloorTile };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();

            var material = new Material(Resources.Load<Material>(Wet > 0f ? "Stage/WetFloor" : "Stage/Ground"));
            material.SetTexture(BaseMap, picture);
            material.SetColor(BaseColor, new Color(1f, 1f, 1f, 1f - Wet * 0.45f));   // 젖은 만큼 비쳐서 아래의 거울상이 드러난다
            Piece(root, "Floor", mesh, material);
        }

        private static GameObject Piece(Transform root, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }
    }
}
