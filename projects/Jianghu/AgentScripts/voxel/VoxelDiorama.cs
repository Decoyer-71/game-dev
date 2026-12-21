// ─────────────────────────────────────────────────────────────────────────────
// VoxelDiorama — 무협 연무장 배경을 복셀로 생성하고 HD-2D 룩으로 렌더한다
//
// 2026-12-21 작성. ⚠ 이것은 Unity 가 컴파일하는 프로젝트 소스가 아니다 —
// Unity CLI 가 Roslyn 스크립트로 실행하는 "빌더"다. 그래서 Assets/ 밖에 둔다
// (unity-pipeline 스킬 §4: Assets/ 안에 쓰면 쓸 때마다 도메인 리로드가 돈다).
//
// 실행:
//   export MSYS_NO_PATHCONV=1 UNITY_CLI_HOME=D:/Tools/unity
//   /d/Tools/unity/bin/unity.exe command script eval \
//       --file D:/GameDev/projects/Jianghu/AgentScripts/voxel/VoxelDiorama.cs --timeout 300
//   → AgentScripts/voxel/shot/ 에 PNG 8장. 에디터가 떠 있어야 한다(unity open . --until-ready).
//
// 전제: Assets/__Tmp3D/Renderer3D.asset 이 렌더러 목록의 인덱스 1 이고
//       그 PostProcessData 가 채워져 있어야 한다(acd.SetRenderer(1)).
//       비어 있으면 피사계심도가 조용히 안 걸린다 — 2026-12-20 에 밟았다.
//
// 설계 메모는 docs/concepts/hd2d-voxel-environment.md
// ─────────────────────────────────────────────────────────────────────────────

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

const int W = 1280, H = 720;
const float VOX = 0.125f;               // 복셀 한 칸 = 12.5cm → 캐릭터 1.85m = 약 15칸
const int SX = 150, SY = 60, SZ = 140;
const int ATLAS = 1024;
string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "AgentScripts", "voxel", "shot"));
Directory.CreateDirectory(outDir);
var sb = new StringBuilder();

byte[] cell = new byte[SX * SY * SZ];
int Idx(int x, int y, int z) => (x * SY + y) * SZ + z;
bool In(int x, int y, int z) => x >= 0 && y >= 0 && z >= 0 && x < SX && y < SY && z < SZ;
byte Get(int x, int y, int z) => In(x, y, z) ? cell[Idx(x, y, z)] : (byte)0;
void Set(int x, int y, int z, byte v) { if (In(x, y, z)) cell[Idx(x, y, z)] = v; }
void Box(int x0, int y0, int z0, int x1, int y1, int z1, byte v) {
    for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++) Set(x, y, z, v);
}
int Hash(int x, int y, int z) { unchecked { int h = (x*73856093) ^ (y*19349663) ^ (z*83492791); h ^= h >> 13; return h < 0 ? -h : h; } }
void Blob(int cx, int cy, int cz, float r, byte a, byte b) {
    int ri = Mathf.CeilToInt(r);
    for (int x = cx-ri; x <= cx+ri; x++) for (int y = cy-ri; y <= cy+ri; y++) for (int z = cz-ri; z <= cz+ri; z++) {
        float d = Mathf.Sqrt((x-cx)*(x-cx) + (y-cy)*(y-cy)*1.3f + (z-cz)*(z-cz));
        if (d > r) continue;
        if (d > r - 1.4f && Hash(x,y,z) % 5 < 2) continue;
        if (Get(x,y,z) != 0) continue;
        Set(x, y, z, (Hash(x,y,z) % 7 < 3) ? b : a);
    }
}

const byte C_ST1=1, C_ST2=2, C_RED=3, C_WD=4, C_TILE=5, C_TILE2=6,
           C_TRUNK=7, C_LF1=8, C_LF2=9, C_WALL=10, C_GRAN=11, C_GLOW=12, C_GOLD=13, C_MOSS=14;

// ---- 바닥: 1.25m 타일 + 군데군데 닳은 자리 ----
for (int x = 0; x < SX; x++) for (int z = 0; z < SZ; z++) {
    byte b = (((x/10) + (z/10)) % 2 == 0) ? C_ST1 : C_ST2;
    if (Hash(x,7,z) % 61 == 0) b = (b == C_ST1) ? C_ST2 : C_ST1;
    Set(x, 0, z, b);
}
// ---- 가운데 박석 길 + 가장자리 테 ----
for (int z = 0; z < 56; z++) for (int x = 67; x <= 82; x++)
    Set(x, 0, z, (((z/4) + (x/8)) % 2 == 0) ? C_GRAN : C_ST2);
