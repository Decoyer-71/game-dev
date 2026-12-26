using System.Collections.Generic;
using System.Globalization;
using Jianghu.Core.Journey;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 걸어 다니는 마을의 겉모습 — 땅 한 장, 그 위에 세운 그림들, 둘레 숲. 무엇이 어디 있는지는 <see cref="Field"/> 가 안다.
    /// 그림은 <c>Resources/Stage/Fields/&lt;이름&gt;.png</c> 하나로 어느 마을에서나 쓴다.
    /// </summary>
    public sealed class FieldStage
    {
        /// <summary>내려다보는 각도(도). 서 있는 그림은 이 각도만큼 눌려 보이므로 그만큼 늘여 세운다.</summary>
        public static float Pitch { get; private set; } = PlainPitch;
        private const float PlainPitch = 31f;

        /// <summary>내려다보는 만큼 눌려 보이는 키를 되살리는 배율.</summary>
        public static float Stretch => 1f / Mathf.Cos(Pitch * Mathf.Deg2Rad);

        /// <summary>그 땅을 내려다보는 각도를 정한다(<c>시야 39</c>). 땅을 펼 때마다 부른다.</summary>
        public static void LookDown(Field field)
        {
            Pitch = PlainPitch;
            foreach (string[] w in field.Looks) if (w[0] == "시야") Pitch = Number(w[1]);
        }

        /// <summary>주인공을 가린 그림이 비치는 정도.</summary>

        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int EmissionMap = Shader.PropertyToID("_EmissionMap");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int OpensForHero = Shader.PropertyToID("_ClearCoatMask");      // 앞을 가리면 주인공 둘레가 뚫린다(JianghuDot.shader)
        private const float SelfLight = 0.24f;

        private readonly List<Rect> soles = new List<Rect>();
        private readonly Dictionary<string, Material> solid = new Dictionary<string, Material>();
        private readonly Field field;
        private Transform root;

        public StageMood Mood { get; } = StageMood.Day();

        public FieldStage(Field field) { this.field = field; }

        public void Raise(Transform root)
        {
            this.root = root;
            Texture2D ground = LayGround(out byte[] water);
            foreach (FieldPiece piece in field.Pieces)
            {
                if (piece.Flat && FieldShape.Load(piece.Picture) == null) Lay(piece);          // 지은 것은 제 깊이를 가지고 눕는다
                else Stand(piece.Picture, (float)piece.At.X, (float)piece.At.Z, (float)piece.Height * (BeforeGate(piece) ? 0.3f : 1f), piece.Flip);
            }
            Kindle();
            ContactShade.Spread(root, soles);
            CloudDrift.Spread(root, field);
            foreach (string[] w in field.Looks)
            {
                if (w[0] == "시야" || Mood.Read(w)) continue;
                if (w[0] == "등불") PaintedSet.Hang(root, PaintedSet.ReadLamp(w));
                else if (w[0] == "둘레") Surround(w[1].Split('|'), Number(w[2]));
                else Debug.LogError("[Stage] 모르는 말 " + w[0]);
            }
            WaterSheet.Spread(root, field, ground, water, Mood.Weather == StageWeather.Rain);
        }

        /// <summary>사람이 사는 집. 해가 지면 문 앞에 불이 켜진다.</summary>
        private static readonly HashSet<string> Homes = new HashSet<string>
        {
            "inn", "smithy", "greenshop", "redshop", "silkshop", "tilehouse", "smalltile", "thatch", "strawhut", "hut", "house", "teahut", "tavern", "restaurant", "warehouse", "watermill",
            "taohouse", "taohall", "mainhall", "dorm", "nunnery", "chiefhouse", "armory", "culthouse", "culthall", "belltower", "shrine", "tent", "fisher", "boat1", "lamp", "red_lamp_post",
        };

        private void Kindle()
        {
            foreach (FieldPiece piece in field.Pieces)
            {
                if (!Homes.Contains(piece.Picture)) continue;
                bool post = piece.Picture == "lamp" || piece.Picture == "red_lamp_post";
                float tall = (float)piece.Height;
                NightLamp.Hang(root, new Vector3((float)piece.At.X, post ? tall * 0.8f : Mathf.Clamp(tall * 0.42f, 1.5f, 2.6f), (float)piece.At.Z - (post ? 0.3f : 1.3f)), post ? 5f : 7f, post ? 6f : 5f + tall * 0.7f);
            }
        }

        /// <summary>눈앞을 덮는 앞줄의 큰 나무인가. 앞쪽 길목 언저리와 좁고 긴 길의 앞줄은 어린 나무로 세운다.</summary>
        private bool BeforeGate(FieldPiece piece)
        {
            if (piece.Height < 3.0) return false;
            if (field.Depth <= 30 && piece.At.Z < 8.0) return true;
            if (piece.At.Z > 5.0) return false;
            foreach (FieldGate gate in field.Gates) if (gate.At.Z < 3.0 && System.Math.Abs(gate.At.X - piece.At.X) < 13.0) return true;
            return false;
        }

        private static float Number(string word) => float.Parse(word, CultureInfo.InvariantCulture);

        // ─────────────── 땅 ───────────────

        private Texture2D LayGround(out byte[] water)
        {
            float left = -GroundPainter.Side, right = field.Width + GroundPainter.Side, near = -GroundPainter.South, far = field.Depth + GroundPainter.North;
            var material = new Material(Resources.Load<Material>("Stage/Ground"));
            Texture2D ground = GroundPainter.Paint(field, WaterSheet.Fine, out water);
            material.SetTexture(BaseMap, ground);
            PaintedSet.Piece(root, "Ground", Flat(left, near, right, far, 0f), material);
            return ground;
        }

        private void Lay(FieldPiece piece)
        {
            Material material = Of(piece.Picture);
            if (material == null) return;
            Texture picture = material.GetTexture(BaseMap);
            float half = (float)piece.Height * picture.width / picture.height * 0.5f, x = (float)piece.At.X, z = (float)piece.At.Z;
            PaintedSet.Piece(root, piece.Picture, Flat(x - half, z, x + half, z + (float)piece.Height * Stretch, 0.02f), material)
                .GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Mesh Flat(float left, float near, float right, float far, float up)
        {
            var mesh = new Mesh { name = "flat" };
            mesh.vertices = new[] { new Vector3(left, up, near), new Vector3(left, up, far), new Vector3(right, up, far), new Vector3(right, up, near) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }

        // ─────────────── 선 것 ───────────────

        private Material Of(string picture)
        {
            if (solid.TryGetValue(picture, out Material material)) return material;
            Texture2D texture = Resources.Load<Texture2D>("Stage/Models/" + picture);       // 블렌더로 지은 건물은 제 물감판을 쓴다
            if (texture == null) texture = Resources.Load<Texture2D>("Stage/Fields/" + picture);
            if (texture == null) Debug.LogWarning("[Stage] 마을 그림이 없다: " + picture);
            else
            {
                material = new Material(Resources.Load<Material>("Stage/Dot"));
                material.SetTexture(BaseMap, texture);
                material.SetTexture(EmissionMap, texture);
                material.SetColor(BaseColor, new Color(1f - SelfLight, 1f - SelfLight, 1f - SelfLight, 1f));
                material.SetVector(EmissionColor, Color.white * SelfLight);
                material.SetFloat(OpensForHero, 1f);
            }
            return solid[picture] = material;
        }

        /// <summary>그 그림으로 세운 것 가운데 가장 가까운 것. 멀면 null.</summary>
        public Transform Nearest(string picture, Vector3 at, float within)
        {
            Transform best = null;
            foreach (Transform each in root)
            {
                if (each.name != picture) continue;
                float far = Vector3.Distance(each.position, at);
                if (far < within) { within = far; best = each; }
            }
            return best;
        }

        /// <summary>그림 한 장을 세운다. 없는 그림이면 null.</summary>
        public GameObject Stand(string picture, float x, float z, float height, bool flip = false)
        {
            Material material = Of(picture);
            if (material == null) return null;
            Texture texture = material.GetTexture(BaseMap);
            Mesh shape = FieldShape.Load(picture);
            float half = height * (shape != null ? shape.bounds.extents.x : texture.width / (float)texture.height * 0.5f);
            GameObject go = PaintedSet.Piece(root, picture, shape != null ? shape : Upright(new[] { new Vector3(0f, 0f, 0f) }, half, height * Stretch, new[] { flip }), material);
            go.transform.localPosition = new Vector3(x, 0f, z);
            if (shape != null) go.transform.localScale = FieldShape.Scale(height, flip);
            Blaze.Kindle(go.transform, picture, true);
            float deep = shape == null ? 0f : shape.bounds.size.z * height;
            if (field.GroundAt((int)x, (int)z) != "물") soles.Add(new Rect(x - half - 0.25f, z - 0.35f, half * 2f + 0.5f, deep + 0.6f));
            return go;
        }

        private static Mesh Upright(IReadOnlyList<Vector3> feet, float half, float tall, IReadOnlyList<bool> flips)
        {
            int n = feet.Count;
            Vector3[] vertices = new Vector3[n * 4], normals = new Vector3[n * 4];
            var uv = new Vector2[n * 4];
            var triangles = new int[n * 6];
            var normal = new Vector3(0f, 0.5f, -0.87f);
            for (int i = 0; i < n; i++)
            {
                int v = i * 4, t = i * 6;
                float left = flips[i] ? 1f : 0f, right = 1f - left;
                vertices[v] = feet[i] + new Vector3(-half, 0f); vertices[v + 1] = feet[i] + new Vector3(-half, tall);
                vertices[v + 2] = feet[i] + new Vector3(half, tall); vertices[v + 3] = feet[i] + new Vector3(half, 0f);
                uv[v] = new Vector2(left, 0); uv[v + 1] = new Vector2(left, 1); uv[v + 2] = new Vector2(right, 1); uv[v + 3] = new Vector2(right, 0);
                for (int k = 0; k < 4; k++) normals[v + k] = normal;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2; triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = "upright", vertices = vertices, normals = normals, uv = uv, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>지도 밖을 나무로 채운다. 갈 수 없는 곳이라 그림마다 한 덩어리로 묶는다.</summary>
        private void Surround(string[] pictures, float height)
        {
            var dice = new System.Random(field.Width * 31 + field.Depth);
            var feet = new List<Vector3>[pictures.Length];
            var flips = new List<bool>[pictures.Length];
            for (int i = 0; i < pictures.Length; i++) { feet[i] = new List<Vector3>(); flips[i] = new List<bool>(); }
            const float gap = 2.1f;
            for (float z = -3f; z < field.Depth + GroundPainter.North; z += gap * 0.8f)
                for (float x = -GroundPainter.Side; x < field.Width + GroundPainter.Side; x += gap)
                {
                    var at = new Vector3(x + (float)dice.NextDouble() * 1.4f, 0f, z + (float)dice.NextDouble() * 1.2f);
                    if (at.x > -0.8f && at.x < field.Width + 0.8f && at.z < field.Depth + 0.6f) continue;
                    string under = field.GroundAt((int)at.x, (int)at.z);
                    if (under == "물" || under == "흙" || under == "포석" || under.EndsWith("돌길") || under == "대로" || under == "선창돌" || under == "널" || under == "흰돌" || (under == "구름" && dice.Next(6) != 0)) continue;
                    int which = dice.Next(pictures.Length);
                    feet[which].Add(at);
                    flips[which].Add(dice.Next(2) == 0);
                }
            for (int i = 0; i < pictures.Length; i++)
            {
                Material material = Of(pictures[i]);
                if (material == null || feet[i].Count == 0) continue;
                Texture texture = material.GetTexture(BaseMap);
                Mesh shape = FieldShape.Load(pictures[i]);
                PaintedSet.Piece(root, "Rim " + pictures[i], shape != null ? FieldShape.Many(shape, feet[i], flips[i], height)
                    : Upright(feet[i], height * texture.width / texture.height * 0.5f, height * Stretch, flips[i]), material);
            }
        }
    }
}
