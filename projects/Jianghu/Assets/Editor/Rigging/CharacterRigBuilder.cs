using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;
using UnityEditor;
using UnityEditor.U2D.Sprites;

namespace Jianghu.EditorTools.Rigging
{
    /// <summary>
    /// 부위별 PNG 한 벌 + <see cref="CharacterRigSpec"/> 으로 리깅된 프리팹을 만든다.
    /// Skinning Editor 를 열지 않는다 — 전부 공개 API 다.
    ///
    /// ⚠⚠ 왜 이 도구가 생겼나 (2026-12-19): 그전까지는 **평평한 PNG 한 장**을 단일 메시로
    ///   리깅했다. 그래서 두 다리가 한 메시에 들어가 서로 끌렸고, 잘라 나눠도 **관절 밑에
    ///   가려진 그림이 없어서** 허리에 쐐기와 틈이 생겼다. 공식 샘플 실측 결과
    ///   (Fei 10조각 · Knight 23조각 · 둘 다 팔다리는 **한 조각에 뼈 3~4개**)에 맞춰
    ///   **조각을 따로 생성한 그림**을 쓰는 쪽으로 바꿨다.
    ///
    /// ⚠ `SpriteSkin.SetRootBone` 은 `InvalidTransformArrayLength` 를 돌려주지만
    ///   `SetBoneTransforms` 가 `Ready` 면 리그는 정상 동작한다(2026-12-19 반복 확인).
    /// </summary>
    public static class CharacterRigBuilder
    {
        const byte AlphaMin = 32;
        const int TargetCellsOnLongSide = 12;   // 조각당 정점 ≈ 40~80. 공식은 20~51

        [MenuItem("Jianghu/Rig/정파 검객 리깅")]
        public static void BuildJeongpaMenu()
        {
            Debug.Log(Build(CharacterRigSpec.Jeongpa(), "Assets/Resources/Combat/Jeongpa.prefab"));
        }

        /// <summary>`unity command script run --entry CharacterRigBuilder.BuildJeongpa` 용.</summary>
        public static string BuildJeongpa()
        {
            return Build(CharacterRigSpec.Jeongpa(), "Assets/Resources/Combat/Jeongpa.prefab");
        }

