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
        /// <summary>배경 그림 속 높은 자리에 앉은 사람의 발이 놓이는 곳. 배치의 <c>옥좌 가로 높이 깊이</c>. 없으면 null.</summary>
        public Vector3? Throne { get; private set; }

        public readonly List<PaintedLayer> Layers = new List<PaintedLayer>();
        public readonly List<StageLamp> Lamps = new List<StageLamp>();

        /// <summary>이야기 뒤편의 손님들(배치의 <c>손님</c> · <c>점소이</c>). 싸움이 나면 자리를 피한다.</summary>
        private readonly List<System.Func<Transform, Patron>> guests = new List<System.Func<Transform, Patron>>();
        private readonly List<Patron> seated = new List<Patron>();

        /// <summary>손님을 물들이는 빛깔. 윤곽만 남도록 어둡다.</summary>
        private Color crowd = StageMood.Hex("4A3338");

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
            if (set.Mood.Read(w)) return;
            switch (w[0])
            {
                case "카메라": set.Pull = Number(w[1]); break;
                case "바닥": FloorTile = Number(w[1]); if (w.Length > 3 && w[2] == "젖음") Wet = Number(w[3]); break;
                case "손님빛": crowd = StageMood.Hex(w[1]); break;
                case "손님":           // 손님 <줄> 가로 높이 깊이 [뒤집기]
                    int who = int.Parse(w[1], CultureInfo.InvariantCulture) - 1;
                    Vector3 seat = Point(w, 2);
                    bool west = w.Length > 5 && w[5] == "뒤집기";
                    guests.Add(root => Patron.Sit(root, who, seat, !west, crowd));
                    break;
                case "점소이":         // 점소이 왼끝 오른끝 깊이
                    float left = Number(w[1]), right = Number(w[2]), depth = Number(w[3]);
                    guests.Add(root => Patron.Serve(root, left, right, depth, crowd));
                    break;
                case "옥좌": Throne = Point(w, 1); break;
                case "등불": Lamps.Add(ReadLamp(w)); break;
                case "그림":
                    Vector3 at = Point(w, 2);
                    var layer = new PaintedLayer { Picture = w[1], X = at.x, Y = at.y, Z = at.z, Height = Number(w[5]) };
                    for (int i = 6; i < w.Length; i++)
                    {
                        if (w[i] == "밝기") layer.SelfLight = Number(w[++i]);
                        else if (w[i] == "색") layer.Tint = StageMood.Hex(w[++i]);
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

        /// <summary><c>등불 가로 높이 깊이 세기 거리 [색]</c></summary>
        internal static StageLamp ReadLamp(string[] w) => new StageLamp
        {
            At = Point(w, 1), Power = Number(w[4]), Range = Number(w[5]), Color = w.Length > 6 ? StageMood.Hex(w[6]) : new Color(1f, 0.70f, 0.36f),
        };

        private static float Number(string word) => float.Parse(word, CultureInfo.InvariantCulture);
        private static Vector3 Point(string[] w, int from) => new Vector3(Number(w[from]), Number(w[from + 1]), Number(w[from + 2]));

        public void Raise(Transform root)
        {
            foreach (PaintedLayer layer in Layers)
            {
                Texture2D picture = Take(layer.Picture);
                if (picture == null && !Models.ContainsKey(Path(layer.Picture))) { Debug.LogWarning("[Stage] 그림이 없다: " + Folder + "/" + layer.Picture); continue; }
                Stand(root, layer, picture, false);
                if (Wet > 0f && layer.Mirrored) Stand(root, layer, picture, true);
            }
            LayFloor(root);
            foreach (System.Func<Transform, Patron> come in guests) if (come(root) is Patron guest) seated.Add(guest);
            foreach (StageLamp lamp in Lamps) Hang(root, lamp);
            WaterSheet.Behind(root, System.IO.Path.GetFileName(Folder));      // 뒤에 그려진 강도 흐른다
        }

        /// <summary>제 폴더의 그림. 없으면 본디 무대의 것을 쓴다 — '신교_꺼짐' 은 '신교' 의 그림을 빌린다.</summary>
        private Texture2D Take(string picture)
        {
            var own = Resources.Load<Texture2D>(Folder + "/" + picture);
            int cut = Folder.IndexOf('_');
            return own != null || cut < 0 ? own : Resources.Load<Texture2D>(Folder.Substring(0, cut) + "/" + picture);
        }

        internal static void Hang(Transform root, StageLamp lamp)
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

        /// <summary>눈앞을 가리는 그림은 화면 구석에 붙어 다닌다 — 걸을 때 사람을 덮거나 잘린 끝이 지나가지 않게.</summary>
        public void KeepNear(float eyeX)
        {
            foreach ((Transform piece, float x) in near) if (piece != null) piece.localPosition = new Vector3(x + eyeX, 0f, piece.localPosition.z);
        }

        private readonly List<(Transform piece, float x)> near = new List<(Transform, float)>();

        /// <summary>블렌더로 지은 물건 하나. 모델이 없으면 null.</summary>
        public static GameObject Model(Transform root, string name, float tall, bool flip)
        {
            Mesh shape = FieldShape.Load(name);
            var picture = Resources.Load<Texture2D>("Stage/Models/" + name);
            if (shape == null || picture == null) { Debug.LogWarning("[Stage] 모델이 없다: " + name); return null; }
            var material = new Material(Resources.Load<Material>("Stage/Dot"));
            material.SetTexture(BaseMap, picture);
            material.SetTexture(EmissionMap, picture);
            material.SetVector(EmissionColor, Color.white * 0.12f);
            GameObject go = Piece(root, name, shape, material);
            go.transform.localScale = FieldShape.Scale(tall, flip);
            ContactShade.Under(go.transform, shape.bounds.size.x * 1.15f, 0.5f);
            Blaze.Kindle(go.transform, name, true);
            return go;
        }

        /// <summary>입체로 지은 것이 있으면 그것을 세운다. <c>models.txt</c> 가 무대의 그림 이름을 모델 이름으로 잇는다.</summary>
        private bool Solid(Transform root, PaintedLayer layer, bool mirror)
        {
            if (!Models.TryGetValue(Path(layer.Picture), out (string name, float grow) model)) return false;
            Mesh shape = FieldShape.Load(model.name);
            var picture = Resources.Load<Texture2D>("Stage/Models/" + model.name);
            if (shape == null || picture == null) { Debug.LogWarning("[Stage] 모델이 없다: " + model.name + " ← " + Path(layer.Picture)); return false; }
            var material = new Material(Resources.Load<Material>("Stage/Dot"));
            material.SetTexture(BaseMap, picture);
            material.SetTexture(EmissionMap, picture);
            painted.Add((material, layer));
            Paint(material, layer, 0f, false);
            GameObject go = Piece(root, (mirror ? "Mirror " : "") + layer.Picture, shape, material);
            float tall = layer.Height * model.grow;
            go.transform.localPosition = new Vector3(layer.X, mirror ? -layer.Y : layer.Y, layer.Z);
            go.transform.localScale = Vector3.Scale(FieldShape.Scale(tall, layer.Flip), new Vector3(1f, mirror ? -1f : 1f, 1f));
            if (layer.Z < -3f) near.Add((go.transform, layer.X));
            Blaze.Kindle(go.transform, model.name, false);
            if (mirror) go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            else if (layer.Y < 0.1f) ContactShade.Under(go.transform, shape.bounds.size.x * 1.1f, 0.45f);
            return true;
        }

        /// <summary>'신교_꺼짐/fire' 도 '신교/fire' 의 모델을 빌린다.</summary>
        private string Path(string picture)
        {
            string stage = Folder.Substring(Folder.LastIndexOf('/') + 1), own = stage + "/" + picture;
            int cut = stage.IndexOf('_');
            return cut < 0 || Models.ContainsKey(own) ? own : stage.Substring(0, cut) + "/" + picture;
        }

        private static Dictionary<string, (string name, float grow)> models;

        /// <summary><c>무대/그림 = 모델 [키의 배]</c></summary>
        private static Dictionary<string, (string name, float grow)> Models
        {
            get
            {
                if (models != null) return models;
                models = new Dictionary<string, (string, float)>();
                TextAsset list = Resources.Load<TextAsset>("Stage/Sets/models");
                if (list == null) return models;
                foreach (string raw in list.text.Split('\n'))
                {
                    string line = raw.Trim();
                    int eq = line.IndexOf('=');
                    if (eq < 0 || line.StartsWith("//")) continue;
                    string[] w = line.Substring(eq + 1).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    models[line.Substring(0, eq).Trim()] = (w[0], w.Length > 1 ? Number(w[1]) : 1f);
                }
                return models;
            }
        }

        private void Stand(Transform root, PaintedLayer layer, Texture2D picture, bool mirror)
        {
            if ((!layer.Spread && Solid(root, layer, mirror)) || picture == null) return;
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
            painted.Add((material, layer));
            Paint(material, layer, 0f, false);
            GameObject go = Piece(root, (mirror ? "Mirror " : "") + layer.Picture, mesh, material);
            go.transform.localPosition = new Vector3(layer.X, 0f, layer.Z);
            if (layer.Z < -3f) near.Add((go.transform, layer.X));
            if (mirror) go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private readonly List<(Material body, PaintedLayer layer)> painted = new List<(Material, PaintedLayer)>();
        private Material floor;

        /// <summary>배경을 가라앉힌다(0~1). 멀수록 더 어둡고 푸르게. 이미 어두운 무대는 덜 내린다.</summary>
        public void Shade(float amount, bool night)
        {
            foreach (var piece in painted) Paint(piece.body, piece.layer, amount, night);
            foreach (Patron guest in seated) guest.gameObject.SetActive(amount < 0.5f);
            if (floor != null) floor.SetColor(BaseColor, Dim(new Color(1f, 1f, 1f, 1f - Wet * 0.45f), night ? 0.12f : 0.42f, amount));
        }

        private static void Paint(Material material, PaintedLayer layer, float amount, bool night)
        {
            float deep = layer.Z > 9f ? 0.68f : layer.Z < -3f ? 0.3f : 0.5f;
            Color tint = Dim(layer.Tint, night ? deep * 0.4f : deep, amount), lit = tint * (1f - Mathf.Clamp01(layer.SelfLight));
            lit.a = 1f;                                   // 함께 줄면 알파 자르기에 걸려 그림이 통째로 사라진다
            material.SetColor(BaseColor, lit);
            material.SetVector(EmissionColor, tint * layer.SelfLight);
        }

        private static Color Dim(Color plain, float deep, float amount)
        {
            float left = 1f - deep * amount, cool = 0.16f * amount;
            return new Color(plain.r * left * (1f - cool), plain.g * left * (1f - cool * 0.35f), plain.b * left * (1f + cool), plain.a);
        }

        private void LayFloor(Transform root)
        {
            Texture2D picture = Take("floor");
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
            floor = material;
            Piece(root, "Floor", mesh, material);
        }

        internal static GameObject Piece(Transform root, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }
    }
}
