using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 마을의 짐승. 쉬는 몸짓과 걸음을 여섯 장씩 넘기고, 날개가 있으면 가끔 날아서 옮겨 앉는다.
    /// 그림은 <c>Resources/Dots/Beasts</c> 의 세 줄짜리 시트다(위에서부터 쉬기 · 걷기 · 날기. 정사각 칸, 서 있는 몸이 칸의 절반).
    /// </summary>
    internal sealed class Critter : MonoBehaviour
    {
        private const int Frames = 6, Rows = 3;
        private const float RestFrame = 0.17f, FootShare = 1f / 8f, SelfLight = 0.38f;
        private enum Doing { Rest = 0, Walk = 1, Fly = 2 }

        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private Vector3 home, from, to;
        private float roams, clock, seconds, pace;
        private bool right = true, winged;
        private Doing doing;
        private Mesh mesh;
        private MeshRenderer body;
        private Transform shade;
        private MaterialPropertyBlock block;
        private System.Func<Vector3, bool> open;       // 갈 수 있는 자리인가

        /// <summary>그 이름의 짐승 그림이 있는가.</summary>
        public static bool Knows(string kind) => Resources.Load<Texture2D>("Dots/Beasts/" + kind) != null;

        public static Critter Release(Transform parent, string kind, Vector3 at, float height, float roams, System.Func<Vector3, bool> open)
        {
            var go = new GameObject("Beast " + kind);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var critter = go.AddComponent<Critter>();
            critter.home = critter.from = critter.to = at;
            critter.roams = roams;
            critter.open = open;
            critter.winged = kind == "crow";
            critter.pace = 0.7f + height * 0.45f;                       // 큰 짐승은 보폭이 넓다
            critter.seconds = Random.Range(0.6f, 3f);

            var sheet = Resources.Load<Texture2D>("Dots/Beasts/" + kind);
            var material = new Material(Resources.Load<Material>("Stage/DotBody"));
            material.SetTexture("_BaseMap", sheet);
            material.SetTexture("_EmissionMap", sheet);
            material.SetTexture("_BumpMap", DotSheet.Relief("Beasts/" + kind));
            critter.mesh = Card(height * 2f);
            GameObject card = PaintedSet.Piece(go.transform, "Body", critter.mesh, material);
            card.transform.localScale = new Vector3(1f, FieldStage.Stretch, 1f);
            critter.body = card.GetComponent<MeshRenderer>();
            critter.shade = ContactShade.Under(go.transform, height * 1.1f, height * 0.5f);
            critter.block = new MaterialPropertyBlock();
            critter.Show(0);
            return critter;
        }

        private static Mesh Card(float side)
        {
            float half = side / 2f, low = -side * FootShare;
            var normal = new Vector3(0f, 0.38f, -0.92f);
            var made = new Mesh
            {
                name = "beast",
                vertices = new[] { new Vector3(-half, low), new Vector3(-half, low + side), new Vector3(half, low + side), new Vector3(half, low) },
                uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
                normals = new[] { normal, normal, normal, normal },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            made.RecalculateBounds();
            return made;
        }

        /// <summary>그쪽을 본다. 그림은 오른쪽을 보고 그려져 있다.</summary>
        public void Face(bool toRight) => right = toRight;

        private void OnDestroy()
        {
            Destroy(mesh);
            Destroy(body.sharedMaterial);
        }

        private void Update()
        {
            clock += Time.deltaTime;
            float p = Mathf.Clamp01(clock / seconds);
            if (doing == Doing.Rest)
            {
                int frame = (int)(clock / RestFrame);
                Show(frame < Frames ? frame : 0);                     // 한 번 몸짓하고 가만히 있는다
            }
            else
            {
                Vector3 at = Vector3.Lerp(from, to, doing == Doing.Fly ? Mathf.SmoothStep(0f, 1f, p) : p);
                if (doing == Doing.Fly) at.y = Mathf.Sin(p * Mathf.PI) * 1.5f;
                transform.localPosition = at;
                shade.localPosition = new Vector3(0f, 0.012f - at.y, 0.03f);
                Show((int)(clock / (doing == Doing.Fly ? 0.07f : 0.115f)) % Frames);
            }
            if (p >= 1f) Next();
        }

        private void Next()
        {
            clock = 0f;
            from = to;
            bool rested = doing == Doing.Rest;
            doing = Doing.Rest;
            seconds = Random.Range(1.4f, 3.4f);
            if (!rested || roams <= 0f || Random.value < 0.35f) return;
            bool fly = winged && Random.value < 0.5f;
            Vector2 turn = Random.insideUnitCircle * roams;
            Vector3 next = home + new Vector3(turn.x, 0f, turn.y);
            float far = (next - from).magnitude;
            if (far < 0.4f || !open(next) || (!fly && !open(Vector3.Lerp(from, next, 0.5f)))) return;
            to = next;
            Face(to.x > from.x);
            doing = fly ? Doing.Fly : Doing.Walk;
            seconds = fly ? 0.7f + far * 0.25f : far / pace;
        }

        private void Show(int frame)
        {
            float u = frame / (float)Frames, wide = 1f / Frames, v = (Rows - 1 - (int)doing) / (float)Rows;
            block.SetVector(BaseMapSt, right ? new Vector4(wide, 1f / Rows, u, v) : new Vector4(-wide, 1f / Rows, u + wide, v));
            block.SetColor(EmissionColor, Color.white * SelfLight);
            body.SetPropertyBlock(block);
            Vector4 along = right ? new Vector4(1f, 0f, 0f, -1f) : new Vector4(-1f, 0f, 0f, 1f);
            mesh.tangents = new[] { along, along, along, along };
        }
    }
}
