// 3D 인물을 낮은 해상도로 구워 도트 시트로 만든다 (데드 셀즈가 쓴 방식).
//
// 실행:  unity command script run --file AgentScripts/dots/BakeDots.cs --entry BakeDots.Run --args '["*"]'
//        '["산적"]' 처럼 이름을 주면 그 하나만 굽는다.
// 결과:  Assets/Resources/Dots/<모습>.png — 가로 FramesPerRow 칸, 세로는 Motions 순서(위에서부터)
//        Assets/Resources/Dots/<모습>_얼굴.png — 대화용 상반신
//
// 새 인물은 Looks 에 한 줄 더하면 된다. 크레딧은 들지 않는다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class BakeDots
{
    const int CellW = 128, CellH = 88, Super = 5, FramesPerRow = 12, PaletteSize = 26;
    const float PixelsPerMeter = 28f, FootMargin = 6f;      // 발밑 여백(px)
    const int FaceSize = 144;
    const string Art = "Assets/Art/Characters3D/";

    // 이름 · 파일 · 시작 · 끝(초) · 칸 수
    static readonly (string name, string file, float from, float to, int frames)[] Motions =
    {
        ("대기", "Jeongpa3D_Stance.glb", 0f, 1.62f, 10),
        ("베기", "Jeongpa3D_Slash.glb", 0.10f, 1.35f, 12),
        ("찌르기", "Jeongpa3D_Thrust.glb", 0.15f, 1.60f, 12),
        ("피격", "Jeongpa3D_Hit.glb", 0.0f, 1.0f, 8),
        ("도약", "Jeongpa3D_BackJump.glb", 0.05f, 0.92f, 8),
        ("서기", "Jeongpa3D_Stance.glb", 0f, 0f, 6),        // 동작 파일이 없어 뼈를 직접 내려 세운다. 칼은 들지 않는다
    };

    class Look
    {
        public string Name;
        public Color Robe = Color.white; public float RobeMix;      // 옷 색을 얼마나 덮는가
        public Color Hair = Color.black; public float HairMix;
        public string Weapon = "검";                                // 검 · 도 · 창 · 단검 · 없음
        public string Head = "";                                    // 삿갓 · 두건 · 송낙 · 비녀 · 관
        public Color HeadColor = Color.white;
        public string Body = "";                                    // 견갑 · 망토
        public Color BodyColor = Color.white;
        public Vector3 Scale = Vector3.one;
        public Color Skin = Color.white;                            // 살색에 곱한다
    }

    static Color C(int rgb) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f); }

    static readonly Look[] Looks =
    {
        new Look { Name = "주인공", Robe = C(0x4A6FA5), RobeMix = 0.55f },
        new Look { Name = "노검객", Robe = C(0x8A8578), RobeMix = 0.75f, Hair = C(0xD8D8D8), HairMix = 0.9f, Weapon = "없음" },
        new Look { Name = "산적", Robe = C(0x7A4B2A), RobeMix = 0.85f, Weapon = "도", Head = "두건", HeadColor = C(0xB03A2E), Skin = C(0xE0B090) },
        new Look { Name = "산적창", Robe = C(0x5E5A34), RobeMix = 0.85f, Weapon = "창", Head = "두건", HeadColor = C(0x3C4F2E), Skin = C(0xE0B090) },
        new Look { Name = "산채주", Robe = C(0x3A2A2A), RobeMix = 0.9f, Weapon = "대도", Body = "견갑", BodyColor = C(0x8B5A2B), Scale = new Vector3(1.28f, 1.12f, 1.28f), Skin = C(0xD8A080) },
        new Look { Name = "자객", Robe = C(0x2B2440), RobeMix = 0.92f, Weapon = "검", Head = "삿갓", HeadColor = C(0x9A8458), Body = "망토", BodyColor = C(0x5A1F3A), Scale = new Vector3(0.92f, 0.96f, 0.92f) },
        new Look { Name = "비구니", Robe = C(0x9C9488), RobeMix = 0.85f, Weapon = "없음", Head = "송낙", HeadColor = C(0x8C8A92), Scale = new Vector3(0.95f, 0.86f, 0.95f) },
        new Look { Name = "상단처녀", Robe = C(0xC8607A), RobeMix = 0.8f, Weapon = "없음", Head = "비녀", HeadColor = C(0xE8C860), Scale = new Vector3(0.88f, 0.92f, 0.88f) },
        new Look { Name = "상단주인", Robe = C(0x4E6B4A), RobeMix = 0.85f, Weapon = "없음", Hair = C(0x9A9A9A), HairMix = 0.6f, Head = "관", HeadColor = C(0x2A2A30), Scale = new Vector3(1.12f, 0.95f, 1.12f) },
        new Look { Name = "객잔주인", Robe = C(0xA8905C), RobeMix = 0.85f, Weapon = "없음", Head = "두건", HeadColor = C(0xE0DCCB), Scale = new Vector3(1.15f, 0.92f, 1.15f) },
        new Look { Name = "소년", Robe = C(0xB08040), RobeMix = 0.85f, Weapon = "없음", Scale = new Vector3(0.80f, 0.68f, 0.80f) },
    };

    public static string Run(string which)
    {
        var log = new StringBuilder();
        Directory.CreateDirectory("Assets/Resources/Dots");
        foreach (Look look in Looks)
        {
            if (which != "*" && which != look.Name) continue;
            log.AppendLine(Bake(look));
        }
        AssetDatabase.Refresh();
        foreach (Look look in Looks)
        {
            if (which != "*" && which != look.Name) continue;
            foreach (string suffix in new[] { "", "_얼굴" }) Import("Assets/Resources/Dots/" + look.Name + suffix + ".png");
        }
        return log.ToString();
    }

    static void Import(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = 4096;
        importer.SaveAndReimport();
    }

    static string Bake(Look look)
    {
        var root = new GameObject("__Bake");
        const int Layer = 31;
        try
        {
            Material material = BodyMaterial(look);

            var camGo = new GameObject("Cam"); camGo.transform.SetParent(root.transform);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.cullingMask = 1 << Layer; cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0); cam.nearClipPlane = 0.1f; cam.farClipPlane = 40f; cam.enabled = false;
            var data = cam.GetUniversalAdditionalCameraData();
            data.SetRenderer(1); data.renderPostProcessing = false; data.renderShadows = false;

            var sunGo = new GameObject("Sun"); sunGo.transform.SetParent(root.transform);
            var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.25f; sun.cullingMask = 1 << Layer;
            sunGo.transform.rotation = Quaternion.Euler(42f, 35f, 0f);
            var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l != sun && l.enabled).ToArray();
            foreach (var l in lights) l.enabled = false;

            var cells = new Dictionary<int, Color[]>();
            Color[] face = null;
            for (int m = 0; m < Motions.Length; m++)
            {
                var motion = Motions[m];
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Art + motion.file);
                var clip = AssetDatabase.LoadAllAssetsAtPath(Art + motion.file).OfType<AnimationClip>().First();
                var body = (GameObject)UnityEngine.Object.Instantiate(prefab, root.transform);
                // 앞(+Z)을 화면 오른쪽으로 돌리되 얼굴이 조금 보이게 한다.
                var turn = new GameObject("Turn"); turn.transform.SetParent(root.transform);
                body.transform.SetParent(turn.transform, false);
                turn.transform.localScale = look.Scale;
                foreach (var smr in body.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    smr.sharedMaterial = material; smr.forceMatrixRecalculationPerRender = true; smr.updateWhenOffscreen = true;
                }
                bool standing = motion.name == "서기";
                if (!standing) clip.SampleAnimation(body, 0f);
                Dress(look, body.transform, !standing);
                if (standing) { ArmsDown(body.transform); }
                Transform breath = Bone(body.transform, "Spine02");
                Vector3 breathAt = breath.localPosition;
                foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;

                Transform hips = Bone(body.transform, "Hips");
                for (int f = 0; f < motion.frames; f++)
                {
                    float time = Mathf.Lerp(motion.from, motion.to, motion.name == "대기" ? f / (float)motion.frames : f / (float)(motion.frames - 1));
                    turn.transform.rotation = Quaternion.identity;
                    if (standing) breath.localPosition = breathAt * (1f + 0.10f * Mathf.Sin(f / (float)motion.frames * Mathf.PI * 2f));
                    else clip.SampleAnimation(body, Mathf.Min(time, clip.length));
                    turn.transform.rotation = Quaternion.Euler(0f, 118f, 0f);
                    Vector3 at = hips.position;
                    cam.orthographicSize = CellH / PixelsPerMeter * 0.5f;
                    float midY = (CellH * 0.5f - FootMargin) / PixelsPerMeter;
                    cam.transform.position = new Vector3(at.x, midY, at.z - 12f);
                    cam.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                    cells[m * FramesPerRow + f] = Shoot(cam, CellW, CellH, Super);

                    if (standing && f == 0)
                    {
                        turn.transform.rotation = Quaternion.Euler(0f, 150f, 0f);
                        Transform head = Bone(body.transform, "Head");
                        cam.orthographicSize = 0.36f * look.Scale.y;
                        cam.transform.position = new Vector3(head.position.x, head.position.y + 0.02f, head.position.z - 12f);
                        // 도형으로 덧댄 소품은 멀리서만 옷으로 보인다. 얼굴을 찍을 때는 치운다.
                        var props = body.GetComponentsInChildren<Renderer>().Where(x => x.name == FarOnly).ToArray();
                        foreach (var x in props) x.enabled = false;
                        face = Shoot(cam, FaceSize, FaceSize, 4);
                        foreach (var x in props) x.enabled = true;
                    }
                }
                UnityEngine.Object.DestroyImmediate(turn);
            }
            foreach (var l in lights) if (l != null) l.enabled = true;

            int w = CellW * FramesPerRow, h = CellH * Motions.Length;
            var sheet = new Color[w * h];
            Color[] palette = Palette(cells.Values);
            foreach (var pair in cells)
            {
                Color[] done = Outline(Snap(pair.Value, palette), CellW, CellH);
                int col = pair.Key % FramesPerRow, row = pair.Key / FramesPerRow;
                for (int y = 0; y < CellH; y++)
                    Array.Copy(done, y * CellW, sheet, ((Motions.Length - 1 - row) * CellH + y) * w + col * CellW, CellW);
            }
            Save(sheet, w, h, look.Name);
            Save(Outline(Snap(face, Palette(new[] { face })), FaceSize, FaceSize), FaceSize, FaceSize, look.Name + "_얼굴");
            return look.Name + " " + w + "x" + h;
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    // ─────────────── 옷과 무기 ───────────────

    static Material BodyMaterial(Look look)
    {
        var source = AssetDatabase.LoadAllAssetsAtPath(Art + "Jeongpa3D_Stance.glb").OfType<Texture2D>().First();
        var rt = RenderTexture.GetTemporary(1024, 1024, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(source, rt);
        RenderTexture.active = rt;
        var tex = new Texture2D(1024, 1024, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0);
        RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt);

        Color[] px = tex.GetPixels();
        for (int i = 0; i < px.Length; i++)
        {
            Color.RGBToHSV(px[i], out float hue, out float sat, out float val);
            bool skin = hue > 0.015f && hue < 0.12f && sat > 0.22f && sat < 0.72f && val > 0.45f;
            if (skin) { px[i] = px[i] * look.Skin; continue; }
            if (val < 0.27f) { px[i] = Color.Lerp(px[i], look.Hair * (0.55f + val * 1.6f), look.HairMix); continue; }
            px[i] = Color.Lerp(px[i], look.Robe * (0.35f + val * 0.95f), look.RobeMix);
        }
        tex.SetPixels(px); tex.Apply();
        return Toon(tex, Color.white);
    }

    static Material Toon(Texture tex, Color color)
    {
        var mat = new Material(Shader.Find("Jianghu/Toon"));
        if (tex != null) mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_OutlineWidth", 0f); mat.SetFloat("_RimStrength", 0.35f); mat.SetFloat("_ShadowStrength", 0.62f); mat.SetFloat("_AmbientLift", 0.18f);
        return mat;
    }

    static Transform Bone(Transform root, string name)
    {
        return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name)
            ?? throw new Exception("뼈가 없다: " + name + " — " + string.Join(",", root.GetComponentsInChildren<Transform>(true).Select(t => t.name)));
    }

    const string FarOnly = "멀리서만";

    static void Part(PrimitiveType type, Transform bone, Color color, Vector3 worldOffset, Vector3 worldSize, Vector3 euler, bool far = true)
    {
        var go = GameObject.CreatePrimitive(type);
        if (far) go.name = FarOnly;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = Toon(null, color);
        go.transform.position = bone.position + worldOffset; go.transform.rotation = Quaternion.Euler(euler); go.transform.localScale = worldSize;
        go.transform.SetParent(bone, true);
    }

    /// 묶인 자세(팔 벌림)에서 팔을 늘어뜨린다.
    static void ArmsDown(Transform body)
    {
        foreach (string side in new[] { "Left", "Right" })
        {
            Transform arm = Bone(body, side + "Arm"), fore = Bone(body, side + "ForeArm"), hand = Bone(body, side + "Hand");
            float out_ = Mathf.Sign((fore.position - arm.position).x);
            arm.rotation = Quaternion.FromToRotation(fore.position - arm.position, new Vector3(out_ * 0.24f, -1f, -0.04f)) * arm.rotation;
            fore.rotation = Quaternion.FromToRotation(hand.position - fore.position, new Vector3(out_ * 0.02f, -1f, 0.32f)) * fore.rotation;
        }
    }

    static void Dress(Look look, Transform body, bool armed)
    {
        // 머리는 자세에 따라 기울어 있다. 머리뼈의 축(정수리·이마 방향)을 재서 거기에 맞춘다.
        Transform head = Bone(body, "Head");
        Vector3 up = Bone(body, "head_end").position - head.position;
        float size = up.magnitude; up /= size;
        Vector3 front = Vector3.ProjectOnPlane(Bone(body, "headfront").position - head.position, up).normalized;
        Quaternion pose = Quaternion.LookRotation(front, up);
        // 자리와 크기는 머리 길이(목~정수리)를 1 로 본 값이다. (오른쪽, 위, 앞)
        void On(PrimitiveType type, Color color, Vector3 at, Vector3 scale, float tilt = 0f)
        {
            Part(type, head, color, pose * at * size, scale * size, (pose * Quaternion.Euler(0, 0, tilt)).eulerAngles, look.Head == "두건" || at.y < 0.2f);
        }
        switch (look.Head)
        {
            case "삿갓":
                for (int i = 0; i < 9; i++)
                {
                    float wide = 2.7f - i * 0.30f;
                    On(PrimitiveType.Cylinder, look.HeadColor * (1f - i * 0.03f), new Vector3(0, 0.86f + i * 0.085f, -0.10f), new Vector3(wide, 0.05f, wide));
                }
                break;
            case "두건":
                On(PrimitiveType.Sphere, look.HeadColor, new Vector3(0, 0.94f, -0.06f), new Vector3(1.10f, 0.74f, 1.20f));
                On(PrimitiveType.Cylinder, look.HeadColor * 0.8f, new Vector3(0, 0.76f, 0f), new Vector3(1.12f, 0.06f, 1.20f));
                On(PrimitiveType.Sphere, look.HeadColor * 0.8f, new Vector3(0, 0.62f, -0.66f), new Vector3(0.34f, 0.46f, 0.26f));
                break;
            case "송낙":     // 머리를 다 덮는 두건. 얼굴만 나온다
                On(PrimitiveType.Sphere, look.HeadColor, new Vector3(0, 0.80f, -0.20f), new Vector3(1.24f, 1.24f, 1.18f));
                On(PrimitiveType.Sphere, look.HeadColor * 0.92f, new Vector3(0, 0.10f, -0.22f), new Vector3(1.30f, 0.90f, 1.00f));
                break;
            case "비녀":
                On(PrimitiveType.Sphere, C(0x2A1E20), new Vector3(0, 1.10f, -0.30f), new Vector3(0.72f, 0.62f, 0.68f));
                On(PrimitiveType.Sphere, C(0x2A1E20), new Vector3(0, 0.30f, -0.42f), new Vector3(0.70f, 1.20f, 0.40f));
                On(PrimitiveType.Cylinder, look.HeadColor, new Vector3(0, 1.14f, -0.30f), new Vector3(0.10f, 0.62f, 0.10f), 82f);
                break;
            case "관":
                On(PrimitiveType.Cube, look.HeadColor, new Vector3(0, 1.04f, -0.10f), new Vector3(0.78f, 0.52f, 0.66f));
                On(PrimitiveType.Cylinder, look.HeadColor * 1.4f, new Vector3(0, 0.80f, -0.02f), new Vector3(1.10f, 0.06f, 1.18f));
                break;
        }

        Transform chest = Bone(body, "Spine02");
        if (look.Body == "견갑")
        {
            foreach (string arm in new[] { "LeftArm", "RightArm" })
                Part(PrimitiveType.Sphere, Bone(body, arm), look.BodyColor, new Vector3(0, 0.05f, 0), new Vector3(0.27f, 0.17f, 0.27f), Vector3.zero);
        }
        else if (look.Body == "망토")
        {
            Part(PrimitiveType.Cube, chest, look.BodyColor, new Vector3(0, -0.28f, -0.17f), new Vector3(0.40f, 0.85f, 0.03f), new Vector3(8f, 0, 0));
        }

        if (look.Weapon == "없음" || !armed) return;
        var grip = AssetDatabase.LoadAssetAtPath<Jianghu.Unity.WeaponGripProfile>("Assets/Resources/Combat/JeongpaGrip.asset");
        var sword = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "JianSword.glb");
        GameObject held = Jianghu.Unity.WeaponSocket.Attach(body, sword, grip);
        if (held == null) return;
        Transform blade = held.transform;
        Color steel = C(0xD9E2EC);
        foreach (var r in held.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Toon(null, steel);
        if (look.Weapon == "검") return;

        // 검의 자루를 기준으로 다른 병기를 세운다. 검 날은 로컬 -Y 로 뻗는다.
        foreach (var r in held.GetComponentsInChildren<Renderer>()) r.enabled = false;
        void Add(PrimitiveType type, Color color, float y, Vector3 size, float x = 0f, float tilt = 0f)
        {
            var go = GameObject.CreatePrimitive(type);
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = Toon(null, color);
            go.transform.SetParent(blade, false);
            go.transform.localPosition = new Vector3(0, y, x); go.transform.localRotation = Quaternion.Euler(tilt, 0, 0); go.transform.localScale = size;
        }
        if (look.Weapon == "창")
        {
            Add(PrimitiveType.Cylinder, C(0x6B4326), -0.45f, new Vector3(0.07f, 2.0f, 0.07f));
            Add(PrimitiveType.Cube, C(0xB03A2E), -2.35f, new Vector3(0.14f, 0.16f, 0.14f));
            Add(PrimitiveType.Cube, steel, -2.75f, new Vector3(0.05f, 0.62f, 0.20f));
        }
        else
        {
            float wide = look.Weapon == "대도" ? 1.7f : 1f;
            Add(PrimitiveType.Cylinder, C(0x4A2E1C), 0.76f, new Vector3(0.09f, 0.24f, 0.09f));
            Add(PrimitiveType.Cube, C(0xB08A3A), 0.50f, new Vector3(0.10f, 0.07f, 0.26f * wide));
            Add(PrimitiveType.Cube, steel, -0.10f, new Vector3(0.05f, 1.15f, 0.20f * wide), 0.02f);
            Add(PrimitiveType.Cube, steel, -0.75f, new Vector3(0.05f, 0.40f, 0.30f * wide), 0.05f, 12f);
        }
    }

    // ─────────────── 도트로 굽기 ───────────────

    static Color[] Shoot(Camera cam, int w, int h, int super)
    {
        var rt = new RenderTexture(w * super, h * super, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt; cam.aspect = w / (float)h; cam.Render();
        RenderTexture.active = rt;
        var big = new Texture2D(w * super, h * super, TextureFormat.RGBA32, false);
        big.ReadPixels(new Rect(0, 0, w * super, h * super), 0, 0);
        RenderTexture.active = null; cam.targetTexture = null;
        Color32[] src = big.GetPixels32();
        UnityEngine.Object.DestroyImmediate(big); rt.Release(); UnityEngine.Object.DestroyImmediate(rt);

        var small = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            float r = 0, g = 0, b = 0; int n = 0;
            for (int j = 0; j < super; j++) for (int i = 0; i < super; i++)
            {
                Color32 c = src[(y * super + j) * w * super + x * super + i];
                if (c.a < 128) continue;
                r += c.r; g += c.g; b += c.b; n++;
            }
            // 가는 검날이 사라지지 않게 문턱을 낮게 둔다.
            if (n * 100 >= super * super * 34) small[y * w + x] = new Color(r / n / 255f, g / n / 255f, b / n / 255f, 1f);
        }
        return small;
    }

    /// 시트 전체가 한 팔레트를 쓴다 — 칸마다 색이 떨리지 않는다.
    static Color[] Palette(IEnumerable<Color[]> frames)
    {
        var samples = new List<Vector3>();
        int step = 0;
        foreach (var frame in frames) foreach (var c in frame)
            if (c.a > 0 && step++ % 5 == 0) samples.Add(new Vector3(c.r, c.g, c.b));
        samples.Sort((a, b) => (a.x + a.y * 2 + a.z).CompareTo(b.x + b.y * 2 + b.z));
        var centers = new Vector3[PaletteSize];
        for (int i = 0; i < PaletteSize; i++) centers[i] = samples[(int)((i + 0.5f) / PaletteSize * samples.Count)];
        for (int pass = 0; pass < 10; pass++)
        {
            var sum = new Vector3[PaletteSize]; var count = new int[PaletteSize];
            foreach (var s in samples) { int k = Nearest(s, centers); sum[k] += s; count[k]++; }
            for (int i = 0; i < PaletteSize; i++) if (count[i] > 0) centers[i] = sum[i] / count[i];
        }
        return centers.Select(v => new Color(v.x, v.y, v.z, 1f)).ToArray();
    }

    static int Nearest(Vector3 v, Vector3[] centers)
    {
        int best = 0; float bd = float.MaxValue;
        for (int i = 0; i < centers.Length; i++) { float d = (centers[i] - v).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
        return best;
    }

    static Color[] Snap(Color[] px, Color[] palette)
    {
        var centers = palette.Select(c => new Vector3(c.r, c.g, c.b)).ToArray();
        var done = new Color[px.Length];
        for (int i = 0; i < px.Length; i++) if (px[i].a > 0) done[i] = palette[Nearest(new Vector3(px[i].r, px[i].g, px[i].b), centers)];
        return done;
    }

    static Color[] Outline(Color[] px, int w, int h)
    {
        var done = (Color[])px.Clone();
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            if (px[y * w + x].a > 0) continue;
            Color near = default;
            if (x > 0 && px[y * w + x - 1].a > 0) near = px[y * w + x - 1];
            else if (x < w - 1 && px[y * w + x + 1].a > 0) near = px[y * w + x + 1];
            else if (y > 0 && px[(y - 1) * w + x].a > 0) near = px[(y - 1) * w + x];
            else if (y < h - 1 && px[(y + 1) * w + x].a > 0) near = px[(y + 1) * w + x];
            if (near.a > 0) done[y * w + x] = new Color(near.r * 0.22f, near.g * 0.20f, near.b * 0.28f, 1f);
        }
        return done;
    }

    static void Save(Color[] px, int w, int h, string name)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels(px); tex.Apply();
        File.WriteAllBytes("Assets/Resources/Dots/" + name + ".png", tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }
}
