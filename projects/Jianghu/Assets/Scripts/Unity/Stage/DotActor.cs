using System.Collections;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>입체 무대에 선 도트 인물 하나. 동작·이동·번쩍임만 안다.</summary>
    public sealed class DotActor : MonoBehaviour
    {
        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), EmissionMap = Shader.PropertyToID("_EmissionMap"), BumpMap = Shader.PropertyToID("_BumpMap");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        /// <summary>빛이 약한 무대에서도 인물이 읽히도록 스스로 내는 밝기.</summary>
        private const float SelfLight = 0.38f;

        /// <summary>숨 쉴 때 윗몸이 내려앉는 도트 수. 들숨에 0, 날숨에 2 — 어깨가 들썩인다.</summary>
        private static readonly int[] Breath = { 0, 0, 0, 1, 2, 2, 2, 1 };
        private const float Dot = 0.5f / DotSheet.PixelsPerMeter;      // 시트는 규격보다 두 배 촘촘하다

        private Mesh mesh;
        private Texture2D sheet, relief, life, lifeRelief;
        private bool strolling;
        private int lifeFrame;
        private int sunk = -1;
        private float waist, breathSeconds;

        private MeshRenderer body, mirror;
        private Transform shade;
        private MaterialPropertyBlock block;
        private bool facingRight = true, lit = true;
        private float flash;
        private Color flashColor = Color.white;
        private float dim = 1f;
        private float clock;
        private DotMotion motion;
        private float motionLength;
        private bool playing;

        /// <summary>착지 그림이 없는 사람이 도약의 뒤 절반으로 내려앉는 중이면 일어설 때(동작 길이에 견준 몫). ⚠ 도약을 처음부터 틀면 땅에 닿은 뒤 다시 뛰어오른다.</summary>
        private float landUntil;

        public string Look { get; private set; }

        /// <summary>오른쪽을 보고 있는가.</summary>
        public bool FacingRight => facingRight;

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

        /// <summary>걸음과 달리기 한 바퀴(두 발)에 드는 시간. 그림이 몇 장이든, 어느 쪽을 보든 누구나 같다.</summary>
        internal const float WalkSeconds = 0.72f, RunSeconds = 0.46f;

        /// <summary>걸음의 빠르기. 달리는 동안에는 쓰지 않는다.</summary>
        public float Hurry { get; set; } = 1f;

        /// <summary>발을 구른 만큼(한 바퀴가 1). ⚠ 흐른 시간에 빠르기를 곱해 구하면 안 된다 — 빠르기가 조금만 바뀌어도 장이 껑충 뛰어 잔걸음이 된다.</summary>
        internal float Stride { get; private set; }

        /// <summary>달리는 중인가. 달리는 그림이 없는 방향에서는 걷는 그림이 달리는 박자로 돈다.</summary>
        public bool Running { get; set; }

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
            // 사람마다 숨의 길이가 다르다. 여럿이 서도 한꺼번에 들썩이지 않는다.
            actor.breathSeconds = 2.2f + Mathf.Abs(look.GetHashCode() % 100) * 0.008f;
            actor.clock = Random.value * actor.breathSeconds;

            var bodyGo = new GameObject("Body", typeof(MeshFilter), typeof(MeshRenderer));
            bodyGo.transform.SetParent(go.transform, false);
            bodyGo.GetComponent<MeshFilter>().sharedMesh = actor.mesh = NewMesh();
            actor.body = bodyGo.GetComponent<MeshRenderer>();
            var material = new Material(Resources.Load<Material>("Stage/DotBody"));
            actor.sheet = DotSheet.Load(look);
            Texture2D relief = DotSheet.Relief(actor.sheet.name);
            if (relief != null) material.SetTexture("_BumpMap", relief);
            material.SetTexture("_BaseMap", actor.sheet);
            material.SetTexture("_EmissionMap", actor.sheet);
            actor.body.material = material;
            actor.relief = relief;
            actor.block = new MaterialPropertyBlock();
            actor.shade = ContactShade.Under(go.transform, 0.95f, 0.5f);
            actor.Draw();
            return actor;
        }

        /// <summary>마을에서 일하고 거니는 그림이 있으면 꺼낸다. 싸움과 이야기의 자세는 그대로다.</summary>
        internal bool Live()
        {
            life = DotSheet.Life(Look);
            if (life == null) return false;
            lifeRelief = DotSheet.Relief("Life/" + Look);
            return true;
        }

        private Texture2D held;
        private int heldFrames = 1, heldFrame;

        /// <summary>따로 그린 동작 띠(한 줄, 칸 크기는 시트와 같다)의 한 장을 보인다 — 낚시처럼 시트에 없는 몸짓. null 이면 제 시트로 돌아온다.</summary>
        internal void Hold(Texture2D strip, int frames = 1, int frame = 0)
        {
            held = strip;
            heldFrames = frames;
            heldFrame = frame;
            Draw();
        }

        /// <summary>아직 그 띠를 들고 있는가.</summary>
        internal bool Holds(Texture2D strip) => held == strip;

        /// <summary>따로 그린 몸짓 한 벌. 처음 쓸 때 찾는다.</summary>
        private sealed class Repertoire
        {
            public Texture2D Sheet, Relief;
        }

        private Repertoire arts, defenses, strikes, swings;
        private bool acting;
        private DotAct act;
        private float actLength, ghostGap, ghostAt;
        private Color ghostTint;

        /// <summary>벤 방향마다 따로 그린 몸짓이 있는가(<see cref="DotActs"/>).</summary>
        internal bool Skilled => Of(DotAct.Rise).Sheet != null;

        private Repertoire Of(DotAct wanted)
        {
            ref Repertoire found = ref arts;
            if (DotActs.IsDefense(wanted)) found = ref defenses;
            else if (DotActs.IsStrike(wanted)) found = ref strikes;
            if (found != null) return found;
            string name = DotActs.SheetOf(wanted, sheet.name);
            return found = new Repertoire { Sheet = Resources.Load<Texture2D>("Dots/" + name), Relief = DotSheet.Relief(name) };
        }

        /// <summary>사이 장까지 그린 베기와 찌르기가 있으면 그것. 없으면 싸움 시트의 줄을 쓴다.</summary>
        private Repertoire Swings
        {
            get
            {
                if (swings != null) return swings;
                string name = "Swing/" + sheet.name;
                return swings = new Repertoire { Sheet = Resources.Load<Texture2D>("Dots/" + name), Relief = DotSheet.Relief(name) };
            }
        }

        /// <summary>절초의 몸짓을 한다. 끝나면 마지막 장으로 머문다 — 다른 동작을 시키거나 <see cref="Ease"/> 하면 풀린다.</summary>
        internal void Perform(DotAct wanted, float seconds, float skip = 0f)
        {
            if (!Can(wanted))
            {
                Play(DotActs.Instead(wanted), seconds);
                if (wanted != DotAct.Land) return;
                landUntil = Mathf.Max(0.72f, skip + 0.42f);
                clock = seconds * skip;
                Draw();
                return;
            }
            acting = true;
            act = wanted;
            actLength = Mathf.Max(0.01f, seconds);
            clock = actLength * skip;
            Draw();
        }

        internal bool Can(DotAct wanted) => Of(wanted).Sheet != null;

        /// <summary>몸을 기울인다(도). 보는 쪽으로 숙이면 양수, 뒤로 젖히면 음수.</summary>
        internal void Lean(float degrees) => body.transform.localRotation = Quaternion.Euler(0f, 0f, facingRight ? -degrees : degrees);

        /// <summary>몸짓을 풀고 쉬는 자세로 돌아온다.</summary>
        internal void Ease()
        {
            acting = false;
            ghostGap = 0f;
        }

        /// <summary>움직이는 동안 지나온 자리에 빛을 남긴다. 간격이 0 이면 그친다.</summary>
        internal void Trail(Color tint, float gap)
        {
            ghostTint = tint;
            ghostGap = gap;
            ghostAt = 0f;
        }

        /// <summary>지금 모습 그대로 빛의 허상을 남긴다.</summary>
        internal void Phantom(Color tint, float seconds) => DotGhost.Leave(body, mesh, block, tint, seconds);

        /// <summary>지금 보일 장면. 서 있는 동안에만 쓰인다.</summary>
        internal void Pose(bool walking, int frame)
        {
            strolling = walking;
            lifeFrame = frame;
        }

        private static Mesh NewMesh()
        {
            var made = new Mesh { name = "DotBody" };
            made.vertices = new Vector3[8];
            // 몸의 굴곡은 노멀맵이 안다. 여기서는 하늘빛을 조금 받게 위로 기울인다.
            var normals = new Vector3[8];
            for (int i = 0; i < 8; i++) normals[i] = new Vector3(0, 0.38f, -0.92f);
            made.normals = normals;
            made.tangents = Along(true);
            made.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 };
            made.bounds = new Bounds(new Vector3(0f, 1.5f, 0f), new Vector3(5f, 4f, 1f));
            return made;
        }

        /// <summary>그림의 오른쪽이 세상의 어느 쪽인가. 뒤집어 그릴 때 굴곡도 함께 뒤집는다.</summary>
        private static Vector4[] Along(bool right)
        {
            var along = new Vector4[8];
            for (int i = 0; i < 8; i++) along[i] = right ? new Vector4(1f, 0f, 0f, -1f) : new Vector4(-1f, 0f, 0f, 1f);
            return along;
        }

        /// <summary>
        /// 허리에서 나눈 두 장의 판으로 몸을 그린다. 윗장만 몇 도트 내리면 숨 쉬는 것처럼 보인다 —
        /// 프레임을 따로 그리면 장마다 팔이 달라져 몸이 아니라 팔이 들썩인다.
        /// </summary>
        private void Shape(float at, int sink)
        {
            if (sunk == sink && Mathf.Approximately(waist, at)) return;
            waist = at;
            sunk = sink;
            float w = DotSheet.CellWidth / DotSheet.PixelsPerMeter * 0.5f;
            float low = -DotSheet.FootMargin / DotSheet.PixelsPerMeter, tall = DotSheet.CellHeight / DotSheet.PixelsPerMeter;
            float cut = low + tall * at, high = low + tall, down = sink * Dot;
            const float front = -0.002f;
            mesh.vertices = new[]
            {
                new Vector3(-w, low), new Vector3(-w, cut), new Vector3(w, cut), new Vector3(w, low),
                new Vector3(-w, cut - down, front), new Vector3(-w, high - down, front), new Vector3(w, high - down, front), new Vector3(w, cut - down, front),
            };
            mesh.uv = new[]
            {
                new Vector2(0, 0), new Vector2(0, at), new Vector2(1, at), new Vector2(1, 0),
                new Vector2(0, at), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, at),
            };
        }

        /// <summary>옆을 본다.</summary>
        public void Face(bool right)
        {
            facingRight = right;
            toward = DotMotion.Walk;
        }

        /// <summary>마을 땅 위에서 가는 쪽을 본다. x 는 동쪽, y 는 북쪽(화면 안쪽)이다.</summary>
        public void Turn(Vector2 way)
        {
            float side = Mathf.Abs(way.x), deep = Mathf.Abs(way.y);
            if (side > deep * 0.2f) facingRight = way.x > 0f;
            bool back = way.y > 0f;
            toward = deep < side * 0.4f ? DotMotion.Walk : side < deep * 0.4f ? (back ? DotMotion.WalkBack : DotMotion.WalkFront) : back ? DotMotion.WalkBack34 : DotMotion.WalkFront34;
        }

        private DotMotion toward = DotMotion.Walk;

        /// <summary>발을 모은 장. 걷다 멈추면 이 그림으로 선다.</summary>
        private const int StillFrame = 1;

        // ─────────────── 동작 ───────────────

        public void Play(DotMotion wanted, float seconds)
        {
            acting = false;
            landUntil = 0f;
            motion = wanted;
            motionLength = seconds;
            clock = 0f;
            playing = true;
        }

        /// <summary>맞은 자세 그대로 굳고 몸을 감춘다. 그 자리는 <see cref="Glass"/> 가 덮는다.</summary>
        internal MeshRenderer Freeze()
        {
            Play(DotMotion.Hurt, 0.4f);
            clock = 0.12f;
            flash = 0f;
            Draw();
            enabled = body.enabled = false;
            return body;
        }

        internal void Thaw() => enabled = body.enabled = true;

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

        /// <summary>제자리에서 위로 떠오르거나 떨어진다. 떠오를 때는 느려지고 떨어질 때는 빨라진다.</summary>
        public IEnumerator Lift(float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float p = t / seconds;
                transform.position = Home + Vector3.up * Mathf.Lerp(from, to, to > from ? 1f - (1f - p) * (1f - p) : p * p);
                yield return null;
            }
            transform.position = Home + Vector3.up * to;
        }

        /// <summary>몸이 뒤로 밀렸다 돌아온다.</summary>
        public IEnumerator Recoil(float distance)
        {
            Vector3 back = Home + (facingRight ? Vector3.left : Vector3.right) * distance;
            yield return MoveTo(back, 0.07f);
            yield return MoveTo(Home, 0.22f);
        }

        /// <summary>맞고 날아가 쓰러진다. 쓰러진 그림이 없는 인물은 도트를 눕힌다.</summary>
        public IEnumerator Fall()
        {
            Play(DotMotion.Hurt, 0.5f);
            float side = facingRight ? 1f : -1f;
            if (DotSheet.Has(sheet, DotMotion.Down))
            {
                yield return MoveTo(transform.position + Vector3.left * side * 0.7f, 0.30f, 0.35f);
                Settle(DotMotion.Down);
                Home = transform.position;
                for (float t = 0f; t < 0.4f; t += Time.deltaTime) { dim = Mathf.Lerp(1f, 0.62f, t / 0.4f); yield return null; }
                yield break;
            }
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

        /// <summary>자세를 바꿔 그대로 머문다. 그 자세의 그림이 없으면 가까운 것으로 대신한다.</summary>
        public void Settle(DotMotion pose)
        {
            bool drawn = DotSheet.Has(sheet, pose);
            playing = false;
            Rest = drawn ? pose : pose == DotMotion.Kneel ? DotMotion.Hurt : pose == DotMotion.Down ? DotMotion.Hurt : DotMotion.Stand;
            bool lay = pose == DotMotion.Down && !drawn;
            body.transform.localRotation = Quaternion.Euler(0f, 0f, lay ? (facingRight ? 84f : -84f) : 0f);
            Draw();
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        private void Update()
        {
            clock += Time.deltaTime;
            Stride = Mathf.Repeat(Stride + Time.deltaTime * (Running ? 1f / RunSeconds : Hurry / WalkSeconds), 1f);
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 4f);
            if (ghostGap > 0f && (ghostAt -= Time.deltaTime) <= 0f)
            {
                ghostAt = ghostGap;
                DotGhost.Leave(body, mesh, block, ghostTint, 0.2f);
            }
            if (playing && clock >= motionLength * (landUntil > 0f ? landUntil : 1f)) { playing = false; clock = 0f; }
            Draw();
        }

        /// <summary>지금 디딘 장. 몇 장으로 그렸든 두 발에 한 바퀴다.</summary>
        internal int Beat(int frames) => (int)(Stride * frames) % frames;

        private void Draw()
        {
            DotMotion shown = playing ? motion : Rest;
            // 서 있는 사람을 걷게 하는 것은 Pose 다. ⚠ 마을 그림(Dots/Life)이 있는 사람만 걷게 했더니 동료 스물둘 가운데 열일곱이 선 채로 미끄러졌다.
            bool afoot = strolling && !playing && !acting && held == null && shown == DotMotion.Stand;
            if (afoot) shown = DotMotion.Walk;
            // 걷는 그림을 따로 가진 사람은 그 걸음으로 걷는다. ⚠ 시트에 줄이 있는지보다 먼저 본다 —
            // 순서가 거꾸로였을 때 여섯 줄짜리 사람(서리 · 아낙 · 장꾼 …)이 모두 선 채로 미끄러졌다.
            Texture2D stroll = shown == DotMotion.Walk && !playing ? DotSheet.Stroll(Look) : null;
            if (afoot && stroll == null) stroll = life;
            if (stroll == null && !DotSheet.Has(sheet, shown)) shown = DotMotion.Stand;
            bool walking = shown == DotMotion.Walk;
            if (!playing && toward != DotMotion.Walk && (walking || shown == DotMotion.Stand) && DotSheet.Has(sheet, toward)) shown = toward;
            int frames = DotSheet.FramesOf(shown), frame = 0, sink = 0;
            if (playing && landUntil > 0f && shown == DotMotion.Leap) frame = DotActs.FrameAt(DotAct.Land, clock / motionLength) == 0 ? frames - 3 : frames - 1;      // 웅크려 떨어지다 땅을 짚는다
            else if (playing) frame = Mathf.Min(frames - 1, (int)(clock / Mathf.Max(0.01f, motionLength) * frames));
            else if (walking) frame = Beat(frames);
            else if (shown == DotMotion.Hurt) frame = frames - 1;
            else if (shown != DotMotion.Down)
            {
                // 겨눌 때는 숨이 짧고, 무릎 꿇은 사람은 헐떡인다.
                float length = breathSeconds * (shown == DotMotion.Guard ? 0.6f : shown == DotMotion.Kneel ? 0.5f : 1f);
                sink = Breath[(int)(clock / length * Breath.Length) % Breath.Length];
                if (shown > DotMotion.Down) frame = StillFrame;
            }
            Texture2D way = !playing && !acting && held == null && toward != DotMotion.Walk && (walking || shown == DotMotion.Stand) ? DotSheet.Way(Look) : null;
            bool living = life != null && !playing && shown == DotMotion.Stand && way == null;
            Texture2D dash = Running && !playing && !acting && held == null && (Rest == DotMotion.Walk || afoot) ? DotSheet.Run(Look) : null;
            if (dash != null && way != null && !DotSheet.RunsEveryWay(dash)) dash = null;      // 옆으로 달리는 그림뿐이면 앞뒤로는 걷는 그림을 달리는 박자로 돌린다
            if (dash != null) way = null;
            if (way != null) { stroll = null; frame = walking ? Beat(DotSheet.LifeFrames) : StillFrame; }
            if (dash != null) stroll = null;
            if (dash != null) frame = Beat(DotSheet.LifeFrames);
            if (stroll != null) frame = afoot ? lifeFrame : Beat(DotSheet.LifeFrames);
            if (living && lifeFrame > 0) sink = 0;      // 움직이는 동안에는 그림이 숨을 쉰다
            if (held != null || acting) sink = 0;
            Shape(shown == DotMotion.Kneel ? 0.27f : 0.37f, sink);

            if (lit != facingRight) { lit = facingRight; mesh.tangents = Along(lit); }
            if (shade != null) shade.localPosition = new Vector3(0f, 0.012f - transform.position.y / transform.localScale.y, 0.04f);      // 뛰어올라도 그림자는 땅에 남는다

            bool swinging = playing && !acting && held == null && (shown == DotMotion.Slash || shown == DotMotion.Thrust) && Swings.Sheet != null;
            int fine = acting ? DotActs.ColumnsOf(act, Of(act).Sheet) : 0;
            Rect uv = swinging ? DotActs.SwingUv(shown == DotMotion.Thrust, clock / Mathf.Max(0.01f, motionLength)) : acting ? DotActs.Uv(act, DotActs.FrameAt(act, clock / actLength, fine), fine) : held != null ? new Rect(heldFrame / (float)heldFrames, 0f, 1f / heldFrames, 1f) : living ? DotSheet.LifeUv(false, lifeFrame) : way != null ? DotSheet.WayUv(toward, frame) : stroll != null ? DotSheet.StrollUv(stroll, frame) : dash != null ? DotSheet.RunUv(dash, toward, frame) : DotSheet.CellUv(sheet, shown, frame);
            Repertoire part = acting ? Of(act) : swinging ? swings : null;
            Texture2D now = part != null ? part.Sheet : held != null ? held : living ? life : way != null ? way : stroll != null ? stroll : dash != null ? dash : sheet, bump = part != null ? part.Relief : held != null ? null : living ? lifeRelief : way != null ? DotSheet.Relief("Way/" + way.name) : stroll != null ? DotSheet.Relief(DotSheet.StrollName(stroll, Look)) : dash != null ? DotSheet.Relief("Run/" + dash.name) : relief;
            block.SetTexture(BaseMap, now);
            block.SetTexture(EmissionMap, now);
            block.SetTexture(BumpMap, bump != null ? bump : Texture2D.normalTexture);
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