for (int x = 0; x < SX; x++) { Set(x,0,0,C_GRAN); Set(x,0,1,C_GRAN); }
for (int z = 0; z < 56; z++) { Set(0,0,z,C_GRAN); Set(1,0,z,C_GRAN); Set(SX-1,0,z,C_GRAN); Set(SX-2,0,z,C_GRAN); }
// ---- 계단 3단 + 단 ----
Box(0, 1, 56, SX-1, 2, 61, C_GRAN);
Box(0, 1, 62, SX-1, 4, 67, C_GRAN);
Box(0, 1, 68, SX-1, 6, 73, C_GRAN);
Box(0, 1, 74, SX-1, 8, SZ-1, C_GRAN);
for (int x = 0; x < SX; x++) for (int z = 74; z < SZ; z++)
    Set(x, 8, z, (((x/10) + (z/10)) % 2 == 0) ? C_ST1 : C_ST2);

// ---- 기둥 4 + 초석 + 주두 ----
int[] px = { 32, 110 }; int[] pz = { 78, 116 };
foreach (int bx in px) foreach (int bz in pz) {
    Box(bx-2, 9, bz-2, bx+9, 11, bz+9, C_GRAN);
    Box(bx, 9, bz, bx+7, 40, bz+7, C_RED);
    Box(bx-1, 39, bz-1, bx+8, 40, bz+8, C_GOLD);
}
// ---- 창방·도리 ----
Box(28, 41, 78, 119, 44, 85, C_WD);
Box(28, 41, 116, 119, 44, 123, C_WD);
Box(32, 41, 78, 39, 44, 123, C_WD);
Box(110, 41, 78, 117, 44, 123, C_WD);
// ---- 난간 ----
for (int x = 0; x < SX; x += 1) { if (x % 12 < 2) Box(x, 9, 74, x+1, 13, 75, C_WD); }
Box(0, 13, 74, SX-1, 14, 75, C_WD);

// ---- 기와지붕 ----
for (int i = 0; i < 11; i++) {
    int y = 45 + i;
    Box(16 + 2*i, y, 68 + 2*i, 133 - 2*i, y, 131 - 2*i, (i % 2 == 0) ? C_TILE : C_TILE2);
}
Box(60, 56, 88, 89, 57, 111, C_TILE2);

// ---- 뒷벽 ----
Box(4, 1, 134, 145, 38, 139, C_WALL);
for (int x = 4; x <= 145; x += 23) Box(x, 1, 133, x+3, 38, 139, C_WD);
Box(4, 38, 133, 145, 40, 139, C_WD);
for (int x = 4; x <= 145; x++) for (int z = 132; z <= 133; z++)
    if (Hash(x,1,z) % 4 == 0) { Set(x,1,z,C_MOSS); if (Hash(x,2,z)%3==0) Set(x,2,z,C_MOSS); }

// ---- 전경 나무 2 ----
Box(24, 1, 14, 28, 26, 18, C_TRUNK);
Blob(26, 34, 16, 11f, C_LF1, C_LF2); Blob(18, 28, 12, 7.5f, C_LF1, C_LF2); Blob(34, 29, 21, 8f, C_LF1, C_LF2);
Box(120, 1, 6, 124, 24, 10, C_TRUNK);
Blob(122, 31, 8, 10f, C_LF1, C_LF2); Blob(130, 26, 13, 7f, C_LF1, C_LF2);

// ---- 전경 석등 2 ----
void StoneLantern(int c, int d) {
    Box(c-3, 1, d-3, c+3, 3, d+3, C_GRAN);
    Box(c-1, 4, d-1, c+1, 10, d+1, C_GRAN);
    Box(c-3, 11, d-3, c+3, 12, d+3, C_GRAN);
    Box(c-2, 13, d-2, c+2, 15, d+2, C_GLOW);
    Box(c-4, 16, d-4, c+4, 17, d+4, C_GRAN);
    Box(c-1, 18, d-1, c+1, 20, d+1, C_GRAN);
}
StoneLantern(52, 8); StoneLantern(99, 4);
// ---- 처마 등 ----
void HangLantern(int c, int d) {
    Box(c-1, 36, d-1, c+1, 41, d+1, C_WD);
    Box(c-2, 31, d-2, c+2, 35, d+2, C_GLOW);
    Box(c-3, 36, d-3, c+3, 36, d+3, C_RED);
}
HangLantern(45, 81); HangLantern(104, 81);

