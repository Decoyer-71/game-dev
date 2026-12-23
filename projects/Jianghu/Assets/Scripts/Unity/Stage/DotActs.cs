using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>절초의 몸짓. 값이 곧 <c>Dots/Acts</c> 시트의 줄 번호다(위에서부터). 줄마다 네 장이다.</summary>
    public enum DotAct { Rise = 0, Air = 1, Dive = 2, Dash = 3, Spin = 4, Land = 5, Gather = 6, Final = 7 }

    /// <summary>
    /// 절초 몸짓 시트의 규격 — 굽는 쪽은 <c>AgentScripts/dots/pack_dots.py acts</c>, 그리는 쪽은 <see cref="DotActor"/>.
    /// 검을 든 주인공 셋만 가진다. 없는 사람과 다른 병기는 가까운 싸움 동작으로 대신한다.
    /// </summary>
    internal static class DotActs
    {
        public const int Rows = 8, Columns = 4;

        /// <summary>네 장이 저마다 언제 시작하는가(동작 길이에 견준 몫). 당김은 짧게 머물고, 벤 뒤의 자세가 오래 남는다.</summary>
        private static readonly float[][] Starts =
        {
            new[] { 0f, 0.14f, 0.34f, 0.72f },      // 올려베기
            new[] { 0f, 0.18f, 0.46f, 0.80f },      // 공중 가로베기
            new[] { 0f, 0.26f, 0.50f, 0.84f },      // 내려찍기
            new[] { 0f, 0.12f, 0.42f, 0.84f },      // 스쳐베기
            new[] { 0f, 0.16f, 0.42f, 0.72f },      // 돌려베기
            new[] { 0f, 0.36f, 0.54f, 0.84f },      // 착지
            new[] { 0f, 0.26f, 0.52f, 0.80f },      // 기 모으기
            new[] { 0f, 0.22f, 0.34f, 0.46f },      // 마지막 한 칼
        };

        private static readonly DotMotion[] Nearest =
            { DotMotion.Slash, DotMotion.Thrust, DotMotion.Slash, DotMotion.Thrust, DotMotion.Slash, DotMotion.Leap, DotMotion.Stand, DotMotion.Slash };

        public static Texture2D Load(string sheet) => Resources.Load<Texture2D>("Dots/Acts/" + sheet);

        public static DotMotion Instead(DotAct act) => Nearest[(int)act];

        public static int FrameAt(DotAct act, float share)
        {
            float[] starts = Starts[(int)act];
            int frame = 0;
            while (frame + 1 < starts.Length && share >= starts[frame + 1]) frame++;
            return frame;
        }

        public static Rect Uv(DotAct act, int frame) => new Rect(frame / (float)Columns, (Rows - 1 - (int)act) / (float)Rows, 1f / Columns, 1f / Rows);
    }

    /// <summary>빠르게 지나간 자리에 남는 몸의 빛. 도트 그대로 어두워지다 사라진다.</summary>
    internal sealed class DotGhost : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor"), EmissionMap = Shader.PropertyToID("_EmissionMap");

        private MeshRenderer body;
        private Mesh mesh;
        private MaterialPropertyBlock block;
        private Color tint;
        private float seconds, clock;

        public static void Leave(MeshRenderer of, Mesh shape, MaterialPropertyBlock look, Color tint, float seconds)
        {
            var go = new GameObject("Ghost", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetPositionAndRotation(of.transform.position + Vector3.forward * 0.03f, of.transform.rotation);
            go.transform.localScale = of.transform.lossyScale;
            var ghost = go.AddComponent<DotGhost>();
            go.GetComponent<MeshFilter>().sharedMesh = ghost.mesh = Instantiate(shape);
            ghost.body = go.GetComponent<MeshRenderer>();
            ghost.body.sharedMaterial = of.sharedMaterial;
            ghost.body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ghost.block = new MaterialPropertyBlock();
            of.GetPropertyBlock(ghost.block);
            ghost.block.SetTexture(EmissionMap, Texture2D.whiteTexture);      // 옷 빛깔과 상관없이 몸 모양 그대로 한 빛으로 남는다
            ghost.tint = tint;
            ghost.seconds = seconds;
            ghost.Update();
        }

        private void Update()
        {
            clock += Time.deltaTime;
            if (clock >= seconds) { Destroy(gameObject); return; }
            block.SetColor(BaseColor, Color.black);
            block.SetVector(EmissionColor, tint * (0.12f + 0.75f * (1f - clock / seconds)));
            body.SetPropertyBlock(block);
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}
