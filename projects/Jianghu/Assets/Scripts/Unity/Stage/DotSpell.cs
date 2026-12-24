using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 도트 이펙트 한 번. 그림은 <c>Resources/Stage/Fx/&lt;이름&gt;.png</c> — 가로 4칸 × 세로 2줄, 왼쪽 위부터 여덟 장이다.
    /// 칸의 정가운데가 맞는 사람의 가슴이고, 왼쪽에서 오른쪽으로 들어가는 그림이다.
    /// </summary>
    public sealed class DotSpell : MonoBehaviour
    {
        private const int Columns = 4, Rows = 2, Frames = Columns * Rows;

        /// <summary>닿는 그림(셋째 장)이 나오는 때. 앞의 두 장은 짧고, 흩어지는 장은 길다.</summary>
        private static readonly float[] Starts = { 0f, 0.07f, 0.14f, 0.28f, 0.42f, 0.56f, 0.70f, 0.85f };
        private const int HitFrame = 2;

        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static Mesh quad;

        private MeshRenderer body;
        private MaterialPropertyBlock block;
        private Color tint;
        private float seconds, clock;
        private bool right, loop, shining;
        private Vector3 at;
        private float near;
        private Quaternion lean;
        private bool stood;

        /// <summary>닿는 순간이 전체의 어디인가(0~1).</summary>
        public static float HitAt => Starts[HitFrame];

        /// <param name="chest">맞는 사람의 가슴.</param>
        /// <param name="height">칸 하나의 높이(m).</param>
        /// <param name="tint">1 을 넘으면 그만큼 번진다.</param>
        /// <param name="loop">멈출 때까지 되풀이한다. 시간이 느려진 순간(살초)에도 제 빠르기로 흐른다.</param>
        /// <param name="near">몸보다 이만큼 눈 쪽에 그린다(m). 음수면 몸 뒤다. 자리는 언제나 몸 위의 한 점을 그대로 넘긴다.</param>
        public static DotSpell Cast(string name, Vector3 chest, float height, bool towardRight, Color tint, float seconds, bool loop = false, float near = 0.5f)
        {
            return Cast(name, "Stage/Fx/", "Stage/Spell", chest, height, towardRight, tint, seconds, loop, near);
        }

        /// <summary>
        /// 빛으로만 된 이펙트 한 번. 그림은 <c>Resources/Stage/Light/&lt;이름&gt;.png</c> — 검은 바탕에 그린 여덟 장이고, 뒤의 그림에 빛을 더한다.
        /// 도트 이펙트 위에 얹어 번지는 빛을 맡는다.
        /// </summary>
        public static DotSpell Shine(string name, Vector3 at, float height, bool towardRight, Color tint, float seconds, bool loop = false, float near = 0.6f)
        {
            DotSpell made = Cast(name, "Stage/Light/", "Stage/Shine", at, height, towardRight, tint, seconds, loop, near);
            if (made != null) made.shining = true;
            return made;
        }

        private static DotSpell Cast(string name, string folder, string material, Vector3 chest, float height, bool towardRight, Color tint, float seconds, bool loop, float near)
        {
            Texture2D sheet = Resources.Load<Texture2D>(folder + name);
            if (sheet == null) { Debug.LogWarning("[DotSpell] 없는 이펙트다: " + name); return null; }

            var go = new GameObject("Spell " + name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetPositionAndRotation(WorldStage.Before(chest, near), WorldStage.Around);
            float width = height * (sheet.width / (float)Columns) / (sheet.height / (float)Rows);
            go.transform.localScale = new Vector3(width, height, 1f);
            go.GetComponent<MeshFilter>().sharedMesh = Quad();

            var spell = go.AddComponent<DotSpell>();
            spell.body = go.GetComponent<MeshRenderer>();
            spell.body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            spell.body.receiveShadows = false;
            spell.body.material = new Material(Resources.Load<Material>(material));
            spell.body.material.SetTexture("_BaseMap", sheet);
            spell.block = new MaterialPropertyBlock();
            spell.tint = tint;
            spell.seconds = seconds;
            spell.right = towardRight;
            spell.loop = loop;
            spell.at = chest;
            spell.near = near;
            spell.Draw();
            return spell;
        }

        /// <summary>따라다니는 이펙트의 자리를 옮긴다.</summary>
        public void Move(Vector3 to)
        {
            at = to;
        }

        private static Mesh Quad()
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "SpellQuad" };
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) };
            quad.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            return quad;
        }

        private void Update()
        {
            clock += loop ? Tick.Step : Time.deltaTime;
            if (clock >= seconds)
            {
                if (!loop) { Destroy(gameObject); return; }
                clock -= seconds;
            }
            Draw();
        }

        private void LateUpdate()
        {
            // 부른 쪽에서 기울여 놓았으면 그 기울기를 지킨 채 카메라를 따라 돈다.
            if (!stood) { stood = true; lean = Quaternion.Inverse(WorldStage.Around) * transform.rotation; }
            transform.SetPositionAndRotation(WorldStage.Before(at, near), WorldStage.Around * lean);
        }

        private void OnDestroy()
        {
            if (body != null) Destroy(body.material);
        }

        private void Draw()
        {
            float p = clock / seconds;
            int frame = loop ? Mathf.Min(Frames - 1, (int)(p * Frames)) : 0;
            if (!loop) while (frame + 1 < Frames && Starts[frame + 1] <= p) frame++;

            float w = 1f / Columns, h = 1f / Rows, x = frame % Columns * w, y = 1f - (frame / Columns + 1) * h;
            block.SetVector(BaseMapSt, right ? new Vector4(w, h, x, y) : new Vector4(-w, h, x + w, y));
            // 빛은 닿는 장에서 가장 세고, 흩어지는 동안 스러진다.
            Color now = shining && !loop ? tint * Mathf.Clamp01((1f - p) * 2.2f) : tint;
            now.a = 1f;                       // 알파 자르기가 이 값을 곱한다
            block.SetVector(BaseColor, now);  // SetColor 는 1 을 넘는 색을 거듭제곱해 누렇게 만든다
            body.SetPropertyBlock(block);
        }
    }
}