// ===== 면 테이블 (Unity 기본 큐브에서 감는 방향을 그대로 베껴 온다) =====
var cubeGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
var cm = cubeGo.GetComponent<MeshFilter>().sharedMesh;
var cvv = cm.vertices; var cnn = cm.normals; var ctt = cm.triangles;
UnityEngine.Object.DestroyImmediate(cubeGo);
var faceRaw = new Dictionary<Vector3Int, List<Vector3>>();
for (int t = 0; t < ctt.Length; t += 3) {
    var n = cnn[ctt[t]];
    var key = new Vector3Int(Mathf.RoundToInt(n.x), Mathf.RoundToInt(n.y), Mathf.RoundToInt(n.z));
    if (!faceRaw.TryGetValue(key, out var lst)) { lst = new List<Vector3>(); faceRaw[key] = lst; }
    for (int k = 0; k < 3; k++) lst.Add(cvv[ctt[t+k]] + new Vector3(0.5f,0.5f,0.5f));
}
var dirList = faceRaw.Keys.ToArray();
var quadPos = new Dictionary<Vector3Int, Vector3[]>();
var quadIdx = new Dictionary<Vector3Int, int[]>();
foreach (var d in dirList) {
    var lst = faceRaw[d]; var uq = new List<Vector3>(); var ix = new int[6];
    for (int i = 0; i < 6; i++) {
        int f = uq.FindIndex(p => (p - lst[i]).sqrMagnitude < 1e-6f);
        if (f < 0) { f = uq.Count; uq.Add(lst[i]); }
        ix[i] = f;
    }
    quadPos[d] = uq.ToArray(); quadIdx[d] = ix;
}

// ===== 팔레트 =====
var basec = new Color[15];
basec[C_ST1]=new Color(0.63f,0.61f,0.56f); basec[C_ST2]=new Color(0.50f,0.49f,0.46f);
basec[C_RED]=new Color(0.55f,0.14f,0.12f); basec[C_WD]=new Color(0.24f,0.16f,0.12f);
basec[C_TILE]=new Color(0.17f,0.19f,0.25f); basec[C_TILE2]=new Color(0.26f,0.29f,0.37f);
basec[C_TRUNK]=new Color(0.31f,0.22f,0.15f); basec[C_LF1]=new Color(0.11f,0.26f,0.16f);
basec[C_LF2]=new Color(0.21f,0.41f,0.22f); basec[C_WALL]=new Color(0.80f,0.78f,0.72f);
basec[C_GRAN]=new Color(0.45f,0.45f,0.47f); basec[C_GOLD]=new Color(0.72f,0.57f,0.22f);
basec[C_MOSS]=new Color(0.24f,0.34f,0.19f);

// 방향별 명암 — 복셀 아트가 복셀로 읽히는 가장 큰 요인
float DirTint(Vector3Int d) {
    if (d.y > 0) return 1.00f;
    if (d.y < 0) return 0.62f;
    if (d.x != 0) return 0.88f;
    return 0.78f;
}
// 면 단위 앰비언트 오클루전 — 틈이 어두워져야 칸이 보인다
float FaceAo(int x, int y, int z, Vector3Int d) {
    int ax = d.x != 0 ? 0 : 1, ay = d.x != 0 ? 1 : (d.y != 0 ? 0 : 1), az = d.z != 0 ? 0 : (d.y != 0 ? 1 : 0);
    Vector3Int a, b;
    if (d.x != 0) { a = new Vector3Int(0,1,0); b = new Vector3Int(0,0,1); }
    else if (d.y != 0) { a = new Vector3Int(1,0,0); b = new Vector3Int(0,0,1); }
    else { a = new Vector3Int(1,0,0); b = new Vector3Int(0,1,0); }
    int px = x + d.x, py = y + d.y, pz = z + d.z, k = 0;
    for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) {
        if (i == 0 && j == 0) continue;
        if (Get(px + a.x*i + b.x*j, py + a.y*i + b.y*j, pz + a.z*i + b.z*j) != 0) k++;
    }
    return 1f - 0.058f * k;
}

