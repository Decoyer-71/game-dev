using System.Collections;
using System.Collections.Generic;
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

        /// <summary><see cref="UniversalRenderPipelineAsset"/> 의 렌더러 목록에서 3D 렌더러의 자리.</summary>
        private const int Renderer3DIndex = 1;

        private sealed class Built
        {
            public GameObject Root;
            public StageSet Set;
        }

        private readonly Dictionary<string, Built> built = new Dictionary<string, Built>();
        private readonly List<DotActor> actors = new List<DotActor>();

        private Camera eye;
        private Light sun, fill;
        private ColorAdjustments grade;
        private DepthOfField focus;
        private Built current;
        private GameObject weather;

        private StageShot shot = StageShot.Wide, from = StageShot.Wide;
        private float shotClock = 1f, shotSeconds = 1f;
        private float shake;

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
            eye.nearClipPlane = 0.3f;
            eye.farClipPlane = 120f;
            eye.clearFlags = CameraClearFlags.SolidColor;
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
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.30f);
            vignette.smoothness.Override(0.55f);
            focus = profile.Add<DepthOfField>(true);
            focus.mode.Override(DepthOfFieldMode.Bokeh);
            focus.aperture.Override(2.4f);
            focus.focalLength.Override(130f);
            ApplyShot(shot);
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
            if (StageName == stageName) return;
            if (current != null) current.Root.SetActive(false);
            if (!built.TryGetValue(stageName, out current)) built[stageName] = current = Construct(stageName);
            current.Root.SetActive(true);
            StageName = stageName;
            ApplyMood(current.Set.Mood);
        }

        private Built Construct(string stageName)
        {
            StageSet set = StageRecipes.Build(stageName);
            var root = new GameObject("Set " + stageName);
            root.transform.SetParent(transform, false);

            if (set.Painted != null)
            {
                set.Painted.Raise(root.transform);
                return new Built { Root = root, Set = set };
            }

            Mesh mesh = set.Canvas.BuildMesh(out Texture2D colors, out Color[] glows);
            var materials = new Material[1 + glows.Length];
            materials[0] = new Material(Resources.Load<Material>("Stage/Voxel"));
            materials[0].SetTexture("_BaseMap", colors);
            for (int i = 0; i < glows.Length; i++)
            {
                materials[i + 1] = new Material(Resources.Load<Material>("Stage/Glow"));
                materials[i + 1].SetVector("_BaseColor", glows[i]);   // SetColor 는 1 을 넘는 색을 거듭제곱해 누렇게 만든다
            }

            var body = new GameObject("Voxels", typeof(MeshFilter), typeof(MeshRenderer));
            body.transform.SetParent(root.transform, false);
            body.transform.position = set.Canvas.World(0, 0, 0);
            body.GetComponent<MeshFilter>().sharedMesh = mesh;
            body.GetComponent<MeshRenderer>().sharedMaterials = materials;

            foreach ((Vector3 at, Color color, float intensity, float range) in set.Canvas.Lights)
            {
                var lampGo = new GameObject("Lamp");
                lampGo.transform.SetParent(root.transform, false);
                lampGo.transform.position = at;
                var lamp = lampGo.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.color = color;
                lamp.intensity = intensity;
                lamp.range = range;
                lampGo.AddComponent<LampFlicker>();
            }
            return new Built { Root = root, Set = set };
        }

        private void ApplyMood(StageMood mood)
        {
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
            if (weather != null) Destroy(weather);
            weather = StageWeatherMaker.Make(mood.Weather, transform);
        }

        /// <summary>그 자리의 땅 높이. 나루의 마루처럼 바닥이 높은 곳에서도 발이 묻히지 않는다.</summary>
        private float GroundAt(float x, float z)
        {
            VoxelCanvas c = current.Set.Canvas;
            if (c == null) return 0f;
            int vx = Mathf.RoundToInt(x / VoxelCanvas.Voxel + c.Width * 0.5f), vz = Mathf.RoundToInt((z - VoxelCanvas.FrontZ) / VoxelCanvas.Voxel);
            int y = 0;
            while (y < 6 && c.Get(vx, y, vz) != 0) y++;
            return y * VoxelCanvas.Voxel;
        }

        // ─────────────── 인물 ───────────────

        public DotActor Enter(string look, float x, bool facingRight, float depth = 0f, float scale = 1f)
        {
            float z = ActorZ + depth;
            DotActor actor = DotActor.Create(transform, look, new Vector3(x, GroundAt(x, z), z), facingRight, scale);
            actor.Mirrored = current.Set.Painted != null && current.Set.Painted.Wet > 0f;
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

        public void Shake(float amount) => shake = Mathf.Max(shake, amount);

        /// <summary>색을 빼고 어둡게 — 시간이 멈춘 순간에 쓴다. 0 이면 평소.</summary>
        public IEnumerator Mute(float amount, float seconds)
        {
            float fromSat = grade.saturation.value, toSat = Mathf.Lerp(12f, -72f, amount);
            float fromExp = grade.postExposure.value, toExp = current.Set.Mood.Exposure - amount * 0.85f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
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
            shotClock = Mathf.Min(shotSeconds, shotClock + Time.unscaledDeltaTime);
            ApplyShot(Current());

            // 가만히 있어도 살아 있도록 아주 조금 흔들린다.
            float t = Time.unscaledTime;
            eye.transform.position += new Vector3(Mathf.Sin(t * 0.31f) * 0.06f, Mathf.Sin(t * 0.23f) * 0.03f, 0f);
            if (shake > 0f)
            {
                eye.transform.position += (Vector3)(Random.insideUnitCircle * shake);
                shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 0.9f);
            }
        }

        private void ApplyShot(StageShot s)
        {
            float pull = current != null ? current.Set.Pull : 1f;
            s.Height += s.Distance * (pull - 1f) * Mathf.Tan(s.Pitch * Mathf.Deg2Rad);   // 물러난 만큼 올라가 같은 곳을 본다
            s.Distance *= pull;
            eye.transform.position = new Vector3(s.X, s.Height, -s.Distance);
            eye.transform.rotation = Quaternion.Euler(s.Pitch, 0f, 0f);
            eye.fieldOfView = s.Fov;
            focus.focusDistance.Override(s.Distance + ActorZ);
        }
    }

    /// <summary>카메라 자리.</summary>
    public struct StageShot
    {
        public float X, Height, Distance, Pitch, Fov;

        public static readonly StageShot Wide = new StageShot { X = 0f, Height = 3.7f, Distance = 11.2f, Pitch = 10f, Fov = 34f };

        /// <summary>대화 — 아래에 글상자가 깔리므로 인물을 화면 위쪽에 둔다.</summary>
        public static readonly StageShot Talk = new StageShot { X = 0f, Height = 2.3f, Distance = 8.0f, Pitch = 11.5f, Fov = 32f };
        public static readonly StageShot Battle = new StageShot { X = 0f, Height = 3.3f, Distance = 10.0f, Pitch = 11f, Fov = 33f };

        public static StageShot CloseOn(float x) => new StageShot { X = x * 0.75f, Height = 1.9f, Distance = 6.0f, Pitch = 8f, Fov = 32f };

        public static StageShot Lerp(StageShot a, StageShot b, float t) => new StageShot
        {
            X = Mathf.Lerp(a.X, b.X, t), Height = Mathf.Lerp(a.Height, b.Height, t), Distance = Mathf.Lerp(a.Distance, b.Distance, t),
            Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t), Fov = Mathf.Lerp(a.Fov, b.Fov, t),
        };
    }
}
