using System.Collections;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>입체 무대에 선 도트 인물 하나. 동작·이동·번쩍임만 안다.</summary>
    public sealed class DotActor : MonoBehaviour
    {
        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        /// <summary>빛이 약한 무대에서도 인물이 읽히도록 스스로 내는 밝기.</summary>
        private const float SelfLight = 0.42f;
        private const float GuardSeconds = 1.3f;

        private static Mesh quad;

        private MeshRenderer body, mirror;
        private MaterialPropertyBlock block;
        private bool facingRight = true;
        private float flash;
        private Color flashColor = Color.white;
        private float dim = 1f;
        private float clock;
        private DotMotion motion;
        private float motionLength;
        private bool playing;

        public string Look { get; private set; }

        /// <summary>젖은 바닥에 비친 모습도 그린다.</summary>
        public bool Mirrored
        {
            set
            {
                if (value == (mirror != null)) return;
                if (!value) { Destroy(mirror.gameObject); mirror = null; return; }
                mirror = Instantiate(body, transform);
                mirror.name = "Mirror";
                mirror.sharedMaterial = body.sharedMaterial;
                mirror.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>쉬는 동작. 싸울 때는 겨눔, 이야기할 때는 서기.</summary>
        public DotMotion Rest { get; set; } = DotMotion.Guard;

        /// <summary>돌아갈 자리.</summary>
        public Vector3 Home { get; set; }

        /// <summary>몸 한가운데(이펙트·글자를 띄울 자리).</summary>
        public Vector3 Chest => transform.position + Vector3.up * 0.95f * transform.localScale.y;
        public Vector3 OverHead => transform.position + Vector3.up * 1.95f * transform.localScale.y;

        public static DotActor Create(Transform parent, string look, Vector3 at, bool facingRight, float scale = 1f)
        {
            var go = new GameObject("Dot " + look);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.transform.localScale = Vector3.one * scale;

            var actor = go.AddComponent<DotActor>();
            actor.Look = look;
            actor.Home = at;
            actor.facingRight = facingRight;
            actor.clock = Random.value * GuardSeconds;

            var bodyGo = new GameObject("Body", typeof(MeshFilter), typeof(MeshRenderer));
            bodyGo.transform.SetParent(go.transform, false);
            bodyGo.GetComponent<MeshFilter>().sharedMesh = Quad();
            actor.body = bodyGo.GetComponent<MeshRenderer>();
            var material = new Material(Resources.Load<Material>("Stage/Dot"));
            Texture2D sheet = DotSheet.Load(look);
            material.SetTexture("_BaseMap", sheet);
            material.SetTexture("_EmissionMap", sheet);
            actor.body.material = material;
            actor.block = new MaterialPropertyBlock();
            actor.Draw();
            return actor;
        }

        private static Mesh Quad()
        {
            if (quad != null) return quad;
            float w = DotSheet.CellWidth / DotSheet.PixelsPerMeter * 0.5f;
            float low = -DotSheet.FootMargin / DotSheet.PixelsPerMeter;
            float high = low + DotSheet.CellHeight / DotSheet.PixelsPerMeter;
            quad = new Mesh { name = "DotQuad" };
            quad.vertices = new[] { new Vector3(-w, low), new Vector3(-w, high), new Vector3(w, high), new Vector3(w, low) };
            quad.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            // 위쪽을 조금 섞은 법선 — 판때기가 아니라 둥근 몸처럼 해를 받는다.
            Vector3 n = new Vector3(0, 0.6f, -0.8f);
            quad.normals = new[] { n, n, n, n };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            return quad;
        }

        public void Face(bool right) => facingRight = right;

        // ─────────────── 동작 ───────────────

        public void Play(DotMotion wanted, float seconds)
        {
            motion = wanted;
            motionLength = seconds;
            clock = 0f;
            playing = true;
        }

        public void Flash(Color color, float strength = 1f)
        {
            flashColor = color;
            flash = strength;
        }

        public IEnumerator MoveTo(Vector3 to, float seconds, float hop = 0f)
        {
            Vector3 from = transform.position;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float p = Mathf.SmoothStep(0f, 1f, t / seconds);
                transform.position = Vector3.Lerp(from, to, p) + Vector3.up * (Mathf.Sin(p * Mathf.PI) * hop);
                yield return null;
            }
            transform.position = to;
        }

        /// <summary>몸이 뒤로 밀렸다 돌아온다.</summary>
        public IEnumerator Recoil(float distance)
        {
            Vector3 back = Home + (facingRight ? Vector3.left : Vector3.right) * distance;
            yield return MoveTo(back, 0.07f);
            yield return MoveTo(Home, 0.22f);
        }

        /// <summary>쓰러진다. 도트를 눕히고 어둡게 한다.</summary>
        public IEnumerator Fall()
        {
            Play(DotMotion.Hurt, 0.5f);
            float side = facingRight ? 1f : -1f;
            for (float t = 0f; t < 0.55f; t += Time.deltaTime)
            {
                float p = t / 0.55f;
                body.transform.localRotation = Quaternion.Euler(0f, 0f, side * 84f * p * p);
                dim = Mathf.Lerp(1f, 0.45f, p);
                yield return null;
            }
            body.transform.localRotation = Quaternion.Euler(0f, 0f, side * 84f);
            enabled = false;
            Draw();
        }

        private void Update()
        {
            clock += Time.deltaTime;
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 4f);
            if (playing && clock >= motionLength) { playing = false; clock = 0f; }
            Draw();
        }

        private void Draw()
        {
            DotMotion shown = playing ? motion : Rest;
            int frames = DotSheet.FramesOf(shown);
            float seconds = playing ? motionLength : shown == DotMotion.Stand ? GuardSeconds * 1.6f : GuardSeconds;
            int frame = playing
                ? Mathf.Min(frames - 1, (int)(clock / Mathf.Max(0.01f, seconds) * frames))
                : (int)(clock / seconds * frames) % frames;

            Rect uv = DotSheet.CellUv(shown, frame);
            block.SetVector(BaseMapSt, facingRight
                ? new Vector4(uv.width, uv.height, uv.x, uv.y)
                : new Vector4(-uv.width, uv.height, uv.x + uv.width, uv.y));
            block.SetColor(BaseColor, new Color(dim, dim, dim, 1f));
            block.SetColor(EmissionColor, Color.white * (SelfLight * dim) + flashColor * (flash * 2.4f));
            body.SetPropertyBlock(block);
            if (mirror == null) return;
            mirror.SetPropertyBlock(block);
            Transform under = mirror.transform;
            under.localScale = new Vector3(1f, -1f, 1f);
            under.localPosition = new Vector3(0f, -2f * transform.position.y / transform.localScale.y, 0f);   // 뛰어오르면 비친 몸은 내려간다
            under.localRotation = Quaternion.Inverse(body.transform.localRotation);
        }
    }
}
