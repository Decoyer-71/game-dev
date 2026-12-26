using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>시트에 없는 몸짓. 앞의 여덟은 값이 곧 <c>Dots/Acts</c>(절초)의 줄 번호고, 막기와 회피는 <c>Dots/Defend</c> 의 두 줄, 아래와 위로 베기는 <c>Dots/Strike</c> 의 두 줄이다. 줄마다 네 장이고, 사이 장을 그려 넣은 사람은 여덟 장이다(<c>pack_swing.py</c>).</summary>
    public enum DotAct { Rise = 0, Air = 1, Dive = 2, Dash = 3, Spin = 4, Land = 5, Gather = 6, Final = 7, Block = 8, Evade = 9, StrikeFront = 10, StrikeBack = 11 }

    /// <summary>
    /// 절초 몸짓 시트의 규격 — 굽는 쪽은 <c>AgentScripts/dots/pack_dots.py acts</c>, 그리는 쪽은 <see cref="DotActor"/>.
    /// 검을 든 주인공 셋만 가진다. 없는 사람과 다른 병기는 가까운 싸움 동작으로 대신한다.
    /// </summary>
    internal static class DotActs
    {
        private const int Rows = 8, DefendRows = 2, Keys = 4;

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
            new[] { 0f, 0.14f, 0.36f, 0.78f },      // 막기 — 받는 순간은 셋째 장이다
            new[] { 0f, 0.12f, 0.42f, 0.74f },      // 회피
            new[] { 0f, 0.16f, 0.36f, 0.76f },      // 아래로 베기(가슴을 보인다)
            new[] { 0f, 0.16f, 0.36f, 0.76f },      // 위로 베기(등을 보인다)
        };

        private static readonly DotMotion[] Nearest =
            { DotMotion.Slash, DotMotion.Thrust, DotMotion.Slash, DotMotion.Thrust, DotMotion.Slash, DotMotion.Leap, DotMotion.Stand, DotMotion.Slash, DotMotion.Guard, DotMotion.Leap, DotMotion.Slash, DotMotion.Slash };

        /// <summary>그 몸짓이 든 시트의 이름. 굴곡(<c>Relief/</c>)도 같은 이름을 쓴다.</summary>
        public static string SheetOf(DotAct act, string sheet) => (IsDefense(act) ? "Defend/" : IsStrike(act) ? "Strike/" : "Acts/") + sheet;

        public static bool IsDefense(DotAct act) => act == DotAct.Block || act == DotAct.Evade;
        public static bool IsStrike(DotAct act) => act >= DotAct.StrikeFront;

        public static DotMotion Instead(DotAct act) => Nearest[(int)act];

        private static int RowsOf(DotAct act) => act < DotAct.Block ? Rows : DefendRows;

        /// <summary>그 시트의 한 줄에 몇 장이 있는가. 칸의 비율은 어느 시트나 같다.</summary>
        public static int ColumnsOf(DotAct act, Texture2D sheet) => Mathf.RoundToInt(sheet.width / (float)sheet.height * RowsOf(act) * DotSheet.CellHeight / DotSheet.CellWidth);

        /// <summary>원래의 네 장 가운데 어디인가.</summary>
        public static int FrameAt(DotAct act, float share) => FrameAt(act, share, Keys);

        /// <summary>사이 장이 있으면 원래 장이 머물던 시간의 뒤 절반을 사이 장이 가진다. 원래 장이 시작하는 때는 그대로라 타격의 박자는 바뀌지 않는다.</summary>
        public static int FrameAt(DotAct act, float share, int columns)
        {
            float[] starts = Starts[(int)act];
            int frame = 0;
            while (frame + 1 < starts.Length && share >= starts[frame + 1]) frame++;
            if (columns <= Keys) return frame;
            float end = frame + 1 < starts.Length ? starts[frame + 1] : 1f;
            return frame * 2 + (share >= (starts[frame] + end) * 0.5f ? 1 : 0);
        }

        /// <summary>촘촘한 베기와 찌르기(<c>Dots/Swing</c>, 두 줄 열두 장)가 저마다 언제 시작하는가. 닿는 순간은 열둘의 다섯째(0.417)다 — 싸움 시트의 박자와 같다.</summary>
        private static readonly float[][] SwingStarts =
        {
            new[] { 0f, 0.05f, 0.10f, 0.25f, 0.315f, 0.37f, 0.417f, 0.46f, 0.50f, 0.63f, 0.79f, 0.90f },
            new[] { 0f, 0.05f, 0.10f, 0.25f, 0.315f, 0.37f, 0.417f, 0.49f, 0.56f, 0.67f, 0.80f, 0.91f },
        };

        public static Rect SwingUv(bool thrust, float share)
        {
            float[] starts = SwingStarts[thrust ? 1 : 0];
            int frame = 0;
            while (frame + 1 < starts.Length && share >= starts[frame + 1]) frame++;
            return new Rect(frame / (float)starts.Length, thrust ? 0f : 0.5f, 1f / starts.Length, 0.5f);
        }

        public static Rect Uv(DotAct act, int frame, int columns)
        {
            int rows = RowsOf(act), row = IsStrike(act) ? act - DotAct.StrikeFront : IsDefense(act) ? act - DotAct.Block : (int)act;
            return new Rect(frame / (float)columns, (rows - 1 - row) / (float)rows, 1f / columns, 1f / rows);
        }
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
