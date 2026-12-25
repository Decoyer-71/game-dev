using System.Collections.Generic;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 강한 절초가 열어젖히는 다른 세계. 무대를 통째로 걷고 인물 뒤에 그림을 세운다 — 솟은 바위, 갈라진 벽, 고요한 하늘,
    /// 그리고 **배경을 가득 채우는 주인공의 얼굴**. 작은 도트 인물은 그 앞에서 제 크기 그대로 싸운다.
    /// 그림은 <c>Resources/Cutin/</c> 에 있다. 배경은 무채색이라 사람의 기운으로 물든다. 카메라에 매달려 언제나 화면을 채운다.
    /// </summary>
    [DefaultExecutionOrder(100)]     // WorldStage 가 카메라를 옮긴 뒤에 맞춘다
    public sealed class Otherworld : MonoBehaviour
    {
        /// <summary>인물보다 이만큼 뒤에 배경이 선다(m).</summary>
        private const float Behind = 3.2f;

        /// <summary>파편과 연기는 카메라에서 이만큼 앞에 떠 인물을 가린다(m).</summary>
        private const float Front = 3f;

        private const int RockColumns = 4, RockRows = 2;

        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST"), BaseColor = Shader.PropertyToID("_BaseColor");

        private sealed class Board
        {
            public Transform Place;
            public MeshRenderer Body;
            public Vector4 Part = new Vector4(1f, 1f, 0f, 0f);
            public Color Color = Color.white;
            public Reel Film;
        }

        private struct Rock { public Board Board; public Vector2 At, Way; public float Turn, Spin, Size; }

        private WorldStage stage;
        private Camera eye;
        private string look;
        private Color aura;
        private Board world, face, smoke, miasma;
        private readonly List<Rock> rocks = new List<Rock>();
        private MaterialPropertyBlock block;

        private float worldClock, worldSeconds = 1f, worldFrom = 1f, worldTo = 1f, worldTurn, rush, scroll, drift, drifted;
        private float faceClock, faceSeconds = 1f, faceTall;
        private Vector3 faceFrom, faceTo;      // x · y 는 화면의 배, z 는 크기의 배
        private float rockClock, smokeClock = -1f;
        private bool cleared;

        /// <summary>무대를 걷고 어둠을 연다. 이 사람의 얼굴 영상이 없으면 하늘과 기운만으로 간다(<see cref="Faced"/>).</summary>
        public static Otherworld Open(WorldStage stage, string look, Color aura)
        {
            Reel film = Reel.Load(look + "_film", Reel.FaceCell);
            var go = new GameObject("Otherworld");
            go.transform.SetParent(stage.Eye.transform, false);
            var made = go.AddComponent<Otherworld>();
            made.stage = stage;
            made.eye = stage.Eye;
            made.look = look;
            made.aura = aura;
            made.block = new MaterialPropertyBlock();
            made.film = film;
            made.world = made.NewBoard("World");
            made.world.Body.material.SetFloat("_Footed", 0f);          // 카메라가 땅에 붙으면 배경이 사람 앞까지 끌려 나온다
            made.face = made.NewBoard("Face");
            made.face.Body.enabled = false;
            stage.Vanish(true);
            made.Dark();
            return made;
        }

        // ─────────────── 배경 ───────────────

        /// <summary>아무것도 없는 어둠.</summary>
        public void Dark() => Scene(null, Color.black, 1f, 1f, 1f);

        /// <param name="from">보이기 시작할 때의 크기, <paramref name="to"/> 는 끝날 때의 크기. 줄면 물러나고 늘면 다가간다.</param>
        /// <param name="glow">기운의 빛깔에 곱하는 밝기.</param>
        public void Scene(string picture, float from, float to, float seconds, float glow = 1f, float turn = 0f) =>
            Scene(picture, Color.Lerp(aura, Color.white, 0.05f) * (glow * 0.62f), from, to, seconds, turn);

        /// <summary>빠르게 흐르는 빛줄기.</summary>
        public void Rays(float speed, float glow, float turn = 0f)
        {
            float lean = turn * Mathf.Deg2Rad, size = Mathf.Max(1.15f, Mathf.Abs(Mathf.Cos(lean)) + Mathf.Max(eye.aspect, 1f / eye.aspect) * Mathf.Abs(Mathf.Sin(lean)) + 0.2f);     // 세울수록 키워야 모서리가 비지 않는다
            Scene("rays", aura * glow, size, size, 1f, turn);
            rush = speed;
        }

        private void Scene(string picture, Color color, float from, float to, float seconds, float turn = 0f)
        {
            Texture2D drawn = picture == null ? Texture2D.whiteTexture : Resources.Load<Texture2D>("Cutin/" + picture);
            if (drawn == null) { drawn = Texture2D.whiteTexture; color = aura * 0.12f; }
            world.Body.material.SetTexture("_BaseMap", drawn);
            world.Color = color;
            world.Part = new Vector4(1f, 1f, 0f, 0f);
            worldFrom = from; worldTo = to; worldSeconds = Mathf.Max(0.01f, seconds); worldClock = 0f; worldTurn = turn; rush = 0f; world.Film = null; diveSeconds = 0f; Resting = false;
            if (miasma != null) miasma.Body.enabled = false;
            LateUpdate();
        }

        /// <summary>영상의 마지막 장이 배경에 깔려 있는가.</summary>
        public bool Resting { get; private set; }

        /// <summary>멈춰 선 한 장을 배경에 깐다. 앞의 사람과 기운이 읽히도록 조금 어둡게, 천천히 다가간다.</summary>
        public void Still(Texture picture)
        {
            Scene(null, Color.white * 0.6f, 1f, 1.12f, 2.4f);
            world.Body.material.SetTexture("_BaseMap", picture);
            Resting = true;
            face.Body.enabled = false;
        }

        // ─────────────── 영상 ───────────────

        private Reel film;

        /// <summary>이 사람의 얼굴 영상이 있는가. 없으면 <see cref="Film"/> 을 부르지 않는다.</summary>
        public bool Faced => film != null;

        /// <summary>얼굴 영상을 배경에 가득, 끊지 않고 튼다. 돌려받은 영상의 자리(<see cref="Reel.At"/>)를 보고 소리와 글씨를 맞춘다.</summary>
        /// <param name="from">시작하는 자리와 끝나는 자리(영상의 초).</param>
        public Reel Film(float from, float to, float speed, float sizeFrom = 1.02f, float sizeTo = 1.02f)
        {
            Scene(null, Color.white, sizeFrom, sizeTo, (to - from) / speed);
            film.Sheet.filterMode = FilterMode.Bilinear;            // 천천히 다가가는 동안 도트 칸이 자글거리지 않게
            world.Body.material.SetTexture("_BaseMap", film.Sheet);
            world.Film = film.Seek(from).Play(to, speed, 0.4f);
            face.Body.enabled = false;
            LateUpdate();
            return film;
        }

        /// <summary>바탕을 뺀 인물의 영상을 배경 앞에 세운다. 없으면 null.</summary>
        /// <param name="tall">그림의 키가 화면 높이의 몇 배인가.</param>
        public Reel Figure(string shot, Vector2Int cell, float tall, Vector3 from, Vector3 to, float seconds)
        {
            face.Film = Reel.Load(look + "_" + shot + "_film", cell);
            if (face.Film == null) return null;
            face.Body.material.SetTexture("_BaseMap", face.Film.Sheet);
            face.Body.enabled = true;
            faceTall = tall; faceFrom = from; faceTo = to; faceSeconds = Mathf.Max(0.01f, seconds); faceClock = 0f;
            LateUpdate();
            return face.Film;
        }

        public void HideFace() => face.Body.enabled = false;

        // ─────────────── 앞을 지나는 것 ───────────────

        /// <summary>바위 조각이 사방으로 튄다.</summary>
        public void Shatter()
        {
            var sheet = Resources.Load<Texture2D>("Cutin/rocks");
            if (sheet == null) return;
            rockClock = 0f;
            for (int i = 0; i < 14; i++)
            {
                Board board = NewBoard("Rock");
                board.Body.material.SetTexture("_BaseMap", sheet);
                board.Part = new Vector4(1f / RockColumns, 1f / RockRows, i % RockColumns / (float)RockColumns, i / RockColumns % RockRows / (float)RockRows);
                board.Color = Color.Lerp(aura, Color.white, 0.35f) * 0.5f;
                Vector2 way = Quaternion.Euler(0f, 0f, i * 360f / 14f + Random.Range(-14f, 14f)) * Vector2.right;
                rocks.Add(new Rock { Board = board, At = way * 0.08f, Way = way * Random.Range(0.35f, 1.15f), Spin = Random.Range(-260f, 260f), Size = Random.Range(0.12f, 0.42f) });
            }
        }

        /// <summary>발밑에서 피어오른 기운이 인물 앞을 옆으로 흐른다. 다음 배경으로 넘어가면 걷힌다.</summary>
        public void Miasma(float speed)
        {
            var drawn = Resources.Load<Texture2D>("Cutin/miasma");
            if (drawn == null) return;
            if (miasma == null) miasma = NewBoard("Miasma");
            miasma.Body.material.SetTexture("_BaseMap", drawn);
            miasma.Body.enabled = true;
            miasma.Color = Color.Lerp(aura, Color.white, 0.15f) * 0.55f;
            drift = speed;
        }

        private Vector2 diveAt;
        private float diveClock, diveSeconds;

        /// <summary>배경의 한 점으로 빨려 들어간다. 다음 장면이 이 걸음을 이어받는다.</summary>
        /// <param name="at">화면 가운데에서 잰 자리(화면의 배).</param>
        public void Dive(Vector2 at, float seconds)
        {
            diveAt = at;
            diveSeconds = seconds;
            diveClock = 0f;
        }

        /// <summary>연기가 화면을 덮고, 걷히면 원래 무대가 있다.</summary>
        public void Close()
        {
            smoke = NewBoard("Smoke");
            Texture2D drawn = Resources.Load<Texture2D>("Cutin/smoke");
            if (drawn != null) smoke.Body.material.SetTexture("_BaseMap", drawn); else smoke.Body.enabled = false;
            smokeClock = 0f;
        }

        /// <summary>연기 없이 그 자리에서 걷힌다.</summary>
        public void Vanish()
        {
            Clear();
            Destroy(gameObject);
        }

        // ─────────────── 매 프레임 ───────────────

        private const float SmokeUp = 0.32f, SmokeDown = 0.75f;

        private void LateUpdate()
        {
            float dt = Tick.Step;
            worldClock += dt; faceClock += dt; rockClock += dt;
            Transform view = eye.transform;
            float far = Mathf.Max(3f, Vector3.Dot(stage.Pivot - view.position, view.forward) + Behind);
            float high = 2f * far * Mathf.Tan(eye.fieldOfView * 0.5f * Mathf.Deg2Rad), wide = high * eye.aspect;

            // 영상은 처음부터 끝까지 고르게 다가간다. 그림은 확 다가갔다가 느려진다.
            float w = world.Film != null ? Mathf.Clamp01(worldClock / worldSeconds) : Out(worldClock / worldSeconds), scale = Mathf.Lerp(worldFrom, worldTo, w) * 1.04f;
            scroll = (scroll + dt * rush) % 1f;
            if (rush != 0f) world.Part = new Vector4(1f, 1f, scroll, 0f);
            float tip = Mathf.Abs(Mathf.Sin(worldTurn * Mathf.Deg2Rad));
            if (rush == 0f) scale *= Mathf.Lerp(1f, Mathf.Max(wide / high, high / wide), tip);      // 눕힌 그림도 넓은 화면을 다 덮는다
            Vector2 aside = Vector2.zero;
            if (diveSeconds > 0f)
            {
                diveClock += dt;
                float p = Mathf.Clamp01(diveClock / diveSeconds), spare;
                scale *= 1f + 1.5f * p * p * p;
                spare = (scale - 1f) * 0.5f;              // 그림의 끝이 화면 안으로 들어오지 않을 만큼만 비켜선다
                aside = new Vector2(Mathf.Clamp(-diveAt.x * scale * p, -spare, spare) * wide, Mathf.Clamp(-diveAt.y * scale * p, -spare, spare) * high);
            }
            Lay(world, new Vector3(aside.x, aside.y, far + 0.3f), new Vector2(wide, high) * scale, worldTurn);

            if (face.Body.enabled)
            {
                Vector3 at = Vector3.Lerp(faceFrom, faceTo, Mathf.Clamp01(faceClock / faceSeconds));
                float tall = high * faceTall * at.z;
                face.Color = Color.white * (1.05f * Mathf.Clamp01(faceClock / 0.25f));          // 어둠 속에서 떠오른다
                Lay(face, new Vector3(at.x * wide, at.y * high, far), new Vector2(tall * face.Film.Aspect, tall), 0f);
            }

            float nearHigh = 2f * Front * Mathf.Tan(eye.fieldOfView * 0.5f * Mathf.Deg2Rad), nearWide = nearHigh * eye.aspect;
            if (miasma != null && miasma.Body.enabled)
            {
                drifted = (drifted + dt * drift) % 1f;
                miasma.Part = new Vector4(1f, 1f, drifted, 0f);
                Lay(miasma, new Vector3(0f, 0.02f * nearHigh * Mathf.Sin(worldClock * 1.3f), Front + 0.5f), new Vector2(nearWide, nearHigh) * 1.16f, 0f);
            }
            for (int i = 0; i < rocks.Count; i++)
            {
                Rock rock = rocks[i];
                float go = Out(rockClock / 0.9f), size = rock.Size * nearHigh * (0.35f + go * 1.3f);
                Vector2 spot = rock.At + rock.Way * go;
                if (rockClock > 1.1f || cleared) { rock.Board.Body.enabled = false; continue; }
                Lay(rock.Board, new Vector3(spot.x * nearWide, spot.y * nearHigh - 0.12f * nearHigh * rockClock * rockClock, Front + 0.2f + i * 0.01f), Vector2.one * size, rock.Spin * go);
            }

            if (smokeClock < 0f) return;
            smokeClock += dt;
            if (!cleared && smokeClock >= SmokeUp) Clear();
            float up = Out(smokeClock / SmokeUp), down = Mathf.Clamp01((smokeClock - SmokeUp) / SmokeDown);
            Lay(smoke, new Vector3(-0.35f * down * nearWide, Mathf.Lerp(-2.2f, 1.35f, up) * nearHigh - down * down * 3f * nearHigh, Front), new Vector2(nearWide * 2.4f, nearHigh * 4.2f), 0f);   // 구름은 그림의 아래 절반에만 차 있다
            if (down >= 1f) Destroy(gameObject);
        }

        private void Clear()
        {
            cleared = true;
            world.Body.enabled = false;
            face.Body.enabled = false;
            if (miasma != null) miasma.Body.enabled = false;
            stage.Vanish(false);
        }

        private void Lay(Board board, Vector3 at, Vector2 size, float turn)
        {
            if (board.Film != null) { board.Film.Advance(Tick.Step); board.Part = board.Film.Part; }
            board.Place.localPosition = at;
            board.Place.localRotation = Quaternion.Euler(0f, 0f, turn);
            board.Place.localScale = new Vector3(size.x, size.y, 1f);
            Color color = board.Color;
            color.a = 1f;                              // 알파 자르기가 이 값을 곱한다
            block.SetVector(BaseMapSt, board.Part);
            block.SetVector(BaseColor, color);         // SetColor 는 1 을 넘는 색을 거듭제곱한다
            board.Body.SetPropertyBlock(block);
        }

        private Board NewBoard(string name)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(transform, false);
            var body = quad.GetComponent<MeshRenderer>();
            body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            body.receiveShadows = false;
            body.material = new Material(Resources.Load<Material>("Stage/Spell"));
            return new Board { Place = quad.transform, Body = body };
        }

        private static float Out(float t) => 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);

        private void OnDestroy()
        {
            foreach (MeshRenderer body in GetComponentsInChildren<MeshRenderer>(true)) Destroy(body.material);
            if (!cleared && stage != null) stage.Vanish(false);
        }

        // ─────────────── 튀는 조각 ───────────────

        private static Material spark;

        /// <summary>마름모 불티. 그림 없는 네모는 종잇조각이 날리는 것처럼 보인다. 늘이면 양 끝이 뾰족한 바늘이 된다.</summary>
        internal static Material Spark()
        {
            if (spark != null) return spark;
            const int Side = 32;
            var drawn = new Texture2D(Side, Side, TextureFormat.RGBA32, false) { name = "Spark", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < Side; y++)
            for (int x = 0; x < Side; x++)
            {
                float far = Mathf.Abs((x + 0.5f) / Side * 2f - 1f) + Mathf.Abs((y + 0.5f) / Side * 2f - 1f);
                drawn.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - far) * 5f)));
            }
            drawn.Apply(false, true);
            spark = new Material(Resources.Load<Material>("Stage/Mote"));
            spark.SetTexture("_BaseMap", drawn);
            return spark;
        }

        /// <summary>입자의 색은 1 에서 잘린다. 1 을 넘는 기운을 그대로 주면 주황이 노랑으로 뜨므로, 빛깔은 두고 밝기만 1 에 맞춘다.</summary>
        internal static Color Pure(Color tint)
        {
            Color pure = tint / Mathf.Max(0.01f, tint.maxColorComponent);
            pure.a = 1f;
            return pure;
        }

        /// <summary>한 점에서 사방으로 튀는 기운의 조각.</summary>
        public static void Burst(Vector3 at, Color tint, int count, float speed = 9f)
        {
            var go = new GameObject("Burst");
            go.transform.position = at;
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            ParticleSystem.EmissionModule emission = particles.emission;
            ParticleSystem.ShapeModule shape = particles.shape;
            var view = go.GetComponent<ParticleSystemRenderer>();
            view.sharedMaterial = Spark();
            Color bright = Pure(tint), pale = Color.Lerp(bright, Color.white, 0.3f);
            main.startColor = new ParticleSystem.MinMaxGradient(bright, pale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
            main.maxParticles = 600;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.2f, speed);
            main.gravityModifier = 0.5f;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;
            view.renderMode = ParticleSystemRenderMode.Stretch;
            view.velocityScale = 0.07f;
            view.lengthScale = 2.2f;
            ParticleSystem.LimitVelocityOverLifetimeModule drag = particles.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.dampen = 0.12f;
            drag.limit = 1.2f;
            particles.Play();
            Destroy(go, 2f);
        }
    }
}