// ===== 메시 =====
var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>();
var triLit = new List<int>(); var triGlow = new List<int>();
var atlas = new Color32[ATLAS * ATLAS];
int faceId = 0, faceCount = 0;
for (int x = 0; x < SX; x++) for (int y = 0; y < SY; y++) for (int z = 0; z < SZ; z++) {
    byte v = cell[Idx(x,y,z)];
    if (v == 0) continue;
    foreach (var d in dirList) {
        if (d.y < 0 && y == 0) continue;
        if (Get(x+d.x, y+d.y, z+d.z) != 0) continue;
        var qp = quadPos[d]; var qi = quadIdx[d];
        int baseI = verts.Count;
        var nrm = new Vector3(d.x, d.y, d.z);
        Vector2 uv = Vector2.zero;
        if (v != C_GLOW) {
            var c = basec[v];
            float jit = 1f + ((Hash(x,y,z) % 11) - 5) * 0.0075f;      // 칸마다 미세한 색차
            float f = DirTint(d) * FaceAo(x,y,z,d) * jit;
            atlas[faceId] = new Color(Mathf.Clamp01(c.r*f), Mathf.Clamp01(c.g*f), Mathf.Clamp01(c.b*f), 1f);
            uv = new Vector2((faceId % ATLAS + 0.5f) / ATLAS, (faceId / ATLAS + 0.5f) / ATLAS);
            faceId++;
        }
        for (int k = 0; k < qp.Length; k++) {
            verts.Add((new Vector3(x,y,z) + qp[k]) * VOX); norms.Add(nrm); uvs.Add(uv);
        }
        var dst = (v == C_GLOW) ? triGlow : triLit;
        for (int k = 0; k < 6; k++) dst.Add(baseI + qi[k]);
        faceCount++;
    }
}
sb.AppendLine("면 " + faceCount + " (아틀라스 " + faceId + "/" + (ATLAS*ATLAS) + ") · 정점 " + verts.Count);
if (faceId > ATLAS*ATLAS) { return "아틀라스 초과 " + faceId; }

var tex = new Texture2D(ATLAS, ATLAS, TextureFormat.RGBA32, false, false);
tex.SetPixels32(atlas); tex.Apply(false, false);
tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp;

var mesh = new Mesh(); mesh.indexFormat = IndexFormat.UInt32;
mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs);
mesh.subMeshCount = 2;
mesh.SetTriangles(triLit, 0); mesh.SetTriangles(triGlow, 1);
mesh.RecalculateBounds();

// ===== 씬 =====
var litSh = Shader.Find("Universal Render Pipeline/Lit");
var unlitSh = Shader.Find("Universal Render Pipeline/Unlit");
var hidden = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
    .Where(r => r.enabled && r.gameObject.scene.IsValid()).ToArray();
foreach (var r in hidden) r.enabled = false;
var root = new GameObject("__Voxel");

var matLit = new Material(litSh);
matLit.SetTexture("_BaseMap", tex); matLit.SetColor("_BaseColor", Color.white);
matLit.SetFloat("_Smoothness", 0.04f); matLit.SetFloat("_Metallic", 0f);
var matGlow = new Material(unlitSh); matGlow.SetColor("_BaseColor", new Color(2.3f, 1.35f, 0.58f));

var go = new GameObject("VoxelSet"); go.transform.SetParent(root.transform);
go.transform.position = new Vector3(-SX * VOX * 0.5f, 0, -3.4f);
go.AddComponent<MeshFilter>().sharedMesh = mesh;
var mr = go.AddComponent<MeshRenderer>();
mr.sharedMaterials = new[] { matLit, matGlow };
mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;

float WX(int vx) => (vx - SX * 0.5f) * VOX;
float WZ(int vz) => vz * VOX - 3.4f;
void PointAt(float wx, float wy, float wz, float inten, float range) {
    var lg = new GameObject("L"); lg.transform.SetParent(root.transform);
    lg.transform.position = new Vector3(wx, wy, wz);
    var pl = lg.AddComponent<Light>(); pl.type = LightType.Point;
    pl.color = new Color(1f, 0.72f, 0.40f); pl.intensity = inten; pl.range = range;
}
PointAt(WX(52), 1.8f, WZ(8), 3.2f, 6f);
PointAt(WX(99), 1.8f, WZ(4), 3.2f, 6f);
PointAt(WX(45), 4.2f, WZ(81), 4.5f, 8f);
PointAt(WX(104), 4.2f, WZ(81), 4.5f, 8f);

var charTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Characters/JeongpaSwordsman.png");
GameObject Billboard(Vector3 pos, float height, bool flip) {
    var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.transform.SetParent(root.transform);
    UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
    float aspect = charTex == null ? 0.6f : (float)charTex.width / charTex.height;
    g.transform.localScale = new Vector3(height * aspect * (flip ? -1 : 1), height, 1);
    g.transform.position = pos + new Vector3(0, height * 0.5f, 0);
    var m = new Material(unlitSh);
    if (charTex != null) m.SetTexture("_BaseMap", charTex);
    m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
    m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
    m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    m.SetFloat("_ZWrite", 1); m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", 0.35f);
    m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = 2450;
    g.GetComponent<Renderer>().sharedMaterial = m;
    return g;
}
var heroA = Billboard(new Vector3(-1.7f, 0.125f, -0.6f), 1.85f, false);
var heroB = Billboard(new Vector3( 1.9f, 0.125f, 1.0f), 1.85f, true);

var sunGo = new GameObject("Sun"); sunGo.transform.SetParent(root.transform);
var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional;
sun.shadows = LightShadows.Soft;
QualitySettings.shadowDistance = 60f;
var fillGo = new GameObject("Fill"); fillGo.transform.SetParent(root.transform);
var fill = fillGo.AddComponent<Light>(); fill.type = LightType.Directional; fill.shadows = LightShadows.None;
fillGo.transform.rotation = Quaternion.Euler(18f, 196f, 0);
RenderSettings.ambientMode = AmbientMode.Trilight;
var skyMat = new Material(Shader.Find("Skybox/Procedural"));
RenderSettings.skybox = skyMat;
var lanterns = root.GetComponentsInChildren<Light>().Where(l => l.type == LightType.Point).ToArray();

void MoodDay() {
    sun.color = new Color(1f,0.96f,0.88f); sun.intensity = 1.5f; sun.shadowStrength = 0.45f;
    sunGo.transform.rotation = Quaternion.Euler(44f, 26f, 0);
    fill.color = new Color(0.68f,0.78f,1f); fill.intensity = 1.05f;
    RenderSettings.ambientSkyColor = new Color(0.56f,0.62f,0.74f);
    RenderSettings.ambientEquatorColor = new Color(0.44f,0.45f,0.48f);
    RenderSettings.ambientGroundColor = new Color(0.24f,0.23f,0.22f);
    skyMat.SetFloat("_AtmosphereThickness", 0.85f); skyMat.SetFloat("_Exposure", 1.0f);
    skyMat.SetColor("_SkyTint", new Color(0.52f,0.62f,0.78f));
    skyMat.SetColor("_GroundColor", new Color(0.30f,0.30f,0.32f));
    foreach (var l in lanterns) l.intensity = 1.1f;
    matGlow.SetColor("_BaseColor", new Color(1.5f,1.1f,0.62f));
}
void MoodDusk() {
    sun.color = new Color(1f,0.70f,0.44f); sun.intensity = 0.95f; sun.shadowStrength = 0.40f;
    sunGo.transform.rotation = Quaternion.Euler(14f, 34f, 0);
    fill.color = new Color(0.46f,0.56f,0.86f); fill.intensity = 0.55f;
    RenderSettings.ambientSkyColor = new Color(0.34f,0.37f,0.50f);
    RenderSettings.ambientEquatorColor = new Color(0.28f,0.27f,0.31f);
    RenderSettings.ambientGroundColor = new Color(0.15f,0.14f,0.16f);
    skyMat.SetFloat("_AtmosphereThickness", 1.65f); skyMat.SetFloat("_Exposure", 0.80f);
    skyMat.SetColor("_SkyTint", new Color(0.62f,0.42f,0.40f));
    skyMat.SetColor("_GroundColor", new Color(0.16f,0.15f,0.18f));
    foreach (var l in lanterns) l.intensity = 5.5f;
    matGlow.SetColor("_BaseColor", new Color(3.0f,1.8f,0.75f));
}

var camGo = new GameObject("Cam"); camGo.transform.SetParent(root.transform);
var cam = camGo.AddComponent<Camera>();
cam.fieldOfView = 34f;
cam.nearClipPlane = 0.3f; cam.farClipPlane = 300f;
cam.clearFlags = CameraClearFlags.Skybox;
var acd = cam.GetUniversalAdditionalCameraData();
acd.SetRenderer(1);
acd.renderPostProcessing = true; acd.volumeLayerMask = ~0;
acd.requiresDepthOption = CameraOverrideOption.On; acd.requiresDepthTexture = true;

