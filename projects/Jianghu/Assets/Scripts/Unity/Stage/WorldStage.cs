using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 입체 무대 한 벌 — 배경·빛·카메라·후처리·인물. 화면(대화·전투)은 여기에 "누구를 어디에" 만 말한다.
    /// </summary>
    public sealed class WorldStage : MonoBehaviour
    {
        /// <summary>인물이 서는 깊이. 카메라 초점도 여기에 맞는다.</summary>
        public const float ActorZ = -0.5f;

        /// <summary>카메라가 좌우로 갈 수 있는 끝. 더 가면 그림의 끝이 드러난다.</summary>
        private const float WalkLimit = 9.5f;

        /// <summary><see cref="UniversalRenderPipelineAsset"/> 의 렌더러 목록에서 3D 렌더러의 자리.</summary>
        private const int Renderer3DIndex = 1;

        private sealed class Built
        {
            public GameObject Root;
            public StageMood Mood;
            /// <summary>그림 무대면 이것이, 마을 땅이면 <see cref="Land"/> 가 있다.</summary>
            public StageSet Set;
            public FieldStage Land;
        }

        private readonly Dictionary<string, Built> built = new Dictionary<string, Built>();
        private readonly List<DotActor> actors = new List<DotActor>();

        private Camera eye;
        private Light sun, fill;
        private ColorAdjustments grade;
        private DepthOfField focus;
        private Vignette corner;
        private GameObject shaft;
        private float split, dusk, duskTo, duskSpeed;
        private float hush;
        private Built current;

        /// <summary>지금 무대의 옥좌. 없는 무대면 null.</summary>
        public Vector3? Throne => current?.Set?.Painted.Throne;
        private GameObject weather;
        private Vector3 weatherHome;

        private StageShot shot = StageShot.Wide, from = StageShot.Wide;
        private float shotClock = 1f, shotSeconds = 1f;
        private float shake, punch;

        /// <summary>무대는 이만한 칸으로 그린 뒤 정수 배로 늘린다. 글과 단추는 제 크기 그대로다.</summary>
        private const int CellLines = 540;
        private const float FieldFov = 30f;
        private UniversalRenderPipelineAsset pipeline;
        private float plainScale;
        private UpscalingFilterSelection plainFilter;

        public string StageName { get; private set; }
        public Camera Eye => eye;
        public IReadOnlyList<DotActor> Actors => actors;

        public static WorldStage Create()
        {
            var go = new GameObject("[Jianghu Stage]");
            var stage = go.AddComponent<WorldStage>();
            stage.Compose();
            return stage;
        }

        // ─────────────── 처음 한 번 ───────────────

        private void Compose()
        {
            // 씬에 딸려 온 2D 카메라가 위에 덧그리지 못하게 한다.
            foreach (Camera other in FindObjectsByType<Camera>(FindObjectsSortMode.None)) other.enabled = false;

            var eyeGo = new GameObject("Eye");
            eyeGo.transform.SetParent(transform, false);
            eye = eyeGo.AddComponent<Camera>();
            view = eyeGo.transform;
            eye.nearClipPlane = 0.3f;
            eye.farClipPlane = 120f;
            eye.clearFlags = CameraClearFlags.SolidColor;
            foreach (AudioListener other in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) other.enabled = false;
            eyeGo.AddComponent<AudioListener>();
            UniversalAdditionalCameraData data = eye.GetUniversalAdditionalCameraData();
            data.SetRenderer(Renderer3DIndex);
            data.renderPostProcessing = true;
            data.volumeLayerMask = ~0;
            data.requiresDepthOption = CameraOverrideOption.On;

            sun = NewLight("Sun", LightShadows.Soft);
            sun.shadowStrength = 0.6f;
            fill = NewLight("Fill", LightShadows.None);
            fill.transform.rotation = Quaternion.Euler(18f, -20f, 0f);

            var volume = new GameObject("Post").AddComponent<Volume>();
            volume.transform.SetParent(transform, false);
            volume.isGlobal = true;
            volume.priority = 900;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.profile = profile;

            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            grade = profile.Add<ColorAdjustments>(true);
            grade.contrast.Override(8f);
            grade.saturation.Override(12f);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.85f);
            bloom.scatter.Override(0.68f);
            corner = profile.Add<Vignette>(true);
            corner.intensity.Override(PlainCorner);
            corner.smoothness.Override(0.55f);
            focus = profile.Add<DepthOfField>(true);
            focus.mode.Override(DepthOfFieldMode.Bokeh);
            focus.aperture.Override(2.4f);
            focus.focalLength.Override(130f);
            FitCells();
            ApplyShot(shot);
        }

        // ─────────────── 싸움의 어둠 ───────────────

        private const float PlainCorner = 0.30f;
        private static readonly int SplitId = Shader.PropertyToID("_JianghuSplit");

        /// <summary>큰 타격에 화면의 빛깔이 좌우로 갈라졌다 붙는다. 1 이면 절초의 마지막 한 칼.</summary>
        public void Split(float amount) => split = Mathf.Max(split, amount * 0.012f);

        /// <summary>싸우는 동안 배경을 가라앉힌다. 인물과 이펙트만 밝게 남는다. 0 이면 평소.</summary>
        public void Dusk(float amount, float seconds)
        {
            duskTo = amount;
            duskSpeed = 1f / Mathf.Max(0.01f, seconds);
        }

        private static readonly int FootingId = Shader.PropertyToID("_JianghuFooting");

        /// <summary>싸우는 땅의 높이. 큰 이펙트의 아랫자락이 땅에 잘리지 않게 한다.</summary>
        public static void Footing(float height) => Shader.SetGlobalFloat(FootingId, height);

        /// <summary>큰 타격의 순간, 배경만 잠깐 더 꺼진다. 맞은 자리의 빛이 그만큼 세 보인다. 1 이면 절초의 마지막 한 칼.</summary>
        public void Hush(float amount) => hush = Mathf.Max(hush, amount * 0.42f);

        private void Darken()
        {
            if (!Mathf.Approximately(dusk, duskTo) || hush > 0f)
            {
                dusk = Mathf.MoveTowards(dusk, duskTo, Tick.Step * duskSpeed);
                hush = Mathf.MoveTowards(hush, 0f, Tick.Step * 0.75f);
                current?.Set?.Painted.Shade(dusk + hush, current.Mood.Dark);
                corner.intensity.value = Mathf.Lerp(PlainCorner, 0.44f, dusk);
                if (shaft == null && dusk > 0f) shaft = LightShaft.Make(eye.transform);
                if (shaft != null) shaft.GetComponent<LightShaft>().Show(dusk, current.Mood.Sun);
            }
            Shader.SetGlobalFloat(SplitId, split);
            split = Mathf.MoveTowards(split, 0f, Tick.Step * (0.016f + split * 5f));
        }

        // ─────────────── 도트 칸 ───────────────

        /// <summary>화면 높이를 정수로 나눠 칸을 정한다. 나머지가 남으면 굵은 칸과 가는 칸이 섞인다.</summary>
        private void FitCells()
        {
            if (pipeline == null)
            {
                pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
                plainScale = pipeline.renderScale;
                plainFilter = pipeline.upscalingFilter;
                pipeline.upscalingFilter = UpscalingFilterSelection.Point;
            }
            float scale = 1f / Mathf.Max(1, Mathf.RoundToInt(Screen.height / (float)CellLines));
            if (!Mathf.Approximately(pipeline.renderScale, scale)) pipeline.renderScale = scale;
        }

        /// <summary>마을에서 인물의 도트 하나가 화면 칸 하나가 되는 거리. 해상도마다 칸 수가 달라 함께 달라진다(540줄이면 18).</summary>
        private float FieldFar => Mathf.Clamp(Screen.height * pipeline.renderScale / (2f * DotSheet.PixelsPerMeter * 2f * Mathf.Tan(FieldFov * 0.5f * Mathf.Deg2Rad)), 14f, 21f);

        /// <summary>카메라를 칸 하나씩 옮긴다. 칸 사이에 걸치면 걸을 때마다 도트가 자글거린다.</summary>
        private void SnapEye()
        {
            float cell = 2f * focus.focusDistance.value * Mathf.Tan(eye.fieldOfView * 0.5f * Mathf.Deg2Rad) / (Screen.height * pipeline.renderScale);
            Transform t = eye.transform;
            float side = Vector3.Dot(t.position, t.right), up = Vector3.Dot(t.position, t.up);
            t.position += t.right * (Mathf.Round(side / cell) * cell - side) + t.up * (Mathf.Round(up / cell) * cell - up);
        }

        // 에디터에서는 파이프라인 설정이 파일이라 되돌려 놓지 않으면 남는다.
        private void OnDestroy()
        {
            Shader.SetGlobalFloat(SplitId, 0f);
            Shader.SetGlobalFloat(DappleId, 0f);
            if (pipeline == null) return;
            pipeline.renderScale = plainScale;
            pipeline.upscalingFilter = plainFilter;
        }

        private Light NewLight(string name, LightShadows shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var made = go.AddComponent<Light>();
            made.type = LightType.Directional;
            made.shadows = shadows;
            return made;
        }

        // ─────────────── 무대 ───────────────

        /// <summary>무대를 바꾼다. 처음 짓는 무대는 한순간 멈추므로 화면을 가린 채 부른다.</summary>
        public void Show(string stageName)
        {
            Score.At(stageName);
            if (StageName == stageName) return;
            if (current != null) current.Root.SetActive(false);
            if (!built.TryGetValue(stageName, out current)) built[stageName] = current = Construct(stageName);
            current.Root.SetActive(true);
            StageName = stageName;
            ApplyMood(current.Mood);
            current.Set?.Painted.Shade(dusk, current.Mood.Dark);
        }

        /// <summary>걸어 다니는 마을 땅을 편다. 처음 가는 곳은 땅을 그리느라 한순간 멈춘다.</summary>
        public FieldStage Land => current?.Land;

        public FieldStage ShowField(string placeName, Field field)
        {
            string key = "마을 땅 " + placeName;
            Score.At(placeName);
            if (StageName == key) return current.Land;
            FieldStage.LookDown(field);
            if (current != null) current.Root.SetActive(false);
            if (!built.TryGetValue(key, out current))
            {
                var root = new GameObject(key);
                root.transform.SetParent(transform, false);
                var land = new FieldStage(field);
                land.Raise(root.transform);
                built[key] = current = new Built { Root = root, Land = land, Mood = land.Mood };
            }
            current.Root.SetActive(true);
            StageName = key;
            ApplyMood(current.Mood.At(Sky));
            return current.Land;
        }

        private Built Construct(string stageName)
        {
            StageSet set = PaintedSet.Load(stageName);
            if (set == null)
            {
                Debug.LogWarning("[Stage] '" + stageName + "' 무대가 없다. 산길로 대신한다.");
                set = PaintedSet.Load("산길");
            }
            var root = new GameObject("Set " + stageName);
            root.transform.SetParent(transform, false);
            set.Painted.Raise(root.transform);
            return new Built { Root = root, Set = set, Mood = set.Mood };
        }

        private StageMood lit;
        private float wanted = -1f, lastLit;

        /// <summary>지금 마을을 비추는 하늘의 시각(0~12). 0 이 한밤이다.</summary>
        public float Sky { get; private set; } = 6f;

        /// <summary>
        /// 마을의 시각을 알린다. 하늘은 그리로 천천히 따라간다 — 이야기나 싸움으로 몇 시진이 한꺼번에 흘렀어도 돌아온 땅에서 서서히 밝아지고 어두워진다.
        /// 그림 무대는 제 때가 따로 있으므로 그동안 하늘은 멈춰 기다린다.
        /// </summary>
        /// <param name="now">그 자리에서 바로 바꾼다. 화면이 가려져 있을 때만 쓴다.</param>
        public void Daylight(float clock, bool now = false)
        {
            bool first = wanted < 0f;
            wanted = clock;
            if (!first && !now) return;
            Sky = clock;
            if (current?.Land != null) ApplyMood(current.Mood.At(Sky));
        }

        /// <summary>하늘이 흐르는 빠르기(1초에 몇 시진). 한 시진이 흐르면 여섯 숨쯤에 걸쳐 넘어가고, 많이 흘렀으면 조금 더 빨리 따라잡는다.</summary>
        private void DriftSky()
        {
            if (current?.Land == null || wanted < 0f) return;
            float gap = (float)DayCycle.Ahead(Sky, wanted);
            if (gap <= 0f || gap > 11.9f) return;          // 뒤로는 흐르지 않는다
            Sky = Mathf.Repeat(Sky + Mathf.Min(gap, Tick.Step * Mathf.Max(0.16f, gap / 5f)), (float)DayCycle.Length);
            if (Mathf.Abs(Sky - lastLit) < 0.004f) return;
            lastLit = Sky;
            StageMood next = current.Mood.At(Sky);
            if (AirOf(next) != AirOf(lit)) Sound.Ambience(AirOf(next));
            Light(next);
        }

        private static string AirOf(StageMood mood) => mood.Air ?? (mood.Weather == StageWeather.Rain ? "rain" : mood.Dark ? "night" : "wind");

        private void ApplyMood(StageMood mood)
        {
            Light(mood);
            Sound.Ambience(AirOf(mood));
            if (weather != null) Destroy(weather);
            weather = StageWeatherMaker.Make(mood.Weather, transform);
            if (weather != null) weatherHome = weather.transform.position;
        }

        /// <summary>나뭇잎 그늘(JianghuDot.shader). 땅과 집과 사람에게 함께 진다.</summary>
        private static readonly int DappleMap = Shader.PropertyToID("_DappleMap"), DappleId = Shader.PropertyToID("_Dapple");
        private Texture2D dapple;

        private void Light(StageMood mood)
        {
            lit = mood;
            NightLamp.Kindled = mood.Kindled;
            if (mood.Dapple > 0f && dapple == null) Shader.SetGlobalTexture(DappleMap, dapple = Resources.Load<Texture2D>("Stage/Dapple"));
            Shader.SetGlobalFloat(DappleId, dapple != null ? mood.Dapple : 0f);
            sun.color = mood.Sun; sun.intensity = mood.SunPower; sun.transform.rotation = Quaternion.Euler(mood.SunAngle);
            fill.color = mood.Fill; fill.intensity = mood.FillPower;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = mood.Sky;
            RenderSettings.ambientEquatorColor = Color.Lerp(mood.Sky, mood.Ground, 0.5f);
            RenderSettings.ambientGroundColor = mood.Ground;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = mood.Haze;
            RenderSettings.fogStartDistance = mood.HazeStart;
            RenderSettings.fogEndDistance = mood.HazeEnd;
            eye.backgroundColor = mood.Haze;
            grade.postExposure.Override(mood.Exposure);
        }

        // ─────────────── 인물 ───────────────

        public DotActor Enter(string look, float x, bool facingRight, float depth = 0f, float scale = 1f)
        {
            float z = ActorZ + depth;
            DotActor actor = DotActor.Create(transform, look, new Vector3(x, 0f, z), facingRight, scale);
            actor.Mirrored = current.Set != null && current.Set.Painted.Wet > 0f;
            actors.Add(actor);
            return actor;
        }

        /// <summary>마을 땅 위에 사람을 세운다. 내려다보는 각도에 눌린 만큼 늘여 세운다.</summary>
        public DotActor EnterField(string look, FieldPoint at, bool facingRight)
        {
            DotActor actor = DotActor.Create(transform, look, new Vector3((float)at.X, 0f, (float)at.Z), facingRight);
            actor.transform.localScale = new Vector3(1f, FieldStage.Stretch, 1f);
            actor.Rest = DotMotion.Stand;
            actors.Add(actor);
            return actor;
        }

        public void ClearActors()
        {
            foreach (DotActor actor in actors) if (actor != null) Destroy(actor.gameObject);
            actors.Clear();
        }

        // ─────────────── 카메라 ───────────────

        public void Aim(StageShot to, float seconds = 0.8f)
        {
            from = Current();
            shot = to;
            shotSeconds = Mathf.Max(0.001f, seconds);
            shotClock = 0f;
            if (seconds <= 0f) { shotClock = shotSeconds; ApplyShot(to); }
        }

        /// <summary>거리를 걷는 사람을 따라간다. 매 프레임 부른다.</summary>
        public void Follow(float x)
        {
            StageShot s = StageShot.Wide;
            s.X = Mathf.Clamp(x, -WalkLimit, WalkLimit);
            float ease = 1f - Mathf.Exp(-5f * Time.deltaTime);
            shot = from = StageShot.Lerp(Current(), s, ease);
        }

        /// <summary>주인공 앞을 가린 것을 뚫어 보이는 자리(JianghuDot.shader).</summary>
        private static readonly int DotHole = Shader.PropertyToID("_DotHole");

        /// <summary>마을 땅을 걷는 사람을 따라간다. 땅의 끝에서는 멈춰 선다. 매 프레임 부른다.</summary>
        /// <param name="close">1 이면 이야기하느라 다가선 거리.</param>
        public void Roam(Field field, Vector3 at, float close = 0f, bool now = false)
        {
            float far = FieldFar * Mathf.Lerp(1f, 0.75f, close), pitch = FieldStage.Pitch * Mathf.Deg2Rad;
            var s = new StageShot
            {
                X = Mathf.Clamp(at.x, 9f, field.Width - 9f), Z = Mathf.Clamp(at.z, 6f, field.Depth - 8f) - close * 1.4f,
                Height = 0.8f + far * Mathf.Sin(pitch), Distance = far * Mathf.Cos(pitch), Pitch = FieldStage.Pitch, Fov = FieldFov,
            };
            float ease = now ? 1f : 1f - Mathf.Exp(-6f * Time.deltaTime);
            shot = from = StageShot.Lerp(Current(), s, ease);
            if (now) ApplyShot(shot);
            Vector3 chest = at + Vector3.up * 0.9f;
            Shader.SetGlobalVector(DotHole, new Vector4(chest.x, chest.y, chest.z, 0.17f));
        }

        public void Shake(float amount) => shake = Mathf.Max(shake, amount);

        /// <summary>초점 흐림을 끈다 — 배경에 선 큰 얼굴이 흐려지지 않게.</summary>
        private void Sharp(bool on) => focus.active = !on;

        /// <summary>인물과 카메라만 남기고 무대를 걷는다(<see cref="Otherworld"/>).</summary>
        public void Vanish(bool on)
        {
            current.Root.SetActive(!on);
            if (weather != null) weather.SetActive(!on);
            if (shaft != null) shaft.SetActive(!on && dusk > 0f);
            Sharp(on);
        }

        /// <summary>맞는 순간 화면이 확 다가섰다 물러난다(도).</summary>
        public void Punch(float degrees) => punch = Mathf.Max(punch, degrees);

        /// <summary>색을 빼고 어둡게 — 시간이 멈춘 순간에 쓴다. 0 이면 평소.</summary>
        public IEnumerator Mute(float amount, float seconds)
        {
            float fromSat = grade.saturation.value, toSat = Mathf.Lerp(12f, -46f, amount);
            float fromExp = grade.postExposure.value, toExp = lit.Exposure - amount * 0.85f;
            for (float t = 0f; t < seconds; t += Tick.Step)
            {
                grade.saturation.value = Mathf.Lerp(fromSat, toSat, t / seconds);
                grade.postExposure.value = Mathf.Lerp(fromExp, toExp, t / seconds);
                yield return null;
            }
            grade.saturation.value = toSat;
            grade.postExposure.value = toExp;
        }

        private StageShot Current() => StageShot.Lerp(from, shot, Mathf.SmoothStep(0f, 1f, shotClock / shotSeconds));

        private void LateUpdate()
        {
            shotClock = Mathf.Min(shotSeconds, shotClock + Tick.Step);
            ApplyShot(Current());
            DriftSky();

            if (punch > 0f)
            {
                eye.fieldOfView -= punch;
                punch = Mathf.MoveTowards(punch, 0f, Tick.Step * 14f);
            }
            if (shake > 0f)
            {
                eye.transform.position += (Vector3)(Random.insideUnitCircle * shake);
                shake = Mathf.MoveTowards(shake, 0f, Tick.Step * 0.9f);
            }
            Darken();
            FitCells();
            SnapEye();
        }

        /// <summary>카메라가 돈 만큼. 참격과 이펙트가 이만큼 돌아 카메라를 마주 본다.</summary>
        public static Quaternion Around { get; private set; } = Quaternion.identity;

        private static Transform view;

        /// <summary>그 점을 눈 쪽으로 당긴 자리. 몸보다 앞에 그려지면서도 화면에서는 언제나 그 점 위에 있다 — 카메라가 어디로 돌든 옆으로 밀리지 않는다.</summary>
        public static Vector3 Before(Vector3 at, float near) => view == null || near == 0f ? at : Vector3.MoveTowards(at, view.position, near);

        /// <summary>카메라가 바라보는 자리.</summary>
        public Vector3 Pivot { get; private set; }

        private void ApplyShot(StageShot s)
        {
            float pull = current?.Set != null ? current.Set.Pull : 1f;
            s.Height += s.Distance * (pull - 1f) * Mathf.Tan(s.Pitch * Mathf.Deg2Rad);   // 물러난 만큼 올라가 같은 곳을 본다
            s.Distance *= pull;
            // 인물이 선 자리를 축으로 돈다. 사람은 언제나 카메라를 보고 선다(판이 얇아 보이지 않게).
            Quaternion around = Quaternion.Euler(0f, s.Yaw, 0f);
            Pivot = new Vector3(s.X, 1f, ActorZ);
            Around = around;
            eye.transform.position = new Vector3(s.X, s.Height, ActorZ) + around * new Vector3(0f, 0f, s.Z - s.Distance - ActorZ);
            foreach (DotActor actor in actors) if (actor != null) actor.transform.rotation = around;
            current?.Set?.Painted.KeepNear(s.X);
            eye.transform.rotation = Quaternion.Euler(s.Pitch, s.Yaw, s.Roll);
            if (weather != null) weather.transform.position = new Vector3(weatherHome.x + s.X, weatherHome.y, weatherHome.z + s.Z);
            eye.fieldOfView = s.Fov;
            bool land = current?.Land != null;
            focus.focusDistance.Override(land ? new Vector2(s.Distance, s.Height).magnitude : s.Distance + ActorZ);
            focus.aperture.Override(land ? 1f : 2.4f);          // 멀리서 내려다보는 만큼 더 열어야 앞뒤가 흐려진다
        }
    }

    /// <summary>카메라 자리.</summary>
    public struct StageShot
    {
        public float X, Z, Height, Distance, Pitch, Fov;

        /// <summary>화면이 기운 정도(도).</summary>
        public float Roll;

        /// <summary>인물을 축으로 옆으로 돈 정도(도). 0 이 정면이다. 배경은 앞에서 본 그림이라 <see cref="Otherworld"/> 안에서만 크게 돈다.</summary>
        public float Yaw;

        public static readonly StageShot Wide = new StageShot { X = 0f, Height = 3.7f, Distance = 11.2f, Pitch = 10f, Fov = 34f };

        /// <summary>대화 — 아래에 글상자가 깔리므로 인물을 화면 위쪽에 둔다.</summary>
        public static readonly StageShot Talk = new StageShot { X = 0f, Height = 2.3f, Distance = 8.0f, Pitch = 11.5f, Fov = 32f };
        public static readonly StageShot Battle = new StageShot { X = 0f, Height = 3.3f, Distance = 10.0f, Pitch = 11f, Fov = 33f };

        /// <summary>강한 절초 — 낮게 내려가 작은 인물과 그 뒤의 큰 얼굴을 한 화면에 담는다.</summary>
        public static readonly StageShot Gather = new StageShot { X = -0.9f, Height = 1.5f, Distance = 8.6f, Pitch = 3f, Fov = 33f };

        /// <summary>배경의 큰 얼굴을 가리지 않게 작은 인물을 왼쪽 아래에 둔다.</summary>
        public static readonly StageShot Corner = new StageShot { X = 1.6f, Height = 2.85f, Distance = 8.6f, Pitch = 3f, Fov = 33f };

        /// <summary>강한 절초의 칼이 떨어지는 자리.</summary>
        public static StageShot Strike(float x, float roll) => new StageShot { X = x * 0.85f, Height = 1.7f, Distance = 7.6f, Pitch = 4f, Fov = 34f, Roll = roll };

        /// <summary>한 점을 가운데 두고 돌아가며 본다. <paramref name="pitch"/> 가 음수면 올려다본다 — 땅이 없는 <see cref="Otherworld"/> 안에서만 쓴다.</summary>
        public static StageShot Orbit(Vector3 at, float yaw, float pitch, float distance, float roll = 0f, float fov = 34f) => new StageShot
        {
            X = at.x, Height = at.y + distance * Mathf.Tan(pitch * Mathf.Deg2Rad), Distance = distance, Pitch = pitch, Yaw = yaw, Roll = roll, Fov = fov,
        };

        /// <summary>등 뒤에서 — 앞에 큰 뒷모습이 서고 적은 오른쪽 멀리 작게 보인다.</summary>
        public static StageShot Shoulder(float foeX) => new StageShot { X = foeX - 1.9f, Height = 1.5f, Distance = 11.5f, Pitch = 2f, Fov = 34f };

        /// <summary>제 눈으로 — 아래쪽 앞에 두 손이 놓이고, 적은 그 너머 왼쪽 위에 선다.</summary>
        public static StageShot Eyes(float foeX) => new StageShot { X = foeX + 1.1f, Height = 1.5f, Distance = 8.2f, Pitch = 7.5f, Fov = 34f };

        public static StageShot CloseOn(float x) => new StageShot { X = x * 0.75f, Height = 1.9f, Distance = 6.0f, Pitch = 8f, Fov = 32f };

        public static StageShot Lerp(StageShot a, StageShot b, float t) => new StageShot
        {
            X = Mathf.Lerp(a.X, b.X, t), Z = Mathf.Lerp(a.Z, b.Z, t), Height = Mathf.Lerp(a.Height, b.Height, t), Distance = Mathf.Lerp(a.Distance, b.Distance, t),
            Yaw = Mathf.Lerp(a.Yaw, b.Yaw, t), Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t), Fov = Mathf.Lerp(a.Fov, b.Fov, t), Roll = Mathf.Lerp(a.Roll, b.Roll, t),
        };
    }
}