        public static string Build(CharacterRigSpec spec, string prefabPath)
        {
            var log = new StringBuilder();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // ── 1. 캐릭터 공간 뼈대를 세운다
            //
            // ⚠⚠ 2026-12-19 밟음 — **뼈에 방향을 주지 않으면 조각이 90° 누워서 조립된다.**
            //   바인드 포즈(스프라이트에 등록한 뼈)는 **그림 안의 축 방향**으로 누워 있다
            //   (팔은 오른쪽으로 뻗은 채 그려져 있으니 약 −23°). 실제 뼈의 회전을 전부 0 으로
            //   두면 SpriteSkin 이 그 차이만큼 조각을 돌려 버린다. 그래서 **뼈마다 자기
            //   사슬이 뻗는 방향**을 세계 각도로 주고, 그 차이를 localRotation 으로 넣는다.
            var root = new GameObject(spec.Name);
            var bonePos = new Dictionary<string, Vector2>();
            var boneTf = new Dictionary<string, Transform>();
            var firstChild = new Dictionary<string, string>();
            foreach (var b in spec.Bones)
            {
                var go = new GameObject(b.Name);
                boneTf[b.Name] = go.transform;
                bonePos[b.Name] = b.Pos / spec.PixelsPerUnit;
                if (b.Parent != null && !firstChild.ContainsKey(b.Parent))
                    firstChild[b.Parent] = b.Name;   // ⚠ 첫 자식이 그 뼈의 "주 사슬" 이다
            }
            // 세계 각도: 주 자식을 향한다. 끝 뼈는 부모의 각도를 물려받는다
            var worldDeg = new Dictionary<string, float>();
            foreach (var b in spec.Bones)
            {
                // ⚠ 루트는 **각도를 갖지 않는다.** 90° 를 주면 그 아래 좌표계가 통째로
                //   돌아가서, 동작 클립이 "앞으로 파고든다" 를 쓸 때 축이 뒤바뀐다.
                if (b.Parent == null) { worldDeg[b.Name] = 0f; continue; }
                if (firstChild.TryGetValue(b.Name, out var c))
                {
                    var d = bonePos[c] - bonePos[b.Name];
                    worldDeg[b.Name] = d.sqrMagnitude > 1e-9f
                        ? Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg : 90f;
                }
                else worldDeg[b.Name] = float.NaN;
            }
            foreach (var b in spec.Bones)            // 끝 뼈 채우기 (부모가 먼저 정해져 있다)
                if (float.IsNaN(worldDeg[b.Name]))
                    worldDeg[b.Name] = b.Parent != null ? worldDeg[b.Parent] : 90f;

            foreach (var b in spec.Bones)
            {
                var t = boneTf[b.Name];
                t.SetParent(b.Parent == null ? root.transform : boneTf[b.Parent], false);
                float parentDeg = b.Parent == null ? 0f : worldDeg[b.Parent];
                var parentPos = b.Parent == null ? Vector2.zero : bonePos[b.Parent];
                var delta = bonePos[b.Name] - parentPos;
                float a = -parentDeg * Mathf.Deg2Rad;    // 부모 좌표계로 되돌린다
                t.localPosition = new Vector3(
                    delta.x * Mathf.Cos(a) - delta.y * Mathf.Sin(a),
                    delta.x * Mathf.Sin(a) + delta.y * Mathf.Cos(a), 0f);
                t.localRotation = Quaternion.Euler(0, 0, Mathf.DeltaAngle(parentDeg, worldDeg[b.Name]));
                t.localScale = Vector3.one;
            }
            log.AppendLine("뼈 " + spec.Bones.Length + "개");

            // ── 2. 조각마다 스프라이트를 리깅하고 붙인다
            int vTotal = 0;
            foreach (var p in spec.Parts)
            {
                string path = spec.TextureDir + p.Name + ".png";
                var sprite = RigPart(spec, p, path, log, ref vTotal);
                if (sprite == null) { UnityEngine.Object.DestroyImmediate(root); return log + "\n중단: " + p.Name; }

                var go = new GameObject(p.Name);
                go.transform.SetParent(root.transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = p.Order;

                var skin = go.AddComponent<SpriteSkin>();
                skin.SetRootBone(boneTf[p.Bones[0]]);
                var state = skin.SetBoneTransforms(p.Bones.Select(n => boneTf[n]).ToArray());
                if (state != SpriteSkinState.Ready)
                    log.AppendLine("  ⚠ " + p.Name + " SetBoneTransforms=" + state);
            }

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(prefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.ImportAsset(prefabPath, ImportAssetOptions.ForceUpdate);

            log.AppendLine("조각 " + spec.Parts.Length + "개 · 정점 합 " + vTotal
                           + " · 조각당 " + (vTotal / spec.Parts.Length));
            log.AppendLine("저장 " + prefabPath);
            return log.ToString();
        }

        // ─────────────────────────────────────────────────────────────
        static Sprite RigPart(CharacterRigSpec spec, PartDef p, string path,
                              StringBuilder log, ref int vTotal)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { log.AppendLine(p.Name + ": 텍스처 없음 " + path); return null; }

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = spec.PixelsPerUnit;
            ti.alphaIsTransparency = true;
            ti.isReadable = true;
            ti.mipmapEnabled = false;
            ti.maxTextureSize = 4096;
            var ts = new TextureImporterSettings();
            ti.ReadTextureSettings(ts);
            ts.spriteMeshType = SpriteMeshType.Tight;
            ts.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(ts);
            ti.SaveAndReimport();

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            int W = tex.width, H = tex.height;
            var px = tex.GetPixels32();

            // 조각 안의 축. ⚠ 스펙의 y 는 위에서 아래로이므로 여기서 뒤집는다
            Vector2 a = new Vector2(p.Anchor.x, H - p.Anchor.y);
            Vector2 tip = new Vector2(p.Tip.x, H - p.Tip.y);
            Vector2 axis = tip - a;
            float axisLen = axis.magnitude;
            float axisDeg = Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg;

            // ── 바인드 포즈 뼈: 조각 **자신의 픽셀 좌표**에 축을 따라 놓는다
            var sb = new List<SpriteBone>();
            for (int i = 0; i < p.Bones.Length; i++)
            {
                Vector2 wp = a + axis.normalized * (axisLen * p.Fractions[i]);
                float segLen = (i + 1 < p.Bones.Length)
                    ? axisLen * (p.Fractions[i + 1] - p.Fractions[i])
                    : axisLen * (1f - p.Fractions[i]);
                if (segLen < 1f) segLen = axisLen * 0.2f;

                Vector2 local = i == 0 ? wp : new Vector2(axisLen * (p.Fractions[i] - p.Fractions[i - 1]), 0f);
                sb.Add(new SpriteBone
                {
                    name = p.Bones[i],
                    parentId = i - 1,
                    position = new Vector3(local.x, local.y, 0f),
                    rotation = Quaternion.Euler(0, 0, i == 0 ? axisDeg : 0f),
                    length = segLen,
                    color = Color.white,
                });
            }

            // ── 메시: 알파가 있는 칸만 격자로
            int step = Mathf.Max(24, Mathf.RoundToInt(Mathf.Max(W, H) / (float)TargetCellsOnLongSide));
            Func<int, int, bool> solid = (cx, cy) =>
            {
                for (int y = cy * step; y < Mathf.Min(cy * step + step, H); y += 3)
                    for (int x = cx * step; x < Mathf.Min(cx * step + step, W); x += 3)
                        if (px[y * W + x].a >= AlphaMin) return true;
                return false;
            };
            int CX = Mathf.CeilToInt(W / (float)step), CY = Mathf.CeilToInt(H / (float)step);
            var vIdx = new int[CX + 1, CY + 1];
            for (int i = 0; i <= CX; i++) for (int k = 0; k <= CY; k++) vIdx[i, k] = -1;
            var vpos = new List<Vector2>(); var tris = new List<int>();
            Func<int, int, int> vert = (gx, gy) =>
            {
                if (vIdx[gx, gy] < 0)
                {
                    vIdx[gx, gy] = vpos.Count;
                    vpos.Add(new Vector2(Mathf.Min(gx * step, W), Mathf.Min(gy * step, H)));
                }
                return vIdx[gx, gy];
            };
            for (int cy = 0; cy < CY; cy++)
                for (int cx = 0; cx < CX; cx++)
                {
                    if (!solid(cx, cy)) continue;
                    int i0 = vert(cx, cy), i1 = vert(cx + 1, cy),
                        i2 = vert(cx + 1, cy + 1), i3 = vert(cx, cy + 1);
                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i0); tris.Add(i2); tris.Add(i3);
                }
            if (vpos.Count == 0) { log.AppendLine(p.Name + ": 불투명 픽셀 없음"); return null; }

            // ── 가중치: 축 위 자기 뼈 구간까지의 거리로만 센다.
            //    ⭐ 조각이 자기 뼈만 받으므로 **다른 부위를 끌 수 없다.**
            var meta = new List<Vertex2DMetaData>();
            int nb = p.Bones.Length;
            var segA = new Vector2[nb]; var segB = new Vector2[nb];
            for (int i = 0; i < nb; i++)
            {
                float f0 = p.Fractions[i];
                float f1 = (i + 1 < nb) ? p.Fractions[i + 1] : 1f;
                segA[i] = a + axis.normalized * (axisLen * f0);
                segB[i] = a + axis.normalized * (axisLen * f1);
            }
            foreach (var v in vpos)
            {
                if (nb == 1)
                {
                    meta.Add(new Vertex2DMetaData
                    {
                        position = v,
                        boneWeight = new BoneWeight { boneIndex0 = 0, weight0 = 1f }
                    });
                    continue;
                }
                var w = new float[nb]; float sum = 0f;
                for (int i = 0; i < nb; i++)
                {
                    float d = SegDist(v, segA[i], segB[i]);
                    w[i] = 1f / Mathf.Pow(d + 12f, 3f);
                    sum += w[i];
                }
                var ord = Enumerable.Range(0, nb).OrderByDescending(i => w[i]).Take(4).ToArray();
                float s2 = ord.Sum(i => w[i]);
                var bw = new BoneWeight();
                for (int k = 0; k < ord.Length; k++)
                {
                    float wn = w[ord[k]] / s2;
                    if (k == 0) { bw.boneIndex0 = ord[0]; bw.weight0 = wn; }
                    else if (k == 1) { bw.boneIndex1 = ord[1]; bw.weight1 = wn; }
                    else if (k == 2) { bw.boneIndex2 = ord[2]; bw.weight2 = wn; }
                    else { bw.boneIndex3 = ord[3]; bw.weight3 = wn; }
                }
                meta.Add(new Vertex2DMetaData { position = v, boneWeight = bw });
            }

            // ── 데이터 공급자에 써넣는다
            var fac = new SpriteDataProviderFactories();
            fac.Init();
            var dp = fac.GetSpriteEditorDataProviderFromObject(ti);
            dp.InitSpriteEditorDataProvider();
            var rects = dp.GetSpriteRects();
            if (rects == null || rects.Length == 0) { log.AppendLine(p.Name + ": SpriteRect 없음"); return null; }
            var id = rects[0].spriteID;

            dp.GetDataProvider<ISpriteBoneDataProvider>().SetBones(id, sb);
            var mp = dp.GetDataProvider<ISpriteMeshDataProvider>();
            mp.SetVertices(id, meta.ToArray());
            mp.SetIndices(id, tris.ToArray());
            mp.SetEdges(id, new Vector2Int[0]);
            dp.Apply();
            ti.SaveAndReimport();

            vTotal += vpos.Count;
            log.AppendLine("  " + p.Name.PadRight(12) + " 정점 " + vpos.Count.ToString().PadLeft(4)
                           + " · 삼각형 " + (tris.Count / 3).ToString().PadLeft(4)
                           + " · 뼈 " + nb);

            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 1e-5f) return (p - a).magnitude;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
            return (p - (a + ab * t)).magnitude;
        }
    }
}