var volGo = new GameObject("Vol"); volGo.transform.SetParent(root.transform);
var vol = volGo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 900;
var prof = ScriptableObject.CreateInstance<VolumeProfile>(); vol.sharedProfile = prof;
var tm = prof.Add<Tonemapping>(true);
tm.mode.overrideState = true; tm.mode.value = TonemappingMode.ACES;
var ca = prof.Add<ColorAdjustments>(true);
ca.postExposure.overrideState = true; ca.postExposure.value = 0.52f;
ca.contrast.overrideState = true; ca.contrast.value = 8f;
ca.saturation.overrideState = true; ca.saturation.value = 12f;
var bl = prof.Add<Bloom>(true);
bl.threshold.overrideState = true; bl.threshold.value = 1.05f;
bl.intensity.overrideState = true; bl.intensity.value = 0.85f;
bl.scatter.overrideState = true; bl.scatter.value = 0.70f;
var vg = prof.Add<Vignette>(true);
vg.intensity.overrideState = true; vg.intensity.value = 0.26f;
vg.smoothness.overrideState = true; vg.smoothness.value = 0.55f;
var dof = prof.Add<DepthOfField>(true);
dof.mode.overrideState = true; dof.mode.value = DepthOfFieldMode.Bokeh;
dof.focusDistance.overrideState = true; dof.focusDistance.value = 10.5f;
dof.aperture.overrideState = true; dof.aperture.value = 2.2f;
dof.focalLength.overrideState = true; dof.focalLength.value = 150f;

var rt = new RenderTexture(W, H, 24, RenderTextureFormat.DefaultHDR);
cam.targetTexture = rt;
void Shot(string tag) {
    cam.Render();
    var prev = RenderTexture.active; RenderTexture.active = rt;
    var t2 = new Texture2D(W, H, TextureFormat.RGBA32, false);
    t2.ReadPixels(new Rect(0,0,W,H), 0, 0); t2.Apply(); RenderTexture.active = prev;
    File.WriteAllBytes(Path.Combine(outDir, tag + ".png"), t2.EncodeToPNG());
    UnityEngine.Object.DestroyImmediate(t2);
    sb.AppendLine("  " + tag);
}
void Cam(float y, float z, float pitch, float fov, float focus) {
    cam.transform.position = new Vector3(0, y, z);
    cam.transform.rotation = Quaternion.Euler(pitch, 0, 0);
    cam.fieldOfView = fov; dof.focusDistance.value = focus;
}

void Pose(float s) {
    heroA.transform.localScale = new Vector3(1.85f*s*((float)charTex.width/charTex.height), 1.85f*s, 1);
    heroB.transform.localScale = new Vector3(-1.85f*s*((float)charTex.width/charTex.height), 1.85f*s, 1);
    heroA.transform.position = new Vector3(-1.7f, 0.125f + 1.85f*s*0.5f, -0.6f);
    heroB.transform.position = new Vector3( 1.9f, 0.125f + 1.85f*s*0.5f, 1.0f);
}

// 1. 후처리 없는 날것 — 복셀 형태 자체
MoodDay(); Pose(1f); Cam(4.0f, -11.5f, 9f, 37f, 12.5f);
tm.active = ca.active = bl.active = vg.active = dof.active = false;
Shot("W1_raw_nopost");
// 2. 낮 + 전체 후처리
tm.active = ca.active = bl.active = vg.active = dof.active = true;
Shot("W2_day");
// 3. 낮 · 전투 축척
Pose(0.6f); Shot("W3_day_battle");
// 4. 낮 · 부감
Pose(1f); Cam(8.5f, -16.5f, 14f, 40f, 19f); Shot("W4_day_wide");
// 5. 저녁 — 등불이 일하는 시간
MoodDusk(); Cam(4.0f, -11.5f, 9f, 37f, 12.5f); Shot("W5_dusk");
// 6. 저녁 · 전투 축척
Pose(0.6f); Shot("W6_dusk_battle");
// 7. 저녁 · 근접 — 복셀 질감 확인
Pose(1f); Cam(1.9f, -5.4f, 5f, 36f, 6.6f); Shot("W7_dusk_close");
// 8. 저녁 · 부감
Cam(8.5f, -16.5f, 14f, 40f, 19f); Shot("W8_dusk_wide");

cam.targetTexture = null;
UnityEngine.Object.DestroyImmediate(rt);
UnityEngine.Object.DestroyImmediate(root);
foreach (var r in hidden) if (r != null) r.enabled = true;
return sb.ToString();
