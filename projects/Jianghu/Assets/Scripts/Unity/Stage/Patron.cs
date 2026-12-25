using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 객잔의 이름 없는 손님과 점소이. 이야기 뒤편에서 먹고 마시고 오간다. 어둡게 물들여 윤곽만 남기므로 앞에 선 사람을 가리지 않는다.
    /// 그림은 <c>Dots/Patrons/seated</c>(한 줄에 한 사람 네 칸)와 <c>waiter</c>(첫 줄 쟁반을 듦, 둘째 줄 빈손, 여섯 칸)이다.
    /// </summary>
    internal sealed class Patron : MonoBehaviour
    {
        private const float Wide = DotSheet.CellWidth / DotSheet.PixelsPerMeter, Tall = DotSheet.CellHeight / DotSheet.PixelsPerMeter, Foot = DotSheet.FootMargin / DotSheet.PixelsPerMeter;
        private const float StepSeconds = 0.13f, Speed = 1.25f;
        private const int Steps = 6, Bites = 4;

        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        private MeshRenderer body;
        private MaterialPropertyBlock block;
        private int columns, rows, row, frame;
        private bool right;
        private float clock, until;
        private float from, to;           // 점소이가 오가는 두 끝. 같으면 앉은 손님이다

        /// <summary>걸상에 앉은 손님.</summary>
        public static Patron Sit(Transform root, int who, Vector3 at, bool facingRight, Color shade)
        {
            Patron made = Make(root, "seated", Bites, at, shade);
            if (made == null) return null;
            made.row = Mathf.Clamp(who, 0, made.rows - 1);
            made.right = facingRight;
            made.until = Random.Range(0.2f, 2f);          // 다 같이 한 박자로 먹지 않게
            made.Show();
            GameObject stool = PaintedSet.Model(root, "stool_red", 0.65f, false);
            if (stool != null) stool.transform.position = at + new Vector3(facingRight ? -0.08f : 0.08f, 0f, 0.05f);
            return made;
        }

        /// <summary>쟁반을 들고 건너갔다가 빈손으로 돌아온다.</summary>
        public static Patron Serve(Transform root, float left, float right, float depth, Color shade)
        {
            Patron made = Make(root, "waiter", Steps, new Vector3(left, 0f, depth), shade);
            if (made == null) return null;
            made.from = left;
            made.to = right;
            made.right = true;
            made.Show();
            return made;
        }

        private static Patron Make(Transform root, string sheet, int columns, Vector3 at, Color shade)
        {
            var picture = Resources.Load<Texture2D>("Dots/Patrons/" + sheet);
            if (picture == null) { Debug.LogWarning("[Stage] 손님 그림이 없다: " + sheet); return null; }
            var material = new Material(Resources.Load<Material>("Stage/DotBody"));
            material.SetTexture("_BaseMap", picture);
            material.SetTexture("_EmissionMap", picture);
            material.SetTexture("_BumpMap", null);
            material.SetColor("_BaseColor", shade);
            material.SetColor("_EmissionColor", shade * 0.22f);
            GameObject go = PaintedSet.Piece(root, "Patron", Card(), material);
            go.transform.localPosition = at;
            var made = go.AddComponent<Patron>();
            made.body = go.GetComponent<MeshRenderer>();
            made.block = new MaterialPropertyBlock();
            made.columns = columns;
            made.rows = Mathf.Max(1, Mathf.RoundToInt(picture.height / (picture.width / (float)columns * Tall / Wide)));
            ContactShade.Under(go.transform, 0.9f, 0.4f);
            return made;
        }

        private static Mesh Card()
        {
            const float half = Wide / 2f;
            var normal = new Vector3(0f, 0.38f, -0.92f);
            var made = new Mesh
            {
                name = "patron",
                vertices = new[] { new Vector3(-half, -Foot), new Vector3(-half, Tall - Foot), new Vector3(half, Tall - Foot), new Vector3(half, -Foot) },
                uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
                normals = new[] { normal, normal, normal, normal },
                tangents = new[] { new Vector4(1f, 0f, 0f, -1f), new Vector4(1f, 0f, 0f, -1f), new Vector4(1f, 0f, 0f, -1f), new Vector4(1f, 0f, 0f, -1f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            made.RecalculateBounds();
            return made;
        }

        private void OnDestroy()
        {
            Destroy(GetComponent<MeshFilter>().sharedMesh);
            Destroy(body.sharedMaterial);
        }

        private void Update()
        {
            clock += Time.deltaTime;
            if (from != to) { Walk(); return; }
            if (clock < until) return;
            clock = 0f;
            frame = (frame + 1) % Bites;
            until = frame == Bites - 1 ? Random.Range(1.2f, 3.2f) : Random.Range(0.4f, 0.9f);          // 한 입 먹고 나면 잠깐 쉰다
            Show();
        }

        private void Walk()
        {
            if (clock < until) return;
            float x = Mathf.MoveTowards(transform.localPosition.x, right ? to : from, Speed * Time.deltaTime);
            transform.localPosition = new Vector3(x, 0f, transform.localPosition.z);
            frame = (int)(clock / StepSeconds) % Steps;
            if (Mathf.Approximately(x, right ? to : from))
            {
                right = !right;
                row = right ? 0 : 1;
                until = clock + Random.Range(1.5f, 4f);          // 주방과 상 앞에서 한숨 돌린다
            }
            Show();
        }

        private void Show()
        {
            float u = frame / (float)columns, wide = 1f / columns, v = (rows - 1 - row) / (float)rows;
            block.SetVector(BaseMapSt, right ? new Vector4(wide, 1f / rows, u, v) : new Vector4(-wide, 1f / rows, u + wide, v));
            body.SetPropertyBlock(block);
        }
    }
}
